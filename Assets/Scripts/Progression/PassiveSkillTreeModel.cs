using System;
using System.Collections.Generic;
using CosmicOre.Numbers;

namespace CosmicOre.Progression
{
    public enum PassiveSkillBranch
    {
        MiningPower,
        CriticalMastery,
        CosmicFortune,
        Automation
    }

    public enum PassiveStatType
    {
        MiningPower,
        CriticalChance,
        CriticalDamage,
        CosmicFortune,
        AutomationSpeed
    }

    public sealed class PassiveSkillNodeDefinition
    {
        public string NodeId { get; }
        public string Name { get; }
        public PassiveSkillBranch Branch { get; }
        public int MaxRank { get; }
        public HyperDouble BaseSkillStoneCost { get; }
        public double CostScalingMultiplier { get; }
        public string PrerequisiteNodeId { get; }
        public int RequiredPrerequisiteRank { get; }
        public PassiveStatType StatType { get; }
        public double BonusPerRank { get; }

        public PassiveSkillNodeDefinition(
            string nodeId,
            string name,
            PassiveSkillBranch branch,
            int maxRank,
            HyperDouble baseSkillStoneCost,
            double costScalingMultiplier,
            string prerequisiteNodeId,
            int requiredPrerequisiteRank,
            PassiveStatType statType,
            double bonusPerRank)
        {
            if (string.IsNullOrWhiteSpace(nodeId))
                throw new ArgumentException("A passive skill node must have an ID.", nameof(nodeId));
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("A passive skill node must have a name.", nameof(name));
            if (!Enum.IsDefined(typeof(PassiveSkillBranch), branch))
                throw new ArgumentOutOfRangeException(nameof(branch));
            if (maxRank < 1)
                throw new ArgumentOutOfRangeException(nameof(maxRank), "Maximum rank must be at least one.");
            if (baseSkillStoneCost < HyperDouble.Zero)
                throw new ArgumentOutOfRangeException(nameof(baseSkillStoneCost), "Skill Stone cost cannot be negative.");
            if (double.IsNaN(costScalingMultiplier) || double.IsInfinity(costScalingMultiplier) || costScalingMultiplier <= 0.0)
                throw new ArgumentOutOfRangeException(nameof(costScalingMultiplier), "Cost scaling must be finite and positive.");
            if (!Enum.IsDefined(typeof(PassiveStatType), statType))
                throw new ArgumentOutOfRangeException(nameof(statType));
            if (double.IsNaN(bonusPerRank) || double.IsInfinity(bonusPerRank))
                throw new ArgumentOutOfRangeException(nameof(bonusPerRank), "Rank bonuses must be finite.");

            string prerequisite = string.IsNullOrWhiteSpace(prerequisiteNodeId) ? null : prerequisiteNodeId;
            if (prerequisite == null)
            {
                if (requiredPrerequisiteRank != 0)
                    throw new ArgumentOutOfRangeException(nameof(requiredPrerequisiteRank), "Root nodes must not require a prerequisite rank.");
            }
            else if (requiredPrerequisiteRank < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(requiredPrerequisiteRank), "Prerequisite nodes must require at least rank one.");
            }

            NodeId = nodeId;
            Name = name;
            Branch = branch;
            MaxRank = maxRank;
            BaseSkillStoneCost = baseSkillStoneCost;
            CostScalingMultiplier = costScalingMultiplier;
            PrerequisiteNodeId = prerequisite;
            RequiredPrerequisiteRank = requiredPrerequisiteRank;
            StatType = statType;
            BonusPerRank = bonusPerRank;
        }
    }

    public sealed class PassiveSkillTreeModel
    {
        public const int UnlockFloor = 125;

        private readonly Dictionary<string, PassiveSkillNodeDefinition> _nodeDefinitions =
            new Dictionary<string, PassiveSkillNodeDefinition>(StringComparer.Ordinal);
        private readonly Dictionary<string, int> _nodeRanks = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly Dictionary<PassiveStatType, double> _totalBonuses = new Dictionary<PassiveStatType, double>();
        private bool _statCacheDirty = true;

        public int HighestPassedFloor { get; private set; }
        public bool IsUnlocked => HighestPassedFloor >= UnlockFloor;

        public PassiveSkillTreeModel(int highestPassedFloor = UnlockFloor)
        {
            HighestPassedFloor = Math.Max(0, highestPassedFloor);
        }

        public void SetHighestPassedFloor(int floor)
        {
            HighestPassedFloor = Math.Max(HighestPassedFloor, Math.Max(0, floor));
        }

        public void RegisterNode(PassiveSkillNodeDefinition definition)
        {
            if (definition == null)
                throw new ArgumentNullException(nameof(definition));

            if (_nodeRanks.TryGetValue(definition.NodeId, out int currentRank) && currentRank > definition.MaxRank)
                throw new ArgumentException("The replacement definition cannot have a maximum rank below the node's allocated rank.", nameof(definition));

            _nodeDefinitions[definition.NodeId] = definition;
            if (!_nodeRanks.ContainsKey(definition.NodeId))
                _nodeRanks.Add(definition.NodeId, 0);
            _statCacheDirty = true;
        }

        public PassiveSkillNodeDefinition GetNodeDefinition(string nodeId)
        {
            if (string.IsNullOrWhiteSpace(nodeId))
                return null;

            _nodeDefinitions.TryGetValue(nodeId, out PassiveSkillNodeDefinition definition);
            return definition;
        }

        public bool TryGetNodeDefinition(string nodeId, out PassiveSkillNodeDefinition definition)
        {
            if (string.IsNullOrWhiteSpace(nodeId))
            {
                definition = null;
                return false;
            }

            return _nodeDefinitions.TryGetValue(nodeId, out definition);
        }

        public int GetNodeRank(string nodeId)
        {
            if (string.IsNullOrWhiteSpace(nodeId))
                return 0;

            return _nodeRanks.TryGetValue(nodeId, out int rank) ? rank : 0;
        }

        public HyperDouble GetNextRankCost(string nodeId)
        {
            if (!_nodeDefinitions.TryGetValue(nodeId ?? string.Empty, out PassiveSkillNodeDefinition definition))
                return HyperDouble.Zero;

            int currentRank = GetNodeRank(nodeId);
            if (currentRank >= definition.MaxRank)
                return HyperDouble.Zero;

            return definition.BaseSkillStoneCost * Power(definition.CostScalingMultiplier, currentRank);
        }

        public bool CanAllocateNode(string nodeId, CurrencyWallet wallet)
        {
            if (wallet == null)
                throw new ArgumentNullException(nameof(wallet));
            if (!IsUnlocked || string.IsNullOrWhiteSpace(nodeId) ||
                !_nodeDefinitions.TryGetValue(nodeId, out PassiveSkillNodeDefinition definition))
                return false;

            int currentRank = GetNodeRank(nodeId);
            if (currentRank >= definition.MaxRank)
                return false;

            if (definition.PrerequisiteNodeId != null &&
                GetNodeRank(definition.PrerequisiteNodeId) < definition.RequiredPrerequisiteRank)
                return false;

            return wallet.CanAfford(CurrencyType.SkillStones, GetNextRankCost(nodeId));
        }

        public bool AllocateNode(string nodeId, CurrencyWallet wallet)
        {
            if (wallet == null)
                throw new ArgumentNullException(nameof(wallet));
            if (!CanAllocateNode(nodeId, wallet))
                return false;

            HyperDouble cost = GetNextRankCost(nodeId);
            if (!wallet.TrySpend(CurrencyType.SkillStones, cost))
                return false;

            _nodeRanks[nodeId]++;
            _statCacheDirty = true;
            return true;
        }

        public void ResetTree(CurrencyWallet wallet)
        {
            if (wallet == null)
                throw new ArgumentNullException(nameof(wallet));

            HyperDouble refund = HyperDouble.Zero;
            foreach (KeyValuePair<string, int> entry in _nodeRanks)
            {
                if (entry.Value == 0)
                    continue;

                PassiveSkillNodeDefinition definition = _nodeDefinitions[entry.Key];
                for (int rank = 0; rank < entry.Value; rank++)
                    refund += definition.BaseSkillStoneCost * Power(definition.CostScalingMultiplier, rank);
            }

            foreach (KeyValuePair<string, PassiveSkillNodeDefinition> entry in _nodeDefinitions)
                _nodeRanks[entry.Key] = 0;

            _statCacheDirty = true;
            wallet.Add(CurrencyType.SkillStones, refund);
        }

        public double GetTotalBonus(PassiveStatType statType)
        {
            if (_statCacheDirty)
                RebuildStatCache();

            return _totalBonuses.TryGetValue(statType, out double total) ? total : 0.0;
        }

        private void RebuildStatCache()
        {
            _totalBonuses.Clear();
            foreach (KeyValuePair<string, int> entry in _nodeRanks)
            {
                if (entry.Value == 0)
                    continue;

                PassiveSkillNodeDefinition definition = _nodeDefinitions[entry.Key];
                double current = _totalBonuses.TryGetValue(definition.StatType, out double value) ? value : 0.0;
                _totalBonuses[definition.StatType] = current + entry.Value * definition.BonusPerRank;
            }

            _statCacheDirty = false;
        }

        public List<KeyValuePair<string, int>> CaptureNodeRanks()
        {
            return new List<KeyValuePair<string, int>>(_nodeRanks);
        }

        public void RestoreState(int highestPassedFloor, IEnumerable<KeyValuePair<string, int>> nodeRanks)
        {
            HighestPassedFloor = Math.Max(0, highestPassedFloor);
            foreach (string nodeId in new List<string>(_nodeRanks.Keys))
                _nodeRanks[nodeId] = 0;
            if (nodeRanks != null)
            {
                foreach (KeyValuePair<string, int> entry in nodeRanks)
                {
                    if (_nodeDefinitions.TryGetValue(entry.Key, out PassiveSkillNodeDefinition definition))
                        _nodeRanks[entry.Key] = Math.Max(0, Math.Min(definition.MaxRank, entry.Value));
                }
            }
            _statCacheDirty = true;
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
