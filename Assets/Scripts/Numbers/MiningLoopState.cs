using System;

namespace CosmicOre.Numbers
{
    /// <summary>
    /// Core Phase 3/4 Local Orbit mining state backed by HyperDouble.
    /// Manages standard floors with one ore, 0.5x-1.5x variable Gold drops,
    /// 30-second timed bosses every 10th floor, shielded bosses every 100th floor,
    /// per-click Taskium rewards, dual-precision HyperDouble floor tracking, and Blessing modifier hooks.
    /// </summary>
    public class MiningLoopState
    {
        public const int OresPerStandardFloor = 1;
        public const double BaseBossTimerSeconds = 30.0;
        public const double DefaultShieldRatio = 0.60; // 60% bonus shield HP on every 100th floor

        private readonly CurrencyWallet _wallet;
        private readonly Random _rng;

        // Core Floor & Rock Progress (HyperDouble primary + int compatibility)
        public HyperDouble ExactCurrentFloor { get; private set; }
        public HyperDouble ExactHighestUnlockedFloor { get; private set; }
        public int CurrentFloor => ToSafeIntFloor(ExactCurrentFloor);
        public int HighestUnlockedFloor => ToSafeIntFloor(ExactHighestUnlockedFloor);
        public int RocksBrokenOnFloor { get; private set; }
        public bool AutoAdvance { get; set; }

        // Current Ore State
        public HyperDouble CurrentOreMaxHp { get; private set; }
        public HyperDouble CurrentOreHp { get; private set; }
        public HyperDouble CurrentShieldMaxHp { get; private set; }
        public HyperDouble CurrentShieldHp { get; private set; }

        // Boss Timer State
        public double BossTimerRemaining { get; private set; }
        public double BossTimerMax { get; private set; }

        // Base Stats (Floor 1 = 10 HP, 1 Click Damage, 2 Gold, 1 Cosmic Shard, 1 Taskium/click)
        public HyperDouble BaseClickDamage { get; set; }
        public HyperDouble BaseDps { get; set; }
        public HyperDouble BaseTaskiumPerClick { get; set; }

        // Blessing & Active Buff Hooks
        public double BossTimerExtensionSeconds { get; set; }
        public HyperDouble ClickDamageMultiplier { get; set; }
        public HyperDouble DpsMultiplier { get; set; }
        public HyperDouble GoldMultiplier { get; set; }
        public double GoldCrystalDurationExtensionSeconds { get; set; }
        public double ExtraFloorSkipChance { get; set; } // 0.0 to 1.0 (e.g., 0.15 = 15% chance)
        public double ShieldHpRatio { get; set; }
        public double BaseCritChance { get; set; }
        public double BonusCritChance { get; set; }
        public double EffectiveCritChance
        {
            get
            {
                double chance = BaseCritChance + BonusCritChance;
                if (double.IsNaN(chance)) return 0.0;
                return Math.Max(0.0, Math.Min(1.0, chance));
            }
        }
        public double BaseCritMultiplier { get; set; }
        public double BonusCritMultiplier { get; set; }
        public double EffectiveCritMultiplier => Math.Max(1.0, BaseCritMultiplier + BonusCritMultiplier);
        public double DpsToClickDamageRatio { get; set; }

        // Events for UI & Systems
        public event Action OnOreDamaged;
        public event Action<HyperDouble, HyperDouble> OnOreBroken; // (goldDropped, shardsDropped)
        public event Action<HyperDouble, HyperDouble, bool> OnOreDefeated;
        public event Action<int> OnFloorChanged;
        public event Action<int> OnMilestoneBossDefeated; // Fired on every 100th floor boss kill
        public event Action<int> OnBossTimedOut;
        public event Action<HyperDouble, bool> OnClickProcessed;

        public bool IsBossFloor => IsMultipleOfFloor(ExactCurrentFloor, 10);
        public bool IsShieldedBossFloor => IsMultipleOfFloor(ExactCurrentFloor, 100);
        public int RocksRequiredForFloor => IsBossFloor ? 1 : OresPerStandardFloor;
        public bool HasActiveShield => CurrentShieldHp > HyperDouble.Zero;

        public HyperDouble EffectiveClickDamage => (BaseClickDamage * ClickDamageMultiplier) + (EffectiveDps * (HyperDouble)DpsToClickDamageRatio);
        public HyperDouble EffectiveDps => BaseDps * DpsMultiplier;

        public MiningLoopState(CurrencyWallet wallet, int seed = 12345)
        {
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _rng = new Random(seed);

            ExactCurrentFloor = (HyperDouble)1.0;
            ExactHighestUnlockedFloor = (HyperDouble)1.0;
            RocksBrokenOnFloor = 0;
            AutoAdvance = true;

            BaseClickDamage = (HyperDouble)1.0;
            BaseDps = HyperDouble.Zero;
            BaseTaskiumPerClick = (HyperDouble)1.0;

            BossTimerExtensionSeconds = 0.0;
            ClickDamageMultiplier = (HyperDouble)1.0;
            DpsMultiplier = (HyperDouble)1.0;
            GoldMultiplier = (HyperDouble)1.0;
            GoldCrystalDurationExtensionSeconds = 0.0;
            ExtraFloorSkipChance = 0.0;
            ShieldHpRatio = DefaultShieldRatio;
            BaseCritChance = 0.05;
            BonusCritChance = 0.0;
            BaseCritMultiplier = 5.0;
            BonusCritMultiplier = 0.0;
            DpsToClickDamageRatio = 0.0;

            SpawnCurrentOre();
        }

        /// <summary>
        /// Processes a manual, in-game auto, or external auto-clicker hit.
        /// Awards Taskium per click and applies click damage with overkill carryover.
        /// </summary>
        public void ProcessClick(double? fixedGoldVariance = null, double? fixedSkipRoll = null, double? fixedCritRoll = null)
        {
            if (BaseTaskiumPerClick > HyperDouble.Zero)
            {
                _wallet.Add(CurrencyType.Taskium, BaseTaskiumPerClick);
            }

            bool isCrit = (fixedCritRoll ?? _rng.NextDouble()) < EffectiveCritChance;
            HyperDouble damage = EffectiveClickDamage;
            if (isCrit)
            {
                damage *= (HyperDouble)EffectiveCritMultiplier;
            }

            OnClickProcessed?.Invoke(damage, isCrit);
            ApplyDamage(damage, fixedGoldVariance, fixedSkipRoll);
        }

        /// <summary>
        /// Advances passive DPS and boss countdown timers by deltaTime seconds.
        /// </summary>
        public void Tick(double deltaTime, double? fixedGoldVariance = null, double? fixedSkipRoll = null)
        {
            if (deltaTime <= 0.0) return;

            if (IsBossFloor && BossTimerRemaining > 0.0)
            {
                BossTimerRemaining -= deltaTime;
                if (BossTimerRemaining <= 0.0)
                {
                    HandleBossTimeout();
                    return;
                }
            }

            HyperDouble dps = EffectiveDps;
            if (dps > HyperDouble.Zero)
            {
                HyperDouble tickDamage = dps * (HyperDouble)deltaTime;
                ApplyDamage(tickDamage, fixedGoldVariance, fixedSkipRoll);
            }
        }

        /// <summary>
        /// Applies damage to shield first, then ore HP, carrying overkill onto newly spawned ores.
        /// </summary>
        public void ApplyDamage(HyperDouble damage, double? fixedGoldVariance = null, double? fixedSkipRoll = null)
        {
            if (damage <= HyperDouble.Zero) return;

            HyperDouble remainingDamage = damage;
            int safetyBreaks = 0;

            while (remainingDamage > HyperDouble.Zero && safetyBreaks < 1000)
            {
                // 1. Absorb damage with Shield first on 100th-floor bosses
                if (CurrentShieldHp > HyperDouble.Zero)
                {
                    if (remainingDamage >= CurrentShieldHp)
                    {
                        remainingDamage -= CurrentShieldHp;
                        CurrentShieldHp = HyperDouble.Zero;
                    }
                    else
                    {
                        CurrentShieldHp -= remainingDamage;
                        remainingDamage = HyperDouble.Zero;
                        OnOreDamaged?.Invoke();
                        break;
                    }
                }

                // 2. Apply remaining damage to Ore HP
                if (remainingDamage >= CurrentOreHp)
                {
                    remainingDamage -= CurrentOreHp;
                    CurrentOreHp = HyperDouble.Zero;
                    HandleOreBroken(fixedGoldVariance, fixedSkipRoll);
                    safetyBreaks++;

                    // Boss floors reset timer per boss; stop overkill across boss boundaries
                    if (IsBossFloor)
                    {
                        break;
                    }
                }
                else
                {
                    CurrentOreHp -= remainingDamage;
                    remainingDamage = HyperDouble.Zero;
                    OnOreDamaged?.Invoke();
                }
            }
        }
        public void SetFloor(int floor)
        {
            SetExactFloor((HyperDouble)Math.Max(1, floor));
        }

        public void SetExactFloor(HyperDouble floor)
        {
            if (floor < (HyperDouble)1.0) floor = (HyperDouble)1.0;
            if (floor > ExactHighestUnlockedFloor) floor = ExactHighestUnlockedFloor;

            ExactCurrentFloor = floor;
            RocksBrokenOnFloor = 0;
            SpawnCurrentOre();
            OnFloorChanged?.Invoke(CurrentFloor);
        }
        public void RestoreState(
            HyperDouble exactCurrentFloor,
            HyperDouble exactHighestUnlockedFloor,
            int rocksBrokenOnFloor,
            bool autoAdvance,
            HyperDouble currentOreMaxHp,
            HyperDouble currentOreHp,
            HyperDouble currentShieldMaxHp,
            HyperDouble currentShieldHp,
            double bossTimerRemaining,
            double bossTimerMax)
        {
            ExactCurrentFloor = exactCurrentFloor < (HyperDouble)1.0 ? (HyperDouble)1.0 : exactCurrentFloor;
            ExactHighestUnlockedFloor = exactHighestUnlockedFloor < ExactCurrentFloor ? ExactCurrentFloor : exactHighestUnlockedFloor;
            RocksBrokenOnFloor = Math.Max(0, rocksBrokenOnFloor);
            AutoAdvance = autoAdvance;

            CurrentOreMaxHp = currentOreMaxHp > HyperDouble.Zero ? currentOreMaxHp : CalculateOreMaxHp(ExactCurrentFloor);
            CurrentOreHp = currentOreHp < HyperDouble.Zero ? HyperDouble.Zero : currentOreHp;
            CurrentShieldMaxHp = currentShieldMaxHp < HyperDouble.Zero ? HyperDouble.Zero : currentShieldMaxHp;
            CurrentShieldHp = currentShieldHp < HyperDouble.Zero ? HyperDouble.Zero : currentShieldHp;

            BossTimerRemaining = Math.Max(0.0, bossTimerRemaining);
            BossTimerMax = Math.Max(0.0, bossTimerMax);
            OnFloorChanged?.Invoke(CurrentFloor);
        }

        public HyperDouble CalculateOreMaxHp(int floor) => CalculateOreMaxHp((HyperDouble)floor);

        public HyperDouble CalculateOreMaxHp(HyperDouble floor)
        {
            // Floor 1 = 10 HP, scaling by 1.55x per floor; Boss floors (every 10th) have 5x HP
            HyperDouble exponent = floor - (HyperDouble)1.0;
            HyperDouble baseHp = (HyperDouble)10.0 * PowBase(1.55, exponent);
            if (IsMultipleOfFloor(floor, 10))
            {
                baseHp *= (HyperDouble)5.0;
            }
            return baseHp;
        }

        public HyperDouble CalculateBaseGoldDrop(int floor) => CalculateBaseGoldDrop((HyperDouble)floor);

        public HyperDouble CalculateBaseGoldDrop(HyperDouble floor)
        {
            // Floor 1 = 2 Gold base, scaling by 1.40x per floor; Boss floors drop 3x base Gold
            HyperDouble exponent = floor - (HyperDouble)1.0;
            HyperDouble baseGold = (HyperDouble)2.0 * PowBase(1.40, exponent);
            if (IsMultipleOfFloor(floor, 10))
            {
                baseGold *= (HyperDouble)3.0;
            }
            return baseGold * GoldMultiplier;
        }

        public HyperDouble CalculateCosmicShardDrop(int floor) => CalculateCosmicShardDrop((HyperDouble)floor);

        public HyperDouble CalculateCosmicShardDrop(HyperDouble floor)
        {
            // 1 Cosmic Shard per standard ore break; Boss floors drop 5 Shards, 100th-floor bosses drop 25 Shards
            if (IsMultipleOfFloor(floor, 100)) return (HyperDouble)25.0;
            if (IsMultipleOfFloor(floor, 10)) return (HyperDouble)5.0;
            return (HyperDouble)1.0;
        }

        private void HandleOreBroken(double? fixedGoldVariance, double? fixedSkipRoll)
        {
            int defeatedFloor = CurrentFloor;
            HyperDouble exactDefeatedFloor = ExactCurrentFloor;
            bool wasBoss = IsBossFloor;
            bool wasShieldedBoss = IsShieldedBossFloor;

            // Variable Gold drop between 0.5x and 1.5x
            double variance = fixedGoldVariance ?? (0.5 + _rng.NextDouble());
            HyperDouble goldDropped = CalculateBaseGoldDrop(exactDefeatedFloor) * (HyperDouble)variance;
            HyperDouble shardsDropped = CalculateCosmicShardDrop(exactDefeatedFloor);

            _wallet.Add(CurrencyType.Gold, goldDropped);
            _wallet.Add(CurrencyType.CosmicShards, shardsDropped);
            OnOreBroken?.Invoke(goldDropped, shardsDropped);
            OnOreDefeated?.Invoke(goldDropped > HyperDouble.Zero ? goldDropped : HyperDouble.Zero,
                shardsDropped > HyperDouble.Zero ? shardsDropped : HyperDouble.Zero, wasBoss);

            RocksBrokenOnFloor++;

            if (RocksBrokenOnFloor >= RocksRequiredForFloor)
            {
                if (wasShieldedBoss)
                {
                    OnMilestoneBossDefeated?.Invoke(defeatedFloor);
                }

                if (AutoAdvance)
                {
                    int floorsToAdvance = 1;
                    if (ExtraFloorSkipChance > 0.0)
                    {
                        double roll = fixedSkipRoll ?? _rng.NextDouble();
                        if (roll < ExtraFloorSkipChance)
                        {
                            floorsToAdvance++;
                        }
                    }

                    ExactCurrentFloor += (HyperDouble)floorsToAdvance;
                    if (ExactCurrentFloor.Exponent < 15)
                    {
                        double snapped = Math.Round(ExactCurrentFloor.Mantissa * Math.Pow(10.0, (long)ExactCurrentFloor.Exponent));
                        ExactCurrentFloor = (HyperDouble)snapped;
                    }
                    if (ExactCurrentFloor > ExactHighestUnlockedFloor)
                    {
                        ExactHighestUnlockedFloor = ExactCurrentFloor;
                    }

                    {
                        // Farming sweet-spot floor
                        RocksBrokenOnFloor = 0;

                }
                }
            }

            SpawnCurrentOre();
        }
                private void HandleBossTimeout()
        {
            int failedFloor = CurrentFloor;
            AutoAdvance = false;
            if (ExactCurrentFloor > (HyperDouble)1.0)
            {
                ExactCurrentFloor -= (HyperDouble)1.0;
                if (ExactCurrentFloor.Exponent < 15)
                {
                    double snapped = Math.Round(ExactCurrentFloor.Mantissa * Math.Pow(10.0, (long)ExactCurrentFloor.Exponent));
                    ExactCurrentFloor = (HyperDouble)snapped;
                }
            }
            RocksBrokenOnFloor = 0;
            SpawnCurrentOre();
            OnBossTimedOut?.Invoke(failedFloor);
            OnFloorChanged?.Invoke(CurrentFloor);
        }

        private void SpawnCurrentOre()
        {
            CurrentOreMaxHp = CalculateOreMaxHp(ExactCurrentFloor);
            CurrentOreHp = CurrentOreMaxHp;

            if (IsShieldedBossFloor)
            {
                CurrentShieldMaxHp = CurrentOreMaxHp * (HyperDouble)ShieldHpRatio;
                CurrentShieldHp = CurrentShieldMaxHp;
            }
            else
            {
                CurrentShieldMaxHp = HyperDouble.Zero;
                CurrentShieldHp = HyperDouble.Zero;
            }

            if (IsBossFloor)
            {
                BossTimerMax = BaseBossTimerSeconds + BossTimerExtensionSeconds;
                BossTimerRemaining = BossTimerMax;
            }
            else
            {
                BossTimerMax = 0.0;
                BossTimerRemaining = 0.0;
            }
        }

        private static bool IsMultipleOfFloor(HyperDouble floor, int divisor)
        {
            if (floor <= HyperDouble.Zero || divisor <= 0) return false;
            // Astronomical floors (>= 1e15) have >= 15 trailing zeros, so every integer step is divisible by 10 and 100
            if (floor.Exponent >= 15) return true;
            long exact = (long)Math.Round(floor.Mantissa * Math.Pow(10.0, (long)floor.Exponent));
            return exact > 0 && exact % divisor == 0;
        }

        private static int ToSafeIntFloor(HyperDouble floor)
        {
            if (floor <= HyperDouble.Zero) return 0;
            if (floor.Exponent >= 10) return int.MaxValue;
            double val = floor.Mantissa * Math.Pow(10.0, (long)floor.Exponent);
            return val >= int.MaxValue ? int.MaxValue : (int)Math.Round(val);
        }

        private static HyperDouble PowBase(double baseValue, HyperDouble exponent)
        {
            if (exponent <= HyperDouble.Zero) return (HyperDouble)1.0;
            double expAsDouble = exponent.Exponent >= 300
                ? double.MaxValue
                : exponent.Mantissa * Math.Pow(10.0, (long)exponent.Exponent);
            double totalLog10 = expAsDouble * Math.Log10(baseValue);
            if (double.IsInfinity(totalLog10) || totalLog10 >= (double)long.MaxValue)
            {
                return HyperDouble.Pow10(long.MaxValue);
            }
            long wholeExp = (long)Math.Floor(totalLog10);
            double frac = totalLog10 - wholeExp;
            double mantissa = Math.Pow(10.0, frac);
            return (HyperDouble)mantissa * HyperDouble.Pow10(wholeExp);
        }
    }
}

