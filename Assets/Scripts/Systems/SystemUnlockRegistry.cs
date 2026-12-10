using System;
using System.Collections.Generic;
using CosmicOre.Numbers;

namespace CosmicOre.Systems
{
    public enum CosmicFeature
    {
        MiningCore = 0,
        DailyRewards = 1,
        LuckyWheel = 2,
        Awakening = 3,
        Tasks = 4,
        PassiveSkillTree = 5,
        TradingPost = 6,
        FloatingGoldCrystals = 7,
        CharacterAndEquipment = 8,
        TheSmith = 9,
        WorkersAndRefining = 10,
        TheLibrary = 11,
        Dungeons = 12,
        Pets = 13,
        Golems = 14,
        RelicsAndArtifacts = 15,
        TheAbyss = 16
    }

    public readonly struct FeatureGateDefinition
    {
        public CosmicFeature Feature { get; }
        public string DisplayName { get; }
        public HyperDouble RequiredFloor { get; }

        public FeatureGateDefinition(CosmicFeature feature, string displayName, HyperDouble requiredFloor)
        {
            Feature = feature;
            DisplayName = displayName;
            RequiredFloor = requiredFloor;
        }
    }

    public sealed class SystemUnlockRegistry
    {
        private static readonly FeatureGateDefinition[] OrderedGates =
        {
            new FeatureGateDefinition(CosmicFeature.MiningCore, "Mining Core", 1),
            new FeatureGateDefinition(CosmicFeature.DailyRewards, "Daily Rewards", 25),
            new FeatureGateDefinition(CosmicFeature.LuckyWheel, "Lucky Wheel", 75),
            new FeatureGateDefinition(CosmicFeature.Awakening, "Awakening", 100),
            new FeatureGateDefinition(CosmicFeature.Tasks, "Tasks & Bounties", 101),
            new FeatureGateDefinition(CosmicFeature.PassiveSkillTree, "Passive Skill Tree", 125),
            new FeatureGateDefinition(CosmicFeature.TradingPost, "Trading Post", 150),
            new FeatureGateDefinition(CosmicFeature.FloatingGoldCrystals, "Floating Gold Crystals", 200),
            new FeatureGateDefinition(CosmicFeature.CharacterAndEquipment, "Character & Equipment", 201),
            new FeatureGateDefinition(CosmicFeature.TheSmith, "The Smith", 301),
            new FeatureGateDefinition(CosmicFeature.WorkersAndRefining, "Workers & Dust Refining", 401),
            new FeatureGateDefinition(CosmicFeature.TheLibrary, "The Library", 501),
            new FeatureGateDefinition(CosmicFeature.Dungeons, "Dungeons", 601),
            new FeatureGateDefinition(CosmicFeature.Pets, "Pets", 701),
            new FeatureGateDefinition(CosmicFeature.Golems, "Golems", 801),
            new FeatureGateDefinition(CosmicFeature.RelicsAndArtifacts, "Relics & Artifacts", 901),
            new FeatureGateDefinition(CosmicFeature.TheAbyss, "The Abyss", 1001)
        };

        private static readonly Dictionary<CosmicFeature, FeatureGateDefinition> GateLookup;

        static SystemUnlockRegistry()
        {
            GateLookup = new Dictionary<CosmicFeature, FeatureGateDefinition>(OrderedGates.Length);
            for (int i = 0; i < OrderedGates.Length; i++)
            {
                GateLookup[OrderedGates[i].Feature] = OrderedGates[i];
            }
        }

        public IReadOnlyList<FeatureGateDefinition> AllGates => OrderedGates;

        public HyperDouble GetRequiredFloor(CosmicFeature feature)
        {
            return GateLookup.TryGetValue(feature, out var gate) ? gate.RequiredFloor : 1;
        }

        public string GetDisplayName(CosmicFeature feature)
        {
            return GateLookup.TryGetValue(feature, out var gate) ? gate.DisplayName : feature.ToString();
        }

        public bool IsUnlocked(CosmicFeature feature, HyperDouble highestUnlockedFloor)
        {
            if (!GateLookup.TryGetValue(feature, out var gate))
                return true;

            return highestUnlockedFloor >= gate.RequiredFloor;
        }

        public bool IsUnlocked(CosmicFeature feature, MiningLoopState miningState)
        {
            if (miningState == null) throw new ArgumentNullException(nameof(miningState));
            return IsUnlocked(feature, miningState.ExactHighestUnlockedFloor);
        }

        public bool TryGetNextLockedFeature(HyperDouble highestUnlockedFloor, out FeatureGateDefinition nextGate)
        {
            for (int i = 0; i < OrderedGates.Length; i++)
            {
                if (highestUnlockedFloor < OrderedGates[i].RequiredFloor)
                {
                    nextGate = OrderedGates[i];
                    return true;
                }
            }

            nextGate = default;
            return false;
        }
    }
}
