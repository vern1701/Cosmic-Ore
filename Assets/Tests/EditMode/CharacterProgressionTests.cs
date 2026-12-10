using System;
using CosmicOre.Numbers;
using CosmicOre.Progression;
using CosmicOre.Systems;
using NUnit.Framework;

namespace CosmicOre.Tests.EditMode
{
    public class CharacterProgressionTests
    {
        private static double ToDouble(HyperDouble value)
        {
            return value.Mantissa * Math.Pow(10.0, (double)value.Exponent);
        }

        private static void AdvanceToLevel(CharacterProgressionModel model, int targetLevel)
        {
            while (model.Level < targetLevel)
                model.AddXp(model.GetXpRequiredForLevel(model.Level));
        }

        [Test]
        public void InitialState_HasNoPointsOrBonuses_AndMatchesUnlockRegistry()
        {
            var model = new CharacterProgressionModel();
            var registry = new SystemUnlockRegistry();

            Assert.That(CharacterProgressionModel.UnlockFloor, Is.EqualTo(201));
            Assert.That(registry.GetRequiredFloor(CosmicFeature.CharacterAndEquipment), Is.EqualTo((HyperDouble)201));
            Assert.That(registry.IsUnlocked(CosmicFeature.CharacterAndEquipment, (HyperDouble)200), Is.False);
            Assert.That(registry.IsUnlocked(CosmicFeature.CharacterAndEquipment, (HyperDouble)201), Is.True);
            Assert.That(model.Level, Is.EqualTo(1));
            Assert.That(model.CurrentXp, Is.EqualTo(HyperDouble.Zero));
            Assert.That(model.UnspentStatPoints, Is.Zero);
            Assert.That(model.UnspentTalentPoints, Is.Zero);
            Assert.That(model.UnspentTalentPoint, Is.Zero);
            foreach (CharacterAttribute attr in Enum.GetValues(typeof(CharacterAttribute)))
                Assert.That(model.GetAttributePoints(attr), Is.Zero, attr.ToString());
            Assert.That(model.GetStrengthDamageMultiplier(), Is.EqualTo(HyperDouble.One));
            Assert.That(model.GetAgilityCritChanceBonus(), Is.Zero);
            Assert.That(model.GetAgilityCritDamageMultiplier(), Is.EqualTo(1.0));
            Assert.That(model.GetLuckRarityMultiplier(), Is.EqualTo(1.0));
            Assert.That(model.GetFortuneCurrencyMultiplier(), Is.EqualTo(HyperDouble.One));
            Assert.That(model.GetHazardResistancePercent(), Is.Zero);
        }

        [TestCase(1, 100.0)]
        [TestCase(2, 125.0)]
        [TestCase(3, 156.25)]
        [TestCase(5, 244.140625)]
        public void XpCurve_MatchesSpecifiedFormula(int level, double expected)
        {
            var model = new CharacterProgressionModel();
            Assert.That(ToDouble(model.GetXpRequiredForLevel(level)), Is.EqualTo(expected).Within(1e-10));
        }

        [Test]
        public void XpCurve_SupportsValuesBeyondDoubleRange_AndRejectsInvalidLevels()
        {
            var model = new CharacterProgressionModel();
            HyperDouble required = model.GetXpRequiredForLevel(10000);
            Assert.That(required.Exponent > 308, Is.True);
            Assert.That(required, Is.GreaterThan(model.GetXpRequiredForLevel(9999)));
            Assert.Throws<ArgumentOutOfRangeException>(() => model.GetXpRequiredForLevel(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => model.GetXpRequiredForLevel(-1));
        }

        [Test]
        public void AddXp_AccumulatesUntilExactThreshold()
        {
            var model = new CharacterProgressionModel();
            model.AddXp((HyperDouble)40);
            Assert.That(model.Level, Is.EqualTo(1));
            Assert.That(ToDouble(model.CurrentXp), Is.EqualTo(40).Within(1e-10));
            model.AddXp((HyperDouble)60);
            Assert.That(model.Level, Is.EqualTo(2));
            Assert.That(model.CurrentXp, Is.EqualTo(HyperDouble.Zero));
            Assert.That(model.UnspentStatPoints, Is.EqualTo(3));
            Assert.That(model.UnspentTalentPoints, Is.Zero);
        }

        [Test]
        public void AddXp_MultipleLevels_CarriesRemainderAndAwardsEachLevel()
        {
            var model = new CharacterProgressionModel();
            model.AddXp((HyperDouble)399.75);
            Assert.That(model.Level, Is.EqualTo(4));
            Assert.That(ToDouble(model.CurrentXp), Is.EqualTo(18.5).Within(1e-10));
            Assert.That(model.UnspentStatPoints, Is.EqualTo(9));
            Assert.That(model.UnspentTalentPoints, Is.Zero);
        }

        [Test]
        public void TalentPoints_AreAwardedOnEveryFifthNewLevel()
        {
            var model = new CharacterProgressionModel();
            AdvanceToLevel(model, 4);
            Assert.That(model.UnspentTalentPoints, Is.Zero);
            AdvanceToLevel(model, 5);
            Assert.That(model.UnspentTalentPoints, Is.EqualTo(1));
            Assert.That(model.UnspentTalentPoint, Is.EqualTo(1));
            AdvanceToLevel(model, 9);
            Assert.That(model.UnspentTalentPoints, Is.EqualTo(1));
            AdvanceToLevel(model, 10);
            Assert.That(model.UnspentTalentPoints, Is.EqualTo(2));
            Assert.That(model.UnspentStatPoints, Is.EqualTo(27));
        }

        [Test]
        public void LargeSingleAward_CrossesMultipleTalentThresholds()
        {
            var model = new CharacterProgressionModel();
            HyperDouble xp = HyperDouble.Zero;
            for (int level = 1; level < 11; level++)
                xp += model.GetXpRequiredForLevel(level);
            model.AddXp(xp + (HyperDouble)1);
            Assert.That(model.Level, Is.EqualTo(11));
            Assert.That(ToDouble(model.CurrentXp), Is.EqualTo(1.0).Within(1e-9));
            Assert.That(model.UnspentStatPoints, Is.EqualTo(30));
            Assert.That(model.UnspentTalentPoints, Is.EqualTo(2));
        }

        [Test]
        public void XpExceedingPointCapacity_ThrowsWithoutChangingState()
        {
            var model = new CharacterProgressionModel();
            model.AddXp((HyperDouble)50);
            Assert.Throws<OverflowException>(() => model.AddXp(HyperDouble.Pow10(100_000_000L)));
            Assert.That(model.Level, Is.EqualTo(1));
            Assert.That(ToDouble(model.CurrentXp), Is.EqualTo(50).Within(1e-10));
            Assert.That(model.UnspentStatPoints, Is.Zero);
            Assert.That(model.UnspentTalentPoints, Is.Zero);
        }

        [Test]
        public void AllocateAttributes_TracksEachAttributeAndUnspentPoints()
        {
            var model = new CharacterProgressionModel();
            AdvanceToLevel(model, 6);
            Assert.That(model.AllocateAttribute(CharacterAttribute.Strength, 1), Is.True);
            Assert.That(model.AllocateAttribute(CharacterAttribute.Agility, 2), Is.True);
            Assert.That(model.AllocateAttribute(CharacterAttribute.Luck, 3), Is.True);
            Assert.That(model.AllocateAttribute(CharacterAttribute.Fortune, 4), Is.True);
            Assert.That(model.AllocateAttribute(CharacterAttribute.HazardResistance, 5), Is.True);
            Assert.That(model.UnspentStatPoints, Is.Zero);
            Assert.That(model.GetAttributePoints(CharacterAttribute.Strength), Is.EqualTo(1));
            Assert.That(model.GetAttributePoints(CharacterAttribute.Agility), Is.EqualTo(2));
            Assert.That(model.GetAttributePoints(CharacterAttribute.Luck), Is.EqualTo(3));
            Assert.That(model.GetAttributePoints(CharacterAttribute.Fortune), Is.EqualTo(4));
            Assert.That(model.GetAttributePoints(CharacterAttribute.HazardResistance), Is.EqualTo(5));
        }

        [Test]
        public void InvalidInputs_DoNotChangeState()
        {
            var model = new CharacterProgressionModel();
            AdvanceToLevel(model, 2);
            Assert.That(model.AllocateAttribute(CharacterAttribute.Strength, 0), Is.False);
            Assert.That(model.AllocateAttribute(CharacterAttribute.Strength, -1), Is.False);
            Assert.That(model.AllocateAttribute(CharacterAttribute.Strength, 4), Is.False);
            Assert.Throws<ArgumentOutOfRangeException>(() => model.AllocateAttribute((CharacterAttribute)5, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => model.GetAttributePoints((CharacterAttribute)(-1)));
            Assert.Throws<ArgumentOutOfRangeException>(() => model.AddXp((HyperDouble)(-1)));
            model.AddXp(HyperDouble.Zero);
            Assert.That(model.Level, Is.EqualTo(2));
            Assert.That(model.CurrentXp, Is.EqualTo(HyperDouble.Zero));
            Assert.That(model.UnspentStatPoints, Is.EqualTo(3));
            Assert.That(model.GetAttributePoints(CharacterAttribute.Strength), Is.Zero);
        }

        [Test]
        public void AttributeMultipliers_UseSpecifiedFormulas()
        {
            var model = new CharacterProgressionModel();
            AdvanceToLevel(model, 18);
            foreach (CharacterAttribute attr in Enum.GetValues(typeof(CharacterAttribute)))
                Assert.That(model.AllocateAttribute(attr, 10), Is.True);
            Assert.That(ToDouble(model.GetStrengthDamageMultiplier()), Is.EqualTo(Math.Pow(1.05, 10)).Within(1e-12));
            Assert.That(model.GetAgilityCritChanceBonus(), Is.EqualTo(0.02).Within(1e-12));
            Assert.That(model.GetAgilityCritDamageMultiplier(), Is.EqualTo(1.5).Within(1e-12));
            Assert.That(model.GetLuckRarityMultiplier(), Is.EqualTo(1.1).Within(1e-12));
            Assert.That(ToDouble(model.GetFortuneCurrencyMultiplier()), Is.EqualTo(Math.Pow(1.04, 10)).Within(1e-12));
            Assert.That(model.GetHazardResistancePercent(), Is.EqualTo(0.15).Within(1e-12));
        }

        [Test]
        public void HazardResistance_CapsAtNinetyPercent()
        {
            var model = new CharacterProgressionModel();
            AdvanceToLevel(model, 22);
            Assert.That(model.AllocateAttribute(CharacterAttribute.HazardResistance, 59), Is.True);
            Assert.That(model.GetHazardResistancePercent(), Is.EqualTo(0.885).Within(1e-12));
            Assert.That(model.AllocateAttribute(CharacterAttribute.HazardResistance, 1), Is.True);
            Assert.That(model.GetHazardResistancePercent(), Is.EqualTo(0.90).Within(1e-12));
            Assert.That(model.AllocateAttribute(CharacterAttribute.HazardResistance, 1), Is.True);
            Assert.That(model.GetHazardResistancePercent(), Is.EqualTo(0.90));
        }

        [Test]
        public void ResetAttributes_RefundsAllPoints_WithoutChangingProgression()
        {
            var model = new CharacterProgressionModel();
            AdvanceToLevel(model, 6);
            model.AddXp((HyperDouble)10);
            Assert.That(model.AllocateAttribute(CharacterAttribute.Strength, 4), Is.True);
            Assert.That(model.AllocateAttribute(CharacterAttribute.Fortune, 5), Is.True);
            Assert.That(model.UnspentStatPoints, Is.EqualTo(6));
            model.ResetAttributes();
            model.ResetAttributes();
            Assert.That(model.UnspentStatPoints, Is.EqualTo(15));
            foreach (CharacterAttribute attr in Enum.GetValues(typeof(CharacterAttribute)))
                Assert.That(model.GetAttributePoints(attr), Is.Zero);
            Assert.That(model.Level, Is.EqualTo(6));
            Assert.That(ToDouble(model.CurrentXp), Is.EqualTo(10).Within(1e-10));
            Assert.That(model.UnspentTalentPoints, Is.EqualTo(1));
            Assert.That(model.GetStrengthDamageMultiplier(), Is.EqualTo(HyperDouble.One));
            Assert.That(model.GetFortuneCurrencyMultiplier(), Is.EqualTo(HyperDouble.One));
            Assert.That(model.AllocateAttribute(CharacterAttribute.Agility, 15), Is.True);
        }
    }
}
