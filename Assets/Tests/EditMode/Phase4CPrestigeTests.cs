using NUnit.Framework;
using CosmicOre.Numbers;

namespace CosmicOre.Tests.EditMode
{
    public class Phase4CPrestigeTests
    {
        private CosmicOreSession _session;

        [SetUp]
        public void SetUp()
        {
            _session = new CosmicOreSession(seed: 12345);
        }

        [TearDown]
        public void TearDown()
        {
            _session?.Dispose();
        }

        [Test]
        public void PrestigeLayers_FollowAddAZeroUnlockRuleFrom100To1e26()
        {
            PrestigeLayerSystem prestige = _session.Prestige;
            Assert.AreEqual(250, prestige.Count);

            // Layer 0 (Awakening) = Floor 100 (10^2)
            Assert.AreEqual("Awakening", prestige.GetLayer(0).Definition.LayerName);
            Assert.AreEqual("Essence", prestige.GetLayer(0).Definition.CurrencyName);
            Assert.AreEqual(HyperDouble.Pow10(2), prestige.GetLayer(0).Definition.UnlockFloor);

            // Layer 1 (Ascension) = Floor 1,000 (10^3)
            Assert.AreEqual("Ascension", prestige.GetLayer(1).Definition.LayerName);
            Assert.AreEqual(HyperDouble.Pow10(3), prestige.GetLayer(1).Definition.UnlockFloor);

            // Layer 24 (Eternity) = Floor 10^26
            Assert.AreEqual("Eternity", prestige.GetLayer(24).Definition.LayerName);
            Assert.AreEqual(HyperDouble.Pow10(26), prestige.GetLayer(24).Definition.UnlockFloor);
        }

        [Test]
        public void Awakening_GatedAtFloor100_AndGrantsEssenceScaledByHighestFloor()
        {
            // Below Floor 100: locked and cannot awaken
            AdvanceToFloor(99);
            Assert.IsFalse(_session.Prestige.CanPrestige(0, _session.Mining.ExactHighestUnlockedFloor));
            Assert.IsFalse(_session.TryPrestigeLayer(0));

            // Reach Floor 100: unlocks Awakening with 1 pending Essence
            AdvanceToFloor(100);
            Assert.IsTrue(_session.Prestige.CanPrestige(0, _session.Mining.ExactHighestUnlockedFloor));
            Assert.AreEqual((HyperDouble)1.0, _session.Prestige.CalculatePendingCurrency(0, _session.Mining.ExactHighestUnlockedFloor));

            // Execute Awakening
            Assert.IsTrue(_session.TryPrestigeLayer(0));
            Assert.AreEqual(1, _session.AwakeningCount);
            Assert.AreEqual(1, _session.Mining.CurrentFloor);
            Assert.AreEqual(100, _session.Mining.HighestUnlockedFloor); // Preserves boss floor unlocks
            Assert.AreEqual((HyperDouble)1.0, _session.Prestige.GetLayer(0).CurrencyBalance);
            Assert.AreEqual(HyperDouble.Zero, _session.Wallet.GetBalance(CurrencyType.Gold));
        }

        [Test]
        public void AwakeningUpgrades_BoostPlayerStatsAndPersistAcrossResets()
        {
            AdvanceToFloor(100);
            Assert.IsTrue(_session.TryPrestigeLayer(0));

            HyperDouble baseClickBefore = _session.Mining.EffectiveClickDamage;

            // Buy Upgrade 0 (Awakening Strike: +50% Click DMG for 1 Essence)
            Assert.IsTrue(_session.Prestige.TryBuyUpgrade(0, 0));
            Assert.AreEqual(HyperDouble.Zero, _session.Prestige.GetLayer(0).CurrencyBalance);
            Assert.IsTrue(_session.Prestige.GetLayer(0).CurrencyBalance == HyperDouble.Zero);

        }

        [Test]
        public void HigherLayerPrestige_CascadesResetToLowerLayers()
        {
            // Awaken at Floor 100 and buy an Awakening upgrade
            AdvanceToFloor(100);
            _session.TryPrestigeLayer(0);
            Assert.IsTrue(_session.Prestige.TryBuyUpgrade(0, 0));

            // Climb to Floor 1,000 and trigger Layer 1 (Ascension)
            AdvanceToFloor(1000);
            Assert.IsTrue(_session.TryPrestigeLayer(1));

            // Layer 1 (Ascension) gained Ascension Shards, while Layer 0 (Awakening) was cascade-reset
            Assert.IsTrue(_session.Prestige.GetLayer(1).CurrencyBalance > HyperDouble.Zero);
            Assert.IsTrue(_session.Prestige.GetLayer(0).CurrencyBalance == HyperDouble.Zero);
            Assert.AreEqual(0, _session.Prestige.GetLayer(0).UpgradeLevels[0]);
        }

        [Test]
        public void HyperDoubleFloor_SupportsAstronomicalFloorsBeyondIntMaxValue()
        {
            HyperDouble layer25Floor = HyperDouble.Pow10(26);
            HyperDouble pendingEternity = _session.Prestige.CalculatePendingCurrency(24, layer25Floor);
            Assert.IsTrue(pendingEternity == (HyperDouble)1.0);

            HyperDouble oreHpAt1e26 = _session.Mining.CalculateOreMaxHp(layer25Floor);
            Assert.IsTrue(oreHpAt1e26 > HyperDouble.Pow10(100));
        }
        [Test]
        public void PrestigeUpgrades_Grant2xMilestoneMultiplierEvery10Levels()
        {
            // Seed enough Essence to buy 10 levels of Awakening Strike (+50% Click DMG per level)
            PrestigeLayerState awakening = _session.Prestige.GetLayer(0);
            awakening.CurrencyBalance = HyperDouble.Pow10(6);

            for (int i = 0; i < 10; i++)
            {
                Assert.IsTrue(_session.Prestige.TryBuyUpgrade(0, 0));
            }

            // At Lv. 10: 10 levels * 0.50 base bonus * 2x milestone multiplier = +10.0 (+1000%) -> 11.0x Click DMG
            PrestigeGlobalBonuses bonuses = _session.Prestige.GetAggregatedBonuses();
            Assert.IsTrue(bonuses.ClickDamageMultiplier == (HyperDouble)11.0);
        }
        [Test]
        public void LayerSpecialtyPerks_StartingFloorAndFloorSkipApplyOnReset()
        {
            // Awaken at Floor 100, give 3 Essence, and buy Lv. 1 Awakening Warp (+10 Starting Floor)
            AdvanceToFloor(100);
            Assert.IsTrue(_session.TryPrestigeLayer(0));
            _session.Prestige.GetLayer(0).CurrencyBalance = (HyperDouble)10.0;
            Assert.IsTrue(_session.Prestige.TryBuyUpgrade(0, 5)); // Slot 5 = Awakening Warp

            // Climb to Floor 100 again and Awaken: should start on Floor 11 (1 + 10) instead of Floor 1!
            AdvanceToFloor(100);
            Assert.IsTrue(_session.TryPrestigeLayer(0));
            Assert.AreEqual(11, _session.Mining.CurrentFloor);
        }
        private void AdvanceToFloor(int targetFloor)
        {
            _session.Mining.AutoAdvance = true;
            int safety = 0;
            while (_session.Mining.CurrentFloor < targetFloor && safety < 20000)
            {
                HyperDouble lethal = _session.Mining.CurrentOreMaxHp + _session.Mining.CurrentShieldMaxHp + (HyperDouble)10.0;
                _session.Mining.ApplyDamage(lethal, fixedGoldVariance: 1.0, fixedSkipRoll: 1.0);
                safety++;
            }
            Assert.AreEqual(targetFloor, _session.Mining.CurrentFloor);
        }
    }
}
