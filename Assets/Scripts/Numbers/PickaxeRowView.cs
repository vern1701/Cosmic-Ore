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

        public void Initialize(Text nameTxt, Text levelTxt, Text masteryTxt, Text damageTxt, Button buyBtn, Text costTxt)
        {
            nameText = nameTxt;
            levelText = levelTxt;
            masteryText = masteryTxt;
            damageText = damageTxt;
            buyButton = buyBtn;
            costText = costTxt;
        }

        public void Bind(int index, Action<int> onBuyClicked)
        {
            _pickaxeIndex = index;
            _onBuyClicked = onBuyClicked;

            if (buyButton != null)
            {
                buyButton.onClick.RemoveAllListeners();
                buyButton.onClick.AddListener(HandleBuyClick);
            }
        }

        public void Refresh(PickaxeUpgradeModel model, CurrencyWallet wallet, BulkBuyMode bulkMode)
        {
            if (model == null || _pickaxeIndex < 0 || _pickaxeIndex >= model.Count) return;

            PickaxeEntry entry = model.Pickaxes[_pickaxeIndex];
            if (pickaxeIconImage != null && iconLibrary != null)
            {
                pickaxeIconImage.sprite = iconLibrary.GetPickaxeIcon(entry.Name, _pickaxeIndex);
                pickaxeIconImage.enabled = pickaxeIconImage.sprite != null;
            }
            bool isAvailable = model.IsPickaxeAvailableToBuy(_pickaxeIndex);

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
            if (entry.TryGetNextLockedPerk(out PickaxePerkDefinition nextPerk))
            {
                return $"Mastery Lv. {entry.MasteryLevel} | Perks {unlockedCount}/6 (Lv.{nextPerk.RequiredLevel}: {nextPerk.Label})";
            }
            return $"Mastery Lv. {entry.MasteryLevel} | Perks 6/6 MAX";
        }

        private void HandleBuyClick()
        {
            _onBuyClicked?.Invoke(_pickaxeIndex);
        }
    }
}
