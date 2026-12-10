using System;
using System.Collections.Generic;
using CosmicOre.Numbers;

namespace CosmicOre.Progression
{
    public enum ResearchBonusType
    {
        DpsMultiplier,
        GoldMultiplier,
        CritDamageMultiplier,
        WorkerSpeedMultiplier,
        RefiningSpeedMultiplier,
        OfflineCapHours
    }

    public sealed class ResearchTopicDefinition
    {
        public string TopicId { get; }
        public string Name { get; }
        public int MaxTier { get; }
        public HyperDouble BaseTaskiumCost { get; }
        public double CostScalingMultiplier { get; }
        public double BaseDurationSeconds { get; }
        public double DurationScalingMultiplier { get; }
        public ResearchBonusType BonusType { get; }
        public double BonusPerTier { get; }

        public ResearchTopicDefinition(
            string topicId,
            string name,
            int maxTier,
            HyperDouble baseTaskiumCost,
            double costScalingMultiplier,
            double baseDurationSeconds,
            double durationScalingMultiplier,
            ResearchBonusType bonusType,
            double bonusPerTier)
        {
            if (string.IsNullOrWhiteSpace(topicId))
                throw new ArgumentException("A research topic must have an ID.", nameof(topicId));
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("A research topic must have a name.", nameof(name));
            if (maxTier < 1)
                throw new ArgumentOutOfRangeException(nameof(maxTier), "Maximum tier must be at least one.");
            if (baseTaskiumCost < HyperDouble.Zero)
                throw new ArgumentOutOfRangeException(nameof(baseTaskiumCost), "Taskium cost cannot be negative.");
            if (double.IsNaN(costScalingMultiplier) || double.IsInfinity(costScalingMultiplier) || costScalingMultiplier <= 0.0)
                throw new ArgumentOutOfRangeException(nameof(costScalingMultiplier), "Cost scaling must be finite and positive.");
            if (double.IsNaN(baseDurationSeconds) || double.IsInfinity(baseDurationSeconds) || baseDurationSeconds <= 0.0)
                throw new ArgumentOutOfRangeException(nameof(baseDurationSeconds), "Research duration must be finite and positive.");
            if (double.IsNaN(durationScalingMultiplier) || double.IsInfinity(durationScalingMultiplier) || durationScalingMultiplier <= 0.0)
                throw new ArgumentOutOfRangeException(nameof(durationScalingMultiplier), "Duration scaling must be finite and positive.");
            if (!Enum.IsDefined(typeof(ResearchBonusType), bonusType))
                throw new ArgumentOutOfRangeException(nameof(bonusType));
            if (double.IsNaN(bonusPerTier) || double.IsInfinity(bonusPerTier))
                throw new ArgumentOutOfRangeException(nameof(bonusPerTier), "Tier bonuses must be finite.");

            TopicId = topicId;
            Name = name;
            MaxTier = maxTier;
            BaseTaskiumCost = baseTaskiumCost;
            CostScalingMultiplier = costScalingMultiplier;
            BaseDurationSeconds = baseDurationSeconds;
            DurationScalingMultiplier = durationScalingMultiplier;
            BonusType = bonusType;
            BonusPerTier = bonusPerTier;
        }
    }

    public sealed class ActiveResearchJob
    {
        public string TopicId { get; }
        public HyperDouble SpentTaskium { get; }
        public double TotalDurationSeconds { get; }
        public double ElapsedSeconds { get; private set; }

        internal ActiveResearchJob(string topicId, HyperDouble spentTaskium, double totalDurationSeconds)
        {
            TopicId = topicId;
            SpentTaskium = spentTaskium;
            TotalDurationSeconds = totalDurationSeconds;
        }

        internal void Advance(double deltaSeconds)
        {
            double updatedElapsedSeconds = ElapsedSeconds + deltaSeconds;
            if (double.IsInfinity(updatedElapsedSeconds))
                throw new OverflowException("Elapsed research time exceeds the supported range.");

            ElapsedSeconds = updatedElapsedSeconds;
        }

        internal void RestoreElapsedSeconds(double elapsedSeconds)
        {
            if (double.IsNaN(elapsedSeconds) || double.IsInfinity(elapsedSeconds))
                throw new ArgumentOutOfRangeException(nameof(elapsedSeconds));
            ElapsedSeconds = Math.Max(0.0, Math.Min(TotalDurationSeconds, elapsedSeconds));
        }
    }

    public sealed class LibraryResearchModel
    {
        public const int UnlockFloor = 501;
        public const int BiomesPerCodexMilestone = 5;
        public const double CodexMultiplierPerMilestone = 1.15;
        public const double LoreMultiplierPerEntry = 1.05;

        private readonly Dictionary<string, ResearchTopicDefinition> _topicDefinitions =
            new Dictionary<string, ResearchTopicDefinition>(StringComparer.Ordinal);
        private readonly Dictionary<string, int> _completedTiers = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly HashSet<string> _discoveredBiomes = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _unlockedLoreEntries = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<ResearchBonusType, double> _totalBonuses = new Dictionary<ResearchBonusType, double>();
        private bool _statCacheDirty = true;

        public int HighestPassedFloor { get; private set; }
        public bool IsUnlocked => HighestPassedFloor >= UnlockFloor;
        public int DiscoveredBiomeCount => _discoveredBiomes.Count;
        public int UnlockedLoreEntryCount => _unlockedLoreEntries.Count;
        public ActiveResearchJob ActiveResearch { get; private set; }

        public LibraryResearchModel(int highestPassedFloor = UnlockFloor)
        {
            HighestPassedFloor = Math.Max(0, highestPassedFloor);
            foreach (ResearchBonusType bonusType in Enum.GetValues(typeof(ResearchBonusType)))
                _totalBonuses.Add(bonusType, 0.0);
        }

        public void SetHighestPassedFloor(int floor)
        {
            HighestPassedFloor = Math.Max(HighestPassedFloor, Math.Max(0, floor));
        }

        public void RegisterTopic(ResearchTopicDefinition definition)
        {
            if (definition == null)
                throw new ArgumentNullException(nameof(definition));

            if (_completedTiers.TryGetValue(definition.TopicId, out int currentTier) && currentTier > definition.MaxTier)
                throw new ArgumentException("The replacement definition cannot have a maximum tier below the topic's completed tier.", nameof(definition));

            _topicDefinitions[definition.TopicId] = definition;
            if (!_completedTiers.ContainsKey(definition.TopicId))
                _completedTiers.Add(definition.TopicId, 0);
            _statCacheDirty = true;
        }

        public ResearchTopicDefinition GetTopicDefinition(string topicId)
        {
            if (string.IsNullOrWhiteSpace(topicId))
                return null;

            _topicDefinitions.TryGetValue(topicId, out ResearchTopicDefinition definition);
            return definition;
        }

        public int GetCompletedTier(string topicId)
        {
            if (string.IsNullOrWhiteSpace(topicId))
                return 0;

            return _completedTiers.TryGetValue(topicId, out int tier) ? tier : 0;
        }

        public HyperDouble GetNextResearchCost(string topicId)
        {
            if (!_topicDefinitions.TryGetValue(topicId ?? string.Empty, out ResearchTopicDefinition definition))
                return HyperDouble.Zero;

            int currentTier = GetCompletedTier(topicId);
            if (currentTier >= definition.MaxTier)
                return HyperDouble.Zero;

            return definition.BaseTaskiumCost * Power(definition.CostScalingMultiplier, currentTier);
        }

        public double GetNextResearchDurationSeconds(string topicId)
        {
            if (!_topicDefinitions.TryGetValue(topicId ?? string.Empty, out ResearchTopicDefinition definition))
                return 0.0;

            int currentTier = GetCompletedTier(topicId);
            if (currentTier >= definition.MaxTier)
                return 0.0;

            double duration = definition.BaseDurationSeconds * Math.Pow(definition.DurationScalingMultiplier, currentTier);
            if (double.IsInfinity(duration) || double.IsNaN(duration))
                throw new OverflowException("The next research duration exceeds the supported range.");
            return duration;
        }

        public bool StartResearch(string topicId, CurrencyWallet wallet)
        {
            if (wallet == null)
                throw new ArgumentNullException(nameof(wallet));
            if (!IsUnlocked || string.IsNullOrWhiteSpace(topicId) || ActiveResearch != null ||
                !_topicDefinitions.TryGetValue(topicId, out ResearchTopicDefinition definition))
                return false;

            int currentTier = GetCompletedTier(topicId);
            if (currentTier >= definition.MaxTier)
                return false;

            HyperDouble cost = GetNextResearchCost(topicId);
            double durationSeconds = GetNextResearchDurationSeconds(topicId);
            if (!wallet.TrySpend(CurrencyType.Taskium, cost))
                return false;

            ActiveResearch = new ActiveResearchJob(topicId, cost, durationSeconds);
            return true;
        }

        public void TickResearch(double deltaSeconds)
        {
            if (double.IsNaN(deltaSeconds) || double.IsInfinity(deltaSeconds) || deltaSeconds < 0.0)
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), "Elapsed time must be finite and nonnegative.");
            if (ActiveResearch == null || deltaSeconds == 0.0)
                return;

            ActiveResearch.Advance(deltaSeconds);
            if (ActiveResearch.ElapsedSeconds < ActiveResearch.TotalDurationSeconds)
                return;

            string topicId = ActiveResearch.TopicId;
            _completedTiers[topicId]++;
            ActiveResearch = null;
            _statCacheDirty = true;
        }

        public bool CancelResearch(CurrencyWallet wallet, double refundRatio = 0.5)
        {
            if (wallet == null)
                throw new ArgumentNullException(nameof(wallet));
            if (double.IsNaN(refundRatio) || double.IsInfinity(refundRatio) || refundRatio < 0.0 || refundRatio > 1.0)
                throw new ArgumentOutOfRangeException(nameof(refundRatio), "Refund ratio must be between zero and one.");
            if (ActiveResearch == null)
                return false;

            HyperDouble refund = ActiveResearch.SpentTaskium * refundRatio;
            ActiveResearch = null;
            wallet.Add(CurrencyType.Taskium, refund);
            return true;
        }

        public bool RecordBiomeDiscovered(string biomeId)
        {
            if (string.IsNullOrWhiteSpace(biomeId))
                throw new ArgumentException("A discovered biome must have an ID.", nameof(biomeId));

            return _discoveredBiomes.Add(biomeId);
        }

        public HyperDouble GetCodexMultiplier()
        {
            return Power(CodexMultiplierPerMilestone, DiscoveredBiomeCount / BiomesPerCodexMilestone);
        }

        public List<KeyValuePair<string, int>> CaptureCompletedTiers()
        {
            return new List<KeyValuePair<string, int>>(_completedTiers);
        }

        public List<string> CaptureDiscoveredBiomes()
        {
            return new List<string>(_discoveredBiomes);
        }

        public List<string> CaptureUnlockedLoreEntries()
        {
            return new List<string>(_unlockedLoreEntries);
        }

        public void RestoreState(int highestPassedFloor, IEnumerable<KeyValuePair<string, int>> completedTiers,
            IEnumerable<string> discoveredBiomes, IEnumerable<string> unlockedLoreEntries,
            string activeTopicId, HyperDouble spentTaskium, double totalDurationSeconds, double elapsedSeconds)
        {
            HighestPassedFloor = Math.Max(0, highestPassedFloor);
            foreach (string topicId in new List<string>(_completedTiers.Keys))
                _completedTiers[topicId] = 0;
            if (completedTiers != null)
            {
                foreach (KeyValuePair<string, int> entry in completedTiers)
                {
                    if (_topicDefinitions.TryGetValue(entry.Key, out ResearchTopicDefinition definition))
                        _completedTiers[entry.Key] = Math.Max(0, Math.Min(definition.MaxTier, entry.Value));
                }
            }
            _discoveredBiomes.Clear();
            if (discoveredBiomes != null)
                foreach (string id in discoveredBiomes) if (!string.IsNullOrWhiteSpace(id)) _discoveredBiomes.Add(id);
            _unlockedLoreEntries.Clear();
            if (unlockedLoreEntries != null)
                foreach (string id in unlockedLoreEntries) if (!string.IsNullOrWhiteSpace(id)) _unlockedLoreEntries.Add(id);

            ActiveResearch = null;
            if (!string.IsNullOrWhiteSpace(activeTopicId) && _topicDefinitions.ContainsKey(activeTopicId) &&
                totalDurationSeconds > 0.0 && !double.IsNaN(totalDurationSeconds) && !double.IsInfinity(totalDurationSeconds))
            {
                ActiveResearch = new ActiveResearchJob(activeTopicId,
                    spentTaskium.Sign < 0 ? HyperDouble.Zero : spentTaskium, totalDurationSeconds);
                ActiveResearch.RestoreElapsedSeconds(elapsedSeconds);
            }
            _statCacheDirty = true;
        }

        public bool UnlockLoreEntry(string loreId, CurrencyWallet wallet, HyperDouble taskiumCost)
        {
            if (wallet == null)
                throw new ArgumentNullException(nameof(wallet));
            if (string.IsNullOrWhiteSpace(loreId))
                throw new ArgumentException("A lore entry must have an ID.", nameof(loreId));
            if (taskiumCost < HyperDouble.Zero)
                throw new ArgumentOutOfRangeException(nameof(taskiumCost), "Taskium cost cannot be negative.");
            if (_unlockedLoreEntries.Contains(loreId) || !wallet.TrySpend(CurrencyType.Taskium, taskiumCost))
                return false;

            _unlockedLoreEntries.Add(loreId);
            return true;
        }

        public HyperDouble GetLoreBonusMultiplier()
        {
            return Power(LoreMultiplierPerEntry, UnlockedLoreEntryCount);
        }

        public double GetTotalResearchBonus(ResearchBonusType type)
        {
            if (type < ResearchBonusType.DpsMultiplier || type > ResearchBonusType.OfflineCapHours)
                throw new ArgumentOutOfRangeException(nameof(type));
            if (_statCacheDirty)
                RebuildStatCache();

            return _totalBonuses[type];
        }

        private void RebuildStatCache()
        {
            foreach (ResearchBonusType type in Enum.GetValues(typeof(ResearchBonusType)))
                _totalBonuses[type] = 0.0;

            foreach (KeyValuePair<string, int> entry in _completedTiers)
            {
                if (entry.Value == 0)
                    continue;

                ResearchTopicDefinition definition = _topicDefinitions[entry.Key];
                _totalBonuses[definition.BonusType] += entry.Value * definition.BonusPerTier;
            }

            _statCacheDirty = false;
        }

        private static HyperDouble Power(double value, int exponent)
        {
            HyperDouble result = HyperDouble.One;
            HyperDouble factor = (HyperDouble)value;
            while (exponent > 0)
            {
                if ((exponent & 1) != 0)
                    result *= factor;
                exponent >>= 1;
                if (exponent > 0)
                    factor *= factor;
            }

            return result;
        }
    }
}
