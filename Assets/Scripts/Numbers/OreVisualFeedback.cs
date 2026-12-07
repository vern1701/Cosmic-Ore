using UnityEngine;
using UnityEngine.UI;

namespace CosmicOre.Numbers
{
    /// <summary>
    /// Lightweight juice for the ore click button: a squash punch on normal clicks,
    /// an enlarged gold-tinted punch on crits, and a pop-in bounce whenever a new ore spawns.
    /// Scale is always assigned (never multiplied) so high-CPS auto-clicking cannot drift it.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public class OreVisualFeedback : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private MiningLoopController controller;
        [SerializeField] private RectTransform scaleTarget;
        [SerializeField] private Graphic tintTarget;

        [Header("Punch Scales (relative to base scale)")]
        [SerializeField] private float normalPunchScale = 0.92f;
        [SerializeField] private float critPunchScale = 1.14f;
        [SerializeField] private float spawnStartScale = 0.75f;

        [Header("Spring")]
        [SerializeField] private float springStiffness = 600f;
        [SerializeField] private float springDamping = 30f;

        [Header("Crit Tint")]
        [SerializeField] private Color critTintColor = new Color(1f, 0.82f, 0.32f, 1f);
        [SerializeField] private float critTintDuration = 0.18f;

        private const float MaxStepDeltaTime = 1f / 30f;
        private const float SettleEpsilon = 0.0005f;

        private MiningLoopState _subscribedMining;
        private Vector3 _baseScale = Vector3.one;
        private Color _baseColor = Color.white;
        private bool _baseCaptured;

        private float _scale = 1f;
        private float _velocity;
        private float _tintTimer;

        private int _lastFloor = -1;
        private int _lastRocksBroken = -1;
        private bool _spawnPending;

        private void Awake()
        {
            if (scaleTarget == null) scaleTarget = GetComponent<RectTransform>();
            if (tintTarget == null)
            {
                Button button = GetComponent<Button>();
                tintTarget = button != null && button.targetGraphic != null
                    ? button.targetGraphic
                    : GetComponent<Graphic>();
            }
            if (controller == null) controller = FindAnyObjectByType<MiningLoopController>();

            CaptureBaseState();
        }

        private void OnEnable()
        {
            CaptureBaseState();
            ResetVisuals();
            EnsureSubscription();
        }

        private void OnDisable()
        {
            Unsubscribe();
            ResetVisuals();
        }

        private void OnDestroy()
        {
            Unsubscribe();
        }

        private void CaptureBaseState()
        {
            if (_baseCaptured) return;
            if (scaleTarget != null) _baseScale = scaleTarget.localScale;
            if (tintTarget != null) _baseColor = tintTarget.color;
            _baseCaptured = true;
        }

        private void EnsureSubscription()
        {
            if (controller == null) controller = FindAnyObjectByType<MiningLoopController>();
            if (controller == null || controller.Session == null) return;

            MiningLoopState mining = controller.Session.Mining;
            if (mining == null || _subscribedMining == mining) return;

            Unsubscribe();
            mining.OnClickProcessed += HandleClickProcessed;
            mining.OnOreBroken += HandleOreBroken;
            mining.OnFloorChanged += HandleFloorChanged;
            _subscribedMining = mining;

            // Sync trackers without popping for the ore already on screen.
            _lastFloor = mining.CurrentFloor;
            _lastRocksBroken = mining.RocksBrokenOnFloor;
            _spawnPending = false;
        }

        private void Unsubscribe()
        {
            if (_subscribedMining == null) return;
            _subscribedMining.OnClickProcessed -= HandleClickProcessed;
            _subscribedMining.OnOreBroken -= HandleOreBroken;
            _subscribedMining.OnFloorChanged -= HandleFloorChanged;
            _subscribedMining = null;
        }

        private void HandleClickProcessed(HyperDouble damage, bool isCrit)
        {
            // A click that breaks the ore is followed by a spawn; let the spawn pop win.
            if (_spawnPending) return;

            if (isCrit)
            {
                Punch(critPunchScale);
                _tintTimer = critTintDuration;
            }
            else
            {
                Punch(normalPunchScale);
            }
        }

        private void HandleOreBroken(HyperDouble gold, HyperDouble shards) => _spawnPending = true;

        private void HandleFloorChanged(int floor) => _spawnPending = true;

        private void Punch(float targetScale)
        {
            // Assign rather than accumulate so rapid clicks never stack scale drift.
            _scale = targetScale;
            _velocity = 0f;
        }

        private void Update()
        {
            EnsureSubscription();
            DetectOreChange();

            if (_spawnPending)
            {
                _spawnPending = false;
                Punch(spawnStartScale);
            }

            float dt = Mathf.Min(Time.unscaledDeltaTime, MaxStepDeltaTime);
            StepSpring(dt);
            StepTint(dt);
        }

        private void DetectOreChange()
        {
            if (_subscribedMining == null) return;

            int floor = _subscribedMining.CurrentFloor;
            int rocks = _subscribedMining.RocksBrokenOnFloor;
            if (floor != _lastFloor || rocks != _lastRocksBroken)
            {
                _spawnPending = true;
                _lastFloor = floor;
                _lastRocksBroken = rocks;
            }
        }

        private void StepSpring(float dt)
        {
            if (scaleTarget == null) return;
            if (Mathf.Abs(_scale - 1f) < SettleEpsilon && Mathf.Abs(_velocity) < SettleEpsilon)
            {
                if (_scale != 1f)
                {
                    _scale = 1f;
                    _velocity = 0f;
                    scaleTarget.localScale = _baseScale;
                }
                return;
            }

            float accel = (-springStiffness * (_scale - 1f)) - (springDamping * _velocity);
            _velocity += accel * dt;
            _scale += _velocity * dt;
            scaleTarget.localScale = _baseScale * _scale;
        }

        private void StepTint(float dt)
        {
            if (tintTarget == null || _tintTimer <= 0f) return;

            _tintTimer = Mathf.Max(0f, _tintTimer - dt);
            float t = critTintDuration > 0f ? _tintTimer / critTintDuration : 0f;
            tintTarget.color = Color.Lerp(_baseColor, critTintColor, t * t);
        }

        private void ResetVisuals()
        {
            _scale = 1f;
            _velocity = 0f;
            _tintTimer = 0f;
            _spawnPending = false;
            if (scaleTarget != null) scaleTarget.localScale = _baseScale;
            if (tintTarget != null) tintTarget.color = _baseColor;
        }
    }
}
