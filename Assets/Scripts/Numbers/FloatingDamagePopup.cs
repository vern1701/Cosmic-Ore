using System;
using TMPro;
using UnityEngine;

namespace CosmicOre.Numbers
{
    /// <summary>
    /// Single pooled floating damage label. Drifts upward with slight horizontal spread,
    /// punches in scale on spawn, fades out over its lifetime, then hands itself back to the pool.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    [RequireComponent(typeof(TextMeshProUGUI))]
    public class FloatingDamagePopup : MonoBehaviour
    {
        private const float PunchDurationRatio = 0.15f;
        private const float PunchOvershoot = 1.35f;
        private const float PunchStartScale = 0.6f;
        private const float FadeStartRatio = 0.35f;
        private const float HorizontalSpread = 40f;
        private const float HorizontalDamping = 3f;

        private RectTransform _rectTransform;
        private TextMeshProUGUI _text;
        private Action<FloatingDamagePopup> _onFinished;

        private Vector2 _position;
        private Color _baseColor;
        private float _startScale;
        private float _lifetime;
        private float _riseSpeed;
        private float _horizontalVelocity;
        private float _elapsed;
        private bool _isPlaying;

        public RectTransform RectTransform => _rectTransform != null ? _rectTransform : (_rectTransform = (RectTransform)transform);
        public TextMeshProUGUI Text => _text != null ? _text : (_text = GetComponent<TextMeshProUGUI>());
        public bool IsPlaying => _isPlaying;

        private void Awake()
        {
            _rectTransform = (RectTransform)transform;
            _text = GetComponent<TextMeshProUGUI>();
            _text.raycastTarget = false;
        }

        public void Initialize(string text, Vector2 startAnchoredPos, Color color, float startScale, float lifetime, float riseSpeed, Action<FloatingDamagePopup> onFinished)
        {
            TextMeshProUGUI label = Text;
            label.text = text;
            label.color = color;

            _position = startAnchoredPos;
            _baseColor = color;
            _startScale = Mathf.Max(0.01f, startScale);
            _lifetime = Mathf.Max(0.05f, lifetime);
            _riseSpeed = riseSpeed;
            _horizontalVelocity = UnityEngine.Random.Range(-HorizontalSpread, HorizontalSpread);
            _onFinished = onFinished;
            _elapsed = 0f;
            _isPlaying = true;

            RectTransform rect = RectTransform;
            rect.anchoredPosition = _position;
            rect.localScale = Vector3.one * (_startScale * PunchStartScale);
            rect.SetAsLastSibling();
        }

        /// <summary>
        /// Stops animation without invoking the finished callback (used when the pool recycles an active popup).
        /// </summary>
        public void StopImmediately()
        {
            _isPlaying = false;
            _onFinished = null;
        }

        private void Update()
        {
            if (!_isPlaying) return;

            float dt = Time.unscaledDeltaTime;
            _elapsed += dt;
            float t = Mathf.Clamp01(_elapsed / _lifetime);

            _position.y += _riseSpeed * dt;
            _position.x += _horizontalVelocity * dt;
            _horizontalVelocity -= _horizontalVelocity * Mathf.Min(1f, HorizontalDamping * dt);
            RectTransform.anchoredPosition = _position;

            RectTransform.localScale = Vector3.one * (_startScale * EvaluatePunch(t));

            float fade = t <= FadeStartRatio ? 1f : 1f - Mathf.SmoothStep(0f, 1f, (t - FadeStartRatio) / (1f - FadeStartRatio));
            Color c = _baseColor;
            c.a = _baseColor.a * fade;
            Text.color = c;

            if (t >= 1f)
            {
                _isPlaying = false;
                Action<FloatingDamagePopup> callback = _onFinished;
                _onFinished = null;
                callback?.Invoke(this);
            }
        }

        private static float EvaluatePunch(float t)
        {
            float half = PunchDurationRatio * 0.5f;
            if (t < half)
            {
                return Mathf.Lerp(PunchStartScale, PunchOvershoot, EaseOut(t / half));
            }
            if (t < PunchDurationRatio)
            {
                return Mathf.Lerp(PunchOvershoot, 1f, EaseOut((t - half) / half));
            }
            return 1f;
        }

        private static float EaseOut(float x)
        {
            float inv = 1f - x;
            return 1f - (inv * inv);
        }
    }
}
