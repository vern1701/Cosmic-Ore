using System;
using System.Collections.Generic;
using CosmicOre.Numbers;

namespace CosmicOre.Equipment
{
    public enum EquipmentSlot
    {
        Head,
        Chest,
        Hands,
        Legs,
        Feet,
        Ring1,
        Ring2,
        Amulet
    }

    public enum RuneStatType
    {
        DamagePercent,
        CritChance,
        CritDamage,
        GoldMultiplier,
        RarityLuck,
        HazardResistance
    }

    public sealed class SocketedRune
    {
        public RuneStatType StatType { get; }
        public double Value { get; }

        public SocketedRune(RuneStatType statType, double value)
        {
            if (!Enum.IsDefined(typeof(RuneStatType), statType))
                throw new ArgumentOutOfRangeException(nameof(statType));
            if (double.IsNaN(value) || double.IsInfinity(value))
                throw new ArgumentOutOfRangeException(nameof(value), "Rune values must be finite.");

            StatType = statType;
            Value = value;
        }
    }

    public readonly struct RuneSocket
    {
        public int Index { get; }
        public SocketedRune Rune { get; }
        public bool IsOccupied => Rune != null;

        internal RuneSocket(int index, SocketedRune rune)
        {
            Index = index;
            Rune = rune;
        }
    }

    public sealed class EquipmentItem
    {
        public const int MaximumRarityTier = 752;

        public string Id { get; }
        public string Name { get; }
        public EquipmentSlot Slot { get; }
        public string SetId { get; }
        public int RarityTier { get; }
        public int ItemLevel { get; }
        public int EnhancementLevel { get; internal set; }
        public int MaxRuneSockets => RarityTier < 100 ? 1 : RarityTier < 400 ? 2 : 3;
        public List<SocketedRune> Runes { get; }

        public EquipmentItem(
            string id,
            string name,
            EquipmentSlot slot,
            int rarityTier,
            int itemLevel = 1,
            string setId = null,
            int enhancementLevel = 0)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ArgumentException("An equipment item must have an ID.", nameof(id));
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("An equipment item must have a name.", nameof(name));
            if (!Enum.IsDefined(typeof(EquipmentSlot), slot))
                throw new ArgumentOutOfRangeException(nameof(slot));
            if (rarityTier < 0 || rarityTier > MaximumRarityTier)
                throw new ArgumentOutOfRangeException(nameof(rarityTier), "Rarity tier must be between 0 and 752.");
            if (itemLevel < 1)
                throw new ArgumentOutOfRangeException(nameof(itemLevel), "Item level must be at least one.");
            if (enhancementLevel < 0)
                throw new ArgumentOutOfRangeException(nameof(enhancementLevel));

            Id = id;
            Name = name;
            Slot = slot;
            SetId = string.IsNullOrWhiteSpace(setId) ? null : setId;
            RarityTier = rarityTier;
            ItemLevel = itemLevel;
            EnhancementLevel = enhancementLevel;
            Runes = new List<SocketedRune>(MaxRuneSockets);
            for (int i = 0; i < MaxRuneSockets; i++)
                Runes.Add(null);
        }

        public HyperDouble GetBasePower()
        {
            return (HyperDouble)10.0 * Pow(1.12, ItemLevel - 1) * Pow(1.18, RarityTier);
        }

        public HyperDouble GetEffectivePower()
        {
            return GetBasePower() * Pow(1.10, EnhancementLevel);
        }

        public RuneSocket GetRuneSocket(int socketIndex)
        {
            ValidateSocketIndex(socketIndex);
            return new RuneSocket(socketIndex, Runes[socketIndex]);
        }

        internal void ValidateSocketIndex(int socketIndex)
        {
            if (socketIndex < 0 || socketIndex >= MaxRuneSockets)
                throw new ArgumentOutOfRangeException(nameof(socketIndex));
        }

        internal static HyperDouble Pow(double value, int exponent)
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
    }
}
