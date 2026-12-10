using System;
using CosmicOre.Numbers;

namespace CosmicOre.Security
{
    /// <summary>
    /// Audits caller-supplied batches and transitions. A rejected observation is not applied
    /// by this class; the caller must honor the return value.
    /// </summary>
    public sealed class AntiCheatGuard
    {
        public const double MaxClicksPerSecond = 250.0;
        public const int MaxFloorAdvance = 50;
        public const int MaxGainExponentDifference = 50;

        public int TotalFlaggedAnomalies { get; private set; }

        public bool RecordClickBatch(int clickCount, double elapsedSeconds)
        {
            if (clickCount < 0 || double.IsNaN(elapsedSeconds) || double.IsInfinity(elapsedSeconds) ||
                elapsedSeconds <= 0.0 || clickCount / elapsedSeconds > MaxClicksPerSecond)
                return FlagAnomaly();

            return true;
        }

        public bool ValidateFloorTransition(int previousHighestFloor, int newFloor, int prestigeLayer)
        {
            return ValidateFloorTransition(previousHighestFloor, newFloor, prestigeLayer, false);
        }

        /// <param name="legitimateSkip">True only when a trusted prestige or skip mechanic authorized this transition.</param>
        public bool ValidateFloorTransition(int previousHighestFloor, int newFloor, int prestigeLayer, bool legitimateSkip)
        {
            if (previousHighestFloor < 1 || newFloor < 1 || prestigeLayer < 0 ||
                (!legitimateSkip && (long)newFloor - previousHighestFloor > MaxFloorAdvance))
                return FlagAnomaly();

            return true;
        }

        public bool ValidateCurrencyDelta(HyperDouble previousBalance, HyperDouble newBalance, HyperDouble maxExpectedGain)
        {
            if (!IsFiniteNonNegative(previousBalance) || !IsFiniteNonNegative(newBalance) ||
                !IsFiniteNonNegative(maxExpectedGain))
                return FlagAnomaly();

            if (newBalance <= previousBalance)
                return true;

            HyperDouble gain = newBalance - previousBalance;
            if (maxExpectedGain.IsZero || gain.Exponent - maxExpectedGain.Exponent > MaxGainExponentDifference)
                return FlagAnomaly();

            return true;
        }

        public void RestoreFlaggedAnomalies(int count)
        {
            if (count < 0)
                throw new ArgumentOutOfRangeException(nameof(count));
            TotalFlaggedAnomalies = count;
        }

        private static bool IsFiniteNonNegative(HyperDouble value)
        {
            return !double.IsNaN(value.Mantissa) && !double.IsInfinity(value.Mantissa) && value.Mantissa >= 0.0;
        }

        private bool FlagAnomaly()
        {
            if (TotalFlaggedAnomalies < int.MaxValue)
                TotalFlaggedAnomalies++;
            return false;
        }
    }
}
