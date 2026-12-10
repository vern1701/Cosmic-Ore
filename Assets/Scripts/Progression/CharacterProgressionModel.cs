using System;
using CosmicOre.Numbers;

namespace CosmicOre.Progression
{
    public enum CharacterAttribute
    {
        Strength,
        Agility,
        Luck,
        Fortune,
        HazardResistance
    }

    public sealed class CharacterProgressionModel
    {
        public const int UnlockFloor = 201;

        // Twice the geometric-series upper bound leaves room for floating-point rounding.
        private static readonly HyperDouble OverflowXpUpperBound =
            HyperDouble.Create(800) * IntegerPower(1.25, int.MaxValue / 3 + 1);

        private readonly int[] _attributePoints = new int[5];

        public int Level { get; private set; } = 1;
        public HyperDouble CurrentXp { get; private set; } = HyperDouble.Zero;
        public int UnspentStatPoints { get; private set; }
        public int UnspentTalentPoints { get; private set; }
        public int UnspentTalentPoint => UnspentTalentPoints;

        public HyperDouble GetXpRequiredForLevel(int level)
        {
            if (level < 1)
                throw new ArgumentOutOfRangeException(nameof(level));

            return HyperDouble.Create(100) * IntegerPower(1.25, level - 1);
        }

        public void AddXp(HyperDouble amount)
        {
            if (amount.Sign < 0)
                throw new ArgumentOutOfRangeException(nameof(amount));

            HyperDouble xp = CurrentXp + amount;
            if (xp > OverflowXpUpperBound)
                throw new OverflowException("The maximum number of character stat points has been reached.");

            int level = Level;
            int statPoints = UnspentStatPoints;
            int talentPoints = UnspentTalentPoints;
            HyperDouble required = GetXpRequiredForLevel(level);

            while (xp >= required)
            {
                if (level - 1 >= int.MaxValue / 3)
                    throw new OverflowException("The maximum number of character stat points has been reached.");

                xp -= required;
                level++;
                statPoints += 3;
                if (level % 5 == 0)
                    talentPoints++;
                required = GetXpRequiredForLevel(level);
            }

            CurrentXp = xp;
            Level = level;
            UnspentStatPoints = statPoints;
            UnspentTalentPoints = talentPoints;
        }

        public int GetAttributePoints(CharacterAttribute attr)
        {
            return _attributePoints[GetAttributeIndex(attr)];
        }

        public bool AllocateAttribute(CharacterAttribute attr, int points)
        {
            int index = GetAttributeIndex(attr);
            if (points <= 0 || points > UnspentStatPoints)
                return false;

            _attributePoints[index] += points;
            UnspentStatPoints -= points;
            return true;
        }

        public void ResetAttributes()
        {
            for (int i = 0; i < _attributePoints.Length; i++)
            {
                UnspentStatPoints += _attributePoints[i];
                _attributePoints[i] = 0;
            }
        }

        public HyperDouble GetStrengthDamageMultiplier()
        {
            return IntegerPower(1.05, GetAttributePoints(CharacterAttribute.Strength));
        }

        public double GetAgilityCritChanceBonus()
        {
            return GetAttributePoints(CharacterAttribute.Agility) * 0.002;
        }

        public double GetAgilityCritDamageMultiplier()
        {
            return 1.0 + GetAttributePoints(CharacterAttribute.Agility) * 0.05;
        }

        public double GetLuckRarityMultiplier()
        {
            return 1.0 + GetAttributePoints(CharacterAttribute.Luck) * 0.01;
        }

        public HyperDouble GetFortuneCurrencyMultiplier()
        {
            return IntegerPower(1.04, GetAttributePoints(CharacterAttribute.Fortune));
        }

        public double GetHazardResistancePercent()
        {
            return Math.Min(0.90, GetAttributePoints(CharacterAttribute.HazardResistance) * 0.015);
        }

        private static int GetAttributeIndex(CharacterAttribute attr)
        {
            int index = (int)attr;
            if (index < (int)CharacterAttribute.Strength || index > (int)CharacterAttribute.HazardResistance)
                throw new ArgumentOutOfRangeException(nameof(attr));
            return index;
        }

        public int[] CaptureAttributePoints()
        {
            return (int[])_attributePoints.Clone();
        }

        public void RestoreState(int level, HyperDouble currentXp, int unspentStatPoints, int unspentTalentPoints, int[] attributePoints)
        {
            Level = Math.Max(1, level);
            CurrentXp = currentXp.Sign < 0 ? HyperDouble.Zero : currentXp;
            UnspentStatPoints = Math.Max(0, unspentStatPoints);
            UnspentTalentPoints = Math.Max(0, unspentTalentPoints);
            Array.Clear(_attributePoints, 0, _attributePoints.Length);
            if (attributePoints != null)
            {
                int count = Math.Min(attributePoints.Length, _attributePoints.Length);
                for (int i = 0; i < count; i++)
                    _attributePoints[i] = Math.Max(0, attributePoints[i]);
            }
        }

        private static HyperDouble IntegerPower(double value, int exponent)
        {
            HyperDouble result = HyperDouble.One;
            HyperDouble factor = HyperDouble.Create(value);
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
