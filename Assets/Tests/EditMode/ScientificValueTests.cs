using System;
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

        [TestCase(125.0, 0L, 1.25, 2L)]
        [TestCase(-0.125, 0L, -1.25, -1L)]
        [TestCase(10.0, 999L, 1.0, 1000L)]
        public void CreateNormalizesFiniteMantissa(double input, long exponent, double expectedMantissa, long expectedExponent)
        {
            ScientificValue value = ScientificValue.Create(input, exponent);

            Assert.That(value.Mantissa, Is.EqualTo(expectedMantissa).Within(1e-14));
            Assert.That(value.Exponent, Is.EqualTo(expectedExponent));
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

        [Test]
        public void CompareRecognizesEquivalentNormalizedValues()
        {
            ScientificValue first = ScientificValue.Create(10, 4);
            ScientificValue second = ScientificValue.Create(1, 5);

            Assert.That(first.CompareTo(second), Is.Zero);
            Assert.That(second.CompareTo(first), Is.Zero);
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

        [Test]
        public void MultiplyRejectsResultsOutsideExponentRange()
        {
            ScientificValue largest = ScientificValue.Create(9, long.MaxValue);
            ScientificValue smallest = ScientificValue.Create(1, long.MinValue);

            Assert.Throws<OverflowException>(() => ScientificValue.Multiply(largest, ScientificValue.Create(2)));
            Assert.Throws<OverflowException>(() => ScientificValue.Multiply(smallest, ScientificValue.Create(1, -1)));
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

        [Test]
        public void DivideNormalizesBeforeCheckingFinalExponent()
        {
            ScientificValue quotient = ScientificValue.Divide(
                ScientificValue.Create(1, long.MaxValue), ScientificValue.Create(2, -1));

            Assert.That(quotient.Mantissa, Is.EqualTo(5));
            Assert.That(quotient.Exponent, Is.EqualTo(long.MaxValue));
        }

        [Test]
        public void DivideRejectsResultsOutsideExponentRange()
        {
            ScientificValue largest = ScientificValue.Create(1, long.MaxValue);
            ScientificValue smallest = ScientificValue.Create(1, long.MinValue);

            Assert.Throws<OverflowException>(() => ScientificValue.Divide(largest, ScientificValue.Create(1, -1)));
            Assert.Throws<OverflowException>(() => ScientificValue.Divide(smallest, ScientificValue.Create(2)));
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

        [Test]
        public void SubtractEqualValuesReturnsCanonicalZero()
        {
            ScientificValue value = ScientificValue.Create(-1.25, 100000000);
            ScientificValue difference = ScientificValue.Subtract(value, value);

            Assert.That(difference.Mantissa, Is.Zero);
            Assert.That(difference.Exponent, Is.Zero);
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

        [Test]
        public void SubtractCloseValuesRetainsKnownResidual()
        {
            ScientificValue difference = ScientificValue.Subtract(ScientificValue.Create(1.0001, 6),
                ScientificValue.Create(1, 6));

            Assert.That(difference.Exponent, Is.InRange(1L, 2L));
            double residual = difference.Mantissa * Math.Pow(10, difference.Exponent);
            Assert.That(residual, Is.EqualTo(100).Within(1e-8));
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

        [Test]
        public void ProgressRatioRejectsZeroTarget()
        {
            Assert.Throws<DivideByZeroException>(() => ScientificValue.Divide(
                ScientificValue.Create(25), ScientificValue.Create(0)));
        }
    }
}
