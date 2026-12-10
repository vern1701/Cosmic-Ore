using NUnit.Framework;
using CosmicOre.Numbers;
using CosmicOre.Systems;

namespace CosmicOre.EditModeTests
{
    [TestFixture]
    public class SystemUnlockRegistryTests
    {
        [Test]
        public void AllGates_AreStrictlyAscendingInFloorOrder()
        {
            var registry = new SystemUnlockRegistry();
            Assert.AreEqual(17, registry.AllGates.Count);

            HyperDouble previousFloor = 0;
            for (int i = 0; i < registry.AllGates.Count; i++)
            {
                var gate = registry.AllGates[i];
                Assert.IsTrue(gate.RequiredFloor > previousFloor, $"Gate {gate.DisplayName} is not strictly ascending.");
                previousFloor = gate.RequiredFloor;
            }
        }

        [TestCase(CosmicFeature.MiningCore, 1)]
        [TestCase(CosmicFeature.DailyRewards, 25)]
        [TestCase(CosmicFeature.LuckyWheel, 75)]
        [TestCase(CosmicFeature.Awakening, 100)]
        [TestCase(CosmicFeature.Tasks, 101)]
        [TestCase(CosmicFeature.PassiveSkillTree, 125)]
        [TestCase(CosmicFeature.TradingPost, 150)]
        [TestCase(CosmicFeature.FloatingGoldCrystals, 200)]
        [TestCase(CosmicFeature.CharacterAndEquipment, 201)]
        [TestCase(CosmicFeature.TheSmith, 301)]
        [TestCase(CosmicFeature.WorkersAndRefining, 401)]
        [TestCase(CosmicFeature.TheLibrary, 501)]
        [TestCase(CosmicFeature.Dungeons, 601)]
        [TestCase(CosmicFeature.Pets, 701)]
        [TestCase(CosmicFeature.Golems, 801)]
        [TestCase(CosmicFeature.RelicsAndArtifacts, 901)]
        [TestCase(CosmicFeature.TheAbyss, 1001)]
        public void IsUnlocked_EnforcesExactBoundaryForEveryFeature(CosmicFeature feature, double requiredFloor)
        {
            var registry = new SystemUnlockRegistry();

            if (requiredFloor > 1)
            {
                Assert.IsFalse(registry.IsUnlocked(feature, requiredFloor - 1));
            }

            Assert.IsTrue(registry.IsUnlocked(feature, requiredFloor));
            Assert.IsTrue(registry.IsUnlocked(feature, requiredFloor + 50));
        }

        [Test]
        public void TryGetNextLockedFeature_TracksProgressionFromFloor1Through1001()
        {
            var registry = new SystemUnlockRegistry();

            Assert.IsTrue(registry.TryGetNextLockedFeature(1, out var gate1));
            Assert.AreEqual(CosmicFeature.DailyRewards, gate1.Feature);

            Assert.IsTrue(registry.TryGetNextLockedFeature(100, out var gate100));
            Assert.AreEqual(CosmicFeature.Tasks, gate100.Feature);
            Assert.AreEqual((HyperDouble)101, gate100.RequiredFloor);

            Assert.IsTrue(registry.TryGetNextLockedFeature(901, out var gate901));
            Assert.AreEqual(CosmicFeature.TheAbyss, gate901.Feature);
            Assert.AreEqual((HyperDouble)1001, gate901.RequiredFloor);

            Assert.IsFalse(registry.TryGetNextLockedFeature(1001, out _));
        }
    }
}
