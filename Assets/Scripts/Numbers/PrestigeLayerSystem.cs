using System;
using System.Collections.Generic;

namespace CosmicOre.Numbers
{
    public enum PrestigeUpgradeEffectType
    {
        ClickDamageMultiplier,
        DpsMultiplier,
        GoldMultiplier,
        CritMultiplierBonus,
        BossTimerExtension,
        PrestigeCurrencyMultiplier,
        StartingFloorBonus,      // Layer 0 (Awakening): +10 starting floors per level after reset
        ExtraFloorSkipChance,    // Layer 1 (Ascension): +2% double-floor advance chance per level
        MasteryXpMultiplier,     // Layer 2 (Transcendence): +25% Pickaxe Mastery XP per level
        CritChanceBonus          // Layer 3+ (Rebirth & higher): +1% Crit Chance per level
    }

    public readonly struct PrestigeUpgradeDefinition
    {
        public string Id { get; }
        public string Name { get; }
        public PrestigeUpgradeEffectType EffectType { get; }
        public HyperDouble BaseCost { get; }
        public double CostGrowthRate { get; }
        public double BonusPerLevel { get; }
        public int MaxLevel { get; } // 0 = unlimited

        public PrestigeUpgradeDefinition(
            string id,
            string name,
            PrestigeUpgradeEffectType effectType,
            HyperDouble baseCost,
            double costGrowthRate,
            double bonusPerLevel,
            int maxLevel = 0)
        {
            Id = id;
            Name = name;
            EffectType = effectType;
            BaseCost = baseCost;
            CostGrowthRate = costGrowthRate;
            BonusPerLevel = bonusPerLevel;
            MaxLevel = maxLevel;
        }
    }

    public sealed class PrestigeLayerDefinition
    {
        public int LayerIndex { get; } // 0 to 249
        public string LayerName { get; }
        public string CurrencyName { get; }
        public HyperDouble UnlockFloor { get; }
        public IReadOnlyList<PrestigeUpgradeDefinition> Upgrades => _upgrades;

        private readonly PrestigeUpgradeDefinition[] _upgrades;

        public PrestigeLayerDefinition(
            int layerIndex,
            string layerName,
            string currencyName,
            HyperDouble unlockFloor,
            PrestigeUpgradeDefinition[] upgrades)
        {
            LayerIndex = layerIndex;
            LayerName = layerName;
            CurrencyName = currencyName;
            UnlockFloor = unlockFloor;
            _upgrades = upgrades ?? Array.Empty<PrestigeUpgradeDefinition>();
        }
    }

    public sealed class PrestigeLayerState
    {
        public PrestigeLayerDefinition Definition { get; }
        public HyperDouble CurrencyBalance { get; internal set; }
        public HyperDouble LifetimeCurrencyEarned { get; internal set; }
        public long PrestigeCount { get; internal set; }
        public int[] UpgradeLevels { get; }

        public PrestigeLayerState(PrestigeLayerDefinition definition)
        {
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
            CurrencyBalance = HyperDouble.Zero;
            LifetimeCurrencyEarned = HyperDouble.Zero;
            PrestigeCount = 0;
            UpgradeLevels = new int[definition.Upgrades.Count];
        }

        public void ResetForHigherPrestige()
        {
            CurrencyBalance = HyperDouble.Zero;
            Array.Clear(UpgradeLevels, 0, UpgradeLevels.Length);
        }
    }

    public readonly struct PrestigeGlobalBonuses
    {
        public HyperDouble ClickDamageMultiplier { get; }
        public HyperDouble DpsMultiplier { get; }
        public HyperDouble GoldMultiplier { get; }
        public double BonusCritMultiplier { get; }
        public double BossTimerExtensionSeconds { get; }
        public HyperDouble PrestigeCurrencyMultiplier { get; }
        public int StartingFloorBonus { get; }
        public double ExtraFloorSkipChance { get; }
        public HyperDouble MasteryXpMultiplier { get; }
        public double BonusCritChance { get; }

        public PrestigeGlobalBonuses(
            HyperDouble clickDamageMultiplier,
            HyperDouble dpsMultiplier,
            HyperDouble goldMultiplier,
            double bonusCritMultiplier,
            double bossTimerExtensionSeconds,
            HyperDouble prestigeCurrencyMultiplier,
            int startingFloorBonus = 0,
            double extraFloorSkipChance = 0.0,
            HyperDouble? masteryXpMultiplier = null,
            double bonusCritChance = 0.0)
        {
            ClickDamageMultiplier = clickDamageMultiplier;
            DpsMultiplier = dpsMultiplier;
            GoldMultiplier = goldMultiplier;
            BonusCritMultiplier = bonusCritMultiplier;
            BossTimerExtensionSeconds = bossTimerExtensionSeconds;
            PrestigeCurrencyMultiplier = prestigeCurrencyMultiplier;
            StartingFloorBonus = startingFloorBonus;
            ExtraFloorSkipChance = extraFloorSkipChance;
            MasteryXpMultiplier = masteryXpMultiplier ?? (HyperDouble)1.0;
            BonusCritChance = bonusCritChance;
        }
    }

    /// <summary>
    /// Data-driven 250-Layer Prestige Manager.
    /// Layer 0 (Awakening) unlocks at Floor 100 (10^2), Layer 1 (Ascension) at Floor 1,000 (10^3),
    /// adding a zero per tier up to Layer 249 at Floor 10^251.
    /// </summary>
    public class PrestigeLayerSystem
    {
        public const int TotalLayers = 250;

        private static readonly (string LayerName, string CurrencyName)[] DefaultTierNames =
        {
            // Layers 0-24 (Original 25 Layers)
            ("Awakening", "Essence"),
            ("Ascension", "Ascension Shards"),
            ("Transcendence", "Transcendence Dust"),
            ("Rebirth", "Rebirth Sparks"),
            ("Singularity", "Singularity Cores"),
            ("Supernova", "Supernova Embers"),
            ("Astral", "Astral Motes"),
            ("Celestial", "Celestial Pearls"),
            ("Ethereal", "Ethereal Wisps"),
            ("Cosmic", "Cosmic Relics"),
            ("Galactic", "Galactic Crowns"),
            ("Universal", "Universal Seeds"),
            ("Dimensional", "Dimensional Keys"),
            ("Quantum", "Quantum Flux"),
            ("Temporal", "Temporal Sands"),
            ("Void", "Void Fragments"),
            ("Primordial", "Primordial Runes"),
            ("Mythic", "Mythic Seals"),
            ("Sovereign", "Sovereign Crests"),
            ("Infinite", "Infinite Loops"),
            ("Omega", "Omega Sigils"),
            ("Zenith", "Zenith Orbs"),
            ("Apex", "Apex Prisms"),
            ("Genesis", "Genesis Sparks"),
            ("Eternity", "Eternity Stars"),

            // Layers 25-49 (Handcrafted Tiers)
            ("Hyperion", "Hyperion Shards"),
            ("Nebula", "Nebula Cores"),
            ("Pulsar", "Pulsar Hearts"),
            ("Quasar", "Quasar Beams"),
            ("Magnetar", "Magnetar Coils"),
            ("Chronos", "Chronos Gears"),
            ("Aether", "Aether Crystals"),
            ("Arcane", "Arcane Tomes"),
            ("Eldritch", "Eldritch Glyphs"),
            ("Abyssal", "Abyssal Pearls"),
            ("Oblivion", "Oblivion Motes"),
            ("Seraphic", "Seraphic Feathers"),
            ("Empyrean", "Empyrean Halos"),
            ("Paragon", "Paragon Emblems"),
            ("Leviathan", "Leviathan Scales"),
            ("Tachyon", "Tachyon Spindles"),
            ("Antimatter", "Antimatter Cells"),
            ("Continuum", "Continuum Threads"),
            ("Paradox", "Paradox Cubes"),
            ("Harbinger", "Harbinger Seals"),
            ("Catalyst", "Catalyst Sparks"),
            ("Nexus", "Nexus Nodes"),
            ("Architect", "Architect Blueprints"),
            ("Omni-Core", "Omni-Core Matrices"),
            ("True-Eternity", "True-Eternity Crowns")
        };

        private static readonly string[] ProceduralLayerPrefixes =
        {
            "Hyper", "Ultra", "Meta", "Omni", "Trans",
            "Proto", "Neo", "Apex", "Zenith", "Prime",
            "Astral", "Void", "Quantum", "Chrono", "Aether"
        };

        private static readonly string[] ProceduralLayerRoots =
        {
            "Singularity", "Infinity", "Paradox", "Continuum", "Horizon",
            "Vortex", "Nexus", "Genesis", "Sovereign", "Paragon",
            "Leviathan", "Seraph", "Titan", "Oracle", "Monolith"
        };

        private static readonly string[] ProceduralCurrencySuffixes =
        {
            "Essence", "Shards", "Cores", "Sparks", "Relics",
            "Crowns", "Crystals", "Sigils", "Prisms", "Stars"
        };
        private readonly PrestigeLayerState[] _layers;

        public IReadOnlyList<PrestigeLayerState> Layers => _layers;
        public int Count => _layers.Length;

        public event Action<int, HyperDouble> OnLayerPrestiged;
        public event Action<int, int, int> OnPrestigeUpgradePurchased;
        public event Action OnPrestigeModifiersChanged;

        public PrestigeLayerSystem()
        {
            _layers = new PrestigeLayerState[TotalLayers];
            for (int i = 0; i < TotalLayers; i++)
            {
                var (layerName, currencyName) = GetLayerAndCurrencyNames(i);
                HyperDouble unlockFloor = HyperDouble.Pow10(i + 2);
                PrestigeUpgradeDefinition[] upgrades = CreateDefaultUpgradesForLayer(i, layerName, currencyName);
                var def = new PrestigeLayerDefinition(i, layerName, currencyName, unlockFloor, upgrades);
                _layers[i] = new PrestigeLayerState(def);
            }
        }

        private static (string LayerName, string CurrencyName) GetLayerAndCurrencyNames(int layerIndex)
        {
            if (layerIndex < DefaultTierNames.Length)
                return DefaultTierNames[layerIndex];

            int offset = layerIndex - DefaultTierNames.Length;
            int prefixCount = ProceduralLayerPrefixes.Length;
            int rootCount = ProceduralLayerRoots.Length;
            int comboCount = prefixCount * rootCount;

            int cycle = (offset / comboCount) + 1;
            int comboIndex = offset % comboCount;
            string prefix = ProceduralLayerPrefixes[comboIndex / rootCount];
            string root = ProceduralLayerRoots[comboIndex % rootCount];
            string suffix = ProceduralCurrencySuffixes[layerIndex % ProceduralCurrencySuffixes.Length];

            string baseName = cycle == 1 ? $"{prefix}-{root}" : $"{prefix}-{root} +{cycle - 1}";
            return (baseName, $"{baseName} {suffix}");
        }

        public PrestigeLayerState GetLayer(int layerIndex)
        {
            if (layerIndex < 0 || layerIndex >= _layers.Length)
                throw new ArgumentOutOfRangeException(nameof(layerIndex));
            return _layers[layerIndex];
        }

        public bool IsLayerUnlocked(int layerIndex, HyperDouble highestFloorReached)
        {
            PrestigeLayerState layer = GetLayer(layerIndex);
            return layer.PrestigeCount > 0 || highestFloorReached >= layer.Definition.UnlockFloor;
        }

        public bool CanPrestige(int layerIndex, HyperDouble highestFloorReached)
        {
            return CalculatePendingCurrency(layerIndex, highestFloorReached) > HyperDouble.Zero;
        }

        public HyperDouble CalculatePendingCurrency(int layerIndex, HyperDouble highestFloorReached)
        {
            PrestigeLayerState layer = GetLayer(layerIndex);
            HyperDouble unlockFloor = layer.Definition.UnlockFloor;
            if (highestFloorReached < unlockFloor)
                return HyperDouble.Zero;

            HyperDouble ratio = highestFloorReached / unlockFloor;
            double log10Ratio = (double)ratio.Exponent + Math.Log10(Math.Max(1.0, ratio.Mantissa));

            double scaledLog10 = log10Ratio * 0.75;
            long wholeExp = (long)Math.Floor(scaledLog10);
            double frac = scaledLog10 - wholeExp;
            HyperDouble baseReward = (HyperDouble)Math.Pow(10.0, frac) * HyperDouble.Pow10(wholeExp);

            HyperDouble currencyMult = GetAggregatedBonuses().PrestigeCurrencyMultiplier;
            HyperDouble totalReward = baseReward * currencyMult;

            if (totalReward.Exponent < 15)
            {
                double exactVal = totalReward.Mantissa * Math.Pow(10.0, (long)totalReward.Exponent);
                double floored = Math.Floor(exactVal);
                return floored >= 1.0 ? (HyperDouble)floored : (HyperDouble)1.0;
            }

            return totalReward;
        }

        public HyperDouble ExecutePrestige(int layerIndex, HyperDouble highestFloorReached)
        {
            HyperDouble earned = CalculatePendingCurrency(layerIndex, highestFloorReached);
            if (earned <= HyperDouble.Zero)
                return HyperDouble.Zero;

            PrestigeLayerState targetLayer = GetLayer(layerIndex);
            targetLayer.CurrencyBalance += earned;
            targetLayer.LifetimeCurrencyEarned += earned;
            targetLayer.PrestigeCount++;

            for (int i = 0; i < layerIndex; i++)
                _layers[i].ResetForHigherPrestige();

            OnLayerPrestiged?.Invoke(layerIndex, earned);
            OnPrestigeModifiersChanged?.Invoke();
            return earned;
        }
        public void RestoreLayerState(
            int layerIndex,
            HyperDouble currencyBalance,
            HyperDouble lifetimeCurrencyEarned,
            long prestigeCount,
            int[] upgradeLevels)
        {
            if (layerIndex < 0 || layerIndex >= _layers.Length) return;

            PrestigeLayerState layer = _layers[layerIndex];
            layer.CurrencyBalance = currencyBalance < HyperDouble.Zero ? HyperDouble.Zero : currencyBalance;
            layer.LifetimeCurrencyEarned = lifetimeCurrencyEarned < HyperDouble.Zero ? HyperDouble.Zero : lifetimeCurrencyEarned;
            layer.PrestigeCount = Math.Max(0L, prestigeCount);

            Array.Clear(layer.UpgradeLevels, 0, layer.UpgradeLevels.Length);
            if (upgradeLevels != null)
            {
                int copyCount = Math.Min(layer.UpgradeLevels.Length, upgradeLevels.Length);
                for (int i = 0; i < copyCount; i++)
                    layer.UpgradeLevels[i] = Math.Max(0, upgradeLevels[i]);
            }

            OnPrestigeModifiersChanged?.Invoke();
        }

        public HyperDouble GetUpgradeCost(int layerIndex, int upgradeIndex)
        {
            PrestigeLayerState layer = GetLayer(layerIndex);
            if (upgradeIndex < 0 || upgradeIndex >= layer.Definition.Upgrades.Count)
                throw new ArgumentOutOfRangeException(nameof(upgradeIndex));

            PrestigeUpgradeDefinition def = layer.Definition.Upgrades[upgradeIndex];
            int currentLevel = layer.UpgradeLevels[upgradeIndex];
            if (def.MaxLevel > 0 && currentLevel >= def.MaxLevel)
                return HyperDouble.Zero;

            return def.BaseCost * PowBase(def.CostGrowthRate, currentLevel);
        }

        public bool TryBuyUpgrade(int layerIndex, int upgradeIndex)
        {
            PrestigeLayerState layer = GetLayer(layerIndex);
            if (upgradeIndex < 0 || upgradeIndex >= layer.Definition.Upgrades.Count)
                return false;

            PrestigeUpgradeDefinition def = layer.Definition.Upgrades[upgradeIndex];
            int currentLevel = layer.UpgradeLevels[upgradeIndex];
            if (def.MaxLevel > 0 && currentLevel >= def.MaxLevel)
                return false;

            HyperDouble cost = GetUpgradeCost(layerIndex, upgradeIndex);
            if (layer.CurrencyBalance < cost)
                return false;

            layer.CurrencyBalance -= cost;
            layer.UpgradeLevels[upgradeIndex] = currentLevel + 1;

            OnPrestigeUpgradePurchased?.Invoke(layerIndex, upgradeIndex, currentLevel + 1);
            OnPrestigeModifiersChanged?.Invoke();
            return true;
        }

        public PrestigeGlobalBonuses GetAggregatedBonuses()
        {
            HyperDouble clickMult = (HyperDouble)1.0;
            HyperDouble dpsMult = (HyperDouble)1.0;
            HyperDouble goldMult = (HyperDouble)1.0;
            double critMultBonus = 0.0;
            double bossTimerBonus = 0.0;
            HyperDouble prestigeCurrencyMult = (HyperDouble)1.0;
            int startingFloorBonus = 0;
            double extraSkipChance = 0.0;
            HyperDouble masteryXpMult = (HyperDouble)1.0;
            double critChanceBonus = 0.0;

            for (int i = 0; i < _layers.Length; i++)
            {
                PrestigeLayerState layer = _layers[i];
                var upgrades = layer.Definition.Upgrades;
                for (int u = 0; u < upgrades.Count; u++)
                {
                    int lvl = layer.UpgradeLevels[u];
                    if (lvl <= 0) continue;

                    PrestigeUpgradeDefinition def = upgrades[u];
                    int milestones = lvl / 10;
                    double milestoneMult = def.MaxLevel > 0 ? 1.0 : Math.Pow(2.0, milestones);
                    double totalBonus = def.BonusPerLevel * lvl * milestoneMult;

                    switch (def.EffectType)
                    {
                        case PrestigeUpgradeEffectType.ClickDamageMultiplier:
                            clickMult *= (HyperDouble)(1.0 + totalBonus);
                            break;
                        case PrestigeUpgradeEffectType.DpsMultiplier:
                            dpsMult *= (HyperDouble)(1.0 + totalBonus);
                            break;
                        case PrestigeUpgradeEffectType.GoldMultiplier:
                            goldMult *= (HyperDouble)(1.0 + totalBonus);
                            break;
                        case PrestigeUpgradeEffectType.CritMultiplierBonus:
                            critMultBonus += totalBonus;
                            break;
                        case PrestigeUpgradeEffectType.BossTimerExtension:
                            bossTimerBonus += totalBonus;
                            break;
                        case PrestigeUpgradeEffectType.PrestigeCurrencyMultiplier:
                            prestigeCurrencyMult *= (HyperDouble)(1.0 + totalBonus);
                            break;
                        case PrestigeUpgradeEffectType.StartingFloorBonus:
                            startingFloorBonus += (int)Math.Round(totalBonus);
                            break;
                        case PrestigeUpgradeEffectType.ExtraFloorSkipChance:
                            extraSkipChance += totalBonus;
                            break;
                        case PrestigeUpgradeEffectType.MasteryXpMultiplier:
                            masteryXpMult *= (HyperDouble)(1.0 + totalBonus);
                            break;
                        case PrestigeUpgradeEffectType.CritChanceBonus:
                            critChanceBonus += totalBonus;
                            break;
                    }
                }
            }

            return new PrestigeGlobalBonuses(
                clickMult,
                dpsMult,
                goldMult,
                critMultBonus,
                bossTimerBonus,
                prestigeCurrencyMult,
                startingFloorBonus,
                extraSkipChance,
                masteryXpMult,
                critChanceBonus);
        }
        private static PrestigeUpgradeDefinition[] CreateDefaultUpgradesForLayer(int layerIndex, string layerName, string currencyName)
        {
            double tierScale = Math.Pow(1.5, layerIndex);
            string prefix = layerName.ToLowerInvariant();

            return new[]
            {
                new PrestigeUpgradeDefinition(
                    $"{prefix}_click",
                    $"{layerName} Strike (+{50 * tierScale:0.#}% Click DMG)",
                    PrestigeUpgradeEffectType.ClickDamageMultiplier,
                    (HyperDouble)1.0,
                    1.5,
                    0.50 * tierScale),
                new PrestigeUpgradeDefinition(
                    $"{prefix}_dps",
                    $"{layerName} Surge (+{50 * tierScale:0.#}% DPS)",
                    PrestigeUpgradeEffectType.DpsMultiplier,
                    (HyperDouble)1.0,
                    1.5,
                    0.50 * tierScale),
                new PrestigeUpgradeDefinition(
                    $"{prefix}_gold",
                    $"{layerName} Fortune (+{40 * tierScale:0.#}% Gold)",
                    PrestigeUpgradeEffectType.GoldMultiplier,
                    (HyperDouble)2.0,
                    1.6,
                    0.40 * tierScale),
                new PrestigeUpgradeDefinition(
                    $"{prefix}_crit",
                    $"{layerName} Precision (+{1.0 * tierScale:0.#}x Crit DMG)",
                    PrestigeUpgradeEffectType.CritMultiplierBonus,
                    (HyperDouble)3.0,
                    1.75,
                    1.0 * tierScale),
                new PrestigeUpgradeDefinition(
                    $"{prefix}_timer",
                    $"{layerName} Chrono (+2s Boss Timer)",
                    PrestigeUpgradeEffectType.BossTimerExtension,
                    (HyperDouble)5.0,
                    2.0,
                    2.0,
                    maxLevel: 15),
                CreateSpecialtyUpgrade(layerIndex, layerName, prefix)
            };
        }

        private static PrestigeUpgradeDefinition CreateSpecialtyUpgrade(int layerIndex, string layerName, string prefix)
        {
            switch (layerIndex)
            {
                case 0:
                    return new PrestigeUpgradeDefinition(
                        $"{prefix}_start_floor",
                        "Awakening Warp (+10 Starting Floor)",
                        PrestigeUpgradeEffectType.StartingFloorBonus,
                        (HyperDouble)3.0,
                        1.8,
                        10.0,
                        maxLevel: 50);
                case 1:
                    return new PrestigeUpgradeDefinition(
                        $"{prefix}_floor_skip",
                        "Ascension Leap (+2% Floor Skip Chance)",
                        PrestigeUpgradeEffectType.ExtraFloorSkipChance,
                        (HyperDouble)3.0,
                        1.85,
                        0.02,
                        maxLevel: 25);
                case 2:
                    return new PrestigeUpgradeDefinition(
                        $"{prefix}_mastery_xp",
                        "Transcendent Focus (+25% Mastery XP)",
                        PrestigeUpgradeEffectType.MasteryXpMultiplier,
                        (HyperDouble)4.0,
                        1.9,
                        0.25);
                case 3:
                    return new PrestigeUpgradeDefinition(
                        $"{prefix}_crit_chance",
                        "Rebirth Instinct (+1% Crit Chance)",
                        PrestigeUpgradeEffectType.CritChanceBonus,
                        (HyperDouble)4.0,
                        1.95,
                        0.01,
                        maxLevel: 50);
                default:
                    return new PrestigeUpgradeDefinition(
                        $"{prefix}_prestige_gain",
                        $"{layerName} Resonance (+25% All Prestige Currencies)",
                        PrestigeUpgradeEffectType.PrestigeCurrencyMultiplier,
                        (HyperDouble)5.0,
                        2.1,
                        0.25);
            }
        }

        private static HyperDouble PowBase(double baseValue, long exponent)
        {
            if (exponent <= 0) return (HyperDouble)1.0;
            double totalLog10 = exponent * Math.Log10(baseValue);
            long wholeExp = (long)Math.Floor(totalLog10);
            double frac = totalLog10 - wholeExp;
            double mantissa = Math.Pow(10.0, frac);
            return (HyperDouble)mantissa * HyperDouble.Pow10(wholeExp);
        }
    }
}
