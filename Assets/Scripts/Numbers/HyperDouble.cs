using System;
using System.Globalization;
using System.Numerics;

namespace CosmicOre.Numbers
{
    public readonly struct HyperDouble : IComparable<HyperDouble>, IEquatable<HyperDouble>
    {
        public const int MaxExponentDigits = 10000;
        private const int AdditionPrecisionGapCutoff = 17;

        public static readonly HyperDouble Zero = new HyperDouble(0.0, 0L, default, false);
        public static readonly HyperDouble One = new HyperDouble(1.0, 0L, default, false);

        private static readonly BigInteger MaxBigExponent = BigInteger.Pow(10, MaxExponentDigits) - BigInteger.One;
        private static readonly BigInteger MinBigExponent = -MaxBigExponent;

        private readonly long _smallExponent;
        private readonly BigInteger _bigExponent;
        private readonly bool _usesBigExponent;

        public double Mantissa { get; }
        public BigInteger Exponent => _usesBigExponent ? _bigExponent : new BigInteger(_smallExponent);
        public bool IsZero => Mantissa == 0.0;
        public int Sign => Math.Sign(Mantissa);

        private HyperDouble(double mantissa, long smallExponent, BigInteger bigExponent, bool usesBigExponent)
        {
            Mantissa = mantissa;
            _smallExponent = smallExponent;
            _bigExponent = bigExponent;
            _usesBigExponent = usesBigExponent;
        }

        public static HyperDouble Create(double mantissa)
        {
            return CreateFromLong(mantissa, 0L);
        }

        public static HyperDouble Create(double mantissa, long exponent)
        {
            return CreateFromLong(mantissa, exponent);
        }

        public static HyperDouble Create(double mantissa, BigInteger exponent)
        {
            if (double.IsNaN(mantissa) || double.IsInfinity(mantissa))
                throw new ArgumentOutOfRangeException(nameof(mantissa), "The mantissa must be finite.");

            if (mantissa == 0.0)
                return Zero;

            int shift = 0;
            while (Math.Abs(mantissa) >= 10.0)
            {
                mantissa /= 10.0;
                shift++;
            }

            while (Math.Abs(mantissa) < 1.0)
            {
                mantissa *= 10.0;
                shift--;
            }

            if (shift != 0)
                exponent += shift;

            return FromNormalized(mantissa, exponent);
        }

        private static HyperDouble CreateFromLong(double mantissa, long exponent)
        {
            if (double.IsNaN(mantissa) || double.IsInfinity(mantissa))
                throw new ArgumentOutOfRangeException(nameof(mantissa), "The mantissa must be finite.");

            if (mantissa == 0.0)
                return Zero;

            int shift = 0;
            while (Math.Abs(mantissa) >= 10.0)
            {
                mantissa /= 10.0;
                shift++;
            }

            while (Math.Abs(mantissa) < 1.0)
            {
                mantissa *= 10.0;
                shift--;
            }

            if (shift > 0 && exponent > long.MaxValue - shift)
                return FromNormalized(mantissa, new BigInteger(exponent) + shift);
            if (shift < 0 && exponent < long.MinValue - shift)
                return FromNormalized(mantissa, new BigInteger(exponent) + shift);

            return new HyperDouble(mantissa, exponent + shift, default, false);
        }

        private static HyperDouble FromNormalized(double mantissa, BigInteger exponent)
        {
            if (mantissa == 0.0)
                return Zero;

            if (exponent > MaxBigExponent || exponent < MinBigExponent)
                throw new OverflowException($"Exponent exceeds supported {MaxExponentDigits}-digit limit.");

            if (exponent >= long.MinValue && exponent <= long.MaxValue)
                return new HyperDouble(mantissa, (long)exponent, default, false);

            return new HyperDouble(mantissa, 0L, exponent, true);
        }

        public static HyperDouble Pow10(long exponent)
        {
            return new HyperDouble(1.0, exponent, default, false);
        }

        public static HyperDouble Pow10(BigInteger exponent)
        {
            return FromNormalized(1.0, exponent);
        }

        public static HyperDouble Add(HyperDouble left, HyperDouble right)
        {
            if (left.IsZero)
                return right;
            if (right.IsZero)
                return left;

            if (left.CompareExponent(right) < 0)
            {
                HyperDouble temp = left;
                left = right;
                right = temp;
            }

            if (!left._usesBigExponent && !right._usesBigExponent)
            {
                decimal fastGap = (decimal)left._smallExponent - right._smallExponent;
                if (fastGap > AdditionPrecisionGapCutoff)
                    return left;

                double sumMantissa = left.Mantissa + right.Mantissa * Math.Pow(10.0, -(double)fastGap);
                if (sumMantissa == 0.0)
                    return Zero;

                HyperDouble norm = CreateFromLong(sumMantissa, 0L);
                BigInteger totalExp = new BigInteger(left._smallExponent) + norm.Exponent;
                return FromNormalized(norm.Mantissa, totalExp);
            }

            BigInteger gap = left.Exponent - right.Exponent;
            if (gap > AdditionPrecisionGapCutoff)
                return left;

            double mantissaSum = left.Mantissa + right.Mantissa * Math.Pow(10.0, -(double)(int)gap);
            if (mantissaSum == 0.0)
                return Zero;

            HyperDouble normalized = CreateFromLong(mantissaSum, 0L);
            return FromNormalized(normalized.Mantissa, left.Exponent + normalized.Exponent);
        }

        public static HyperDouble Subtract(HyperDouble left, HyperDouble right)
        {
            if (right.IsZero)
                return left;

            return Add(left, -right);
        }

        public static HyperDouble Multiply(HyperDouble left, HyperDouble right)
        {
            if (left.IsZero || right.IsZero)
                return Zero;

            HyperDouble product = CreateFromLong(left.Mantissa * right.Mantissa, 0L);

            if (!left._usesBigExponent && !right._usesBigExponent && !product._usesBigExponent)
            {
                decimal expSum = (decimal)left._smallExponent + right._smallExponent + product._smallExponent;
                if (expSum >= long.MinValue && expSum <= long.MaxValue)
                    return new HyperDouble(product.Mantissa, (long)expSum, default, false);
            }

            return FromNormalized(product.Mantissa, left.Exponent + right.Exponent + product.Exponent);
        }

        public static HyperDouble Divide(HyperDouble dividend, HyperDouble divisor)
        {
            if (divisor.IsZero)
                throw new DivideByZeroException("Cannot divide by HyperDouble.Zero.");
            if (dividend.IsZero)
                return Zero;

            HyperDouble quotient = CreateFromLong(dividend.Mantissa / divisor.Mantissa, 0L);

            if (!dividend._usesBigExponent && !divisor._usesBigExponent && !quotient._usesBigExponent)
            {
                decimal expDiff = (decimal)dividend._smallExponent - divisor._smallExponent + quotient._smallExponent;
                if (expDiff >= long.MinValue && expDiff <= long.MaxValue)
                    return new HyperDouble(quotient.Mantissa, (long)expDiff, default, false);
            }

            return FromNormalized(quotient.Mantissa, dividend.Exponent - divisor.Exponent + quotient.Exponent);
        }

        public static float RatioToFloat(HyperDouble current, HyperDouble max)
        {
            if (max.IsZero)
                throw new DivideByZeroException("Maximum value cannot be zero.");
            if (max.Sign < 0)
                throw new ArgumentOutOfRangeException(nameof(max), "Maximum value must be strictly positive.");
            if (current.Sign <= 0)
                return 0f;
            if (current >= max)
                return 1f;

            HyperDouble ratio = Divide(current, max);
            if (!ratio._usesBigExponent && ratio._smallExponent < -30)
                return 0f;

            double raw = ratio.Mantissa * Math.Pow(10.0, (double)ratio.Exponent);
            if (double.IsNaN(raw) || raw <= 0.0)
                return 0f;
            if (raw >= 1.0)
                return 1f;

            return (float)raw;
        }

        public string ToStorageString()
        {
            ulong bits = unchecked((ulong)BitConverter.DoubleToInt64Bits(Mantissa));
            string expText = _usesBigExponent
                ? _bigExponent.ToString("R", CultureInfo.InvariantCulture)
                : _smallExponent.ToString(CultureInfo.InvariantCulture);

            return "hd1|" + bits.ToString("X16", CultureInfo.InvariantCulture) + "|" + expText;
        }

        public static bool TryParseStorageString(string text, out HyperDouble value)
        {
            value = Zero;
            if (string.IsNullOrEmpty(text) || text.Length > MaxExponentDigits + 24)
                return false;

            string[] parts = text.Split('|');
            if (parts.Length != 3 || parts[0] != "hd1" || parts[1].Length != 16)
                return false;

            if (!ulong.TryParse(parts[1], NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out ulong bits))
                return false;

            string expPart = parts[2];
            if (!IsCanonicalSignedInteger(expPart))
                return false;

            if (!BigInteger.TryParse(expPart, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out BigInteger exponent))
                return false;

            if (exponent > MaxBigExponent || exponent < MinBigExponent)
                return false;

            double mantissa = BitConverter.Int64BitsToDouble(unchecked((long)bits));
            if (double.IsNaN(mantissa) || double.IsInfinity(mantissa))
                return false;

            if (mantissa == 0.0)
            {
                if (bits != 0UL || exponent != BigInteger.Zero)
                    return false;
                value = Zero;
                return true;
            }

            if (Math.Abs(mantissa) < 1.0 || Math.Abs(mantissa) >= 10.0)
                return false;

            value = FromNormalized(mantissa, exponent);
            return true;
        }

        private static bool IsCanonicalSignedInteger(string s)
        {
            if (string.IsNullOrEmpty(s))
                return false;

            int start = 0;
            if (s[0] == '-')
            {
                if (s.Length == 1 || s == "-0")
                    return false;
                start = 1;
            }
            else if (s[0] == '+')
            {
                return false;
            }

            if (s.Length - start > 1 && s[start] == '0')
                return false;

            for (int i = start; i < s.Length; i++)
            {
                if (s[i] < '0' || s[i] > '9')
                    return false;
            }

            return true;
        }

        private int CompareExponent(HyperDouble other)
        {
            if (!_usesBigExponent && !other._usesBigExponent)
                return _smallExponent.CompareTo(other._smallExponent);

            return Exponent.CompareTo(other.Exponent);
        }

        public int CompareTo(HyperDouble other)
        {
            int sign = Sign;
            int otherSign = other.Sign;
            if (sign != otherSign)
                return sign.CompareTo(otherSign);
            if (sign == 0)
                return 0;

            int expComparison = CompareExponent(other);
            if (expComparison != 0)
                return sign * expComparison;

            return Mantissa.CompareTo(other.Mantissa);
        }

        public bool Equals(HyperDouble other)
        {
            if (IsZero && other.IsZero)
                return true;
            if (IsZero || other.IsZero)
                return false;

            return Mantissa.Equals(other.Mantissa) && CompareExponent(other) == 0;
        }

        public override bool Equals(object obj)
        {
            return obj is HyperDouble other && Equals(other);
        }

        public override int GetHashCode()
        {
            if (IsZero)
                return 0;

            unchecked
            {
                int expHash = _usesBigExponent ? _bigExponent.GetHashCode() : _smallExponent.GetHashCode();
                return (Mantissa.GetHashCode() * 397) ^ expHash;
            }
        }

        public override string ToString()
        {
            if (IsZero)
                return "0";

            string expStr = _usesBigExponent
                ? _bigExponent.ToString("R", CultureInfo.InvariantCulture)
                : _smallExponent.ToString(CultureInfo.InvariantCulture);

            return Mantissa.ToString("G15", CultureInfo.InvariantCulture) + "e" + expStr;
        }

        public static HyperDouble operator +(HyperDouble left, HyperDouble right) => Add(left, right);
        public static HyperDouble operator -(HyperDouble left, HyperDouble right) => Subtract(left, right);
        public static HyperDouble operator -(HyperDouble value) => value.IsZero ? Zero : new HyperDouble(-value.Mantissa, value._smallExponent, value._bigExponent, value._usesBigExponent);
        public static HyperDouble operator *(HyperDouble left, HyperDouble right) => Multiply(left, right);
        public static HyperDouble operator /(HyperDouble left, HyperDouble right) => Divide(left, right);

        public static bool operator ==(HyperDouble left, HyperDouble right) => left.Equals(right);
        public static bool operator !=(HyperDouble left, HyperDouble right) => !left.Equals(right);
        public static bool operator <(HyperDouble left, HyperDouble right) => left.CompareTo(right) < 0;
        public static bool operator >(HyperDouble left, HyperDouble right) => left.CompareTo(right) > 0;
        public static bool operator <=(HyperDouble left, HyperDouble right) => left.CompareTo(right) <= 0;
        public static bool operator >=(HyperDouble left, HyperDouble right) => left.CompareTo(right) >= 0;

        public static implicit operator HyperDouble(double value) => CreateFromLong(value, 0L);
        public static implicit operator HyperDouble(int value) => CreateFromLong(value, 0L);
        public static implicit operator HyperDouble(long value) => CreateFromLong(value, 0L);
    }
}
