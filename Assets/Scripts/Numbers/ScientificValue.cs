using System;
using System.Globalization;

namespace CosmicOre.Numbers
{
    internal readonly struct ScientificValue : IComparable<ScientificValue>, IEquatable<ScientificValue>
    {
        internal double Mantissa { get; }
        internal long Exponent { get; }

        private ScientificValue(double mantissa, long exponent)
        {
            Mantissa = mantissa;
            Exponent = exponent;
        }

        internal static ScientificValue Create(double mantissa, long exponent = 0)
        {
            if (double.IsNaN(mantissa) || double.IsInfinity(mantissa))
                throw new ArgumentOutOfRangeException(nameof(mantissa), "The mantissa must be finite.");

            if (mantissa == 0)
                return default;

            while (Math.Abs(mantissa) >= 10)
            {
                mantissa /= 10;
                exponent = checked(exponent + 1);
            }

            while (Math.Abs(mantissa) < 1)
            {
                mantissa *= 10;
                exponent = checked(exponent - 1);
            }

            return new ScientificValue(mantissa, exponent);
        }

        internal string ToStorageString()
        {
            ulong bits = unchecked((ulong)BitConverter.DoubleToInt64Bits(Mantissa));
            return "sv1|" + bits.ToString("X16", CultureInfo.InvariantCulture) + "|" +
                Exponent.ToString(CultureInfo.InvariantCulture);
        }

        internal static bool TryParseStorageString(string text, out ScientificValue value)
        {
            value = default;
            if (text == null || text.Length > 42)
                return false;

            string[] parts = text.Split('|');
            if (parts.Length != 3 || parts[0] != "sv1" || parts[1].Length != 16 ||
                !ulong.TryParse(parts[1], NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out ulong bits) ||
                !long.TryParse(parts[2], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long exponent))
                return false;

            double mantissa = BitConverter.Int64BitsToDouble(unchecked((long)bits));
            if (double.IsNaN(mantissa) || double.IsInfinity(mantissa))
                return false;
            if (mantissa == 0)
                return bits == 0 && exponent == 0;
            if (Math.Abs(mantissa) < 1 || Math.Abs(mantissa) >= 10)
                return false;

            value = new ScientificValue(mantissa, exponent);
            return true;
        }

        internal static ScientificValue Add(ScientificValue left, ScientificValue right)
        {
            if (left.Mantissa == 0)
                return right;
            if (right.Mantissa == 0)
                return left;

            if (left.Exponent < right.Exponent)
            {
                ScientificValue temporary = left;
                left = right;
                right = temporary;
            }

            decimal gap = (decimal)left.Exponent - right.Exponent;
            if (gap > 17)
                return left;

            double sumMantissa = left.Mantissa + right.Mantissa * Math.Pow(10, -(double)gap);
            if (sumMantissa == 0)
                return default;

            ScientificValue sum = Create(sumMantissa);
            decimal exponent = (decimal)left.Exponent + sum.Exponent;
            if (exponent > long.MaxValue || exponent < long.MinValue)
                throw new OverflowException("The sum is outside the supported exponent range.");

            return new ScientificValue(sum.Mantissa, (long)exponent);
        }

        internal static ScientificValue Subtract(ScientificValue left, ScientificValue right)
        {
            if (right.Mantissa == 0)
                return left;

            return Add(left, new ScientificValue(-right.Mantissa, right.Exponent));
        }

        internal static ScientificValue Multiply(ScientificValue left, ScientificValue right)
        {
            if (left.Mantissa == 0 || right.Mantissa == 0)
                return default;

            ScientificValue product = Create(left.Mantissa * right.Mantissa);
            decimal exponent = (decimal)left.Exponent + right.Exponent + product.Exponent;
            if (exponent > long.MaxValue || exponent < long.MinValue)
                throw new OverflowException("The product is outside the supported exponent range.");

            return new ScientificValue(product.Mantissa, (long)exponent);
        }

        internal static ScientificValue Divide(ScientificValue dividend, ScientificValue divisor)
        {
            if (divisor.Mantissa == 0)
                throw new DivideByZeroException();
            if (dividend.Mantissa == 0)
                return default;

            ScientificValue quotient = Create(dividend.Mantissa / divisor.Mantissa);
            decimal exponent = (decimal)dividend.Exponent - divisor.Exponent + quotient.Exponent;
            if (exponent > long.MaxValue || exponent < long.MinValue)
                throw new OverflowException("The quotient is outside the supported exponent range.");

            return new ScientificValue(quotient.Mantissa, (long)exponent);
        }

        public int CompareTo(ScientificValue other)
        {
            int sign = Math.Sign(Mantissa);
            int otherSign = Math.Sign(other.Mantissa);
            if (sign != otherSign)
                return sign.CompareTo(otherSign);
            if (sign == 0)
                return 0;

            int exponentComparison = Exponent.CompareTo(other.Exponent);
            return exponentComparison != 0 ? sign * exponentComparison : Mantissa.CompareTo(other.Mantissa);
        }

        public bool Equals(ScientificValue other)
        {
            return Mantissa.Equals(other.Mantissa) && Exponent == other.Exponent;
        }

        public override bool Equals(object obj)
        {
            return obj is ScientificValue other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return (Mantissa.GetHashCode() * 397) ^ Exponent.GetHashCode();
            }
        }

        public static bool operator ==(ScientificValue left, ScientificValue right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(ScientificValue left, ScientificValue right)
        {
            return !left.Equals(right);
        }
    }
}
