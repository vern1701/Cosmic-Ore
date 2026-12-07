using System;
using CosmicOre.Numbers;
using NUnit.Framework;

namespace CosmicOre.Tests.EditMode
{
    public class MiningLoopStateTests
    {
        private static double ToDouble(HyperDouble val)
        {
            if (val.IsZero) return 0.0;
            return val.Sign * val.Mantissa * Math.Pow(10.0, (long)val.Exponent);
        }

        private static void AdvanceToFloor(MiningLoopState loop, int targetFloor)
        {
            while (loop.CurrentFloor < targetFloor)
            {
                HyperDouble lethal = loop.CurrentShieldHp + loop.CurrentOreHp + (HyperDouble)1.0;
                loop.ApplyDamage(lethal, fixedGoldVariance: 1.0, fixedSkipRoll: 0.99);
            }
        }

        [Test]
        public void CurrencyWallet_TracksAllNineCurrenciesSeparately()
        {
            var wallet = new CurrencyWallet();

            wallet.Add(CurrencyType.Gold, (HyperDouble)50.0);
            wallet.Add(CurrencyType.CosmicShards, (HyperDouble)10.0);
            wallet.Add(CurrencyType.Taskium, (HyperDouble)25.0);
            wallet.Add(CurrencyType.SkillStones, (HyperDouble)5.0);
            wallet.Add(CurrencyType.Diamonds, (HyperDouble)100.0);
            wallet.Add(CurrencyType.Essences, (HyperDouble)3.0);
            wallet.Add(CurrencyType.Elementium, (HyperDouble)7.0);
            wallet.Add(CurrencyType.DungeonKeys, (HyperDouble)2.0);
            wallet.Add(CurrencyType.AbyssKeys, (HyperDouble)4.0);

            Assert.AreEqual(50.0, ToDouble(wallet.GetBalance(CurrencyType.Gold)), 1e-6);
            Assert.AreEqual(10.0, ToDouble(wallet.GetBalance(CurrencyType.CosmicShards)), 1e-6);
            Assert.AreEqual(25.0, ToDouble(wallet.GetBalance(CurrencyType.Taskium)), 1e-6);
            Assert.AreEqual(5.0, ToDouble(wallet.GetBalance(CurrencyType.SkillStones)), 1e-6);
            Assert.AreEqual(100.0, ToDouble(wallet.GetBalance(CurrencyType.Diamonds)), 1e-6);
            Assert.AreEqual(3.0, ToDouble(wallet.GetBalance(CurrencyType.Essences)), 1e-6);
            Assert.AreEqual(7.0, ToDouble(wallet.GetBalance(CurrencyType.Elementium)), 1e-6);
            Assert.AreEqual(2.0, ToDouble(wallet.GetBalance(CurrencyType.DungeonKeys)), 1e-6);
            Assert.AreEqual(4.0, ToDouble(wallet.GetBalance(CurrencyType.AbyssKeys)), 1e-6);

            Assert.IsTrue(wallet.TrySpend(CurrencyType.Gold, (HyperDouble)20.0));
            Assert.AreEqual(30.0, ToDouble(wallet.GetBalance(CurrencyType.Gold)), 1e-6);
            Assert.IsFalse(wallet.TrySpend(CurrencyType.Gold, (HyperDouble)999.0));
        }

        [Test]
        public void FloorOne_TakesTenClicksToBreak_AndAwardsGoldShardsAndPerClickTaskium()
        {
            var wallet = new CurrencyWallet();
            var loop = new MiningLoopState(wallet);

            Assert.AreEqual(1, loop.CurrentFloor);
            Assert.AreEqual(10.0, ToDouble(loop.CurrentOreMaxHp), 1e-6);
            Assert.AreEqual(1.0, ToDouble(loop.EffectiveClickDamage), 1e-6);

            // 9 clicks reduce HP from 10 to 1 without breaking the rock yet, awarding 9 Taskium
            for (int i = 0; i < 9; i++)
            {
                loop.ProcessClick(fixedGoldVariance: 1.0, fixedSkipRoll: 0.99);
            }

            Assert.AreEqual(1.0, ToDouble(loop.CurrentOreHp), 1e-6);
            Assert.AreEqual(0, loop.RocksBrokenOnFloor);
            Assert.AreEqual(0.0, ToDouble(wallet.GetBalance(CurrencyType.Gold)), 1e-6);
            Assert.AreEqual(0.0, ToDouble(wallet.GetBalance(CurrencyType.CosmicShards)), 1e-6);
            Assert.AreEqual(9.0, ToDouble(wallet.GetBalance(CurrencyType.Taskium)), 1e-6);

            // 10th click breaks the rock: awards 2 Gold (at 1.0x variance), 1 Cosmic Shard, and 10th Taskium
            loop.ProcessClick(fixedGoldVariance: 1.0, fixedSkipRoll: 0.99);

            Assert.AreEqual(1, loop.RocksBrokenOnFloor);
            Assert.AreEqual(10.0, ToDouble(loop.CurrentOreHp), 1e-6);
            Assert.AreEqual(2.0, ToDouble(wallet.GetBalance(CurrencyType.Gold)), 1e-6);
            Assert.AreEqual(1.0, ToDouble(wallet.GetBalance(CurrencyType.CosmicShards)), 1e-6);
            Assert.AreEqual(10.0, ToDouble(wallet.GetBalance(CurrencyType.Taskium)), 1e-6);
        }

        [Test]
        public void StandardFloor_AdvancesToFloorTwo_AfterTenBreaks()
        {
            var wallet = new CurrencyWallet();
            var loop = new MiningLoopState(wallet);

            for (int i = 0; i < 10; i++)
            {
                loop.ApplyDamage((HyperDouble)10.0, fixedGoldVariance: 1.0, fixedSkipRoll: 0.99);
            }

            Assert.AreEqual(2, loop.CurrentFloor);
            Assert.AreEqual(2, loop.HighestUnlockedFloor);
            Assert.AreEqual(0, loop.RocksBrokenOnFloor);
            Assert.AreEqual(20.0, ToDouble(wallet.GetBalance(CurrencyType.Gold)), 1e-6);
            Assert.AreEqual(10.0, ToDouble(wallet.GetBalance(CurrencyType.CosmicShards)), 1e-6);
        }

        [Test]
        public void VariableGoldDrop_ScalesBetweenHalfAndOnePointFive()
        {
            var wallet = new CurrencyWallet();
            var loop = new MiningLoopState(wallet);

            // Minimum variance 0.5x on Floor 1 (base 2 Gold) -> 1 Gold
            loop.ApplyDamage((HyperDouble)10.0, fixedGoldVariance: 0.5, fixedSkipRoll: 0.99);
            Assert.AreEqual(1.0, ToDouble(wallet.GetBalance(CurrencyType.Gold)), 1e-6);

            // Maximum variance 1.5x on Floor 1 (base 2 Gold) -> 3 Gold (total 4 Gold)
            loop.ApplyDamage((HyperDouble)10.0, fixedGoldVariance: 1.5, fixedSkipRoll: 0.99);
            Assert.AreEqual(4.0, ToDouble(wallet.GetBalance(CurrencyType.Gold)), 1e-6);
        }

        [Test]
        public void OreDefeated_ReportsEachCreditedRewardDuringOverkill()
        {
            var wallet = new CurrencyWallet();
            var loop = new MiningLoopState(wallet);
            int defeated = 0;
            int broken = 0;
            loop.OnOreBroken += (gold, shards) => broken++;
            loop.OnOreDefeated += (gold, shards, boss) =>
            {
                defeated++;
                Assert.AreEqual(3.0, ToDouble(gold), 1e-6);
                Assert.AreEqual(1.0, ToDouble(shards), 1e-6);
                Assert.IsFalse(boss);
                Assert.AreEqual(defeated * 3.0, ToDouble(wallet.GetBalance(CurrencyType.Gold)), 1e-6);
                Assert.AreEqual(defeated, ToDouble(wallet.GetBalance(CurrencyType.CosmicShards)), 1e-6);
            };

            loop.ApplyDamage((HyperDouble)30.0, fixedGoldVariance: 1.5);

            Assert.AreEqual(3, defeated);
            Assert.AreEqual(3, broken);
        }

        [Test]
        public void OreDefeated_ReportsBossBeforeFloorAdvances()
        {
            var wallet = new CurrencyWallet();
            var loop = new MiningLoopState(wallet);
            AdvanceToFloor(loop, 10);
            HyperDouble expectedGold = loop.CalculateBaseGoldDrop(10) * (HyperDouble)0.5;
            int defeated = 0;
            loop.OnOreDefeated += (gold, shards, boss) =>
            {
                defeated++;
                Assert.IsTrue(boss);
                Assert.AreEqual(10, loop.CurrentFloor);
                Assert.AreEqual(ToDouble(expectedGold), ToDouble(gold), 1e-6);
                Assert.AreEqual(5.0, ToDouble(shards), 1e-6);
            };

            loop.ApplyDamage(loop.CurrentOreHp, fixedGoldVariance: 0.5);

            Assert.AreEqual(1, defeated);
            Assert.AreEqual(11, loop.CurrentFloor);
        }

        [Test]
        public void OreDefeated_ReportsZeroForGoldTheWalletDoesNotCredit()
        {
            var wallet = new CurrencyWallet();
            var loop = new MiningLoopState(wallet) { GoldMultiplier = (HyperDouble)(-1.0) };
            int defeated = 0;
            loop.OnOreDefeated += (gold, shards, boss) =>
            {
                defeated++;
                Assert.AreEqual(0.0, ToDouble(gold), 1e-6);
                Assert.AreEqual(1.0, ToDouble(shards), 1e-6);
                Assert.AreEqual(0.0, ToDouble(wallet.GetBalance(CurrencyType.Gold)), 1e-6);
            };

            loop.ApplyDamage(loop.CurrentOreHp, fixedGoldVariance: 1.0);

            Assert.AreEqual(1, defeated);
        }

        [Test]
        public void TenthFloorBoss_HasThirtySecondTimer_AndDropsBackOnTimeout()
        {
            var wallet = new CurrencyWallet();
            var loop = new MiningLoopState(wallet);

            AdvanceToFloor(loop, 10);

            Assert.AreEqual(10, loop.CurrentFloor);
            Assert.IsTrue(loop.IsBossFloor);
            Assert.IsFalse(loop.IsShieldedBossFloor);
            Assert.AreEqual(30.0, loop.BossTimerRemaining, 1e-6);

            bool timedOutFired = false;
            loop.OnBossTimedOut += _ => timedOutFired = true;

            // Tick 30 seconds without killing boss -> drops back to Floor 9 and disables AutoAdvance
            loop.Tick(30.0);

            Assert.IsTrue(timedOutFired);
            Assert.AreEqual(9, loop.CurrentFloor);
            Assert.IsFalse(loop.AutoAdvance);
        }

        [Test]
        public void HundredthFloorBoss_HasShield_AndFiresMilestoneEventOnKill()
        {
            var wallet = new CurrencyWallet();
            var loop = new MiningLoopState(wallet);

            AdvanceToFloor(loop, 100);

            Assert.AreEqual(100, loop.CurrentFloor);
            Assert.IsTrue(loop.IsBossFloor);
            Assert.IsTrue(loop.IsShieldedBossFloor);
            Assert.IsTrue(loop.HasActiveShield);

            HyperDouble initialOreHp = loop.CurrentOreHp;
            HyperDouble initialShieldHp = loop.CurrentShieldHp;

            // Deal damage equal to shield HP -> shield breaks, ore HP stays untouched
            loop.ApplyDamage(initialShieldHp, fixedGoldVariance: 1.0, fixedSkipRoll: 0.99);
            Assert.IsFalse(loop.HasActiveShield);
            Assert.AreEqual(0.0, ToDouble(loop.CurrentShieldHp), 1e-6);
            Assert.AreEqual(ToDouble(initialOreHp), ToDouble(loop.CurrentOreHp), 1e-6);

            int milestoneFloor = -1;
            loop.OnMilestoneBossDefeated += floor => milestoneFloor = floor;

            // Kill the 100th-floor boss -> fires milestone event and advances to Floor 101
            loop.ApplyDamage(initialOreHp, fixedGoldVariance: 1.0, fixedSkipRoll: 0.99);

            Assert.AreEqual(100, milestoneFloor);
            Assert.AreEqual(101, loop.CurrentFloor);
        }

        [Test]
        public void Blessings_ExtendBossTimer_AndTriggerExtraFloorSkip()
        {
            var wallet = new CurrencyWallet();
            var loop = new MiningLoopState(wallet);

            loop.BossTimerExtensionSeconds = 15.0;
            AdvanceToFloor(loop, 10);

            Assert.AreEqual(45.0, loop.BossTimerRemaining, 1e-6);

            // Kill Floor 10 boss with 100% skip chance and low roll -> advances 2 floors to Floor 12
            loop.ExtraFloorSkipChance = 0.25;
            HyperDouble lethal = loop.CurrentOreHp;
            loop.ApplyDamage(lethal, fixedGoldVariance: 1.0, fixedSkipRoll: 0.10);

            Assert.AreEqual(12, loop.CurrentFloor);
        }
    }
}
