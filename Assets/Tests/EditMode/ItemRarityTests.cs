using System;
using NUnit.Framework;
using CosmicOre.Numbers;
using CosmicOre.Systems;

namespace CosmicOre.EditModeTests
{
    [TestFixture]
    public class ItemRarityTests
    {
        [Test]
        public void ItemRarity_DefinesExactly753StrictlyIncreasingTiers()
        {
            Assert.AreEqual(753, ItemRarity.TotalTierCount);
            Assert.AreEqual(753, ItemRarity.AllTiers.Count);

            HyperDouble prevMult = 0;
            for (int i = 0; i < ItemRarity.TotalTierCount; i++)
            {
                var def = ItemRarity.GetDefinition(i);
                Assert.AreEqual(i, def.TierIndex);
                Assert.IsFalse(string.IsNullOrWhiteSpace(def.DisplayName));
                Assert.IsTrue(def.HexColor.StartsWith("#"));
                Assert.IsTrue(def.StatMultiplier > prevMult, $"Tier {i} ({def.DisplayName}) multiplier did not increase.");
                prevMult = def.StatMultiplier;
            }
        }

        [Test]
        public void ItemRarity_Unlocks3TiersAtBaseAnd3PerPrestigeLayerUpTo250()
        {
            // Base (Layer 0): 3 tiers (indices 0, 1, 2)
            Assert.AreEqual(3, ItemRarity.GetUnlockedTierCount(0));
            Assert.AreEqual(2, ItemRarity.GetMaxUnlockedTierIndex(0));
            Assert.IsTrue(ItemRarity.IsTierUnlocked(2, 0));
            Assert.IsFalse(ItemRarity.IsTierUnlocked(3, 0));

            // Layer 1: 6 tiers (indices 0..5)
            Assert.AreEqual(6, ItemRarity.GetUnlockedTierCount(1));
            Assert.AreEqual(5, ItemRarity.GetMaxUnlockedTierIndex(1));
            Assert.IsTrue(ItemRarity.IsTierUnlocked(5, 1));
            Assert.IsFalse(ItemRarity.IsTierUnlocked(6, 1));

            // Layer 50: 153 tiers (indices 0..152)
            Assert.AreEqual(153, ItemRarity.GetUnlockedTierCount(50));
            Assert.AreEqual(152, ItemRarity.GetMaxUnlockedTierIndex(50));

            // Layer 250: all 753 tiers (indices 0..752)
            Assert.AreEqual(753, ItemRarity.GetUnlockedTierCount(250));
            Assert.AreEqual(752, ItemRarity.GetMaxUnlockedTierIndex(250));
            Assert.IsTrue(ItemRarity.IsTierUnlocked(752, 250));

            // Clamps safely above 250
            Assert.AreEqual(753, ItemRarity.GetUnlockedTierCount(999));
        }

        [Test]
        public void ItemRarity_RollRarityNeverExceedsPrestigeLayerCap()
        {
            var rng = new Random(12345);

            for (int layer = 0; layer <= 250; layer += 25)
            {
                int maxAllowed = ItemRarity.GetMaxUnlockedTierIndex(layer);
                for (int roll = 0; roll < 100; roll++)
                {
                    int result = ItemRarity.RollRarityTier(rng, layer, luckMultiplier: 10.0);
                    Assert.GreaterOrEqual(result, 0);
                    Assert.LessOrEqual(result, maxAllowed);
                }
            }
        }

        [Test]
        public void ItemRarity_RollRarityIsDeterministicWithSameSeed()
        {
            var rngA = new Random(777);
            var rngB = new Random(777);

            for (int i = 0; i < 50; i++)
            {
                int a = ItemRarity.RollRarityTier(rngA, highestUnlockedPrestigeLayer: 180, luckMultiplier: 2.0);
                int b = ItemRarity.RollRarityTier(rngB, highestUnlockedPrestigeLayer: 180, luckMultiplier: 2.0);
                Assert.AreEqual(a, b);
            }
        }
    }
}
