using System;
using CosmicOre.Crafting;
using CosmicOre.Equipment;
using CosmicOre.Numbers;
using NUnit.Framework;

namespace CosmicOre.Tests.EditMode
{
    [TestFixture]
    public class SmithCraftingTests
    {
        private static EquipmentItem CreateItem(EquipmentSlot slot, int rarityTier = 0, int enhancementLevel = 0)
        {
            return new EquipmentItem(Guid.NewGuid().ToString("N"), "Test item", slot, rarityTier, 1, null, enhancementLevel);
        }

        private static void FundCrafting(CurrencyWallet wallet)
        {
            wallet.SetBalance(CurrencyType.Gold, HyperDouble.Pow10(100));
            wallet.SetBalance(CurrencyType.Elementium, HyperDouble.Pow10(100));
        }

        [Test]
        public void UnlockGate_RequiresFloor301ForSmithOperations()
        {
            var smith = new SmithCraftingModel(300);
            var wallet = new CurrencyWallet();

            Assert.AreEqual(301, SmithCraftingModel.UnlockFloor);
            Assert.IsFalse(smith.IsUnlocked);
            Assert.Throws<InvalidOperationException>(() => smith.SynthesizeDust(CraftingDustTier.CommonDust, 1, wallet));

            smith.SetHighestPassedFloor(301);
            Assert.IsTrue(smith.IsUnlocked);
            smith.AddDust(CraftingDustTier.CommonDust, 1);
            Assert.IsFalse(smith.SynthesizeDust(CraftingDustTier.CommonDust, 1, wallet));
        }

        [TestCase(0, CraftingDustTier.CommonDust)]
        [TestCase(99, CraftingDustTier.CommonDust)]
        [TestCase(100, CraftingDustTier.RefinedDust)]
        [TestCase(299, CraftingDustTier.RefinedDust)]
        [TestCase(300, CraftingDustTier.CosmicDust)]
        [TestCase(549, CraftingDustTier.CosmicDust)]
        [TestCase(550, CraftingDustTier.StarlightDust)]
        [TestCase(752, CraftingDustTier.StarlightDust)]
        public void SalvageDustTier_UsesRarityBands(int rarityTier, CraftingDustTier expectedTier)
        {
            Assert.AreEqual(expectedTier, SmithCraftingModel.GetDustTier(rarityTier));
        }

        [Test]
        public void SalvageItem_GrantsElementiumAndTierScaledDustWithoutSalvagingEquippedGear()
        {
            var smith = new SmithCraftingModel(301);
            var loadout = new EquipmentLoadoutModel();
            var wallet = new CurrencyWallet();
            EquipmentItem inventoryItem = CreateItem(EquipmentSlot.Chest, rarityTier: 120, enhancementLevel: 2);
            EquipmentItem equippedItem = CreateItem(EquipmentSlot.Head, rarityTier: 580);
            loadout.Inventory.Add(inventoryItem);
            loadout.Equip(equippedItem);
            loadout.Inventory.Add(equippedItem);

            Assert.IsTrue(smith.SalvageItem(loadout, wallet, inventoryItem));
            Assert.IsFalse(smith.SalvageItem(loadout, wallet, equippedItem));
            Assert.IsFalse(loadout.Inventory.Contains(inventoryItem));
            CollectionAssert.Contains(loadout.Inventory, equippedItem);
            Assert.AreSame(equippedItem, loadout.EquippedItems[EquipmentSlot.Head]);
            Assert.AreEqual(2L, smith.GetDustCount(CraftingDustTier.RefinedDust));
            AssertHyperDoubleApproximatelyEqual(
                HyperDouble.Create(5.0) * HyperDouble.Create(Math.Pow(1.08, 120)) * HyperDouble.Create(1.5),
                wallet.GetBalance(CurrencyType.Elementium));
        }

        [Test]
        public void SalvageAllBelowRarity_BatchSalvagesOnlyMatchingInventoryItems()
        {
            var smith = new SmithCraftingModel(301);
            var loadout = new EquipmentLoadoutModel();
            var wallet = new CurrencyWallet();
            EquipmentItem common = CreateItem(EquipmentSlot.Head, 20);
            EquipmentItem rare = CreateItem(EquipmentSlot.Chest, 150);
            EquipmentItem tooRare = CreateItem(EquipmentSlot.Feet, 400);
            EquipmentItem equipped = CreateItem(EquipmentSlot.Ring1, 1);
            loadout.Inventory.Add(common);
            loadout.Inventory.Add(rare);
            loadout.Inventory.Add(tooRare);
            loadout.Equip(equipped);
            loadout.Inventory.Add(equipped);

            Assert.AreEqual(2, smith.SalvageAllBelowRarity(loadout, wallet, 200));
            Assert.AreEqual(2, loadout.Inventory.Count);
            CollectionAssert.Contains(loadout.Inventory, tooRare);
            CollectionAssert.Contains(loadout.Inventory, equipped);
            Assert.AreSame(equipped, loadout.EquippedItems[EquipmentSlot.Ring1]);
            Assert.AreEqual(1L, smith.GetDustCount(CraftingDustTier.CommonDust));
            Assert.AreEqual(2L, smith.GetDustCount(CraftingDustTier.RefinedDust));
        }

        [Test]
        public void DustSynthesis_UpgradesTiersInBatchesAndPreservesResourcesOnFailure()
        {
            var smith = new SmithCraftingModel(301);
            var wallet = new CurrencyWallet();
            smith.AddDust(CraftingDustTier.CommonDust, 30);
            wallet.SetBalance(CurrencyType.Gold, 20);

            Assert.IsFalse(smith.SynthesizeDust(CraftingDustTier.CommonDust, 3, wallet));
            Assert.AreEqual(30L, smith.GetDustCount(CraftingDustTier.CommonDust));
            Assert.AreEqual(0L, smith.GetDustCount(CraftingDustTier.RefinedDust));
            wallet.Add(CurrencyType.Gold, 10);
            Assert.IsTrue(smith.SynthesizeDust(CraftingDustTier.CommonDust, 3, wallet));
            Assert.AreEqual(0L, smith.GetDustCount(CraftingDustTier.CommonDust));
            Assert.AreEqual(3L, smith.GetDustCount(CraftingDustTier.RefinedDust));
            Assert.AreEqual(HyperDouble.Zero, wallet.GetBalance(CurrencyType.Gold));
            smith.AddDust(CraftingDustTier.RefinedDust, 7);
            wallet.Add(CurrencyType.Gold, 20);
            Assert.IsTrue(smith.SynthesizeDust(CraftingDustTier.RefinedDust, 1, wallet));
            Assert.AreEqual(0L, smith.GetDustCount(CraftingDustTier.RefinedDust));
            Assert.AreEqual(1L, smith.GetDustCount(CraftingDustTier.CosmicDust));
            Assert.IsFalse(smith.SynthesizeDust(CraftingDustTier.RefinedDust, 1, wallet));
            Assert.AreEqual(0L, smith.GetDustCount(CraftingDustTier.RefinedDust));
            Assert.AreEqual((HyperDouble)10, wallet.GetBalance(CurrencyType.Gold));
            Assert.Throws<ArgumentOutOfRangeException>(() => smith.SynthesizeDust(CraftingDustTier.StarlightDust, 1, wallet));
        }

        [Test]
        public void BlueprintCrafting_UsesPrestigeMinimumAndCapsRarityAtTier752()
        {
            var smith = new SmithCraftingModel(301);
            var loadout = new EquipmentLoadoutModel();
            var wallet = new CurrencyWallet();
            FundCrafting(wallet);
            smith.AddDust(CraftingDustTier.CosmicDust, 300);

            for (int prestigeLayer = 0; prestigeLayer <= 250; prestigeLayer++)
            {
                EquipmentItem crafted = smith.CraftFromBlueprint(
                    loadout, wallet, EquipmentSlot.Amulet, CraftingDustTier.CosmicDust,
                    prestigeLayer, "solar_miner", seed: prestigeLayer);
                Assert.IsNotNull(crafted, "Craft failed at prestige layer " + prestigeLayer);
                Assert.GreaterOrEqual(crafted.RarityTier, Math.Min(752, prestigeLayer * 3));
                Assert.LessOrEqual(crafted.RarityTier, 752);
                Assert.AreEqual("solar_miner", crafted.SetId);
                Assert.IsTrue(loadout.Inventory.Contains(crafted));
            }

            EquipmentItem exactMinimum = smith.CraftFromBlueprint(
                loadout, wallet, EquipmentSlot.Head, CraftingDustTier.CosmicDust,
                250, includeRarityVariance: false);
            Assert.AreEqual(750, exactMinimum.RarityTier);
            Assert.AreEqual(752, SmithCraftingModel.MaximumRarityTier);
        }

        [Test]
        public void BlueprintCrafting_WhenInsufficientMaterialsDoesNotSpendResources()
        {
            var smith = new SmithCraftingModel(301);
            var loadout = new EquipmentLoadoutModel();
            var wallet = new CurrencyWallet();
            smith.AddDust(CraftingDustTier.CommonDust, 1);
            wallet.SetBalance(CurrencyType.Gold, 1);
            wallet.SetBalance(CurrencyType.Elementium, 1);

            Assert.IsNull(smith.CraftFromBlueprint(loadout, wallet, EquipmentSlot.Head, CraftingDustTier.CommonDust, 0));
            Assert.AreEqual(1L, smith.GetDustCount(CraftingDustTier.CommonDust));
            Assert.AreEqual((HyperDouble)1, wallet.GetBalance(CurrencyType.Gold));
            Assert.AreEqual((HyperDouble)1, wallet.GetBalance(CurrencyType.Elementium));
            Assert.AreEqual(0, loadout.Inventory.Count);
        }

        [Test]
        public void ReforgeItem_ConsumesElementiumAndDustAndInvalidatesEquippedStatCache()
        {
            var smith = new SmithCraftingModel(301);
            var loadout = new EquipmentLoadoutModel();
            var wallet = new CurrencyWallet();
            FundCrafting(wallet);
            EquipmentItem item = CreateItem(EquipmentSlot.Head, rarityTier: 10);
            loadout.Equip(item);
            smith.AddDust(CraftingDustTier.RefinedDust, 2);
            HyperDouble powerBefore = loadout.GetTotalEquipmentPower();
            HyperDouble elementiumBefore = wallet.GetBalance(CurrencyType.Elementium);
            HyperDouble cost = HyperDouble.Create(10.0) * HyperDouble.Create(Math.Pow(1.05, item.RarityTier));

            Assert.IsTrue(smith.ReforgeItem(loadout, wallet, item, CraftingDustTier.RefinedDust, rerollStat: false, seed: 7));

            Assert.IsNotNull(item.Runes[0]);
            Assert.Greater(item.Runes[0].Value, 0.0);
            Assert.AreEqual(1L, smith.GetDustCount(CraftingDustTier.RefinedDust));
            Assert.AreEqual(elementiumBefore - cost, wallet.GetBalance(CurrencyType.Elementium));
            Assert.AreEqual(powerBefore, loadout.GetTotalEquipmentPower());
            Assert.AreEqual(item.Runes[0].Value, loadout.GetTotalStatBonus(item.Runes[0].StatType), 1e-12);
        }

        private static void AssertHyperDoubleApproximatelyEqual(HyperDouble expected, HyperDouble actual)
        {
            Assert.AreEqual(expected.Exponent, actual.Exponent, "HyperDouble exponents differ.");
            Assert.AreEqual(expected.Mantissa, actual.Mantissa, 1e-9, "HyperDouble mantissas differ.");
        }

        [Test]
        public void ReforgeItem_UpgradesAnExistingRuneInPlace()
        {
            var smith = new SmithCraftingModel(301);
            var loadout = new EquipmentLoadoutModel();
            var wallet = new CurrencyWallet();
            FundCrafting(wallet);
            EquipmentItem item = CreateItem(EquipmentSlot.Chest, rarityTier: 100);
            loadout.Equip(item);
            loadout.SocketRune(item, 0, new SocketedRune(RuneStatType.CritDamage, 0.2));
            smith.AddDust(CraftingDustTier.CommonDust, 1);

            Assert.IsTrue(smith.ReforgeItem(loadout, wallet, item, CraftingDustTier.CommonDust, rerollStat: false, seed: 11));

            Assert.AreEqual(RuneStatType.CritDamage, item.Runes[0].StatType);
            Assert.Greater(item.Runes[0].Value, 0.2);
            Assert.IsNull(item.Runes[1]);
            Assert.AreEqual(item.Runes[0].Value, loadout.GetTotalStatBonus(RuneStatType.CritDamage), 1e-12);
        }

        [Test]
        public void ReforgeItem_InsufficientResourcesLeavesRuneAndBalancesUnchanged()
        {
            var smith = new SmithCraftingModel(301);
            var loadout = new EquipmentLoadoutModel();
            var wallet = new CurrencyWallet();
            EquipmentItem item = CreateItem(EquipmentSlot.Chest);
            loadout.Inventory.Add(item);
            smith.AddDust(CraftingDustTier.CommonDust, 1);
            item.Runes[0] = new SocketedRune(RuneStatType.CritChance, 0.1);

            Assert.IsFalse(smith.ReforgeItem(loadout, wallet, item, CraftingDustTier.CommonDust));
            Assert.AreEqual(RuneStatType.CritChance, item.Runes[0].StatType);
            Assert.AreEqual(0.1, item.Runes[0].Value, 1e-12);
            Assert.AreEqual(1L, smith.GetDustCount(CraftingDustTier.CommonDust));
        }
    }
}
