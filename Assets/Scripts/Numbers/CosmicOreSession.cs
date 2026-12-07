using System;

namespace CosmicOre.Numbers
{
    /// <summary>
    /// Integrates CurrencyWallet, MiningLoopState, PickaxeUpgradeModel, and ActiveSkillModel into a single cohesive game session.
    /// Automatically syncs pickaxe roster damage and active skill buffs to mining stats, awards Pickaxe Mastery XP on ore breaks,
    /// and coordinates Awakening soft resets while preserving Pickaxe Mastery.
    /// </summary>
    public class CosmicOreSession : IDisposable
    {
        public CurrencyWallet Wallet { get; }
        public MiningLoopState Mining { get; }
        public PickaxeUpgradeModel Pickaxes { get; }
        public ActiveSkillModel Skills { get; }

        /// <summary>
        /// Unarmed click damage before any pickaxes are unlocked (defaults to 1.0).
        /// </summary>
        public HyperDouble BaseUnarmedClickDamage { get; set; }

        /// <summary>
        /// Base Mastery XP awarded to all unlocked pickaxes per broken ore (defaults to 1.0).
        /// </summary>
        public HyperDouble BaseMasteryXpPerBreak { get; set; }

        /// <summary>
        /// Multiplicative bonus to Mastery XP earned per broken ore (defaults to 1.0).
        /// </summary>
        public HyperDouble MasteryXpMultiplier { get; set; }

        public int AwakeningCount { get; private set; }

        public event Action OnSessionUpdated;
        public event Action<int> OnAwakeningCompleted;

        public CosmicOreSession(
            int seed = 12345,
            int pickaxeCount = PickaxeUpgradeModel.DefaultPickaxeCount)
        {
            Wallet = new CurrencyWallet();
            Mining = new MiningLoopState(Wallet, seed);
            Pickaxes = new PickaxeUpgradeModel(Wallet, pickaxeCount);
            Skills = new ActiveSkillModel();

            BaseUnarmedClickDamage = (HyperDouble)1.0;
            BaseMasteryXpPerBreak = (HyperDouble)1.0;
            MasteryXpMultiplier = (HyperDouble)1.0;
            AwakeningCount = 0;

            Pickaxes.OnRosterDamageChanged += SyncClickDamageFromPickaxes;
            Mining.OnOreBroken += HandleOreBroken;

            SyncClickDamageFromPickaxes();
        }

        /// <summary>
        /// Recalculates mining stats from role-specific damage, unlocked pickaxe perks, and active skill buffs.
        /// </summary>
        public void SyncStatsFromPickaxes()
        {
            Mining.BaseClickDamage = BaseUnarmedClickDamage + Pickaxes.GetClickPickaxeDamage();
            Mining.BaseDps = Pickaxes.GetDpsPickaxeDamage();

            var bonuses = Pickaxes.GetAggregatedGlobalPerkBonuses();
            double skillDamageMult = Skills != null ? Skills.GetDamageMultiplier() : 1.0;
            double skillGoldMult = Skills != null ? Skills.GetGoldMultiplier() : 1.0;
            double skillCritBonus = Skills != null ? Skills.GetBonusCritChance() : 0.0;

            Mining.DpsMultiplier = (HyperDouble)(bonuses.globalDpsMultiplier * skillDamageMult);
            Mining.ClickDamageMultiplier = (HyperDouble)(bonuses.globalClickMultiplier * skillDamageMult);
            Mining.DpsToClickDamageRatio = bonuses.dpsToClickRatio;
            Mining.GoldMultiplier = (HyperDouble)(bonuses.goldDropMultiplier * skillGoldMult);
            Mining.BonusCritChance = bonuses.bonusCritChance + skillCritBonus;
            Mining.BonusCritMultiplier = bonuses.bonusCritMultiplier;
            OnSessionUpdated?.Invoke();
        }

        public void SyncClickDamageFromPickaxes()
        {
            SyncStatsFromPickaxes();
        }

        /// <summary>
        /// Attempts to activate an active skill by ID. Applies instant effects or timed stat buffs.
        /// </summary>
        public bool TryActivateSkill(ActiveSkillId id)
        {
            if (Skills == null || !Skills.TryActivate(id))
            {
                return false;
            }

            if (id == ActiveSkillId.PowerStrike)
            {
                HyperDouble strikeDamage = Mining.EffectiveClickDamage * (HyperDouble)25.0;
                Mining.ApplyDamage(strikeDamage);
            }
            else
            {
                SyncStatsFromPickaxes();
            }

            OnSessionUpdated?.Invoke();
            return true;
        }

        /// <summary>
        /// Advances active skill buffs and cooldowns by deltaSeconds, refreshing stats when buffs expire.
        /// </summary>
        public void TickSkills(double deltaSeconds)
        {
            if (Skills == null || deltaSeconds <= 0.0)
            {
                return;
            }

            bool wasAnyActive =
                Skills.GetSkill(ActiveSkillId.CriticalSurge).IsActive ||
                Skills.GetSkill(ActiveSkillId.Overdrive).IsActive ||
                Skills.GetSkill(ActiveSkillId.GoldRush).IsActive;

            Skills.Tick(deltaSeconds);

            bool isAnyActive =
                Skills.GetSkill(ActiveSkillId.CriticalSurge).IsActive ||
                Skills.GetSkill(ActiveSkillId.Overdrive).IsActive ||
                Skills.GetSkill(ActiveSkillId.GoldRush).IsActive;

            if (wasAnyActive != isAnyActive)
            {
                SyncStatsFromPickaxes();
            }
        }

        private void HandleOreBroken(HyperDouble goldDropped, HyperDouble shardsDropped)
        {
            HyperDouble xpEarned = BaseMasteryXpPerBreak * MasteryXpMultiplier;
            if (xpEarned > HyperDouble.Zero)
            {
                Pickaxes.AwardOreBreakMasteryXp(xpEarned);
            }
            OnSessionUpdated?.Invoke();
        }

        /// <summary>
        /// Performs an Awakening soft reset if the player can afford the Taskium requirement.
        /// Resets Gold, floor progress, active skill timers, and pickaxe levels while preserving Pickaxe Mastery,
        /// Cosmic Shards, and remaining Taskium.
        /// </summary>
        public bool TryAwaken(HyperDouble taskiumCost)
        {
            if (taskiumCost > HyperDouble.Zero && !Wallet.TrySpend(CurrencyType.Taskium, taskiumCost))
            {
                return false;
            }

            // Reset run-specific Gold and pickaxe levels
            HyperDouble currentGold = Wallet.GetBalance(CurrencyType.Gold);
            if (currentGold > HyperDouble.Zero)
            {
                Wallet.TrySpend(CurrencyType.Gold, currentGold);
            }

            Skills?.ResetAll();
            Pickaxes.ResetAllForAwakening();
            Mining.AutoAdvance = true;
            Mining.SetFloor(1);
            SyncClickDamageFromPickaxes();

            AwakeningCount++;
            OnAwakeningCompleted?.Invoke(AwakeningCount);
            OnSessionUpdated?.Invoke();
            return true;
        }

        public void Dispose()
        {
            Pickaxes.OnRosterDamageChanged -= SyncClickDamageFromPickaxes;
            Mining.OnOreBroken -= HandleOreBroken;
        }
    }
}
