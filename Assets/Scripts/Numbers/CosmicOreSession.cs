using System;

namespace CosmicOre.Numbers
{
    /// <summary>
    /// Integrates CurrencyWallet, MiningLoopState, and PickaxeUpgradeModel into a single cohesive game session.
    /// Automatically syncs pickaxe roster damage to click damage, awards Pickaxe Mastery XP on ore breaks,
    /// and coordinates Awakening soft resets while preserving Pickaxe Mastery.
    /// </summary>
    public class CosmicOreSession : IDisposable
    {
        public CurrencyWallet Wallet { get; }
        public MiningLoopState Mining { get; }
        public PickaxeUpgradeModel Pickaxes { get; }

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

            BaseUnarmedClickDamage = (HyperDouble)1.0;
            BaseMasteryXpPerBreak = (HyperDouble)1.0;
            MasteryXpMultiplier = (HyperDouble)1.0;
            AwakeningCount = 0;

            Pickaxes.OnRosterDamageChanged += SyncClickDamageFromPickaxes;
            Mining.OnOreBroken += HandleOreBroken;

            SyncClickDamageFromPickaxes();
        }

        /// <summary>
        /// Recalculates mining stats from the role-specific damage and unlocked pickaxe perks.
        /// </summary>
        public void SyncStatsFromPickaxes()
        {
            Mining.BaseClickDamage = BaseUnarmedClickDamage + Pickaxes.GetClickPickaxeDamage();
            Mining.BaseDps = Pickaxes.GetDpsPickaxeDamage();

            var bonuses = Pickaxes.GetAggregatedGlobalPerkBonuses();
            Mining.DpsMultiplier = (HyperDouble)bonuses.globalDpsMultiplier;
            Mining.ClickDamageMultiplier = (HyperDouble)bonuses.globalClickMultiplier;
            Mining.DpsToClickDamageRatio = bonuses.dpsToClickRatio;
            Mining.GoldMultiplier = (HyperDouble)bonuses.goldDropMultiplier;
            Mining.BonusCritChance = bonuses.bonusCritChance;
            Mining.BonusCritMultiplier = bonuses.bonusCritMultiplier;
            OnSessionUpdated?.Invoke();
        }

        public void SyncClickDamageFromPickaxes()
        {
            SyncStatsFromPickaxes();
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
        /// Resets Gold, floor progress, and pickaxe levels while preserving Pickaxe Mastery,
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
