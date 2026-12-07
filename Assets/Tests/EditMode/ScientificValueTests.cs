using System;
using System.Globalization;
using CosmicOre.Numbers;
using NUnit.Framework;

namespace CosmicOre.Tests
{
    public class ScientificValueTests
    {
        [Test]
        public void DefaultAndSignedZeroAreCanonical()
        {
            ScientificValue defaultValue = default;
            ScientificValue negativeZero = ScientificValue.Create(-0.0, long.MaxValue);

            Assert.That(defaultValue.Mantissa, Is.Zero);
            Assert.That(defaultValue.Exponent, Is.Zero);
            Assert.That(negativeZero.Mantissa, Is.Zero);
            Assert.That(negativeZero.Exponent, Is.Zero);
            Assert.That(defaultValue.CompareTo(negativeZero), Is.Zero);
        }

        [TestCase(1.0, long.MaxValue)]
        [TestCase(-1.0, long.MinValue)]
        public void ArithmeticZeroResultsAreCanonicalAndStorable(double sign, long exponent)
        {
            ScientificValue zero = ScientificValue.Create(-0.0);
            ScientificValue value = ScientificValue.Create(sign, exponent);
            ScientificValue opposite = ScientificValue.Create(-sign, exponent);
            ScientificValue[] results =
            {
                ScientificValue.Add(zero, zero),
                ScientificValue.Add(value, opposite),
                ScientificValue.Subtract(value, value),
                ScientificValue.Multiply(zero, value),
                ScientificValue.Multiply(value, zero),
                ScientificValue.Divide(zero, value)
            };

            foreach (ScientificValue result in results)
            {
                Assert.That(BitConverter.DoubleToInt64Bits(result.Mantissa), Is.EqualTo(0L));
                Assert.That(result.Exponent, Is.Zero);
                Assert.That(result.ToStorageString(), Is.EqualTo("sv1|0000000000000000|0"));
                Assert.That(ScientificValue.TryParseStorageString(result.ToStorageString(),
                    out ScientificValue restored), Is.True);
                Assert.That(restored, Is.EqualTo(zero));
            }
        }

        [TestCase(125.0, 0L, 1.25, 2L)]
        [TestCase(-0.125, 0L, -1.25, -1L)]
        [TestCase(10.0, 999L, 1.0, 1000L)]
        public void CreateNormalizesFiniteMantissa(double input, long exponent, double expectedMantissa, long expectedExponent)
        {
            ScientificValue value = ScientificValue.Create(input, exponent);

            Assert.That(value.Mantissa, Is.EqualTo(expectedMantissa).Within(1e-14));
            Assert.That(value.Exponent, Is.EqualTo(expectedExponent));
        }

        [TestCase(-10.0, long.MaxValue - 1, -1.0, long.MaxValue)]
        [TestCase(-0.5, long.MinValue + 1, -5.0, long.MinValue)]
        public void NegativeNormalizationReachesExponentLimitAndRoundTrips(
            double mantissa, long exponent, double expectedMantissa, long expectedExponent)
        {
            ScientificValue value = ScientificValue.Create(mantissa, exponent);

            Assert.That(value.Mantissa, Is.EqualTo(expectedMantissa));
            Assert.That(value.Exponent, Is.EqualTo(expectedExponent));
            Assert.That(value.CompareTo(ScientificValue.Create(0)), Is.LessThan(0));
            Assert.That(ScientificValue.TryParseStorageString(value.ToStorageString(),
                out ScientificValue restored), Is.True);
            Assert.That(restored, Is.EqualTo(value));
        }

        [TestCase(100.0, long.MaxValue - 2, long.MaxValue - 1, 1.0, long.MaxValue)]
        [TestCase(-100.0, long.MaxValue - 2, long.MaxValue - 1, -1.0, long.MaxValue)]
        [TestCase(0.01, long.MinValue + 2, long.MinValue + 1, 1.0, long.MinValue)]
        public void MultiStepNormalizationAtExponentLimitDistinguishesOverflow(
            double mantissa, long validExponent, long invalidExponent, double expectedMantissa, long expectedExponent)
        {
            ScientificValue value = ScientificValue.Create(mantissa, validExponent);

            Assert.That(value.Mantissa, Is.EqualTo(expectedMantissa));
            Assert.That(value.Exponent, Is.EqualTo(expectedExponent));
            Assert.That(ScientificValue.TryParseStorageString(value.ToStorageString(),
                out ScientificValue restored), Is.True);
            Assert.That(restored, Is.EqualTo(value));
            Assert.Throws<OverflowException>(() => ScientificValue.Create(mantissa, invalidExponent));
        }

        [TestCase(1.0)]
        [TestCase(-1.0)]
        public void CreatePreservesSmallestNonzeroDouble(double sign)
        {
            ScientificValue value = ScientificValue.Create(sign * double.Epsilon);

            Assert.That(value.Mantissa, Is.EqualTo(sign * 4.9406564584124654).Within(5e-12));
            Assert.That(value.Exponent, Is.EqualTo(-324));
            Assert.That(value.CompareTo(ScientificValue.Create(0)), Is.EqualTo((int)sign));
        }

        [TestCase(1.0)]
        [TestCase(-1.0)]
        public void CreateNormalizesLargestFiniteDouble(double sign)
        {
            ScientificValue value = ScientificValue.Create(sign * double.MaxValue);

            Assert.That(value.Mantissa, Is.EqualTo(sign * 1.7976931348623157).Within(2e-12));
            Assert.That(value.Exponent, Is.EqualTo(308));
            Assert.That(value.CompareTo(ScientificValue.Create(0)), Is.EqualTo((int)sign));
        }

        [TestCase(double.Epsilon, long.MinValue + 324, long.MinValue + 323, 4.9406564584124654, long.MinValue)]
        [TestCase(-double.Epsilon, long.MinValue + 324, long.MinValue + 323, -4.9406564584124654, long.MinValue)]
        [TestCase(double.MaxValue, long.MaxValue - 308, long.MaxValue - 307, 1.7976931348623157, long.MaxValue)]
        public void ExtremeDoubleNormalizationRespectsExponentLimits(
            double mantissa, long validExponent, long invalidExponent, double expectedMantissa, long expectedExponent)
        {
            ScientificValue value = ScientificValue.Create(mantissa, validExponent);

            Assert.That(value.Mantissa, Is.EqualTo(expectedMantissa).Within(Math.Abs(expectedMantissa) * 1e-12));
            Assert.That(value.Exponent, Is.EqualTo(expectedExponent));
            Assert.That(ScientificValue.TryParseStorageString(value.ToStorageString(),
                out ScientificValue restored), Is.True);
            Assert.That(restored, Is.EqualTo(value));
            Assert.Throws<OverflowException>(() => ScientificValue.Create(mantissa, invalidExponent));
        }

        [Test]
        public void CompareOrdersTinyLargeAndNegativeValues()
        {
            ScientificValue zero = ScientificValue.Create(0);
            ScientificValue tiny = ScientificValue.Create(1, -1000);
            ScientificValue large = ScientificValue.Create(1, 100000000);
            ScientificValue doubledLarge = ScientificValue.Create(2, 100000000);
            ScientificValue negativeLarge = ScientificValue.Create(-1, 100000000);
            ScientificValue negativeTiny = ScientificValue.Create(-1, -1000);

            Assert.That(negativeLarge.CompareTo(negativeTiny), Is.LessThan(0));
            Assert.That(negativeTiny.CompareTo(zero), Is.LessThan(0));
            Assert.That(zero.CompareTo(tiny), Is.LessThan(0));
            Assert.That(tiny.CompareTo(large), Is.LessThan(0));
            Assert.That(large.CompareTo(doubledLarge), Is.LessThan(0));
            Assert.That(doubledLarge.CompareTo(large), Is.GreaterThan(0));
        }

        [TestCase(1.0, 1)]
        [TestCase(-1.0, -1)]
        public void CompareOrdersOppositeExponentLimitsAfterStorageRoundTrip(double sign, int expectedOrder)
        {
            ScientificValue smallestMagnitude = ScientificValue.Create(sign, long.MinValue);
            ScientificValue largestMagnitude = ScientificValue.Create(sign, long.MaxValue);

            Assert.That(ScientificValue.TryParseStorageString(smallestMagnitude.ToStorageString(),
                out ScientificValue restoredSmall), Is.True);
            Assert.That(ScientificValue.TryParseStorageString(largestMagnitude.ToStorageString(),
                out ScientificValue restoredLarge), Is.True);
            Assert.That(restoredSmall, Is.EqualTo(smallestMagnitude));
            Assert.That(restoredLarge, Is.EqualTo(largestMagnitude));
            Assert.That(restoredLarge.CompareTo(restoredSmall), Is.EqualTo(expectedOrder));
            Assert.That(restoredSmall.CompareTo(restoredLarge), Is.EqualTo(-expectedOrder));
            Assert.That(restoredSmall.CompareTo(ScientificValue.Create(0)), Is.EqualTo(expectedOrder));
            Assert.That(restoredLarge.CompareTo(ScientificValue.Create(0)), Is.EqualTo(expectedOrder));
        }

        [TestCase(long.MinValue)]
        [TestCase(100000000L)]
        [TestCase(long.MaxValue - 1)]
        public void CompareOrdersAdjacentExponentsForBothSigns(long lowerExponent)
        {
            ScientificValue positiveLower = ScientificValue.Create(9, lowerExponent);
            ScientificValue positiveHigher = ScientificValue.Create(1, lowerExponent + 1);
            ScientificValue negativeLower = ScientificValue.Create(-9, lowerExponent);
            ScientificValue negativeHigher = ScientificValue.Create(-1, lowerExponent + 1);

            Assert.That(positiveLower.CompareTo(positiveHigher), Is.LessThan(0));
            Assert.That(positiveHigher.CompareTo(positiveLower), Is.GreaterThan(0));
            Assert.That(negativeLower.CompareTo(negativeHigher), Is.GreaterThan(0));
            Assert.That(negativeHigher.CompareTo(negativeLower), Is.LessThan(0));
            Assert.That(negativeHigher.CompareTo(positiveHigher), Is.LessThan(0));
        }

        [Test]
        public void CompareRecognizesEquivalentNormalizedValues()
        {
            ScientificValue first = ScientificValue.Create(10, 4);
            ScientificValue second = ScientificValue.Create(1, 5);

            Assert.That(first.CompareTo(second), Is.Zero);
            Assert.That(second.CompareTo(first), Is.Zero);
        }

        [TestCase(0L)]
        [TestCase(100000000L)]
        public void CompareDistinguishesCloseValuesAcrossPowerOfTenAfterRoundTrip(long scale)
        {
            ScientificValue below = ScientificValue.Create(9.999999999999998, scale - 1);
            ScientificValue boundary = ScientificValue.Create(1, scale);
            ScientificValue above = ScientificValue.Create(1.0000000000000002, scale);

            Assert.That(below.CompareTo(boundary), Is.LessThan(0));
            Assert.That(above.CompareTo(boundary), Is.GreaterThan(0));
            Assert.That(ScientificValue.TryParseStorageString(below.ToStorageString(),
                out ScientificValue restoredBelow), Is.True);
            Assert.That(ScientificValue.TryParseStorageString(boundary.ToStorageString(),
                out ScientificValue restoredBoundary), Is.True);
            Assert.That(ScientificValue.TryParseStorageString(above.ToStorageString(),
                out ScientificValue restoredAbove), Is.True);
            Assert.That(restoredBelow, Is.EqualTo(below));
            Assert.That(restoredBoundary, Is.EqualTo(boundary));
            Assert.That(restoredAbove, Is.EqualTo(above));
            Assert.That(restoredBelow.CompareTo(restoredBoundary), Is.LessThan(0));
            Assert.That(restoredAbove.CompareTo(restoredBoundary), Is.GreaterThan(0));
        }

        [TestCase(0L)]
        [TestCase(100000000L)]
        public void CompareNegativeValuesAcrossPowerOfTenAfterRoundTrip(long scale)
        {
            ScientificValue below = ScientificValue.Create(-1.0000000000000002, scale);
            ScientificValue boundary = ScientificValue.Create(-1, scale);
            ScientificValue above = ScientificValue.Create(-9.999999999999998, scale - 1);

            Assert.That(below.CompareTo(boundary), Is.LessThan(0));
            Assert.That(above.CompareTo(boundary), Is.GreaterThan(0));
            Assert.That(ScientificValue.TryParseStorageString(below.ToStorageString(),
                out ScientificValue restoredBelow), Is.True);
            Assert.That(ScientificValue.TryParseStorageString(boundary.ToStorageString(),
                out ScientificValue restoredBoundary), Is.True);
            Assert.That(ScientificValue.TryParseStorageString(above.ToStorageString(),
                out ScientificValue restoredAbove), Is.True);
            Assert.That(restoredBelow, Is.EqualTo(below));
            Assert.That(restoredBoundary, Is.EqualTo(boundary));
            Assert.That(restoredAbove, Is.EqualTo(above));
            Assert.That(restoredBelow.CompareTo(restoredBoundary), Is.LessThan(0));
            Assert.That(restoredBoundary.CompareTo(restoredAbove), Is.LessThan(0));
            Assert.That(restoredAbove.CompareTo(restoredBoundary), Is.GreaterThan(0));
        }

        [TestCase(long.MinValue)]
        [TestCase(100000000L)]
        [TestCase(long.MaxValue)]
        public void CompareOrdersSignedMantissasAtSameExponent(long exponent)
        {
            ScientificValue[] ordered =
            {
                ScientificValue.Create(-9, exponent),
                ScientificValue.Create(-1, exponent),
                ScientificValue.Create(0),
                ScientificValue.Create(1, exponent),
                ScientificValue.Create(9, exponent)
            };

            for (int i = 0; i < ordered.Length; i++)
            {
                Assert.That(ordered[i].CompareTo(ordered[i]), Is.Zero);
                for (int j = i + 1; j < ordered.Length; j++)
                {
                    Assert.That(ordered[i].CompareTo(ordered[j]), Is.LessThan(0));
                    Assert.That(ordered[j].CompareTo(ordered[i]), Is.GreaterThan(0));
                }
            }
        }

        [Test]
        public void EqualityAndHashCodeAgreeForEquivalentValuesAndZero()
        {
            ScientificValue first = ScientificValue.Create(10, 4);
            ScientificValue second = ScientificValue.Create(1, 5);
            ScientificValue zero = default;
            ScientificValue negativeZero = ScientificValue.Create(-0.0, long.MaxValue);

            Assert.That(first, Is.EqualTo(second));
            Assert.That(first.GetHashCode(), Is.EqualTo(second.GetHashCode()));
            Assert.That(first == second, Is.True);
            Assert.That(first != second, Is.False);
            Assert.That(zero, Is.EqualTo(negativeZero));
            Assert.That(zero.GetHashCode(), Is.EqualTo(negativeZero.GetHashCode()));
        }

        [Test]
        public void EqualityDistinguishesDifferentValues()
        {
            ScientificValue first = ScientificValue.Create(1, 100000000);
            ScientificValue second = ScientificValue.Create(2, 100000000);

            Assert.That(first.Equals(second), Is.False);
            Assert.That(first == second, Is.False);
            Assert.That(first != second, Is.True);
        }

        [TestCase(long.MinValue)]
        [TestCase(100000000L)]
        [TestCase(long.MaxValue)]
        public void AdjacentStoredMantissasRemainDistinctDictionaryKeys(long exponent)
        {
            ScientificValue first = ScientificValue.Create(1, exponent);
            ScientificValue second = ScientificValue.Create(1.0000000000000002, exponent);
            var values = new System.Collections.Generic.Dictionary<ScientificValue, string>
            {
                [first] = "first",
                [second] = "second"
            };

            Assert.That(first.CompareTo(second), Is.LessThan(0));
            Assert.That(first, Is.Not.EqualTo(second));
            Assert.That(values.Count, Is.EqualTo(2));
            Assert.That(ScientificValue.TryParseStorageString(first.ToStorageString(),
                out ScientificValue restoredFirst), Is.True);
            Assert.That(ScientificValue.TryParseStorageString(second.ToStorageString(),
                out ScientificValue restoredSecond), Is.True);
            Assert.That(values[restoredFirst], Is.EqualTo("first"));
            Assert.That(values[restoredSecond], Is.EqualTo("second"));
        }

        [TestCase(0L)]
        [TestCase(100000000L)]
        public void CalculatedValueRetainsDictionaryKeyIdentityAfterStorageRoundTrip(long scale)
        {
            ScientificValue calculated = ScientificValue.Multiply(
                ScientificValue.Create(100, scale), ScientificValue.Create(1.15));
            var values = new System.Collections.Generic.Dictionary<ScientificValue, string>
            {
                [calculated] = "upgrade cost"
            };

            Assert.That(ScientificValue.TryParseStorageString(calculated.ToStorageString(),
                out ScientificValue restored), Is.True);
            Assert.That(restored, Is.EqualTo(calculated));
            Assert.That(restored.GetHashCode(), Is.EqualTo(calculated.GetHashCode()));
            Assert.That(values.TryGetValue(restored, out string label), Is.True);
            Assert.That(label, Is.EqualTo("upgrade cost"));
            Assert.That(values.ContainsKey(ScientificValue.Create(2, scale + 2)), Is.False);
        }

        [TestCase(0.0, 0L)]
        [TestCase(-1.25, 100000000L)]
        [TestCase(1.0, -1000L)]
        [TestCase(1.0000000000000002, long.MaxValue)]
        [TestCase(9.999999999999998, long.MinValue)]
        public void StorageStringRestoresExactScientificValue(double mantissa, long exponent)
        {
            ScientificValue original = ScientificValue.Create(mantissa, exponent);

            bool success = ScientificValue.TryParseStorageString(original.ToStorageString(), out ScientificValue restored);

            Assert.That(success, Is.True);
            Assert.That(restored, Is.EqualTo(original));
            Assert.That(BitConverter.DoubleToInt64Bits(restored.Mantissa),
                Is.EqualTo(BitConverter.DoubleToInt64Bits(original.Mantissa)));
            Assert.That(restored.Exponent, Is.EqualTo(original.Exponent));
        }

        [TestCase(0.0)]
        [TestCase(1.5)]
        [TestCase(-1.5)]
        public void SingleDigitExponentStorageStringRejectsEveryTruncatedPrefix(double mantissa)
        {
            ScientificValue original = ScientificValue.Create(mantissa);
            string complete = original.ToStorageString();

            Assert.That(ScientificValue.TryParseStorageString(complete, out ScientificValue restored), Is.True);
            Assert.That(restored, Is.EqualTo(original));
            for (int length = 0; length < complete.Length; length++)
            {
                Assert.That(ScientificValue.TryParseStorageString(complete.Substring(0, length), out _),
                    Is.False, "Truncated length: " + length);
            }
        }

        [TestCase(1.5, 12L, 1L)]
        [TestCase(-1.5, 12L, 1L)]
        [TestCase(1.5, -12L, -1L)]
        [TestCase(-1.5, -12L, -1L)]
        public void TruncatedMultiDigitExponentCanParseAsDifferentValue(
            double mantissa, long exponent, long truncatedExponent)
        {
            ScientificValue original = ScientificValue.Create(mantissa, exponent);
            string complete = original.ToStorageString();
            string truncated = complete.Substring(0, complete.Length - 1);

            Assert.That(ScientificValue.TryParseStorageString(truncated, out ScientificValue parsed), Is.True);
            Assert.That(parsed.Mantissa, Is.EqualTo(mantissa));
            Assert.That(parsed.Exponent, Is.EqualTo(truncatedExponent));
            Assert.That(parsed, Is.Not.EqualTo(original));
        }

        [TestCase(100000000L, 10000000L)]
        [TestCase(long.MaxValue, 922337203685477580L)]
        [TestCase(long.MinValue, -922337203685477580L)]
        public void TruncatedExtremeExponentCanRemainValidButChangeMagnitude(long exponent, long truncatedExponent)
        {
            ScientificValue original = ScientificValue.Create(1, exponent);
            string complete = original.ToStorageString();
            string truncated = complete.Substring(0, complete.Length - 1);

            Assert.That(ScientificValue.TryParseStorageString(truncated, out ScientificValue parsed), Is.True);
            Assert.That(parsed.Mantissa, Is.EqualTo(1));
            Assert.That(parsed.Exponent, Is.EqualTo(truncatedExponent));
            Assert.That(parsed, Is.Not.EqualTo(original));
            Assert.That(parsed.CompareTo(original), Is.EqualTo(exponent > 0 ? -1 : 1));
        }

        [TestCase("sv1|3FF9000000000000|0", 1.5625, 0L)]
        [TestCase("sv1|BFF8000000000000|0", -1.5, 0L)]
        [TestCase("sv1|3FF8000000000000|1", 1.5, 1L)]
        [TestCase("sv1|3FF8000000000000|-1", 1.5, -1L)]
        public void ChangedStorageStringCanParseAsDifferentValidValue(
            string changedText, double expectedMantissa, long expectedExponent)
        {
            ScientificValue original = ScientificValue.Create(1.5);
            Assert.That(original.ToStorageString(), Is.EqualTo("sv1|3FF8000000000000|0"));

            Assert.That(ScientificValue.TryParseStorageString(changedText, out ScientificValue parsed), Is.True);
            Assert.That(parsed.Mantissa, Is.EqualTo(expectedMantissa));
            Assert.That(parsed.Exponent, Is.EqualTo(expectedExponent));
            Assert.That(parsed, Is.Not.EqualTo(original));
        }

        [TestCase(long.MaxValue, 1L)]
        [TestCase(long.MinValue, -1L)]
        public void StorageRoundTripPreservesExponentBoundaryAndRangeChecks(long exponent, long outwardStep)
        {
            ScientificValue boundary = ScientificValue.Create(1, exponent);
            Assert.That(ScientificValue.TryParseStorageString(boundary.ToStorageString(),
                out ScientificValue restored), Is.True);
            Assert.That(restored, Is.EqualTo(boundary));

            ScientificValue inward = ScientificValue.Multiply(restored, ScientificValue.Create(1, -outwardStep));
            Assert.That(inward.Mantissa, Is.EqualTo(1));
            Assert.That(inward.Exponent, Is.EqualTo(exponent - outwardStep));
            Assert.Throws<OverflowException>(() => ScientificValue.Multiply(
                restored, ScientificValue.Create(1, outwardStep)));
            Assert.That(restored, Is.EqualTo(boundary));
        }

        [TestCase(0L)]
        [TestCase(100000000L)]
        public void CalculatedBalanceRoundTripsWithoutChangingAffordability(long scale)
        {
            ScientificValue balance = ScientificValue.Add(ScientificValue.Create(100, scale),
                ScientificValue.Multiply(ScientificValue.Create(3, scale), ScientificValue.Create(2)));
            balance = ScientificValue.Subtract(balance, ScientificValue.Create(80, scale));
            ScientificValue nextCost = ScientificValue.Multiply(ScientificValue.Create(80, scale),
                ScientificValue.Create(1.15));

            Assert.That(balance.Mantissa, Is.EqualTo(2.6).Within(2.6e-12));
            Assert.That(balance.Exponent, Is.EqualTo(scale + 1));
            Assert.That(balance.CompareTo(nextCost), Is.LessThan(0));
            Assert.That(ScientificValue.TryParseStorageString(balance.ToStorageString(),
                out ScientificValue restored), Is.True);
            Assert.That(restored, Is.EqualTo(balance));
            Assert.That(BitConverter.DoubleToInt64Bits(restored.Mantissa),
                Is.EqualTo(BitConverter.DoubleToInt64Bits(balance.Mantissa)));
            Assert.That(restored.CompareTo(nextCost), Is.LessThan(0));
        }

        [TestCase(0L)]
        [TestCase(100000000L)]
        public void AffordabilityBoundarySurvivesStorageRoundTrip(long scale)
        {
            ScientificValue cost = ScientificValue.Create(80, scale);
            ScientificValue below = ScientificValue.Create(79, scale);
            ScientificValue above = ScientificValue.Create(81, scale);

            Assert.That(below.CompareTo(cost), Is.LessThan(0));
            Assert.That(above.CompareTo(cost), Is.GreaterThan(0));
            Assert.That(ScientificValue.TryParseStorageString(below.ToStorageString(),
                out ScientificValue restoredBelow), Is.True);
            Assert.That(ScientificValue.TryParseStorageString(cost.ToStorageString(),
                out ScientificValue restoredCost), Is.True);
            Assert.That(ScientificValue.TryParseStorageString(above.ToStorageString(),
                out ScientificValue restoredAbove), Is.True);
            Assert.That(restoredBelow, Is.EqualTo(below));
            Assert.That(restoredCost, Is.EqualTo(cost));
            Assert.That(restoredAbove, Is.EqualTo(above));
            Assert.That(restoredBelow.CompareTo(restoredCost), Is.LessThan(0));
            Assert.That(restoredAbove.CompareTo(restoredCost), Is.GreaterThan(0));
        }

        [Test]
        public void OneCoinDifferenceAtMillionRemainsDistinguishableAfterStorageRoundTrip()
        {
            ScientificValue cost = ScientificValue.Create(1000000);
            ScientificValue below = ScientificValue.Create(999999);
            ScientificValue above = ScientificValue.Create(1000001);

            Assert.That(ScientificValue.TryParseStorageString(below.ToStorageString(),
                out ScientificValue restoredBelow), Is.True);
            Assert.That(ScientificValue.TryParseStorageString(above.ToStorageString(),
                out ScientificValue restoredAbove), Is.True);
            Assert.That(restoredBelow, Is.EqualTo(below));
            Assert.That(restoredAbove, Is.EqualTo(above));
            Assert.That(restoredBelow.CompareTo(cost), Is.LessThan(0));
            Assert.That(restoredAbove.CompareTo(cost), Is.GreaterThan(0));

            ScientificValue shortfall = ScientificValue.Subtract(cost, restoredBelow);
            ScientificValue remaining = ScientificValue.Subtract(restoredAbove, cost);
            double shortfallValue = shortfall.Mantissa * Math.Pow(10, shortfall.Exponent);
            double remainingValue = remaining.Mantissa * Math.Pow(10, remaining.Exponent);
            Assert.That(shortfallValue, Is.EqualTo(1).Within(1e-8));
            Assert.That(remainingValue, Is.EqualTo(1).Within(1e-8));
        }

        [TestCase(0L)]
        [TestCase(100000000L)]
        public void ExactCostPurchaseLeavesCanonicalZeroAfterStorageRoundTrip(long scale)
        {
            ScientificValue cost = ScientificValue.Create(80, scale);
            ScientificValue balance = ScientificValue.Create(80, scale);

            Assert.That(balance.CompareTo(cost), Is.Zero);
            Assert.That(ScientificValue.TryParseStorageString(balance.ToStorageString(),
                out ScientificValue restoredBalance), Is.True);
            Assert.That(restoredBalance.CompareTo(cost), Is.Zero);

            ScientificValue remaining = ScientificValue.Subtract(restoredBalance, cost);
            Assert.That(remaining.Mantissa, Is.Zero);
            Assert.That(remaining.Exponent, Is.Zero);
            Assert.That(ScientificValue.TryParseStorageString(remaining.ToStorageString(),
                out ScientificValue restoredRemaining), Is.True);
            Assert.That(restoredRemaining, Is.EqualTo(remaining));
            Assert.That(restoredRemaining.CompareTo(cost), Is.LessThan(0));
        }

        [Test]
        public void StorageStringUsesStableVersionedFormatAcrossCultures()
        {
            CultureInfo originalCulture = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
                ScientificValue value = ScientificValue.Create(1.5, -12);
                string text = value.ToStorageString();
                Assert.That(text, Is.EqualTo("sv1|3FF8000000000000|-12"));

                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
                Assert.That(ScientificValue.TryParseStorageString(text, out ScientificValue restored), Is.True);
                Assert.That(restored, Is.EqualTo(value));
            }
            finally
            {
                CultureInfo.CurrentCulture = originalCulture;
            }
        }

        [TestCase(-1000L)]
        [TestCase(long.MinValue)]
        [TestCase(long.MaxValue)]
        public void StorageStringIgnoresCustomCultureSignsAtLargeExponents(long exponent)
        {
            CultureInfo originalCulture = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo customCulture = (CultureInfo)CultureInfo.InvariantCulture.Clone();
                customCulture.NumberFormat.NegativeSign = "~";
                CultureInfo.CurrentCulture = customCulture;
                ScientificValue value = ScientificValue.Create(-1.5, exponent);
                string expected = "sv1|BFF8000000000000|" + exponent.ToString(CultureInfo.InvariantCulture);

                Assert.That(value.ToStorageString(), Is.EqualTo(expected));
                Assert.That(ScientificValue.TryParseStorageString(expected, out ScientificValue restored), Is.True);
                Assert.That(restored, Is.EqualTo(value));
                Assert.That(ScientificValue.TryParseStorageString("sv1|BFF8000000000000|~1", out _), Is.False);
            }
            finally
            {
                CultureInfo.CurrentCulture = originalCulture;
            }
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("sv2|3FF8000000000000|0")]
        [TestCase("sv1|3FF8000000000000")]
        [TestCase("sv1|3FF8000000000000|0|extra")]
        [TestCase("sv1|3FF800000000000G|0")]
        [TestCase("sv1|7FF0000000000000|0")]
        [TestCase("sv1|7FF8000000000000|0")]
        [TestCase("sv1|8000000000000000|0")]
        [TestCase("sv1|0000000000000000|1")]
        [TestCase("sv1|3FE0000000000000|0")]
        [TestCase("sv1|4024000000000000|0")]
        [TestCase("sv1|3FF8000000000000|9223372036854775808")]
        [TestCase("sv1|3FF8000000000000|-9223372036854775809")]
        [TestCase("sv1|3FF8000000000000|")]
        [TestCase("sv1|3FF800000000000|0")]
        [TestCase("SV1|3FF8000000000000|0")]
        [TestCase("sv1|3FF8000000000000| 0")]
        [TestCase("sv1|FFF0000000000000|0")]
        [TestCase("sv1|3FF80000000000000|0")]
        [TestCase("sv1|3FF8000000000000|0 ")]
        [TestCase("sv1|3FF8000000000000|1.5")]
        [TestCase("sv1|3FF8000000000000|1e2")]
        [TestCase("sv1|3FF8000000000000|+")]
        public void StorageStringRejectsInvalidOrUnsupportedInput(string text)
        {
            Assert.That(ScientificValue.TryParseStorageString(text, out _), Is.False);
        }

        [TestCase("sv2|3FF8000000000000|0")]
        [TestCase("sv1|3FF8000000000000|")]
        public void InvalidStorageStringDoesNotReusePreviousParsedValue(string invalidText)
        {
            ScientificValue original = ScientificValue.Create(1.5, 42);
            string validText = original.ToStorageString();
            Assert.That(ScientificValue.TryParseStorageString(validText, out ScientificValue parsed), Is.True);
            Assert.That(parsed, Is.EqualTo(original));

            Assert.That(ScientificValue.TryParseStorageString(invalidText, out parsed), Is.False);
            Assert.That(BitConverter.DoubleToInt64Bits(parsed.Mantissa), Is.EqualTo(0L));
            Assert.That(parsed.Exponent, Is.Zero);

            Assert.That(ScientificValue.TryParseStorageString(validText, out parsed), Is.True);
            Assert.That(parsed, Is.EqualTo(original));
        }

        [TestCase("0")]
        [TestCase("1")]
        [TestCase("-1")]
        public void StorageStringRejectsOverlongExponentEvenWithLeadingZeros(string exponent)
        {
            ScientificValue original = ScientificValue.Create(1.5);
            Assert.That(ScientificValue.TryParseStorageString(original.ToStorageString(),
                out ScientificValue parsed), Is.True);
            Assert.That(parsed, Is.EqualTo(original));

            string sign = exponent.StartsWith("-") ? "-" : "";
            string digits = exponent.TrimStart('-');
            string overlong = "sv1|3FF8000000000000|" + sign + new string('0', 50) + digits;
            Assert.That(ScientificValue.TryParseStorageString(overlong, out parsed), Is.False);
            Assert.That(BitConverter.DoubleToInt64Bits(parsed.Mantissa), Is.EqualTo(0L));
            Assert.That(parsed.Exponent, Is.Zero);
        }

        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        [TestCase(double.NegativeInfinity)]
        public void CreateRejectsNonFiniteMantissas(double mantissa)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => ScientificValue.Create(mantissa));
        }

        [Test]
        public void CreateRejectsExponentOverflowAndUnderflowDuringNormalization()
        {
            Assert.Throws<OverflowException>(() => ScientificValue.Create(10, long.MaxValue));
            Assert.Throws<OverflowException>(() => ScientificValue.Create(0.1, long.MinValue));
        }

        [TestCase(3.0, 0L, 2.0, 0L, 6.0, 0L)]
        [TestCase(1.0, 100000000L, 1.15, 0L, 1.15, 100000000L)]
        [TestCase(1.0, -1000L, 1.0, 1000L, 1.0, 0L)]
        [TestCase(-2.0, 0L, 5.0, 0L, -1.0, 1L)]
        [TestCase(-2.0, 0L, -5.0, 0L, 1.0, 1L)]
        public void MultiplyProducesExpectedNormalizedProduct(double leftMantissa, long leftExponent,
            double rightMantissa, long rightExponent, double expectedMantissa, long expectedExponent)
        {
            ScientificValue product = ScientificValue.Multiply(
                ScientificValue.Create(leftMantissa, leftExponent),
                ScientificValue.Create(rightMantissa, rightExponent));

            Assert.That(product.Mantissa, Is.EqualTo(expectedMantissa).Within(Math.Abs(expectedMantissa) * 1e-12));
            Assert.That(product.Exponent, Is.EqualTo(expectedExponent));
        }

        [TestCase(1.0)]
        [TestCase(-1.0)]
        public void OppositeExponentLimitsMultiplyAndDivideWithoutIntermediateOverflow(double sign)
        {
            ScientificValue large = ScientificValue.Create(sign * 2.5, long.MaxValue);
            ScientificValue tiny = ScientificValue.Create(4, long.MinValue);
            ScientificValue product = ScientificValue.Multiply(large, tiny);

            Assert.That(product.Mantissa, Is.EqualTo(sign));
            Assert.That(product.Exponent, Is.Zero);

            ScientificValue recoveredLarge = ScientificValue.Divide(product, tiny);
            ScientificValue recoveredTiny = ScientificValue.Divide(product, large);
            Assert.That(recoveredLarge.Mantissa, Is.EqualTo(sign * 2.5).Within(2.5e-12));
            Assert.That(recoveredLarge.Exponent, Is.EqualTo(long.MaxValue));
            Assert.That(recoveredTiny.Mantissa, Is.EqualTo(4).Within(4e-12));
            Assert.That(recoveredTiny.Exponent, Is.EqualTo(long.MinValue));
        }

        [TestCase(1.0)]
        [TestCase(-1.0)]
        public void TinyValueArithmeticContinuesAfterStorageRoundTrip(double sign)
        {
            ScientificValue original = ScientificValue.Create(sign, -1000);
            ScientificValue increased = ScientificValue.Multiply(original, ScientificValue.Create(1.15));

            Assert.That(increased.Mantissa, Is.EqualTo(sign * 1.15).Within(1.15e-12));
            Assert.That(increased.Exponent, Is.EqualTo(-1000));
            Assert.That(ScientificValue.TryParseStorageString(increased.ToStorageString(),
                out ScientificValue restored), Is.True);
            Assert.That(restored, Is.EqualTo(increased));

            ScientificValue half = ScientificValue.Divide(restored, ScientificValue.Create(2));
            Assert.That(half.Mantissa, Is.EqualTo(sign * 5.75).Within(5.75e-12));
            Assert.That(half.Exponent, Is.EqualTo(-1001));
            Assert.That(half.CompareTo(ScientificValue.Create(0)), Is.EqualTo((int)sign));
        }

        [Test]
        public void MultiplyByZeroReturnsCanonicalZeroAtExponentLimits()
        {
            ScientificValue zero = ScientificValue.Create(0);
            ScientificValue extreme = ScientificValue.Create(-1, long.MaxValue);

            ScientificValue first = ScientificValue.Multiply(zero, extreme);
            ScientificValue second = ScientificValue.Multiply(extreme, zero);
            Assert.That(first.Mantissa, Is.Zero);
            Assert.That(first.Exponent, Is.Zero);
            Assert.That(second.Mantissa, Is.Zero);
            Assert.That(second.Exponent, Is.Zero);
        }

        [Test]
        public void MultiplyNormalizesBeforeCheckingFinalExponent()
        {
            ScientificValue product = ScientificValue.Multiply(
                ScientificValue.Create(2, long.MinValue), ScientificValue.Create(5, -1));

            Assert.That(product.Mantissa, Is.EqualTo(1));
            Assert.That(product.Exponent, Is.EqualTo(long.MinValue));
        }

        [TestCase(1.0, 1.0)]
        [TestCase(-1.0, 1.0)]
        [TestCase(1.0, -1.0)]
        public void MultiplicationNormalizationKeepsMinimumExponentResultRepresentable(double leftSign, double rightSign)
        {
            ScientificValue left = ScientificValue.Create(leftSign * 2, long.MinValue);
            ScientificValue right = ScientificValue.Create(rightSign * 5, -1);
            ScientificValue product = ScientificValue.Multiply(left, right);

            Assert.That(product.Mantissa, Is.EqualTo(leftSign * rightSign));
            Assert.That(product.Exponent, Is.EqualTo(long.MinValue));
            Assert.That(ScientificValue.Multiply(right, left), Is.EqualTo(product));
            Assert.That(ScientificValue.TryParseStorageString(product.ToStorageString(),
                out ScientificValue restored), Is.True);
            Assert.That(restored, Is.EqualTo(product));
            Assert.That(ScientificValue.Divide(restored, right), Is.EqualTo(left));
            Assert.Throws<OverflowException>(() => ScientificValue.Multiply(
                left, ScientificValue.Create(rightSign * 4, -1)));
        }

        [TestCase(1.0000000000000002, long.MinValue)]
        [TestCase(-9.999999999999998, 100000000L)]
        [TestCase(9.999999999999998, long.MaxValue)]
        public void MultiplicationAndDivisionBySignedOnePreserveExactStoredValue(double mantissa, long exponent)
        {
            ScientificValue value = ScientificValue.Create(mantissa, exponent);
            ScientificValue opposite = ScientificValue.Create(-mantissa, exponent);
            ScientificValue one = ScientificValue.Create(1);
            ScientificValue minusOne = ScientificValue.Create(-1);

            Assert.That(ScientificValue.Multiply(value, one), Is.EqualTo(value));
            Assert.That(ScientificValue.Divide(value, one), Is.EqualTo(value));
            Assert.That(ScientificValue.Multiply(value, minusOne), Is.EqualTo(opposite));
            Assert.That(ScientificValue.Divide(value, minusOne), Is.EqualTo(opposite));
            Assert.That(ScientificValue.Multiply(opposite, minusOne).ToStorageString(), Is.EqualTo(value.ToStorageString()));
            Assert.That(ScientificValue.Divide(opposite, minusOne).ToStorageString(), Is.EqualTo(value.ToStorageString()));
        }

        [Test]
        public void MultiplyRejectsResultsOutsideExponentRange()
        {
            ScientificValue largest = ScientificValue.Create(9, long.MaxValue);
            ScientificValue smallest = ScientificValue.Create(1, long.MinValue);

            Assert.Throws<OverflowException>(() => ScientificValue.Multiply(largest, ScientificValue.Create(2)));
            Assert.Throws<OverflowException>(() => ScientificValue.Multiply(smallest, ScientificValue.Create(1, -1)));
        }

        [TestCase(2.0, long.MinValue, 5.0, -1L, 1.0, long.MinValue)]
        [TestCase(-2.0, long.MinValue, 5.0, -1L, -1.0, long.MinValue)]
        [TestCase(4.0, long.MaxValue, 2.0, 0L, 8.0, long.MaxValue)]
        public void MultiplyNearExponentLimitsReturnsRepresentableResult(double leftMantissa, long leftExponent,
            double rightMantissa, long rightExponent, double expectedMantissa, long expectedExponent)
        {
            ScientificValue left = ScientificValue.Create(leftMantissa, leftExponent);
            ScientificValue right = ScientificValue.Create(rightMantissa, rightExponent);
            ScientificValue product = ScientificValue.Multiply(left, right);

            Assert.That(product.Mantissa, Is.EqualTo(expectedMantissa));
            Assert.That(product.Exponent, Is.EqualTo(expectedExponent));
            Assert.That(ScientificValue.Multiply(right, left), Is.EqualTo(product));
            Assert.That(ScientificValue.TryParseStorageString(product.ToStorageString(),
                out ScientificValue restored), Is.True);
            Assert.That(restored, Is.EqualTo(product));
        }

        [TestCase(2.0, long.MinValue, 4.0, -1L)]
        [TestCase(5.0, long.MaxValue, 2.0, 0L)]
        public void MultiplyNearExponentLimitsRejectsUnrepresentableResult(double leftMantissa, long leftExponent,
            double rightMantissa, long rightExponent)
        {
            ScientificValue left = ScientificValue.Create(leftMantissa, leftExponent);
            ScientificValue right = ScientificValue.Create(rightMantissa, rightExponent);

            Assert.Throws<OverflowException>(() => ScientificValue.Multiply(left, right));
            Assert.Throws<OverflowException>(() => ScientificValue.Multiply(right, left));
        }

        [TestCase(1.0, long.MaxValue)]
        [TestCase(-1.0, long.MaxValue)]
        [TestCase(1.0, long.MinValue)]
        public void MultiplyMatchingExponentLimitsFailsWithoutWrapping(double sign, long exponent)
        {
            ScientificValue left = ScientificValue.Create(sign * 9, exponent);
            ScientificValue right = ScientificValue.Create(9, exponent);

            Assert.Throws<OverflowException>(() => ScientificValue.Multiply(left, right));
            Assert.Throws<OverflowException>(() => ScientificValue.Multiply(right, left));
            Assert.That(left.Mantissa, Is.EqualTo(sign * 9));
            Assert.That(left.Exponent, Is.EqualTo(exponent));
            Assert.That(right.Exponent, Is.EqualTo(exponent));
        }

        [TestCase(6.0, 0L, 2.0, 0L, 3.0, 0L)]
        [TestCase(1.0, 100000000L, 2.0, 0L, 5.0, 99999999L)]
        [TestCase(1.0, -1000L, 2.0, 0L, 5.0, -1001L)]
        [TestCase(-6.0, 0L, 2.0, 0L, -3.0, 0L)]
        [TestCase(-6.0, 0L, -2.0, 0L, 3.0, 0L)]
        [TestCase(1.0, 0L, 3.0, 0L, 3.333333333333333, -1L)]
        public void DivideProducesExpectedNormalizedQuotient(double dividendMantissa, long dividendExponent,
            double divisorMantissa, long divisorExponent, double expectedMantissa, long expectedExponent)
        {
            ScientificValue quotient = ScientificValue.Divide(
                ScientificValue.Create(dividendMantissa, dividendExponent),
                ScientificValue.Create(divisorMantissa, divisorExponent));

            Assert.That(quotient.Mantissa, Is.EqualTo(expectedMantissa).Within(Math.Abs(expectedMantissa) * 1e-12));
            Assert.That(quotient.Exponent, Is.EqualTo(expectedExponent));
        }

        [TestCase(1.0)]
        [TestCase(-1.0)]
        public void TinyValuesProduceOrdinaryRatioAfterStorageRoundTrip(double sign)
        {
            ScientificValue amount = ScientificValue.Create(sign * 2.5, -1000);
            ScientificValue target = ScientificValue.Create(4, -1000);

            Assert.That(ScientificValue.TryParseStorageString(amount.ToStorageString(),
                out ScientificValue restoredAmount), Is.True);
            Assert.That(ScientificValue.TryParseStorageString(target.ToStorageString(),
                out ScientificValue restoredTarget), Is.True);
            Assert.That(restoredAmount, Is.EqualTo(amount));
            Assert.That(restoredTarget, Is.EqualTo(target));

            ScientificValue ratio = ScientificValue.Divide(restoredAmount, restoredTarget);
            Assert.That(ratio.Mantissa, Is.EqualTo(sign * 6.25).Within(6.25e-12));
            Assert.That(ratio.Exponent, Is.EqualTo(-1));
        }

        [TestCase(long.MinValue)]
        [TestCase(long.MaxValue)]
        public void RatioAtMatchingExponentLimitsCanRecoverDividend(long exponent)
        {
            ScientificValue dividend = ScientificValue.Create(1.5, exponent);
            ScientificValue divisor = ScientificValue.Create(4, exponent);

            ScientificValue ratio = ScientificValue.Divide(dividend, divisor);
            Assert.That(ratio.Mantissa, Is.EqualTo(3.75).Within(3.75e-12));
            Assert.That(ratio.Exponent, Is.EqualTo(-1));

            ScientificValue recovered = ScientificValue.Multiply(ratio, divisor);
            Assert.That(recovered.Mantissa, Is.EqualTo(1.5).Within(1.5e-12));
            Assert.That(recovered.Exponent, Is.EqualTo(exponent));
        }

        [TestCase(1.0, 1.0)]
        [TestCase(-1.0, 1.0)]
        [TestCase(1.0, -1.0)]
        public void DivideOppositeExponentLimitsRejectsBothOutOfRangeRatios(double largeSign, double tinySign)
        {
            ScientificValue large = ScientificValue.Create(largeSign, long.MaxValue);
            ScientificValue tiny = ScientificValue.Create(tinySign, long.MinValue);

            Assert.Throws<OverflowException>(() => ScientificValue.Divide(large, tiny));
            Assert.Throws<OverflowException>(() => ScientificValue.Divide(tiny, large));
            Assert.That(large.Mantissa, Is.EqualTo(largeSign));
            Assert.That(large.Exponent, Is.EqualTo(long.MaxValue));
            Assert.That(tiny.Mantissa, Is.EqualTo(tinySign));
            Assert.That(tiny.Exponent, Is.EqualTo(long.MinValue));
        }

        [Test]
        public void DivideZeroByNonzeroReturnsCanonicalZero()
        {
            ScientificValue quotient = ScientificValue.Divide(
                ScientificValue.Create(0), ScientificValue.Create(-1, long.MinValue));

            Assert.That(quotient.Mantissa, Is.Zero);
            Assert.That(quotient.Exponent, Is.Zero);
        }

        [TestCase(0.0)]
        [TestCase(1.0)]
        [TestCase(-1.0)]
        public void DivideByZeroFailsExplicitly(double dividend)
        {
            Assert.Throws<DivideByZeroException>(() => ScientificValue.Divide(
                ScientificValue.Create(dividend), ScientificValue.Create(0)));
        }

        [TestCase(0.0, 0L)]
        [TestCase(1.0, -1000L)]
        [TestCase(-1.0, 100000000L)]
        public void DivideByRestoredZeroFailsExplicitly(double mantissa, long exponent)
        {
            ScientificValue dividend = ScientificValue.Create(mantissa, exponent);
            ScientificValue zero = ScientificValue.Create(0);
            Assert.That(ScientificValue.TryParseStorageString(zero.ToStorageString(),
                out ScientificValue restoredZero), Is.True);
            Assert.That(BitConverter.DoubleToInt64Bits(restoredZero.Mantissa), Is.EqualTo(0L));
            Assert.That(restoredZero.Exponent, Is.Zero);

            Assert.Throws<DivideByZeroException>(() => ScientificValue.Divide(dividend, restoredZero));
        }

        [Test]
        public void DivideNormalizesBeforeCheckingFinalExponent()
        {
            ScientificValue quotient = ScientificValue.Divide(
                ScientificValue.Create(1, long.MaxValue), ScientificValue.Create(2, -1));

            Assert.That(quotient.Mantissa, Is.EqualTo(5));
            Assert.That(quotient.Exponent, Is.EqualTo(long.MaxValue));
        }

        [TestCase(1.0, 1.0)]
        [TestCase(-1.0, 1.0)]
        [TestCase(1.0, -1.0)]
        public void DivisionNormalizationKeepsMaximumExponentResultRepresentable(double dividendSign, double divisorSign)
        {
            ScientificValue dividend = ScientificValue.Create(dividendSign, long.MaxValue);
            ScientificValue divisor = ScientificValue.Create(divisorSign * 4, -1);
            ScientificValue quotient = ScientificValue.Divide(dividend, divisor);

            Assert.That(quotient.Mantissa, Is.EqualTo(dividendSign * divisorSign * 2.5));
            Assert.That(quotient.Exponent, Is.EqualTo(long.MaxValue));
            Assert.That(ScientificValue.TryParseStorageString(quotient.ToStorageString(),
                out ScientificValue restored), Is.True);
            Assert.That(restored, Is.EqualTo(quotient));
            Assert.That(ScientificValue.Multiply(restored, divisor), Is.EqualTo(dividend));
            Assert.Throws<OverflowException>(() => ScientificValue.Divide(
                dividend, ScientificValue.Create(divisorSign, -1)));
        }

        [Test]
        public void DivideRejectsResultsOutsideExponentRange()
        {
            ScientificValue largest = ScientificValue.Create(1, long.MaxValue);
            ScientificValue smallest = ScientificValue.Create(1, long.MinValue);

            Assert.Throws<OverflowException>(() => ScientificValue.Divide(largest, ScientificValue.Create(1, -1)));
            Assert.Throws<OverflowException>(() => ScientificValue.Divide(smallest, ScientificValue.Create(2)));
        }

        [TestCase(-1.0, long.MaxValue, 2.0, -1L, -5.0, long.MaxValue)]
        [TestCase(2.0, long.MinValue, 2.0, 0L, 1.0, long.MinValue)]
        [TestCase(4.0, long.MaxValue, -2.0, 0L, -2.0, long.MaxValue)]
        public void DivideNearExponentLimitsReturnsRepresentableResult(double dividendMantissa, long dividendExponent,
            double divisorMantissa, long divisorExponent, double expectedMantissa, long expectedExponent)
        {
            ScientificValue dividend = ScientificValue.Create(dividendMantissa, dividendExponent);
            ScientificValue divisor = ScientificValue.Create(divisorMantissa, divisorExponent);
            ScientificValue quotient = ScientificValue.Divide(dividend, divisor);

            Assert.That(quotient.Mantissa, Is.EqualTo(expectedMantissa));
            Assert.That(quotient.Exponent, Is.EqualTo(expectedExponent));
            Assert.That(ScientificValue.TryParseStorageString(quotient.ToStorageString(),
                out ScientificValue restored), Is.True);
            Assert.That(restored, Is.EqualTo(quotient));
        }

        [TestCase(2.0, long.MaxValue, 2.0, -1L)]
        [TestCase(1.0, long.MinValue, -2.0, 0L)]
        [TestCase(-2.0, long.MaxValue, 2.0, -1L)]
        public void DivideNearExponentLimitsRejectsUnrepresentableResult(double dividendMantissa, long dividendExponent,
            double divisorMantissa, long divisorExponent)
        {
            ScientificValue dividend = ScientificValue.Create(dividendMantissa, dividendExponent);
            ScientificValue divisor = ScientificValue.Create(divisorMantissa, divisorExponent);

            Assert.Throws<OverflowException>(() => ScientificValue.Divide(dividend, divisor));
        }

        [TestCase(long.MaxValue, 1L)]
        [TestCase(long.MinValue, -1L)]
        public void NegativeResultsBeyondExponentLimitsFailExplicitly(long boundaryExponent, long outwardStep)
        {
            ScientificValue boundary = ScientificValue.Create(-1, boundaryExponent);
            ScientificValue outwardMultiplier = ScientificValue.Create(1, outwardStep);
            ScientificValue outwardDivisor = ScientificValue.Create(1, -outwardStep);

            Assert.Throws<OverflowException>(() => ScientificValue.Multiply(boundary, outwardMultiplier));
            Assert.Throws<OverflowException>(() => ScientificValue.Divide(boundary, outwardDivisor));
            Assert.That(boundary.Mantissa, Is.EqualTo(-1));
            Assert.That(boundary.Exponent, Is.EqualTo(boundaryExponent));
        }

        [TestCase(100.0, 0L, 25.0, 0L, 1.25, 2L)]
        [TestCase(-2.0, 0L, -3.0, 0L, -5.0, 0L)]
        [TestCase(5.0, 0L, -2.0, 0L, 3.0, 0L)]
        [TestCase(1.0, 100000000L, 2.0, 100000000L, 3.0, 100000000L)]
        [TestCase(1.0, -1000L, 2.0, -1000L, 3.0, -1000L)]
        public void AddProducesExpectedNormalizedSum(double leftMantissa, long leftExponent,
            double rightMantissa, long rightExponent, double expectedMantissa, long expectedExponent)
        {
            ScientificValue left = ScientificValue.Create(leftMantissa, leftExponent);
            ScientificValue right = ScientificValue.Create(rightMantissa, rightExponent);
            ScientificValue sum = ScientificValue.Add(left, right);
            ScientificValue reversed = ScientificValue.Add(right, left);

            Assert.That(sum.Mantissa, Is.EqualTo(expectedMantissa).Within(Math.Abs(expectedMantissa) * 1e-12));
            Assert.That(sum.Exponent, Is.EqualTo(expectedExponent));
            Assert.That(reversed.Mantissa, Is.EqualTo(sum.Mantissa));
            Assert.That(reversed.Exponent, Is.EqualTo(sum.Exponent));
        }

        [TestCase(0L)]
        [TestCase(-1000L)]
        [TestCase(100000000L)]
        public void MixedExponentAdditionAndSubtractionMatchExpectedValues(long scale)
        {
            ScientificValue balance = ScientificValue.Create(1.2, scale);
            ScientificValue reward = ScientificValue.Create(3.4, scale - 1);
            ScientificValue cost = ScientificValue.Create(4, scale - 1);
            ScientificValue sum = ScientificValue.Add(balance, reward);
            ScientificValue reversed = ScientificValue.Add(reward, balance);

            Assert.That(sum.Mantissa, Is.EqualTo(1.54).Within(1.54e-12));
            Assert.That(sum.Exponent, Is.EqualTo(scale));
            Assert.That(reversed, Is.EqualTo(sum));

            ScientificValue remaining = ScientificValue.Subtract(sum, cost);
            Assert.That(remaining.Mantissa, Is.EqualTo(1.14).Within(1.14e-12));
            Assert.That(remaining.Exponent, Is.EqualTo(scale));
            Assert.That(remaining.CompareTo(cost), Is.GreaterThan(0));
        }

        [TestCase(0L)]
        [TestCase(-1000L)]
        [TestCase(100000000L)]
        public void BasicArithmeticMatchesIndependentDecimalExpectations(long scale)
        {
            decimal leftCoefficient = 1.25m;
            decimal rightCoefficient = 0.75m;
            ScientificValue left = ScientificValue.Create((double)leftCoefficient, scale);
            ScientificValue right = ScientificValue.Create((double)rightCoefficient, scale);
            ScientificValue[] actual =
            {
                ScientificValue.Add(left, right),
                ScientificValue.Subtract(left, right),
                ScientificValue.Multiply(left, right),
                ScientificValue.Divide(left, right)
            };
            double[] expectedMantissas =
            {
                (double)(leftCoefficient + rightCoefficient),
                (double)((leftCoefficient - rightCoefficient) * 10m),
                (double)((leftCoefficient * rightCoefficient) * 10m),
                (double)(leftCoefficient / rightCoefficient)
            };
            long[] expectedExponents = { scale, scale - 1, 2 * scale - 1, 0 };

            for (int i = 0; i < actual.Length; i++)
            {
                Assert.That(actual[i].Mantissa, Is.EqualTo(expectedMantissas[i])
                    .Within(Math.Abs(expectedMantissas[i]) * 1e-12), "Operation index: " + i);
                Assert.That(actual[i].Exponent, Is.EqualTo(expectedExponents[i]), "Operation index: " + i);
            }
        }

        [TestCase(0L)]
        [TestCase(-1000L)]
        [TestCase(100000000L)]
        public void NearCancellationMatchesIndependentDecimalExpectation(long scale)
        {
            decimal largerCoefficient = 1.2501m;
            decimal smallerCoefficient = 1.25m;
            double expectedResidual = (double)(largerCoefficient - smallerCoefficient);
            ScientificValue larger = ScientificValue.Create((double)largerCoefficient, scale);
            ScientificValue smaller = ScientificValue.Create((double)smallerCoefficient, scale);
            ScientificValue positive = ScientificValue.Subtract(larger, smaller);
            ScientificValue negative = ScientificValue.Subtract(smaller, larger);

            Assert.That(positive.Exponent, Is.InRange(scale - 5, scale - 4));
            Assert.That(negative.Exponent, Is.InRange(scale - 5, scale - 4));
            double positiveResidual = positive.Mantissa * Math.Pow(10, positive.Exponent - scale);
            double negativeResidual = negative.Mantissa * Math.Pow(10, negative.Exponent - scale);
            Assert.That(positiveResidual, Is.EqualTo(expectedResidual).Within(expectedResidual * 1e-10));
            Assert.That(negativeResidual, Is.EqualTo(-expectedResidual).Within(expectedResidual * 1e-10));
            Assert.That(positive.CompareTo(ScientificValue.Create(0)), Is.GreaterThan(0));
            Assert.That(negative.CompareTo(ScientificValue.Create(0)), Is.LessThan(0));
        }

        [Test]
        public void AddOppositesReturnsCanonicalZero()
        {
            ScientificValue sum = ScientificValue.Add(ScientificValue.Create(3, 100000000),
                ScientificValue.Create(-3, 100000000));

            Assert.That(sum.Mantissa, Is.Zero);
            Assert.That(sum.Exponent, Is.Zero);
        }

        [Test]
        public void AddZeroAndDistantValuesPreservesLargerValue()
        {
            ScientificValue large = ScientificValue.Create(2, long.MaxValue);
            ScientificValue tiny = ScientificValue.Create(-1, long.MinValue);
            ScientificValue withZero = ScientificValue.Add(large, ScientificValue.Create(0));
            ScientificValue withTiny = ScientificValue.Add(tiny, large);

            Assert.That(withZero.Mantissa, Is.EqualTo(2));
            Assert.That(withZero.Exponent, Is.EqualTo(long.MaxValue));
            Assert.That(withTiny.Mantissa, Is.EqualTo(2));
            Assert.That(withTiny.Exponent, Is.EqualTo(long.MaxValue));
        }

        [TestCase(0L)]
        [TestCase(100000000L)]
        public void SmallNegativeAddendAtExponentGapBoundary(long scale)
        {
            ScientificValue large = ScientificValue.Create(1, scale);
            ScientificValue atGap17 = ScientificValue.Create(-9, scale - 17);
            ScientificValue atGap18 = ScientificValue.Create(-9, scale - 18);
            ScientificValue expectedAtGap17 = ScientificValue.Create(0.9999999999999999, scale);

            Assert.That(ScientificValue.Add(large, atGap17), Is.EqualTo(expectedAtGap17));
            Assert.That(ScientificValue.Add(atGap17, large), Is.EqualTo(expectedAtGap17));
            Assert.That(ScientificValue.Add(large, atGap18), Is.EqualTo(large));
            Assert.That(ScientificValue.Add(atGap18, large), Is.EqualTo(large));
        }

        [TestCase(0L)]
        [TestCase(-1000L)]
        [TestCase(100000000L)]
        public void SmallPositiveAddendAtExponentGapBoundary(long scale)
        {
            ScientificValue large = ScientificValue.Create(-1, scale);
            ScientificValue atGap17 = ScientificValue.Create(9, scale - 17);
            ScientificValue atGap18 = ScientificValue.Create(9, scale - 18);
            ScientificValue expectedAtGap17 = ScientificValue.Create(-0.9999999999999999, scale);

            ScientificValue sum = ScientificValue.Add(large, atGap17);
            Assert.That(sum, Is.EqualTo(expectedAtGap17));
            Assert.That(sum.CompareTo(large), Is.GreaterThan(0));
            Assert.That(ScientificValue.Add(atGap17, large), Is.EqualTo(expectedAtGap17));
            Assert.That(ScientificValue.Add(large, atGap18), Is.EqualTo(large));
            Assert.That(ScientificValue.Add(atGap18, large), Is.EqualTo(large));
        }

        [TestCase(0L)]
        [TestCase(100000000L)]
        public void AdditionOrderCanLoseSmallValueBeforeCancellation(long scale)
        {
            ScientificValue large = ScientificValue.Create(1, scale + 18);
            ScientificValue opposite = ScientificValue.Create(-1, scale + 18);
            ScientificValue small = ScientificValue.Create(1, scale);

            ScientificValue smallAddedFirst = ScientificValue.Add(
                ScientificValue.Add(large, small), opposite);
            ScientificValue cancellationFirst = ScientificValue.Add(
                ScientificValue.Add(large, opposite), small);

            Assert.That(BitConverter.DoubleToInt64Bits(smallAddedFirst.Mantissa), Is.EqualTo(0L));
            Assert.That(smallAddedFirst.Exponent, Is.Zero);
            Assert.That(cancellationFirst.Mantissa, Is.EqualTo(1));
            Assert.That(cancellationFirst.Exponent, Is.EqualTo(scale));
            Assert.That(cancellationFirst.CompareTo(smallAddedFirst), Is.GreaterThan(0));
        }

        [TestCase(0L)]
        [TestCase(-1000L)]
        [TestCase(100000000L)]
        public void AddAndSubtractAcrossPowerOfTenPreservesExpectedValues(long exponent)
        {
            ScientificValue nine = ScientificValue.Create(9, exponent);
            ScientificValue one = ScientificValue.Create(1, exponent);
            ScientificValue sum = ScientificValue.Add(nine, one);
            ScientificValue difference = ScientificValue.Subtract(sum, one);

            Assert.That(sum.Mantissa, Is.EqualTo(1).Within(1e-12));
            Assert.That(sum.Exponent, Is.EqualTo(exponent + 1));
            Assert.That(difference.CompareTo(one), Is.GreaterThan(0));
            ScientificValue ratio = ScientificValue.Divide(difference, nine);
            Assert.That(ratio.Exponent, Is.InRange(-1L, 0L));
            double relativeValue = ratio.Mantissa * Math.Pow(10, ratio.Exponent);
            Assert.That(relativeValue, Is.EqualTo(1).Within(1e-12));
        }

        [TestCase(0L)]
        [TestCase(-1000L)]
        [TestCase(100000000L)]
        public void MultiplyAndDivideAcrossPowerOfTenPreservesExpectedValues(long exponent)
        {
            ScientificValue five = ScientificValue.Create(5, exponent);
            ScientificValue two = ScientificValue.Create(2);
            ScientificValue product = ScientificValue.Multiply(five, two);
            ScientificValue quotient = ScientificValue.Divide(product, two);

            Assert.That(product.Mantissa, Is.EqualTo(1).Within(1e-12));
            Assert.That(product.Exponent, Is.EqualTo(exponent + 1));
            Assert.That(quotient.Mantissa, Is.EqualTo(5).Within(5e-12));
            Assert.That(quotient.Exponent, Is.EqualTo(exponent));
        }

        [Test]
        public void AddRetainsRepresentableSmallReward()
        {
            ScientificValue balance = ScientificValue.Create(1);
            ScientificValue reward = ScientificValue.Create(9, -16);
            ScientificValue result = ScientificValue.Add(balance, reward);

            Assert.That(result.CompareTo(balance), Is.GreaterThan(0));
            Assert.That(result.Mantissa, Is.EqualTo(1.0000000000000009));
            Assert.That(result.Exponent, Is.Zero);
        }

        [Test]
        public void AddRoundsAwayRewardBeyondAvailablePrecision()
        {
            ScientificValue balance = ScientificValue.Create(1);
            ScientificValue reward = ScientificValue.Create(9, -18);

            Assert.That(ScientificValue.Add(balance, reward), Is.EqualTo(balance));
            Assert.That(ScientificValue.Add(reward, balance), Is.EqualTo(balance));
        }

        [TestCase(15L, true)]
        [TestCase(18L, false)]
        public void OneCoinDifferenceDependsOnBalancePrecision(long exponent, bool isDistinguishable)
        {
            ScientificValue balance = ScientificValue.Create(1, exponent);
            ScientificValue coin = ScientificValue.Create(1);
            ScientificValue below = ScientificValue.Subtract(balance, coin);
            ScientificValue above = ScientificValue.Add(balance, coin);

            Assert.That(below.CompareTo(balance), Is.EqualTo(isDistinguishable ? -1 : 0));
            Assert.That(above.CompareTo(balance), Is.EqualTo(isDistinguishable ? 1 : 0));
            Assert.That(ScientificValue.TryParseStorageString(below.ToStorageString(),
                out ScientificValue restoredBelow), Is.True);
            Assert.That(ScientificValue.TryParseStorageString(above.ToStorageString(),
                out ScientificValue restoredAbove), Is.True);
            Assert.That(restoredBelow, Is.EqualTo(below));
            Assert.That(restoredAbove, Is.EqualTo(above));
            Assert.That(restoredBelow.CompareTo(balance), Is.EqualTo(isDistinguishable ? -1 : 0));
            Assert.That(restoredAbove.CompareTo(balance), Is.EqualTo(isDistinguishable ? 1 : 0));
        }

        [TestCase(0L)]
        [TestCase(100000000L)]
        public void IndividuallyRoundedAwayRewardsDifferFromAccumulatedReward(long scale)
        {
            ScientificValue balance = ScientificValue.Create(1, scale);
            ScientificValue reward = ScientificValue.Create(1, scale - 18);
            ScientificValue repeated = balance;

            for (int i = 0; i < 1000; i++)
                repeated = ScientificValue.Add(repeated, reward);

            ScientificValue totalReward = ScientificValue.Multiply(reward, ScientificValue.Create(1000));
            ScientificValue accumulated = ScientificValue.Add(balance, totalReward);

            Assert.That(repeated, Is.EqualTo(balance));
            Assert.That(totalReward.Mantissa, Is.EqualTo(1));
            Assert.That(totalReward.Exponent, Is.EqualTo(scale - 15));
            Assert.That(accumulated.CompareTo(balance), Is.GreaterThan(0));
            Assert.That(accumulated.Mantissa, Is.EqualTo(1.000000000000001));
            Assert.That(accumulated.Exponent, Is.EqualTo(scale));
        }

        [Test]
        public void AddCloseOppositeValuesRetainsKnownResidual()
        {
            ScientificValue sum = ScientificValue.Add(ScientificValue.Create(1.0001, 6),
                ScientificValue.Create(-1, 6));

            Assert.That(sum.Exponent, Is.InRange(1L, 2L));
            double residual = sum.Mantissa * Math.Pow(10, sum.Exponent);
            Assert.That(residual, Is.EqualTo(100).Within(1e-8));
        }

        [Test]
        public void AddRejectsOverflowAndNonzeroUnderflow()
        {
            Assert.Throws<OverflowException>(() => ScientificValue.Add(
                ScientificValue.Create(9, long.MaxValue), ScientificValue.Create(1, long.MaxValue)));
            Assert.Throws<OverflowException>(() => ScientificValue.Add(
                ScientificValue.Create(2, long.MinValue), ScientificValue.Create(-1.5, long.MinValue)));
        }

        [TestCase(1.0)]
        [TestCase(-1.0)]
        public void AdditionAtMaximumExponentDistinguishesValidResultFromOverflow(double sign)
        {
            ScientificValue nine = ScientificValue.Create(sign * 9, long.MaxValue);
            ScientificValue half = ScientificValue.Create(sign * 5, long.MaxValue - 1);
            ScientificValue one = ScientificValue.Create(sign, long.MaxValue);

            ScientificValue valid = ScientificValue.Add(nine, half);
            Assert.That(valid.Mantissa, Is.EqualTo(sign * 9.5).Within(9.5e-12));
            Assert.That(valid.Exponent, Is.EqualTo(long.MaxValue));
            Assert.Throws<OverflowException>(() => ScientificValue.Add(nine, one));
            Assert.That(nine.Mantissa, Is.EqualTo(sign * 9));
            Assert.That(nine.Exponent, Is.EqualTo(long.MaxValue));
        }

        [TestCase(0L)]
        [TestCase(100000000L)]
        public void AdditionRoundsAcrossPowerOfTen(long exponent)
        {
            ScientificValue positive = ScientificValue.Create(9.999999999999998, exponent);
            ScientificValue negative = ScientificValue.Create(-9.999999999999998, exponent);
            ScientificValue increment = ScientificValue.Create(1, exponent - 15);
            ScientificValue decrement = ScientificValue.Create(-1, exponent - 15);

            Assert.That(ScientificValue.Add(positive, increment), Is.EqualTo(ScientificValue.Create(1, exponent + 1)));
            Assert.That(ScientificValue.Add(negative, decrement), Is.EqualTo(ScientificValue.Create(-1, exponent + 1)));
        }

        [Test]
        public void AdditionRoundingAcrossMaximumExponentFailsExplicitly()
        {
            ScientificValue positive = ScientificValue.Create(9.999999999999998, long.MaxValue);
            ScientificValue negative = ScientificValue.Create(-9.999999999999998, long.MaxValue);
            ScientificValue increment = ScientificValue.Create(1, long.MaxValue - 15);
            ScientificValue decrement = ScientificValue.Create(-1, long.MaxValue - 15);

            Assert.Throws<OverflowException>(() => ScientificValue.Add(positive, increment));
            Assert.Throws<OverflowException>(() => ScientificValue.Add(negative, decrement));
        }

        [TestCase(1.0)]
        [TestCase(-1.0)]
        public void CancellationAtMinimumExponentDistinguishesZeroFromUnderflow(double sign)
        {
            ScientificValue unit = ScientificValue.Create(sign, long.MinValue);
            ScientificValue doubleUnit = ScientificValue.Create(sign * 2, long.MinValue);
            ScientificValue oneAndHalf = ScientificValue.Create(sign * 1.5, long.MinValue);

            ScientificValue boundary = ScientificValue.Subtract(doubleUnit, unit);
            Assert.That(boundary, Is.EqualTo(unit));
            ScientificValue zero = ScientificValue.Subtract(unit, unit);
            Assert.That(BitConverter.DoubleToInt64Bits(zero.Mantissa), Is.EqualTo(0L));
            Assert.That(zero.Exponent, Is.Zero);
            Assert.Throws<OverflowException>(() => ScientificValue.Subtract(oneAndHalf, unit));
        }

        [TestCase(1.0)]
        [TestCase(-1.0)]
        public void MixedExponentCancellationAtMinimumExponentChecksRange(double sign)
        {
            ScientificValue higher = ScientificValue.Create(sign, long.MinValue + 1);
            ScientificValue eight = ScientificValue.Create(sign * 8, long.MinValue);
            ScientificValue nineAndHalf = ScientificValue.Create(sign * 9.5, long.MinValue);

            ScientificValue difference = ScientificValue.Subtract(higher, eight);
            Assert.That(difference.Mantissa, Is.EqualTo(sign * 2).Within(2e-12));
            Assert.That(difference.Exponent, Is.EqualTo(long.MinValue));
            Assert.Throws<OverflowException>(() => ScientificValue.Subtract(higher, nineAndHalf));
        }

        [TestCase(125.0, 0L, 80.0, 0L, 4.5, 1L)]
        [TestCase(2.0, 0L, 5.0, 0L, -3.0, 0L)]
        [TestCase(-2.0, 0L, 5.0, 0L, -7.0, 0L)]
        [TestCase(2.0, 0L, -5.0, 0L, 7.0, 0L)]
        [TestCase(1.0, 100000000L, 1.0, 99999999L, 9.0, 99999999L)]
        public void SubtractProducesExpectedDifference(double leftMantissa, long leftExponent,
            double rightMantissa, long rightExponent, double expectedMantissa, long expectedExponent)
        {
            ScientificValue difference = ScientificValue.Subtract(
                ScientificValue.Create(leftMantissa, leftExponent),
                ScientificValue.Create(rightMantissa, rightExponent));

            Assert.That(difference.Mantissa, Is.EqualTo(expectedMantissa).Within(Math.Abs(expectedMantissa) * 1e-12));
            Assert.That(difference.Exponent, Is.EqualTo(expectedExponent));
        }

        [TestCase(0L)]
        [TestCase(-1000L)]
        [TestCase(100000000L)]
        public void SubtractAcrossPowerOfTenPreservesSignedResidual(long scale)
        {
            ScientificValue higher = ScientificValue.Create(1, scale);
            ScientificValue lower = ScientificValue.Create(9.5, scale - 1);
            ScientificValue positive = ScientificValue.Subtract(higher, lower);
            ScientificValue negative = ScientificValue.Subtract(lower, higher);

            Assert.That(positive.Mantissa, Is.EqualTo(5).Within(5e-12));
            Assert.That(positive.Exponent, Is.EqualTo(scale - 2));
            Assert.That(negative.Mantissa, Is.EqualTo(-5).Within(5e-12));
            Assert.That(negative.Exponent, Is.EqualTo(scale - 2));
            Assert.That(positive.CompareTo(ScientificValue.Create(0)), Is.GreaterThan(0));
            Assert.That(negative.CompareTo(ScientificValue.Create(0)), Is.LessThan(0));
        }

        [Test]
        public void SubtractEqualValuesReturnsCanonicalZero()
        {
            ScientificValue value = ScientificValue.Create(-1.25, 100000000);
            ScientificValue difference = ScientificValue.Subtract(value, value);

            Assert.That(difference.Mantissa, Is.Zero);
            Assert.That(difference.Exponent, Is.Zero);
        }

        [Test]
        public void SubtractZeroFromZeroProducesStorableCanonicalZero()
        {
            ScientificValue zero = ScientificValue.Create(0);
            ScientificValue difference = ScientificValue.Subtract(zero, zero);

            Assert.That(BitConverter.DoubleToInt64Bits(difference.Mantissa), Is.EqualTo(0L));
            Assert.That(difference.Exponent, Is.Zero);
            Assert.That(difference.ToStorageString(), Is.EqualTo("sv1|0000000000000000|0"));
            Assert.That(ScientificValue.TryParseStorageString(difference.ToStorageString(),
                out ScientificValue restored), Is.True);
            Assert.That(restored, Is.EqualTo(difference));
        }

        [Test]
        public void SubtractZeroAndDistantValuesBehavesConsistently()
        {
            ScientificValue value = ScientificValue.Create(2, 100000000);
            ScientificValue zero = ScientificValue.Create(0);
            ScientificValue unchanged = ScientificValue.Subtract(value, zero);
            ScientificValue negative = ScientificValue.Subtract(zero, value);

            Assert.That(unchanged.CompareTo(value), Is.Zero);
            Assert.That(negative.Mantissa, Is.EqualTo(-2));
            Assert.That(negative.Exponent, Is.EqualTo(100000000));
        }

        [TestCase(1.0, 1.0)]
        [TestCase(1.0, -1.0)]
        [TestCase(-1.0, 1.0)]
        public void SubtractOppositeExponentLimitsRoundsAwaySmallerOperand(double largeSign, double tinySign)
        {
            ScientificValue large = ScientificValue.Create(largeSign * 2, long.MaxValue);
            ScientificValue tiny = ScientificValue.Create(tinySign, long.MinValue);
            ScientificValue negatedLarge = ScientificValue.Create(-largeSign * 2, long.MaxValue);

            Assert.That(ScientificValue.Subtract(large, tiny), Is.EqualTo(large));
            Assert.That(ScientificValue.Subtract(tiny, large), Is.EqualTo(negatedLarge));
            Assert.That(large.Mantissa, Is.EqualTo(largeSign * 2));
            Assert.That(tiny.Mantissa, Is.EqualTo(tinySign));
        }

        [Test]
        public void SubtractCloseValuesRetainsKnownResidual()
        {
            ScientificValue difference = ScientificValue.Subtract(ScientificValue.Create(1.0001, 6),
                ScientificValue.Create(1, 6));

            Assert.That(difference.Exponent, Is.InRange(1L, 2L));
            double residual = difference.Mantissa * Math.Pow(10, difference.Exponent);
            Assert.That(residual, Is.EqualTo(100).Within(1e-8));
        }

        [TestCase(0L)]
        [TestCase(100000000L)]
        public void CloseSubtractionRetainsScaledResidualAfterStorageRoundTrip(long scale)
        {
            ScientificValue larger = ScientificValue.Create(1.0001, scale);
            ScientificValue smaller = ScientificValue.Create(1, scale);
            ScientificValue difference = ScientificValue.Subtract(larger, smaller);

            Assert.That(difference.CompareTo(ScientificValue.Create(0)), Is.GreaterThan(0));
            Assert.That(ScientificValue.TryParseStorageString(difference.ToStorageString(),
                out ScientificValue restored), Is.True);
            Assert.That(restored, Is.EqualTo(difference));

            ScientificValue ratio = ScientificValue.Divide(restored, smaller);
            Assert.That(ratio.Exponent, Is.InRange(-5L, -4L));
            double relativeResidual = ratio.Mantissa * Math.Pow(10, ratio.Exponent);
            Assert.That(relativeResidual, Is.EqualTo(0.0001).Within(1e-16));
        }

        [Test]
        public void SubtractRejectsOverflowAndNonzeroUnderflow()
        {
            Assert.Throws<OverflowException>(() => ScientificValue.Subtract(
                ScientificValue.Create(9, long.MaxValue), ScientificValue.Create(-1, long.MaxValue)));
            Assert.Throws<OverflowException>(() => ScientificValue.Subtract(
                ScientificValue.Create(1, long.MinValue), ScientificValue.Create(1.1, long.MinValue)));
        }

        [Test]
        public void MiningRewardAndUpgradeBalanceMatchExample()
        {
            ScientificValue balance = ScientificValue.Add(ScientificValue.Create(100), ScientificValue.Create(25));
            Assert.That(balance.CompareTo(ScientificValue.Create(125)), Is.Zero);

            balance = ScientificValue.Subtract(balance, ScientificValue.Create(80));
            Assert.That(balance.CompareTo(ScientificValue.Create(45)), Is.Zero);
            Assert.That(balance.CompareTo(ScientificValue.Create(50)), Is.LessThan(0));
            Assert.That(balance.CompareTo(ScientificValue.Create(45)), Is.Zero);
        }

        [Test]
        public void MiningAndUpgradeArithmeticPreservesLargeExponent()
        {
            ScientificValue balance = ScientificValue.Add(ScientificValue.Create(1, 100000000),
                ScientificValue.Create(2, 100000000));
            ScientificValue remaining = ScientificValue.Subtract(balance, ScientificValue.Create(1, 100000000));

            Assert.That(balance.Mantissa, Is.EqualTo(3));
            Assert.That(balance.Exponent, Is.EqualTo(100000000));
            Assert.That(remaining.CompareTo(ScientificValue.Create(2, 100000000)), Is.Zero);
        }

        [TestCase(0L)]
        [TestCase(100000000L)]
        public void SignedArithmeticCrossesZeroAfterStorageRoundTrip(long scale)
        {
            ScientificValue zero = ScientificValue.Create(0);
            ScientificValue difference = ScientificValue.Subtract(
                ScientificValue.Create(2, scale), ScientificValue.Create(5, scale));

            Assert.That(difference.Mantissa, Is.EqualTo(-3));
            Assert.That(difference.Exponent, Is.EqualTo(scale));
            Assert.That(difference.CompareTo(zero), Is.LessThan(0));
            Assert.That(ScientificValue.TryParseStorageString(difference.ToStorageString(),
                out ScientificValue restored), Is.True);
            Assert.That(restored, Is.EqualTo(difference));

            ScientificValue cancelled = ScientificValue.Add(restored, ScientificValue.Create(3, scale));
            Assert.That(BitConverter.DoubleToInt64Bits(cancelled.Mantissa), Is.EqualTo(0L));
            Assert.That(cancelled.Exponent, Is.Zero);

            ScientificValue positive = ScientificValue.Add(cancelled, ScientificValue.Create(2, scale));
            Assert.That(positive.Mantissa, Is.EqualTo(2));
            Assert.That(positive.Exponent, Is.EqualTo(scale));
            Assert.That(positive.CompareTo(zero), Is.GreaterThan(0));
        }

        [TestCase(0L)]
        [TestCase(100000000L)]
        public void ProductionPurchaseAndProgressWorkTogether(long scale)
        {
            ScientificValue balance = ScientificValue.Create(100, scale);
            ScientificValue reward = ScientificValue.Multiply(
                ScientificValue.Create(3, scale), ScientificValue.Create(2));
            balance = ScientificValue.Add(balance, reward);
            ScientificValue cost = ScientificValue.Create(80, scale);

            Assert.That(reward.Mantissa, Is.EqualTo(6).Within(6e-12));
            Assert.That(reward.Exponent, Is.EqualTo(scale));
            Assert.That(balance.Mantissa, Is.EqualTo(1.06).Within(1.06e-12));
            Assert.That(balance.Exponent, Is.EqualTo(scale + 2));
            Assert.That(balance.CompareTo(cost), Is.GreaterThan(0));

            balance = ScientificValue.Subtract(balance, cost);
            ScientificValue nextCost = ScientificValue.Multiply(cost, ScientificValue.Create(1.15));
            ScientificValue progress = ScientificValue.Divide(balance, ScientificValue.Create(100, scale));

            Assert.That(balance.Mantissa, Is.EqualTo(2.6).Within(2.6e-12));
            Assert.That(balance.Exponent, Is.EqualTo(scale + 1));
            Assert.That(nextCost.Mantissa, Is.EqualTo(9.2).Within(9.2e-12));
            Assert.That(nextCost.Exponent, Is.EqualTo(scale + 1));
            Assert.That(balance.CompareTo(nextCost), Is.LessThan(0));
            Assert.That(progress.Mantissa, Is.EqualTo(2.6).Within(2.6e-12));
            Assert.That(progress.Exponent, Is.EqualTo(-1));
        }

        [Test]
        public void ProductionOverTimeAddsExpectedRewardToBalance()
        {
            ScientificValue productionRate = ScientificValue.Create(3);
            ScientificValue elapsedSeconds = ScientificValue.Create(2);
            ScientificValue reward = ScientificValue.Multiply(productionRate, elapsedSeconds);
            ScientificValue balance = ScientificValue.Add(ScientificValue.Create(100), reward);

            Assert.That(reward.CompareTo(ScientificValue.Create(6)), Is.Zero);
            Assert.That(balance.Mantissa, Is.EqualTo(1.06).Within(1e-12));
            Assert.That(balance.Exponent, Is.EqualTo(2));
        }

        [TestCase(0L)]
        [TestCase(-1000L)]
        [TestCase(100000000L)]
        public void RepeatedMiningRewardsContinueAfterStorageRoundTrip(long scale)
        {
            ScientificValue reward = ScientificValue.Create(0.25, scale);
            ScientificValue uninterrupted = ScientificValue.Create(100, scale);
            for (int i = 0; i < 50; i++)
                uninterrupted = ScientificValue.Add(uninterrupted, reward);

            Assert.That(uninterrupted.Mantissa, Is.EqualTo(1.125).Within(1.125e-12));
            Assert.That(uninterrupted.Exponent, Is.EqualTo(scale + 2));
            Assert.That(ScientificValue.TryParseStorageString(uninterrupted.ToStorageString(),
                out ScientificValue restored), Is.True);
            Assert.That(restored, Is.EqualTo(uninterrupted));

            for (int i = 0; i < 50; i++)
            {
                uninterrupted = ScientificValue.Add(uninterrupted, reward);
                restored = ScientificValue.Add(restored, reward);
            }

            Assert.That(restored, Is.EqualTo(uninterrupted));
            Assert.That(restored.Mantissa, Is.EqualTo(1.25).Within(1.25e-12));
            Assert.That(restored.Exponent, Is.EqualTo(scale + 2));
        }

        [Test]
        public void RepeatedUpgradeIncreasesProduceExpectedCosts()
        {
            ScientificValue cost = ScientificValue.Create(100);
            ScientificValue multiplier = ScientificValue.Create(1.15);
            ScientificValue firstCost = ScientificValue.Multiply(cost, multiplier);
            ScientificValue secondCost = ScientificValue.Multiply(firstCost, multiplier);

            Assert.That(firstCost.Mantissa, Is.EqualTo(1.15).Within(1.15e-12));
            Assert.That(firstCost.Exponent, Is.EqualTo(2));
            Assert.That(secondCost.Mantissa, Is.EqualTo(1.3225).Within(1.3225e-12));
            Assert.That(secondCost.Exponent, Is.EqualTo(2));
            Assert.That(secondCost.CompareTo(firstCost), Is.GreaterThan(0));
        }

        [TestCase(0L)]
        [TestCase(100000000L)]
        public void RepeatedUpgradeCostsContinueAfterStorageRoundTrip(long scale)
        {
            ScientificValue multiplier = ScientificValue.Create(1.15);
            ScientificValue cost = ScientificValue.Create(100, scale);
            for (int i = 0; i < 5; i++)
                cost = ScientificValue.Multiply(cost, multiplier);

            Assert.That(cost.Mantissa, Is.EqualTo(2.0113571875).Within(2.0113571875e-12));
            Assert.That(cost.Exponent, Is.EqualTo(scale + 2));
            Assert.That(ScientificValue.TryParseStorageString(cost.ToStorageString(),
                out ScientificValue restored), Is.True);
            Assert.That(restored, Is.EqualTo(cost));

            for (int i = 0; i < 5; i++)
                restored = ScientificValue.Multiply(restored, multiplier);

            Assert.That(restored.Mantissa, Is.EqualTo(4.04555773570791).Within(4.04555773570791e-12));
            Assert.That(restored.Exponent, Is.EqualTo(scale + 2));
            Assert.That(restored.CompareTo(cost), Is.GreaterThan(0));
        }

        [TestCase(0L)]
        [TestCase(-1000L)]
        [TestCase(100000000L)]
        public void HundredUpgradeIncreasesMatchWithAndWithoutStorageRoundTrip(long scale)
        {
            ScientificValue multiplier = ScientificValue.Create(1.15);
            ScientificValue uninterrupted = ScientificValue.Create(100, scale);
            for (int i = 0; i < 50; i++)
                uninterrupted = ScientificValue.Multiply(uninterrupted, multiplier);

            Assert.That(ScientificValue.TryParseStorageString(uninterrupted.ToStorageString(),
                out ScientificValue restored), Is.True);
            Assert.That(restored, Is.EqualTo(uninterrupted));

            for (int i = 0; i < 50; i++)
            {
                uninterrupted = ScientificValue.Multiply(uninterrupted, multiplier);
                restored = ScientificValue.Multiply(restored, multiplier);
            }

            Assert.That(restored, Is.EqualTo(uninterrupted));
            Assert.That(restored.Mantissa, Is.EqualTo(1.1743134507002885).Within(1.1743134507002885e-12));
            Assert.That(restored.Exponent, Is.EqualTo(scale + 8));
        }

        [TestCase(0L)]
        [TestCase(-1000L)]
        [TestCase(100000000L)]
        public void RepeatedReductionsProduceExpectedValues(long scale)
        {
            ScientificValue initial = ScientificValue.Create(100, scale);
            ScientificValue factor = ScientificValue.Create(0.75);
            ScientificValue first = ScientificValue.Multiply(initial, factor);
            ScientificValue second = ScientificValue.Multiply(first, factor);

            Assert.That(first.Mantissa, Is.EqualTo(7.5).Within(7.5e-12));
            Assert.That(first.Exponent, Is.EqualTo(scale + 1));
            Assert.That(second.Mantissa, Is.EqualTo(5.625).Within(5.625e-12));
            Assert.That(second.Exponent, Is.EqualTo(scale + 1));
            Assert.That(first.CompareTo(initial), Is.LessThan(0));
            Assert.That(second.CompareTo(first), Is.LessThan(0));
            Assert.That(ScientificValue.TryParseStorageString(second.ToStorageString(),
                out ScientificValue restored), Is.True);
            Assert.That(restored, Is.EqualTo(second));
        }

        [Test]
        public void LargeUpgradeMultiplierRemainsDistinguishable()
        {
            ScientificValue cost = ScientificValue.Create(1, 100000000);
            ScientificValue increased = ScientificValue.Multiply(cost, ScientificValue.Create(1.15));

            Assert.That(increased.Mantissa, Is.EqualTo(1.15).Within(1.15e-12));
            Assert.That(increased.Exponent, Is.EqualTo(100000000));
            Assert.That(increased.CompareTo(cost), Is.GreaterThan(0));
        }

        [TestCase(25.0, 100.0)]
        [TestCase(2.5, 10.0)]
        public void ProgressRatioIsOneQuarter(double amount, double target)
        {
            ScientificValue ratio = ScientificValue.Divide(
                ScientificValue.Create(amount), ScientificValue.Create(target));

            Assert.That(ratio.Mantissa, Is.EqualTo(2.5).Within(2.5e-12));
            Assert.That(ratio.Exponent, Is.EqualTo(-1));
        }

        [Test]
        public void ProgressRatioWorksForValuesBeyondDoubleRange()
        {
            ScientificValue amount = ScientificValue.Create(2.5, 100000000);
            ScientificValue target = ScientificValue.Create(1, 100000001);
            ScientificValue ratio = ScientificValue.Divide(amount, target);

            Assert.That(ratio.Mantissa, Is.EqualTo(2.5).Within(2.5e-12));
            Assert.That(ratio.Exponent, Is.EqualTo(-1));
        }

        [TestCase(0L)]
        [TestCase(-1000L)]
        [TestCase(100000000L)]
        public void ProgressRatioAboveTargetSurvivesStorageRoundTrip(long scale)
        {
            ScientificValue amount = ScientificValue.Create(125, scale);
            ScientificValue target = ScientificValue.Create(100, scale);
            ScientificValue ratio = ScientificValue.Divide(amount, target);

            Assert.That(ratio.Mantissa, Is.EqualTo(1.25).Within(1.25e-12));
            Assert.That(ratio.Exponent, Is.Zero);
            Assert.That(ratio.CompareTo(ScientificValue.Create(1)), Is.GreaterThan(0));
            Assert.That(ScientificValue.TryParseStorageString(ratio.ToStorageString(),
                out ScientificValue restored), Is.True);
            Assert.That(restored, Is.EqualTo(ratio));
            Assert.That(restored.CompareTo(ScientificValue.Create(1)), Is.GreaterThan(0));
        }

        [TestCase(0.0, 0.0)]
        [TestCase(100.0, 1.0)]
        [TestCase(200.0, 2.0)]
        public void ProgressRatioAtZeroAmountExactTargetAndDoubleTarget(double amount, double expectedRatio)
        {
            ScientificValue target = ScientificValue.Create(100, 100000000);
            ScientificValue ratio = ScientificValue.Divide(ScientificValue.Create(amount, 100000000), target);

            Assert.That(ratio.Mantissa, Is.EqualTo(expectedRatio));
            Assert.That(ratio.Exponent, Is.Zero);
            Assert.That(ratio.CompareTo(ScientificValue.Create(1)), Is.EqualTo(expectedRatio.CompareTo(1.0)));
        }

        [Test]
        public void ProgressRatioRejectsZeroTarget()
        {
            Assert.Throws<DivideByZeroException>(() => ScientificValue.Divide(
                ScientificValue.Create(25), ScientificValue.Create(0)));
        }
    }
}
