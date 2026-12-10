using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CosmicOre.Numbers
{
    [RequireComponent(typeof(RectTransform))]
    public class CurrencyDropSpawner : MonoBehaviour
    {
        private const int MaxItems = 50;

        [SerializeField] private MiningLoopController controller;
        [SerializeField] private RectTransform container;
        [SerializeField] private RectTransform sourceRect;
        [SerializeField] private RectTransform goldTargetRect;
        [SerializeField] private RectTransform shardTargetRect;
        [SerializeField] private Sprite goldSprite;
        [SerializeField] private Sprite shardSprite;
        [SerializeField] private TMP_FontAsset optionalFont;
        [SerializeField] private CosmicOreIconLibrary iconLibrary;
        public void SetIconLibrary(CosmicOreIconLibrary library) => iconLibrary = library;
        public void SetFont(TMP_FontAsset font) => optionalFont = font;
        private readonly List<CurrencyDropItem> _active = new List<CurrencyDropItem>();
        private readonly Stack<CurrencyDropItem> _inactive = new Stack<CurrencyDropItem>();
        private MiningLoopController _subscribedController;
        private MiningLoopState _subscribedMining;
        private Sprite _defaultGold;
        private Sprite _defaultShard;
        private bool _warnedGoldTarget;
        private bool _warnedShardTarget;
        private bool _warnedFont;
        private bool _poolWarmed;
        private Action<CurrencyDropItem> _releaseHandler;
        private bool _hasGoldLabel;
        private bool _hasShardLabel;
        private HyperDouble _lastGoldAmount;
        private HyperDouble _lastShardAmount;
        private NotationMode _goldNotation;
        private NotationMode _shardNotation;
        private string _goldLabel;
        private string _shardLabel;

        public void Configure(MiningLoopController miningController, RectTransform source,
            RectTransform goldTarget, RectTransform shardTarget)
        {
            controller = miningController;
            sourceRect = source;
            goldTargetRect = goldTarget;
            shardTargetRect = shardTarget;
            _warnedGoldTarget = false;
            _warnedShardTarget = false;
            if (isActiveAndEnabled) EnsureSubscription();
        }

        private void OnEnable()
        {
            if (container == null) container = (RectTransform)transform;
            if (!_poolWarmed)
            {
                _releaseHandler = Release;
                _active.Capacity = MaxItems;
                for (int i = 0; i < MaxItems; i++)
                {
                    CurrencyDropItem item = CreateItem();
                    item.gameObject.SetActive(false);
                    _inactive.Push(item);
                }
                _poolWarmed = true;
            }
            EnsureSubscription();
        }

        private void Update()
        {
            EnsureSubscription();
        }

        private void EnsureSubscription()
        {
            if (controller == null) controller = FindAnyObjectByType<MiningLoopController>();
            if (_subscribedController != controller)
            {
                if (_subscribedController != null) _subscribedController.OnSessionInitialized -= EnsureSubscription;
                _subscribedController = controller;
                if (_subscribedController != null) _subscribedController.OnSessionInitialized += EnsureSubscription;
            }

            MiningLoopState mining = controller != null && controller.Session != null ? controller.Session.Mining : null;
            if (_subscribedMining == mining) return;
            if (_subscribedMining != null) _subscribedMining.OnOreDefeated -= HandleOreDefeated;
            _subscribedMining = mining;
            if (_subscribedMining != null) _subscribedMining.OnOreDefeated += HandleOreDefeated;
        }

        private void OnDisable()
        {
            if (_subscribedController != null) _subscribedController.OnSessionInitialized -= EnsureSubscription;
            if (_subscribedMining != null) _subscribedMining.OnOreDefeated -= HandleOreDefeated;
            _subscribedController = null;
            _subscribedMining = null;
            while (_active.Count > 0) Release(_active[_active.Count - 1]);
        }

        private void HandleOreDefeated(HyperDouble gold, HyperDouble shards, bool wasBoss)
        {
            SpawnDrops(gold, false, goldTargetRect, UnityEngine.Random.Range(2, 5));
            if (shards > HyperDouble.Zero)
                SpawnDrops(shards, true, shardTargetRect, UnityEngine.Random.Range(1, 3));
        }

        private void SpawnDrops(HyperDouble amount, bool isShard, RectTransform target, int count)
        {
            if (target == null)
            {
                if ((isShard && !_warnedShardTarget) || (!isShard && !_warnedGoldTarget))
                {
                    Debug.LogWarning($"CurrencyDropSpawner: Assign the {(isShard ? "shard" : "gold")} HUD target.", this);
                    if (isShard) _warnedShardTarget = true;
                    else _warnedGoldTarget = true;
                }
                return;
            }

            Vector2 start;
            Vector2 destination;
            if (!TryGetPosition(sourceRect != null ? sourceRect : (RectTransform)transform, out start) ||
                !TryGetPosition(target, out destination))
            {
                Debug.LogWarning("CurrencyDropSpawner: Could not project drop positions onto the container.", this);
                return;
            }

            Sprite sprite = isShard ? shardSprite : goldSprite;
            if (sprite == null && iconLibrary != null)
            {
                sprite = iconLibrary.GetCurrencyIcon(isShard ? CurrencyType.CosmicShards : CurrencyType.Gold);
            }
            if (sprite == null) sprite = GetDefaultSprite(isShard);
            NotationMode notation = NumberDisplaySettings.CurrentMode;
            if (isShard && (!_hasShardLabel || _lastShardAmount != amount || _shardNotation != notation))
            {
                _hasShardLabel = true;
                _lastShardAmount = amount;
                _shardNotation = notation;
                _shardLabel = "+" + amount.ToDisplayString();
            }
            else if (!isShard && (!_hasGoldLabel || _lastGoldAmount != amount || _goldNotation != notation))
            {
                _hasGoldLabel = true;
                _lastGoldAmount = amount;
                _goldNotation = notation;
                _goldLabel = "+$" + amount.ToDisplayString();
            }
            string label = isShard ? _shardLabel : _goldLabel;
            for (int i = 0; i < count; i++)
            {
                CurrencyDropItem item = Acquire();
                _active.Add(item);
                item.transform.SetAsLastSibling();
                item.Initialize(start, destination, sprite, Color.white, i == 0 ? label : string.Empty, isShard, _releaseHandler);
            }
        }

        private bool TryGetPosition(RectTransform source, out Vector2 position)
        {
            Canvas sourceCanvas = source.GetComponentInParent<Canvas>();
            Canvas containerCanvas = container.GetComponentInParent<Canvas>();
            Camera sourceCamera = GetCanvasCamera(sourceCanvas);
            Camera containerCamera = GetCanvasCamera(containerCanvas);
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(sourceCamera, source.TransformPoint(source.rect.center));
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(container, screen, containerCamera, out local))
            {
                position = default;
                return false;
            }
            position = local - container.rect.center;
            return true;
        }

        private static Camera GetCanvasCamera(Canvas canvas)
        {
            if (canvas == null) return null;
            Canvas root = canvas.rootCanvas;
            return root.renderMode == RenderMode.ScreenSpaceOverlay ? null : root.worldCamera;
        }

        private CurrencyDropItem Acquire()
        {
            CurrencyDropItem item;
            if (_inactive.Count > 0) item = _inactive.Pop();
            else if (_active.Count < MaxItems) item = CreateItem();
            else
            {
                item = _active[0];
                _active.RemoveAt(0);
            }
            item.gameObject.SetActive(true);
            return item;
        }

        private void Release(CurrencyDropItem item)
        {
            if (!_active.Remove(item)) return;
            item.gameObject.SetActive(false);
            _inactive.Push(item);
        }

        private CurrencyDropItem CreateItem()
        {
            GameObject root = new GameObject("CurrencyDrop", typeof(RectTransform));
            RectTransform rect = (RectTransform)root.transform;
            rect.SetParent(container, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(48f, 48f);

            GameObject iconObject = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            RectTransform iconRect = (RectTransform)iconObject.transform;
            iconRect.SetParent(rect, false);
            iconRect.anchorMin = Vector2.zero;
            iconRect.anchorMax = Vector2.one;
            iconRect.offsetMin = iconRect.offsetMax = Vector2.zero;
            iconObject.GetComponent<Image>().raycastTarget = false;

            GameObject labelObject = new GameObject("Amount", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            RectTransform labelRect = (RectTransform)labelObject.transform;
            labelRect.SetParent(rect, false);
            labelRect.anchorMin = labelRect.anchorMax = new Vector2(0.5f, 1f);
            labelRect.pivot = new Vector2(0.5f, 0f);
            labelRect.sizeDelta = new Vector2(240f, 32f);
            TextMeshProUGUI label = labelObject.GetComponent<TextMeshProUGUI>();
            TMP_FontAsset font = optionalFont != null ? optionalFont : TMP_Settings.defaultFontAsset;
            if (font != null) label.font = font;
            else if (!_warnedFont)
            {
                Debug.LogWarning("CurrencyDropSpawner: Assign optionalFont or import TMP Essential Resources to display amounts.", this);
                _warnedFont = true;
            }
            label.fontSize = 25f;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            label.raycastTarget = false;
            return root.AddComponent<CurrencyDropItem>();
        }

        private Sprite GetDefaultSprite(bool isShard)
        {
            Sprite cached = isShard ? _defaultShard : _defaultGold;
            if (cached != null) return cached;

            const int size = 64;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = isShard ? "Runtime Shard" : "Runtime Gold";
            texture.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f - size * 0.5f) / (size * 0.5f);
                    float ny = (y + 0.5f - size * 0.5f) / (size * 0.5f);
                    Color color;
                    if (isShard)
                    {
                        float distance = Mathf.Abs(nx) / 0.55f + Mathf.Abs(ny) / 0.78f;
                        color = Color.Lerp(new Color(0.25f, 1f, 1f), new Color(0.68f, 0.25f, 1f), Mathf.Clamp01((nx - ny + 1f) * 0.5f));
                        color.a = distance <= 1f ? 1f : Mathf.Clamp01((1.35f - distance) / 0.35f) * 0.35f;
                    }
                    else
                    {
                        float radius = Mathf.Sqrt(nx * nx + ny * ny);
                        color = radius > 0.65f ? new Color(1f, 0.65f, 0.08f) : new Color(1f, 0.88f, 0.25f);
                        color.a = Mathf.Clamp01((0.82f - radius) * size);
                    }
                    texture.SetPixel(x, y, color);
                }
            }
            texture.Apply();
            cached = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
            if (isShard) _defaultShard = cached;
            else _defaultGold = cached;
            return cached;
        }

        private void OnDestroy()
        {
            foreach (CurrencyDropItem item in _active) if (item != null) Destroy(item.gameObject);
            foreach (CurrencyDropItem item in _inactive) if (item != null) Destroy(item.gameObject);
            DestroyDefaultSprite(_defaultGold);
            DestroyDefaultSprite(_defaultShard);
        }

        private static void DestroyDefaultSprite(Sprite sprite)
        {
            if (sprite == null) return;
            Destroy(sprite.texture);
            Destroy(sprite);
        }
    }
}