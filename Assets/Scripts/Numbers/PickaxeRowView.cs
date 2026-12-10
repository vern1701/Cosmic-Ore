using System;
using UnityEngine;
using UnityEngine.UI;

namespace CosmicOre.Numbers
{
    public class PickaxeRowView : MonoBehaviour
    {
        [SerializeField] private Text nameText;
        [SerializeField] private Text levelText;
        [SerializeField] private Text masteryText;
        [SerializeField] private Text damageText;
        [SerializeField] private Button buyButton;
        [SerializeField] private Text costText;
        [SerializeField] private CosmicOreIconLibrary iconLibrary;
        [SerializeField] private Image pickaxeIconImage;
        private int _pickaxeIndex;
        private Action<int> _onBuyClicked;
        private bool _bound;
        private bool _hasSnapshot;
        private PickaxeUpgradeModel _lastModel;
        private CurrencyWallet _lastWallet;
        private HyperDouble _lastGold;
        private HyperDouble _lastMasteryXp;
        private HyperDouble _lastNextMasteryXp;
        private long _lastLevel;
        private long _lastMasteryLevel;
        private bool _lastAvailable;
        private BulkBuyMode _lastBulkMode;
        private NotationMode _lastNotation;

        public void Initialize(Text nameTxt, Text levelTxt, Text masteryTxt, Text damageTxt, Button buyBtn, Text costTxt)
        {
            nameText = nameTxt;
            levelText = levelTxt;
            masteryText = masteryTxt;
            damageText = damageTxt;
            buyButton = buyBtn;
            costText = costTxt;
        }

        public void ConfigureIcon(CosmicOreIconLibrary library, Image image)
        {
            iconLibrary = library;
            pickaxeIconImage = image;
            _hasSnapshot = false;
        }

        public void Bind(int index, Action<int> onBuyClicked)
        {
            if (!_bound || _pickaxeIndex != index) _hasSnapshot = false;
            _pickaxeIndex = index;
            _onBuyClicked = onBuyClicked;

            if (!_bound && buyButton != null)
            {
                buyButton.onClick.AddListener(HandleBuyClick);
            }
            _bound = true;
        }

        public void Refresh(PickaxeUpgradeModel model, CurrencyWallet wallet, BulkBuyMode bulkMode)
        {
            if (model == null || _pickaxeIndex < 0 || _pickaxeIndex >= model.Count) return;

            PickaxeEntry entry = model.Pickaxes[_pickaxeIndex];
            bool isAvailable = model.IsPickaxeAvailableToBuy(_pickaxeIndex);
            HyperDouble gold = wallet.GetBalance(CurrencyType.Gold);
            NotationMode notation = NumberDisplaySettings.CurrentMode;
            if (_hasSnapshot && _lastModel == model && _lastWallet == wallet && _lastGold == gold &&
                _lastLevel == entry.Level && _lastMasteryLevel == entry.MasteryLevel &&
                _lastMasteryXp == entry.MasteryXp && _lastNextMasteryXp == entry.NextMasteryXpRequired &&
                _lastAvailable == isAvailable && _lastBulkMode == bulkMode && _lastNotation == notation) return;

            _hasSnapshot = true;
            _lastModel = model;
            _lastWallet = wallet;
            _lastGold = gold;
            _lastLevel = entry.Level;
            _lastMasteryLevel = entry.MasteryLevel;
            _lastMasteryXp = entry.MasteryXp;
            _lastNextMasteryXp = entry.NextMasteryXpRequired;
            _lastAvailable = isAvailable;
            _lastBulkMode = bulkMode;
            _lastNotation = notation;
            if (pickaxeIconImage != null && iconLibrary != null)
            {
                pickaxeIconImage.sprite = iconLibrary.GetPickaxeIcon(entry.Name, _pickaxeIndex);
                pickaxeIconImage.enabled = pickaxeIconImage.sprite != null;
            }

            if (!isAvailable)
            {
                if (nameText != null) nameText.text = $"#{_pickaxeIndex + 1} {entry.Name} (LOCKED)";
                if (levelText != null) levelText.text = $"Pass Fl. {entry.RequiredUnlockFloor}";
                if (masteryText != null) masteryText.text = FormatMasteryPerks(entry);
                if (damageText != null) damageText.text = $"{GetRoleLabel(entry.Role)}: {entry.BaseDamage.ToDisplayString()}";
                if (costText != null) costText.text = $"Unlocks after passing Floor {entry.RequiredUnlockFloor}";
                if (buyButton != null) buyButton.interactable = false;
                return;
            }

            if (nameText != null) nameText.text = $"#{_pickaxeIndex + 1} {entry.Name}";
            if (levelText != null) levelText.text = $"Lv. {entry.Level}";
            if (masteryText != null) masteryText.text = FormatMasteryPerks(entry);

            var (levelsToBuy, cost) = model.PreviewPurchase(_pickaxeIndex, bulkMode);
            HyperDouble dmg = entry.Level > 0 ? model.GetPickaxeDamage(_pickaxeIndex) : entry.BaseDamage;
            if (damageText != null)
            {
                string roleLabel = GetRoleLabel(entry.Role);
                if (levelsToBuy > 0)
                {
                    HyperDouble currentDamage = entry.Level > 0 ? model.GetPickaxeDamage(_pickaxeIndex) : HyperDouble.Zero;
                    HyperDouble projectedDamage = model.CalculatePickaxeDamageAtLevel(_pickaxeIndex, entry.Level + levelsToBuy);
                    HyperDouble gain = projectedDamage - currentDamage;
                    damageText.text = $"{roleLabel}: {dmg.ToDisplayString()} (+{gain.ToDisplayString()})";
                }
                else
                {
                    damageText.text = $"{roleLabel}: {dmg.ToDisplayString()}";
                }
            }
            if (costText != null)
            {
                costText.text = levelsToBuy > 0
                    ? $"+{levelsToBuy} ({cost.ToDisplayString()} Gold)"
                    : "Maxed";
            }

            if (buyButton != null)
            {
                buyButton.interactable = levelsToBuy > 0 && wallet.CanAfford(CurrencyType.Gold, cost);
            }
        }

        private static string GetRoleLabel(PickaxeRole role)
        {
            return role == PickaxeRole.ClickDamage ? "Click DMG" : "DPS";
        }

        private static string FormatMasteryPerks(PickaxeEntry entry)
        {
            int unlockedCount = entry.GetUnlockedPerkCount();
            string progress = $"Mastery Lv. {entry.MasteryLevel} ({entry.MasteryXp.ToDisplayString()}/{entry.NextMasteryXpRequired.ToDisplayString()} XP)";
            if (entry.TryGetNextLockedPerk(out PickaxePerkDefinition nextPerk))
            {
                return $"{progress} | Perks {unlockedCount}/6 (Lv.{nextPerk.RequiredLevel}: {nextPerk.Label})";
            }
            return $"{progress} | Perks 6/6 MAX";
        }

        private void HandleBuyClick()
        {
            _onBuyClicked?.Invoke(_pickaxeIndex);
        }
    }
}
