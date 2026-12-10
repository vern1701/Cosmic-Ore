using System;
using System.Collections.Generic;
using System.Globalization;
using BigInteger = System.Numerics.BigInteger;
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
        [SerializeField] private ScrollRect pickaxeScrollRect;
        [SerializeField] private Button jumpToHighestUnlockedButton;
        [SerializeField] private Button jumpToHighestOwnedButton;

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
        private HyperDouble _displayedFloor;
        private bool _hasDisplayedFloor;
        private bool _virtualRosterInitialized;
        private float _rowHeight;
        private Action<int> _buyPickaxeHandler;
        private bool _initialized;
        [SerializeField] private Text[] currencyTexts = new Text[9];
        [SerializeField] private CosmicOreIconLibrary iconLibrary;
        [SerializeField] private Image backdropImage;
        [SerializeField] private Sprite[] backdropSprites;
        [SerializeField] private Text biomeText;
        private readonly HyperDouble[] _displayedBalances = new HyperDouble[9];
        private bool _balancesValid;
        private bool _statsValid;
        private HyperDouble _displayedClickDamage;
        private HyperDouble _displayedDps;
        private HyperDouble _displayedHp;
        private HyperDouble _displayedMaxHp;
        private HyperDouble _displayedShield;
        private HyperDouble _displayedMaxShield;
        private BulkBuyMode _displayedBulkMode;
        private long _displayedTimerTenths = long.MinValue;
        private int _displayedPrestigeLayer = -1;

        public void PrepareGeneratedUI()
        {
            for (int i = 0; i < _spawnedRows.Count; i++)
            {
                if (_spawnedRows[i] == null) continue;
                if (Application.isPlaying) Destroy(_spawnedRows[i].gameObject);
                else DestroyImmediate(_spawnedRows[i].gameObject);
            }
            _spawnedRows.Clear();
            _virtualRosterInitialized = false;
        }

        public void RebindGeneratedUI()
        {
            if (!_initialized) return;
            bool active = isActiveAndEnabled;
            if (active) OnDisable();
            _hasDisplayedFloor = false;
            _balancesValid = false;
            _statsValid = false;
            _displayedPrestigeLayer = -1;
            Awake();
            if (active) OnEnable();
        }

        public void SelectBulkBuyMode(BulkBuyMode mode)
        {
            if (!Enum.IsDefined(typeof(BulkBuyMode), mode)) throw new ArgumentOutOfRangeException(nameof(mode));
            _localBulkBuyMode = mode;
            if (controller != null) controller.ActiveBulkBuyMode = mode;
            RefreshAll();
        }

        private void Awake()
        {
            _initialized = true;
            _buyPickaxeHandler = HandleBuyPickaxe;
            if (controller == null)
            {
                controller = FindAnyObjectByType<MiningLoopController>();
            }

            if (damagePopupSpawner == null)
            {
                damagePopupSpawner = GetComponentInChildren<FloatingDamagePopupSpawner>(true);
            }

            if (pickaxeScrollRect == null && pickaxeListContent != null)
            {
                pickaxeScrollRect = pickaxeListContent.GetComponentInParent<ScrollRect>();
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
            _hasDisplayedFloor = false;
            _balancesValid = false;
            _statsValid = false;
            _displayedPrestigeLayer = -1;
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
            if (jumpToHighestUnlockedButton != null)
            {
                jumpToHighestUnlockedButton.onClick.AddListener(JumpToHighestUnlocked);
            }
            if (jumpToHighestOwnedButton != null)
            {
                jumpToHighestOwnedButton.onClick.AddListener(JumpToHighestOwned);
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
            if (jumpToHighestUnlockedButton != null)
            {
                jumpToHighestUnlockedButton.onClick.RemoveListener(JumpToHighestUnlocked);
            }
            if (jumpToHighestOwnedButton != null)
            {
                jumpToHighestOwnedButton.onClick.RemoveListener(JumpToHighestOwned);
            }

            if (autoAdvanceButton != null)
            {
                autoAdvanceButton.onClick.RemoveListener(HandleToggleAutoAdvance);
            }

            if (retryBossButton != null)
            {
                retryBossButton.onClick.RemoveListener(HandleChallengeHighestFloor);
            }

            if (prevFloorButton != null)
            {
                prevFloorButton.onClick.RemoveListener(HandlePrevFloor);
            }

            if (nextFloorButton != null)
            {
                nextFloorButton.onClick.RemoveListener(HandleNextFloor);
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

            if (pickaxeScrollRect != null && pickaxeScrollRect.content == pickaxeListContent && pickaxeScrollRect.viewport != null)
            {
                UpdateVirtualRoster(pickaxes);
                return;
            }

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
                rowInstance.Bind(newIndex, _buyPickaxeHandler);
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

        private void UpdateVirtualRoster(PickaxeUpgradeModel pickaxes)
        {
            if (!_virtualRosterInitialized)
            {
                _rowHeight = Mathf.Max(1f, ((RectTransform)pickaxeRowTemplate.transform).sizeDelta.y);
                VerticalLayoutGroup layout = pickaxeListContent.GetComponent<VerticalLayoutGroup>();
                if (layout != null)
                {
                    _rowHeight += layout.spacing;
                    layout.enabled = false;
                }
                ContentSizeFitter fitter = pickaxeListContent.GetComponent<ContentSizeFitter>();
                if (fitter != null) fitter.enabled = false;
                pickaxeRowTemplate.gameObject.SetActive(false);
                pickaxeListContent.anchorMin = new Vector2(0f, 1f);
                pickaxeListContent.anchorMax = new Vector2(1f, 1f);
                pickaxeListContent.pivot = new Vector2(0.5f, 1f);
                _virtualRosterInitialized = true;
            }

            float viewportHeight = pickaxeScrollRect.viewport.rect.height;
            float contentHeight = pickaxes.Count * _rowHeight;
            if (pickaxeListContent.sizeDelta.y != contentHeight)
            {
                pickaxeListContent.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, contentHeight);
            }
            int visibleCount = Mathf.Min(pickaxes.Count, Mathf.Max(12, Mathf.CeilToInt(viewportHeight / _rowHeight) + 2));
            while (_spawnedRows.Count < visibleCount)
            {
                PickaxeRowView row = Instantiate(pickaxeRowTemplate, pickaxeListContent);
                RectTransform rect = (RectTransform)row.transform;
                rect.anchorMin = new Vector2(0f, 1f);
                rect.anchorMax = new Vector2(1f, 1f);
                rect.pivot = new Vector2(0.5f, 1f);
                rect.sizeDelta = new Vector2(0f, _rowHeight);
                row.gameObject.SetActive(true);
                _spawnedRows.Add(row);
            }

            int first = Mathf.Clamp(Mathf.FloorToInt(pickaxeListContent.anchoredPosition.y / _rowHeight), 0,
                Mathf.Max(0, pickaxes.Count - visibleCount));
            for (int i = 0; i < _spawnedRows.Count; i++)
            {
                bool active = i < visibleCount;
                PickaxeRowView row = _spawnedRows[i];
                if (row.gameObject.activeSelf != active) row.gameObject.SetActive(active);
                if (!active) continue;
                int index = first + i;
                row.Bind(index, _buyPickaxeHandler);
                RectTransform rect = (RectTransform)row.transform;
                Vector2 position = new Vector2(0f, -index * _rowHeight);
                if (rect.anchoredPosition != position) rect.anchoredPosition = position;
            }
        }

        private void JumpToHighestUnlocked()
        {
            if (controller == null || controller.Session == null) return;
            PickaxeUpgradeModel pickaxes = controller.Session.Pickaxes;
            int index = pickaxes.Count - 1;
            while (index > 0 && !pickaxes.IsPickaxeAvailableToBuy(index)) index--;
            JumpToRow(index);
        }

        private void JumpToHighestOwned()
        {
            if (controller == null || controller.Session == null) return;
            PickaxeUpgradeModel pickaxes = controller.Session.Pickaxes;
            for (int i = pickaxes.Count - 1; i >= 0; i--)
            {
                if (pickaxes.Pickaxes[i].IsUnlocked)
                {
                    JumpToRow(i);
                    return;
                }
            }
        }

        private void JumpToRow(int index)
        {
            if (!_virtualRosterInitialized || pickaxeScrollRect == null) return;
            float maxOffset = Mathf.Max(0f, pickaxeListContent.rect.height - pickaxeScrollRect.viewport.rect.height);
            Vector2 position = pickaxeListContent.anchoredPosition;
            position.y = Mathf.Clamp(index * _rowHeight, 0f, maxOffset);
            pickaxeScrollRect.StopMovement();
            pickaxeListContent.anchoredPosition = position;
            RefreshAll();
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
            _hasDisplayedFloor = false;
            _balancesValid = false;
            _statsValid = false;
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
            for (int i = 0; i < 9; i++)
            {
                HyperDouble balance = wallet.GetBalance((CurrencyType)i);
                if (_balancesValid && _displayedBalances[i] == balance) continue;
                _displayedBalances[i] = balance;
                Text target = currencyTexts != null && i < currencyTexts.Length ? currencyTexts[i] : null;
                if (target == null)
                {
                    switch ((CurrencyType)i)
                    {
                        case CurrencyType.Gold: target = goldText; break;
                        case CurrencyType.CosmicShards: target = cosmicShardsText; break;
                        case CurrencyType.Taskium: target = taskiumText; break;
                        case CurrencyType.SkillStones: target = skillStonesText; break;
                    }
                }
                if (target != null) target.text = $"{CurrencyLabel((CurrencyType)i)}: {balance.ToDisplayString()}";
            }
            _balancesValid = true;
            HyperDouble clickDamage = mining.EffectiveClickDamage;
            HyperDouble dps = mining.EffectiveDps;
            if (!_statsValid || clickDamage != _displayedClickDamage)
            {
                _displayedClickDamage = clickDamage;
                if (clickDamageText != null) clickDamageText.text = $"Click DMG: {clickDamage.ToDisplayString()}";
            }
            if (!_statsValid || dps != _displayedDps)
            {
                _displayedDps = dps;
                if (dpsText != null) dpsText.text = $"DPS: {dps.ToDisplayString()}";
            }

            // Zone 1: Bulk-Buy & Progressive Pickaxe List
            if (!_statsValid || _displayedBulkMode != _localBulkBuyMode)
            {
                _displayedBulkMode = _localBulkBuyMode;
                if (bulkBuyLabelText != null) bulkBuyLabelText.text = $"Buy: {FormatBulkMode(_localBulkBuyMode)}";
            }

            EnsureVisiblePickaxeRows(pickaxes);
            for (int i = 0; i < _spawnedRows.Count; i++)
            {
                if (_spawnedRows[i].gameObject.activeSelf)
                {
                    _spawnedRows[i].Refresh(pickaxes, wallet, _localBulkBuyMode);
                }
            }

            // The former rock-progress label now displays depth under the floor number.
            if (!_hasDisplayedFloor || _displayedFloor != mining.ExactCurrentFloor)
            {
                _displayedFloor = mining.ExactCurrentFloor;
                _hasDisplayedFloor = true;
                if (floorText != null) floorText.text = $"Floor {_displayedFloor.ToDisplayString()}";
                if (rockProgressText != null) rockProgressText.text = FormatBiomeDepth(_displayedFloor);
                if (oreClickButton != null && oreClickButton.image != null && iconLibrary != null)
                {
                    oreClickButton.image.sprite = iconLibrary.GetOreIcon(mining.CurrentFloor - 1);
                }
            }

            int prestigeLayer = 0;
            if (biomeText != null || backdropImage != null)
            {
                for (int i = session.Prestige.Count - 1; i >= 0; i--)
                {
                    if (session.Prestige.GetLayer(i).PrestigeCount <= 0) continue;
                    prestigeLayer = i + 1;
                    break;
                }
                if (_displayedPrestigeLayer != prestigeLayer)
                {
                    _displayedPrestigeLayer = prestigeLayer;
                    if (biomeText != null) biomeText.text = CosmicOre.Systems.TaskSlotManager.GetBiomeNameForPrestigeLayer(prestigeLayer, session.Prestige);
                    if (backdropImage != null && backdropSprites != null && backdropSprites.Length > 0)
                    {
                        Sprite sprite = backdropSprites[prestigeLayer % backdropSprites.Length];
                        if (sprite != null)
                        {
                            backdropImage.sprite = sprite;
                            backdropImage.color = Color.white;
                        }
                    }
                }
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
            if (!_statsValid || _displayedHp != mining.CurrentOreHp || _displayedMaxHp != mining.CurrentOreMaxHp)
            {
                _displayedHp = mining.CurrentOreHp;
                _displayedMaxHp = mining.CurrentOreMaxHp;
                if (oreHpSlider != null) oreHpSlider.value = ComputeRatio(_displayedHp, _displayedMaxHp);
                if (oreHpText != null) oreHpText.text = $"{_displayedHp.ToDisplayString()} / {_displayedMaxHp.ToDisplayString()} HP";
            }

            // Zone 3: Shield Bar (Every 100th Floor)
            bool showShield = mining.IsShieldedBossFloor && mining.CurrentShieldMaxHp > HyperDouble.Zero;
            if (shieldBarRoot != null) shieldBarRoot.SetActive(showShield);
            if (showShield && (!_statsValid || _displayedShield != mining.CurrentShieldHp || _displayedMaxShield != mining.CurrentShieldMaxHp))
            {
                _displayedShield = mining.CurrentShieldHp;
                _displayedMaxShield = mining.CurrentShieldMaxHp;
                if (shieldHpSlider != null) shieldHpSlider.value = ComputeRatio(_displayedShield, _displayedMaxShield);
                if (shieldHpText != null) shieldHpText.text = $"Shield: {_displayedShield.ToDisplayString()} / {_displayedMaxShield.ToDisplayString()}";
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
                long timerTenths = (long)Math.Round(mining.BossTimerRemaining * 10.0);
                if (bossTimerText != null && (!_statsValid || timerTenths != _displayedTimerTenths))
                {
                    _displayedTimerTenths = timerTenths;
                    bossTimerText.text = $"{mining.BossTimerRemaining:0.0}s";
                }
            }
            _statsValid = true;
        }

        private static string CurrencyLabel(CurrencyType currency)
        {
            switch (currency)
            {
                case CurrencyType.CosmicShards: return "Cosmic Shards";
                case CurrencyType.SkillStones: return "Skill Stones";
                case CurrencyType.DungeonKeys: return "Dungeon Keys";
                case CurrencyType.AbyssKeys: return "Abyss Keys";
                default: return currency.ToString();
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

        public static string FormatBiomeDepth(HyperDouble floor)
        {
            if (floor <= HyperDouble.One) return "10.000 m";

            // For floors too large to convert to double, retain the logarithm in
            // HyperDouble form rather than overflowing or truncating its exponent.
            if (floor.Exponent > 300)
            {
                HyperDouble logarithm = (floor - HyperDouble.One) * (HyperDouble)Math.Log10(1.15) + HyperDouble.One;
                return "10^(" + logarithm.ToDisplayString() + ") m";
            }

            double floorValue = floor.Mantissa * Math.Pow(10.0, (double)floor.Exponent);
            double logDepth = 1.0 + (floorValue - 1.0) * Math.Log10(1.15);
            double whole = Math.Floor(logDepth);
            HyperDouble depth = HyperDouble.Create(Math.Pow(10.0, logDepth - whole), new BigInteger(whole));
            if (depth.Exponent < 12)
            {
                double meters = depth.Mantissa * Math.Pow(10.0, (double)depth.Exponent);
                return meters.ToString("0.000", CultureInfo.InvariantCulture) + " m";
            }

            return HyperDoubleFormatter.Format(depth, NotationMode.Scientific, 3) + " m";
        }

        private static float ComputeRatio(HyperDouble current, HyperDouble max)
        {
            if (max <= HyperDouble.Zero) return 0f;
            return HyperDouble.RatioToFloat(current, max);
        }
    }
}
