using System;
using System.Collections.Generic;
using NUnit.Framework;
using CosmicOre.Equipment;
using CosmicOre.Numbers;

namespace CosmicOre.Tests.EditMode
{
    public class EquipmentLoadoutTests
    {
        private static EquipmentItem CreateItem(
            EquipmentSlot slot,
            int rarityTier = 0,
            string setId = null,
            int itemLevel = 1)
        {
            return new EquipmentItem(Guid.NewGuid().ToString(), "Test " + slot, slot, rarityTier, itemLevel, setId);
        }

        [TestCase(EquipmentSlot.Head)]
        [TestCase(EquipmentSlot.Chest)]
        [TestCase(EquipmentSlot.Hands)]
        [TestCase(EquipmentSlot.Legs)]
        [TestCase(EquipmentSlot.Feet)]
        [TestCase(EquipmentSlot.Ring1)]
        [TestCase(EquipmentSlot.Ring2)]
        [TestCase(EquipmentSlot.Amulet)]
        public void Equip_HandlesEverySlot(EquipmentSlot slot)
        {
            var model = new EquipmentLoadoutModel();
            EquipmentItem item = CreateItem(slot);

            model.Equip(item);

            Assert.AreSame(item, model.EquippedItems[slot]);
            Assert.IsFalse(model.Inventory.Contains(item));
        }

        [Test]
        public void UnlockGate_BlocksEquipmentUntilFloor201()
        {
            var model = new EquipmentLoadoutModel(200);
            EquipmentItem item = CreateItem(EquipmentSlot.Head);

            Assert.AreEqual(201, EquipmentLoadoutModel.UnlockFloor);
            Assert.IsFalse(model.IsUnlocked);
            Assert.Throws<InvalidOperationException>(() => model.Equip(item));

            model.SetHighestPassedFloor(201);
            Assert.IsTrue(model.IsUnlocked);
            model.Equip(item);
        }

        [Test]
        public void Equip_RejectsNullAndSwapMovesPreviousItemToInventory()
        {
            var model = new EquipmentLoadoutModel();
            EquipmentItem first = CreateItem(EquipmentSlot.Head);
            EquipmentItem second = CreateItem(EquipmentSlot.Head);

            Assert.Throws<ArgumentNullException>(() => model.Equip(null));
            model.Equip(first);
            model.Equip(second);

            Assert.AreSame(second, model.EquippedItems[EquipmentSlot.Head]);
            CollectionAssert.Contains(model.Inventory, first);
            CollectionAssert.DoesNotContain(model.Inventory, second);
        }

        [Test]
        public void Unequip_MovesItemToInventoryAndRejectsInvalidSlot()
        {
            var model = new EquipmentLoadoutModel();
            EquipmentItem item = CreateItem(EquipmentSlot.Feet);
            model.Equip(item);

            Assert.IsTrue(model.Unequip(EquipmentSlot.Feet));
            Assert.IsNull(model.EquippedItems[EquipmentSlot.Feet]);
            CollectionAssert.Contains(model.Inventory, item);
            Assert.IsFalse(model.Unequip(EquipmentSlot.Feet));
            Assert.Throws<ArgumentOutOfRangeException>(() => model.Unequip((EquipmentSlot)99));
        }

        [Test]
        public void ItemPower_UsesItemLevelRarityAndEnhancementAcrossAll753Tiers()
        {
            EquipmentItem baseItem = CreateItem(EquipmentSlot.Head);
            EquipmentItem nextLevel = CreateItem(EquipmentSlot.Head, itemLevel: 2);
            EquipmentItem nextTier = CreateItem(EquipmentSlot.Head, rarityTier: 1);
            EquipmentItem maximumTier = CreateItem(EquipmentSlot.Head, rarityTier: 752);

            AssertHyperDoubleApproximatelyEqual((HyperDouble)10.0, baseItem.GetBasePower());
            AssertHyperDoubleApproximatelyEqual((HyperDouble)11.2, nextLevel.GetBasePower());
            AssertHyperDoubleApproximatelyEqual((HyperDouble)11.8, nextTier.GetBasePower());
            Assert.IsTrue(maximumTier.GetBasePower() > nextTier.GetBasePower());
            Assert.AreEqual(753, EquipmentItem.MaximumRarityTier + 1);
            Assert.Throws<ArgumentOutOfRangeException>(() => CreateItem(EquipmentSlot.Head, rarityTier: 753));
            Assert.Throws<ArgumentOutOfRangeException>(() => CreateItem(EquipmentSlot.Head, rarityTier: -1));
            AssertHyperDoubleApproximatelyEqual(baseItem.GetBasePower() * (HyperDouble)1.10, new EquipmentItem("enhanced", "Enhanced", EquipmentSlot.Head, 0, 1, null, 1).GetEffectivePower());
        }

        [Test]
        public void EnhanceItem_DeductsScalingGoldAndElementiumThroughPlusTwentyAndBeyond()
        {
            var model = new EquipmentLoadoutModel();
            var wallet = new CurrencyWallet();
            EquipmentItem item = CreateItem(EquipmentSlot.Chest, rarityTier: 3);
            EquipmentItem commonItem = CreateItem(EquipmentSlot.Chest);
            Assert.IsTrue(model.GetEnhancementGoldCost(item) > model.GetEnhancementGoldCost(commonItem));
            Assert.IsTrue(model.GetEnhancementElementiumCost(item) > model.GetEnhancementElementiumCost(commonItem));
            wallet.SetBalance(CurrencyType.Gold, HyperDouble.Pow10(50));
            wallet.SetBalance(CurrencyType.Elementium, HyperDouble.Pow10(50));

            for (int enhancement = 0; enhancement < 22; enhancement++)
            {
                HyperDouble goldCost = model.GetEnhancementGoldCost(item);
                HyperDouble elementiumCost = model.GetEnhancementElementiumCost(item);
                HyperDouble goldBefore = wallet.GetBalance(CurrencyType.Gold);
                HyperDouble elementiumBefore = wallet.GetBalance(CurrencyType.Elementium);

                Assert.IsTrue(model.EnhanceItem(item, wallet), "Enhancement failed at +" + (enhancement + 1));
                Assert.AreEqual(enhancement + 1, item.EnhancementLevel);
                AssertHyperDoubleApproximatelyEqual(goldBefore - goldCost, wallet.GetBalance(CurrencyType.Gold));
                AssertHyperDoubleApproximatelyEqual(elementiumBefore - elementiumCost, wallet.GetBalance(CurrencyType.Elementium));
                AssertHyperDoubleApproximatelyEqual(item.GetBasePower() * Pow(1.10, item.EnhancementLevel), item.GetEffectivePower());
            }
        }

        [Test]
        public void EnhanceItem_WhenBrokeDoesNotSpendOrIncreaseEnhancement()
        {
            var model = new EquipmentLoadoutModel();
            var wallet = new CurrencyWallet();
            EquipmentItem item = CreateItem(EquipmentSlot.Hands);
            wallet.SetBalance(CurrencyType.Gold, (HyperDouble)1000.0);
            wallet.SetBalance(CurrencyType.Elementium, HyperDouble.Zero);

            Assert.IsFalse(model.EnhanceItem(item, wallet));
            Assert.AreEqual(0, item.EnhancementLevel);
            AssertHyperDoubleApproximatelyEqual((HyperDouble)1000.0, wallet.GetBalance(CurrencyType.Gold));
        }

        [TestCase(0, 1)]
        [TestCase(99, 1)]
        [TestCase(100, 2)]
        [TestCase(399, 2)]
        [TestCase(400, 3)]
        [TestCase(752, 3)]
        public void RuneCapacity_FollowsRarityTierBands(int rarityTier, int expectedSockets)
        {
            EquipmentItem item = CreateItem(EquipmentSlot.Ring1, rarityTier);
            Assert.AreEqual(expectedSockets, item.MaxRuneSockets);
            Assert.AreEqual(expectedSockets, item.Runes.Count);
        }

        [Test]
        public void RuneSockets_ValidateBoundsAndApplyAndRemoveStatBonuses()
        {
            var model = new EquipmentLoadoutModel();
            EquipmentItem item = CreateItem(EquipmentSlot.Amulet, rarityTier: 400);
            model.Equip(item);
            SocketedRune rune = new SocketedRune(RuneStatType.CritChance, 0.15);

            Assert.Throws<ArgumentOutOfRangeException>(() => model.SocketRune(item, -1, rune));
            Assert.Throws<ArgumentOutOfRangeException>(() => model.SocketRune(item, 3, rune));
            Assert.Throws<ArgumentOutOfRangeException>(() => model.RemoveRune(item, 3));

            model.SocketRune(item, 2, rune);
            Assert.IsTrue(item.GetRuneSocket(2).IsOccupied);
            Assert.AreEqual(0.15, model.GetTotalStatBonus(RuneStatType.CritChance), 1e-12);
            Assert.IsTrue(model.RemoveRune(item, 2));
            Assert.IsFalse(item.GetRuneSocket(2).IsOccupied);
            Assert.AreEqual(0.0, model.GetTotalStatBonus(RuneStatType.CritChance), 1e-12);
            Assert.IsFalse(model.RemoveRune(item, 2));
        }

        [Test]
        public void SetBonuses_UnlockEveryTwoFourSixAndEightPieceThresholdAndDeactivateOnUnequip()
        {
            var model = new EquipmentLoadoutModel();
            model.RegisterSetDefinition(new EquipmentSetDefinition("void_forged",
                new EquipmentSetBonus(2, new[] { new RuneStatBonus(RuneStatType.DamagePercent, 2.0) }),
                new EquipmentSetBonus(4, new[] { new RuneStatBonus(RuneStatType.DamagePercent, 4.0) }),
                new EquipmentSetBonus(6, new[] { new RuneStatBonus(RuneStatType.DamagePercent, 6.0) }),
                new EquipmentSetBonus(8, new[] { new RuneStatBonus(RuneStatType.DamagePercent, 8.0) })));

            EquipmentSlot[] slots = (EquipmentSlot[])Enum.GetValues(typeof(EquipmentSlot));
            for (int pieceCount = 1; pieceCount <= slots.Length; pieceCount++)
            {
                model.Equip(CreateItem(slots[pieceCount - 1], setId: "void_forged"));
                int expectedBonusCount = pieceCount < 2 ? 0 : (pieceCount / 2);
                Assert.AreEqual(expectedBonusCount, model.GetActiveSetBonuses().Count, "Piece count " + pieceCount);
                double expectedStat = 0.0;
                for (int threshold = 2; threshold <= pieceCount; threshold += 2)
                    expectedStat += threshold;
                Assert.AreEqual(expectedStat, model.GetTotalStatBonus(RuneStatType.DamagePercent), 1e-12);
                Assert.AreEqual(pieceCount, model.GetEquippedSetPieceCounts()["void_forged"]);
            }

            Assert.IsTrue(model.Unequip(EquipmentSlot.Amulet));
            Assert.AreEqual(3, model.GetActiveSetBonuses().Count);
            Assert.AreEqual(12.0, model.GetTotalStatBonus(RuneStatType.DamagePercent), 1e-12);
            Assert.AreEqual(7, model.GetEquippedSetPieceCounts()["void_forged"]);
        }

        [Test]
        public void SetBonusPowerMultiplier_IsAppliedToAggregateEquipmentPower()
        {
            var model = new EquipmentLoadoutModel();
            model.RegisterSetDefinition(new EquipmentSetDefinition("solar_miner",
                new EquipmentSetBonus(2, null, (HyperDouble)2.0)));
            EquipmentItem head = CreateItem(EquipmentSlot.Head, setId: "solar_miner");
            EquipmentItem chest = CreateItem(EquipmentSlot.Chest, setId: "solar_miner");
            model.Equip(head);
            model.Equip(chest);

            AssertHyperDoubleApproximatelyEqual((head.GetEffectivePower() + chest.GetEffectivePower()) * (HyperDouble)2.0, model.GetTotalEquipmentPower());
        }

        [Test]
        public void CachedTotals_InvalidateAfterEquipEnhancementRuneSetRegistrationAndUnequip()
        {
            var model = new EquipmentLoadoutModel();
            var wallet = new CurrencyWallet();
            wallet.SetBalance(CurrencyType.Gold, HyperDouble.Pow10(10));
            wallet.SetBalance(CurrencyType.Elementium, HyperDouble.Pow10(10));
            EquipmentItem item = CreateItem(EquipmentSlot.Head, setId: "cache_set");

            AssertHyperDoubleApproximatelyEqual(HyperDouble.Zero, model.GetTotalEquipmentPower());
            model.Equip(item);
            HyperDouble basePower = model.GetTotalEquipmentPower();
            AssertHyperDoubleApproximatelyEqual(item.GetEffectivePower(), basePower);

            model.SocketRune(item, 0, new SocketedRune(RuneStatType.GoldMultiplier, 0.25));
            Assert.AreEqual(0.25, model.GetTotalStatBonus(RuneStatType.GoldMultiplier), 1e-12);

            model.RegisterSetDefinition(new EquipmentSetDefinition("cache_set",
                new EquipmentSetBonus(2, new[] { new RuneStatBonus(RuneStatType.GoldMultiplier, 0.5) })));
            EquipmentItem second = CreateItem(EquipmentSlot.Chest, setId: "cache_set");
            model.Equip(second);
            Assert.AreEqual(0.75, model.GetTotalStatBonus(RuneStatType.GoldMultiplier), 1e-12);

            Assert.IsTrue(model.EnhanceItem(item, wallet));
            Assert.IsTrue(model.GetTotalEquipmentPower() > basePower);
            Assert.IsTrue(model.Unequip(EquipmentSlot.Chest));
            Assert.AreEqual(0.25, model.GetTotalStatBonus(RuneStatType.GoldMultiplier), 1e-12);
        }

        private static void AssertHyperDoubleApproximatelyEqual(HyperDouble expected, HyperDouble actual)
        {
            Assert.AreEqual(expected.Exponent, actual.Exponent, "HyperDouble exponents differ.");
            Assert.AreEqual(expected.Mantissa, actual.Mantissa, 1e-9, "HyperDouble mantissas differ.");
        }

        private static HyperDouble Pow(double value, int exponent)
        {
            HyperDouble result = HyperDouble.One;
            HyperDouble factor = (HyperDouble)value;
            while (exponent > 0)
            {
                if ((exponent & 1) != 0)
                    result *= factor;
                exponent >>= 1;
                if (exponent > 0)
                    factor *= factor;
            }
            return result;
        }
    }
}
