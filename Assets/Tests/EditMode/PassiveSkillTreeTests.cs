using CosmicOre.Numbers;
using CosmicOre.Progression;
using NUnit.Framework;

namespace CosmicOre.Tests.EditMode
{
    public class PassiveSkillTreeTests
    {
        private static PassiveSkillNodeDefinition CreateNode(
            string nodeId,
            int maxRank = 3,
            double baseCost = 10.0,
            double costScaling = 1.5,
            string prerequisiteNodeId = null,
            int requiredPrerequisiteRank = 0,
            PassiveStatType statType = PassiveStatType.MiningPower,
            double bonusPerRank = 1.0)
        {
            return new PassiveSkillNodeDefinition(
                nodeId,
                nodeId,
                PassiveSkillBranch.MiningPower,
                maxRank,
                (HyperDouble)baseCost,
                costScaling,
                prerequisiteNodeId,
                requiredPrerequisiteRank,
                statType,
                bonusPerRank);
        }

        [Test]
        public void UnlockGate_RequiresFloor125()
        {
            var model = new PassiveSkillTreeModel(124);
            var wallet = new CurrencyWallet();
            model.RegisterNode(CreateNode("root"));
            wallet.Add(CurrencyType.SkillStones, (HyperDouble)100.0);

            Assert.That(PassiveSkillTreeModel.UnlockFloor, Is.EqualTo(125));
            Assert.That(model.IsUnlocked, Is.False);
            Assert.That(model.CanAllocateNode("root", wallet), Is.False);
            Assert.That(model.HighestPassedFloor, Is.EqualTo(124));

            model.SetHighestPassedFloor(125);
            Assert.That(model.IsUnlocked, Is.True);
            Assert.That(model.CanAllocateNode("root", wallet), Is.True);
        }

        [Test]
        public void RootNodeIsAvailable_ButPrerequisiteNodeWaitsForRequiredRank()
        {
            var model = new PassiveSkillTreeModel();
            var wallet = new CurrencyWallet();
            model.RegisterNode(CreateNode("root", maxRank: 2));
            model.RegisterNode(CreateNode("child", prerequisiteNodeId: "root", requiredPrerequisiteRank: 2));
            wallet.Add(CurrencyType.SkillStones, (HyperDouble)1000.0);

            Assert.That(model.CanAllocateNode("root", wallet), Is.True);
            Assert.That(model.CanAllocateNode("child", wallet), Is.False);
            Assert.That(model.AllocateNode("root", wallet), Is.True);
            Assert.That(model.CanAllocateNode("child", wallet), Is.False);
            Assert.That(model.AllocateNode("root", wallet), Is.True);
            Assert.That(model.CanAllocateNode("child", wallet), Is.True);
        }

        [Test]
        public void RankCosts_ScaleExponentiallyWithCurrentRank()
        {
            var model = new PassiveSkillTreeModel();
            var wallet = new CurrencyWallet();
            model.RegisterNode(CreateNode("root", maxRank: 3, baseCost: 10.0, costScaling: 1.5));
            wallet.Add(CurrencyType.SkillStones, (HyperDouble)100.0);

            Assert.That(model.GetNextRankCost("root"), Is.EqualTo((HyperDouble)10.0));
            Assert.That(model.AllocateNode("root", wallet), Is.True);
            Assert.That(model.GetNextRankCost("root"), Is.EqualTo((HyperDouble)15.0));
            Assert.That(model.AllocateNode("root", wallet), Is.True);
            Assert.That(model.GetNextRankCost("root"), Is.EqualTo((HyperDouble)22.5));
            Assert.That(model.AllocateNode("root", wallet), Is.True);
            Assert.That(wallet.GetBalance(CurrencyType.SkillStones), Is.EqualTo((HyperDouble)52.5));
        }

        [Test]
        public void MaxRank_CannotBeExceeded_AndNextCostIsZero()
        {
            var model = new PassiveSkillTreeModel();
            var wallet = new CurrencyWallet();
            model.RegisterNode(CreateNode("root", maxRank: 1));
            wallet.Add(CurrencyType.SkillStones, (HyperDouble)100.0);

            Assert.That(model.AllocateNode("root", wallet), Is.True);
            Assert.That(model.GetNodeRank("root"), Is.EqualTo(1));
            Assert.That(model.GetNextRankCost("root"), Is.EqualTo(HyperDouble.Zero));
            Assert.That(model.CanAllocateNode("root", wallet), Is.False);
            Assert.That(model.AllocateNode("root", wallet), Is.False);
            Assert.That(wallet.GetBalance(CurrencyType.SkillStones), Is.EqualTo((HyperDouble)90.0));
        }

        [Test]
        public void InsufficientSkillStones_DoesNotAllocateOrSpend()
        {
            var model = new PassiveSkillTreeModel();
            var wallet = new CurrencyWallet();
            model.RegisterNode(CreateNode("root", baseCost: 10.0));
            wallet.Add(CurrencyType.SkillStones, (HyperDouble)9.0);

            Assert.That(model.CanAllocateNode("root", wallet), Is.False);
            Assert.That(model.AllocateNode("root", wallet), Is.False);
            Assert.That(model.GetNodeRank("root"), Is.Zero);
            Assert.That(wallet.GetBalance(CurrencyType.SkillStones), Is.EqualTo((HyperDouble)9.0));
        }

        [Test]
        public void TotalBonuses_AggregateRanksAndRefreshAfterAllocation()
        {
            var model = new PassiveSkillTreeModel();
            var wallet = new CurrencyWallet();
            model.RegisterNode(CreateNode("mining-a", maxRank: 2, statType: PassiveStatType.MiningPower, bonusPerRank: 1.25));
            model.RegisterNode(CreateNode("mining-b", statType: PassiveStatType.MiningPower, bonusPerRank: 0.5));
            model.RegisterNode(CreateNode("fortune", statType: PassiveStatType.CosmicFortune, bonusPerRank: 3.0));
            wallet.Add(CurrencyType.SkillStones, (HyperDouble)1000.0);

            Assert.That(model.GetTotalBonus(PassiveStatType.MiningPower), Is.Zero);
            Assert.That(model.AllocateNode("mining-a", wallet), Is.True);
            Assert.That(model.AllocateNode("mining-a", wallet), Is.True);
            Assert.That(model.AllocateNode("mining-b", wallet), Is.True);
            Assert.That(model.AllocateNode("fortune", wallet), Is.True);
            Assert.That(model.GetTotalBonus(PassiveStatType.MiningPower), Is.EqualTo(3.0));
            Assert.That(model.GetTotalBonus(PassiveStatType.CosmicFortune), Is.EqualTo(3.0));
            Assert.That(model.GetTotalBonus(PassiveStatType.CriticalChance), Is.Zero);
        }

        [Test]
        public void ResetTree_RefundsAllSpentSkillStonesAndClearsRanksAndBonuses()
        {
            var model = new PassiveSkillTreeModel();
            var wallet = new CurrencyWallet();
            model.RegisterNode(CreateNode("mining", maxRank: 2, baseCost: 4.0, costScaling: 1.5, bonusPerRank: 2.0));
            model.RegisterNode(CreateNode("fortune", maxRank: 1, baseCost: 5.0, statType: PassiveStatType.CosmicFortune, bonusPerRank: 3.0));
            wallet.Add(CurrencyType.SkillStones, (HyperDouble)100.0);

            Assert.That(model.AllocateNode("mining", wallet), Is.True);
            Assert.That(model.AllocateNode("mining", wallet), Is.True);
            Assert.That(model.AllocateNode("fortune", wallet), Is.True);
            Assert.That(wallet.GetBalance(CurrencyType.SkillStones), Is.EqualTo((HyperDouble)85.0));

            model.ResetTree(wallet);

            Assert.That(wallet.GetBalance(CurrencyType.SkillStones), Is.EqualTo((HyperDouble)100.0));
            Assert.That(model.GetNodeRank("mining"), Is.Zero);
            Assert.That(model.GetNodeRank("fortune"), Is.Zero);
            Assert.That(model.GetTotalBonus(PassiveStatType.MiningPower), Is.Zero);
            Assert.That(model.GetTotalBonus(PassiveStatType.CosmicFortune), Is.Zero);
        }

        [Test]
        public void NodeDefinitions_CanBeQueriedAfterRegistration()
        {
            var model = new PassiveSkillTreeModel();
            PassiveSkillNodeDefinition definition = CreateNode("root");

            model.RegisterNode(definition);

            Assert.That(model.GetNodeDefinition("root"), Is.SameAs(definition));
            Assert.That(model.TryGetNodeDefinition("root", out PassiveSkillNodeDefinition found), Is.True);
            Assert.That(found, Is.SameAs(definition));
            Assert.That(model.GetNodeRank("root"), Is.Zero);
            Assert.That(model.GetNodeDefinition("missing"), Is.Null);
        }
    }
}
