using System;
using CosmicOre.Numbers;
using NUnit.Framework;

namespace CosmicOre.Tests.EditMode
{
    public class Phase3BPickaxePerksAndCritTests
    {
        private static double ToDouble(HyperDouble value)
        {
            if (value.IsZero) return 0.0;
            return value.Sign * value.Mantissa * Math.Pow(10.0, (long)value.Exponent);
        }

        [Test]
        public void PickaxeZeroFeedsClickDamage_AndPickaxeOneFeedsPassiveDps()
        {
            using (var session = new CosmicOreSession(seed: 42, pickaxeCount: 2))
            {
                session.Wallet.Add(CurrencyType.Gold, HyperDouble.Pow10(100));
                session.Pickaxes.SetHighestPassedFloor(17);
                Assert.IsTrue(session.Pickaxes.TryBuy(0, BulkBuyMode.X1));
                Assert.IsTrue(session.Pickaxes.TryBuy(1, BulkBuyMode.X1));
                session.SyncStatsFromPickaxes();

                Assert.AreEqual(PickaxeRole.ClickDamage, session.Pickaxes.Pickaxes[0].Role);
                Assert.AreEqual(PickaxeRole.PassiveDps, session.Pickaxes.Pickaxes[1].Role);
                Assert.AreEqual(ToDouble(session.Pickaxes.GetPickaxeDamage(0)) + 1.0, ToDouble(session.Mining.BaseClickDamage), 1e-6);
                Assert.AreEqual(ToDouble(session.Pickaxes.GetPickaxeDamage(1)), ToDouble(session.Mining.BaseDps), 1e-6);
            }
        }

        [Test]
        public void PerksUnlockAtTheirConfiguredLevels()
        {
            var wallet = new CurrencyWallet();
            wallet.Add(CurrencyType.Gold, HyperDouble.Pow10(100));
            var model = new PickaxeUpgradeModel(wallet, 1);
            int[] levels = { 10, 25, 100, 250, 500, 1000 };
            PickaxePerkType[] expectedTypes =
            {
                PickaxePerkType.SelfDamageMultiplier,
                PickaxePerkType.SelfDamageMultiplier,
                PickaxePerkType.GlobalClickMultiplier,
                PickaxePerkType.GoldDropMultiplier,
                PickaxePerkType.CritChanceBonus,
                PickaxePerkType.SelfDamageMultiplier
            };
            double[] expectedValues = { 2.0, 2.5, 0.25, 0.20, 0.005, 3.0 };
            string[] expectedLabels =
            {
                "2x Self DMG",
                "2.5x Self DMG",
                "+25% Global Click",
                "+20% Gold Drop",
                "+0.5% Crit Chance",
                "3x Self DMG"
            };
            long previousLevel = 0;

            for (int i = 0; i < levels.Length; i++)
            {
                Assert.IsTrue(model.TryBuy(0, (BulkBuyMode)(levels[i] - previousLevel - 1)));
                Assert.AreEqual(i, model.Pickaxes[0].GetUnlockedPerkCount());
                Assert.IsTrue(model.Pickaxes[0].TryGetNextLockedPerk(out PickaxePerkDefinition perk));
                Assert.AreEqual(levels[i], perk.RequiredLevel);
                Assert.IsTrue(model.TryBuy(0, BulkBuyMode.X1));
                Assert.AreEqual(i + 1, model.Pickaxes[0].GetUnlockedPerkCount());
                Assert.AreEqual(expectedTypes[i], perk.Type);
                Assert.AreEqual(expectedValues[i], perk.Value, 1e-12);
                Assert.AreEqual(expectedLabels[i], perk.Label);
                previousLevel = levels[i];
            }

            Assert.IsFalse(model.Pickaxes[0].TryGetNextLockedPerk(out _));
            Assert.AreEqual(6, model.Pickaxes[0].GetUnlockedPerkCount());
            Assert.AreEqual(20.0, ToDouble(model.CalculatePickaxeDamageAtLevel(0, 10)), 1e-6);
            Assert.AreEqual(125.0, ToDouble(model.CalculatePickaxeDamageAtLevel(0, 25)), 1e-6);
        }

        [Test]
        public void DpsToClickPerkAddsItsRatioOfEffectiveDpsToClickDamage()
        {
            using (var session = new CosmicOreSession(seed: 42, pickaxeCount: 2))
            {
                session.Wallet.Add(CurrencyType.Gold, HyperDouble.Pow10(100));
                session.Pickaxes.SetHighestPassedFloor(17);
                Assert.IsTrue(session.Pickaxes.TryBuy(1, (BulkBuyMode)250));
                session.SyncStatsFromPickaxes();

                double expected = ToDouble(session.Mining.BaseClickDamage) + (ToDouble(session.Mining.EffectiveDps) * 0.0025);
                Assert.AreEqual(0.0025, session.Mining.DpsToClickDamageRatio, 1e-12);
                Assert.AreEqual(expected, ToDouble(session.Mining.EffectiveClickDamage), 1e-6);
            }
        }

        [Test]
        public void CriticalClicksDealFiveTimesDamage_AndCritChanceIsCappedAtOne()
        {
            var mining = new MiningLoopState(new CurrencyWallet());
            HyperDouble clickDamage = HyperDouble.Zero;
            bool wasCritical = false;
            mining.OnClickProcessed += (damage, isCrit) =>
            {
                clickDamage = damage;
                wasCritical = isCrit;
            };

            mining.ProcessClick(fixedGoldVariance: 1.0, fixedCritRoll: 0.01);
            Assert.IsTrue(wasCritical);
            Assert.AreEqual(5.0, ToDouble(clickDamage), 1e-6);
            Assert.AreEqual(5.0, ToDouble(mining.CurrentOreMaxHp - mining.CurrentOreHp), 1e-6);

            mining.BonusCritChance = 2.0;
            Assert.AreEqual(1.0, mining.EffectiveCritChance, 1e-12);
            mining.ProcessClick(fixedGoldVariance: 1.0, fixedCritRoll: 0.99);
            Assert.IsTrue(wasCritical);
            Assert.AreEqual(5.0, ToDouble(clickDamage), 1e-6);
        }
    }
}
