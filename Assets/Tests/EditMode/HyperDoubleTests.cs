using System;
using System.Globalization;
using System.Numerics;
using CosmicOre.Numbers;
using NUnit.Framework;

namespace CosmicOre.Tests
{
    public class HyperDoubleTests
    {
        [Test]
        public void ZeroAndSignedZeroCanonicalizeConsistently()
        {
            HyperDouble posZero = HyperDouble.Create(0.0, 0L);
            HyperDouble negZero = HyperDouble.Create(-0.0, 500L);
            HyperDouble bigExpZero = HyperDouble.Create(0.0, BigInteger.Pow(10, 1000));

            Assert.That(posZero, Is.EqualTo(HyperDouble.Zero));
            Assert.That(negZero, Is.EqualTo(HyperDouble.Zero));
            Assert.That(bigExpZero, Is.EqualTo(HyperDouble.Zero));
            Assert.That(negZero.GetHashCode(), Is.EqualTo(HyperDouble.Zero.GetHashCode()));
            Assert.That(negZero.ToStorageString(), Is.EqualTo("hd1|0000000000000000|0"));
        }

        [Test]
        public void InvalidInputsThrowArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => HyperDouble.Create(double.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => HyperDouble.Create(double.PositiveInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => HyperDouble.Create(double.NegativeInfinity));
            Assert.Throws<ArgumentOutOfRangeException>(() => HyperDouble.Create(double.NaN, BigInteger.One));
        }

        [Test]
        public void DivisionByZeroThrowsDivideByZeroException()
        {
            HyperDouble positive = HyperDouble.Create(5.0, 10L);
            HyperDouble negative = HyperDouble.Create(-5.0, 10L);

            Assert.Throws<DivideByZeroException>(() => _ = positive / HyperDouble.Zero);
            Assert.Throws<DivideByZeroException>(() => _ = negative / HyperDouble.Zero);
            Assert.Throws<DivideByZeroException>(() => _ = HyperDouble.Zero / HyperDouble.Zero);
        }

        [Test]
        public void EquivalentFormsNormalizeToIdenticalCanonicalValuesAndHashes()
        {
            BigInteger exp = BigInteger.Pow(10, 1000);
            HyperDouble tenTimesExp = HyperDouble.Create(10.0, exp);
            HyperDouble oneTimesNextExp = HyperDouble.Create(1.0, exp + BigInteger.One);

            Assert.That(tenTimesExp, Is.EqualTo(oneTimesNextExp));
            Assert.That(tenTimesExp.GetHashCode(), Is.EqualTo(oneTimesNextExp.GetHashCode()));
            Assert.That(tenTimesExp.Mantissa, Is.EqualTo(1.0));
            Assert.That(tenTimesExp.Exponent, Is.EqualTo(exp + BigInteger.One));
        }

        [Test]
        public void FastPathPromotesCleanlyAcrossLongMaxValueBoundary()
        {
            HyperDouble nearMax = HyperDouble.Create(5.0, long.MaxValue);
            HyperDouble doubled = nearMax * HyperDouble.Create(2.0);

            Assert.That(doubled.Mantissa, Is.EqualTo(1.0));
            Assert.That(doubled.Exponent, Is.EqualTo(new BigInteger(long.MaxValue) + BigInteger.One));
            Assert.That(doubled > nearMax, Is.True);

            HyperDouble halved = doubled / HyperDouble.Create(2.0);
            Assert.That(halved, Is.EqualTo(nearMax));
        }

        [Test]
        public void ExponentCapAtTenThousandDigitsThrowsOverflowException()
        {
            BigInteger validMaxExp = BigInteger.Pow(10, HyperDouble.MaxExponentDigits) - BigInteger.One;
            BigInteger tooLargeExp = BigInteger.Pow(10, HyperDouble.MaxExponentDigits);

            HyperDouble maxVal = HyperDouble.Create(9.99, validMaxExp);
            Assert.That(maxVal.Exponent, Is.EqualTo(validMaxExp));

            Assert.Throws<OverflowException>(() => HyperDouble.Create(1.0, tooLargeExp));
            Assert.Throws<OverflowException>(() => HyperDouble.Create(1.0, -tooLargeExp));
            Assert.Throws<OverflowException>(() => _ = maxVal * HyperDouble.Create(10.0));
        }

        [Test]
        public void LargeScale1e100000000PreservesPrecisionWithinTolerance()
        {
            HyperDouble balance = HyperDouble.Pow10(100_000_000L);
            HyperDouble factor = HyperDouble.Create(1.15);
            HyperDouble increased = balance * factor;
            HyperDouble doubled = balance * HyperDouble.Create(2.0);

            Assert.That(balance < increased, Is.True);
            Assert.That(increased < doubled, Is.True);

            double relError = Math.Abs(increased.Mantissa - 1.15) / 1.15;
            Assert.That(relError, Is.LessThanOrEqualTo(1e-12));
            Assert.That(increased.Exponent, Is.EqualTo(new BigInteger(100_000_000L)));
        }

        [Test]
        public void TinyScale1eMinus1000PreservesOrderAndReciprocalProduct()
        {
            HyperDouble tiny = HyperDouble.Pow10(-1000L);
            HyperDouble inverse = HyperDouble.Pow10(1000L);
            HyperDouble product = tiny * inverse;

            Assert.That(tiny > HyperDouble.Zero, Is.True);
            Assert.That(tiny < HyperDouble.One, Is.True);
            Assert.That(-tiny < HyperDouble.Zero, Is.True);
            Assert.That(product, Is.EqualTo(HyperDouble.One));
        }

        [Test]
        public void Month5Ee1000SameExponentOrderingAffordabilityAndArithmeticPass()
        {
            BigInteger exp = BigInteger.Pow(10, 1000);
            HyperDouble x = HyperDouble.Create(1.0, exp);
            HyperDouble increased = x * HyperDouble.Create(1.15);
            HyperDouble doubled = x * HyperDouble.Create(2.0);

            // Ordering & exact affordability
            Assert.That(x < increased, Is.True);
            Assert.That(increased < doubled, Is.True);
            Assert.That(x >= doubled, Is.False);
            Assert.That(doubled >= x, Is.True);

            HyperDouble equalCost = HyperDouble.Create(1.0, exp);
            Assert.That(x >= equalCost, Is.True);

            // 15% multiplication accuracy
            double multError = Math.Abs(increased.Mantissa - 1.15) / 1.15;
            Assert.That(increased.Exponent, Is.EqualTo(exp));
            Assert.That(multError, Is.LessThanOrEqualTo(1e-12));

            // Subtraction accuracy
            HyperDouble diff = doubled - x;
            double subError = Math.Abs(diff.Mantissa - 1.0) / 1.0;
            Assert.That(diff.Exponent, Is.EqualTo(exp));
            Assert.That(subError, Is.LessThanOrEqualTo(1e-12));
        }

        [Test]
        public void CrossExponentComparisonAndPrecisionCutoffBehavePredictablyAtEe1000()
        {
            BigInteger exp = BigInteger.Pow(10, 1000);
            HyperDouble large = HyperDouble.Create(1.0, exp);
            HyperDouble distant = HyperDouble.Create(1.0, exp - 21);
            HyperDouble close = HyperDouble.Create(1.0, exp - 1);

            // Exact comparison across any gap
            Assert.That(large > distant, Is.True);
            Assert.That(distant < large, Is.True);

            // Gap > 17 drops below binary64 precision and returns larger operand cleanly
            Assert.That(large + distant, Is.EqualTo(large));
            Assert.That(distant + large, Is.EqualTo(large));

            // Gap 1 aligns accurately in both orders
            HyperDouble sumClose = large + close;
            Assert.That(sumClose.Mantissa, Is.EqualTo(1.1).Within(1e-15));
            Assert.That(sumClose.Exponent, Is.EqualTo(exp));
            Assert.That(close + large, Is.EqualTo(sumClose));
        }

        [Test]
        public void StorageStringRoundTripsAllScalesAndRejectsMalformedInput()
        {
            BigInteger exp = BigInteger.Pow(10, 1000);
            HyperDouble[] samples =
            {
                HyperDouble.Zero,
                HyperDouble.Create(-4.25, -1000L),
                HyperDouble.Create(1.15, 100_000_000L),
                HyperDouble.Create(2.5, exp)
            };

            foreach (HyperDouble sample in samples)
            {
                string encoded = sample.ToStorageString();
                bool parsed = HyperDouble.TryParseStorageString(encoded, out HyperDouble decoded);

                Assert.That(parsed, Is.True, $"Failed to parse: {encoded}");
                Assert.That(decoded, Is.EqualTo(sample));
                Assert.That(decoded.GetHashCode(), Is.EqualTo(sample.GetHashCode()));
            }

            // Invalid / malformed strings must fail cleanly
            Assert.That(HyperDouble.TryParseStorageString(null, out _), Is.False);
            Assert.That(HyperDouble.TryParseStorageString("", out _), Is.False);
            Assert.That(HyperDouble.TryParseStorageString("sv1|3FF0000000000000|0", out _), Is.False);
            Assert.That(HyperDouble.TryParseStorageString("hd1|3FF0000000000000|+5", out _), Is.False);
            Assert.That(HyperDouble.TryParseStorageString("hd1|0000000000000000|5", out _), Is.False);
            Assert.That(HyperDouble.TryParseStorageString("hd1|7FF8000000000000|0", out _), Is.False);
        }

        [Test]
        public void RatioToFloatPreventsOverflowAtExtremeScales()
        {
            BigInteger exp = BigInteger.Pow(10, 1000);
            HyperDouble half = HyperDouble.Create(5.0, exp - 1);
            HyperDouble full = HyperDouble.Create(1.0, exp);

            Assert.That(HyperDouble.RatioToFloat(half, full), Is.EqualTo(0.5f).Within(1e-5f));
            Assert.That(HyperDouble.RatioToFloat(full, full), Is.EqualTo(1.0f));
            Assert.That(HyperDouble.RatioToFloat(HyperDouble.Zero, full), Is.EqualTo(0.0f));
            Assert.Throws<DivideByZeroException>(() => HyperDouble.RatioToFloat(full, HyperDouble.Zero));
        }
    }
}
