using System;

namespace CosmicOre.Numbers
{
    /// <summary>
    /// Integrates CurrencyWallet, MiningLoopState, PickaxeUpgradeModel, ActiveSkillModel,
    /// and the 25-Layer PrestigeLayerSystem into a single cohesive game session.
    /// </summary>
    public class CosmicOreSession : IDisposable
    {
        public CurrencyWallet Wallet { get; }
        public MiningLoopState Mining { get; }
        public PickaxeUpgradeModel Pickaxes { get; }
        public ActiveSkillModel Skills { get; }
        public PrestigeLayerSystem Prestige { get; }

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
            Prestige = new PrestigeLayerSystem();

            BaseUnarmedClickDamage = (HyperDouble)1.0;
            BaseMasteryXpPerBreak = (HyperDouble)1.0;
            MasteryXpMultiplier = (HyperDouble)1.0;
            AwakeningCount = 0;

            Pickaxes.OnRosterDamageChanged += SyncClickDamageFromPickaxes;
            Mining.OnOreBroken += HandleOreBroken;
            Prestige.OnPrestigeModifiersChanged += SyncStatsFromPickaxes;

            SyncClickDamageFromPickaxes();
        }

        /// <summary>
        /// Recalculates mining stats from role-specific damage, unlocked pickaxe perks, active skill buffs,
        /// and permanent 25-layer prestige upgrades.
        /// </summary>
        public void SyncStatsFromPickaxes()
        {
            Mining.BaseClickDamage = BaseUnarmedClickDamage + Pickaxes.GetClickPickaxeDamage();
            Mining.BaseDps = Pickaxes.GetDpsPickaxeDamage();

            var bonuses = Pickaxes.GetAggregatedGlobalPerkBonuses();
            PrestigeGlobalBonuses prestigeBonuses = Prestige != null
                ? Prestige.GetAggregatedBonuses()
                : new PrestigeGlobalBonuses((HyperDouble)1.0, (HyperDouble)1.0, (HyperDouble)1.0, 0.0, 0.0, (HyperDouble)1.0);

            double skillDamageMult = Skills != null ? Skills.GetDamageMultiplier() : 1.0;
            double skillGoldMult = Skills != null ? Skills.GetGoldMultiplier() : 1.0;
            double skillCritBonus = Skills != null ? Skills.GetBonusCritChance() : 0.0;

            Mining.DpsMultiplier = (HyperDouble)(bonuses.globalDpsMultiplier * skillDamageMult) * prestigeBonuses.DpsMultiplier;
            Mining.ClickDamageMultiplier = (HyperDouble)(bonuses.globalClickMultiplier * skillDamageMult) * prestigeBonuses.ClickDamageMultiplier;
            Mining.DpsToClickDamageRatio = bonuses.dpsToClickRatio;
            Mining.GoldMultiplier = (HyperDouble)(bonuses.goldDropMultiplier * skillGoldMult) * prestigeBonuses.GoldMultiplier;
            Mining.BonusCritChance = bonuses.bonusCritChance + skillCritBonus;
            Mining.BonusCritMultiplier = bonuses.bonusCritMultiplier + prestigeBonuses.BonusCritMultiplier;
            Mining.BossTimerExtensionSeconds = prestigeBonuses.BossTimerExtensionSeconds;
            Mining.BonusCritChance = bonuses.bonusCritChance + skillCritBonus + prestigeBonuses.BonusCritChance;
            Mining.ExtraFloorSkipChance = prestigeBonuses.ExtraFloorSkipChance;
            MasteryXpMultiplier = prestigeBonuses.MasteryXpMultiplier;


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
        /// Performs a legacy Taskium-based Awakening soft reset.
        /// </summary>
        public bool TryAwaken(HyperDouble taskiumCost)
        {
            if (taskiumCost > HyperDouble.Zero && !Wallet.TrySpend(CurrencyType.Taskium, taskiumCost))
            {
                return false;
            }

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

        /// <summary>
        /// Executes a 25-layer prestige reset (Layer 0 = Awakening at Floor 100, Layer 1 = Ascension at Floor 1,000, etc.).
        /// Awards the layer's prestige currency, resets Gold, pickaxe levels, active skills, and lower prestige layers,
        /// and returns the player to Floor 1 while keeping defeated boss unlocks (ExactHighestUnlockedFloor).
        /// </summary>
        public bool TryPrestigeLayer(int layerIndex)
        {
            if (Prestige == null) return false;

            HyperDouble earned = Prestige.ExecutePrestige(layerIndex, Mining.ExactHighestUnlockedFloor);
            if (earned <= HyperDouble.Zero)
            {
                return false;
            }

            HyperDouble currentGold = Wallet.GetBalance(CurrencyType.Gold);
            if (currentGold > HyperDouble.Zero)
            {
                Wallet.TrySpend(CurrencyType.Gold, currentGold);
            }

            Skills?.ResetAll();
            Pickaxes.ResetAllForAwakening();
            Mining.AutoAdvance = true;
            int startingFloor = 1 + Prestige.GetAggregatedBonuses().StartingFloorBonus;
            Mining.SetFloor(startingFloor);
            SyncStatsFromPickaxes();

            if (layerIndex == 0)
            {
                AwakeningCount++;
                OnAwakeningCompleted?.Invoke(AwakeningCount);
            }

            OnSessionUpdated?.Invoke();
            return true;
        }
        public void SetAwakeningCount(int count)
        {
            AwakeningCount = Math.Max(0, count);
            OnSessionUpdated?.Invoke();
        }

        public void Dispose()
        {
            Pickaxes.OnRosterDamageChanged -= SyncClickDamageFromPickaxes;
            Mining.OnOreBroken -= HandleOreBroken;
            if (Prestige != null)
            {
                Prestige.OnPrestigeModifiersChanged -= SyncStatsFromPickaxes;
            }
        }
    }
}
