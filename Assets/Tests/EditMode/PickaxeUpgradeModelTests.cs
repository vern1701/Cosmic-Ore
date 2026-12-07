using System;
using NUnit.Framework;
using CosmicOre.Numbers;

namespace CosmicOre.Tests.EditMode
{
    public class PickaxeUpgradeModelTests
    {
        private static double ToDouble(HyperDouble val)
        {
            return val.Sign * val.Mantissa * Math.Pow(10.0, (long)val.Exponent);
        }

        [Test]
        public void InitializesOneThousandPickaxes_WithOriginalCosmicOreUnlockFloors()
        {
            var wallet = new CurrencyWallet();
            var model = new PickaxeUpgradeModel(wallet);

            Assert.AreEqual(1000, model.Count);
            Assert.AreEqual("Stardust Pick", model.Pickaxes[0].Name);

            int[] expectedFirstTenFloors = { 1, 17, 39, 64, 93, 125, 159, 196, 236, 277 };
            for (int i = 0; i < expectedFirstTenFloors.Length; i++)
            {
                Assert.AreEqual(expectedFirstTenFloors[i], model.Pickaxes[i].RequiredUnlockFloor, $"Mismatch at pickaxe index {i}");
            }
        }

        [Test]
        public void PassFloorGating_BlocksLockedPickaxes_UntilRequiredFloorIsPassed()
        {
            var wallet = new CurrencyWallet();
            wallet.Add(CurrencyType.Gold, (HyperDouble)1000000.0);
            var model = new PickaxeUpgradeModel(wallet);

            Assert.IsTrue(model.IsPickaxeAvailableToBuy(0));
            Assert.IsFalse(model.IsPickaxeAvailableToBuy(1));
            Assert.IsFalse(model.TryBuy(1, BulkBuyMode.X1));

            model.SetHighestPassedFloor(16);
            Assert.IsFalse(model.IsPickaxeAvailableToBuy(1));

            model.SetHighestPassedFloor(17);
            Assert.IsTrue(model.IsPickaxeAvailableToBuy(1));
            Assert.IsTrue(model.TryBuy(1, BulkBuyMode.X1));
            Assert.AreEqual(1, model.Pickaxes[1].Level);
        }

        [Test]
        public void Milestones_ApplyCompoundingFiveXMultiplier_EveryHundredLevels()
        {
            var wallet = new CurrencyWallet();
            wallet.Add(CurrencyType.Gold, HyperDouble.Pow10(50));
            var model = new PickaxeUpgradeModel(wallet);

            Assert.AreEqual(9.0, ToDouble(model.CalculatePickaxeDamageAtLevel(0, 9)), 1e-6);
            Assert.AreEqual(20.0, ToDouble(model.CalculatePickaxeDamageAtLevel(0, 10)), 1e-6);
            Assert.AreEqual(48.0, ToDouble(model.CalculatePickaxeDamageAtLevel(0, 24)), 1e-6);
            Assert.AreEqual(125.0, ToDouble(model.CalculatePickaxeDamageAtLevel(0, 25)), 1e-6);
            Assert.AreEqual(4995.0, ToDouble(model.CalculatePickaxeDamageAtLevel(0, 999)), 1e-5);
            Assert.AreEqual(15000.0, ToDouble(model.CalculatePickaxeDamageAtLevel(0, 1000)), 1e-5);

            Assert.IsTrue(model.TryBuy(0, BulkBuyMode.X100));
            Assert.AreEqual(100, model.Pickaxes[0].Level);
            Assert.AreEqual(500.0, ToDouble(model.GetPickaxeDamage(0)), 1e-6);

            Assert.IsTrue(model.TryBuy(0, BulkBuyMode.X100));
            Assert.AreEqual(200, model.Pickaxes[0].Level);
            Assert.AreEqual(1000.0, ToDouble(model.GetPickaxeDamage(0)), 1e-5);

            for (int i = 0; i < 8; i++)
            {
                Assert.IsTrue(model.TryBuy(0, BulkBuyMode.X100));
            }
            Assert.AreEqual(1000, model.Pickaxes[0].Level);
            Assert.AreEqual(15000.0, ToDouble(model.GetPickaxeDamage(0)), 1e-5);
        }

        [Test]
        public void BulkBuy_MaxAndNextMilestone_WorkAccurately()
        {
            var wallet = new CurrencyWallet();
            wallet.Add(CurrencyType.Gold, (HyperDouble)100.0);
            var model = new PickaxeUpgradeModel(wallet);

            Assert.IsTrue(model.TryBuy(0, BulkBuyMode.Max));
            Assert.Greater(model.Pickaxes[0].Level, 1);

            wallet.Add(CurrencyType.Gold, HyperDouble.Pow10(20));
            long needed = model.GetLevelsToNextMilestone(0);
            Assert.IsTrue(model.TryBuy(0, BulkBuyMode.NextMilestone));
            Assert.AreEqual(100, model.Pickaxes[0].Level);
            Assert.Greater(needed, 0);
        }

        [Test]
        public void MasteryXp_AppliesToUnlockedPickaxesOnly_AndPersistsThroughAwakening()
        {
            var wallet = new CurrencyWallet();
            wallet.Add(CurrencyType.Gold, (HyperDouble)10000.0);
            var model = new PickaxeUpgradeModel(wallet);

            model.SetHighestPassedFloor(17);
            model.TryBuy(0, BulkBuyMode.X1);

            model.AwardOreBreakMasteryXp((HyperDouble)100.0);
            Assert.AreEqual(1, model.Pickaxes[0].MasteryLevel);
            Assert.AreEqual(0, model.Pickaxes[1].MasteryLevel);

            model.ResetAllForAwakening();
            Assert.AreEqual(0, model.Pickaxes[0].Level);
            Assert.AreEqual(0, model.HighestPassedFloor);
            Assert.IsFalse(model.IsPickaxeAvailableToBuy(1));
            Assert.AreEqual(1, model.Pickaxes[0].MasteryLevel);
        }
    }
}
