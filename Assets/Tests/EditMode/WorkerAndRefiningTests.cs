using CosmicOre.Automation;
using CosmicOre.Crafting;
using CosmicOre.Numbers;
using NUnit.Framework;

namespace CosmicOre.Tests.EditMode
{
    [TestFixture]
    public class WorkerAndRefiningTests
    {
        [Test]
        public void UnlockGate_RequiresFloor401()
        {
            var model = new WorkerAndRefiningModel(400);
            var wallet = new CurrencyWallet();

            Assert.AreEqual(401, WorkerAndRefiningModel.UnlockFloor);
            Assert.IsFalse(model.IsUnlocked);
            Assert.IsFalse(model.HireWorker(wallet));
            Assert.AreEqual(0, model.TotalWorkersOwned);

            model.SetHighestPassedFloor(401);
            Assert.IsTrue(model.IsUnlocked);
        }

        [Test]
        public void HiringAndUpgrading_UseExponentialCostsAndTrackCounts()
        {
            var model = new WorkerAndRefiningModel(401);
            var wallet = new CurrencyWallet();
            wallet.Add(CurrencyType.Gold, (HyperDouble)2350.0);
            wallet.Add(CurrencyType.CosmicShards, (HyperDouble)125.0);

            Assert.AreEqual((HyperDouble)1000.0, model.GetWorkerHireCost());
            Assert.IsTrue(model.HireWorker(wallet));
            Assert.AreEqual(1, model.TotalWorkersOwned);
            Assert.AreEqual((HyperDouble)1350.0, wallet.GetBalance(CurrencyType.Gold));
            Assert.AreEqual((HyperDouble)1350.0, model.GetWorkerHireCost());
            Assert.IsTrue(model.HireWorker(wallet));
            Assert.AreEqual(2, model.TotalWorkersOwned);
            Assert.IsFalse(model.HireWorker(wallet));

            Assert.AreEqual((HyperDouble)50.0, model.GetWorkerUpgradeCost());
            Assert.IsTrue(model.UpgradeWorkers(wallet));
            Assert.AreEqual(2, model.WorkerLevel);
            Assert.AreEqual((HyperDouble)75.0, model.GetWorkerUpgradeCost());
            Assert.IsTrue(model.UpgradeWorkers(wallet));
            Assert.AreEqual(3, model.WorkerLevel);
            Assert.IsFalse(model.UpgradeWorkers(wallet));
            Assert.AreEqual((HyperDouble)0.0, wallet.GetBalance(CurrencyType.CosmicShards));
        }

        [Test]
        public void Assignments_EnforceOwnedWorkerBoundsAndUnassignLimits()
        {
            var model = new WorkerAndRefiningModel(401);
            var wallet = new CurrencyWallet();
            wallet.Add(CurrencyType.Gold, (HyperDouble)1000.0);
            Assert.IsTrue(model.HireWorker(wallet));
            Assert.IsTrue(model.AssignWorkers(WorkerTaskType.GoldMining, 1));
            Assert.IsFalse(model.AssignWorkers(WorkerTaskType.DustScavenging, 1));
            Assert.IsFalse(model.AssignWorkers(WorkerTaskType.ShardHarvesting, 0));
            Assert.IsFalse(model.AssignWorkers(WorkerTaskType.ShardHarvesting, -1));
            Assert.IsFalse(model.UnassignWorkers(WorkerTaskType.GoldMining, 2));
            Assert.IsFalse(model.UnassignWorkers(WorkerTaskType.GoldMining, -1));
            Assert.AreEqual(1, model.GetAssignedWorkerCount(WorkerTaskType.GoldMining));
            Assert.IsTrue(model.UnassignWorkers(WorkerTaskType.GoldMining, 1));
            Assert.AreEqual(0, model.GetAssignedWorkerCount(WorkerTaskType.GoldMining));
            Assert.AreEqual(0, model.TotalWorkersAssigned);
            Assert.Throws<System.ArgumentOutOfRangeException>(() => model.AssignWorkers((WorkerTaskType)99, 1));
        }

        [Test]
        public void Production_AccruesResourcesByElapsedTimeWithoutGeneratingTaskium()
        {
            var model = new WorkerAndRefiningModel(401);
            var wallet = new CurrencyWallet();
            var smith = new SmithCraftingModel();
            wallet.Add(CurrencyType.Gold, (HyperDouble)10000.0);
            for (int i = 0; i < 4; i++)
                Assert.IsTrue(model.HireWorker(wallet));
            Assert.IsTrue(model.AssignWorkers(WorkerTaskType.GoldMining, 1));
            Assert.IsTrue(model.AssignWorkers(WorkerTaskType.ShardHarvesting, 1));
            Assert.IsTrue(model.AssignWorkers(WorkerTaskType.ElementiumGathering, 1));
            Assert.IsTrue(model.AssignWorkers(WorkerTaskType.DustScavenging, 1));
            HyperDouble goldBefore = wallet.GetBalance(CurrencyType.Gold);
            HyperDouble shardsBefore = wallet.GetBalance(CurrencyType.CosmicShards);
            HyperDouble elementiumBefore = wallet.GetBalance(CurrencyType.Elementium);

            model.TickProduction(10.0, wallet, smith);

            Assert.AreEqual(goldBefore + (HyperDouble)10.0, wallet.GetBalance(CurrencyType.Gold));
            Assert.AreEqual(shardsBefore + (HyperDouble)1.0, wallet.GetBalance(CurrencyType.CosmicShards));
            Assert.AreEqual(elementiumBefore + (HyperDouble)0.1, wallet.GetBalance(CurrencyType.Elementium));
            Assert.AreEqual((HyperDouble)0.0, wallet.GetBalance(CurrencyType.Taskium));
            Assert.AreEqual(10L, smith.GetDustCount(CraftingDustTier.CommonDust));
        }

        [Test]
        public void Production_UsesWorkerLevelAndFractionalDustAccumulates()
        {
            var model = new WorkerAndRefiningModel(401);
            var wallet = new CurrencyWallet();
            var smith = new SmithCraftingModel();
            wallet.Add(CurrencyType.Gold, (HyperDouble)1000.0);
            wallet.Add(CurrencyType.CosmicShards, (HyperDouble)50.0);
            Assert.IsTrue(model.HireWorker(wallet));
            Assert.IsTrue(model.UpgradeWorkers(wallet));
            Assert.IsTrue(model.AssignWorkers(WorkerTaskType.GoldMining, 1));

            model.TickProduction(2.0, wallet, smith);

            Assert.AreEqual((HyperDouble)2.3, wallet.GetBalance(CurrencyType.Gold));
            Assert.AreEqual(0L, smith.GetDustCount(CraftingDustTier.CommonDust));
            Assert.IsTrue(model.UnassignWorkers(WorkerTaskType.GoldMining, 1));
            Assert.IsTrue(model.AssignWorkers(WorkerTaskType.DustScavenging, 1));
            model.TickProduction(0.5, wallet, smith);
            Assert.AreEqual(0L, smith.GetDustCount(CraftingDustTier.CommonDust));
            model.TickProduction(0.5, wallet, smith);
            Assert.AreEqual(1L, smith.GetDustCount(CraftingDustTier.CommonDust));
        }

        [Test]
        public void Refining_ConsumesDustAndDepositsHigherTierOnlyAfterTimedCompletion()
        {
            var model = new WorkerAndRefiningModel(401);
            var smith = new SmithCraftingModel();
            var wallet = new CurrencyWallet();
            wallet.Add(CurrencyType.CosmicShards, (HyperDouble)50.0);
            Assert.IsTrue(model.UpgradeWorkers(wallet));
            smith.AddDust(CraftingDustTier.CommonDust, 25);

            Assert.IsTrue(model.StartRefining(CraftingDustTier.CommonDust, 2, smith));
            Assert.AreEqual(5L, smith.GetDustCount(CraftingDustTier.CommonDust));
            Assert.AreEqual(1, model.RefiningQueue.Count);
            RefiningJob job = null;
            foreach (RefiningJob queuedJob in model.RefiningQueue)
            {
                job = queuedJob;
                break;
            }
            Assert.That(job.DurationSeconds, Is.EqualTo(20.0 / 1.15).Within(1e-10));
            Assert.AreEqual(0L, smith.GetDustCount(CraftingDustTier.RefinedDust));

            model.TickRefining(10.0, smith);
            Assert.AreEqual(0L, smith.GetDustCount(CraftingDustTier.RefinedDust));
            model.TickRefining(10.0, smith);

            Assert.AreEqual(2L, smith.GetDustCount(CraftingDustTier.RefinedDust));
            Assert.AreEqual(0, model.RefiningQueue.Count);
        }

        [Test]
        public void Refining_RejectsMissingDustAndHighestTier()
        {
            var model = new WorkerAndRefiningModel(401);
            var smith = new SmithCraftingModel();

            Assert.IsFalse(model.StartRefining(CraftingDustTier.CommonDust, 1, smith));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => model.StartRefining(CraftingDustTier.StarlightDust, 1, smith));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => model.StartRefining(CraftingDustTier.CommonDust, 0, smith));
        }

        [Test]
        public void AutoToggles_CanBeSetIndividuallyAndTogether()
        {
            var model = new WorkerAndRefiningModel();
            Assert.IsFalse(model.AutoUpgradePickaxe);
            Assert.IsFalse(model.AutoUpgradeWorkers);
            Assert.IsFalse(model.AutoRefineCommonDust);

            model.AutoUpgradePickaxe = true;
            model.AutoUpgradeWorkers = true;
            model.AutoRefineCommonDust = false;
            Assert.IsTrue(model.AutoUpgradePickaxe);
            Assert.IsTrue(model.AutoUpgradeWorkers);
            Assert.IsFalse(model.AutoRefineCommonDust);

            model.SetAllAutoToggles(true);
            Assert.IsTrue(model.AutoUpgradePickaxe);
            Assert.IsTrue(model.AutoUpgradeWorkers);
            Assert.IsTrue(model.AutoRefineCommonDust);
            model.SetAllAutoToggles(false);
            Assert.IsFalse(model.AutoUpgradePickaxe);
            Assert.IsFalse(model.AutoUpgradeWorkers);
            Assert.IsFalse(model.AutoRefineCommonDust);
        }

        [Test]
        public void TryConsumeDust_RejectsNonPositiveAmountsAndPreservesInsufficientBalance()
        {
            var smith = new SmithCraftingModel();
            smith.AddDust(CraftingDustTier.CommonDust, 5);

            Assert.IsFalse(smith.TryConsumeDust(CraftingDustTier.CommonDust, 6));
            Assert.AreEqual(5L, smith.GetDustCount(CraftingDustTier.CommonDust));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => smith.TryConsumeDust(CraftingDustTier.CommonDust, 0));
            Assert.IsTrue(smith.TryConsumeDust(CraftingDustTier.CommonDust, 5));
            Assert.AreEqual(0L, smith.GetDustCount(CraftingDustTier.CommonDust));
        }
    }
}
