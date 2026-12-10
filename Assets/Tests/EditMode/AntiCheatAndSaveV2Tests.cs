using System;
using System.Numerics;
using System.Reflection;
using CosmicOre.Numbers;
using CosmicOre.Security;
using NUnit.Framework;

namespace CosmicOre.Tests.EditMode
{
    [TestFixture]
    public class AntiCheatAndSaveV2Tests
    {
        [TestCase(60, 1.0)]
        [TestCase(100, 1.0)]
        [TestCase(150, 1.0)]
        [TestCase(250, 1.0)]
        [TestCase(0, 1.0)]
        public void ClickBatch_ValidRatesAreAccepted(int clicks, double seconds)
        {
            var guard = new AntiCheatGuard();
            for (int i = 0; i < 100; i++)
                Assert.IsTrue(guard.RecordClickBatch(clicks, seconds));
            Assert.AreEqual(0, guard.TotalFlaggedAnomalies);
        }

        [TestCase(10000, 0.01)]
        [TestCase(251, 1.0)]
        [TestCase(-1, 1.0)]
        [TestCase(1, 0.0)]
        [TestCase(1, -1.0)]
        [TestCase(1, double.NaN)]
        [TestCase(1, double.PositiveInfinity)]
        public void ClickBatch_InvalidOrInjectedBatchIsRejected(int clicks, double seconds)
        {
            var guard = new AntiCheatGuard();
            Assert.IsFalse(guard.RecordClickBatch(clicks, seconds));
            Assert.AreEqual(1, guard.TotalFlaggedAnomalies);
        }

        [Test]
        public void FloorTransition_RequiresExplicitAuthorizationForLargeSkips()
        {
            var guard = new AntiCheatGuard();
            Assert.IsTrue(guard.ValidateFloorTransition(100, 150, 0));
            Assert.IsTrue(guard.ValidateFloorTransition(100, 1, 1));
            Assert.IsFalse(guard.ValidateFloorTransition(100, 151, 1));
            Assert.IsTrue(guard.ValidateFloorTransition(100, 151, 1, legitimateSkip: true));
            Assert.IsFalse(guard.ValidateFloorTransition(100, 0, 1, legitimateSkip: true));
            Assert.IsFalse(guard.ValidateFloorTransition(0, 1, 0));
            Assert.IsFalse(guard.ValidateFloorTransition(1, int.MaxValue, 0));
            Assert.IsFalse(guard.ValidateFloorTransition(1, 1, -1));
            Assert.AreEqual(5, guard.TotalFlaggedAnomalies);
        }

        [Test]
        public void CurrencyDelta_UsesGainRatherThanBalanceAndChecksExponentBoundary()
        {
            var guard = new AntiCheatGuard();
            Assert.IsTrue(guard.ValidateCurrencyDelta(100, 90, 0));
            Assert.IsTrue(guard.ValidateCurrencyDelta(0, HyperDouble.Pow10(50), 1));
            Assert.IsFalse(guard.ValidateCurrencyDelta(0, HyperDouble.Pow10(51), 1));
            Assert.IsFalse(guard.ValidateCurrencyDelta(0, 1, 0));
            Assert.IsFalse(guard.ValidateCurrencyDelta(-1, 1, 1));
            Assert.AreEqual(3, guard.TotalFlaggedAnomalies);
        }

        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        [TestCase(double.NegativeInfinity)]
        public void CurrencyDelta_RejectsInvalidMantissas(double mantissa)
        {
            // HyperDouble's public constructors reject these values; simulate corrupt internal data.
            var constructor = typeof(HyperDouble).GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic,
                null, new[] { typeof(double), typeof(long), typeof(BigInteger), typeof(bool) }, null);
            var invalid = (HyperDouble)constructor.Invoke(new object[] { mantissa, 0L, BigInteger.Zero, false });
            var guard = new AntiCheatGuard();
            Assert.IsFalse(guard.ValidateCurrencyDelta(0, invalid, 1));
            Assert.IsFalse(guard.ValidateCurrencyDelta(invalid, 0, 1));
            Assert.IsFalse(guard.ValidateCurrencyDelta(0, 1, invalid));
            Assert.AreEqual(3, guard.TotalFlaggedAnomalies);
        }

        [Test]
        public void RestoredAnomalyCountIsValidatedAndDoesNotOverflow()
        {
            var guard = new AntiCheatGuard();
            Assert.Throws<ArgumentOutOfRangeException>(() => guard.RestoreFlaggedAnomalies(-1));
            guard.RestoreFlaggedAnomalies(int.MaxValue);
            Assert.IsFalse(guard.RecordClickBatch(-1, 1.0));
            Assert.AreEqual(int.MaxValue, guard.TotalFlaggedAnomalies);
        }
    }
}
