using System;
using System.Collections.Generic;
using CosmicOre.Numbers;

namespace CosmicOre.Equipment
{
    public readonly struct RuneStatBonus
    {
        public RuneStatType StatType { get; }
        public double Value { get; }

        public RuneStatBonus(RuneStatType statType, double value)
        {
            if (!Enum.IsDefined(typeof(RuneStatType), statType))
                throw new ArgumentOutOfRangeException(nameof(statType));
            if (double.IsNaN(value) || double.IsInfinity(value))
                throw new ArgumentOutOfRangeException(nameof(value));

            StatType = statType;
            Value = value;
        }
    }

    public sealed class EquipmentSetBonus
    {
        public int RequiredPieces { get; }
        public IReadOnlyList<RuneStatBonus> StatBonuses { get; }
        public HyperDouble PowerMultiplier { get; }

        public EquipmentSetBonus(
            int requiredPieces,
            IEnumerable<RuneStatBonus> statBonuses = null,
            HyperDouble? powerMultiplier = null)
        {
            if (requiredPieces != 2 && requiredPieces != 4 && requiredPieces != 6 && requiredPieces != 8)
                throw new ArgumentOutOfRangeException(nameof(requiredPieces), "Set thresholds must be 2, 4, 6, or 8 pieces.");

            HyperDouble multiplier = powerMultiplier ?? HyperDouble.One;
            if (multiplier <= HyperDouble.Zero)
                throw new ArgumentOutOfRangeException(nameof(powerMultiplier), "Power multipliers must be positive.");

            var bonuses = new List<RuneStatBonus>();
            if (statBonuses != null)
                bonuses.AddRange(statBonuses);

            RequiredPieces = requiredPieces;
            StatBonuses = bonuses.AsReadOnly();
            PowerMultiplier = multiplier;
        }
    }

    public sealed class EquipmentSetDefinition
    {
        private readonly EquipmentSetBonus[] _bonuses;

        public string SetId { get; }
        public IReadOnlyList<EquipmentSetBonus> Bonuses => _bonuses;

        public EquipmentSetDefinition(string setId, params EquipmentSetBonus[] bonuses)
        {
            if (string.IsNullOrWhiteSpace(setId))
                throw new ArgumentException("A set definition must have an ID.", nameof(setId));
            if (bonuses == null)
                throw new ArgumentNullException(nameof(bonuses));

            _bonuses = (EquipmentSetBonus[])bonuses.Clone();
            for (int i = 0; i < _bonuses.Length; i++)
            {
                if (_bonuses[i] == null)
                    throw new ArgumentException("Set bonuses cannot contain null entries.", nameof(bonuses));
            }

            Array.Sort(_bonuses, (left, right) => left.RequiredPieces.CompareTo(right.RequiredPieces));
            for (int i = 1; i < _bonuses.Length; i++)
            {
                if (_bonuses[i - 1].RequiredPieces == _bonuses[i].RequiredPieces)
                    throw new ArgumentException("Each set threshold can be defined only once.", nameof(bonuses));
            }

            SetId = setId;
        }
    }

    public sealed class EquipmentLoadoutModel
    {
        public const int UnlockFloor = 201;

        private readonly Dictionary<EquipmentSlot, EquipmentItem> _equippedItems = new Dictionary<EquipmentSlot, EquipmentItem>();
        private readonly Dictionary<string, EquipmentSetDefinition> _setDefinitions = new Dictionary<string, EquipmentSetDefinition>(StringComparer.Ordinal);
        private readonly Dictionary<string, int> _setPieceCounts = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly List<EquipmentSetBonus> _activeSetBonuses = new List<EquipmentSetBonus>();
        private readonly Dictionary<RuneStatType, double> _totalStatBonuses = new Dictionary<RuneStatType, double>();

        private bool _statCacheDirty = true;
        private HyperDouble _totalEquipmentPower;

        public IReadOnlyDictionary<EquipmentSlot, EquipmentItem> EquippedItems => _equippedItems;
        public List<EquipmentItem> Inventory { get; } = new List<EquipmentItem>();
        public int HighestPassedFloor { get; private set; }
        public bool IsUnlocked => HighestPassedFloor >= UnlockFloor;

        public EquipmentLoadoutModel(int highestPassedFloor = UnlockFloor)
        {
            HighestPassedFloor = Math.Max(0, highestPassedFloor);
            foreach (EquipmentSlot slot in Enum.GetValues(typeof(EquipmentSlot)))
                _equippedItems.Add(slot, null);
        }

        public void SetHighestPassedFloor(int floor)
        {
            HighestPassedFloor = Math.Max(HighestPassedFloor, Math.Max(0, floor));
        }

        public void RegisterSetDefinition(EquipmentSetDefinition definition)
        {
            if (definition == null)
                throw new ArgumentNullException(nameof(definition));

            _setDefinitions[definition.SetId] = definition;
            _statCacheDirty = true;
        }

        public void Equip(EquipmentItem item)
        {
            EnsureUnlocked();
            if (item == null)
                throw new ArgumentNullException(nameof(item));

            EquipmentItem current = _equippedItems[item.Slot];
            if (ReferenceEquals(current, item))
                return;

            if (current != null)
                AddToInventory(current);
            _equippedItems[item.Slot] = item;
            Inventory.Remove(item);
            _statCacheDirty = true;
        }

        public bool Unequip(EquipmentSlot slot)
        {
            EnsureUnlocked();
            if (!_equippedItems.TryGetValue(slot, out EquipmentItem item))
                throw new ArgumentOutOfRangeException(nameof(slot));
            if (item == null)
                return false;

            _equippedItems[slot] = null;
            AddToInventory(item);
            _statCacheDirty = true;
            return true;
        }

        public HyperDouble GetEnhancementGoldCost(EquipmentItem item)
        {
            ValidateItem(item);
            return (HyperDouble)100.0 * EquipmentItem.Pow(2.0, item.EnhancementLevel) * EquipmentItem.Pow(1.25, item.RarityTier);
        }

        public HyperDouble GetEnhancementElementiumCost(EquipmentItem item)
        {
            ValidateItem(item);
            return HyperDouble.One * EquipmentItem.Pow(1.5, item.EnhancementLevel) * EquipmentItem.Pow(1.05, item.RarityTier);
        }

        public bool EnhanceItem(EquipmentItem item, CurrencyWallet wallet)
        {
            EnsureUnlocked();
            ValidateItem(item);
            if (wallet == null)
                throw new ArgumentNullException(nameof(wallet));
            if (item.EnhancementLevel == int.MaxValue)
                throw new OverflowException("The maximum enhancement level has been reached.");

            HyperDouble goldCost = GetEnhancementGoldCost(item);
            HyperDouble elementiumCost = GetEnhancementElementiumCost(item);
            if (!wallet.CanAfford(CurrencyType.Gold, goldCost) ||
                !wallet.CanAfford(CurrencyType.Elementium, elementiumCost))
                return false;

            if (!wallet.TrySpend(CurrencyType.Gold, goldCost))
                return false;
            if (!wallet.TrySpend(CurrencyType.Elementium, elementiumCost))
            {
                wallet.Add(CurrencyType.Gold, goldCost);
                return false;
            }

            item.EnhancementLevel++;
            _statCacheDirty = true;
            return true;
        }

        public void SocketRune(EquipmentItem item, int socketIndex, SocketedRune rune)
        {
            EnsureUnlocked();
            ValidateItem(item);
            if (rune == null)
                throw new ArgumentNullException(nameof(rune));

            item.ValidateSocketIndex(socketIndex);
            item.Runes[socketIndex] = rune;
            _statCacheDirty = true;
        }

        public bool RemoveRune(EquipmentItem item, int socketIndex)
        {
            EnsureUnlocked();
            ValidateItem(item);
            item.ValidateSocketIndex(socketIndex);
            if (item.Runes[socketIndex] == null)
                return false;

            item.Runes[socketIndex] = null;
            _statCacheDirty = true;
            return true;
        }

        public IReadOnlyDictionary<string, int> GetEquippedSetPieceCounts()
        {
            EnsureStatCache();
            return _setPieceCounts;
        }

        public IReadOnlyList<EquipmentSetBonus> GetActiveSetBonuses()
        {
            EnsureStatCache();
            return _activeSetBonuses;
        }

        public HyperDouble GetTotalEquipmentPower()
        {
            EnsureStatCache();
            return _totalEquipmentPower;
        }

        public double GetTotalStatBonus(RuneStatType type)
        {
            if (!Enum.IsDefined(typeof(RuneStatType), type))
                throw new ArgumentOutOfRangeException(nameof(type));

            EnsureStatCache();
            return _totalStatBonuses.TryGetValue(type, out double value) ? value : 0.0;
        }

        private void EnsureStatCache()
        {
            if (!_statCacheDirty)
                return;

            _setPieceCounts.Clear();
            _activeSetBonuses.Clear();
            _totalStatBonuses.Clear();
            _totalEquipmentPower = HyperDouble.Zero;

            foreach (KeyValuePair<EquipmentSlot, EquipmentItem> entry in _equippedItems)
            {
                EquipmentItem item = entry.Value;
                if (item == null)
                    continue;

                _totalEquipmentPower += item.GetEffectivePower();
                if (item.SetId != null)
                {
                    _setPieceCounts.TryGetValue(item.SetId, out int pieces);
                    _setPieceCounts[item.SetId] = pieces + 1;
                }

                for (int i = 0; i < item.Runes.Count; i++)
                {
                    SocketedRune rune = item.Runes[i];
                    if (rune != null)
                        AddStatBonus(rune.StatType, rune.Value);
                }
            }

            foreach (KeyValuePair<string, int> setCount in _setPieceCounts)
            {
                if (!_setDefinitions.TryGetValue(setCount.Key, out EquipmentSetDefinition definition))
                    continue;

                for (int i = 0; i < definition.Bonuses.Count; i++)
                {
                    EquipmentSetBonus bonus = definition.Bonuses[i];
                    if (setCount.Value < bonus.RequiredPieces)
                        break;

                    _activeSetBonuses.Add(bonus);
                    for (int j = 0; j < bonus.StatBonuses.Count; j++)
                    {
                        RuneStatBonus statBonus = bonus.StatBonuses[j];
                        AddStatBonus(statBonus.StatType, statBonus.Value);
                    }
                    _totalEquipmentPower *= bonus.PowerMultiplier;
                }
            }

            _statCacheDirty = false;
        }

        private void AddStatBonus(RuneStatType type, double value)
        {
            _totalStatBonuses.TryGetValue(type, out double current);
            _totalStatBonuses[type] = current + value;
        }

        private void AddToInventory(EquipmentItem item)
        {
            if (!Inventory.Contains(item))
                Inventory.Add(item);
        }

        private static void ValidateItem(EquipmentItem item)
        {
            if (item == null)
                throw new ArgumentNullException(nameof(item));
        }

        public void RestoreState(int highestPassedFloor, IEnumerable<EquipmentItem> equippedItems, IEnumerable<EquipmentItem> inventoryItems)
        {
            HighestPassedFloor = Math.Max(0, highestPassedFloor);
            Inventory.Clear();
            foreach (EquipmentSlot slot in Enum.GetValues(typeof(EquipmentSlot)))
                _equippedItems[slot] = null;

            if (equippedItems != null)
            {
                foreach (EquipmentItem item in equippedItems)
                {
                    if (item != null && Enum.IsDefined(typeof(EquipmentSlot), item.Slot))
                        _equippedItems[item.Slot] = item;
                }
            }
            if (inventoryItems != null)
            {
                foreach (EquipmentItem item in inventoryItems)
                {
                    if (item != null && !_equippedItems.ContainsValue(item) && !Inventory.Contains(item))
                        Inventory.Add(item);
                }
            }
            _statCacheDirty = true;
        }

        private void EnsureUnlocked()
        {
            if (!IsUnlocked)
                throw new InvalidOperationException($"Equipment unlocks at floor {UnlockFloor}.");
        }
    }
}
