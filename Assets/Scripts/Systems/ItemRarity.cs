using System;
using System.Collections.Generic;
using CosmicOre.Numbers;

namespace CosmicOre.Systems
{
    public readonly struct RarityDefinition
    {
        public int TierIndex { get; }
        public int BandIndex { get; }
        public int RequiredPrestigeLayer { get; }
        public string DisplayName { get; }
        public string HexColor { get; }
        public HyperDouble StatMultiplier { get; }
        public double BaseDropWeight { get; }

        public RarityDefinition(
            int tierIndex,
            int bandIndex,
            int requiredPrestigeLayer,
            string displayName,
            string hexColor,
            HyperDouble statMultiplier,
            double baseDropWeight)
        {
            TierIndex = tierIndex;
            BandIndex = bandIndex;
            RequiredPrestigeLayer = requiredPrestigeLayer;
            DisplayName = displayName;
            HexColor = hexColor;
            StatMultiplier = statMultiplier;
            BaseDropWeight = baseDropWeight;
        }
    }

    public static class ItemRarity
    {
        public const int BaseTierCount = 3;
        public const int TiersPerPrestigeLayer = 3;
        public const int MaxPrestigeLayerBands = 250;
        public const int TotalTierCount = BaseTierCount + (MaxPrestigeLayerBands * TiersPerPrestigeLayer); // 753

        private static readonly string[] HandcraftedNames =
        {
            "Common", "Uncommon", "Rare",
            "Epic", "Legendary", "Mythic",
            "Ancient", "Relic", "Celestial",
            "Astral", "Cosmic", "Ethereal",
            "Primordial", "Omniversal", "Singularity",
            "Transcendent", "Voidforged", "Starborn",
            "Nebular", "Solaris", "Lunaris",
            "Eclipse", "Supernova", "Quasar",
            "Pulsar", "Magnetar", "Hypernova",
            "Dimensional", "Riftborn", "Chronos",
            "Aetherial", "Arcane", "Eldritch",
            "Abyssal", "Nether", "Oblivion",
            "Radiant", "Seraphic", "Divine",
            "Ascendant", "Empyrean", "Paragon",
            "Sovereign", "Imperial", "Majestic",
            "Titan", "Colossal", "Leviathan",
            "Quantum", "Tachyon", "Zero-Point",
            "Graviton", "Dark-Matter", "Antimatter",
            "Continuum", "Paradox", "Infinity",
            "Genesis", "Exodus", "Apocalypse",
            "Harbinger", "Vanguard", "Catalyst",
            "Nexus", "Vortex", "Maelstrom",
            "Zenith", "Apex", "Pinnacle",
            "Mythos", "Eternity", "Timeless",
            "Creator", "Architect", "Omni-Core",
            "True-Cosmic", "Absolute", "Omega",
            "Hyper-Omega", "Ultra-Cosmic", "Meta-Singularity",
            "Exotic", "Subatomic", "Planck-Scale",
            "Boson", "Fermion", "Quark-Star",
            "Neutronium", "Strangelet", "Monopole",
            "Wormhole", "Tesseract", "Hypercube",
            "Multiversal", "Megaversal", "Xenoversal",
            "Hyperversal", "Outerversal", "Boundless",
            "Astral-Lord", "Star-Weaver", "World-Shaper",
            "Aether-Crown", "Void-Sovereign", "Reality-Bender",
            "Time-Lord", "Fate-Forged", "Destiny-Core",
            "Prismatic", "Chromatic", "Iridescent",
            "Luminous", "Halcyon", "Elysian",
            "Valiant", "Exalted", "Sublime",
            "Trans-Finite", "Aleph-Null", "Aleph-One",
            "Cardinal", "Ordinal", "Inaccessible",
            "Mahlo", "Compact", "Measurable",
            "Woodin", "Supercompact", "Extendible",
            "Vopenka", "Rank-Into-Rank", "Reinhardt",
            "Berkeley", "Absolute-Infinity", "Cantor-Crown",
            "Axiom", "Theorem", "Proof-Forged",
            "Genesis-Prime", "Alpha-Origin", "Omega-Point",
            "Cosmogon", "Demiurge", "Pantheon",
            "Apotheosis", "Nirvana", "Transcendence-Max",
            "Celestial-Apex", "Hyper-Eternity", "Primeval-Core",
            "Final-Horizon", "True-Absolute", "Ultimate-Omega"
        };

        private static readonly string[] ProceduralPrefixes =
        {
            "Hyper", "Ultra", "Meta", "Omni", "Trans",
            "Proto", "Neo", "Apex", "Zenith", "Prime",
            "Astral", "Void", "Quantum", "Chrono", "Aether",
            "Solar", "Stellar", "Galactic", "Cosmic", "Eternal"
        };

        private static readonly string[] ProceduralRoots =
        {
            "Singularity", "Infinity", "Paradox", "Continuum", "Horizon",
            "Vortex", "Nexus", "Genesis", "Sovereign", "Paragon",
            "Leviathan", "Seraph", "Titan", "Oracle", "Monolith",
            "Crucible", "Sanctum", "Dimension", "Reality", "Eternity"
        };
        private static readonly string[] BandPalette =
        {
            "#B0B7C3", "#4ADE80", "#38BDF8",
            "#A855F7", "#F59E0B", "#EF4444",
            "#D97706", "#14B8A6", "#60A5FA",
            "#818CF8", "#E879F9", "#2DD4BF",
            "#FB7185", "#FACC15", "#C084FC",
            "#F472B6", "#34D399", "#22D3EE",
            "#FB923C", "#A3E635", "#F87171",
            "#C084FC", "#FBBF24", "#FFFFFF"
        };

        private static readonly RarityDefinition[] AllDefinitions;

        static ItemRarity()
        {
            AllDefinitions = new RarityDefinition[TotalTierCount];

            // Geometric stat scaling: 1.55x per rarity tier across all 753 tiers (uses HyperDouble safely)
            HyperDouble currentMultiplier = 1.0;
            HyperDouble stepGrowth = 1.55;

            for (int i = 0; i < TotalTierCount; i++)
            {
                int bandIndex = i / TiersPerPrestigeLayer;
                int requiredLayer = bandIndex;
                string name = GenerateTierName(i);
                string color = BandPalette[i % BandPalette.Length];

                double dropWeight = 100000.0 * Math.Pow(0.72, Math.Min(i, 500));

                AllDefinitions[i] = new RarityDefinition(
                    tierIndex: i,
                    bandIndex: bandIndex,
                    requiredPrestigeLayer: requiredLayer,
                    displayName: name,
                    hexColor: color,
                    statMultiplier: currentMultiplier,
                    baseDropWeight: dropWeight);

                currentMultiplier *= stepGrowth;
            }
        }

        private static string GenerateTierName(int tierIndex)
        {
            if (tierIndex < HandcraftedNames.Length)
                return HandcraftedNames[tierIndex].Trim();

            int offset = tierIndex - HandcraftedNames.Length;
            int prefixCount = ProceduralPrefixes.Length;
            int rootCount = ProceduralRoots.Length;
            int comboCount = prefixCount * rootCount;

            int cycle = (offset / comboCount) + 1;
            int comboIndex = offset % comboCount;
            string prefix = ProceduralPrefixes[comboIndex / rootCount];
            string root = ProceduralRoots[comboIndex % rootCount];

            return cycle == 1 ? $"{prefix}-{root}" : $"{prefix}-{root} +{cycle - 1}";
        }

        public static IReadOnlyList<RarityDefinition> AllTiers => AllDefinitions;

        public static RarityDefinition GetDefinition(int tierIndex)
        {
            if (tierIndex < 0) tierIndex = 0;
            if (tierIndex >= TotalTierCount) tierIndex = TotalTierCount - 1;
            return AllDefinitions[tierIndex];
        }

        public static HyperDouble GetStatMultiplier(int tierIndex) => GetDefinition(tierIndex).StatMultiplier;

        public static string GetHexColor(int tierIndex) => GetDefinition(tierIndex).HexColor;

        public static string GetDisplayName(int tierIndex) => GetDefinition(tierIndex).DisplayName;

        public static int GetUnlockedTierCount(int highestUnlockedPrestigeLayer)
        {
            int clampedLayer = Math.Max(0, Math.Min(MaxPrestigeLayerBands, highestUnlockedPrestigeLayer));
            return BaseTierCount + (clampedLayer * TiersPerPrestigeLayer);
        }

        public static int GetMaxUnlockedTierIndex(int highestUnlockedPrestigeLayer)
        {
            return GetUnlockedTierCount(highestUnlockedPrestigeLayer) - 1;
        }

        public static bool IsTierUnlocked(int tierIndex, int highestUnlockedPrestigeLayer)
        {
            if (tierIndex < 0 || tierIndex >= TotalTierCount)
                return false;

            return tierIndex <= GetMaxUnlockedTierIndex(highestUnlockedPrestigeLayer);
        }

        public static int RollRarityTier(
            Random rng,
            int highestUnlockedPrestigeLayer,
            int minTierIndex = 0,
            int maxTierCapIndex = TotalTierCount - 1,
            double luckMultiplier = 1.0)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));

            int unlockedMax = GetMaxUnlockedTierIndex(highestUnlockedPrestigeLayer);
            int effectiveMax = Math.Min(unlockedMax, Math.Min(TotalTierCount - 1, maxTierCapIndex));
            int effectiveMin = Math.Max(0, Math.Min(minTierIndex, effectiveMax));

            if (effectiveMin >= effectiveMax)
                return effectiveMin;

            double clampedLuck = Math.Max(0.1, luckMultiplier);
            double totalWeight = 0.0;
            Span<double> weights = stackalloc double[TotalTierCount];

            for (int i = effectiveMin; i <= effectiveMax; i++)
            {
                double luckFactor = Math.Pow(clampedLuck, Math.Min(40, i - effectiveMin) * 0.15);
                double w = AllDefinitions[i].BaseDropWeight * luckFactor;
                weights[i] = w;
                totalWeight += w;
            }

            double roll = rng.NextDouble() * totalWeight;
            double cumulative = 0.0;

            for (int i = effectiveMin; i <= effectiveMax; i++)
            {
                cumulative += weights[i];
                if (roll <= cumulative)
                    return i;
            }

            return effectiveMax;
        }
    }
}
