using System;
using CosmicOre.Numbers;
using CosmicOre.Progression;
using NUnit.Framework;

namespace CosmicOre.Tests.EditMode
{
    public class PetGolemRelicTests
    {
        private static PetInstance Pet(string id, CompanionBonusType type = CompanionBonusType.DpsMultiplier, double bonus = 0.25, int level = 1)
        {
            return new PetInstance(id, id, 0, level, type, bonus);
        }

        private static GolemConstruct Golem(string id, int level = 1)
        {
            return new GolemConstruct(id, id, level, 0.4, 0.5);
        }

        private static RelicArtifact Relic(string id, int rank = 0, int maxRank = 2,
            CompanionBonusType type = CompanionBonusType.DpsMultiplier, double bonus = 0.75)
        {
            return new RelicArtifact(id, id, rank, maxRank, type, bonus);
        }

        private static CurrencyWallet FundedWallet()
        {
            var wallet = new CurrencyWallet();
            wallet.Add(CurrencyType.Essences, 1000);
            wallet.Add(CurrencyType.Elementium, 1000);
            wallet.Add(CurrencyType.CosmicShards, 1000);
            return wallet;
        }

        [Test]
        public void UnlockGates_RequireFloors701_801_And901()
        {
            var model = new PetGolemRelicModel(700);
            var wallet = FundedWallet();
            model.RegisterRelic(Relic("relic"));
            Assert.That(PetGolemRelicModel.PetsUnlockFloor, Is.EqualTo(701));
            Assert.That(PetGolemRelicModel.GolemsUnlockFloor, Is.EqualTo(801));
            Assert.That(PetGolemRelicModel.RelicsUnlockFloor, Is.EqualTo(901));
            Assert.That(model.ArePetsUnlocked, Is.False);
            Assert.That(model.UnlockOrAddPet(Pet("pet")), Is.False);
            Assert.That(model.UnlockGolem(Golem("golem")), Is.False);
            Assert.That(model.UnlockOrUpgradeRelic("relic", wallet), Is.False);
            Assert.That(wallet.GetBalance(CurrencyType.Essences), Is.EqualTo((HyperDouble)1000));

            model.SetHighestPassedFloor(701);
            Assert.That(model.ArePetsUnlocked, Is.True);
            Assert.That(model.UnlockOrAddPet(Pet("pet")), Is.True);
            Assert.That(model.AreGolemsUnlocked, Is.False);
            model.SetHighestPassedFloor(800);
            Assert.That(model.UnlockGolem(Golem("golem")), Is.False);
            model.SetHighestPassedFloor(801);
            Assert.That(model.AreGolemsUnlocked, Is.True);
            Assert.That(model.UnlockGolem(Golem("golem")), Is.True);
            model.SetHighestPassedFloor(900);
            Assert.That(model.AreRelicsUnlocked, Is.False);
            Assert.That(model.UnlockOrUpgradeRelic("relic", wallet), Is.False);
            model.SetHighestPassedFloor(901);
            Assert.That(model.AreRelicsUnlocked, Is.True);
            Assert.That(model.UnlockOrUpgradeRelic("relic", wallet), Is.True);
            model.SetHighestPassedFloor(0);
            Assert.That(model.HighestPassedFloor, Is.EqualTo(901));
        }

        [Test]
        public void PetSlots_EnforceLimitsAndInvalidateCachedBonus()
        {
            var model = new PetGolemRelicModel(701);
            Assert.That(model.MaxActivePetSlots, Is.EqualTo(3));
            foreach (string id in new[] { "a", "b", "c", "d" })
                Assert.That(model.UnlockOrAddPet(Pet(id)), Is.True);
            Assert.That(model.UnlockOrAddPet(Pet("a")), Is.False);
            Assert.That(model.EquipPet("missing"), Is.False);
            Assert.That(model.EquipPet("a"), Is.True);
            Assert.That(model.GetTotalCompanionBonus(CompanionBonusType.DpsMultiplier), Is.EqualTo(0.25));
            Assert.That(model.EquipPet("a"), Is.False);
            Assert.That(model.EquipPet("b"), Is.True);
            Assert.That(model.EquipPet("c"), Is.True);
            Assert.That(model.EquipPet("d"), Is.False);
            Assert.That(model.ActivePetCount, Is.EqualTo(3));
            Assert.Throws<ArgumentOutOfRangeException>(() => model.SetMaxActivePetSlots(2));
            model.SetMaxActivePetSlots(4);
            Assert.That(model.EquipPet("d"), Is.True);
            Assert.That(model.GetTotalCompanionBonus(CompanionBonusType.DpsMultiplier), Is.EqualTo(1.0));
            Assert.That(model.UnequipPet("a"), Is.True);
            Assert.That(model.UnequipPet("a"), Is.False);
            Assert.That(model.GetTotalCompanionBonus(CompanionBonusType.DpsMultiplier), Is.EqualTo(0.75));
            model.SetMaxActivePetSlots(3);
        }

        [Test]
        public void PetLeveling_SpendsExponentiallyScaledEssence_AndInvalidatesCache()
        {
            var model = new PetGolemRelicModel(701);
            var wallet = new CurrencyWallet();
            model.UnlockOrAddPet(Pet("pet"));
            model.EquipPet("pet");
            Assert.That(model.GetTotalCompanionBonus(CompanionBonusType.DpsMultiplier), Is.EqualTo(0.25));
            wallet.SetBalance(CurrencyType.Essences, 24);
            Assert.That(model.LevelUpPet("pet", wallet), Is.False);
            Assert.That(model.GetPet("pet").Level, Is.EqualTo(1));
            Assert.That(wallet.GetBalance(CurrencyType.Essences), Is.EqualTo((HyperDouble)24));
            wallet.SetBalance(CurrencyType.Essences, 60);
            Assert.That(model.GetPetLevelUpCost("pet"), Is.EqualTo((HyperDouble)25));
            Assert.That(model.LevelUpPet("pet", wallet), Is.True);
            Assert.That(model.GetTotalCompanionBonus(CompanionBonusType.DpsMultiplier), Is.EqualTo(0.5));
            Assert.That(model.GetPetLevelUpCost("pet"), Is.EqualTo((HyperDouble)35));
            Assert.That(model.LevelUpPet("pet", wallet), Is.True);
            Assert.That(model.GetPet("pet").Level, Is.EqualTo(3));
            Assert.That(wallet.GetBalance(CurrencyType.Essences), Is.EqualTo(HyperDouble.Zero));
            Assert.That(model.GetTotalCompanionBonus(CompanionBonusType.DpsMultiplier), Is.EqualTo(0.75));
        }

        [Test]
        public void GolemSelectionAndCoreUpgrade_RefreshDpsAndShieldShatter()
        {
            var model = new PetGolemRelicModel(801);
            var wallet = new CurrencyWallet();
            Assert.That(model.GetActiveShieldShatterMultiplier(), Is.EqualTo(1.0));
            Assert.That(model.UnlockGolem(Golem("a")), Is.True);
            Assert.That(model.UnlockGolem(Golem("a")), Is.False);
            Assert.That(model.UnlockGolem(new GolemConstruct("b", "b", 2, 0.2, 1.0)), Is.True);
            Assert.That(model.SetActiveGolem("missing"), Is.False);
            Assert.That(model.SetActiveGolem("a"), Is.True);
            Assert.That(model.GetTotalCompanionBonus(CompanionBonusType.DpsMultiplier), Is.EqualTo(0.5));
            Assert.That(model.GetActiveShieldShatterMultiplier(), Is.EqualTo(1.4).Within(1e-12));
            wallet.SetBalance(CurrencyType.Elementium, 10);
            wallet.SetBalance(CurrencyType.Essences, 49);
            Assert.That(model.UpgradeGolemCore("a", wallet), Is.False);
            Assert.That(wallet.GetBalance(CurrencyType.Elementium), Is.EqualTo((HyperDouble)10));
            wallet.SetBalance(CurrencyType.Essences, 50);
            Assert.That(model.UpgradeGolemCore("a", wallet), Is.True);
            Assert.That(model.GetGolem("a").CoreLevel, Is.EqualTo(2));
            Assert.That(model.GetGolemElementiumCost("a"), Is.EqualTo((HyperDouble)15));
            Assert.That(model.GetGolemEssenceCost("a"), Is.EqualTo((HyperDouble)75));
            Assert.That(model.GetTotalCompanionBonus(CompanionBonusType.DpsMultiplier), Is.EqualTo(1.0));
            Assert.That(model.GetActiveShieldShatterMultiplier(), Is.EqualTo(1.46).Within(1e-12));
            Assert.That(model.SetActiveGolem("b"), Is.True);
            Assert.That(model.ActiveGolemId, Is.EqualTo("b"));
            Assert.That(model.GetTotalCompanionBonus(CompanionBonusType.DpsMultiplier), Is.EqualTo(2.0));
            Assert.That(model.GetActiveShieldShatterMultiplier(), Is.EqualTo(1.23).Within(1e-12));
            Assert.That(model.SetActiveGolem(null), Is.True);
            Assert.That(model.GetActiveShieldShatterMultiplier(), Is.EqualTo(1.0));
            Assert.That(model.GetTotalCompanionBonus(CompanionBonusType.DpsMultiplier), Is.Zero);
        }

        [Test]
        public void RelicUpgrades_RequireBothCurrencies_ScaleAndStopAtMaxRank()
        {
            var model = new PetGolemRelicModel(901);
            var wallet = new CurrencyWallet();
            model.RegisterRelic(Relic("r"));
            wallet.SetBalance(CurrencyType.CosmicShards, 100);
            wallet.SetBalance(CurrencyType.Essences, 49);
            Assert.That(model.GetTotalCompanionBonus(CompanionBonusType.DpsMultiplier), Is.Zero);
            Assert.That(model.UnlockOrUpgradeRelic("r", wallet), Is.False);
            Assert.That(wallet.GetBalance(CurrencyType.CosmicShards), Is.EqualTo((HyperDouble)100));
            wallet.SetBalance(CurrencyType.CosmicShards, 99);
            wallet.SetBalance(CurrencyType.Essences, 50);
            Assert.That(model.UnlockOrUpgradeRelic("r", wallet), Is.False);
            Assert.That(wallet.GetBalance(CurrencyType.Essences), Is.EqualTo((HyperDouble)50));
            wallet.SetBalance(CurrencyType.CosmicShards, 250);
            wallet.SetBalance(CurrencyType.Essences, 125);
            Assert.That(model.UnlockOrUpgradeRelic("r", wallet), Is.True);
            Assert.That(model.GetTotalCompanionBonus(CompanionBonusType.DpsMultiplier), Is.EqualTo(0.75));
            Assert.That(model.GetRelicShardCost("r"), Is.EqualTo((HyperDouble)150));
            Assert.That(model.GetRelicEssenceCost("r"), Is.EqualTo((HyperDouble)75));
            Assert.That(model.UnlockOrUpgradeRelic("r", wallet), Is.True);
            Assert.That(model.GetRelic("r").Rank, Is.EqualTo(2));
            Assert.That(model.GetTotalCompanionBonus(CompanionBonusType.DpsMultiplier), Is.EqualTo(1.5));
            Assert.That(model.GetRelicShardCost("r"), Is.EqualTo(HyperDouble.Zero));
            wallet.SetBalance(CurrencyType.CosmicShards, 1000);
            wallet.SetBalance(CurrencyType.Essences, 1000);
            Assert.That(model.UnlockOrUpgradeRelic("r", wallet), Is.False);
            Assert.That(wallet.GetBalance(CurrencyType.CosmicShards), Is.EqualTo((HyperDouble)1000));
            Assert.That(wallet.GetBalance(CurrencyType.Essences), Is.EqualTo((HyperDouble)1000));
        }

        [Test]
        public void Aggregation_SumsOnlyActiveAndUnlockedSourcesByType()
        {
            var model = new PetGolemRelicModel(900);
            model.RegisterRelic(Relic("restored", 1));
            model.RegisterRelic(Relic("gold", 1, type: CompanionBonusType.GoldMultiplier, bonus: 3));
            model.UnlockOrAddPet(Pet("active"));
            model.UnlockOrAddPet(Pet("inactive", bonus: 100));
            model.EquipPet("active");
            model.UnlockGolem(Golem("active"));
            model.UnlockGolem(Golem("inactive", 10));
            model.SetActiveGolem("active");
            Assert.That(model.GetTotalCompanionBonus(CompanionBonusType.DpsMultiplier), Is.EqualTo(0.75));
            Assert.That(model.GetTotalCompanionBonus(CompanionBonusType.GoldMultiplier), Is.Zero);
            model.SetHighestPassedFloor(901);
            Assert.That(model.GetTotalCompanionBonus(CompanionBonusType.DpsMultiplier), Is.EqualTo(1.5));
            Assert.That(model.GetTotalCompanionBonus(CompanionBonusType.GoldMultiplier), Is.EqualTo(3));
            Assert.That(model.GetTotalCompanionBonus(CompanionBonusType.CritDamage), Is.Zero);
            Assert.That(model.GetTotalCompanionBonus(CompanionBonusType.ShardMultiplier), Is.Zero);
            Assert.That(model.GetTotalCompanionBonus(CompanionBonusType.EssenceMultiplier), Is.Zero);
            Assert.Throws<ArgumentOutOfRangeException>(() => model.GetTotalCompanionBonus((CompanionBonusType)5));
        }

        [Test]
        public void SeparateModels_CopyInputsToKeepTheirCachesIndependent()
        {
            var pet = Pet("pet");
            var golem = Golem("golem");
            var relic = Relic("relic");
            var first = new PetGolemRelicModel(901);
            var second = new PetGolemRelicModel(901);
            foreach (PetGolemRelicModel model in new[] { first, second })
            {
                model.UnlockOrAddPet(pet);
                model.EquipPet("pet");
                model.UnlockGolem(golem);
                model.SetActiveGolem("golem");
                model.RegisterRelic(relic);
            }
            Assert.That(second.GetTotalCompanionBonus(CompanionBonusType.DpsMultiplier), Is.EqualTo(0.75));
            var wallet = FundedWallet();
            first.LevelUpPet("pet", wallet);
            first.UpgradeGolemCore("golem", wallet);
            first.UnlockOrUpgradeRelic("relic", wallet);
            Assert.That(first.GetTotalCompanionBonus(CompanionBonusType.DpsMultiplier), Is.EqualTo(2.25));
            Assert.That(second.GetTotalCompanionBonus(CompanionBonusType.DpsMultiplier), Is.EqualTo(0.75));
            Assert.That(pet.Level, Is.EqualTo(1));
            Assert.That(golem.CoreLevel, Is.EqualTo(1));
            Assert.That(relic.Rank, Is.Zero);
        }

        [Test]
        public void PairedSpend_RefundsFirstCurrencyIfWalletChangesDuringNotification()
        {
            var model = new PetGolemRelicModel(901);
            model.RegisterRelic(Relic("r"));
            var wallet = new CurrencyWallet();
            wallet.SetBalance(CurrencyType.CosmicShards, 100);
            wallet.SetBalance(CurrencyType.Essences, 50);
            wallet.OnBalanceChanged += (type, balance) =>
            {
                if (type == CurrencyType.CosmicShards && balance == HyperDouble.Zero)
                    wallet.SetBalance(CurrencyType.Essences, HyperDouble.Zero);
            };
            Assert.That(model.UnlockOrUpgradeRelic("r", wallet), Is.False);
            Assert.That(model.GetRelic("r").Rank, Is.Zero);
            Assert.That(wallet.GetBalance(CurrencyType.CosmicShards), Is.EqualTo((HyperDouble)100));
        }

        [Test]
        public void Constructors_RejectInvalidRangesAndNonFiniteBonuses()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new PetInstance("p", "p", 753, 1, CompanionBonusType.CritDamage, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new PetInstance("p", "p", -1, 1, CompanionBonusType.CritDamage, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new PetInstance("p", "p", 752, 0, CompanionBonusType.CritDamage, 1));
            Assert.DoesNotThrow(() => new PetInstance("p", "p", 752, 1, CompanionBonusType.CritDamage, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new GolemConstruct("g", "g", 0, 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new GolemConstruct("g", "g", 1, double.NaN, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new RelicArtifact("r", "r", 2, 1, CompanionBonusType.CritDamage, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new RelicArtifact("r", "r", 0, 1, CompanionBonusType.CritDamage, double.PositiveInfinity));
        }
    }
}
