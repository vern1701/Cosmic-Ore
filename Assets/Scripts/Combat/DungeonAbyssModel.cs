using System;
using CosmicOre.Numbers;

namespace CosmicOre.Combat
{
    public enum BiomeWeatherType
    {
        Clear,
        SolarFlare,
        VoidStorm,
        CryoFreeze,
        GravitySurge
    }

    public readonly struct BiomeWeatherModifiers
    {
        public double DpsMultiplier { get; }
        public double GoldMultiplier { get; }
        public double HazardIntensity { get; }

        public BiomeWeatherModifiers(double dpsMultiplier, double goldMultiplier, double hazardIntensity)
        {
            DpsMultiplier = dpsMultiplier;
            GoldMultiplier = goldMultiplier;
            HazardIntensity = hazardIntensity;
        }
    }

    public sealed class DungeonTierDefinition
    {
        public int Tier { get; }
        public HyperDouble EssenceReward { get; }
        public HyperDouble SkillStoneReward { get; }
        public HyperDouble ElementiumReward { get; }

        public DungeonTierDefinition(
            int tier,
            HyperDouble essenceReward,
            HyperDouble skillStoneReward,
            HyperDouble elementiumReward)
        {
            if (tier < 1)
                throw new ArgumentOutOfRangeException(nameof(tier), "Dungeon tier must be at least one.");
            if (essenceReward < HyperDouble.Zero)
                throw new ArgumentOutOfRangeException(nameof(essenceReward));
            if (skillStoneReward < HyperDouble.Zero)
                throw new ArgumentOutOfRangeException(nameof(skillStoneReward));
            if (elementiumReward < HyperDouble.Zero)
                throw new ArgumentOutOfRangeException(nameof(elementiumReward));

            Tier = tier;
            EssenceReward = essenceReward;
            SkillStoneReward = skillStoneReward;
            ElementiumReward = elementiumReward;
        }
    }

    public sealed class ActiveDungeonRun
    {
        public DungeonTierDefinition TierDefinition { get; }
        public double TimeLimitSeconds { get; }
        public double ElapsedSeconds { get; internal set; }
        public HyperDouble BossStartingHp { get; }
        public HyperDouble BossCurrentHp { get; internal set; }
        public HyperDouble DamageDealt { get; internal set; }
        public bool IsActive { get; internal set; }
        public bool WasVictorious { get; internal set; }
        public bool WasFailed { get; internal set; }

        internal ActiveDungeonRun(DungeonTierDefinition tierDefinition, double timeLimitSeconds, HyperDouble bossHp)
        {
            TierDefinition = tierDefinition;
            TimeLimitSeconds = timeLimitSeconds;
            BossStartingHp = bossHp;
            BossCurrentHp = bossHp;
            DamageDealt = HyperDouble.Zero;
            IsActive = true;
        }
    }

    public sealed class DungeonAbyssModel
    {
        public const int DungeonsUnlockFloor = 601;
        public const int AbyssUnlockFloor = 1001;
        public const string FinalBiomeName = "Omni-Core Dimension";
        public const int AbyssRewardMilestoneInterval = 5;

        private const double MaxHazardResistance = 0.90;
        private const double AbyssBaseEnemyHp = 1e15;
        private const double AbyssEnemyHpScaling = 1.75;

        public int HighestPassedFloor { get; private set; }
        public bool AreDungeonsUnlocked => HighestPassedFloor >= DungeonsUnlockFloor;
        public bool IsAbyssUnlocked => HighestPassedFloor >= AbyssUnlockFloor;
        public int HighestDungeonCleared { get; private set; }
        public ActiveDungeonRun CurrentDungeonRun { get; private set; }
        public bool IsDungeonRunActive => CurrentDungeonRun != null && CurrentDungeonRun.IsActive;
        public BiomeWeatherType CurrentWeather { get; private set; } = BiomeWeatherType.Clear;
        public BiomeWeatherModifiers ActiveWeatherModifiers => GetWeatherModifiers(CurrentWeather);
        public double DpsMultiplier => ActiveWeatherModifiers.DpsMultiplier;
        public double GoldMultiplier => ActiveWeatherModifiers.GoldMultiplier;
        public double HazardIntensity => ActiveWeatherModifiers.HazardIntensity;
        public bool IsInAbyss { get; private set; }
        public int CurrentAbyssDepth { get; private set; }
        public int HighestAbyssDepth { get; private set; }
        public HyperDouble CurrentAbyssEnemyHp { get; private set; } = HyperDouble.Zero;

        public DungeonAbyssModel(int highestPassedFloor = 0)
        {
            HighestPassedFloor = Math.Max(0, highestPassedFloor);
        }

        public void SetHighestPassedFloor(int floor)
        {
            HighestPassedFloor = Math.Max(HighestPassedFloor, Math.Max(0, floor));
        }

        public void SetWeather(BiomeWeatherType weather)
        {
            GetWeatherModifiers(weather);
            CurrentWeather = weather;
        }

        public static BiomeWeatherModifiers GetWeatherModifiers(BiomeWeatherType weather)
        {
            switch (weather)
            {
                case BiomeWeatherType.Clear:
                    return new BiomeWeatherModifiers(1.0, 1.0, 0.0);
                case BiomeWeatherType.SolarFlare:
                    return new BiomeWeatherModifiers(1.25, 1.5, 0.2);
                case BiomeWeatherType.VoidStorm:
                    return new BiomeWeatherModifiers(0.9, 1.75, 0.65);
                case BiomeWeatherType.CryoFreeze:
                    return new BiomeWeatherModifiers(0.75, 1.1, 0.4);
                case BiomeWeatherType.GravitySurge:
                    return new BiomeWeatherModifiers(1.1, 0.85, 0.8);
                default:
                    throw new ArgumentOutOfRangeException(nameof(weather));
            }
        }

        public static double CalculateEffectiveHazardPenalty(
            double rawHazardPenalty,
            double characterHazardResistancePercent)
        {
            if (double.IsNaN(rawHazardPenalty) || double.IsInfinity(rawHazardPenalty))
                throw new ArgumentOutOfRangeException(nameof(rawHazardPenalty), "Hazard penalty must be finite.");
            if (double.IsNaN(characterHazardResistancePercent) || double.IsInfinity(characterHazardResistancePercent))
                throw new ArgumentOutOfRangeException(nameof(characterHazardResistancePercent), "Hazard resistance must be finite.");

            double rawPenalty = Math.Max(0.0, Math.Min(1.0, rawHazardPenalty));
            double resistance = Math.Max(0.0, Math.Min(MaxHazardResistance, characterHazardResistancePercent));
            return Math.Max(0.0, Math.Min(1.0, rawPenalty * (1.0 - resistance)));
        }

        public DungeonTierDefinition GetDungeonTierDefinition(int dungeonTier)
        {
            if (dungeonTier < 1)
                throw new ArgumentOutOfRangeException(nameof(dungeonTier), "Dungeon tier must be at least one.");

            HyperDouble tierScale = (HyperDouble)dungeonTier;
            return new DungeonTierDefinition(
                dungeonTier,
                (HyperDouble)10.0 * tierScale,
                (HyperDouble)5.0 * tierScale,
                (HyperDouble)2.0 * tierScale);
        }

        public bool StartDungeon(int dungeonTier, double timeLimitSeconds, HyperDouble bossHp, CurrencyWallet wallet)
        {
            if (dungeonTier < 1)
                throw new ArgumentOutOfRangeException(nameof(dungeonTier), "Dungeon tier must be at least one.");
            if (double.IsNaN(timeLimitSeconds) || double.IsInfinity(timeLimitSeconds) || timeLimitSeconds <= 0.0)
                throw new ArgumentOutOfRangeException(nameof(timeLimitSeconds), "Time limit must be finite and positive.");
            if (bossHp <= HyperDouble.Zero)
                throw new ArgumentOutOfRangeException(nameof(bossHp), "Boss HP must be positive.");
            if (wallet == null)
                throw new ArgumentNullException(nameof(wallet));
            if (!AreDungeonsUnlocked || IsDungeonRunActive || !wallet.TrySpend(CurrencyType.DungeonKeys, HyperDouble.One))
                return false;

            CurrentDungeonRun = new ActiveDungeonRun(GetDungeonTierDefinition(dungeonTier), timeLimitSeconds, bossHp);
            return true;
        }

        public bool ApplyDungeonDamage(HyperDouble damage)
        {
            if (damage < HyperDouble.Zero)
                throw new ArgumentOutOfRangeException(nameof(damage), "Damage cannot be negative.");
            if (!IsDungeonRunActive || damage.IsZero)
                return false;

            CurrentDungeonRun.DamageDealt += damage;
            CurrentDungeonRun.BossCurrentHp -= damage;
            if (CurrentDungeonRun.BossCurrentHp < HyperDouble.Zero)
                CurrentDungeonRun.BossCurrentHp = HyperDouble.Zero;
            return true;
        }

        public void TickDungeon(double deltaSeconds, CurrencyWallet wallet)
        {
            if (double.IsNaN(deltaSeconds) || double.IsInfinity(deltaSeconds) || deltaSeconds < 0.0)
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), "Elapsed time must be finite and nonnegative.");
            if (wallet == null)
                throw new ArgumentNullException(nameof(wallet));
            if (!IsDungeonRunActive)
                return;

            ActiveDungeonRun run = CurrentDungeonRun;
            if (run.BossCurrentHp <= HyperDouble.Zero && run.ElapsedSeconds < run.TimeLimitSeconds)
            {
                wallet.Add(CurrencyType.Essences, run.TierDefinition.EssenceReward);
                wallet.Add(CurrencyType.SkillStones, run.TierDefinition.SkillStoneReward);
                wallet.Add(CurrencyType.Elementium, run.TierDefinition.ElementiumReward);
                HighestDungeonCleared = Math.Max(HighestDungeonCleared, run.TierDefinition.Tier);
                run.WasVictorious = true;
                run.IsActive = false;
                return;
            }

            run.ElapsedSeconds += deltaSeconds;
            if (run.ElapsedSeconds >= run.TimeLimitSeconds)
            {
                run.IsActive = false;
                run.WasFailed = true;
            }
        }

        public bool EnterAbyss(CurrencyWallet wallet)
        {
            if (wallet == null)
                throw new ArgumentNullException(nameof(wallet));
            if (!IsAbyssUnlocked || IsInAbyss || !wallet.TrySpend(CurrencyType.AbyssKeys, HyperDouble.One))
                return false;

            IsInAbyss = true;
            CurrentAbyssDepth = 1;
            HighestAbyssDepth = Math.Max(HighestAbyssDepth, CurrentAbyssDepth);
            CurrentAbyssEnemyHp = CalculateAbyssEnemyHp(CurrentAbyssDepth);
            return true;
        }

        public bool AdvanceAbyssDepth(CurrencyWallet wallet)
        {
            if (wallet == null)
                throw new ArgumentNullException(nameof(wallet));
            if (!IsInAbyss)
                return false;
            if (CurrentAbyssDepth == int.MaxValue)
                throw new OverflowException("The maximum Abyss depth has been reached.");

            CurrentAbyssDepth++;
            HighestAbyssDepth = Math.Max(HighestAbyssDepth, CurrentAbyssDepth);
            CurrentAbyssEnemyHp = CalculateAbyssEnemyHp(CurrentAbyssDepth);
            if (CurrentAbyssDepth % AbyssRewardMilestoneInterval == 0)
            {
                HyperDouble depthScale = (HyperDouble)CurrentAbyssDepth;
                wallet.Add(CurrencyType.CosmicShards, (HyperDouble)10.0 * depthScale);
                wallet.Add(CurrencyType.Essences, (HyperDouble)2.0 * depthScale);
            }

            return true;
        }

        public void ExitAbyss()
        {
            IsInAbyss = false;
            CurrentAbyssDepth = 0;
            CurrentAbyssEnemyHp = HyperDouble.Zero;
        }

        public void RestoreState(int highestPassedFloor, int highestDungeonCleared, BiomeWeatherType currentWeather,
            bool isInAbyss, int currentAbyssDepth, int highestAbyssDepth, HyperDouble currentAbyssEnemyHp,
            ActiveDungeonRun currentDungeonRun)
        {
            HighestPassedFloor = Math.Max(0, highestPassedFloor);
            HighestDungeonCleared = Math.Max(0, highestDungeonCleared);
            CurrentWeather = Enum.IsDefined(typeof(BiomeWeatherType), currentWeather) ? currentWeather : BiomeWeatherType.Clear;
            IsInAbyss = isInAbyss && currentAbyssDepth > 0;
            CurrentAbyssDepth = IsInAbyss ? currentAbyssDepth : 0;
            HighestAbyssDepth = Math.Max(Math.Max(0, highestAbyssDepth), CurrentAbyssDepth);
            CurrentAbyssEnemyHp = IsInAbyss && currentAbyssEnemyHp > HyperDouble.Zero
                ? currentAbyssEnemyHp
                : HyperDouble.Zero;
            CurrentDungeonRun = currentDungeonRun;
        }

        private static HyperDouble CalculateAbyssEnemyHp(int depth)
        {
            HyperDouble scale = IntegerPower((HyperDouble)AbyssEnemyHpScaling, depth);
            return (HyperDouble)AbyssBaseEnemyHp * scale;
        }

        private static HyperDouble IntegerPower(HyperDouble value, int exponent)
        {
            HyperDouble result = HyperDouble.One;
            HyperDouble factor = value;
            while (exponent > 0)
            {
                if ((exponent & 1) != 0)
                    result *= factor;
                exponent >>= 1;
                if (exponent > 0)
                    factor *= factor;
            }

            return result;
        }
    }
}
