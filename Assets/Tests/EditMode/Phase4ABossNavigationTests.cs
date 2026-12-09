using NUnit.Framework;
using CosmicOre.Numbers;

namespace CosmicOre.Tests.EditMode
{
    public class Phase4ABossAndNavigationTests
    {
        private CurrencyWallet _wallet;
        private MiningLoopState _state;

        [SetUp]
        public void SetUp()
        {
            _wallet = new CurrencyWallet();
            _state = new MiningLoopState(_wallet, seed: 12345);
        }

        [Test]
        public void BossFloor_DetectedEveryTenthFloor_AndShieldedEveryHundredth()
        {
            Assert.IsFalse(_state.IsBossFloor);
            Assert.AreEqual(10, _state.RocksRequiredForFloor);

            AdvanceToFloor(10);
            Assert.IsTrue(_state.IsBossFloor);
            Assert.IsFalse(_state.IsShieldedBossFloor);
            Assert.AreEqual(1, _state.RocksRequiredForFloor);
            Assert.AreEqual(30.0, _state.BossTimerMax, 0.001);
            Assert.AreEqual(30.0, _state.BossTimerRemaining, 0.001);

            AdvanceToFloor(100);
            Assert.IsTrue(_state.IsBossFloor);
            Assert.IsTrue(_state.IsShieldedBossFloor);
            Assert.IsTrue(_state.HasActiveShield);
        }

        [Test]
        public void BossTimer_CountsDownAndDropsBackOneFloorWithAutoAdvanceOffOnTimeout()
        {
            AdvanceToFloor(10);
            Assert.IsTrue(_state.AutoAdvance);

            int timedOutFloor = -1;
            _state.OnBossTimedOut += floor => timedOutFloor = floor;

            _state.Tick(12.5);
            Assert.AreEqual(17.5, _state.BossTimerRemaining, 0.001);

            // Expire remaining 17.5s
            _state.Tick(20.0);

            Assert.AreEqual(10, timedOutFloor);
            Assert.AreEqual(9, _state.CurrentFloor);
            Assert.AreEqual(10, _state.HighestUnlockedFloor);
            Assert.IsFalse(_state.AutoAdvance);
        }

        [Test]
        public void SetFloor_ClampsBetweenFloorOneAndHighestUnlockedFloor()
        {
            AdvanceToFloor(12);
            Assert.AreEqual(12, _state.CurrentFloor);
            Assert.AreEqual(12, _state.HighestUnlockedFloor);

            // Clamps below 1
            _state.SetFloor(-5);
            Assert.AreEqual(1, _state.CurrentFloor);
            Assert.IsFalse(_state.IsBossFloor);

            // Clamps above HighestUnlockedFloor (12)
            _state.SetFloor(99);
            Assert.AreEqual(12, _state.CurrentFloor);

            // Stepping back onto Boss Floor 10 initializes 30s boss timer
            _state.SetFloor(10);
            Assert.AreEqual(10, _state.CurrentFloor);
            Assert.IsTrue(_state.IsBossFloor);
            Assert.AreEqual(30.0, _state.BossTimerRemaining, 0.001);
        }

        private void AdvanceToFloor(int targetFloor)
        {
            _state.AutoAdvance = true;
            int safety = 0;
            while (_state.CurrentFloor < targetFloor && safety < 5000)
            {
                HyperDouble lethal = _state.CurrentOreMaxHp + _state.CurrentShieldMaxHp + (HyperDouble)10.0;
                _state.ApplyDamage(lethal, fixedGoldVariance: 1.0, fixedSkipRoll: 1.0);
                safety++;
            }
            Assert.AreEqual(targetFloor, _state.CurrentFloor, "Failed to reach target floor in test helper.");
        }
    }
}
