using CosmicOre.Combat;
using CosmicOre.Numbers;
using CosmicOre.Progression;
using NUnit.Framework;

namespace CosmicOre.Tests.EditMode
{
    public class DungeonAbyssTests
    {
        [Test]
        public void UnlockGates_OpenAtFloor601AndFloor1001()
        {
            var model = new DungeonAbyssModel(DungeonAbyssModel.DungeonsUnlockFloor - 1);

            Assert.That(DungeonAbyssModel.DungeonsUnlockFloor, Is.EqualTo(601));
            Assert.That(DungeonAbyssModel.AbyssUnlockFloor, Is.EqualTo(1001));
            Assert.That(model.AreDungeonsUnlocked, Is.False);
            Assert.That(model.IsAbyssUnlocked, Is.False);

            model.SetHighestPassedFloor(601);
            Assert.That(model.AreDungeonsUnlocked, Is.True);
            Assert.That(model.IsAbyssUnlocked, Is.False);

            model.SetHighestPassedFloor(1000);
            Assert.That(model.IsAbyssUnlocked, Is.False);
            model.SetHighestPassedFloor(1001);
            Assert.That(model.IsAbyssUnlocked, Is.True);
            Assert.That(DungeonAbyssModel.FinalBiomeName, Is.EqualTo("Omni-Core Dimension"));
        }

        [Test]
        public void WeatherTypesExposeActiveModifiers()
        {
            var model = new DungeonAbyssModel();
            model.SetWeather(BiomeWeatherType.SolarFlare);

            Assert.That(model.DpsMultiplier, Is.EqualTo(1.25));
            Assert.That(model.GoldMultiplier, Is.EqualTo(1.5));
            Assert.That(model.HazardIntensity, Is.EqualTo(0.2));

            model.SetWeather(BiomeWeatherType.VoidStorm);
            Assert.That(model.ActiveWeatherModifiers.DpsMultiplier, Is.EqualTo(0.9));
            Assert.That(model.GoldMultiplier, Is.EqualTo(1.75));
            Assert.That(model.HazardIntensity, Is.EqualTo(0.65));

            model.SetWeather(BiomeWeatherType.CryoFreeze);
            Assert.That(model.DpsMultiplier, Is.EqualTo(0.75));
            Assert.That(model.GoldMultiplier, Is.EqualTo(1.1));
            Assert.That(model.HazardIntensity, Is.EqualTo(0.4));

            model.SetWeather(BiomeWeatherType.GravitySurge);
            Assert.That(model.DpsMultiplier, Is.EqualTo(1.1));
            Assert.That(model.GoldMultiplier, Is.EqualTo(0.85));
            Assert.That(model.HazardIntensity, Is.EqualTo(0.8));

            model.SetWeather(BiomeWeatherType.Clear);
            Assert.That(model.DpsMultiplier, Is.EqualTo(1.0));
            Assert.That(model.GoldMultiplier, Is.EqualTo(1.0));
            Assert.That(model.HazardIntensity, Is.Zero);
        }

        [Test]
        public void HazardPenaltyUsesCharacterResistanceAndCapsAtNinetyPercent()
        {
            var character = new CharacterProgressionModel();
            character.AddXp((HyperDouble)100000.0);
            Assert.That(character.AllocateAttribute(CharacterAttribute.HazardResistance, 60), Is.True);

            double resistance = character.GetHazardResistancePercent();
            Assert.That(resistance, Is.EqualTo(0.90).Within(1e-9));
            Assert.That(DungeonAbyssModel.CalculateEffectiveHazardPenalty(0.8, resistance), Is.EqualTo(0.08).Within(1e-12));
            Assert.That(DungeonAbyssModel.CalculateEffectiveHazardPenalty(0.8, 1.0), Is.EqualTo(0.08).Within(1e-12));
            Assert.That(DungeonAbyssModel.CalculateEffectiveHazardPenalty(-0.2, 0.0), Is.Zero);
            Assert.That(DungeonAbyssModel.CalculateEffectiveHazardPenalty(1.5, 0.0), Is.EqualTo(1.0));
        }

        [Test]
        public void StartDungeonRequiresUnlockAndConsumesOneDungeonKey()
        {
            var locked = new DungeonAbyssModel(DungeonAbyssModel.DungeonsUnlockFloor - 1);
            var wallet = new CurrencyWallet();
            wallet.Add(CurrencyType.DungeonKeys, (HyperDouble)2.0);

            Assert.That(locked.StartDungeon(1, 60.0, (HyperDouble)100.0, wallet), Is.False);
            Assert.That(wallet.GetBalance(CurrencyType.DungeonKeys), Is.EqualTo((HyperDouble)2.0));

            locked.SetHighestPassedFloor(DungeonAbyssModel.DungeonsUnlockFloor);
            Assert.That(locked.StartDungeon(2, 60.0, (HyperDouble)100.0, wallet), Is.True);
            Assert.That(wallet.GetBalance(CurrencyType.DungeonKeys), Is.EqualTo(HyperDouble.One));
            Assert.That(locked.IsDungeonRunActive, Is.True);
            Assert.That(locked.StartDungeon(2, 60.0, (HyperDouble)100.0, wallet), Is.False);
            Assert.That(wallet.GetBalance(CurrencyType.DungeonKeys), Is.EqualTo(HyperDouble.One));
        }

        [Test]
        public void DungeonVictoryBeforeTimeoutAwardsTierScaledRewards()
        {
            var model = new DungeonAbyssModel(DungeonAbyssModel.DungeonsUnlockFloor);
            var wallet = new CurrencyWallet();
            wallet.Add(CurrencyType.DungeonKeys, HyperDouble.One);

            Assert.That(model.StartDungeon(3, 30.0, (HyperDouble)100.0, wallet), Is.True);
            Assert.That(model.ApplyDungeonDamage((HyperDouble)60.0), Is.True);
            Assert.That(model.ApplyDungeonDamage((HyperDouble)50.0), Is.True);
            Assert.That(model.CurrentDungeonRun.DamageDealt, Is.EqualTo((HyperDouble)110.0));
            Assert.That(model.CurrentDungeonRun.BossCurrentHp, Is.EqualTo(HyperDouble.Zero));

            model.TickDungeon(29.0, wallet);

            Assert.That(model.CurrentDungeonRun.WasVictorious, Is.True);
            Assert.That(model.CurrentDungeonRun.WasFailed, Is.False);
            Assert.That(model.IsDungeonRunActive, Is.False);
            Assert.That(model.HighestDungeonCleared, Is.EqualTo(3));
            Assert.That(wallet.GetBalance(CurrencyType.Essences), Is.EqualTo((HyperDouble)30.0));
            Assert.That(wallet.GetBalance(CurrencyType.SkillStones), Is.EqualTo((HyperDouble)15.0));
            Assert.That(wallet.GetBalance(CurrencyType.Elementium), Is.EqualTo((HyperDouble)6.0));
        }

        [Test]
        public void DungeonTimeoutEndsRunWithoutRewards()
        {
            var model = new DungeonAbyssModel(DungeonAbyssModel.DungeonsUnlockFloor);
            var wallet = new CurrencyWallet();
            wallet.Add(CurrencyType.DungeonKeys, HyperDouble.One);
            Assert.That(model.StartDungeon(1, 10.0, (HyperDouble)100.0, wallet), Is.True);

            model.ApplyDungeonDamage((HyperDouble)99.0);
            model.TickDungeon(10.0, wallet);

            Assert.That(model.CurrentDungeonRun.WasFailed, Is.True);
            Assert.That(model.CurrentDungeonRun.WasVictorious, Is.False);
            Assert.That(model.IsDungeonRunActive, Is.False);
            Assert.That(model.HighestDungeonCleared, Is.Zero);
            Assert.That(wallet.GetBalance(CurrencyType.Essences), Is.EqualTo(HyperDouble.Zero));
            Assert.That(wallet.GetBalance(CurrencyType.SkillStones), Is.EqualTo(HyperDouble.Zero));
            Assert.That(wallet.GetBalance(CurrencyType.Elementium), Is.EqualTo(HyperDouble.Zero));
        }

        [Test]
        public void AbyssEntryConsumesKeyAndDepthEscalationAwardsMilestones()
        {
            var model = new DungeonAbyssModel(DungeonAbyssModel.AbyssUnlockFloor - 1);
            var wallet = new CurrencyWallet();
            wallet.Add(CurrencyType.AbyssKeys, (HyperDouble)2.0);

            Assert.That(model.EnterAbyss(wallet), Is.False);
            Assert.That(wallet.GetBalance(CurrencyType.AbyssKeys), Is.EqualTo((HyperDouble)2.0));

            model.SetHighestPassedFloor(DungeonAbyssModel.AbyssUnlockFloor);
            Assert.That(model.EnterAbyss(wallet), Is.True);
            Assert.That(model.IsInAbyss, Is.True);
            Assert.That(model.CurrentAbyssDepth, Is.EqualTo(1));
            Assert.That(model.HighestAbyssDepth, Is.EqualTo(1));
            Assert.That(wallet.GetBalance(CurrencyType.AbyssKeys), Is.EqualTo(HyperDouble.One));

            HyperDouble depthOneHp = model.CurrentAbyssEnemyHp;
            for (int i = 0; i < 4; i++)
                Assert.That(model.AdvanceAbyssDepth(wallet), Is.True);

            Assert.That(model.CurrentAbyssDepth, Is.EqualTo(5));
            Assert.That(model.HighestAbyssDepth, Is.EqualTo(5));
            HyperDouble expectedDepthFiveHp = depthOneHp * (HyperDouble)1.75 * (HyperDouble)1.75 * (HyperDouble)1.75 * (HyperDouble)1.75;
            Assert.That(model.CurrentAbyssEnemyHp.Exponent, Is.EqualTo(expectedDepthFiveHp.Exponent));
            Assert.That(model.CurrentAbyssEnemyHp.Mantissa, Is.EqualTo(expectedDepthFiveHp.Mantissa).Within(1e-12));
            Assert.That(wallet.GetBalance(CurrencyType.CosmicShards), Is.EqualTo((HyperDouble)50.0));
            Assert.That(wallet.GetBalance(CurrencyType.Essences), Is.EqualTo((HyperDouble)10.0));

            for (int i = 0; i < 5; i++)
                model.AdvanceAbyssDepth(wallet);
            Assert.That(model.CurrentAbyssDepth, Is.EqualTo(10));
            Assert.That(model.HighestAbyssDepth, Is.EqualTo(10));
            Assert.That(wallet.GetBalance(CurrencyType.CosmicShards), Is.EqualTo((HyperDouble)150.0));
            Assert.That(wallet.GetBalance(CurrencyType.Essences), Is.EqualTo((HyperDouble)30.0));

            model.ExitAbyss();
            Assert.That(model.IsInAbyss, Is.False);
            Assert.That(model.CurrentAbyssDepth, Is.Zero);
            Assert.That(model.CurrentAbyssEnemyHp, Is.EqualTo(HyperDouble.Zero));
            Assert.That(model.HighestAbyssDepth, Is.EqualTo(10));
            Assert.That(model.AdvanceAbyssDepth(wallet), Is.False);
        }
    }
}
