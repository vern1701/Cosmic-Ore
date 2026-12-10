using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace CosmicOre.Numbers
{
    /// <summary>
    /// Pooled spawner for floating click damage and critical hit popups.
    /// Reuses a fixed number of instances and recycles the oldest active popup when the pool is full,
    /// so high-CPS auto-clicking never instantiates new objects after warm-up.
    /// </summary>
    public class FloatingDamagePopupSpawner : MonoBehaviour
    {
        [Header("Pool")]
        [SerializeField] private FloatingDamagePopup popupPrefab;
        [SerializeField] private RectTransform popupContainer;
        [SerializeField, Min(1)] private int maxPoolSize = 40;

        [Header("Default Template")]
        [SerializeField] private TMP_FontAsset optionalFont;
        [SerializeField] private float defaultFontSize = 36f;

        [Header("Normal Click")]
        [SerializeField] private Color normalColor = new Color(0.85f, 1f, 1f, 1f);
        [SerializeField] private float normalScale = 1.0f;

        [Header("Critical Hit")]
        [SerializeField] private Color critColor = new Color(1f, 0.72f, 0.1f, 1f);
        [SerializeField] private float critScale = 1.45f;

        [Header("Motion")]
        [SerializeField] private float lifetime = 0.9f;
        [SerializeField] private float riseSpeed = 140f;
        [SerializeField] private Vector2 spawnOffsetRangeX = new Vector2(-40f, 40f);
        [SerializeField] private Vector2 spawnOffsetRangeY = new Vector2(10f, 30f);

        private readonly Stack<FloatingDamagePopup> _inactive = new Stack<FloatingDamagePopup>();
        private readonly List<FloatingDamagePopup> _active = new List<FloatingDamagePopup>();
        private Action<FloatingDamagePopup> _onPopupFinished;
        private FloatingDamagePopup _runtimeTemplate;
        private int _createdCount;
        private bool _isInitialized;
        private bool _hasCachedDamage;
        private HyperDouble _cachedDamage;
        private NotationMode _cachedNotation;
        private string _cachedDamageText;
        private string _cachedCritText;

        public int ActiveCount => _active.Count;
        public int CreatedCount => _createdCount;

        public void SetFont(TMP_FontAsset font)
        {
            optionalFont = font;
            if (_runtimeTemplate != null && font != null) _runtimeTemplate.Text.font = font;
        }

        private void Awake()
        {
            EnsureInitialized();
        }

        private void EnsureInitialized()
        {
            if (_isInitialized) return;
            _isInitialized = true;

            _onPopupFinished = HandlePopupFinished;

            if (popupContainer == null)
            {
                popupContainer = GetComponent<RectTransform>();
            }

            if (popupPrefab == null)
            {
                _runtimeTemplate = BuildDefaultTemplate();
                popupPrefab = _runtimeTemplate;
            }

            _active.Capacity = Math.Max(_active.Capacity, maxPoolSize);
            while (_createdCount < maxPoolSize)
            {
                FloatingDamagePopup popup = Instantiate(popupPrefab, popupContainer);
                popup.name = $"DamagePopup_{_createdCount}";
                popup.gameObject.SetActive(false);
                _inactive.Push(popup);
                _createdCount++;
            }
        }

        [ContextMenu("Test Spawn Popup")]
        private void TestSpawnPopup()
        {
            SpawnClickPopup((HyperDouble)1234, true);
        }

        public void SpawnClickPopup(HyperDouble damage, bool isCrit, Vector2? screenOrAnchoredOffset = null)
        {
            EnsureInitialized();
            if (popupContainer == null || popupPrefab == null) return;

            FloatingDamagePopup popup = AcquirePopup();
            if (popup == null) return;

            NotationMode notation = NumberDisplaySettings.CurrentMode;
            if (!_hasCachedDamage || _cachedDamage != damage || _cachedNotation != notation)
            {
                _hasCachedDamage = true;
                _cachedDamage = damage;
                _cachedNotation = notation;
                _cachedDamageText = damage.ToDisplayString();
                _cachedCritText = "CRIT! " + _cachedDamageText;
            }
            Vector2 start = screenOrAnchoredOffset ?? new Vector2(
                UnityEngine.Random.Range(spawnOffsetRangeX.x, spawnOffsetRangeX.y),
                UnityEngine.Random.Range(spawnOffsetRangeY.x, spawnOffsetRangeY.y));

            popup.Text.fontStyle = isCrit ? FontStyles.Bold : FontStyles.Normal;
            popup.Text.raycastTarget = false;
            popup.Initialize(
                isCrit ? _cachedCritText : _cachedDamageText,
                start,
                isCrit ? critColor : normalColor,
                isCrit ? critScale : normalScale,
                lifetime,
                riseSpeed,
                _onPopupFinished);
            popup.transform.SetAsLastSibling();

            _active.Add(popup);
        }

        private FloatingDamagePopup AcquirePopup()
        {
            FloatingDamagePopup popup;
            if (_inactive.Count > 0)
            {
                popup = _inactive.Pop();
            }
            else if (_createdCount < maxPoolSize)
            {
                popup = Instantiate(popupPrefab, popupContainer);
                popup.name = $"DamagePopup_{_createdCount}";
                _createdCount++;
            }
            else if (_active.Count > 0)
            {
                popup = _active[0];
                _active.RemoveAt(0);
                popup.StopImmediately();
            }
            else
            {
                return null;
            }

            if (!popup.gameObject.activeSelf)
            {
                popup.gameObject.SetActive(true);
            }
            return popup;
        }

        private void HandlePopupFinished(FloatingDamagePopup popup)
        {
            _active.Remove(popup);
            popup.gameObject.SetActive(false);
            _inactive.Push(popup);
        }

        private FloatingDamagePopup BuildDefaultTemplate()
        {
            var go = new GameObject("DamagePopup_Template", typeof(RectTransform));
            go.SetActive(false);

            var rect = (RectTransform)go.transform;
            rect.SetParent(popupContainer != null ? popupContainer : transform, false);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(320f, 80f);

            var text = go.AddComponent<TextMeshProUGUI>();
            TMP_FontAsset font = optionalFont != null ? optionalFont : TMP_Settings.defaultFontAsset;
            if (font != null)
            {
                text.font = font;
            }
            else
            {
                Debug.LogWarning("FloatingDamagePopupSpawner: No TMP font available. Assign optionalFont or import TMP Essential Resources so popups are visible.", this);
            }
            text.fontSize = defaultFontSize;
            text.alignment = TextAlignmentOptions.Center;
            // Equivalent to the obsolete enableWordWrapping = false.
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.raycastTarget = false;

            return go.AddComponent<FloatingDamagePopup>();
        }

        private void OnDestroy()
        {
            _active.Clear();
            _inactive.Clear();
        }
    }
}
