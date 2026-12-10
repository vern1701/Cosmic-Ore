using System;
using CosmicOre.Numbers;
using NUnit.Framework;

namespace CosmicOre.Tests.EditMode
{
    public class CosmicOreSessionTests
    {
        private static double ToDouble(HyperDouble val)
        {
            return val.Sign * val.Mantissa * Math.Pow(10.0, (long)val.Exponent);
        }

        [Test]
        public void InitialState_StartsWithOneClickDamage_AndZeroRosterDamage()
        {
            using (var session = new CosmicOreSession(seed: 42, pickaxeCount: 50))
            {
                Assert.AreEqual(1.0, ToDouble(session.Mining.BaseClickDamage), 1e-6);
                Assert.AreEqual(0.0, ToDouble(session.Pickaxes.GetTotalRosterDamage()), 1e-6);
                Assert.AreEqual(1, session.Mining.CurrentFloor);
            }
        }

        [Test]
        public void FullEarlyGameLoop_MineEarnGold_BuyFirstPickaxe_IncreasesClickDamage()
        {
            using (var session = new CosmicOreSession(seed: 42, pickaxeCount: 50))
            {
                session.Mining.AutoAdvance = false;

                // Break 3 rocks on Floor 1 with fixed 1.0x Gold variance (2 Gold each = 6 Gold, 30 clicks = 30 Taskium)
                for (int i = 0; i < 30; i++)
                {
                    session.Mining.ProcessClick(fixedGoldVariance: 1.0);
                }

                Assert.AreEqual(6.0, ToDouble(session.Wallet.GetBalance(CurrencyType.Gold)), 1e-6);
                Assert.AreEqual(3.0, ToDouble(session.Wallet.GetBalance(CurrencyType.CosmicShards)), 1e-6);
                Assert.AreEqual(30.0, ToDouble(session.Wallet.GetBalance(CurrencyType.Taskium)), 1e-6);

                // Buy Level 1 of Stardust Pick (costs 5 Gold, adds +1 Base Damage)
                bool bought = session.Pickaxes.TryBuy(0, BulkBuyMode.X1);
                Assert.IsTrue(bought);
                Assert.AreEqual(1.0, ToDouble(session.Wallet.GetBalance(CurrencyType.Gold)), 1e-6);
                Assert.AreEqual(1, session.Pickaxes.Pickaxes[0].Level);

                // Click damage automatically syncs to 1 (unarmed) + 1 (Stardust Pick) = 2
                Assert.AreEqual(2.0, ToDouble(session.Mining.BaseClickDamage), 1e-6);
            }
        }

        [Test]
        public void BreakingOres_AutomaticallyAwardsMasteryXpToUnlockedPickaxes_AndUpdatesDamage()
        {
            using (var session = new CosmicOreSession(seed: 42, pickaxeCount: 50))
            {
                session.Wallet.Add(CurrencyType.Gold, (HyperDouble)1000.0);
                Assert.IsTrue(session.Pickaxes.TryBuy(0, BulkBuyMode.X1)); // Unlock Pickaxe 0 (Level 1)
                Assert.AreEqual(0, session.Pickaxes.Pickaxes[1].Level);    // Pickaxe 1 remains locked

                // Boost Mastery XP per break to 50 so 2 ore breaks reach 100 XP (Mastery Level 1)
                session.BaseMasteryXpPerBreak = (HyperDouble)50.0;
                session.Mining.AutoAdvance = false;

                // Break 2 rocks on Floor 1 (10 HP each, 2 damage per click -> 5 clicks per rock = 10 clicks total)
                for (int i = 0; i < 10; i++)
                {
                    session.Mining.ProcessClick(fixedGoldVariance: 1.0);
                }

                // Pickaxe 0 reached Mastery Level 1 (+15% damage -> 1.15 pickaxe damage + 1.0 unarmed = 2.15)
                Assert.AreEqual(1, session.Pickaxes.Pickaxes[0].MasteryLevel);
                Assert.AreEqual(0, session.Pickaxes.Pickaxes[1].MasteryLevel);
                Assert.AreEqual(2.15, ToDouble(session.Mining.BaseClickDamage), 1e-6);
            }
        }

        [Test]
        public void TryAwaken_ResetsGoldAndPickaxeLevels_WhilePreservingMasteryAndShards()
        {
            using (var session = new CosmicOreSession(seed: 42, pickaxeCount: 50))
            {
                session.Wallet.Add(CurrencyType.Gold, (HyperDouble)500.0);
                session.Wallet.Add(CurrencyType.CosmicShards, (HyperDouble)12.0);
                session.Wallet.Add(CurrencyType.Taskium, (HyperDouble)20000.0);

                Assert.IsTrue(session.Pickaxes.TryBuy(0, BulkBuyMode.X10));
                session.Pickaxes.AwardOreBreakMasteryXp((HyperDouble)100.0); // Mastery Level 1 on Pickaxe 0

                // Awaken for 15,007 Taskium
                bool awakened = session.TryAwaken((HyperDouble)15007.0);
                Assert.IsTrue(awakened);
                Assert.AreEqual(1, session.AwakeningCount);

                // Gold and pickaxe levels reset
                Assert.AreEqual(0.0, ToDouble(session.Wallet.GetBalance(CurrencyType.Gold)), 1e-6);
                Assert.AreEqual(0, session.Pickaxes.Pickaxes[0].Level);
                Assert.AreEqual(1.0, ToDouble(session.Mining.BaseClickDamage), 1e-6);

                // Mastery Level, Cosmic Shards, and remaining Taskium persist
                Assert.AreEqual(1, session.Pickaxes.Pickaxes[0].MasteryLevel);
                Assert.AreEqual(12.0, ToDouble(session.Wallet.GetBalance(CurrencyType.CosmicShards)), 1e-6);
                Assert.AreEqual(4993.0, ToDouble(session.Wallet.GetBalance(CurrencyType.Taskium)), 1e-6);
            }
        }
    }
}
