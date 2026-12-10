using System;
using System.Collections.Generic;
using CosmicOre.Numbers;

namespace CosmicOre.Economy
{
    public sealed class WheelRewardSegment
    {
        public string SegmentId { get; }
        public string Label { get; }
        public CurrencyType RewardCurrency { get; }
        public HyperDouble BaseAmount { get; }
        public double Weight { get; }

        public WheelRewardSegment(string segmentId, string label, CurrencyType rewardCurrency, HyperDouble baseAmount, double weight)
        {
            if (string.IsNullOrWhiteSpace(segmentId))
                throw new ArgumentException("A wheel segment must have an ID.", nameof(segmentId));
            if (string.IsNullOrWhiteSpace(label))
                throw new ArgumentException("A wheel segment must have a label.", nameof(label));
            if (!Enum.IsDefined(typeof(CurrencyType), rewardCurrency))
                throw new ArgumentOutOfRangeException(nameof(rewardCurrency));
            if (baseAmount <= HyperDouble.Zero)
                throw new ArgumentOutOfRangeException(nameof(baseAmount), "A wheel reward must be positive.");
            if (double.IsNaN(weight) || double.IsInfinity(weight) || weight <= 0.0)
                throw new ArgumentOutOfRangeException(nameof(weight), "A segment weight must be finite and positive.");

            SegmentId = segmentId;
            Label = label;
            RewardCurrency = rewardCurrency;
            BaseAmount = baseAmount;
            Weight = weight;
        }
    }

    public sealed class DailyWheelModel
    {
        public const int DailyRewardsUnlockFloor = 25;
        public const int LuckyWheelUnlockFloor = 75;
        private const long UnclaimedUtcDayNumber = -1;

        private readonly List<WheelRewardSegment> _segments = new List<WheelRewardSegment>();
        private readonly IReadOnlyList<WheelRewardSegment> _readOnlySegments;
        private long _lastFreeSpinGrantUtcDayNumber = -1;

        public int HighestPassedFloor { get; private set; }
        public bool IsDailyRewardsUnlocked => HighestPassedFloor >= DailyRewardsUnlockFloor;
        public bool IsLuckyWheelUnlocked => HighestPassedFloor >= LuckyWheelUnlockFloor;
        public int CurrentStreakDays { get; private set; }
        public long LastClaimUtcDayNumber { get; private set; } = UnclaimedUtcDayNumber;
        public int FreeSpinsAvailable { get; private set; }
        public int BonusSpinTokens { get; private set; }
        public long LastFreeSpinGrantUtcDayNumber => _lastFreeSpinGrantUtcDayNumber;
        public IReadOnlyList<WheelRewardSegment> Segments => _readOnlySegments;

        public DailyWheelModel(int highestPassedFloor = 0, IEnumerable<WheelRewardSegment> segments = null)
        {
            HighestPassedFloor = Math.Max(0, highestPassedFloor);
            _readOnlySegments = _segments.AsReadOnly();
            if (segments == null)
            {
                SetWheelSegments(new[]
                {
                    new WheelRewardSegment("diamonds", "Diamonds", CurrencyType.Diamonds, (HyperDouble)1.0, 4.0),
                    new WheelRewardSegment("shards", "Cosmic Shards", CurrencyType.CosmicShards, (HyperDouble)25.0, 4.0),
                    new WheelRewardSegment("skill-stones", "Skill Stones", CurrencyType.SkillStones, (HyperDouble)2.0, 2.0),
                    new WheelRewardSegment("dungeon-keys", "Dungeon Keys", CurrencyType.DungeonKeys, (HyperDouble)1.0, 1.0)
                });
            }
            else
            {
                SetWheelSegments(segments);
            }
        }

        public void SetHighestPassedFloor(int floor)
        {
            HighestPassedFloor = Math.Max(HighestPassedFloor, Math.Max(0, floor));
        }

        public bool CanClaimDaily(DateTime utcNow)
        {
            long currentUtcDayNumber = GetUtcDayNumber(utcNow);
            return IsDailyRewardsUnlocked &&
                (LastClaimUtcDayNumber == UnclaimedUtcDayNumber || currentUtcDayNumber > LastClaimUtcDayNumber);
        }

        public bool ClaimDailyReward(DateTime utcNow, CurrencyWallet wallet)
        {
            if (wallet == null)
                throw new ArgumentNullException(nameof(wallet));
            if (!CanClaimDaily(utcNow))
                return false;

            long dayNumber = GetUtcDayNumber(utcNow);
            long dayDifference = dayNumber - LastClaimUtcDayNumber;
            if (LastClaimUtcDayNumber == UnclaimedUtcDayNumber || dayDifference > 1)
                CurrentStreakDays = 1;
            else if (dayDifference == 1 && CurrentStreakDays < int.MaxValue)
                CurrentStreakDays++;

            LastClaimUtcDayNumber = dayNumber;
            wallet.Add(CurrencyType.Diamonds, (HyperDouble)CurrentStreakDays);
            wallet.Add(CurrencyType.CosmicShards, (HyperDouble)(10.0 * CurrentStreakDays));
            if (CurrentStreakDays % 7 == 0)
                AddBonusSpinTokens(1);

            return true;
        }

        public void SetWheelSegments(IEnumerable<WheelRewardSegment> segments)
        {
            if (segments == null)
                throw new ArgumentNullException(nameof(segments));

            var replacement = new List<WheelRewardSegment>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            double totalWeight = 0.0;
            foreach (WheelRewardSegment segment in segments)
            {
                if (segment == null)
                    throw new ArgumentException("Wheel segments cannot contain null entries.", nameof(segments));
                if (!ids.Add(segment.SegmentId))
                    throw new ArgumentException("Wheel segment IDs must be unique.", nameof(segments));

                totalWeight += segment.Weight;
                if (double.IsInfinity(totalWeight))
                    throw new ArgumentOutOfRangeException(nameof(segments), "The combined segment weight must be finite.");
                replacement.Add(segment);
            }

            _segments.Clear();
            _segments.AddRange(replacement);
        }

        public void AddBonusSpinTokens(int count)
        {
            if (count < 1)
                throw new ArgumentOutOfRangeException(nameof(count), "At least one bonus spin token must be added.");
            if (count > int.MaxValue - BonusSpinTokens)
                throw new OverflowException("The bonus spin token balance exceeds the supported range.");

            BonusSpinTokens += count;
        }

        public WheelRewardSegment SpinWheel(DateTime utcNow, CurrencyWallet wallet, int deterministicRollSeed)
        {
            if (wallet == null)
                throw new ArgumentNullException(nameof(wallet));
            if (!IsLuckyWheelUnlocked || _segments.Count == 0)
                return null;

            long dayNumber = GetUtcDayNumber(utcNow);
            if (dayNumber != _lastFreeSpinGrantUtcDayNumber)
            {
                _lastFreeSpinGrantUtcDayNumber = dayNumber;
                FreeSpinsAvailable = 1;
            }

            if (FreeSpinsAvailable > 0)
                FreeSpinsAvailable--;
            else if (BonusSpinTokens > 0)
                BonusSpinTokens--;
            else
                return null;

            WheelRewardSegment winningSegment = SelectSegment(deterministicRollSeed);
            wallet.Add(winningSegment.RewardCurrency, winningSegment.BaseAmount);
            return winningSegment;
        }

        public void RestoreState(int highestPassedFloor, int currentStreakDays, long lastClaimUtcDayNumber,
            int freeSpinsAvailable, int bonusSpinTokens, long lastFreeSpinGrantUtcDayNumber,
            IEnumerable<WheelRewardSegment> segments)
        {
            HighestPassedFloor = Math.Max(0, highestPassedFloor);
            CurrentStreakDays = Math.Max(0, currentStreakDays);
            LastClaimUtcDayNumber = lastClaimUtcDayNumber < UnclaimedUtcDayNumber ? UnclaimedUtcDayNumber : lastClaimUtcDayNumber;
            FreeSpinsAvailable = Math.Max(0, freeSpinsAvailable);
            BonusSpinTokens = Math.Max(0, bonusSpinTokens);
            _lastFreeSpinGrantUtcDayNumber = lastFreeSpinGrantUtcDayNumber < UnclaimedUtcDayNumber
                ? UnclaimedUtcDayNumber
                : lastFreeSpinGrantUtcDayNumber;
            if (segments != null)
                SetWheelSegments(segments);
        }

        private WheelRewardSegment SelectSegment(int seed)
        {
            double totalWeight = 0.0;
            for (int i = 0; i < _segments.Count; i++)
                totalWeight += _segments[i].Weight;

            double roll = DeterministicUnitRoll(seed) * totalWeight;
            for (int i = 0; i < _segments.Count; i++)
            {
                roll -= _segments[i].Weight;
                if (roll < 0.0)
                    return _segments[i];
            }

            return _segments[_segments.Count - 1];
        }

        private static double DeterministicUnitRoll(int seed)
        {
            unchecked
            {
                uint value = (uint)seed + 0x9E3779B9u;
                value ^= value >> 16;
                value *= 0x85EBCA6Bu;
                value ^= value >> 13;
                value *= 0xC2B2AE35u;
                value ^= value >> 16;
                return value / 4294967296.0;
            }
        }

        private static long GetUtcDayNumber(DateTime utcNow)
        {
            return utcNow.Date.Ticks / TimeSpan.TicksPerDay;
        }
    }
}
