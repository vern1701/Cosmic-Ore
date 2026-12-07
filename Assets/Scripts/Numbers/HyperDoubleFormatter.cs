using System;
using System.Globalization;
using System.Numerics;
using System.Text;

namespace CosmicOre.Numbers
{
    public enum NotationMode
    {
        Standard = 0,
        Scientific = 1,
        Engineering = 2
    }

    public static class HyperDoubleFormatter
    {
        public const int DefaultDecimals = 3;
        public static readonly BigInteger MaxAbbreviationExponent = new BigInteger(100000);
        public static readonly BigInteger LayeredThresholdExponent = new BigInteger(1000000);

        private static readonly string[] BaseSuffixes =
        {
            "",
            "K",
            "M",
            "B",
            "T",
            "Qa",
            "Qi",
            "Sx",
            "Sp",
            "Oc",
            "No"
        };

        private static readonly string[] OnesRoots = { "", "U", "D", "T", "Qa", "Qi", "Sx", "Sp", "O", "N" };
        private static readonly string[] TensRoots = { "", "Dc", "Vg", "Tg", "Qag", "Qig", "Sxg", "Spg", "Og", "Ng" };
        private static readonly string[] HundredsRoots = { "", "Ce", "DuCe", "TrCe", "QaCe", "QiCe", "SxCe", "SpCe", "OCe", "NCe" };
        private static readonly string[] MilliaOnesPrefixes = { "", "", "Du", "Tr", "Qa", "Qi", "Sx", "Sp", "O", "N" };

        public static string Format(
            HyperDouble value,
            NotationMode mode = NotationMode.Standard,
            int decimals = DefaultDecimals)
        {
            if (decimals < 0) decimals = 0;

            if (double.IsNaN(value.Mantissa)) return "NaN";
            if (double.IsPositiveInfinity(value.Mantissa)) return "Infinity";
            if (double.IsNegativeInfinity(value.Mantissa)) return "-Infinity";
            if (value.Mantissa == 0.0) return "0";

            bool isNegative = value.Mantissa < 0.0;
            HyperDouble absVal = isNegative ? -value : value;
            string signPrefix = isNegative ? "-" : "";

            if (absVal.Exponent < 3)
            {
                double raw = absVal.Mantissa * Math.Pow(10.0, (int)absVal.Exponent);
                if (raw >= 999.9995 && mode == NotationMode.Standard)
                {
                    return signPrefix + FormatWithDecimals(1.0, decimals) + "K";
                }
                if (raw >= 999.9995 && (mode == NotationMode.Scientific || mode == NotationMode.Engineering))
                {
                    return signPrefix + FormatWithDecimals(1.0, decimals) + "e3";
                }

                if (Math.Abs(raw - Math.Round(raw)) < 1e-9)
                {
                    return signPrefix + Math.Round(raw).ToString("0", CultureInfo.InvariantCulture);
                }

                return signPrefix + raw.ToString("0.###", CultureInfo.InvariantCulture);
            }

            if (absVal.Exponent >= LayeredThresholdExponent)
            {
                return signPrefix + FormatLayered(absVal, decimals);
            }

            switch (mode)
            {
                case NotationMode.Scientific:
                    return signPrefix + FormatScientific(absVal, decimals);

                case NotationMode.Engineering:
                    return signPrefix + FormatEngineering(absVal, decimals);

                case NotationMode.Standard:
                default:
                    if (absVal.Exponent < MaxAbbreviationExponent)
                    {
                        return signPrefix + FormatAbbreviated(absVal, decimals);
                    }
                    return signPrefix + FormatScientific(absVal, decimals);
            }
        }

        public static string FormatAbbreviated(HyperDouble absVal, int decimals = DefaultDecimals)
        {
            long exp = (long)absVal.Exponent;
            long groupIndex = exp / 3;
            int remainder = (int)(exp % 3);

            double scaledMantissa = absVal.Mantissa * Math.Pow(10.0, remainder);

            double roundThreshold = 1000.0 - 0.5 * Math.Pow(10.0, -decimals);
            if (scaledMantissa >= roundThreshold)
            {
                scaledMantissa /= 1000.0;
                groupIndex++;
                if (groupIndex * 3 >= (long)MaxAbbreviationExponent)
                {
                    return FormatScientific(absVal, decimals);
                }
            }

            string suffix = GetAbbreviationSuffix((int)groupIndex);
            return FormatWithDecimals(scaledMantissa, decimals) + suffix;
        }

        public static string FormatScientific(HyperDouble absVal, int decimals = DefaultDecimals)
        {
            double m = absVal.Mantissa;
            BigInteger exp = absVal.Exponent;

            double roundThreshold = 10.0 - 0.5 * Math.Pow(10.0, -decimals);
            if (m >= roundThreshold)
            {
                m /= 10.0;
                exp += 1;
            }

            return FormatWithDecimals(m, decimals) + "e" + exp.ToString(CultureInfo.InvariantCulture);
        }

        public static string FormatEngineering(HyperDouble absVal, int decimals = DefaultDecimals)
        {
            BigInteger exp = absVal.Exponent;
            int remainder = (int)(exp % 3);
            if (remainder < 0) remainder += 3;

            BigInteger engExp = exp - remainder;
            double scaledMantissa = absVal.Mantissa * Math.Pow(10.0, remainder);

            double roundThreshold = 1000.0 - 0.5 * Math.Pow(10.0, -decimals);
            if (scaledMantissa >= roundThreshold)
            {
                scaledMantissa /= 1000.0;
                engExp += 3;
            }

            return FormatWithDecimals(scaledMantissa, decimals) + "e" + engExp.ToString(CultureInfo.InvariantCulture);
        }

        public static string FormatLayered(HyperDouble absVal, int decimals = DefaultDecimals)
        {
            double log10Mantissa = Math.Log10(absVal.Mantissa);
            BigInteger exp = absVal.Exponent;

            if (exp <= new BigInteger(double.MaxValue / 10.0))
            {
                double firstLog = (double)exp + log10Mantissa;
                double secondLog = Math.Log10(firstLog);
                return "ee" + FormatWithDecimals(secondLog, decimals);
            }

            double bigLog = BigInteger.Log10(exp);
            return "ee" + FormatWithDecimals(bigLog, decimals);
        }

        public static string GetAbbreviationSuffix(int groupIndex)
        {
            if (groupIndex <= 0) return string.Empty;
            if (groupIndex < BaseSuffixes.Length) return BaseSuffixes[groupIndex];

            int illionIndex = groupIndex - 1;
            int milliaCount = illionIndex / 1000;
            int remainder = illionIndex % 1000;

            StringBuilder sb = new StringBuilder();

            if (milliaCount > 0)
            {
                sb.Append(BuildMilliaPrefix(milliaCount));
            }

            if (remainder > 0)
            {
                sb.Append(BuildUnderThousandRoot(remainder));
            }

            return sb.ToString();
        }

        private static string BuildMilliaPrefix(int milliaCount)
        {
            if (milliaCount == 1) return "Mi";
            if (milliaCount < 10) return MilliaOnesPrefixes[milliaCount] + "Mi";
            return BuildUnderThousandRoot(milliaCount) + "Mi";
        }

        private static string BuildUnderThousandRoot(int n)
        {
            int hundreds = n / 100;
            int tens = (n / 10) % 10;
            int ones = n % 10;

            StringBuilder sb = new StringBuilder();
            if (hundreds > 0)
            {
                sb.Append(HundredsRoots[hundreds]);
            }
            if (ones > 0)
            {
                sb.Append(OnesRoots[ones]);
            }
            if (tens > 0)
            {
                sb.Append(TensRoots[tens]);
            }
            return sb.ToString();
        }

        private static string FormatWithDecimals(double value, int decimals)
        {
            if (decimals == 0)
            {
                return Math.Round(value, MidpointRounding.AwayFromZero).ToString("0", CultureInfo.InvariantCulture);
            }

            string format = "0." + new string('0', decimals);
            return value.ToString(format, CultureInfo.InvariantCulture);
        }
    }
}
