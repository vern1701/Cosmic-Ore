using NUnit.Framework;
using CosmicOre.Numbers;
using CosmicOre.Systems;

namespace CosmicOre.EditModeTests
{
    [TestFixture]
    public class TaskAndPrestigeHistoryTests
    {
        [Test]
        public void TaskSlotManager_Unlocks1SlotAt101And1Per100FloorsUpTo15()
        {
            Assert.AreEqual(0, TaskSlotManager.CalculateUnlockedSlotsForFloor(100));
            Assert.AreEqual(1, TaskSlotManager.CalculateUnlockedSlotsForFloor(101));
            Assert.AreEqual(2, TaskSlotManager.CalculateUnlockedSlotsForFloor(201));
            Assert.AreEqual(10, TaskSlotManager.CalculateUnlockedSlotsForFloor(1001));
            Assert.AreEqual(15, TaskSlotManager.CalculateUnlockedSlotsForFloor(1501));
            Assert.AreEqual(15, TaskSlotManager.CalculateUnlockedSlotsForFloor(9999));
        }

        [Test]
        public void TaskSlotManager_ScalesBreakOres500AndClicks5000PerRarityTier()
        {
            var tasks = new TaskSlotManager(seed: 12, populateStarterMilestones: false);
            tasks.SyncFloorAndFillSlots(1501, highestUnlockedPrestigeLayer: 5, currentFloor: 500, currentFloorOreHp: 1e6, currentFloorGoldValue: 1e5);

            for (int i = 0; i < tasks.ActiveTasks.Count; i++)
            {
                var t = tasks.ActiveTasks[i];
                int expectedRank = t.RarityTierIndex + 1;

                if (t.ObjectiveType == TaskObjectiveType.BreakOres)
                {
                    Assert.AreEqual((HyperDouble)(500.0 * expectedRank), t.TargetAmount);
                }
                else if (t.ObjectiveType == TaskObjectiveType.TotalClicks)
                {
                    Assert.AreEqual((HyperDouble)(5000.0 * expectedRank), t.TargetAmount);
                }
            }
        }

        [Test]
        public void TaskSlotManager_SeparatesRegularCritAndDpsDamageTasks()
        {
            var tasks = new TaskSlotManager(seed: 99, populateStarterMilestones: false);
            tasks.SyncFloorAndFillSlots(1501, highestUnlockedPrestigeLayer: 3, currentFloor: 300, currentFloorOreHp: 10000, currentFloorGoldValue: 2000);

            tasks.RecordProgress(TaskObjectiveType.RegularHitDamage, 5000);

            for (int i = 0; i < tasks.ActiveTasks.Count; i++)
            {
                var t = tasks.ActiveTasks[i];
                if (t.ObjectiveType == TaskObjectiveType.CriticalHitDamage || t.ObjectiveType == TaskObjectiveType.DpsDamage)
                {
                    Assert.AreEqual(HyperDouble.Zero, t.CurrentProgress);
                }
            }
        }
        [Test]
        public void TaskSlotManager_FormatsMetricDepthWithThreeDecimalsAndProgressBars()
        {
            HyperDouble m1 = TaskSlotManager.CalculateMetersForFloor(1);
            Assert.AreEqual("10.000 m", TaskSlotManager.FormatMetricDepth(m1));

            var task = new CosmicTask("t1", "Test", true, 0, TaskObjectiveType.BreakOres, 500, TaskRewardType.Gold, 1000);
            task.AddProgress(250);
            Assert.AreEqual(0.5, task.GetProgressRatio(), 0.001);
            Assert.IsTrue(task.GetProgressBarText().Contains("50.0%"));
        }

        [TestCase(1, "10.000 m")]
        [TestCase(2, "11.500 m")]
        [TestCase(3, "13.225 m")]
        [TestCase(10000, "8.274e607 m")]
        public void MiningHud_FormatsGeometricDepthWithoutDoubleOverflow(int floor, string expected)
        {
            Assert.AreEqual(expected, MiningHUDView.FormatBiomeDepth((HyperDouble)floor));
        }

        [Test]
        public void MiningHud_FormatsDepthForFloorBeyondDoubleRange()
        {
            string depth = MiningHUDView.FormatBiomeDepth(HyperDouble.Pow10(400));
            StringAssert.StartsWith("10^(", depth);
            StringAssert.EndsWith(") m", depth);
            StringAssert.DoesNotContain("Infinity", depth);
        }

        [Test]
        public void TaskSlotManager_AcceptsFor100RerollsFor10AndResetsTaskiumOnPrestige()
        {
            var wallet = new CurrencyWallet();
            wallet.Add(CurrencyType.Taskium, 250);

            var tasks = new TaskSlotManager(seed: 55, populateStarterMilestones: false);
            tasks.SyncFloorAndFillSlots(101, 1, 101, 5000, 1000);

            Assert.IsFalse(tasks.ActiveTasks[0].IsAccepted);
            Assert.IsTrue(tasks.TryAcceptBounty(0, wallet));
            Assert.IsTrue(tasks.ActiveTasks[0].IsAccepted);
            Assert.AreEqual((HyperDouble)150, wallet.GetBalance(CurrencyType.Taskium));

            string firstId = tasks.ActiveTasks[0].TaskId;
            Assert.IsTrue(tasks.TryRerollBounty(0, wallet, 101, 1, 101, 5000, 1000));
            Assert.AreNotEqual(firstId, tasks.ActiveTasks[0].TaskId);
            Assert.AreEqual((HyperDouble)140, wallet.GetBalance(CurrencyType.Taskium));

            tasks.OnPrestigeReset(wallet);
            Assert.AreEqual(HyperDouble.Zero, wallet.GetBalance(CurrencyType.Taskium));
        }
        [Test]
        public void PrestigeHistoryModel_RecordsRunsWithDurationClicksAndTimezoneToggle()
        {
            var history = new PrestigeHistoryModel();

            for (int i = 1; i <= 105; i++)
            {
                history.RecordClick(100);
                history.AdvanceRunTime(90.0);
                history.RecordPrestigeRun(
                    prestigeLayer: i % 3,
                    layerName: $"Layer {i % 3}",
                    highestFloorReached: 100 + i,
                    essencesEarned: 10 * i,
                    timestampUtcSeconds: 1700000000 + i);
            }

            Assert.AreEqual(105, history.TotalPrestigeCount);
            Assert.AreEqual(100, history.RecentRuns.Count);
            Assert.AreEqual(6, history.RecentRuns[0].RunNumber);
            Assert.AreEqual(105, history.RecentRuns[99].RunNumber);
            Assert.AreEqual(10500L, history.LifetimeTotalClicks);
            Assert.AreEqual("0d:00h:01m:30s", PrestigeHistoryModel.FormatRunDuration(90.0));
            Assert.IsTrue(PrestigeHistoryModel.FormatTimestamp(1700000000, useLocalTimezone: false).EndsWith("UTC"));
        }
    }
}
