using System;
using System.Collections.Generic;

namespace CosmicOre.Numbers
{
    public enum BulkBuyMode
    {
        X1 = 1,
        X10 = 10,
        X25 = 25,
        X100 = 100,
        X1000 = 1000,
        Max = -1,
        NextMilestone = -2
    }

    public enum PickaxeRole
    {
        ClickDamage = 0,
        PassiveDps = 1
    }

    public enum PickaxePerkType
    {
        SelfDamageMultiplier,
        GlobalDpsMultiplier,
        GlobalClickMultiplier,
        DpsToClickConversion,
        GoldDropMultiplier,
        CritChanceBonus,
        CritDamageBonus
    }

    public readonly struct PickaxePerkDefinition
    {
        public int RequiredLevel { get; }
        public PickaxePerkType Type { get; }
        public double Value { get; }
        public string Label { get; }

        public PickaxePerkDefinition(int requiredLevel, PickaxePerkType type, double value, string label)
        {
            RequiredLevel = requiredLevel;
            Type = type;
            Value = value;
            Label = label;
        }
    }

    public class PickaxeEntry
    {
        public int Index { get; }
        public string Name { get; }
        public HyperDouble BaseCost { get; }
        public double CostGrowthRate { get; }
        public HyperDouble BaseDamage { get; }
        public int RequiredUnlockFloor { get; }
        public PickaxeRole Role { get; }
        public IReadOnlyList<PickaxePerkDefinition> Perks => _perks;

        public long Level { get; internal set; }
        public HyperDouble MasteryXp { get; internal set; }
        public long MasteryLevel { get; internal set; }
        public HyperDouble NextMasteryXpRequired { get; internal set; }

        public bool IsUnlocked => Level > 0;

        private readonly PickaxePerkDefinition[] _perks;

        public PickaxeEntry(int index, string name, HyperDouble baseCost, double costGrowthRate, HyperDouble baseDamage, int requiredUnlockFloor)
        {
            Index = index;
            Name = name;
            BaseCost = baseCost;
            CostGrowthRate = costGrowthRate;
            BaseDamage = baseDamage;
            RequiredUnlockFloor = requiredUnlockFloor;
            Role = index == 0 ? PickaxeRole.ClickDamage : PickaxeRole.PassiveDps;
            _perks = CreatePerks(index, Role);

            Level = 0;
            MasteryXp = HyperDouble.Zero;
            MasteryLevel = 0;
            NextMasteryXpRequired = (HyperDouble)100.0;
        }

        public int GetUnlockedPerkCount()
        {
            int count = 0;
            while (count < _perks.Length && Level >= _perks[count].RequiredLevel)
            {
                count++;
            }
            return count;
        }

        public bool TryGetNextLockedPerk(out PickaxePerkDefinition nextPerk)
        {
            int unlockedCount = GetUnlockedPerkCount();
            if (unlockedCount < _perks.Length)
            {
                nextPerk = _perks[unlockedCount];
                return true;
            }

            nextPerk = default;
            return false;
        }

        private static PickaxePerkDefinition[] CreatePerks(int index, PickaxeRole role)
        {
            bool isEvenIndex = index % 2 == 0;
            return new[]
            {
                new PickaxePerkDefinition(10, PickaxePerkType.SelfDamageMultiplier, 2.0, "2x Self DMG"),
                new PickaxePerkDefinition(25, PickaxePerkType.SelfDamageMultiplier, 2.5, "2.5x Self DMG"),
                role == PickaxeRole.ClickDamage
                    ? new PickaxePerkDefinition(100, PickaxePerkType.GlobalClickMultiplier, 0.25, "+25% Global Click")
                    : new PickaxePerkDefinition(100, PickaxePerkType.GlobalDpsMultiplier, 0.25, "+25% Global DPS"),
                isEvenIndex
                    ? new PickaxePerkDefinition(250, PickaxePerkType.GoldDropMultiplier, 0.20, "+20% Gold Drop")
                    : new PickaxePerkDefinition(250, PickaxePerkType.DpsToClickConversion, 0.0025, "+0.25% DPS to Click"),
                isEvenIndex
                    ? new PickaxePerkDefinition(500, PickaxePerkType.CritChanceBonus, 0.005, "+0.5% Crit Chance")
                    : new PickaxePerkDefinition(500, PickaxePerkType.CritDamageBonus, 0.25, "+25% Crit DMG"),
                new PickaxePerkDefinition(1000, PickaxePerkType.SelfDamageMultiplier, 3.0, "3x Self DMG")
            };
        }
    }

    /// <summary>
    /// Manages 1,000 individual cosmic-themed pickaxes with additive roster damage,
    /// original pass-floor unlock gating via 1 + 12i + floor(4.5 * i^1.65),
    /// level-unlocked perks, O(1) geometric bulk-buying,
    /// and HyperDouble-backed Pickaxe Mastery awarded across all unlocked pickaxes on ore breaks.
    /// </summary>
    public class PickaxeUpgradeModel
    {
        public const int DefaultPickaxeCount = 1000;
        public const int MilestoneInterval = 100;
        public const double MilestoneMultiplier = 5.0;
        public const double MasteryBonusPerLevel = 0.15;
        public const double MasteryDecadeMultiplier = 2.0;
        public const double MasteryXpGrowthRate = 1.25;
        public const double DefaultCostGrowthRate = 1.07;

        private static readonly string[] SeedNames =
        {
            "Stardust Pick",
            "Meteorite Cutter",
            "Lunar Core Drill",
            "Solar Flare Breaker",
            "Nebula Harvester",
            "Comet Tail Cleaver",
            "Asteroid Splitter",
            "Pulsar Jackhammer",
            "Quasar Excavator",
            "Supernova Maul",
            "Event Horizon Drill",
            "Dark Matter Pick",
            "Void Crystal Crusher",
            "Astral Forge Hammer",
            "Celestial Auger",
            "Galactic Rift Pick"
        };

        private static readonly string[] ProceduralPrefixes =
        {
            "Cosmic", "Astral", "Hyper", "Quantum", "Void", "Solar", "Stellar", "Omega", "Infinity", "Transcendent"
        };

        private static readonly string[] ProceduralNouns =
        {
            "Pickaxe", "Drill", "Excavator", "Breaker", "Crusher", "Harvester", "Cleaver", "Auger", "Hammer", "Shatterer"
        };

        private readonly CurrencyWallet _wallet;
        private readonly List<PickaxeEntry> _pickaxes;
        private int _highestPassedFloor;

        public IReadOnlyList<PickaxeEntry> Pickaxes => _pickaxes;
        public int Count => _pickaxes.Count;
        public int HighestPassedFloor => _highestPassedFloor;

        public event Action<int, long> OnPickaxeUpgraded;
        public event Action OnRosterDamageChanged;
        public event Action<int, long> OnPickaxeMasteryLeveledUp;

        public PickaxeUpgradeModel(CurrencyWallet wallet, int pickaxeCount = DefaultPickaxeCount)
        {
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            if (pickaxeCount < 1) throw new ArgumentOutOfRangeException(nameof(pickaxeCount));

            _pickaxes = new List<PickaxeEntry>(pickaxeCount);
            _highestPassedFloor = 0;
            InitializePickaxes(pickaxeCount);
        }

        public static int CalculateUnlockFloor(int index)
        {
            if (index <= 0) return 1;
            return 1 + (12 * index) + (int)Math.Floor(4.5 * Math.Pow(index, 1.65));
        }

        public void SetHighestPassedFloor(int highestPassedFloor)
        {
            if (highestPassedFloor > _highestPassedFloor)
            {
                _highestPassedFloor = highestPassedFloor;
            }
        }

        public bool IsPickaxeAvailableToBuy(int index)
        {
            if (index < 0 || index >= _pickaxes.Count) return false;
            if (index == 0) return true;
            return _highestPassedFloor >= _pickaxes[index].RequiredUnlockFloor;
        }

        private void InitializePickaxes(int count)
        {
            HyperDouble currentCost = (HyperDouble)5.0;
            HyperDouble currentDamage = (HyperDouble)1.0;

            for (int i = 0; i < count; i++)
            {
                string name = GetPickaxeName(i);
                int unlockFloor = CalculateUnlockFloor(i);
                _pickaxes.Add(new PickaxeEntry(i, name, currentCost, DefaultCostGrowthRate, currentDamage, unlockFloor));

                currentCost *= (HyperDouble)4.5;
                currentDamage *= (HyperDouble)3.8;
            }
        }

        private static string GetPickaxeName(int index)
        {
            if (index < SeedNames.Length)
            {
                return SeedNames[index];
            }

            int proceduralIndex = index - SeedNames.Length;
            string prefix = ProceduralPrefixes[proceduralIndex % ProceduralPrefixes.Length];
            string noun = ProceduralNouns[(proceduralIndex / ProceduralPrefixes.Length) % ProceduralNouns.Length];
            int mk = (proceduralIndex / (ProceduralPrefixes.Length * ProceduralNouns.Length)) + 1;
            return $"{prefix} {noun} Mk.{mk}";
        }

        public HyperDouble GetPickaxeDamage(int index)
        {
            return CalculatePickaxeDamageAtLevel(index, _pickaxes[index].Level);
        }

        public HyperDouble CalculatePickaxeDamageAtLevel(int index, long level)
        {
            PickaxeEntry entry = _pickaxes[index];
            if (level <= 0) return HyperDouble.Zero;

            HyperDouble masteryMult = GetMasteryMultiplier(entry.MasteryLevel);
            HyperDouble selfDamageMultiplier = (HyperDouble)1.0;
            for (int i = 0; i < entry.Perks.Count; i++)
            {
                PickaxePerkDefinition perk = entry.Perks[i];
                if (level >= perk.RequiredLevel && perk.Type == PickaxePerkType.SelfDamageMultiplier)
                {
                    selfDamageMultiplier *= (HyperDouble)perk.Value;
                }
            }

            return entry.BaseDamage * (HyperDouble)(double)level * masteryMult * selfDamageMultiplier;
        }

        public HyperDouble GetClickPickaxeDamage()
        {
            HyperDouble total = HyperDouble.Zero;
            for (int i = 0; i < _pickaxes.Count; i++)
            {
                if (_pickaxes[i].Role == PickaxeRole.ClickDamage)
                {
                    total += GetPickaxeDamage(i);
                }
            }
            return total;
        }

        public HyperDouble GetDpsPickaxeDamage()
        {
            HyperDouble total = HyperDouble.Zero;
            for (int i = 0; i < _pickaxes.Count; i++)
            {
                if (_pickaxes[i].Role == PickaxeRole.PassiveDps)
                {
                    total += GetPickaxeDamage(i);
                }
            }
            return total;
        }

        public (double globalDpsMultiplier, double globalClickMultiplier, double dpsToClickRatio, double goldDropMultiplier, double bonusCritChance, double bonusCritMultiplier) GetAggregatedGlobalPerkBonuses()
        {
            double globalDpsMultiplier = 1.0;
            double globalClickMultiplier = 1.0;
            double dpsToClickRatio = 0.0;
            double goldDropMultiplier = 1.0;
            double bonusCritChance = 0.0;
            double bonusCritMultiplier = 0.0;

            for (int i = 0; i < _pickaxes.Count; i++)
            {
                PickaxeEntry entry = _pickaxes[i];
                for (int j = 0; j < entry.GetUnlockedPerkCount(); j++)
                {
                    PickaxePerkDefinition perk = entry.Perks[j];
                    switch (perk.Type)
                    {
                        case PickaxePerkType.GlobalDpsMultiplier:
                            globalDpsMultiplier += perk.Value;
                            break;
                        case PickaxePerkType.GlobalClickMultiplier:
                            globalClickMultiplier += perk.Value;
                            break;
                        case PickaxePerkType.DpsToClickConversion:
                            dpsToClickRatio += perk.Value;
                            break;
                        case PickaxePerkType.GoldDropMultiplier:
                            goldDropMultiplier += perk.Value;
                            break;
                        case PickaxePerkType.CritChanceBonus:
                            bonusCritChance += perk.Value;
                            break;
                        case PickaxePerkType.CritDamageBonus:
                            bonusCritMultiplier += perk.Value;
                            break;
                    }
                }
            }

            return (globalDpsMultiplier, globalClickMultiplier, dpsToClickRatio, goldDropMultiplier, bonusCritChance, bonusCritMultiplier);
        }

        public HyperDouble GetTotalRosterDamage()
        {
            return GetClickPickaxeDamage() + GetDpsPickaxeDamage();
        }

        public HyperDouble GetMasteryMultiplier(long masteryLevel)
        {
            if (masteryLevel <= 0) return (HyperDouble)1.0;

            double linearBonus = 1.0 + (MasteryBonusPerLevel * masteryLevel);
            long decades = masteryLevel / 10;
            HyperDouble decadeMult = PowBase(MasteryDecadeMultiplier, decades);

            return (HyperDouble)linearBonus * decadeMult;
        }

        public HyperDouble GetBulkCost(int index, long levelsToBuy)
        {
            if (levelsToBuy <= 0) return HyperDouble.Zero;

            PickaxeEntry entry = _pickaxes[index];
            double r = entry.CostGrowthRate;

            HyperDouble currentSingleCost = entry.BaseCost * PowBase(r, entry.Level);
            if (levelsToBuy == 1)
            {
                return currentSingleCost;
            }

            HyperDouble rPowN = PowBase(r, levelsToBuy);
            HyperDouble numerator = rPowN - (HyperDouble)1.0;
            HyperDouble denominator = (HyperDouble)(r - 1.0);

            return currentSingleCost * (numerator / denominator);
        }

        public long GetMaxAffordableLevels(int index)
        {
            if (!IsPickaxeAvailableToBuy(index)) return 0;

            HyperDouble gold = _wallet.GetBalance(CurrencyType.Gold);
            if (gold <= HyperDouble.Zero) return 0;

            PickaxeEntry entry = _pickaxes[index];
            double r = entry.CostGrowthRate;
            HyperDouble firstCost = entry.BaseCost * PowBase(r, entry.Level);

            if (gold < firstCost) return 0;

            HyperDouble ratioTerm = (HyperDouble)1.0 + (gold * (HyperDouble)(r - 1.0) / firstCost);
            double log10Ratio = (double)ratioTerm.Exponent + Math.Log10(ratioTerm.Mantissa);
            double log10R = Math.Log10(r);

            long n = (long)Math.Floor(log10Ratio / log10R);
            if (n < 1) n = 1;

            while (n > 0 && GetBulkCost(index, n) > gold)
            {
                n--;
            }
            while (GetBulkCost(index, n + 1) <= gold)
            {
                n++;
            }

            return n;
        }

        public long GetLevelsToNextMilestone(int index)
        {
            long currentLevel = _pickaxes[index].Level;
            long remainder = currentLevel % MilestoneInterval;
            return MilestoneInterval - remainder;
        }

        public (long levelsToBuy, HyperDouble totalCost) PreviewPurchase(int index, BulkBuyMode mode)
        {
            if (!IsPickaxeAvailableToBuy(index))
            {
                return (0, HyperDouble.Zero);
            }

            long targetLevels;
            switch (mode)
            {
                case BulkBuyMode.Max:
                    targetLevels = GetMaxAffordableLevels(index);
                    break;
                case BulkBuyMode.NextMilestone:
                    targetLevels = GetLevelsToNextMilestone(index);
                    break;
                default:
                    targetLevels = (long)mode;
                    break;
            }

            if (targetLevels <= 0)
            {
                return (0, HyperDouble.Zero);
            }

            HyperDouble cost = GetBulkCost(index, targetLevels);
            return (targetLevels, cost);
        }

        public bool TryBuy(int index, BulkBuyMode mode)
        {
            if (!IsPickaxeAvailableToBuy(index)) return false;

            var (levelsToBuy, cost) = PreviewPurchase(index, mode);
            if (levelsToBuy <= 0) return false;

            if (!_wallet.TrySpend(CurrencyType.Gold, cost))
            {
                return false;
            }

            PickaxeEntry entry = _pickaxes[index];
            entry.Level += levelsToBuy;

            OnPickaxeUpgraded?.Invoke(index, entry.Level);
            OnRosterDamageChanged?.Invoke();
            return true;
        }

        public void AwardOreBreakMasteryXp(HyperDouble xpAmount)
        {
            if (xpAmount <= HyperDouble.Zero) return;

            bool anyMasteryLeveled = false;

            for (int i = 0; i < _pickaxes.Count; i++)
            {
                PickaxeEntry entry = _pickaxes[i];
                if (!entry.IsUnlocked) continue;

                entry.MasteryXp += xpAmount;

                int safetyLoops = 0;
                while (entry.MasteryXp >= entry.NextMasteryXpRequired && safetyLoops < 10000)
                {
                    entry.MasteryXp -= entry.NextMasteryXpRequired;
                    entry.MasteryLevel++;
                    entry.NextMasteryXpRequired *= (HyperDouble)MasteryXpGrowthRate;
                    anyMasteryLeveled = true;
                    safetyLoops++;
                    OnPickaxeMasteryLeveledUp?.Invoke(i, entry.MasteryLevel);
                }
            }

            if (anyMasteryLeveled)
            {
                OnRosterDamageChanged?.Invoke();
            }
        }

        public void ResetAllForAwakening()
        {
            _highestPassedFloor = 0;
            for (int i = 0; i < _pickaxes.Count; i++)
            {
                _pickaxes[i].Level = 0;
            }

            OnRosterDamageChanged?.Invoke();
        }
        public void RestoreState(
            int highestPassedFloor,
            IReadOnlyList<(int index, long level, HyperDouble masteryXp, long masteryLevel, HyperDouble nextMasteryXpRequired)> savedEntries)
        {
            _highestPassedFloor = Math.Max(0, highestPassedFloor);

            for (int i = 0; i < _pickaxes.Count; i++)
            {
                _pickaxes[i].Level = 0;
                _pickaxes[i].MasteryXp = HyperDouble.Zero;
                _pickaxes[i].MasteryLevel = 0;
                _pickaxes[i].NextMasteryXpRequired = (HyperDouble)100.0;
            }

            if (savedEntries != null)
            {
                for (int i = 0; i < savedEntries.Count; i++)
                {
                    var item = savedEntries[i];
                    if (item.index < 0 || item.index >= _pickaxes.Count) continue;

                    PickaxeEntry entry = _pickaxes[item.index];
                    entry.Level = Math.Max(0L, item.level);
                    entry.MasteryXp = item.masteryXp < HyperDouble.Zero ? HyperDouble.Zero : item.masteryXp;
                    entry.MasteryLevel = Math.Max(0L, item.masteryLevel);
                    entry.NextMasteryXpRequired = item.nextMasteryXpRequired > HyperDouble.Zero ? item.nextMasteryXpRequired : (HyperDouble)100.0;
                }
            }

            OnRosterDamageChanged?.Invoke();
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
