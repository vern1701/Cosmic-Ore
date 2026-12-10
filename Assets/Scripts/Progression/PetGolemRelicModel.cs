using System;
using System.Collections.Generic;
using CosmicOre.Numbers;

namespace CosmicOre.Progression
{
    public enum CompanionBonusType
    {
        DpsMultiplier,
        GoldMultiplier,
        CritDamage,
        ShardMultiplier,
        EssenceMultiplier
    }

    public sealed class PetInstance
    {
        public string PetId { get; }
        public string Name { get; }
        public int RarityTier { get; }
        public int Level { get; private set; }
        public CompanionBonusType BonusType { get; }
        public double BaseBonusPerLevel { get; }

        public PetInstance(string petId, string name, int rarityTier, int level,
            CompanionBonusType bonusType, double baseBonusPerLevel)
        {
            CompanionValidation.Id(petId, nameof(petId));
            CompanionValidation.Id(name, nameof(name));
            if (rarityTier < 0 || rarityTier > 752)
                throw new ArgumentOutOfRangeException(nameof(rarityTier));
            if (level < 1)
                throw new ArgumentOutOfRangeException(nameof(level));
            CompanionValidation.BonusType(bonusType);
            CompanionValidation.Bonus(baseBonusPerLevel, nameof(baseBonusPerLevel));
            PetId = petId;
            Name = name;
            RarityTier = rarityTier;
            Level = level;
            BonusType = bonusType;
            BaseBonusPerLevel = baseBonusPerLevel;
        }

        internal PetInstance Copy() => new PetInstance(PetId, Name, RarityTier, Level, BonusType, BaseBonusPerLevel);
        internal void LevelUp() => Level = checked(Level + 1);
    }

    public sealed class GolemConstruct
    {
        public string GolemId { get; }
        public string Name { get; }
        public int CoreLevel { get; private set; }
        public double BaseShieldShatterRatio { get; }
        public double PassiveDpsBonusPerLevel { get; }

        public GolemConstruct(string golemId, string name, int coreLevel,
            double baseShieldShatterRatio, double passiveDpsBonusPerLevel)
        {
            CompanionValidation.Id(golemId, nameof(golemId));
            CompanionValidation.Id(name, nameof(name));
            if (coreLevel < 1)
                throw new ArgumentOutOfRangeException(nameof(coreLevel));
            CompanionValidation.Bonus(baseShieldShatterRatio, nameof(baseShieldShatterRatio));
            CompanionValidation.Bonus(passiveDpsBonusPerLevel, nameof(passiveDpsBonusPerLevel));
            GolemId = golemId;
            Name = name;
            CoreLevel = coreLevel;
            BaseShieldShatterRatio = baseShieldShatterRatio;
            PassiveDpsBonusPerLevel = passiveDpsBonusPerLevel;
        }

        internal GolemConstruct Copy() => new GolemConstruct(GolemId, Name, CoreLevel, BaseShieldShatterRatio, PassiveDpsBonusPerLevel);
        internal void Upgrade() => CoreLevel = checked(CoreLevel + 1);
    }

    public sealed class RelicArtifact
    {
        public string RelicId { get; }
        public string Name { get; }
        public int Rank { get; private set; }
        public int MaxRank { get; }
        public CompanionBonusType BonusType { get; }
        public double BonusPerRank { get; }

        public RelicArtifact(string relicId, string name, int rank, int maxRank,
            CompanionBonusType bonusType, double bonusPerRank)
        {
            CompanionValidation.Id(relicId, nameof(relicId));
            CompanionValidation.Id(name, nameof(name));
            if (maxRank < 1)
                throw new ArgumentOutOfRangeException(nameof(maxRank));
            if (rank < 0 || rank > maxRank)
                throw new ArgumentOutOfRangeException(nameof(rank));
            CompanionValidation.BonusType(bonusType);
            CompanionValidation.Bonus(bonusPerRank, nameof(bonusPerRank));
            RelicId = relicId;
            Name = name;
            Rank = rank;
            MaxRank = maxRank;
            BonusType = bonusType;
            BonusPerRank = bonusPerRank;
        }

        internal RelicArtifact Copy() => new RelicArtifact(RelicId, Name, Rank, MaxRank, BonusType, BonusPerRank);
        internal void Upgrade() => Rank++;
    }

    internal static class CompanionValidation
    {
        internal static void Id(string value, string parameter)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("A nonempty value is required.", parameter);
        }

        internal static void BonusType(CompanionBonusType type)
        {
            if (type < CompanionBonusType.DpsMultiplier || type > CompanionBonusType.EssenceMultiplier)
                throw new ArgumentOutOfRangeException(nameof(type));
        }

        internal static void Bonus(double value, string parameter)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value < 0.0)
                throw new ArgumentOutOfRangeException(parameter, "Bonuses must be finite and nonnegative.");
        }
    }

    public sealed class PetGolemRelicModel
    {
        public const int PetsUnlockFloor = 701;
        public const int GolemsUnlockFloor = 801;
        public const int RelicsUnlockFloor = 901;
        public const double PetEssenceBaseCost = 25.0;
        public const double PetCostScaling = 1.4;
        public const double GolemElementiumBaseCost = 10.0;
        public const double GolemEssenceBaseCost = 50.0;
        public const double GolemCostScaling = 1.5;
        public const double RelicShardBaseCost = 100.0;
        public const double RelicEssenceBaseCost = 50.0;
        public const double RelicCostScaling = 1.5;

        private readonly Dictionary<string, PetInstance> _pets = new Dictionary<string, PetInstance>(StringComparer.Ordinal);
        private readonly HashSet<string> _activePets = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, GolemConstruct> _golems = new Dictionary<string, GolemConstruct>(StringComparer.Ordinal);
        private readonly Dictionary<string, RelicArtifact> _relics = new Dictionary<string, RelicArtifact>(StringComparer.Ordinal);
        private readonly double[] _totalBonuses = new double[5];
        private bool _statCacheDirty = true;
        private GolemConstruct _activeGolem;

        public int HighestPassedFloor { get; private set; }
        public bool ArePetsUnlocked => HighestPassedFloor >= PetsUnlockFloor;
        public bool AreGolemsUnlocked => HighestPassedFloor >= GolemsUnlockFloor;
        public bool AreRelicsUnlocked => HighestPassedFloor >= RelicsUnlockFloor;
        public int MaxActivePetSlots { get; private set; } = 3;
        public int ActivePetCount => _activePets.Count;
        public string ActiveGolemId => _activeGolem?.GolemId;

        public PetGolemRelicModel(int highestPassedFloor = 0)
        {
            HighestPassedFloor = Math.Max(0, highestPassedFloor);
        }

        public void SetHighestPassedFloor(int floor)
        {
            int previous = HighestPassedFloor;
            HighestPassedFloor = Math.Max(HighestPassedFloor, floor);
            if (HighestPassedFloor != previous)
                _statCacheDirty = true;
        }

        public void SetMaxActivePetSlots(int count)
        {
            if (count < _activePets.Count || count < 0)
                throw new ArgumentOutOfRangeException(nameof(count), "Slot count cannot be negative or less than the number of equipped pets.");
            MaxActivePetSlots = count;
        }

        // The model owns copies so the same input can safely be used by multiple models.
        public bool UnlockOrAddPet(PetInstance pet)
        {
            if (pet == null)
                throw new ArgumentNullException(nameof(pet));
            if (!ArePetsUnlocked || _pets.ContainsKey(pet.PetId))
                return false;
            _pets.Add(pet.PetId, pet.Copy());
            _statCacheDirty = true;
            return true;
        }

        public PetInstance GetPet(string petId)
        {
            return !string.IsNullOrWhiteSpace(petId) && _pets.TryGetValue(petId, out PetInstance pet) ? pet : null;
        }

        public bool EquipPet(string petId)
        {
            if (!ArePetsUnlocked || string.IsNullOrWhiteSpace(petId) || !_pets.ContainsKey(petId) ||
                _activePets.Contains(petId) || _activePets.Count >= MaxActivePetSlots)
                return false;
            _activePets.Add(petId);
            _statCacheDirty = true;
            return true;
        }

        public bool UnequipPet(string petId)
        {
            if (string.IsNullOrWhiteSpace(petId) || !_activePets.Remove(petId))
                return false;
            _statCacheDirty = true;
            return true;
        }

        public HyperDouble GetPetLevelUpCost(string petId)
        {
            PetInstance pet = GetPet(petId);
            return pet == null || pet.Level == int.MaxValue ? HyperDouble.Zero :
                (HyperDouble)PetEssenceBaseCost * Power(PetCostScaling, pet.Level - 1);
        }

        public bool LevelUpPet(string petId, CurrencyWallet wallet)
        {
            if (wallet == null)
                throw new ArgumentNullException(nameof(wallet));
            PetInstance pet = GetPet(petId);
            if (!ArePetsUnlocked || pet == null || pet.Level == int.MaxValue ||
                !wallet.TrySpend(CurrencyType.Essences, GetPetLevelUpCost(petId)))
                return false;
            pet.LevelUp();
            _statCacheDirty = true;
            return true;
        }

        public bool UnlockGolem(GolemConstruct golem)
        {
            if (golem == null)
                throw new ArgumentNullException(nameof(golem));
            if (!AreGolemsUnlocked || _golems.ContainsKey(golem.GolemId))
                return false;
            _golems.Add(golem.GolemId, golem.Copy());
            return true;
        }

        public GolemConstruct GetGolem(string golemId)
        {
            return !string.IsNullOrWhiteSpace(golemId) && _golems.TryGetValue(golemId, out GolemConstruct golem) ? golem : null;
        }

        public bool SetActiveGolem(string golemId)
        {
            if (!AreGolemsUnlocked)
                return false;
            if (golemId == null)
            {
                _activeGolem = null;
                _statCacheDirty = true;
                return true;
            }
            GolemConstruct golem = GetGolem(golemId);
            if (golem == null)
                return false;
            _activeGolem = golem;
            _statCacheDirty = true;
            return true;
        }

        public HyperDouble GetGolemElementiumCost(string golemId)
        {
            GolemConstruct golem = GetGolem(golemId);
            return golem == null || golem.CoreLevel == int.MaxValue ? HyperDouble.Zero :
                (HyperDouble)GolemElementiumBaseCost * Power(GolemCostScaling, golem.CoreLevel - 1);
        }

        public HyperDouble GetGolemEssenceCost(string golemId)
        {
            GolemConstruct golem = GetGolem(golemId);
            return golem == null || golem.CoreLevel == int.MaxValue ? HyperDouble.Zero :
                (HyperDouble)GolemEssenceBaseCost * Power(GolemCostScaling, golem.CoreLevel - 1);
        }

        public bool UpgradeGolemCore(string golemId, CurrencyWallet wallet)
        {
            if (wallet == null)
                throw new ArgumentNullException(nameof(wallet));
            GolemConstruct golem = GetGolem(golemId);
            if (!AreGolemsUnlocked || golem == null || golem.CoreLevel == int.MaxValue ||
                !TrySpendPair(wallet, CurrencyType.Elementium, GetGolemElementiumCost(golemId),
                    CurrencyType.Essences, GetGolemEssenceCost(golemId)))
                return false;
            golem.Upgrade();
            _statCacheDirty = true;
            return true;
        }

        public double GetActiveShieldShatterMultiplier()
        {
            return _activeGolem == null ? 1.0 :
                1.0 + _activeGolem.BaseShieldShatterRatio * (1.0 + (_activeGolem.CoreLevel - 1) * 0.15);
        }

        public void RegisterRelic(RelicArtifact relic)
        {
            if (relic == null)
                throw new ArgumentNullException(nameof(relic));
            if (_relics.ContainsKey(relic.RelicId))
                throw new ArgumentException("A relic with this ID is already registered.", nameof(relic));
            _relics.Add(relic.RelicId, relic.Copy());
            _statCacheDirty = true;
        }

        public RelicArtifact GetRelic(string relicId)
        {
            return !string.IsNullOrWhiteSpace(relicId) && _relics.TryGetValue(relicId, out RelicArtifact relic) ? relic : null;
        }

        public HyperDouble GetRelicShardCost(string relicId)
        {
            RelicArtifact relic = GetRelic(relicId);
            return relic == null || relic.Rank >= relic.MaxRank ? HyperDouble.Zero :
                (HyperDouble)RelicShardBaseCost * Power(RelicCostScaling, relic.Rank);
        }

        public HyperDouble GetRelicEssenceCost(string relicId)
        {
            RelicArtifact relic = GetRelic(relicId);
            return relic == null || relic.Rank >= relic.MaxRank ? HyperDouble.Zero :
                (HyperDouble)RelicEssenceBaseCost * Power(RelicCostScaling, relic.Rank);
        }

        public bool UnlockOrUpgradeRelic(string relicId, CurrencyWallet wallet)
        {
            if (wallet == null)
                throw new ArgumentNullException(nameof(wallet));
            RelicArtifact relic = GetRelic(relicId);
            if (!AreRelicsUnlocked || relic == null || relic.Rank >= relic.MaxRank ||
                !TrySpendPair(wallet, CurrencyType.CosmicShards, GetRelicShardCost(relicId),
                    CurrencyType.Essences, GetRelicEssenceCost(relicId)))
                return false;
            relic.Upgrade();
            _statCacheDirty = true;
            return true;
        }

        public double GetTotalCompanionBonus(CompanionBonusType type)
        {
            CompanionValidation.BonusType(type);
            if (_statCacheDirty)
                RebuildStatCache();
            return _totalBonuses[(int)type];
        }

        private void RebuildStatCache()
        {
            Array.Clear(_totalBonuses, 0, _totalBonuses.Length);
            foreach (string petId in _activePets)
            {
                PetInstance pet = _pets[petId];
                _totalBonuses[(int)pet.BonusType] += pet.BaseBonusPerLevel * pet.Level;
            }
            if (_activeGolem != null)
                _totalBonuses[(int)CompanionBonusType.DpsMultiplier] += _activeGolem.PassiveDpsBonusPerLevel * _activeGolem.CoreLevel;
            if (AreRelicsUnlocked)
            {
                foreach (RelicArtifact relic in _relics.Values)
                    _totalBonuses[(int)relic.BonusType] += relic.BonusPerRank * relic.Rank;
            }
            _statCacheDirty = false;
        }

        public List<PetInstance> CapturePets()
        {
            return new List<PetInstance>(_pets.Values);
        }

        public List<GolemConstruct> CaptureGolems()
        {
            return new List<GolemConstruct>(_golems.Values);
        }

        public List<RelicArtifact> CaptureRelics()
        {
            return new List<RelicArtifact>(_relics.Values);
        }

        public List<string> CaptureActivePetIds()
        {
            return new List<string>(_activePets);
        }

        public void RestoreState(int highestPassedFloor, int maxActivePetSlots,
            IEnumerable<PetInstance> pets, IEnumerable<string> activePetIds,
            IEnumerable<GolemConstruct> golems, string activeGolemId,
            IEnumerable<RelicArtifact> relics)
        {
            HighestPassedFloor = Math.Max(0, highestPassedFloor);
            _pets.Clear();
            _activePets.Clear();
            _golems.Clear();
            _relics.Clear();
            _activeGolem = null;
            if (pets != null)
            {
                foreach (PetInstance pet in pets)
                    if (pet != null && !_pets.ContainsKey(pet.PetId)) _pets.Add(pet.PetId, pet.Copy());
            }
            if (activePetIds != null)
            {
                foreach (string petId in activePetIds)
                    if (_pets.ContainsKey(petId)) _activePets.Add(petId);
            }
            MaxActivePetSlots = Math.Max(_activePets.Count, Math.Max(0, maxActivePetSlots));
            if (golems != null)
            {
                foreach (GolemConstruct golem in golems)
                    if (golem != null && !_golems.ContainsKey(golem.GolemId)) _golems.Add(golem.GolemId, golem.Copy());
            }
            if (activeGolemId != null)
                _golems.TryGetValue(activeGolemId, out _activeGolem);
            if (relics != null)
            {
                foreach (RelicArtifact relic in relics)
                    if (relic != null && !_relics.ContainsKey(relic.RelicId)) _relics.Add(relic.RelicId, relic.Copy());
            }
            _statCacheDirty = true;
        }

        private static bool TrySpendPair(CurrencyWallet wallet, CurrencyType firstType, HyperDouble firstCost,
            CurrencyType secondType, HyperDouble secondCost)
        {
            if (!wallet.CanAfford(firstType, firstCost) || !wallet.CanAfford(secondType, secondCost) ||
                !wallet.TrySpend(firstType, firstCost))
                return false;
            if (wallet.TrySpend(secondType, secondCost))
                return true;
            wallet.Add(firstType, firstCost);
            return false;
        }

        private static HyperDouble Power(double value, int exponent)
        {
            HyperDouble result = HyperDouble.One;
            HyperDouble factor = value;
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
