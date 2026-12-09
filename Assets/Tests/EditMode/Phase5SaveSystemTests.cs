using System;
using System.IO;
using CosmicOre.Numbers;
using CosmicOre.Persistence;
using NUnit.Framework;

namespace CosmicOre.Tests.EditMode
{
    [TestFixture]
    public class Phase5SaveSystemTests
    {
        private string _tempSaveDir;
        private AtomicSaveService _saveService;
        private SaveSlotManager _slotManager;

        [SetUp]
        public void SetUp()
        {
            _tempSaveDir = Path.Combine(Path.GetTempPath(), "CosmicOre_SaveTests_" + Guid.NewGuid().ToString("N"));
            _saveService = new AtomicSaveService(_tempSaveDir);
            _slotManager = new SaveSlotManager(_saveService);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_tempSaveDir))
            {
                Directory.Delete(_tempSaveDir, recursive: true);
            }
        }

        [Test]
        public void SaveAndLoad_RoundTrip_PreservesHyperDoubleAndAllSubModels()
        {
            using var original = new CosmicOreSession(seed: 42);
            HyperDouble hugeGold = HyperDouble.Create(7.25, 4500);
            original.Wallet.SetBalance(CurrencyType.Gold, hugeGold);
            original.Wallet.SetBalance(CurrencyType.Essences, (HyperDouble)250.0);

            original.Pickaxes.SetHighestPassedFloor(150);
            original.Pickaxes.TryBuy(0, BulkBuyMode.X25);
            original.Pickaxes.TryBuy(1, BulkBuyMode.X10);
            original.Pickaxes.AwardOreBreakMasteryXp((HyperDouble)5000.0);

            original.Prestige.RestoreLayerState(0, (HyperDouble)42.0, (HyperDouble)100.0, 3, new[] { 2, 1, 0, 0, 0, 1 });
            original.SetAwakeningCount(3);
            original.SyncStatsFromPickaxes();

            original.Mining.RestoreState(
                (HyperDouble)125.0, (HyperDouble)150.0, 4, true,
                (HyperDouble)1e30, (HyperDouble)5e29, (HyperDouble)6e29, (HyperDouble)2e29, 18.5, 30.0);

            long fixedTicks = new DateTime(2026, 12, 8, 12, 0, 0, DateTimeKind.Utc).Ticks;
            Assert.IsTrue(_slotManager.SaveSessionToSlot(0, original, "AstroTest", 1234.5, fixedTicks));

            using var loaded = new CosmicOreSession(seed: 99);
            var result = _slotManager.LoadSlotIntoSession(0, loaded, fixedTicks);

            Assert.IsTrue(result.IsSuccess);
            Assert.AreEqual(SaveLoadStatus.Success, result.Status);
            Assert.AreEqual(hugeGold, loaded.Wallet.GetBalance(CurrencyType.Gold));
            Assert.AreEqual((HyperDouble)250.0, loaded.Wallet.GetBalance(CurrencyType.Essences));
            Assert.AreEqual(3, loaded.AwakeningCount);
            Assert.AreEqual(25L, loaded.Pickaxes.Pickaxes[0].Level);
            Assert.AreEqual(10L, loaded.Pickaxes.Pickaxes[1].Level);
            Assert.Greater(loaded.Pickaxes.Pickaxes[0].MasteryLevel, 0L);
            Assert.AreEqual(125, loaded.Mining.CurrentFloor);
            Assert.AreEqual(150, loaded.Mining.HighestUnlockedFloor);
            Assert.AreEqual(4, loaded.Mining.RocksBrokenOnFloor);
            Assert.AreEqual(2, loaded.Prestige.GetLayer(0).UpgradeLevels[0]);
        }

        [Test]
        public void AtomicWrite_CreatesBackupOnSecondSave_AndRecoversWhenPrimaryCorrupted()
        {
            using var session = new CosmicOreSession();
            session.Wallet.SetBalance(CurrencyType.Gold, (HyperDouble)100.0);
            long ticks = DateTime.UtcNow.Ticks;

            Assert.IsTrue(_slotManager.SaveSessionToSlot(0, session, "Run1", 10.0, ticks));
            Assert.IsTrue(File.Exists(_saveService.GetPrimaryPath(0)));
            Assert.IsFalse(File.Exists(_saveService.GetBackupPath(0)));

            session.Wallet.SetBalance(CurrencyType.Gold, (HyperDouble)999.0);
            Assert.IsTrue(_slotManager.SaveSessionToSlot(0, session, "Run1", 20.0, ticks));
            Assert.IsTrue(File.Exists(_saveService.GetBackupPath(0)));

            File.WriteAllText(_saveService.GetPrimaryPath(0), "{ CORRUPTED_JSON !!!");

            using var recovered = new CosmicOreSession();
            var loadResult = _slotManager.LoadSlotIntoSession(0, recovered, ticks);

            Assert.AreEqual(SaveLoadStatus.RecoveredFromBackup, loadResult.Status);
            Assert.AreEqual((HyperDouble)100.0, recovered.Wallet.GetBalance(CurrencyType.Gold));
        }

        [Test]
        public void HmacIntegrity_RejectsTamperedPayload()
        {
            using var session = new CosmicOreSession();
            session.Wallet.SetBalance(CurrencyType.Gold, (HyperDouble)50.0);
            _slotManager.SaveSessionToSlot(1, session);

            string primaryPath = _saveService.GetPrimaryPath(1);
            string rawJson = File.ReadAllText(primaryPath);
            string tamperedJson = rawJson.Replace("hd1|", "hd1|FFFF");
            File.WriteAllText(primaryPath, tamperedJson);

            using var target = new CosmicOreSession();
            var result = _slotManager.LoadSlotIntoSession(1, target);

            Assert.IsFalse(result.IsSuccess);
            Assert.AreEqual(SaveLoadStatus.CorruptedOrTampered, result.Status);
        }

        [Test]
        public void MultiSlot_IsolatesThreeSlots_AndRebuildsDeletedManifest()
        {
            using var s0 = new CosmicOreSession();
            using var s1 = new CosmicOreSession();
            using var s2 = new CosmicOreSession();

            s0.Wallet.SetBalance(CurrencyType.Gold, (HyperDouble)10.0);
            s1.Wallet.SetBalance(CurrencyType.Gold, (HyperDouble)200.0);
            s2.Wallet.SetBalance(CurrencyType.Gold, (HyperDouble)3000.0);

            _slotManager.SaveSessionToSlot(0, s0, "SlotAlpha", 100.0);
            _slotManager.SaveSessionToSlot(1, s1, "SlotBeta", 200.0);
            _slotManager.SaveSessionToSlot(2, s2, "SlotGamma", 300.0);

            File.Delete(_saveService.GetManifestPath());
            _slotManager.RebuildManifestFromDisk();

            var meta0 = _slotManager.GetSlotMetadata(0);
            var meta1 = _slotManager.GetSlotMetadata(1);
            var meta2 = _slotManager.GetSlotMetadata(2);

            Assert.IsTrue(meta0.isOccupied && meta0.profileName == "SlotAlpha");
            Assert.IsTrue(meta1.isOccupied && meta1.profileName == "SlotBeta");
            Assert.IsTrue(meta2.isOccupied && meta2.profileName == "SlotGamma");

            _slotManager.DeleteSlot(1);
            Assert.IsFalse(_slotManager.GetSlotMetadata(1).isOccupied);
            Assert.IsTrue(_slotManager.GetSlotMetadata(0).isOccupied);
            Assert.IsTrue(_slotManager.GetSlotMetadata(2).isOccupied);
        }

        [Test]
        public void UtcOfflineProgress_AwardsGainsAndClampsMaxAndClockRollback()
        {
            using var session = new CosmicOreSession();
            session.Pickaxes.SetHighestPassedFloor(20);
            session.Wallet.SetBalance(CurrencyType.Gold, (HyperDouble)1000.0);
            session.Pickaxes.TryBuy(1, BulkBuyMode.X10);
            session.SyncStatsFromPickaxes();
            session.Wallet.SetBalance(CurrencyType.Gold, HyperDouble.Zero);

            long t0 = new DateTime(2026, 12, 8, 10, 0, 0, DateTimeKind.Utc).Ticks;
            _slotManager.SaveSessionToSlot(0, session, "OfflineTest", 0.0, t0);

            long tPlus2Hours = t0 + TimeSpan.FromHours(2).Ticks;
            using var loaded2h = new CosmicOreSession();
            var res2h = _slotManager.LoadSlotIntoSession(0, loaded2h, tPlus2Hours);
            Assert.AreEqual(7200.0, res2h.Data.ClampedSecondsApplied, 0.01);
            Assert.IsTrue(res2h.Data.GoldEarned > HyperDouble.Zero);

            long tPlus10Days = t0 + TimeSpan.FromDays(10).Ticks;
            using var loaded10d = new CosmicOreSession();
            var res10d = _slotManager.LoadSlotIntoSession(0, loaded10d, tPlus10Days);
            Assert.AreEqual(SaveSlotManager.DefaultMaxOfflineSeconds, res10d.Data.ClampedSecondsApplied, 0.01);

            long tRollback = t0 - TimeSpan.FromHours(1).Ticks;
            using var loadedRollback = new CosmicOreSession();
            var resRollback = _slotManager.LoadSlotIntoSession(0, loadedRollback, tRollback);
            Assert.AreEqual(0.0, resRollback.Data.ClampedSecondsApplied, 0.01);
            Assert.AreEqual(HyperDouble.Zero, resRollback.Data.GoldEarned);
        }

        [Test]
        public void Base64ExportAndImport_TransfersSaveAcrossSlots()
        {
            using var source = new CosmicOreSession();
            source.Wallet.SetBalance(CurrencyType.Diamonds, (HyperDouble)77.0);
            string exported = _slotManager.ExportSessionToString(source, "ExportedRun", 555.0);

            using var destination = new CosmicOreSession();
            var importRes = _slotManager.ImportStringIntoSlot(2, exported, destination);

            Assert.IsTrue(importRes.IsSuccess);
            Assert.AreEqual((HyperDouble)77.0, destination.Wallet.GetBalance(CurrencyType.Diamonds));
            Assert.AreEqual("ExportedRun", _slotManager.GetSlotMetadata(2).profileName);
        }
        [Test]
        public void LifecycleController_AutoCreatesSlot0WhenEmpty_AndLoadsMostRecentSlotOnStartup()
        {
            var go1 = new UnityEngine.GameObject("LifecycleTest1");
            try
            {
                var controller1 = go1.AddComponent<SaveLifecycleController>();
                controller1.InitializeForTesting(_slotManager, autoLoad: true);

                Assert.AreEqual(0, controller1.SlotManager.ActiveSlotIndex);
                Assert.IsTrue(controller1.SlotManager.GetSlotMetadata(0).isOccupied);

                // Save newer progress into Slot 2
                using var newerSession = new CosmicOreSession();
                newerSession.Wallet.SetBalance(CurrencyType.Diamonds, (HyperDouble)88.0);
                long laterTicks = DateTime.UtcNow.Ticks + TimeSpan.FromMinutes(10).Ticks;
                _slotManager.SaveSessionToSlot(2, newerSession, "Slot2Latest", 50.0, laterTicks);

                // New controller should automatically pick Slot 2 as most recent
                var go2 = new UnityEngine.GameObject("LifecycleTest2");
                try
                {
                    var controller2 = go2.AddComponent<SaveLifecycleController>();
                    controller2.InitializeForTesting(_slotManager, autoLoad: true);

                    Assert.AreEqual(2, controller2.SlotManager.ActiveSlotIndex);
                    Assert.AreEqual((HyperDouble)88.0, controller2.Session.Wallet.GetBalance(CurrencyType.Diamonds));
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(go2);
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go1);
            }
        }

        [Test]
        public void LifecycleController_AutoSavesImmediatelyOnPrestigeLayer()
        {
            var go = new UnityEngine.GameObject("LifecyclePrestigeTest");
            try
            {
                var controller = go.AddComponent<SaveLifecycleController>();
                controller.InitializeForTesting(_slotManager, autoLoad: true);

                int saveEventsFired = 0;
                controller.OnSessionSaved += _ => saveEventsFired++;

                // Reach Floor 100 and trigger Layer 0 Prestige (Awakening)
                controller.Session.Mining.RestoreState(
                    (HyperDouble)100.0, (HyperDouble)100.0, 0, true,
                    (HyperDouble)1000.0, (HyperDouble)1000.0, HyperDouble.Zero, HyperDouble.Zero, 0.0, 0.0);

                Assert.IsTrue(controller.Session.TryPrestigeLayer(0));
                Assert.AreEqual(2, saveEventsFired);

                // Verify prestige state was flushed to disk
                using var diskCheck = new CosmicOreSession();
                var loadRes = _slotManager.LoadSlotIntoSession(0, diskCheck);
                Assert.IsTrue(loadRes.IsSuccess);
                Assert.AreEqual(1, diskCheck.AwakeningCount);
                Assert.IsTrue(diskCheck.Prestige.GetLayer(0).CurrencyBalance > HyperDouble.Zero);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void LifecycleController_SaveNow_PersistsPlaytimeAndTriggersEvent()
        {
            var go = new UnityEngine.GameObject("LifecycleSaveNowTest");
            try
            {
                var controller = go.AddComponent<SaveLifecycleController>();
                controller.InitializeForTesting(_slotManager, autoLoad: true);

                int lastSavedSlot = -1;
                controller.OnSessionSaved += slot => lastSavedSlot = slot;

                controller.SlotManager.ActivePlaytimeSeconds = 420.5;
                controller.Session.Wallet.SetBalance(CurrencyType.CosmicShards, (HyperDouble)33.0);

                Assert.IsTrue(controller.SaveNow());
                Assert.AreEqual(0, lastSavedSlot);
                Assert.AreEqual(420.5, _slotManager.GetSlotMetadata(0).totalPlaytimeSeconds, 0.01);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }
    }
}
