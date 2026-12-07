using System;
using System.Numerics;
using CosmicOre.Numbers;
using NUnit.Framework;

namespace CosmicOre.Tests.EditMode
{
    public class HyperDoubleFormatterTests
    {
        private static HyperDouble FromDouble(double value)
        {
            return value;
        }

        private static HyperDouble Make(double mantissa, long exponent)
        {
            return FromDouble(mantissa) * HyperDouble.Pow10(exponent);
        }

        [Test]
        public void SpecialValues_FormatCorrectly()
        {
            Assert.AreEqual("0", HyperDoubleFormatter.Format(HyperDouble.Zero));
            Assert.AreEqual("0", HyperDoubleFormatter.Format(FromDouble(0.0)));
            Assert.Throws<ArgumentOutOfRangeException>(() => FromDouble(double.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => FromDouble(double.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => FromDouble(double.NegativeInfinity));
        }

        [Test]
        public void SmallNumbers_BelowThousand_FormatCleanly()
        {
            Assert.AreEqual("5", HyperDoubleFormatter.Format(FromDouble(5.0)));
            Assert.AreEqual("250", HyperDoubleFormatter.Format(FromDouble(250.0)));
            Assert.AreEqual("999", HyperDoubleFormatter.Format(FromDouble(999.0)));
            Assert.AreEqual("-42", HyperDoubleFormatter.Format(FromDouble(-42.0)));
            Assert.AreEqual("12.345", HyperDoubleFormatter.Format(FromDouble(12.345)));
        }

        [Test]
        public void BaseAbbreviations_MatchSpreadsheetWithThreeDecimals()
        {
            Assert.AreEqual("1.000K", HyperDoubleFormatter.Format(HyperDouble.Pow10(3)));
            Assert.AreEqual("15.007K", HyperDoubleFormatter.Format(Make(1.5007, 4)));
            Assert.AreEqual("73.775K", HyperDoubleFormatter.Format(Make(7.3775, 4)));
            Assert.AreEqual("1.638M", HyperDoubleFormatter.Format(Make(1.638, 6)));
            Assert.AreEqual("838.861M", HyperDoubleFormatter.Format(Make(8.38861, 8)));
            Assert.AreEqual("1.000B", HyperDoubleFormatter.Format(HyperDouble.Pow10(9)));
            Assert.AreEqual("1.000T", HyperDoubleFormatter.Format(HyperDouble.Pow10(12)));
            Assert.AreEqual("1.000Qa", HyperDoubleFormatter.Format(HyperDouble.Pow10(15)));
            Assert.AreEqual("1.000Qi", HyperDoubleFormatter.Format(HyperDouble.Pow10(18)));
            Assert.AreEqual("1.000Sx", HyperDoubleFormatter.Format(HyperDouble.Pow10(21)));
            Assert.AreEqual("1.000Sp", HyperDoubleFormatter.Format(HyperDouble.Pow10(24)));
            Assert.AreEqual("1.000Oc", HyperDoubleFormatter.Format(HyperDouble.Pow10(27)));
            Assert.AreEqual("1.000No", HyperDoubleFormatter.Format(HyperDouble.Pow10(30)));
        }

        [Test]
        public void ProceduralAbbreviations_MatchSpreadsheetMilestones()
        {
            // Tens & Ones (10^33 to 10^300)
            Assert.AreEqual("1.000Dc", HyperDoubleFormatter.Format(HyperDouble.Pow10(33)));
            Assert.AreEqual("1.000UDc", HyperDoubleFormatter.Format(HyperDouble.Pow10(36)));
            Assert.AreEqual("1.000DDc", HyperDoubleFormatter.Format(HyperDouble.Pow10(39)));
            Assert.AreEqual("1.000Vg", HyperDoubleFormatter.Format(HyperDouble.Pow10(63)));
            Assert.AreEqual("1.000Tg", HyperDoubleFormatter.Format(HyperDouble.Pow10(93)));
            Assert.AreEqual("1.000NNg", HyperDoubleFormatter.Format(HyperDouble.Pow10(300)));

            // Hundreds (10^303 to 10^3000)
            Assert.AreEqual("1.000Ce", HyperDoubleFormatter.Format(HyperDouble.Pow10(303)));
            Assert.AreEqual("1.000CeU", HyperDoubleFormatter.Format(HyperDouble.Pow10(306)));
            Assert.AreEqual("1.000CeUDc", HyperDoubleFormatter.Format(HyperDouble.Pow10(336)));
            Assert.AreEqual("1.000DuCe", HyperDoubleFormatter.Format(HyperDouble.Pow10(603)));
            Assert.AreEqual("1.000TrCe", HyperDoubleFormatter.Format(HyperDouble.Pow10(903)));
            Assert.AreEqual("1.000QaCe", HyperDoubleFormatter.Format(HyperDouble.Pow10(1203)));
            Assert.AreEqual("1.000NCeNNg", HyperDoubleFormatter.Format(HyperDouble.Pow10(3000)));

            // Millia tiers (10^3003 to 10^100,000)
            Assert.AreEqual("1.000Mi", HyperDoubleFormatter.Format(HyperDouble.Pow10(3003)));
            Assert.AreEqual("1.000MiU", HyperDoubleFormatter.Format(HyperDouble.Pow10(3006)));
            Assert.AreEqual("1.000MiCe", HyperDoubleFormatter.Format(HyperDouble.Pow10(3303)));
            Assert.AreEqual("1.000DuMi", HyperDoubleFormatter.Format(HyperDouble.Pow10(6003)));
            Assert.AreEqual("1.000TrMi", HyperDoubleFormatter.Format(HyperDouble.Pow10(9003)));
            Assert.AreEqual("1.000QaMi", HyperDoubleFormatter.Format(HyperDouble.Pow10(12003)));

            // Upper bound just below 10^100,000:
            // 10^99,999 -> groupIndex = 33,333 -> illionIndex = 33,332 (33 = TTg, 332 = TrCeDTg)
            Assert.AreEqual("1.000TTgMiTrCeDTg", HyperDoubleFormatter.Format(HyperDouble.Pow10(99999)));
        }

        [Test]
        public void RoundingRollover_AdvancesTierCleanly()
        {
            // 999.9999K should round up to 1.000M, not 1000.000K
            HyperDouble nearMillion = Make(9.999999, 5);
            Assert.AreEqual("1.000M", HyperDoubleFormatter.Format(nearMillion));
        }

        [Test]
        public void NotationToggle_ScientificAndEngineering_WorkAsExpected()
        {
            HyperDouble sample = Make(1.25, 7); // 12,500,000

            Assert.AreEqual("12.500M", HyperDoubleFormatter.Format(sample, NotationMode.Standard));
            Assert.AreEqual("1.250e7", HyperDoubleFormatter.Format(sample, NotationMode.Scientific));
            Assert.AreEqual("12.500e6", HyperDoubleFormatter.Format(sample, NotationMode.Engineering));
        }

        [Test]
        public void ThresholdTransitions_At100kAnd1M_WorkAsExpected()
        {
            // At 10^100,000, Standard transitions smoothly to Scientific
            HyperDouble at100k = HyperDouble.Pow10(100000);
            Assert.AreEqual("1.000e100000", HyperDoubleFormatter.Format(at100k, NotationMode.Standard));

            // At 10^1,000,000, all modes transition to Layered (ee) notation
            HyperDouble at1M = HyperDouble.Pow10(1000000);
            Assert.AreEqual("ee6.000", HyperDoubleFormatter.Format(at1M, NotationMode.Standard));
            Assert.AreEqual("ee6.000", HyperDoubleFormatter.Format(at1M, NotationMode.Scientific));
            Assert.AreEqual("ee6.000", HyperDoubleFormatter.Format(at1M, NotationMode.Engineering));
        }
    }
}
