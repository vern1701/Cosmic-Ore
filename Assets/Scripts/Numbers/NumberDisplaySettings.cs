using System;
using UnityEngine;

namespace CosmicOre.Numbers
{
    /// <summary>
    /// Manages player number formatting preferences (Standard, Scientific, Engineering),
    /// persists them via PlayerPrefs, and broadcasts changes to active UI displays.
    /// </summary>
    public static class NumberDisplaySettings
    {
        private const string NotationModePrefKey = "CosmicOre_NotationMode";
        private static NotationMode? _cachedMode;

        /// <summary>
        /// Fired whenever the player switches NotationMode in settings.
        /// Subscribe your HUD counters and upgrade cards to refresh immediately.
        /// </summary>
        public static event Action<NotationMode> OnNotationModeChanged;

        /// <summary>
        /// Gets or sets the active NotationMode, automatically saving changes to PlayerPrefs.
        /// </summary>
        public static NotationMode CurrentMode
        {
            get
            {
                if (!_cachedMode.HasValue)
                {
                    int saved = PlayerPrefs.GetInt(NotationModePrefKey, (int)NotationMode.Standard);
                    _cachedMode = Enum.IsDefined(typeof(NotationMode), saved)
                        ? (NotationMode)saved
                        : NotationMode.Standard;
                }
                return _cachedMode.Value;
            }
            set
            {
                if (CurrentMode == value) return;

                _cachedMode = value;
                PlayerPrefs.SetInt(NotationModePrefKey, (int)value);
                PlayerPrefs.Save();
                OnNotationModeChanged?.Invoke(value);
            }
        }

        /// <summary>
        /// Cycles to the next NotationMode (Standard -> Scientific -> Engineering -> Standard).
        /// Ideal for wiring directly to a single UI toggle button.
        /// </summary>
        public static NotationMode CycleNextMode()
        {
            NotationMode next = CurrentMode switch
            {
                NotationMode.Standard => NotationMode.Scientific,
                NotationMode.Scientific => NotationMode.Engineering,
                _ => NotationMode.Standard
            };

            CurrentMode = next;
            return next;
        }

        /// <summary>
        /// Convenience extension so any HyperDouble can format itself using the player's saved setting.
        /// Example: currentGold.ToDisplayString()
        /// </summary>
        public static string ToDisplayString(this HyperDouble value, int decimals = HyperDoubleFormatter.DefaultDecimals)
        {
            return HyperDoubleFormatter.Format(value, CurrentMode, decimals);
        }

        /// <summary>
        /// Resets cached state and PlayerPrefs key (useful for unit tests and Reset Defaults buttons).
        /// </summary>
        public static void ResetToDefault()
        {
            _cachedMode = NotationMode.Standard;
            PlayerPrefs.DeleteKey(NotationModePrefKey);
            PlayerPrefs.Save();
            OnNotationModeChanged?.Invoke(NotationMode.Standard);
        }
    }
}
