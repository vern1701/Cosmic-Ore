using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CosmicOre.Numbers
{
    [RequireComponent(typeof(RectTransform))]
    public class CurrencyDropItem : MonoBehaviour
    {
        private const float BurstDuration = 0.28f;
        private const float MagnetDuration = 0.38f;

        private RectTransform _rect;
        private Image _icon;
        private TextMeshProUGUI _label;
        private Action<CurrencyDropItem> _onFinished;
        private Vector2 _start;
        private Vector2 _burstEnd;
        private Vector2 _target;
        private float _elapsed;
        private bool _playing;

        public void Initialize(Vector2 startPos, Vector2 targetPos, Sprite optionalSprite, Color tint,
            string amountLabel, bool isShard, Action<CurrencyDropItem> onFinished)
        {
            if (_rect == null) _rect = (RectTransform)transform;
            if (_icon == null) _icon = GetComponentInChildren<Image>(true);
            if (_label == null) _label = GetComponentInChildren<TextMeshProUGUI>(true);
            if (_icon == null || _label == null)
            {
                Debug.LogError("CurrencyDropItem requires a child Image and TextMeshProUGUI.", this);
                _playing = false;
                onFinished?.Invoke(this);
                return;
            }

            _icon.sprite = optionalSprite;
            _icon.color = tint;
            _icon.raycastTarget = false;
            _label.text = amountLabel;
            _label.color = isShard ? new Color(0.35f, 1f, 1f) : new Color(1f, 0.85f, 0.3f);
            _label.raycastTarget = false;

            _start = startPos;
            _target = targetPos;
            _burstEnd = startPos + new Vector2(UnityEngine.Random.Range(-90f, 90f), UnityEngine.Random.Range(35f, 65f));
            _elapsed = 0f;
            _onFinished = onFinished;
            _playing = true;
            _rect.anchoredPosition = startPos;
            _rect.localScale = Vector3.one * 0.7f;
        }

        private void Update()
        {
            if (!_playing) return;

            _elapsed += Time.unscaledDeltaTime;
            if (_elapsed < BurstDuration)
            {
                float t = _elapsed / BurstDuration;
                Vector2 position = Vector2.Lerp(_start, _burstEnd, t);
                position.y += 45f * 4f * t * (1f - t);
                _rect.anchoredPosition = position;
                _rect.localScale = Vector3.one * Mathf.Lerp(0.7f, 1f, 1f - (1f - t) * (1f - t));
                return;
            }

            float magnet = Mathf.Clamp01((_elapsed - BurstDuration) / MagnetDuration);
            float eased = magnet * magnet * magnet;
            _rect.anchoredPosition = Vector2.Lerp(_burstEnd, _target, eased);
            _rect.localScale = Vector3.one * Mathf.Lerp(1f, 0.65f, eased);
            if (magnet >= 1f)
            {
                _playing = false;
                Action<CurrencyDropItem> callback = _onFinished;
                _onFinished = null;
                callback?.Invoke(this);
            }
        }
    }
}