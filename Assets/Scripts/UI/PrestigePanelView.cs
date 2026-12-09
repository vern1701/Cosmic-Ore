using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CosmicOre.Numbers
{
    public class PrestigePanelView : MonoBehaviour
    {
        [Header("Controller & Panel Root")]
        [SerializeField] private MiningLoopController controller;
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Button openPanelButton;
        [SerializeField] private Button closePanelButton;

        [Header("Layer Navigation")]
        [SerializeField] private Button prevLayerButton;
        [SerializeField] private Button nextLayerButton;
        [SerializeField] private Text layerTitleText;
        [SerializeField] private Text unlockRequirementText;
        [SerializeField] private Text currencyBalanceText;
        [SerializeField] private Text pendingGainText;
        [SerializeField] private Button prestigeActionButton;
        [SerializeField] private Text prestigeActionLabel;

        [Header("Upgrade Rows (6 Slots)")]
        [SerializeField] private Button[] upgradeBuyButtons = new Button[6];
        [SerializeField] private Text[] upgradeNameTexts = new Text[6];
        [SerializeField] private Text[] upgradeLevelTexts = new Text[6];
        [SerializeField] private Text[] upgradeCostTexts = new Text[6];

        private int _selectedLayerIndex;

        private void Awake()
        {
            if (controller == null)
            {
                controller = FindAnyObjectByType<MiningLoopController>();
            }
        }

        private void OnEnable()
        {
            if (openPanelButton != null) openPanelButton.onClick.AddListener(OpenPanel);
            if (closePanelButton != null) closePanelButton.onClick.AddListener(ClosePanel);
            if (prevLayerButton != null) prevLayerButton.onClick.AddListener(SelectPrevLayer);
            if (nextLayerButton != null) nextLayerButton.onClick.AddListener(SelectNextLayer);
            if (prestigeActionButton != null) prestigeActionButton.onClick.AddListener(HandlePrestigeClicked);

            if (upgradeBuyButtons != null)
            {
                for (int i = 0; i < upgradeBuyButtons.Length; i++)
                {
                    int captured = i;
                    if (upgradeBuyButtons[captured] != null)
                    {
                        upgradeBuyButtons[captured].onClick.AddListener(() => HandleBuyUpgrade(captured));
                    }
                }
            }

            Refresh();
        }

        private void OnDisable()
        {
            if (openPanelButton != null) openPanelButton.onClick.RemoveListener(OpenPanel);
            if (closePanelButton != null) closePanelButton.onClick.RemoveListener(ClosePanel);
            if (prevLayerButton != null) prevLayerButton.onClick.RemoveListener(SelectPrevLayer);
            if (nextLayerButton != null) nextLayerButton.onClick.RemoveListener(SelectNextLayer);
            if (prestigeActionButton != null) prestigeActionButton.onClick.RemoveListener(HandlePrestigeClicked);

            if (upgradeBuyButtons != null)
            {
                for (int i = 0; i < upgradeBuyButtons.Length; i++)
                {
                    if (upgradeBuyButtons[i] != null)
                    {
                        upgradeBuyButtons[i].onClick.RemoveAllListeners();
                    }
                }
            }
        }

        private void Update()
        {
            if (panelRoot == null || panelRoot.activeSelf)
            {
                Refresh();
            }
        }

        public void OpenPanel()
        {
            if (panelRoot != null) panelRoot.SetActive(true);
            Refresh();
        }

        public void ClosePanel()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
        }

        public void SelectPrevLayer()
        {
            _selectedLayerIndex = Mathf.Max(0, _selectedLayerIndex - 1);
            Refresh();
        }

        public void SelectNextLayer()
        {
            _selectedLayerIndex = Mathf.Min(PrestigeLayerSystem.TotalLayers - 1, _selectedLayerIndex + 1);
            Refresh();
        }

        private void HandlePrestigeClicked()
        {
            if (controller == null || controller.Session == null) return;
            if (controller.Session.TryPrestigeLayer(_selectedLayerIndex))
            {
                Refresh();
            }
        }

        private void HandleBuyUpgrade(int upgradeIndex)
        {
            if (controller == null || controller.Session == null || controller.Session.Prestige == null) return;
            if (controller.Session.Prestige.TryBuyUpgrade(_selectedLayerIndex, upgradeIndex))
            {
                Refresh();
            }
        }

        public void Refresh()
        {
            if (controller == null || controller.Session == null || controller.Session.Prestige == null) return;

            PrestigeLayerSystem prestige = controller.Session.Prestige;
            HyperDouble highestFloor = controller.Session.Mining.ExactHighestUnlockedFloor;
            PrestigeLayerState layer = prestige.GetLayer(_selectedLayerIndex);
            PrestigeLayerDefinition def = layer.Definition;

            if (prevLayerButton != null) prevLayerButton.interactable = _selectedLayerIndex > 0;
            if (nextLayerButton != null) nextLayerButton.interactable = _selectedLayerIndex < PrestigeLayerSystem.TotalLayers - 1;

            if (layerTitleText != null)
            {
                layerTitleText.text = $"Layer {_selectedLayerIndex + 1}/25: {def.LayerName}";
            }

            if (unlockRequirementText != null)
            {
                unlockRequirementText.text = $"Requires Floor {def.UnlockFloor.ToDisplayString()} (Best: {highestFloor.ToDisplayString()})";
            }

            if (currencyBalanceText != null)
            {
                currencyBalanceText.text = $"{def.CurrencyName}: {layer.CurrencyBalance.ToDisplayString()}";
            }

            HyperDouble pending = prestige.CalculatePendingCurrency(_selectedLayerIndex, highestFloor);
            bool canPrestige = pending > HyperDouble.Zero;

            if (pendingGainText != null)
            {
                pendingGainText.text = canPrestige
                    ? $"+{pending.ToDisplayString()} {def.CurrencyName} on Reset"
                    : $"Reach Floor {def.UnlockFloor.ToDisplayString()} to Unlock";
            }

            if (prestigeActionButton != null)
            {
                prestigeActionButton.interactable = canPrestige;
            }

            if (prestigeActionLabel != null)
            {
                prestigeActionLabel.text = canPrestige ? $"{def.LayerName} Now" : "Locked";
            }

            IReadOnlyList<PrestigeUpgradeDefinition> upgrades = def.Upgrades;
            for (int i = 0; i < 6; i++)
            {
                bool hasUpgrade = i < upgrades.Count;
                if (upgradeBuyButtons != null && i < upgradeBuyButtons.Length && upgradeBuyButtons[i] != null)
                {
                    if (!hasUpgrade)
                    {
                        upgradeBuyButtons[i].gameObject.SetActive(false);
                        continue;
                    }

                    upgradeBuyButtons[i].gameObject.SetActive(true);
                    PrestigeUpgradeDefinition upg = upgrades[i];
                    int level = layer.UpgradeLevels[i];
                    bool isMaxed = upg.MaxLevel > 0 && level >= upg.MaxLevel;
                    HyperDouble cost = prestige.GetUpgradeCost(_selectedLayerIndex, i);

                    if (upgradeNameTexts != null && i < upgradeNameTexts.Length && upgradeNameTexts[i] != null)
                        upgradeNameTexts[i].text = upg.Name;

                    if (upgradeLevelTexts != null && i < upgradeLevelTexts.Length && upgradeLevelTexts[i] != null)
                        upgradeLevelTexts[i].text = upg.MaxLevel > 0 ? $"Lv. {level}/{upg.MaxLevel}" : $"Lv. {level}";

                    if (upgradeCostTexts != null && i < upgradeCostTexts.Length && upgradeCostTexts[i] != null)
                        upgradeCostTexts[i].text = isMaxed ? "MAX" : $"{cost.ToDisplayString()} {def.CurrencyName}";

                    upgradeBuyButtons[i].interactable = !isMaxed && layer.CurrencyBalance >= cost;
                }
            }
        }
    }
}
