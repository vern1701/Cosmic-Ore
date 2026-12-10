using System;
using System.IO;
using CosmicOre.Automation;
using CosmicOre.Combat;
using CosmicOre.Crafting;
using CosmicOre.Economy;
using CosmicOre.Equipment;
using CosmicOre.Numbers;
using CosmicOre.Persistence;
using CosmicOre.Progression;
using CosmicOre.Security;
using CosmicOre.Systems;
using NUnit.Framework;
using UnityEngine;

namespace CosmicOre.Tests.EditMode
{
    [TestFixture]
    public class SaveSchemaV2Tests
    {
        [Test]
        public void JsonRoundTrip_PreservesAllPhase6SystemState()
        {
            using var source = new CosmicOreSession(seed: 29);
            using var restored = new CosmicOreSession(seed: 99);
            ConfigureDefinitions(source);
            ConfigureDefinitions(restored);

            source.Tasks.SyncFloorAndFillSlots(101, 0, 101, 100, 10, source.Prestige);
            source.Tasks.RecordProgress(TaskObjectiveType.BreakOres, (HyperDouble)125.0);
            source.PrestigeHistory.RecordClick(43);
            source.PrestigeHistory.AdvanceRunTime(12.5);
            source.PrestigeHistory.RecordPrestigeRun(2, "Nebula", HyperDouble.Pow10(180), HyperDouble.Pow10(90), 1700000000);

            source.CharacterProgression.RestoreState(22, HyperDouble.Create(7.25, 420), 8, 3, new[] { 2, 1, 0, 3, 1 });
            source.Equipment.SetHighestPassedFloor(500);
            var head = new EquipmentItem("head-1", "Void Helm", EquipmentSlot.Head, 120, 25, "void_set", 4);
            source.Equipment.Equip(head);
            source.Equipment.SocketRune(head, 0, new SocketedRune(RuneStatType.CritChance, 0.125));
            source.Equipment.Inventory.Add(new EquipmentItem("ring-1", "Ring", EquipmentSlot.Ring1, 2));
            source.SmithCrafting.SetHighestPassedFloor(500);
            source.SmithCrafting.AddDust(CraftingDustTier.CommonDust, 27);
            source.SmithCrafting.AddDust(CraftingDustTier.CosmicDust, 9);

            source.PassiveSkills.SetHighestPassedFloor(500);
            source.Wallet.Add(CurrencyType.SkillStones, (HyperDouble)20.0);
            Assert.IsTrue(source.PassiveSkills.AllocateNode("power", source.Wallet));

            source.Workers.SetHighestPassedFloor(500);
            source.Wallet.Add(CurrencyType.Gold, HyperDouble.Pow10(50));
            Assert.IsTrue(source.Workers.HireWorker(source.Wallet));
            Assert.IsTrue(source.Workers.AssignWorkers(WorkerTaskType.DustScavenging, 1));
            Assert.IsTrue(source.Workers.StartRefining(CraftingDustTier.CommonDust, 1, source.SmithCrafting));
            source.Workers.TickProduction(0.25, source.Wallet, source.SmithCrafting);
            source.Workers.TickRefining(2.5, source.SmithCrafting);
            source.Workers.AutoUpgradeWorkers = true;
            source.Workers.AutoRefineCommonDust = true;
            Assert.AreEqual(17L, source.SmithCrafting.GetDustCount(CraftingDustTier.CommonDust));

            source.LibraryResearch.SetHighestPassedFloor(600);
            source.Wallet.Add(CurrencyType.Taskium, (HyperDouble)1000.0);
            source.LibraryResearch.RegisterTopic(new ResearchTopicDefinition("dps", "DPS", 4, 10, 1.5, 60, 1.25,
                ResearchBonusType.DpsMultiplier, 0.1));
            Assert.IsTrue(source.LibraryResearch.StartResearch("dps", source.Wallet));
            source.LibraryResearch.TickResearch(15.0);
            Assert.IsTrue(source.LibraryResearch.RecordBiomeDiscovered("nebula"));
            Assert.IsTrue(source.LibraryResearch.UnlockLoreEntry("lore-1", source.Wallet, (HyperDouble)5.0));

            source.TradingPost.RefreshOffers(250, 2);
            source.DailyWheel.SetHighestPassedFloor(150);
            Assert.IsTrue(source.DailyWheel.ClaimDailyReward(new DateTime(2026, 12, 8, 0, 0, 0, DateTimeKind.Utc), source.Wallet));
            source.DailyWheel.AddBonusSpinTokens(2);
            Assert.IsNotNull(source.DailyWheel.SpinWheel(new DateTime(2026, 12, 8, 12, 0, 0, DateTimeKind.Utc), source.Wallet, 314));

            source.DungeonAbyss.SetHighestPassedFloor(1200);
            source.Wallet.Add(CurrencyType.DungeonKeys, HyperDouble.One);
            Assert.IsTrue(source.DungeonAbyss.StartDungeon(3, 120.0, HyperDouble.Pow10(75), source.Wallet));
            Assert.IsTrue(source.DungeonAbyss.ApplyDungeonDamage(HyperDouble.Pow10(40)));
            source.DungeonAbyss.SetWeather(BiomeWeatherType.VoidStorm);
            source.Wallet.Add(CurrencyType.AbyssKeys, HyperDouble.One);
            Assert.IsTrue(source.DungeonAbyss.EnterAbyss(source.Wallet));

            source.Companions.SetHighestPassedFloor(1000);
            Assert.IsTrue(source.Companions.UnlockOrAddPet(new PetInstance("pet-1", "Comet", 2, 3, CompanionBonusType.GoldMultiplier, 0.05)));
            Assert.IsTrue(source.Companions.EquipPet("pet-1"));
            Assert.IsTrue(source.Companions.UnlockGolem(new GolemConstruct("golem-1", "Aegis", 2, 0.15, 0.2)));
            Assert.IsTrue(source.Companions.SetActiveGolem("golem-1"));
            source.Companions.RegisterRelic(new RelicArtifact("relic-1", "Star Core", 2, 8, CompanionBonusType.EssenceMultiplier, 0.1));

            Assert.IsFalse(source.AntiCheat.RecordClickBatch(1000, 1.0));
            Assert.AreEqual(1, source.AntiCheat.TotalFlaggedAnomalies);

            CosmicOreSaveData captured = CosmicOreSaveData.CaptureFromSession(source, "v2", utcTicksOverride: 1700000000000L);
            string json = captured.ToJson();
            Assert.AreEqual(CosmicOreSaveData.CurrentSchemaVersion, captured.schemaVersion);
            Assert.AreEqual(17L, captured.phase6BSmithCrafting.dustCounts[(int)CraftingDustTier.CommonDust]);
            Assert.IsTrue(json.Contains("hd1|"), "HyperDouble values should use canonical storage strings.");

            CosmicOreSaveData.FromJson(json).ApplyToSession(restored);

            Assert.AreEqual(source.Tasks.ActiveTasks[0].CurrentProgress, restored.Tasks.ActiveTasks[0].CurrentProgress);
            Assert.AreEqual(source.Tasks.ActiveTasks[0].TaskId, restored.Tasks.ActiveTasks[0].TaskId);
            Assert.AreEqual(1, restored.PrestigeHistory.TotalPrestigeCount);
            Assert.AreEqual(source.PrestigeHistory.RecentRuns[0].HighestFloorReached, restored.PrestigeHistory.RecentRuns[0].HighestFloorReached);
            Assert.AreEqual(12.5, restored.PrestigeHistory.FastestRunSeconds, 1e-12);
            Assert.AreEqual(source.CharacterProgression.CurrentXp, restored.CharacterProgression.CurrentXp);
            Assert.AreEqual(22, restored.CharacterProgression.Level);
            Assert.AreEqual(3, restored.CharacterProgression.GetAttributePoints(CharacterAttribute.Fortune));
            Assert.AreEqual("head-1", restored.Equipment.EquippedItems[EquipmentSlot.Head].Id);
            Assert.AreEqual(0.125, restored.Equipment.GetTotalStatBonus(RuneStatType.CritChance), 1e-12);
            Assert.AreEqual(1, restored.Equipment.Inventory.Count);
            Assert.AreEqual(source.SmithCrafting.GetDustCount(CraftingDustTier.CommonDust), restored.SmithCrafting.GetDustCount(CraftingDustTier.CommonDust));
            Assert.AreEqual(17L, restored.SmithCrafting.GetDustCount(CraftingDustTier.CommonDust));
            Assert.AreEqual(9L, restored.SmithCrafting.GetDustCount(CraftingDustTier.CosmicDust));
            Assert.AreEqual(1, restored.PassiveSkills.GetNodeRank("power"));
            Assert.AreEqual(1, restored.Workers.TotalWorkersOwned);
            Assert.AreEqual(1, restored.Workers.GetAssignedWorkerCount(WorkerTaskType.DustScavenging));
            Assert.AreEqual(source.Workers.FractionalDustProduction, restored.Workers.FractionalDustProduction);
            Assert.AreEqual(source.Workers.RefiningQueue.Count, restored.Workers.RefiningQueue.Count);
            Assert.AreEqual(source.LibraryResearch.ActiveResearch.ElapsedSeconds, restored.LibraryResearch.ActiveResearch.ElapsedSeconds, 1e-12);
            Assert.AreEqual(1, restored.LibraryResearch.DiscoveredBiomeCount);
            Assert.AreEqual(1, restored.LibraryResearch.UnlockedLoreEntryCount);
            Assert.AreEqual(source.TradingPost.RotationIndex, restored.TradingPost.RotationIndex);
            Assert.AreEqual(source.TradingPost.Offers.Count, restored.TradingPost.Offers.Count);
            Assert.AreEqual(source.DailyWheel.CurrentStreakDays, restored.DailyWheel.CurrentStreakDays);
            Assert.AreEqual(source.DailyWheel.BonusSpinTokens, restored.DailyWheel.BonusSpinTokens);
            Assert.AreEqual(BiomeWeatherType.VoidStorm, restored.DungeonAbyss.CurrentWeather);
            Assert.AreEqual(source.DungeonAbyss.CurrentDungeonRun.BossCurrentHp, restored.DungeonAbyss.CurrentDungeonRun.BossCurrentHp);
            Assert.AreEqual(source.DungeonAbyss.CurrentAbyssEnemyHp, restored.DungeonAbyss.CurrentAbyssEnemyHp);
            Assert.AreEqual("pet-1", restored.Companions.ActivePetCount == 1 ? restored.Companions.GetPet("pet-1").PetId : null);
            Assert.AreEqual("golem-1", restored.Companions.ActiveGolemId);
            Assert.AreEqual(2, restored.Companions.GetRelic("relic-1").Rank);
            Assert.AreEqual(1, restored.AntiCheat.TotalFlaggedAnomalies);

            restored.Workers.TickRefining(7.5, restored.SmithCrafting);
            Assert.AreEqual(0, restored.Workers.RefiningQueue.Count);
            Assert.AreEqual(17L, restored.SmithCrafting.GetDustCount(CraftingDustTier.CommonDust));
            Assert.AreEqual(1L, restored.SmithCrafting.GetDustCount(CraftingDustTier.RefinedDust));
        }

        [TestCase("{\"schemaVersion\":1,\"profileName\":\"legacy-v1\",\"currencies\":[]}", 1)]
        [TestCase("{\"profileName\":\"legacy-no-version\"}", 1)]
        public void FromJson_LegacyV1OrMissingVersion_AppliesWithValidPhase6Defaults(string legacyJson, int expectedVersion)
        {
            using var session = new CosmicOreSession();
            TaskSlotSnapshot defaults = session.Tasks.CaptureState();
            session.Tasks.SyncFloorAndFillSlots(101, 0, 101, 100, 10, session.Prestige);
            CosmicOreSaveData data = CosmicOreSaveData.FromJson(legacyJson);

            Assert.AreEqual(expectedVersion, data.schemaVersion);
            Assert.DoesNotThrow(() => data.ApplyToSession(session));
            Assert.IsNotNull(session.Tasks);
            TaskSlotSnapshot restoredTasks = session.Tasks.CaptureState();
            Assert.AreEqual(6, defaults.RemainingMilestones.Count);
            Assert.AreEqual(defaults.RemainingMilestones.Count, restoredTasks.RemainingMilestones.Count);
            Assert.AreEqual(0, restoredTasks.ActiveTasks.Count);
            for (int i = 0; i < defaults.RemainingMilestones.Count; i++)
                Assert.AreEqual(defaults.RemainingMilestones[i].TaskId, restoredTasks.RemainingMilestones[i].TaskId);
            Assert.AreEqual(1, session.CharacterProgression.Level);
            Assert.AreEqual(0, session.AntiCheat.TotalFlaggedAnomalies);
            Assert.AreEqual(0, session.Equipment.HighestPassedFloor);
            Assert.AreEqual(0, session.PassiveSkills.HighestPassedFloor);
            Assert.AreEqual(0, session.LibraryResearch.HighestPassedFloor);
        }

        [Test]
        public void LegacyV1_IgnoresMaterializedEmptyPhase6Sections()
        {
            using var session = new CosmicOreSession();
            var data = new CosmicOreSaveData
            {
                schemaVersion = 1,
                phase6ATasks = new TaskSlotsV2Dto()
            };

            data.ApplyToSession(session);

            Assert.AreEqual(6, session.Tasks.CaptureState().RemainingMilestones.Count);
        }

        [Test]
        public void V2_EmptyTaskQueuesRemainEmptyAfterRoundTrip()
        {
            using var source = new CosmicOreSession();
            using var restored = new CosmicOreSession();
            source.Tasks.RestoreState(new TaskSlotSnapshot());

            CosmicOreSaveData.FromJson(CosmicOreSaveData.CaptureFromSession(source).ToJson()).ApplyToSession(restored);

            Assert.AreEqual(0, restored.Tasks.CaptureState().RemainingMilestones.Count);
            Assert.AreEqual(0, restored.Tasks.ActiveTasks.Count);
        }

        [Test]
        public void SessionSaveLoad_PersistsAntiCheatAndWritesV2Envelope()
        {
            string directory = Path.Combine(Path.GetTempPath(), "CosmicOre_SaveV2_" + Guid.NewGuid().ToString("N"));
            try
            {
                var service = new AtomicSaveService(directory);
                var slots = new SaveSlotManager(service);
                using var source = new CosmicOreSession();
                using var restored = new CosmicOreSession();
                Assert.IsFalse(source.AntiCheat.RecordClickBatch(-1, 1.0));
                Assert.IsTrue(slots.SaveSessionToSlot(0, source, "anti-cheat", utcTicksOverride: DateTime.UtcNow.Ticks));

                SignedSaveEnvelope envelope = JsonUtility.FromJson<SignedSaveEnvelope>(File.ReadAllText(service.GetPrimaryPath(0)));
                Assert.AreEqual(CosmicOreSaveData.CurrentSchemaVersion, envelope.schemaVersion);
                var result = slots.LoadSlotIntoSession(0, restored, DateTime.UtcNow.Ticks);

                Assert.IsTrue(result.IsSuccess);
                Assert.AreEqual(source.AntiCheat.TotalFlaggedAnomalies, restored.AntiCheat.TotalFlaggedAnomalies);
            }
            finally
            {
                if (Directory.Exists(directory))
                    Directory.Delete(directory, recursive: true);
            }
        }

        private static void ConfigureDefinitions(CosmicOreSession session)
        {
            session.PassiveSkills.RegisterNode(new PassiveSkillNodeDefinition("power", "Power", PassiveSkillBranch.MiningPower,
                3, HyperDouble.One, 1.5, null, 0, PassiveStatType.MiningPower, 0.1));
            session.LibraryResearch.RegisterTopic(new ResearchTopicDefinition("dps", "DPS", 4, 10, 1.5, 60, 1.25,
                ResearchBonusType.DpsMultiplier, 0.1));
        }
    }
}
