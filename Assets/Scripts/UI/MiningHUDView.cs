using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CosmicOre.Numbers
{
    public class MiningHUDView : MonoBehaviour
    {
        [Header("Controller Reference")]
        [SerializeField] private MiningLoopController controller;

        [Header("Zone 1: Left Panel - Currencies & Stats")]
        [SerializeField] private Text goldText;
        [SerializeField] private Text cosmicShardsText;
        [SerializeField] private Text taskiumText;
        [SerializeField] private Text skillStonesText;
        [SerializeField] private Text clickDamageText;
        [SerializeField] private Text dpsText;

        [Header("Zone 1: Left Panel - Bulk Buy & Scrollable Pickaxe Roster")]
        [SerializeField] private Button bulkBuyCycleButton;
        [SerializeField] private Text bulkBuyLabelText;
        [SerializeField] private RectTransform pickaxeListContent;
        [SerializeField] private PickaxeRowView pickaxeRowTemplate;

        [Header("Zone 2: Center Vertical Skills Bar (10 Slots)")]
        [SerializeField] private Button[] skillSlotButtons = new Button[10];
        [SerializeField] private Text[] skillSlotLabels = new Text[10];
        [SerializeField] private Image[] skillCooldownOverlays = new Image[10];

        [Header("Zone 3: Right Stage - Ore & Floor Controls")]
        [SerializeField] private Button oreClickButton;
        [SerializeField] private Text floorText;
        [SerializeField] private Text rockProgressText;
        [SerializeField] private Button autoAdvanceButton;
        [SerializeField] private Text autoAdvanceLabelText;
        [SerializeField] private Button retryBossButton;
        [SerializeField] private Button prevFloorButton;
        [SerializeField] private Button nextFloorButton;


        [Header("Zone 3: Right Stage - HP, Shield & Boss Timer")]
        [SerializeField] private Slider oreHpSlider;
        [SerializeField] private Text oreHpText;
        [SerializeField] private GameObject shieldBarRoot;
        [SerializeField] private Slider shieldHpSlider;
        [SerializeField] private Text shieldHpText;
        [SerializeField] private GameObject bossTimerRoot;
        [SerializeField] private Slider bossTimerSlider;
        [SerializeField] private Text bossTimerText;

        [Header("Zone 3: Right Stage - Floating Damage Popups")]
        [SerializeField] private FloatingDamagePopupSpawner damagePopupSpawner;

        public event Action<int> OnSkillSlotClicked;

        private readonly List<PickaxeRowView> _spawnedRows = new List<PickaxeRowView>();
        private BulkBuyMode _localBulkBuyMode = BulkBuyMode.X1;
        private MiningLoopState _subscribedMining;

        private void Awake()
        {
            if (controller == null)
            {
                controller = FindAnyObjectByType<MiningLoopController>();
            }

            if (damagePopupSpawner == null)
            {
                damagePopupSpawner = GetComponentInChildren<FloatingDamagePopupSpawner>(true);
            }

            if (Application.isPlaying && oreClickButton != null && goldText != null && cosmicShardsText != null)
            {
                Canvas canvas = GetComponentInParent<Canvas>();
                if (canvas != null && canvas.rootCanvas.GetComponentInChildren<CurrencyDropSpawner>(true) == null)
                {
                    GameObject overlay = new GameObject("CurrencyDropOverlay", typeof(RectTransform));
                    RectTransform rect = (RectTransform)overlay.transform;
                    rect.SetParent(canvas.rootCanvas.transform, false);
                    rect.anchorMin = Vector2.zero;
                    rect.anchorMax = Vector2.one;
                    rect.offsetMin = rect.offsetMax = Vector2.zero;
                    CurrencyDropSpawner spawner = overlay.AddComponent<CurrencyDropSpawner>();
                    spawner.Configure(controller, oreClickButton.transform as RectTransform,
                        goldText.rectTransform, cosmicShardsText.rectTransform);
                }
            }
        }

        private void OnEnable()
        {
            NumberDisplaySettings.OnNotationModeChanged += HandleNotationChanged;
            if (controller != null)
            {
                controller.OnSessionInitialized += EnsureClickPopupSubscription;
            }
            EnsureClickPopupSubscription();
            WireButtons();
            RefreshAll();
        }

        private void OnDisable()
        {
            NumberDisplaySettings.OnNotationModeChanged -= HandleNotationChanged;
            if (controller != null)
            {
                controller.OnSessionInitialized -= EnsureClickPopupSubscription;
            }
            UnsubscribeClickPopups();
            UnwireButtons();
        }

        private void OnDestroy()
        {
            UnsubscribeClickPopups();
        }

        private void EnsureClickPopupSubscription()
        {
            if (controller == null || controller.Session == null) return;

            MiningLoopState mining = controller.Session.Mining;
            if (_subscribedMining == mining) return;

            UnsubscribeClickPopups();
            mining.OnClickProcessed += HandleClickProcessed;
            _subscribedMining = mining;
        }

        private void UnsubscribeClickPopups()
        {
            if (_subscribedMining != null)
            {
                _subscribedMining.OnClickProcessed -= HandleClickProcessed;
                _subscribedMining = null;
            }
        }

        private void HandleClickProcessed(HyperDouble damage, bool isCrit)
        {
            if (damagePopupSpawner != null)
            {
                damagePopupSpawner.SpawnClickPopup(damage, isCrit);
            }
        }

        private void Update()
        {
            EnsureClickPopupSubscription();
            RefreshAll();
        }

        private void WireButtons()
        {
            if (oreClickButton != null && controller != null)
            {
                oreClickButton.onClick.AddListener(controller.OnOreClicked);
            }

            if (bulkBuyCycleButton != null)
            {
                bulkBuyCycleButton.onClick.AddListener(HandleCycleBulkBuy);
            }

            if (autoAdvanceButton != null)
            {
                autoAdvanceButton.onClick.AddListener(HandleToggleAutoAdvance);
            }
            if (retryBossButton != null)
            {
                retryBossButton.onClick.AddListener(HandleChallengeHighestFloor);
            }

            if (prevFloorButton != null)
            {
                prevFloorButton.onClick.AddListener(HandlePrevFloor);
            }

            if (nextFloorButton != null)
            {
                nextFloorButton.onClick.AddListener(HandleNextFloor);
            }


            if (skillSlotButtons != null)
            {
                for (int i = 0; i < skillSlotButtons.Length; i++)
                {
                    int slotIndex = i;
                    if (skillSlotButtons[slotIndex] != null)
                    {
                        skillSlotButtons[slotIndex].onClick.AddListener(() => HandleSkillClick(slotIndex));
                    }

                    if (skillSlotLabels != null && slotIndex < skillSlotLabels.Length && skillSlotLabels[slotIndex] != null)
                    {
                        int keyNumber = (slotIndex + 1) % 10;
                        skillSlotLabels[slotIndex].text = $"Skill {slotIndex + 1} [{keyNumber}]";
                    }

                    if (skillCooldownOverlays != null && slotIndex < skillCooldownOverlays.Length && skillCooldownOverlays[slotIndex] != null)
                    {
                        skillCooldownOverlays[slotIndex].fillAmount = 0f;
                    }
                }
            }
        }

        private void UnwireButtons()
        {
            if (oreClickButton != null && controller != null)
            {
                oreClickButton.onClick.RemoveListener(controller.OnOreClicked);
            }

            if (bulkBuyCycleButton != null)
            {
                bulkBuyCycleButton.onClick.RemoveListener(HandleCycleBulkBuy);
            }

            if (autoAdvanceButton != null)
            {
                autoAdvanceButton.onClick.RemoveListener(HandleToggleAutoAdvance);
            }

            if (retryBossButton != null)
            {
                retryBossButton.onClick.RemoveListener(HandleChallengeHighestFloor);
            }

            if (skillSlotButtons != null)
            {
                for (int i = 0; i < skillSlotButtons.Length; i++)
                {
                    if (skillSlotButtons[i] != null)
                    {
                        skillSlotButtons[i].onClick.RemoveAllListeners();
                    }
                }
            }
        }

        private void EnsureVisiblePickaxeRows(PickaxeUpgradeModel pickaxes)
        {
            if (pickaxeListContent == null || pickaxeRowTemplate == null) return;

            if (pickaxeRowTemplate.gameObject.activeSelf)
            {
                pickaxeRowTemplate.gameObject.SetActive(false);
            }

            // Count all unlocked/available pickaxes + 1 Next Pickaxe Preview row
            int desiredRowCount = 1;
            for (int i = 0; i < pickaxes.Count; i++)
            {
                if (pickaxes.IsPickaxeAvailableToBuy(i))
                {
                    desiredRowCount = Math.Min(pickaxes.Count, i + 2);
                }
                else
                {
                    break;
                }
            }

            while (_spawnedRows.Count < desiredRowCount)
            {
                int newIndex = _spawnedRows.Count;
                PickaxeRowView rowInstance = Instantiate(pickaxeRowTemplate, pickaxeListContent);
                rowInstance.name = $"PickaxeRow_{newIndex + 1}";
                rowInstance.gameObject.SetActive(true);
                rowInstance.Bind(newIndex, HandleBuyPickaxe);
                _spawnedRows.Add(rowInstance);
            }

            for (int i = 0; i < _spawnedRows.Count; i++)
            {
                bool shouldShow = i < desiredRowCount;
                if (_spawnedRows[i].gameObject.activeSelf != shouldShow)
                {
                    _spawnedRows[i].gameObject.SetActive(shouldShow);
                }
            }
        }

        private void HandleBuyPickaxe(int index)
        {
            if (controller == null || controller.Session == null) return;
            if (controller.Session.Pickaxes.TryBuy(index, _localBulkBuyMode))
            {
                controller.Session.SyncStatsFromPickaxes();
                RefreshAll();
            }
        }

        private void HandleCycleBulkBuy()
        {
            switch (_localBulkBuyMode)
            {
                case BulkBuyMode.X1: _localBulkBuyMode = BulkBuyMode.X10; break;
                case BulkBuyMode.X10: _localBulkBuyMode = BulkBuyMode.X25; break;
                case BulkBuyMode.X25: _localBulkBuyMode = BulkBuyMode.X100; break;
                case BulkBuyMode.X100: _localBulkBuyMode = BulkBuyMode.X1000; break;
                case BulkBuyMode.X1000: _localBulkBuyMode = BulkBuyMode.Max; break;
                case BulkBuyMode.Max: _localBulkBuyMode = BulkBuyMode.NextMilestone; break;
                default: _localBulkBuyMode = BulkBuyMode.X1; break;
            }

            if (controller != null)
            {
                controller.CycleBulkBuyMode();
            }

            RefreshAll();
        }

        private void HandleToggleAutoAdvance()
        {
            if (controller == null || controller.Session == null) return;
            controller.Session.Mining.AutoAdvance = !controller.Session.Mining.AutoAdvance;
            RefreshAll();
        }

        private void HandleChallengeHighestFloor()
        {
            if (controller == null || controller.Session == null) return;
            MiningLoopState mining = controller.Session.Mining;
            mining.AutoAdvance = true;
            mining.SetFloor(mining.HighestUnlockedFloor);
            RefreshAll();
        }

        private void HandlePrevFloor()
        {
            if (controller == null || controller.Session == null) return;
            MiningLoopState mining = controller.Session.Mining;
            mining.AutoAdvance = false;
            mining.SetFloor(mining.CurrentFloor - 1);
            RefreshAll();
        }

        private void HandleNextFloor()
        {
            if (controller == null || controller.Session == null) return;
            MiningLoopState mining = controller.Session.Mining;
            int target = mining.CurrentFloor + 1;
            if (target >= mining.HighestUnlockedFloor)
            {
                mining.AutoAdvance = true;
            }
            mining.SetFloor(target);
            RefreshAll();
        }


        private void HandleSkillClick(int slotIndex)
        {
            OnSkillSlotClicked?.Invoke(slotIndex);
        }

        private void HandleNotationChanged(NotationMode _)
        {
            RefreshAll();
        }

        public void RefreshAll()
        {
            if (controller == null || controller.Session == null) return;

            CosmicOreSession session = controller.Session;
            CurrencyWallet wallet = session.Wallet;
            MiningLoopState mining = session.Mining;
            PickaxeUpgradeModel pickaxes = session.Pickaxes;

            // Sync passed floors (passing Floor 16 means HighestUnlockedFloor >= 17)
            int passedFloor = Math.Max(0, mining.HighestUnlockedFloor - 1);
            pickaxes.SetHighestPassedFloor(passedFloor);

            // Zone 1: Currencies & Stats
            if (goldText != null) goldText.text = $"Gold: {wallet.GetBalance(CurrencyType.Gold).ToDisplayString()}";
            if (cosmicShardsText != null) cosmicShardsText.text = $"Shards: {wallet.GetBalance(CurrencyType.CosmicShards).ToDisplayString()}";
            if (taskiumText != null) taskiumText.text = $"Taskium: {wallet.GetBalance(CurrencyType.Taskium).ToDisplayString()}";
            if (skillStonesText != null) skillStonesText.text = $"Skill Stones: {wallet.GetBalance(CurrencyType.SkillStones).ToDisplayString()}";
            if (clickDamageText != null) clickDamageText.text = $"Click DMG: {mining.EffectiveClickDamage.ToDisplayString()}";
            if (dpsText != null) dpsText.text = $"DPS: {mining.EffectiveDps.ToDisplayString()}";

            // Zone 1: Bulk-Buy & Progressive Pickaxe List
            if (bulkBuyLabelText != null)
            {
                bulkBuyLabelText.text = $"Buy: {FormatBulkMode(_localBulkBuyMode)}";
            }

            EnsureVisiblePickaxeRows(pickaxes);
            for (int i = 0; i < _spawnedRows.Count; i++)
            {
                if (_spawnedRows[i].gameObject.activeSelf)
                {
                    _spawnedRows[i].Refresh(pickaxes, wallet, _localBulkBuyMode);
                }
            }

            // Zone 3: Floor & Rock Progress
            if (floorText != null) floorText.text = $"Floor {mining.CurrentFloor}";
            if (rockProgressText != null)
            {
                rockProgressText.text = mining.IsBossFloor
                    ? (mining.IsShieldedBossFloor ? "SHIELDED BOSS" : "FLOOR BOSS")
                    : $"Rocks: {mining.RocksBrokenOnFloor} / {mining.RocksRequiredForFloor}";
            }

            if (autoAdvanceLabelText != null)
            {
                autoAdvanceLabelText.text = mining.AutoAdvance ? "Auto-Advance: ON" : "Auto-Advance: OFF";
            }

            if (retryBossButton != null)
            {
                bool canPushHigher = !mining.AutoAdvance && mining.CurrentFloor < mining.HighestUnlockedFloor;
                retryBossButton.gameObject.SetActive(canPushHigher);
            }

            // Zone 3: Ore HP Bar
            float hpRatio = ComputeRatio(mining.CurrentOreHp, mining.CurrentOreMaxHp);
            if (oreHpSlider != null) oreHpSlider.value = hpRatio;
            if (oreHpText != null)
            {
                oreHpText.text = $"{mining.CurrentOreHp.ToDisplayString()} / {mining.CurrentOreMaxHp.ToDisplayString()} HP";
            }

            // Zone 3: Shield Bar (Every 100th Floor)
            bool showShield = mining.IsShieldedBossFloor && mining.CurrentShieldMaxHp > HyperDouble.Zero;
            if (shieldBarRoot != null) shieldBarRoot.SetActive(showShield);
            if (showShield)
            {
                if (shieldHpSlider != null) shieldHpSlider.value = ComputeRatio(mining.CurrentShieldHp, mining.CurrentShieldMaxHp);
                if (shieldHpText != null)
                {
                    shieldHpText.text = $"Shield: {mining.CurrentShieldHp.ToDisplayString()} / {mining.CurrentShieldMaxHp.ToDisplayString()}";
                }
            }

            // Zone 3: Boss Timer Bar (Every 10th Floor)
            bool showBossTimer = mining.IsBossFloor && mining.BossTimerMax > 0.0;
            if (bossTimerRoot != null) bossTimerRoot.SetActive(showBossTimer);
            if (showBossTimer)
            {
                float timerRatio = mining.BossTimerMax > 0.0
                    ? Mathf.Clamp01((float)(mining.BossTimerRemaining / mining.BossTimerMax))
                    : 0f;
                if (bossTimerSlider != null) bossTimerSlider.value = timerRatio;
                if (bossTimerText != null) bossTimerText.text = $"{mining.BossTimerRemaining:0.0}s";
            }
        }

        private static string FormatBulkMode(BulkBuyMode mode)
        {
            switch (mode)
            {
                case BulkBuyMode.X1: return "x1";
                case BulkBuyMode.X10: return "x10";
                case BulkBuyMode.X25: return "x25";
                case BulkBuyMode.X100: return "x100";
                case BulkBuyMode.X1000: return "x1000";
                case BulkBuyMode.Max: return "Max";
                case BulkBuyMode.NextMilestone: return "Next 100";
                default: return mode.ToString();
            }
        }

        private static float ComputeRatio(HyperDouble current, HyperDouble max)
        {
            if (max <= HyperDouble.Zero || current <= HyperDouble.Zero) return 0f;
            if (current >= max) return 1f;

            HyperDouble ratio = current / max;
            double val = ratio.Sign * ratio.Mantissa * Math.Pow(10.0, (long)ratio.Exponent);
            return Mathf.Clamp01((float)val);
        }
    }
}
