using System.Globalization;
using System.Numerics;
using NUnit.Framework;

namespace CosmicOre.Tests
{
    public class ExactExponentExperimentsTests
    {
        [TestCase(100, 101)]
        [TestCase(1000, 1001)]
        [TestCase(10000, 10001)]
        public void ExactExponentRetainsIncrementAcrossNormalization(int power, int decimalDigits)
        {
            BigInteger exponent = BigInteger.Pow(new BigInteger(10), power);
            BigInteger incrementedExponent = exponent + BigInteger.One;
            BigInteger coefficient = new BigInteger(10);
            BigInteger normalizedCoefficient = coefficient / 10;

            Assert.That(exponent.ToString(CultureInfo.InvariantCulture).Length, Is.EqualTo(decimalDigits));
            Assert.That(incrementedExponent - exponent, Is.EqualTo(BigInteger.One));
            Assert.That(incrementedExponent.CompareTo(exponent), Is.GreaterThan(0));
            Assert.That(normalizedCoefficient, Is.EqualTo(BigInteger.One));
            Assert.That(coefficient % 10, Is.EqualTo(BigInteger.Zero));
        }

        [TestCase(10, 1, 1)]
        [TestCase(100, 1, 2)]
        [TestCase(-10, -1, 1)]
        public void IntegerCoefficientNormalizationPreservesExactExponentOffset(
            int coefficient, int expectedCoefficient, int expectedOffset)
        {
            BigInteger exponent = BigInteger.Pow(new BigInteger(10), 1000);
            (BigInteger normalizedCoefficient, BigInteger normalizedExponent) =
                NormalizeIntegerCoefficient(new BigInteger(coefficient), exponent);

            Assert.That(normalizedCoefficient, Is.EqualTo(new BigInteger(expectedCoefficient)));
            Assert.That(normalizedExponent, Is.EqualTo(exponent + expectedOffset));
        }

        [TestCase(250, 25, 1)]
        [TestCase(-250, -25, 1)]
        [TestCase(0, 0, 0)]
        public void NormalizationHandlesNonUnitCoefficientsAndCanonicalZero(
            int coefficient, int expectedCoefficient, int expectedOffset)
        {
            BigInteger exponent = BigInteger.Pow(new BigInteger(10), 1000);
            (BigInteger normalizedCoefficient, BigInteger normalizedExponent) =
                NormalizeIntegerCoefficient(new BigInteger(coefficient), exponent);
            BigInteger expectedExponent = coefficient == 0 ? BigInteger.Zero : exponent + expectedOffset;

            Assert.That(normalizedCoefficient, Is.EqualTo(new BigInteger(expectedCoefficient)));
            Assert.That(normalizedExponent, Is.EqualTo(expectedExponent));

            (BigInteger repeatedCoefficient, BigInteger repeatedExponent) =
                NormalizeIntegerCoefficient(normalizedCoefficient, normalizedExponent);
            Assert.That(repeatedCoefficient, Is.EqualTo(normalizedCoefficient));
            Assert.That(repeatedExponent, Is.EqualTo(normalizedExponent));
        }

        [TestCase(9, 0, 1, 0, 1, 1)]
        [TestCase(1, 1, -9, 0, 1, 0)]
        public void BoundedAdditionAlignsExactExponentAtHyperScale(
            int leftCoefficient, int leftOffset, int rightCoefficient, int rightOffset,
            int expectedCoefficient, int expectedOffset)
        {
            BigInteger exponent = BigInteger.Pow(new BigInteger(10), 1000);
            var left = (coefficient: new BigInteger(leftCoefficient), exponent: exponent + leftOffset);
            var right = (coefficient: new BigInteger(rightCoefficient), exponent: exponent + rightOffset);
            var result = AddBounded(left, right);
            var reversed = AddBounded(right, left);

            Assert.That(result.coefficient, Is.EqualTo(new BigInteger(expectedCoefficient)));
            Assert.That(result.exponent, Is.EqualTo(exponent + expectedOffset));
            Assert.That(reversed, Is.EqualTo(result));
        }

        [Test]
        public void IntegerCoefficientNormalizationCanonicalizesEquivalentExponentForms()
        {
            BigInteger exponent = BigInteger.Pow(new BigInteger(10), 1000);
            var equivalentForm = NormalizeIntegerCoefficient(new BigInteger(10), exponent);
            var canonicalForm = (coefficient: BigInteger.One, exponent: exponent + BigInteger.One);

            Assert.That(equivalentForm, Is.EqualTo(canonicalForm));
            Assert.That(equivalentForm.GetHashCode(), Is.EqualTo(canonicalForm.GetHashCode()));
        }

        [Test]
        public void BoundedComparisonOrdersEquivalentFormsAcrossExponents()
        {
            BigInteger exponent = BigInteger.Pow(new BigInteger(10), 1000);
            var lower = (coefficient: new BigInteger(9), exponent: exponent);
            var upper = (coefficient: BigInteger.One, exponent: exponent + BigInteger.One);

            Assert.That(CompareBounded(lower, upper), Is.LessThan(0));
            Assert.That(CompareBounded(upper, lower), Is.GreaterThan(0));
        }

        [Test]
        public void BoundedComparisonOrdersNegativeValuesAndCanonicalZero()
        {
            BigInteger exponent = BigInteger.Pow(new BigInteger(10), 1000);
            var lessNegative = (coefficient: new BigInteger(-9), exponent: exponent);
            var moreNegative = (coefficient: -BigInteger.One, exponent: exponent + BigInteger.One);
            var negative = (coefficient: -BigInteger.One, exponent: exponent);
            var zeroAtExponent = (coefficient: BigInteger.Zero, exponent: exponent);
            var zeroAtDifferentExponent = (coefficient: BigInteger.Zero, exponent: exponent - 1);
            var positive = (coefficient: BigInteger.One, exponent: exponent);

            Assert.That(CompareBounded(lessNegative, moreNegative), Is.GreaterThan(0));
            Assert.That(CompareBounded(moreNegative, lessNegative), Is.LessThan(0));
            Assert.That(CompareBounded(negative, zeroAtExponent), Is.LessThan(0));
            Assert.That(CompareBounded(zeroAtExponent, positive), Is.LessThan(0));
            Assert.That(CompareBounded(zeroAtExponent, zeroAtDifferentExponent), Is.Zero);
        }

        [Test]
        public void BoundedComparisonHandlesGapBeyondAdditionLimit()
        {
            BigInteger exponent = BigInteger.Pow(new BigInteger(10), 1000);
            var larger = (coefficient: BigInteger.One, exponent: exponent);
            var smaller = (coefficient: BigInteger.One, exponent: exponent - 21);

            Assert.That(CompareBounded(larger, smaller), Is.GreaterThan(0));
            Assert.That(CompareBounded(smaller, larger), Is.LessThan(0));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => AddBounded(larger, smaller));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => AddBounded(smaller, larger));
        }

        [Test]
        public void BoundedAdditionAlignsGapOneInEitherOperandOrder()
        {
            BigInteger exponent = BigInteger.Pow(new BigInteger(10), 1000);
            var larger = (coefficient: BigInteger.One, exponent: exponent);
            var smaller = (coefficient: BigInteger.One, exponent: exponent - BigInteger.One);
            var expected = (coefficient: new BigInteger(11), exponent: exponent - BigInteger.One);

            Assert.That(AddBounded(larger, smaller), Is.EqualTo(expected));
            Assert.That(AddBounded(smaller, larger), Is.EqualTo(expected));
        }

        [Test]
        public void BoundedSubtractionAlignsGapOneAndPreservesOperandOrderSigns()
        {
            BigInteger exponent = BigInteger.Pow(new BigInteger(10), 1000);
            var larger = (coefficient: BigInteger.One, exponent: exponent);
            var smaller = (coefficient: new BigInteger(9), exponent: exponent - BigInteger.One);
            var positiveResult = (coefficient: BigInteger.One, exponent: exponent - BigInteger.One);
            var negativeResult = (coefficient: -BigInteger.One, exponent: exponent - BigInteger.One);

            Assert.That(SubtractBounded(larger, smaller), Is.EqualTo(positiveResult));
            Assert.That(SubtractBounded(smaller, larger), Is.EqualTo(negativeResult));
        }

        [Test]
        public void BoundedAdditionRejectsUnsupportedGapAndPreservesCanonicalZero()
        {
            BigInteger exponent = BigInteger.Pow(new BigInteger(10), 1000);
            var value = (coefficient: BigInteger.One, exponent: exponent);
            var opposite = (coefficient: -BigInteger.One, exponent: exponent);
            var distant = (coefficient: BigInteger.One, exponent: exponent - 21);
            var zero = AddBounded(value, opposite);

            Assert.That(zero.coefficient, Is.EqualTo(BigInteger.Zero));
            Assert.That(zero.exponent, Is.EqualTo(BigInteger.Zero));
            Assert.That(AddBounded(zero, value), Is.EqualTo(value));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => AddBounded(value, distant));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => AddBounded(distant, value));
        }

        [TestCase(19)]
        [TestCase(20)]
        public void BoundedAdditionAcceptsGapsThroughLimit(int gap)
        {
            BigInteger exponent = BigInteger.Pow(new BigInteger(10), 1000);
            var large = (coefficient: BigInteger.One, exponent: exponent);
            var small = (coefficient: BigInteger.One, exponent: exponent - gap);
            var result = AddBounded(large, small);

            Assert.That(result.coefficient, Is.EqualTo(BigInteger.Pow(10, gap) + BigInteger.One));
            Assert.That(result.exponent, Is.EqualTo(exponent - gap));
            Assert.That(AddBounded(small, large), Is.EqualTo(result));
        }

        [Test]
        public void BoundedAdditionNormalizesEquivalentInputBeforeCheckingGap()
        {
            BigInteger exponent = BigInteger.Pow(new BigInteger(10), 1000);
            var large = (coefficient: BigInteger.One, exponent: exponent);
            var normalized = (coefficient: BigInteger.One, exponent: exponent - 20);
            var equivalent = (coefficient: new BigInteger(10), exponent: exponent - 21);
            var result = AddBounded(large, equivalent);

            Assert.That(result.coefficient, Is.EqualTo(BigInteger.Pow(10, 20) + BigInteger.One));
            Assert.That(result.exponent, Is.EqualTo(exponent - 20));
            Assert.That(result, Is.EqualTo(AddBounded(large, normalized)));
            Assert.That(AddBounded(equivalent, large), Is.EqualTo(result));
        }

        [Test]
        public void BoundedAdditionRejectsGapExpandedByNormalization()
        {
            BigInteger exponent = BigInteger.Pow(new BigInteger(10), 1000);
            var unnormalized = (coefficient: new BigInteger(10), exponent: exponent);
            var lower = (coefficient: BigInteger.One, exponent: exponent - 20);
            var normalized = NormalizeIntegerCoefficient(unnormalized.coefficient, unnormalized.exponent);

            Assert.That(normalized.coefficient, Is.EqualTo(BigInteger.One));
            Assert.That(normalized.exponent, Is.EqualTo(exponent + BigInteger.One));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => AddBounded(unnormalized, lower));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => AddBounded(lower, unnormalized));
        }

        [TestCase(-1)]
        [TestCase(0)]
        [TestCase(1)]
        public void BoundedAdditionPreservesCancellationResidualAtGapLimit(int residual)
        {
            BigInteger exponent = BigInteger.Pow(new BigInteger(10), 1000);
            var large = (coefficient: BigInteger.One, exponent: exponent);
            var offset = (coefficient: -BigInteger.Pow(10, 20) + residual, exponent: exponent - 20);
            var result = AddBounded(large, offset);

            Assert.That(result.coefficient, Is.EqualTo(new BigInteger(residual)));
            Assert.That(result.exponent, Is.EqualTo(residual == 0 ? BigInteger.Zero : exponent - 20));
            Assert.That(AddBounded(offset, large), Is.EqualTo(result));
        }

        [Test]
        public void BoundedAdditionRejectsNearCancellationBeyondGapLimit()
        {
            BigInteger exponent = BigInteger.Pow(new BigInteger(10), 1000);
            var large = (coefficient: BigInteger.One, exponent: exponent);
            var offset = (coefficient: BigInteger.Parse("-999999999999999999999", CultureInfo.InvariantCulture),
                exponent: exponent - 21);
            var normalizedOffset = NormalizeIntegerCoefficient(offset.coefficient, offset.exponent);

            Assert.That(normalizedOffset, Is.EqualTo(offset));
            Assert.That(BigInteger.Pow(10, 21) + offset.coefficient, Is.EqualTo(BigInteger.One));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => AddBounded(large, offset));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => AddBounded(offset, large));
        }

        [Test]
        public void SharedExponentCoefficientExperimentChecksOrderingAndAffordability()
        {
            BigInteger exponent = BigInteger.Pow(new BigInteger(10), 1000);
            var balance = (coefficient: 1m, exponent: exponent);
            var increased = (coefficient: 1.15m, exponent: exponent);
            var doubled = (coefficient: 2m, exponent: exponent);

            Assert.That(increased.exponent, Is.EqualTo(balance.exponent));
            Assert.That(doubled.exponent, Is.EqualTo(balance.exponent));
            Assert.That(balance.coefficient.CompareTo(increased.coefficient), Is.LessThan(0));
            Assert.That(increased.coefficient.CompareTo(doubled.coefficient), Is.LessThan(0));
            Assert.That(balance.coefficient >= doubled.coefficient, Is.False);
            Assert.That(doubled.coefficient >= balance.coefficient, Is.True);

            var equalCost = (coefficient: 1m, exponent: exponent);
            Assert.That(balance.coefficient.CompareTo(equalCost.coefficient), Is.Zero);
            Assert.That(balance.exponent, Is.EqualTo(equalCost.exponent));
            Assert.That(balance.coefficient >= equalCost.coefficient, Is.True);
        }

        [Test]
        public void SharedExponentCoefficientExperimentChecksMultiplicationAndSubtraction()
        {
            BigInteger exponent = BigInteger.Pow(new BigInteger(10), 1000);
            var value = (coefficient: 1m, exponent: exponent);
            var doubled = (coefficient: 2m, exponent: exponent);
            var increased = MultiplySameExponentCoefficient(value, 1.15m);
            var remainder = SubtractSameExponentCoefficients(doubled, value);
            decimal increaseRelativeError = System.Math.Abs(increased.coefficient - 1.15m) / 1.15m;
            decimal subtractionRelativeError = System.Math.Abs(remainder.coefficient - 1m);

            Assert.That(increased.exponent, Is.EqualTo(exponent));
            Assert.That(increaseRelativeError, Is.LessThanOrEqualTo(0.000000000001m));
            Assert.That(remainder.exponent, Is.EqualTo(exponent));
            Assert.That(subtractionRelativeError, Is.LessThanOrEqualTo(0.000000000001m));
        }

        [Test]
        public void ExactPairMultiplicationRetainsFifteenPercentIncrease()
        {
            BigInteger exponent = BigInteger.Pow(new BigInteger(10), 1000);
            var value = (coefficient: BigInteger.One, exponent: exponent);
            var multiplier = (coefficient: new BigInteger(115), exponent: new BigInteger(-2));
            var result = MultiplyExactPairs(value, multiplier);

            Assert.That(result.coefficient, Is.EqualTo(new BigInteger(115)));
            Assert.That(result.exponent, Is.EqualTo(exponent - 2));
            Assert.That(MultiplyExactPairs(multiplier, value), Is.EqualTo(result));
        }

        [Test]
        public void ExactPairMultiplicationAddsTwoExtremeExponents()
        {
            BigInteger exponent = BigInteger.Pow(new BigInteger(10), 1000);
            var value = (coefficient: BigInteger.One, exponent: exponent);
            var result = MultiplyExactPairs(value, value);

            Assert.That(result.coefficient, Is.EqualTo(BigInteger.One));
            Assert.That(result.exponent, Is.EqualTo(exponent * 2));
            Assert.That(result.exponent, Is.GreaterThan(exponent));
        }

        [Test]
        public void ExactPairMultiplicationCancelsOppositeExtremeExponents()
        {
            BigInteger exponent = BigInteger.Pow(new BigInteger(10), 1000);
            var large = (coefficient: new BigInteger(20), exponent: exponent);
            var small = (coefficient: new BigInteger(25), exponent: -exponent);
            var result = MultiplyExactPairs(large, small);

            Assert.That(result.coefficient, Is.EqualTo(new BigInteger(5)));
            Assert.That(result.exponent, Is.EqualTo(new BigInteger(2)));
            Assert.That(MultiplyExactPairs(small, large), Is.EqualTo(result));
        }

        [Test]
        public void ExactPairMultiplicationNormalizesNegativeProductAndZero()
        {
            BigInteger exponent = BigInteger.Pow(new BigInteger(10), 1000);
            var negative = (coefficient: new BigInteger(-2), exponent: exponent);
            var five = (coefficient: new BigInteger(5), exponent: BigInteger.Zero);
            var zero = (coefficient: BigInteger.Zero, exponent: exponent);
            var result = MultiplyExactPairs(negative, five);
            var zeroResult = MultiplyExactPairs(negative, zero);

            Assert.That(result.coefficient, Is.EqualTo(-BigInteger.One));
            Assert.That(result.exponent, Is.EqualTo(exponent + BigInteger.One));
            Assert.That(MultiplyExactPairs(five, negative), Is.EqualTo(result));
            Assert.That(zeroResult.coefficient, Is.EqualTo(BigInteger.Zero));
            Assert.That(zeroResult.exponent, Is.EqualTo(BigInteger.Zero));
        }

        private static (decimal coefficient, BigInteger exponent) MultiplySameExponentCoefficient(
            (decimal coefficient, BigInteger exponent) value, decimal multiplier)
        {
            return (value.coefficient * multiplier, value.exponent);
        }

        private static (decimal coefficient, BigInteger exponent) SubtractSameExponentCoefficients(
            (decimal coefficient, BigInteger exponent) left,
            (decimal coefficient, BigInteger exponent) right)
        {
            if (left.exponent != right.exponent)
                throw new System.ArgumentException("The experiment requires a shared exponent.");

            return (left.coefficient - right.coefficient, left.exponent);
        }

        private static (BigInteger coefficient, BigInteger exponent) MultiplyExactPairs(
            (BigInteger coefficient, BigInteger exponent) left,
            (BigInteger coefficient, BigInteger exponent) right)
        {
            return NormalizeIntegerCoefficient(left.coefficient * right.coefficient, left.exponent + right.exponent);
        }

        private static int CompareBounded(
            (BigInteger coefficient, BigInteger exponent) left,
            (BigInteger coefficient, BigInteger exponent) right)
        {
            left = NormalizeIntegerCoefficient(left.coefficient, left.exponent);
            right = NormalizeIntegerCoefficient(right.coefficient, right.exponent);
            if (left.coefficient.Sign != right.coefficient.Sign)
                return left.coefficient.Sign.CompareTo(right.coefficient.Sign);
            if (left.coefficient.IsZero)
                return 0;

            int magnitudeComparison = ComparePositiveMagnitudes(
                BigInteger.Abs(left.coefficient), left.exponent,
                BigInteger.Abs(right.coefficient), right.exponent);
            return left.coefficient.Sign < 0 ? -magnitudeComparison : magnitudeComparison;
        }

        private static int ComparePositiveMagnitudes(
            BigInteger leftCoefficient, BigInteger leftExponent,
            BigInteger rightCoefficient, BigInteger rightExponent)
        {
            string leftDigits = leftCoefficient.ToString(CultureInfo.InvariantCulture);
            string rightDigits = rightCoefficient.ToString(CultureInfo.InvariantCulture);
            BigInteger leftOrder = leftExponent + leftDigits.Length;
            BigInteger rightOrder = rightExponent + rightDigits.Length;
            int orderComparison = leftOrder.CompareTo(rightOrder);
            if (orderComparison != 0)
                return orderComparison;

            int digitCount = System.Math.Max(leftDigits.Length, rightDigits.Length);
            for (int i = 0; i < digitCount; i++)
            {
                char leftDigit = i < leftDigits.Length ? leftDigits[i] : '0';
                char rightDigit = i < rightDigits.Length ? rightDigits[i] : '0';
                int digitComparison = leftDigit.CompareTo(rightDigit);
                if (digitComparison != 0)
                    return digitComparison;
            }

            return 0;
        }

        private static (BigInteger coefficient, BigInteger exponent) SubtractBounded(
            (BigInteger coefficient, BigInteger exponent) left,
            (BigInteger coefficient, BigInteger exponent) right)
        {
            return AddBounded(left, (-right.coefficient, right.exponent));
        }

        private static (BigInteger coefficient, BigInteger exponent) AddBounded(
            (BigInteger coefficient, BigInteger exponent) left,
            (BigInteger coefficient, BigInteger exponent) right)
        {
            left = NormalizeIntegerCoefficient(left.coefficient, left.exponent);
            right = NormalizeIntegerCoefficient(right.coefficient, right.exponent);
            if (left.coefficient.IsZero)
                return right;
            if (right.coefficient.IsZero)
                return left;

            BigInteger gap = BigInteger.Abs(left.exponent - right.exponent);
            if (gap > 20)
                throw new System.ArgumentOutOfRangeException(nameof(right), "The experiment supports exponent gaps up to 20.");

            BigInteger exponent = BigInteger.Min(left.exponent, right.exponent);
            BigInteger leftScaled = left.coefficient * BigInteger.Pow(10, (int)(left.exponent - exponent));
            BigInteger rightScaled = right.coefficient * BigInteger.Pow(10, (int)(right.exponent - exponent));
            return NormalizeIntegerCoefficient(leftScaled + rightScaled, exponent);
        }

        private static (BigInteger coefficient, BigInteger exponent) NormalizeIntegerCoefficient(
            BigInteger coefficient, BigInteger exponent)
        {
            if (coefficient.IsZero)
                return (BigInteger.Zero, BigInteger.Zero);

            while (coefficient % 10 == BigInteger.Zero)
            {
                coefficient /= 10;
                exponent += BigInteger.One;
            }

            return (coefficient, exponent);
        }
    }
}
