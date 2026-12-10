using CosmicOre.Numbers;
using CosmicOre.Progression;
using NUnit.Framework;

namespace CosmicOre.Tests.EditMode
{
    [TestFixture]
    public class LibraryResearchTests
    {
        private static ResearchTopicDefinition CreateTopic(
            string topicId,
            int maxTier = 3,
            double baseCost = 10.0,
            double costScaling = 1.6,
            double baseDuration = 30.0,
            double durationScaling = 1.25,
            ResearchBonusType bonusType = ResearchBonusType.DpsMultiplier,
            double bonusPerTier = 0.1)
        {
            return new ResearchTopicDefinition(
                topicId,
                topicId,
                maxTier,
                (HyperDouble)baseCost,
                costScaling,
                baseDuration,
                durationScaling,
                bonusType,
                bonusPerTier);
        }

        [Test]
        public void UnlockGate_RequiresFloor501ToStartResearch()
        {
            var model = new LibraryResearchModel(500);
            var wallet = new CurrencyWallet();
            model.RegisterTopic(CreateTopic("dps"));
            wallet.Add(CurrencyType.Taskium, (HyperDouble)100.0);

            Assert.AreEqual(501, LibraryResearchModel.UnlockFloor);
            Assert.IsFalse(model.IsUnlocked);
            Assert.IsFalse(model.StartResearch("dps", wallet));
            Assert.AreEqual((HyperDouble)100.0, wallet.GetBalance(CurrencyType.Taskium));

            model.SetHighestPassedFloor(501);
            Assert.IsTrue(model.IsUnlocked);
            Assert.IsTrue(model.StartResearch("dps", wallet));
        }

        [Test]
        public void StartResearch_SpendsTaskiumAndCreatesTimedJob()
        {
            var model = new LibraryResearchModel();
            var wallet = new CurrencyWallet();
            model.RegisterTopic(CreateTopic("dps", baseCost: 10.0, baseDuration: 30.0));
            wallet.Add(CurrencyType.Taskium, (HyperDouble)25.0);

            Assert.IsTrue(model.StartResearch("dps", wallet));

            Assert.AreEqual((HyperDouble)15.0, wallet.GetBalance(CurrencyType.Taskium));
            Assert.IsNotNull(model.ActiveResearch);
            Assert.AreEqual("dps", model.ActiveResearch.TopicId);
            Assert.AreEqual((HyperDouble)10.0, model.ActiveResearch.SpentTaskium);
            Assert.AreEqual(30.0, model.ActiveResearch.TotalDurationSeconds);
            Assert.AreEqual(0.0, model.ActiveResearch.ElapsedSeconds);
            Assert.AreEqual(0, model.GetCompletedTier("dps"));
        }

        [Test]
        public void StartResearch_RejectsUnknownMaxTierAndUnaffordableTopics()
        {
            var model = new LibraryResearchModel();
            var wallet = new CurrencyWallet();
            model.RegisterTopic(CreateTopic("maxed", maxTier: 1));
            model.RegisterTopic(CreateTopic("expensive", baseCost: 10.0));
            wallet.Add(CurrencyType.Taskium, (HyperDouble)9.0);

            Assert.IsFalse(model.StartResearch("unknown", wallet));
            Assert.IsFalse(model.StartResearch("expensive", wallet));
            Assert.AreEqual((HyperDouble)9.0, wallet.GetBalance(CurrencyType.Taskium));

            wallet.Add(CurrencyType.Taskium, (HyperDouble)100.0);
            Assert.IsTrue(model.StartResearch("maxed", wallet));
            model.TickResearch(30.0);
            Assert.AreEqual(1, model.GetCompletedTier("maxed"));
            Assert.IsFalse(model.StartResearch("maxed", wallet));
        }

        [Test]
        public void StartResearch_BlocksConcurrentJobsWithoutSpendingAgain()
        {
            var model = new LibraryResearchModel();
            var wallet = new CurrencyWallet();
            model.RegisterTopic(CreateTopic("dps"));
            model.RegisterTopic(CreateTopic("gold", bonusType: ResearchBonusType.GoldMultiplier));
            wallet.Add(CurrencyType.Taskium, (HyperDouble)100.0);

            Assert.IsTrue(model.StartResearch("dps", wallet));
            Assert.IsFalse(model.StartResearch("gold", wallet));
            Assert.AreEqual((HyperDouble)90.0, wallet.GetBalance(CurrencyType.Taskium));
            Assert.AreEqual("dps", model.ActiveResearch.TopicId);
        }

        [Test]
        public void TickResearch_CompletesTierAndAdvancesNextTierCostAndDuration()
        {
            var model = new LibraryResearchModel();
            var wallet = new CurrencyWallet();
            model.RegisterTopic(CreateTopic("dps", maxTier: 2, baseCost: 10.0, costScaling: 2.0, baseDuration: 30.0, durationScaling: 1.5, bonusPerTier: 0.25));
            wallet.Add(CurrencyType.Taskium, (HyperDouble)100.0);

            Assert.IsTrue(model.StartResearch("dps", wallet));
            model.TickResearch(29.0);
            Assert.AreEqual(29.0, model.ActiveResearch.ElapsedSeconds);
            Assert.AreEqual(0, model.GetCompletedTier("dps"));
            Assert.AreEqual(0.0, model.GetTotalResearchBonus(ResearchBonusType.DpsMultiplier));

            model.TickResearch(1.0);
            Assert.IsNull(model.ActiveResearch);
            Assert.AreEqual(1, model.GetCompletedTier("dps"));
            Assert.AreEqual(0.25, model.GetTotalResearchBonus(ResearchBonusType.DpsMultiplier));
            Assert.AreEqual((HyperDouble)20.0, model.GetNextResearchCost("dps"));
            Assert.AreEqual(45.0, model.GetNextResearchDurationSeconds("dps"));

            Assert.IsTrue(model.StartResearch("dps", wallet));
            model.TickResearch(45.0);
            Assert.AreEqual(2, model.GetCompletedTier("dps"));
            Assert.AreEqual(0.5, model.GetTotalResearchBonus(ResearchBonusType.DpsMultiplier));
            Assert.AreEqual(HyperDouble.Zero, model.GetNextResearchCost("dps"));
        }

        [Test]
        public void CancelResearch_RefundsConfiguredFractionAndClearsJob()
        {
            var model = new LibraryResearchModel();
            var wallet = new CurrencyWallet();
            model.RegisterTopic(CreateTopic("dps", baseCost: 20.0));
            wallet.Add(CurrencyType.Taskium, (HyperDouble)20.0);

            Assert.IsTrue(model.StartResearch("dps", wallet));
            model.TickResearch(10.0);
            Assert.IsTrue(model.CancelResearch(wallet));

            Assert.IsNull(model.ActiveResearch);
            HyperDouble defaultRefund = wallet.GetBalance(CurrencyType.Taskium);
            Assert.AreEqual(((HyperDouble)10.0).Exponent, defaultRefund.Exponent);
            Assert.That(defaultRefund.Mantissa, Is.EqualTo(((HyperDouble)10.0).Mantissa).Within(1e-9));
            Assert.AreEqual(0, model.GetCompletedTier("dps"));
            Assert.IsFalse(model.CancelResearch(wallet));

            wallet.Add(CurrencyType.Taskium, (HyperDouble)10.0);
            Assert.IsTrue(model.StartResearch("dps", wallet));
            Assert.IsTrue(model.CancelResearch(wallet, 0.25));
            HyperDouble customRefund = wallet.GetBalance(CurrencyType.Taskium);
            Assert.AreEqual(((HyperDouble)5.0).Exponent, customRefund.Exponent);
            Assert.That(customRefund.Mantissa, Is.EqualTo(((HyperDouble)5.0).Mantissa).Within(1e-9));
        }

        [Test]
        public void CodexMultiplier_IncreasesForEachFiveUniqueDiscoveredBiomes()
        {
            var model = new LibraryResearchModel();

            Assert.AreEqual(HyperDouble.One, model.GetCodexMultiplier());
            for (int i = 0; i < 4; i++)
                Assert.IsTrue(model.RecordBiomeDiscovered("biome-" + i));
            Assert.AreEqual(4, model.DiscoveredBiomeCount);
            Assert.AreEqual(HyperDouble.One, model.GetCodexMultiplier());
            Assert.IsFalse(model.RecordBiomeDiscovered("biome-0"));

            Assert.IsTrue(model.RecordBiomeDiscovered("biome-4"));
            Assert.AreEqual(5, model.DiscoveredBiomeCount);
            Assert.AreEqual((HyperDouble)1.15, model.GetCodexMultiplier());
            for (int i = 5; i < 10; i++)
                Assert.IsTrue(model.RecordBiomeDiscovered("biome-" + i));
            Assert.AreEqual((HyperDouble)1.15 * (HyperDouble)1.15, model.GetCodexMultiplier());
        }

        [Test]
        public void UnlockLoreEntry_SpendsTaskiumOnceAndAddsPermanentMultiplier()
        {
            var model = new LibraryResearchModel();
            var wallet = new CurrencyWallet();
            wallet.Add(CurrencyType.Taskium, (HyperDouble)30.0);

            Assert.AreEqual(HyperDouble.One, model.GetLoreBonusMultiplier());
            Assert.IsFalse(model.UnlockLoreEntry("first", wallet, (HyperDouble)40.0));
            Assert.AreEqual((HyperDouble)30.0, wallet.GetBalance(CurrencyType.Taskium));
            Assert.IsTrue(model.UnlockLoreEntry("first", wallet, (HyperDouble)10.0));
            Assert.AreEqual((HyperDouble)20.0, wallet.GetBalance(CurrencyType.Taskium));
            Assert.AreEqual(1, model.UnlockedLoreEntryCount);
            Assert.AreEqual((HyperDouble)LibraryResearchModel.LoreMultiplierPerEntry, model.GetLoreBonusMultiplier());
            Assert.IsFalse(model.UnlockLoreEntry("first", wallet, (HyperDouble)10.0));
            Assert.AreEqual((HyperDouble)20.0, wallet.GetBalance(CurrencyType.Taskium));
            Assert.IsTrue(model.UnlockLoreEntry("second", wallet, HyperDouble.Zero));
            Assert.AreEqual((HyperDouble)LibraryResearchModel.LoreMultiplierPerEntry * (HyperDouble)LibraryResearchModel.LoreMultiplierPerEntry, model.GetLoreBonusMultiplier());
        }

        [Test]
        public void ResearchBonuses_AggregateByTypeAndRefreshAfterCompletion()
        {
            var model = new LibraryResearchModel();
            var wallet = new CurrencyWallet();
            model.RegisterTopic(CreateTopic("dps-a", maxTier: 2, baseCost: 1.0, baseDuration: 1.0, bonusType: ResearchBonusType.DpsMultiplier, bonusPerTier: 0.2));
            model.RegisterTopic(CreateTopic("dps-b", maxTier: 1, baseCost: 1.0, baseDuration: 1.0, bonusType: ResearchBonusType.DpsMultiplier, bonusPerTier: 0.35));
            model.RegisterTopic(CreateTopic("gold", maxTier: 1, baseCost: 1.0, baseDuration: 1.0, bonusType: ResearchBonusType.GoldMultiplier, bonusPerTier: 2.0));
            wallet.Add(CurrencyType.Taskium, (HyperDouble)10.0);

            Assert.AreEqual(0.0, model.GetTotalResearchBonus(ResearchBonusType.DpsMultiplier));
            Assert.IsTrue(model.StartResearch("dps-a", wallet));
            model.TickResearch(1.0);
            Assert.AreEqual(0.2, model.GetTotalResearchBonus(ResearchBonusType.DpsMultiplier));
            Assert.AreEqual(0.0, model.GetTotalResearchBonus(ResearchBonusType.GoldMultiplier));
            Assert.IsTrue(model.StartResearch("dps-b", wallet));
            model.TickResearch(1.0);
            Assert.AreEqual(0.55, model.GetTotalResearchBonus(ResearchBonusType.DpsMultiplier));
            Assert.IsTrue(model.StartResearch("gold", wallet));
            model.TickResearch(1.0);
            Assert.AreEqual(0.55, model.GetTotalResearchBonus(ResearchBonusType.DpsMultiplier));
            Assert.AreEqual(2.0, model.GetTotalResearchBonus(ResearchBonusType.GoldMultiplier));
        }
    }
}
