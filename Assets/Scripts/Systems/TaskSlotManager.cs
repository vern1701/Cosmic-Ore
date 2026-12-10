using System;
using System.Collections.Generic;
using System.Globalization;
using CosmicOre.Numbers;

namespace CosmicOre.Systems
{
    public enum TaskObjectiveType
    {
        BreakOres = 0,
        TotalClicks = 1,
        RegularHitDamage = 2,
        CriticalHitDamage = 3,
        DpsDamage = 4,
        BiomeDepth = 5
    }

    public enum TaskRewardType
    {
        Gold = 0,
        Elementium = 1,
        Essences = 2,
        GlobalDpsMultiplier = 3
    }

    public sealed class CosmicTask
    {
        public string TaskId { get; }
        public string Title { get; }
        public bool IsMilestone { get; }
        public bool IsAccepted { get; private set; }
        public int RarityTierIndex { get; }
        public TaskObjectiveType ObjectiveType { get; }
        public HyperDouble TargetAmount { get; }
        public HyperDouble CurrentProgress { get; private set; }
        public TaskRewardType RewardType { get; }
        public HyperDouble RewardAmount { get; }

        public bool IsCompleted => CurrentProgress >= TargetAmount;

        public CosmicTask(
            string taskId,
            string title,
            bool isMilestone,
            int rarityTierIndex,
            TaskObjectiveType objectiveType,
            HyperDouble targetAmount,
            TaskRewardType rewardType,
            HyperDouble rewardAmount,
            bool isAccepted = false,
            HyperDouble initialProgress = default)
        {
            TaskId = taskId ?? throw new ArgumentNullException(nameof(taskId));
            Title = title ?? taskId;
            IsMilestone = isMilestone;
            RarityTierIndex = rarityTierIndex;
            ObjectiveType = objectiveType;
            TargetAmount = targetAmount > 0 ? targetAmount : 1;
            RewardType = rewardType;
            RewardAmount = rewardAmount;
            IsAccepted = isMilestone || isAccepted;
            CurrentProgress = initialProgress > 0 ? initialProgress : 0;
        }

        public void Accept() => IsAccepted = true;

        public void AddProgress(HyperDouble delta)
        {
            if (!IsAccepted || delta <= 0 || IsCompleted) return;
            CurrentProgress += delta;
            if (CurrentProgress > TargetAmount)
                CurrentProgress = TargetAmount;
        }

        public double GetProgressRatio()
        {
            if (IsCompleted) return 1.0;
            if (CurrentProgress <= 0 || TargetAmount <= 0) return 0.0;
            HyperDouble ratioHd = CurrentProgress / TargetAmount;
            double ratio = TaskSlotManager.ToSafeDouble(ratioHd);
            return Math.Max(0.0, Math.Min(1.0, ratio));
        }

        public string GetProgressBarText()
        {
            double pct = GetProgressRatio() * 100.0;
            string currentStr = ObjectiveType == TaskObjectiveType.BiomeDepth
                ? TaskSlotManager.FormatMetricDepth(CurrentProgress)
                : CurrentProgress.ToString();
            string targetStr = ObjectiveType == TaskObjectiveType.BiomeDepth
                ? TaskSlotManager.FormatMetricDepth(TargetAmount)
                : TargetAmount.ToString();

            return $"{currentStr} / {targetStr} ({pct.ToString("0.0", CultureInfo.InvariantCulture)}%)";
        }
    }

    public sealed class TaskSlotSnapshot
    {
        public int UnlockedSlots;
        public int CompletedTaskCount;
        public int BountySequence;
        public HyperDouble PermanentTaskDpsMultiplier = 1.0;
        public List<CosmicTask> ActiveTasks = new List<CosmicTask>();
        public List<CosmicTask> RemainingMilestones = new List<CosmicTask>();
    }
    public sealed class TaskSlotManager
    {
        public const int GateFloor = 101;
        public const int FloorsPerSlot = 100;
        public const int MaxSlotCount = 15;
        public const double FlatAcceptTaskiumCost = 100.0;
        public const double FlatRerollTaskiumCost = 10.0;

        public const double OresPerRarityTier = 500.0;
        public const double ClicksPerRarityTier = 5000.0;
        public const double BaseMetersPerFloor = 10.0;
        public const double DepthGrowthPerFloor = 1.15;

        private readonly List<CosmicTask> _activeTasks = new List<CosmicTask>();
        private readonly Queue<CosmicTask> _milestoneQueue = new Queue<CosmicTask>();
        private readonly Random _rng;

        private int _unlockedSlots;
        private int _completedTaskCount;
        private int _bountySequence;

        public HyperDouble PermanentTaskDpsMultiplier { get; private set; } = 1.0;

        public int UnlockedSlots => _unlockedSlots;
        public int CompletedTaskCount => _completedTaskCount;
        public HyperDouble AcceptCost => FlatAcceptTaskiumCost;
        public HyperDouble RerollCost => FlatRerollTaskiumCost;
        public IReadOnlyList<CosmicTask> ActiveTasks => _activeTasks;

        public TaskSlotManager(int seed = 1337, bool populateStarterMilestones = true)
        {
            _rng = new Random(seed);
            if (populateStarterMilestones)
            {
                EnqueueDefaultMilestones();
            }
        }

        public static string GetBiomeNameForPrestigeLayer(int prestigeLayer, PrestigeLayerSystem prestigeSystem = null)
        {
            if (prestigeLayer <= 0)
                return "Asteroid Crust";

            if (prestigeSystem != null && prestigeSystem.Count > 0)
            {
                int clamped = Math.Max(0, Math.Min(prestigeSystem.Count - 1, prestigeLayer - 1));
                return $"{prestigeSystem.GetLayer(clamped).Definition.LayerName} Realm";
            }

            return $"Prestige Realm {prestigeLayer}";
        }
        public static double ToSafeDouble(HyperDouble value)
        {
            if (value <= HyperDouble.Zero) return 0.0;
            if (value.Exponent > 300) return double.MaxValue;
            if (value.Exponent < -300) return 0.0;
            return value.Mantissa * Math.Pow(10.0, (double)value.Exponent);
        }

        public static HyperDouble CalculateMetersForFloor(HyperDouble floor)
        {
            if (floor <= (HyperDouble)1.0) return (HyperDouble)BaseMetersPerFloor;
            HyperDouble exponent = floor - (HyperDouble)1.0;
            double expVal = ToSafeDouble(exponent);
            double totalLog10 = Math.Log10(BaseMetersPerFloor) + (expVal * Math.Log10(DepthGrowthPerFloor));
            long wholeExp = (long)Math.Floor(totalLog10);
            double frac = totalLog10 - wholeExp;
            double mantissa = Math.Pow(10.0, frac);
            return (HyperDouble)mantissa * HyperDouble.Pow10(wholeExp);
        }

        public static string FormatMetricDepth(HyperDouble meters)
        {
            if (meters < (HyperDouble)1e3) return $"{FormatThreeDecimals(meters)} m";
            if (meters < (HyperDouble)1e6) return $"{FormatThreeDecimals(meters / (HyperDouble)1e3)} km";
            if (meters < (HyperDouble)1e9) return $"{FormatThreeDecimals(meters / (HyperDouble)1e6)} Mm";
            if (meters < (HyperDouble)1.496e11) return $"{FormatThreeDecimals(meters / (HyperDouble)1e9)} Gm";
            if (meters < (HyperDouble)9.461e15) return $"{FormatThreeDecimals(meters / (HyperDouble)1.496e11)} AU";
            if (meters < (HyperDouble)3.086e16) return $"{FormatThreeDecimals(meters / (HyperDouble)9.461e15)} ly";
            return $"{FormatThreeDecimals(meters / (HyperDouble)3.086e16)} pc";
        }

        private static string FormatThreeDecimals(HyperDouble value)
        {
            if (value < (HyperDouble)1e6)
                return ToSafeDouble(value).ToString("0.000", CultureInfo.InvariantCulture);

            return value.ToString();
        }

        private void EnqueueDefaultMilestones()
        {
            _milestoneQueue.Enqueue(new CosmicTask(
                "ms_01_ores", "Break 500 Ores", true, 0,
                TaskObjectiveType.BreakOres, 500,
                TaskRewardType.Gold, 10000));

            _milestoneQueue.Enqueue(new CosmicTask(
                "ms_02_clicks", "Land 5,000 Clicks", true, 0,
                TaskObjectiveType.TotalClicks, 5000,
                TaskRewardType.Gold, 25000));

            _milestoneQueue.Enqueue(new CosmicTask(
                "ms_03_reg_dmg", "Deal Regular Hit Damage", true, 1,
                TaskObjectiveType.RegularHitDamage, 50000,
                TaskRewardType.Elementium, 5));

            _milestoneQueue.Enqueue(new CosmicTask(
                "ms_04_crit_dmg", "Deal Critical Hit Damage", true, 1,
                TaskObjectiveType.CriticalHitDamage, 100000,
                TaskRewardType.Essences, 10));

            _milestoneQueue.Enqueue(new CosmicTask(
                "ms_05_dps_dmg", "Deal Passive DPS Damage", true, 2,
                TaskObjectiveType.DpsDamage, 40000,
                TaskRewardType.Elementium, 10));

            _milestoneQueue.Enqueue(new CosmicTask(
                "ms_06_depth", "Descend Into the Crust", true, 2,
                TaskObjectiveType.BiomeDepth, CalculateMetersForFloor(101) * 20.0,
                TaskRewardType.GlobalDpsMultiplier, 1.15));
        }

        public static int CalculateUnlockedSlotsForFloor(HyperDouble highestUnlockedFloor)
        {
            if (highestUnlockedFloor < GateFloor)
                return 0;

            HyperDouble delta = highestUnlockedFloor - GateFloor;
            HyperDouble extraSlotsHd = delta / FloorsPerSlot;

            int extraSlots = extraSlotsHd >= MaxSlotCount
                ? MaxSlotCount
                : (int)Math.Floor((ToSafeDouble(extraSlotsHd)));

            return Math.Min(MaxSlotCount, 1 + Math.Max(0, extraSlots));
        }
        public void SyncFloorAndFillSlots(
            HyperDouble highestUnlockedFloor,
            int highestUnlockedPrestigeLayer,
            HyperDouble currentFloor,
            HyperDouble currentFloorOreHp,
            HyperDouble currentFloorGoldValue,
            PrestigeLayerSystem prestigeSystem = null)
        {
            _unlockedSlots = CalculateUnlockedSlotsForFloor(highestUnlockedFloor);

            while (_activeTasks.Count < _unlockedSlots)
            {
                CosmicTask next = _milestoneQueue.Count > 0
                    ? _milestoneQueue.Dequeue()
                    : GenerateProceduralBounty(
                        highestUnlockedFloor,
                        highestUnlockedPrestigeLayer,
                        currentFloor,
                        currentFloorOreHp,
                        currentFloorGoldValue,
                        prestigeSystem);

                _activeTasks.Add(next);
            }
        }

        public bool TryAcceptBounty(int slotIndex, CurrencyWallet wallet)
        {
            if (wallet == null) throw new ArgumentNullException(nameof(wallet));
            if (slotIndex < 0 || slotIndex >= _activeTasks.Count)
                return false;

            CosmicTask task = _activeTasks[slotIndex];
            if (task.IsAccepted)
                return true;

            if (!wallet.TrySpend(CurrencyType.Taskium, AcceptCost))
                return false;

            task.Accept();
            return true;
        }

        public int AcceptAllOffered(CurrencyWallet wallet)
        {
            if (wallet == null) throw new ArgumentNullException(nameof(wallet));
            int acceptedCount = 0;
            for (int i = 0; i < _activeTasks.Count; i++)
            {
                if (!_activeTasks[i].IsAccepted && TryAcceptBounty(i, wallet))
                {
                    acceptedCount++;
                }
            }
            return acceptedCount;
        }

        public void RecordProgress(TaskObjectiveType type, HyperDouble amount)
        {
            for (int i = 0; i < _activeTasks.Count; i++)
            {
                if (_activeTasks[i].ObjectiveType == type)
                {
                    _activeTasks[i].AddProgress(amount);
                }
            }
        }

        public void RecordFloorCleared(HyperDouble clearedFloor)
        {
            HyperDouble metersGained = CalculateMetersForFloor(clearedFloor);
            RecordProgress(TaskObjectiveType.BiomeDepth, metersGained);
        }

        public bool TryClaimTask(
            int slotIndex,
            CurrencyWallet wallet,
            HyperDouble highestUnlockedFloor,
            int highestUnlockedPrestigeLayer,
            HyperDouble currentFloor,
            HyperDouble currentFloorOreHp,
            HyperDouble currentFloorGoldValue,
            PrestigeLayerSystem prestigeSystem = null)
        {
            if (wallet == null) throw new ArgumentNullException(nameof(wallet));
            if (slotIndex < 0 || slotIndex >= _activeTasks.Count)
                return false;

            CosmicTask task = _activeTasks[slotIndex];
            if (!task.IsCompleted)
                return false;

            GrantReward(task, wallet);
            _activeTasks.RemoveAt(slotIndex);
            _completedTaskCount++;

            SyncFloorAndFillSlots(
                highestUnlockedFloor,
                highestUnlockedPrestigeLayer,
                currentFloor,
                currentFloorOreHp,
                currentFloorGoldValue,
                prestigeSystem);

            return true;
        }

        public int ClaimAllCompleted(
            CurrencyWallet wallet,
            HyperDouble highestUnlockedFloor,
            int highestUnlockedPrestigeLayer,
            HyperDouble currentFloor,
            HyperDouble currentFloorOreHp,
            HyperDouble currentFloorGoldValue,
            PrestigeLayerSystem prestigeSystem = null)
        {
            if (wallet == null) throw new ArgumentNullException(nameof(wallet));
            int claimedCount = 0;
            for (int i = _activeTasks.Count - 1; i >= 0; i--)
            {
                if (_activeTasks[i].IsCompleted &&
                    TryClaimTask(i, wallet, highestUnlockedFloor, highestUnlockedPrestigeLayer, currentFloor, currentFloorOreHp, currentFloorGoldValue, prestigeSystem))
                {
                    claimedCount++;
                }
            }
            return claimedCount;
        }
        public bool TryRerollBounty(
            int slotIndex,
            CurrencyWallet wallet,
            HyperDouble highestUnlockedFloor,
            int highestUnlockedPrestigeLayer,
            HyperDouble currentFloor,
            HyperDouble currentFloorOreHp,
            HyperDouble currentFloorGoldValue,
            PrestigeLayerSystem prestigeSystem = null)
        {
            if (wallet == null) throw new ArgumentNullException(nameof(wallet));
            if (slotIndex < 0 || slotIndex >= _activeTasks.Count)
                return false;

            if (_activeTasks[slotIndex].IsMilestone)
                return false;

            if (!wallet.TrySpend(CurrencyType.Taskium, RerollCost))
                return false;

            _activeTasks[slotIndex] = GenerateProceduralBounty(
                highestUnlockedFloor,
                highestUnlockedPrestigeLayer,
                currentFloor,
                currentFloorOreHp,
                currentFloorGoldValue,
                prestigeSystem);

            return true;
        }

        public void OnPrestigeReset(CurrencyWallet wallet)
        {
            if (wallet == null) throw new ArgumentNullException(nameof(wallet));
            HyperDouble currentTaskium = wallet.GetBalance(CurrencyType.Taskium);
            if (currentTaskium > 0)
            {
                wallet.TrySpend(CurrencyType.Taskium, currentTaskium);
            }
        }

        private void GrantReward(CosmicTask task, CurrencyWallet wallet)
        {
            switch (task.RewardType)
            {
                case TaskRewardType.Gold:
                    wallet.Add(CurrencyType.Gold, task.RewardAmount);
                    break;
                case TaskRewardType.Elementium:
                    wallet.Add(CurrencyType.Elementium, task.RewardAmount);
                    break;
                case TaskRewardType.Essences:
                    wallet.Add(CurrencyType.Essences, task.RewardAmount);
                    break;
                case TaskRewardType.GlobalDpsMultiplier:
                    PermanentTaskDpsMultiplier *= task.RewardAmount;
                    break;
            }
        }

        private CosmicTask GenerateProceduralBounty(
            HyperDouble highestUnlockedFloor,
            int highestUnlockedPrestigeLayer,
            HyperDouble currentFloor,
            HyperDouble currentFloorOreHp,
            HyperDouble currentFloorGoldValue,
            PrestigeLayerSystem prestigeSystem)
        {
            _bountySequence++;

            int rarityTier = ItemRarity.RollRarityTier(_rng, highestUnlockedPrestigeLayer);
            RarityDefinition rarityDef = ItemRarity.GetDefinition(rarityTier);
            int tierRank = rarityTier + 1;

            TaskObjectiveType objective = (TaskObjectiveType)_rng.Next(0, 6);

            HyperDouble safeOreHp = currentFloorOreHp > 0 ? currentFloorOreHp : 100;
            HyperDouble safeGoldValue = currentFloorGoldValue > 0 ? currentFloorGoldValue : 50;
            HyperDouble floorMeters = CalculateMetersForFloor(currentFloor > 0 ? currentFloor : 1);

            HyperDouble target = objective switch
            {
                TaskObjectiveType.BreakOres => OresPerRarityTier * tierRank,
                TaskObjectiveType.TotalClicks => ClicksPerRarityTier * tierRank,
                TaskObjectiveType.RegularHitDamage => safeOreHp * 12.0 * rarityDef.StatMultiplier,
                TaskObjectiveType.CriticalHitDamage => safeOreHp * 20.0 * rarityDef.StatMultiplier,
                TaskObjectiveType.DpsDamage => safeOreHp * 8.0 * rarityDef.StatMultiplier,
                TaskObjectiveType.BiomeDepth => floorMeters * 25.0 * rarityDef.StatMultiplier,
                _ => 500
            };

            TaskRewardType[] rewardPool =
            {
                TaskRewardType.Gold,
                TaskRewardType.Elementium,
                TaskRewardType.Essences
            };
            TaskRewardType rewardType = rewardPool[_rng.Next(rewardPool.Length)];

            HyperDouble depthScale = CalculateTokenDepthScale(highestUnlockedFloor);

            HyperDouble baseReward = rewardType switch
            {
                TaskRewardType.Gold => safeGoldValue * 25.0,
                TaskRewardType.Elementium => 2.0 * depthScale,
                TaskRewardType.Essences => 3.0 * depthScale,
                _ => 10.0
            };

            HyperDouble scaledReward = baseReward * rarityDef.StatMultiplier;
            string biomeName = GetBiomeNameForPrestigeLayer(highestUnlockedPrestigeLayer, prestigeSystem);

            return new CosmicTask(
                $"bounty_{_bountySequence}",
                $"{biomeName}: {rarityDef.DisplayName} {objective}",
                false,
                rarityTier,
                objective,
                target,
                rewardType,
                scaledReward,
                isAccepted: false);
        }

        private static HyperDouble CalculateTokenDepthScale(HyperDouble highestFloor)
        {
            if (highestFloor <= GateFloor)
                return 1.0;

            if (highestFloor <= 1501)
                return 1.0 + ((highestFloor - GateFloor) / FloorsPerSlot);

            double log10Floor = (double)highestFloor.Exponent + Math.Log10(Math.Max(1.0, highestFloor.Mantissa));

            double extraLog = Math.Max(0.0, log10Floor - 3.176);
            return 15.0 + (extraLog * 5.0);
        }

        public TaskSlotSnapshot CaptureState()
        {
            return new TaskSlotSnapshot
            {
                UnlockedSlots = _unlockedSlots,
                CompletedTaskCount = _completedTaskCount,
                BountySequence = _bountySequence,
                PermanentTaskDpsMultiplier = PermanentTaskDpsMultiplier,
                ActiveTasks = new List<CosmicTask>(_activeTasks),
                RemainingMilestones = new List<CosmicTask>(_milestoneQueue)
            };
        }

        public void RestoreState(TaskSlotSnapshot snap)
        {
            if (snap == null) return;

            _unlockedSlots = Math.Max(0, Math.Min(MaxSlotCount, snap.UnlockedSlots));
            _completedTaskCount = Math.Max(0, snap.CompletedTaskCount);
            _bountySequence = Math.Max(0, snap.BountySequence);
            PermanentTaskDpsMultiplier = snap.PermanentTaskDpsMultiplier > 0 ? snap.PermanentTaskDpsMultiplier : 1.0;

            _activeTasks.Clear();
            if (snap.ActiveTasks != null)
                _activeTasks.AddRange(snap.ActiveTasks);

            _milestoneQueue.Clear();
            if (snap.RemainingMilestones != null)
            {
                for (int i = 0; i < snap.RemainingMilestones.Count; i++)
                    _milestoneQueue.Enqueue(snap.RemainingMilestones[i]);
            }
        }
    }
}
