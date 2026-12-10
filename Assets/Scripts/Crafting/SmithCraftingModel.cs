using System;
using CosmicOre.Equipment;
using CosmicOre.Numbers;
using CosmicOre.Systems;

namespace CosmicOre.Crafting
{
    public enum CraftingDustTier
    {
        CommonDust,
        RefinedDust,
        CosmicDust,
        StarlightDust
    }

    public sealed class SmithCraftingModel
    {
        public const int UnlockFloor = 301;
        public const int MaximumRarityTier = ItemRarity.TotalTierCount - 1;
        public const long DustPerSynthesis = 10;
        public const long SynthesisGoldCostPerCraft = 10;

        private readonly long[] _dustCounts = new long[4];

        public int HighestPassedFloor { get; private set; }
        public bool IsUnlocked => HighestPassedFloor >= UnlockFloor;

        public SmithCraftingModel(int highestPassedFloor = 0)
        {
            HighestPassedFloor = Math.Max(0, highestPassedFloor);
        }

        public void SetHighestPassedFloor(int floor)
        {
            HighestPassedFloor = Math.Max(HighestPassedFloor, Math.Max(0, floor));
        }

        public long GetDustCount(CraftingDustTier tier)
        {
            ValidateDustTier(tier);
            return _dustCounts[(int)tier];
        }

        public void AddDust(CraftingDustTier tier, long amount)
        {
            ValidateDustTier(tier);
            if (amount < 0)
                throw new ArgumentOutOfRangeException(nameof(amount), "Dust amounts cannot be negative.");
            _dustCounts[(int)tier] = checked(_dustCounts[(int)tier] + amount);
        }

        public bool TryConsumeDust(CraftingDustTier tier, long amount)
        {
            ValidateDustTier(tier);
            if (amount <= 0)
                throw new ArgumentOutOfRangeException(nameof(amount), "Dust consumption must be positive.");

            int index = (int)tier;
            if (_dustCounts[index] < amount)
                return false;

            _dustCounts[index] -= amount;
            return true;
        }

        public bool SalvageItem(EquipmentLoadoutModel loadout, CurrencyWallet wallet, EquipmentItem item)
        {
            EnsureUnlocked();
            ValidateLoadoutAndWallet(loadout, wallet);
            if (item == null)
                throw new ArgumentNullException(nameof(item));

            foreach (var entry in loadout.EquippedItems)
            {
                if (ReferenceEquals(entry.Value, item))
                    return false;
            }

            int inventoryIndex = loadout.Inventory.IndexOf(item);
            if (inventoryIndex < 0)
                return false;

            long dustYield = GetSalvageDustYield(item.RarityTier);
            long updatedDustCount = checked(_dustCounts[(int)GetDustTier(item.RarityTier)] + dustYield);
            HyperDouble elementiumYield = GetSalvageElementiumYield(item);

            loadout.Inventory.RemoveAt(inventoryIndex);
            wallet.Add(CurrencyType.Elementium, elementiumYield);
            _dustCounts[(int)GetDustTier(item.RarityTier)] = updatedDustCount;
            return true;
        }

        public int SalvageAllBelowRarity(
            EquipmentLoadoutModel loadout,
            CurrencyWallet wallet,
            int maxRarityTierExclusive)
        {
            EnsureUnlocked();
            ValidateLoadoutAndWallet(loadout, wallet);
            if (maxRarityTierExclusive < 0 || maxRarityTierExclusive > MaximumRarityTier + 1)
                throw new ArgumentOutOfRangeException(nameof(maxRarityTierExclusive));

            int salvagedCount = 0;
            for (int i = loadout.Inventory.Count - 1; i >= 0; i--)
            {
                EquipmentItem item = loadout.Inventory[i];
                if (item.RarityTier < maxRarityTierExclusive && SalvageItem(loadout, wallet, item))
                    salvagedCount++;
            }
            return salvagedCount;
        }

        public bool SynthesizeDust(CraftingDustTier lowerTier, int craftCount, CurrencyWallet wallet)
        {
            EnsureUnlocked();
            ValidateDustTier(lowerTier);
            if (wallet == null)
                throw new ArgumentNullException(nameof(wallet));
            if ((int)lowerTier >= _dustCounts.Length - 1)
                throw new ArgumentOutOfRangeException(nameof(lowerTier), "Starlight Dust is already the highest tier.");
            if (craftCount <= 0)
                throw new ArgumentOutOfRangeException(nameof(craftCount), "Craft count must be positive.");

            long dustCost = checked((long)craftCount * DustPerSynthesis);
            long goldCost = checked((long)craftCount * SynthesisGoldCostPerCraft);
            if (_dustCounts[(int)lowerTier] < dustCost ||
                !wallet.CanAfford(CurrencyType.Gold, (HyperDouble)goldCost))
                return false;

            CraftingDustTier higherTier = (CraftingDustTier)((int)lowerTier + 1);
            long updatedHigherCount = checked(_dustCounts[(int)higherTier] + craftCount);
            if (!wallet.TrySpend(CurrencyType.Gold, (HyperDouble)goldCost))
                return false;

            _dustCounts[(int)lowerTier] -= dustCost;
            _dustCounts[(int)higherTier] = updatedHigherCount;
            return true;
        }

        public EquipmentItem CraftFromBlueprint(
            EquipmentLoadoutModel loadout,
            CurrencyWallet wallet,
            EquipmentSlot slot,
            CraftingDustTier dustTier,
            int prestigeLayer,
            string setId = null,
            int? seed = null,
            bool includeRarityVariance = true)
        {
            EnsureUnlocked();
            ValidateLoadoutAndWallet(loadout, wallet);
            ValidateDustTier(dustTier);
            if (!Enum.IsDefined(typeof(EquipmentSlot), slot))
                throw new ArgumentOutOfRangeException(nameof(slot));
            if (prestigeLayer < 0)
                throw new ArgumentOutOfRangeException(nameof(prestigeLayer));
            if (setId != null && string.IsNullOrWhiteSpace(setId))
                throw new ArgumentException("Set ID must be null or a non-empty identifier.", nameof(setId));

            const long dustCost = 1;
            int minimumRarityTier = Math.Min(MaximumRarityTier, Math.Min(prestigeLayer, MaximumRarityTier / 3) * 3);
            HyperDouble elementiumCost = (HyperDouble)5.0 * Pow(1.08, minimumRarityTier);
            HyperDouble goldCost = (HyperDouble)(100 + Math.Min(prestigeLayer, 1000000) * 10L);
            if (_dustCounts[(int)dustTier] < dustCost ||
                !wallet.CanAfford(CurrencyType.Elementium, elementiumCost) ||
                !wallet.CanAfford(CurrencyType.Gold, goldCost))
                return null;

            if (!wallet.TrySpend(CurrencyType.Elementium, elementiumCost))
                return null;
            if (!wallet.TrySpend(CurrencyType.Gold, goldCost))
            {
                wallet.Add(CurrencyType.Elementium, elementiumCost);
                return null;
            }

            int rarityTier = minimumRarityTier;
            if (includeRarityVariance)
            {
                Random random = seed.HasValue ? new Random(seed.Value) : new Random();
                rarityTier = Math.Min(MaximumRarityTier, minimumRarityTier + random.Next(0, 3));
            }
            var item = new EquipmentItem(
                Guid.NewGuid().ToString("N"),
                "Crafted Equipment",
                slot,
                rarityTier,
                itemLevel: 1,
                setId: setId);
            _dustCounts[(int)dustTier] -= dustCost;
            loadout.Inventory.Add(item);
            return item;
        }

        public bool ReforgeItem(
            EquipmentLoadoutModel loadout,
            CurrencyWallet wallet,
            EquipmentItem item,
            CraftingDustTier dustTier,
            bool rerollStat = true,
            int? seed = null)
        {
            EnsureUnlocked();
            ValidateLoadoutAndWallet(loadout, wallet);
            ValidateDustTier(dustTier);
            if (item == null)
                throw new ArgumentNullException(nameof(item));

            int equippedSocketIndex = -1;
            foreach (var entry in loadout.EquippedItems)
            {
                if (ReferenceEquals(entry.Value, item))
                {
                    equippedSocketIndex = 0;
                    break;
                }
            }
            bool isInInventory = loadout.Inventory.Contains(item);
            if (equippedSocketIndex < 0 && !isInInventory)
                throw new ArgumentException("Only items in this loadout can be reforged.", nameof(item));

            HyperDouble elementiumCost = (HyperDouble)10.0 * Pow(1.05, item.RarityTier);
            if (_dustCounts[(int)dustTier] < 1 ||
                !wallet.CanAfford(CurrencyType.Elementium, elementiumCost))
                return false;

            int socketIndex = 0;
            while (socketIndex < item.Runes.Count && item.Runes[socketIndex] == null)
                socketIndex++;
            if (socketIndex == item.Runes.Count)
                socketIndex = 0;

            Random random = seed.HasValue ? new Random(seed.Value) : new Random();
            SocketedRune previousRune = item.Runes[socketIndex];
            RuneStatType statType = previousRune == null || rerollStat
                ? (RuneStatType)random.Next(Enum.GetValues(typeof(RuneStatType)).Length)
                : previousRune.StatType;
            double value = previousRune == null
                ? 0.05 + random.NextDouble() * 0.20
                : previousRune.Value + 0.05 + random.NextDouble() * 0.05;
            var reforgedRune = new SocketedRune(statType, value);

            if (!wallet.TrySpend(CurrencyType.Elementium, elementiumCost))
                return false;
            _dustCounts[(int)dustTier]--;
            if (equippedSocketIndex >= 0)
                loadout.SocketRune(item, socketIndex, reforgedRune);
            else
                item.Runes[socketIndex] = reforgedRune;
            return true;
        }

        public static HyperDouble GetSalvageElementiumYield(EquipmentItem item)
        {
            if (item == null)
                throw new ArgumentNullException(nameof(item));

            return (HyperDouble)5.0 * Pow(1.08, item.RarityTier) * (HyperDouble)(1.0 + item.EnhancementLevel * 0.25);
        }

        public static CraftingDustTier GetDustTier(int rarityTier)
        {
            if (rarityTier < 0 || rarityTier > MaximumRarityTier)
                throw new ArgumentOutOfRangeException(nameof(rarityTier));
            if (rarityTier < 100)
                return CraftingDustTier.CommonDust;
            if (rarityTier < 300)
                return CraftingDustTier.RefinedDust;
            if (rarityTier < 550)
                return CraftingDustTier.CosmicDust;
            return CraftingDustTier.StarlightDust;
        }

        private static long GetSalvageDustYield(int rarityTier)
        {
            return 1L + rarityTier / 100L;
        }

        private static HyperDouble Pow(double value, int exponent)
        {
            HyperDouble result = HyperDouble.One;
            HyperDouble factor = (HyperDouble)value;
            int remaining = exponent;
            while (remaining > 0)
            {
                if ((remaining & 1) != 0)
                    result *= factor;
                remaining >>= 1;
                if (remaining > 0)
                    factor *= factor;
            }
            return result;
        }

        private static void ValidateDustTier(CraftingDustTier tier)
        {
            if (!Enum.IsDefined(typeof(CraftingDustTier), tier))
                throw new ArgumentOutOfRangeException(nameof(tier));
        }

        private static void ValidateLoadoutAndWallet(EquipmentLoadoutModel loadout, CurrencyWallet wallet)
        {
            if (loadout == null)
                throw new ArgumentNullException(nameof(loadout));
            if (wallet == null)
                throw new ArgumentNullException(nameof(wallet));
        }

        public void RestoreState(int highestPassedFloor, long[] dustCounts)
        {
            HighestPassedFloor = Math.Max(0, highestPassedFloor);
            Array.Clear(_dustCounts, 0, _dustCounts.Length);
            if (dustCounts != null)
            {
                int count = Math.Min(dustCounts.Length, _dustCounts.Length);
                for (int i = 0; i < count; i++)
                    _dustCounts[i] = Math.Max(0L, dustCounts[i]);
            }
        }

        private void EnsureUnlocked()
        {
            if (!IsUnlocked)
                throw new InvalidOperationException($"The Smith unlocks at floor {UnlockFloor}.");
        }
    }
}
