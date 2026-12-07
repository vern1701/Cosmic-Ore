using NUnit.Framework;
using CosmicOre.Numbers;
namespace CosmicOre.Tests.EditMode
{
    public class ActiveSkillTests
    {
        [Test]
        public void PowerStrike_Deals25xClickDamage_AndEntersCooldown()
        {
            var session = new CosmicOreSession(seed: 42);
            session.BaseUnarmedClickDamage = (HyperDouble)0.1;
            session.SyncStatsFromPickaxes();
            HyperDouble startHp = session.Mining.CurrentOreHp;
            HyperDouble expectedDamage = session.Mining.EffectiveClickDamage * (HyperDouble)25.0;
            bool activated = session.TryActivateSkill(ActiveSkillId.PowerStrike);
            Assert.IsTrue(activated);
            Assert.IsFalse(session.Skills.GetSkill(ActiveSkillId.PowerStrike).IsReady);
            Assert.AreEqual(30.0, session.Skills.GetSkill(ActiveSkillId.PowerStrike).RemainingCooldown, 1e-6);
            Assert.AreEqual(startHp - expectedDamage, session.Mining.CurrentOreHp);
            Assert.IsFalse(session.TryActivateSkill(ActiveSkillId.PowerStrike));
        }
        [Test]
        public void CriticalSurge_Adds50PercentCritChance_UntilDurationExpires()
        {
            var session = new CosmicOreSession(seed: 42);
            double baseCrit = session.Mining.EffectiveCritChance;
            Assert.IsTrue(session.TryActivateSkill(ActiveSkillId.CriticalSurge));
            Assert.AreEqual(baseCrit + 0.50, session.Mining.EffectiveCritChance, 1e-6);
            session.TickSkills(15.5);
            Assert.IsFalse(session.Skills.GetSkill(ActiveSkillId.CriticalSurge).IsActive);
            Assert.AreEqual(baseCrit, session.Mining.EffectiveCritChance, 1e-6);
            Assert.IsFalse(session.Skills.GetSkill(ActiveSkillId.CriticalSurge).IsReady);
            session.TickSkills(45.0);
            Assert.IsTrue(session.Skills.GetSkill(ActiveSkillId.CriticalSurge).IsReady);
        }
        [Test]
        public void Overdrive_DoublesClickAndDpsDamage_WhileActive()
        {
            var session = new CosmicOreSession(seed: 42);
            session.Wallet.Add(CurrencyType.Gold, (HyperDouble)1000.0);
            session.Pickaxes.TryBuy(1, BulkBuyMode.X1);
            HyperDouble normalClick = session.Mining.EffectiveClickDamage;
            HyperDouble normalDps = session.Mining.EffectiveDps;
            Assert.IsTrue(session.TryActivateSkill(ActiveSkillId.Overdrive));
            Assert.AreEqual(normalClick * (HyperDouble)2.0, session.Mining.EffectiveClickDamage);
            Assert.AreEqual(normalDps * (HyperDouble)2.0, session.Mining.EffectiveDps);
            session.TickSkills(20.5);
            Assert.AreEqual(normalClick, session.Mining.EffectiveClickDamage);
            Assert.AreEqual(normalDps, session.Mining.EffectiveDps);
        }
        [Test]
        public void GoldRush_DoublesGoldMultiplier_WhileActive()
        {
            var session = new CosmicOreSession(seed: 42);
            HyperDouble normalGoldMult = session.Mining.GoldMultiplier;
            Assert.IsTrue(session.TryActivateSkill(ActiveSkillId.GoldRush));
            Assert.AreEqual(normalGoldMult * (HyperDouble)2.0, session.Mining.GoldMultiplier);
            session.TickSkills(20.5);
            Assert.AreEqual(normalGoldMult, session.Mining.GoldMultiplier);
        }
        [Test]
        public void Awakening_ResetsAllSkillTimersAndCooldowns()
        {
            var session = new CosmicOreSession(seed: 42);
            session.TryActivateSkill(ActiveSkillId.PowerStrike);
            session.TryActivateSkill(ActiveSkillId.Overdrive);
            Assert.IsFalse(session.Skills.GetSkill(ActiveSkillId.PowerStrike).IsReady);
            Assert.IsTrue(session.Skills.GetSkill(ActiveSkillId.Overdrive).IsActive);
            Assert.IsTrue(session.TryAwaken(HyperDouble.Zero));
            Assert.IsTrue(session.Skills.GetSkill(ActiveSkillId.PowerStrike).IsReady);
            Assert.IsTrue(session.Skills.GetSkill(ActiveSkillId.Overdrive).IsReady);
        }
    }
}
