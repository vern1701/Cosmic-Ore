using System;
using UnityEngine;

namespace CosmicOre.Numbers
{
    /// <summary>
    /// Thin Unity MonoBehaviour bridge for the Phase 3 Local Orbit mining loop.
    /// Owns the CosmicOreSession, ticks passive DPS, active skills, and boss timers in Update(),
    /// and exposes Inspector-friendly methods for UI Buttons and clickable ore objects.
    /// </summary>
    public class MiningLoopController : MonoBehaviour
    {
        [Header("Session Configuration")]
        [SerializeField] private int _pickaxeCount = PickaxeUpgradeModel.DefaultPickaxeCount;
        [SerializeField] private int _rngSeed = 12345;
        [SerializeField] private BulkBuyMode _activeBulkBuyMode = BulkBuyMode.X1;

        public CosmicOreSession Session { get; private set; }
        public CurrencyWallet Wallet => Session?.Wallet;
        public MiningLoopState Mining => Session?.Mining;
        public PickaxeUpgradeModel Pickaxes => Session?.Pickaxes;
        public ActiveSkillModel Skills => Session?.Skills;

        public BulkBuyMode ActiveBulkBuyMode
        {
            get => _activeBulkBuyMode;
            set
            {
                if (_activeBulkBuyMode == value) return;
                _activeBulkBuyMode = value;
                OnBulkBuyModeChanged?.Invoke(_activeBulkBuyMode);
            }
        }

        public event Action<BulkBuyMode> OnBulkBuyModeChanged;
        public event Action OnSessionInitialized;

        private void Awake()
        {
            InitializeSession();
        }

        public void InitializeSession()
        {
            Session = new CosmicOreSession(seed: _rngSeed, pickaxeCount: _pickaxeCount);
            OnSessionInitialized?.Invoke();
            OnBulkBuyModeChanged?.Invoke(_activeBulkBuyMode);
        }

        private void Update()
        {
            if (Session == null) return;
            float dt = Time.deltaTime;
            Session.TickSkills(dt);
            Session.Mining.Tick(dt);
        }

        /// <summary>
        /// Hook this to your Ore Button OnClick() or OnMouseDown() collider handler.
        /// Works identically for manual clicks, in-game auto-clickers, and external auto-clickers.
        /// </summary>
        public void OnOreClicked()
        {
            if (Session == null) return;
            Session.Mining.ProcessClick();
        }

        /// <summary>
        /// Attempts to activate an active skill by ID.
        /// </summary>
        public bool ActivateSkill(ActiveSkillId id)
        {
            if (Session == null) return false;
            return Session.TryActivateSkill(id);
        }

        public void OnActivatePowerStrike() => ActivateSkill(ActiveSkillId.PowerStrike);
        public void OnActivateCriticalSurge() => ActivateSkill(ActiveSkillId.CriticalSurge);
        public void OnActivateOverdrive() => ActivateSkill(ActiveSkillId.Overdrive);
        public void OnActivateGoldRush() => ActivateSkill(ActiveSkillId.GoldRush);

        /// <summary>
        /// Convenience method for a single-button First Playable Slice upgrade card (Pickaxe #0: Stardust Pick).
        /// </summary>
        public void OnBuyFirstPickaxe()
        {
            OnBuyPickaxe(0);
        }

        /// <summary>
        /// Attempts to buy levels for the specified pickaxe index using the currently selected BulkBuyMode.
        /// </summary>
        public void OnBuyPickaxe(int pickaxeIndex)
        {
            if (Session == null) return;
            Session.Pickaxes.TryBuy(pickaxeIndex, _activeBulkBuyMode);
        }

        /// <summary>
        /// Cycles through X1 -> X10 -> X25 -> X100 -> X1000 -> Max -> NextMilestone.
        /// </summary>
        public void CycleBulkBuyMode()
        {
            switch (_activeBulkBuyMode)
            {
                case BulkBuyMode.X1:
                    ActiveBulkBuyMode = BulkBuyMode.X10;
                    break;
                case BulkBuyMode.X10:
                    ActiveBulkBuyMode = BulkBuyMode.X25;
                    break;
                case BulkBuyMode.X25:
                    ActiveBulkBuyMode = BulkBuyMode.X100;
                    break;
                case BulkBuyMode.X100:
                    ActiveBulkBuyMode = BulkBuyMode.X1000;
                    break;
                case BulkBuyMode.X1000:
                    ActiveBulkBuyMode = BulkBuyMode.Max;
                    break;
                case BulkBuyMode.Max:
                    ActiveBulkBuyMode = BulkBuyMode.NextMilestone;
                    break;
                case BulkBuyMode.NextMilestone:
                default:
                    ActiveBulkBuyMode = BulkBuyMode.X1;
                    break;
            }
        }

        /// <summary>
        /// Toggles AutoAdvance between pushing floors automatically and farming the current floor.
        /// </summary>
        public void ToggleAutoAdvance()
        {
            if (Session == null) return;
            Session.Mining.AutoAdvance = !Session.Mining.AutoAdvance;
        }

        /// <summary>
        /// Jumps to the highest unlocked floor and re-enables AutoAdvance (useful after a Boss timeout).
        /// </summary>
        public void ChallengeHighestUnlockedFloor()
        {
            if (Session == null) return;
            Session.Mining.AutoAdvance = true;
            Session.Mining.SetFloor(Session.Mining.HighestUnlockedFloor);
        }

        /// <summary>
        /// Resets pickaxe levels, active skill timers, and floor progress for Awakening while preserving Pickaxe Mastery.
        /// </summary>
        public void TriggerAwakeningReset()
        {
            if (Session == null) return;
            Session.Skills?.ResetAll();
            Session.Pickaxes.ResetAllForAwakening();
            Session.SyncStatsFromPickaxes();
            Session.Mining.SetFloor(1);
        }
    }
}
