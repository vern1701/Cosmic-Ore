using System;
using UnityEngine;
using UnityEngine.UI;

namespace CosmicOre.Numbers
{
    /// <summary>
    /// Options UI controller for switching player number notation modes.
    /// Supports either a Unity UI Dropdown or a single Cycle Button (or both).
    /// </summary>
    public class NotationSettingUI : MonoBehaviour
    {
        [Header("Optional Dropdown Control")]
        [SerializeField] private Dropdown modeDropdown;

        [Header("Optional Cycle Button Control")]
        [SerializeField] private Button cycleButton;
        [SerializeField] private Text cycleButtonLabel;

        private void OnEnable()
        {
            if (modeDropdown != null)
            {
                modeDropdown.ClearOptions();
                modeDropdown.AddOptions(new System.Collections.Generic.List<string>
                {
                    "Standard",
                    "Scientific",
                    "Engineering"
                });
                modeDropdown.onValueChanged.AddListener(OnDropdownValueChanged);
            }

            if (cycleButton != null)
            {
                cycleButton.onClick.AddListener(OnCycleButtonClicked);
            }

            NumberDisplaySettings.OnNotationModeChanged += HandleNotationModeChanged;
            RefreshUI(NumberDisplaySettings.CurrentMode);
        }

        private void OnDisable()
        {
            if (modeDropdown != null)
            {
                modeDropdown.onValueChanged.RemoveListener(OnDropdownValueChanged);
            }

            if (cycleButton != null)
            {
                cycleButton.onClick.RemoveListener(OnCycleButtonClicked);
            }

            NumberDisplaySettings.OnNotationModeChanged -= HandleNotationModeChanged;
        }

        private void OnDropdownValueChanged(int index)
        {
            if (Enum.IsDefined(typeof(NotationMode), index))
            {
                NumberDisplaySettings.CurrentMode = (NotationMode)index;
            }
        }

        private void OnCycleButtonClicked()
        {
            NotationMode current = NumberDisplaySettings.CurrentMode;
            NotationMode next = current switch
            {
                NotationMode.Standard => NotationMode.Scientific,
                NotationMode.Scientific => NotationMode.Engineering,
                _ => NotationMode.Standard
            };
            NumberDisplaySettings.CurrentMode = next;
        }

        private void HandleNotationModeChanged(NotationMode newMode)
        {
            RefreshUI(newMode);
        }

        private void RefreshUI(NotationMode mode)
        {
            if (modeDropdown != null)
            {
                modeDropdown.SetValueWithoutNotify((int)mode);
            }

            if (cycleButtonLabel != null)
            {
                cycleButtonLabel.text = $"Notation: {mode}";
            }
        }
    }
}
