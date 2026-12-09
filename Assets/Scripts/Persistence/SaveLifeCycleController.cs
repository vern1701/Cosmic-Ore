using System;
using CosmicOre.Numbers;
using UnityEngine;

namespace CosmicOre.Persistence
{
    /// <summary>
    /// Bridges CosmicOreSession and SaveSlotManager to Unity's runtime lifecycle:
    /// tracks playtime, triggers periodic auto-saves, and saves on pause, quit, or prestige.
    /// </summary>
    public class SaveLifecycleController : MonoBehaviour
    {
        [Header("Auto-Save Settings")]
        [SerializeField] private float autoSaveIntervalSeconds = 45f;
        [SerializeField] private bool autoLoadLastSlotOnStart = true;

        private SaveSlotManager _slotManager;
        private CosmicOreSession _session;
        private float _autoSaveTimer;

        public SaveSlotManager SlotManager => _slotManager;
        public CosmicOreSession Session => _session;
        public OfflineProgressReport LastOfflineReport { get; private set; }

        public event Action<OfflineProgressReport> OnOfflineProgressApplied;
        public event Action<int> OnSessionSaved;

        private void Awake()
        {
            _slotManager = new SaveSlotManager();
            _session = new CosmicOreSession();
            BindSessionEvents(_session);
        }
        public void InitializeForTesting(SaveSlotManager customSlotManager, bool autoLoad = true)
        {
            UnbindSessionEvents(_session);
            _session?.Dispose();

            _slotManager = customSlotManager ?? new SaveSlotManager();
            _session = new CosmicOreSession();
            BindSessionEvents(_session);

            if (autoLoad)
            {
                int mostRecentSlot = FindMostRecentOccupiedSlot();
                if (mostRecentSlot >= 0)
                {
                    LoadSlot(mostRecentSlot);
                }
                else
                {
                    StartNewGameInSlot(0, "Cosmic Miner");
                }
            }
        }
        private void Start()
        {
            if (autoLoadLastSlotOnStart)
            {
                int mostRecentSlot = FindMostRecentOccupiedSlot();
                if (mostRecentSlot >= 0)
                {
                    LoadSlot(mostRecentSlot);
                }
                else
                {
                    StartNewGameInSlot(0, "Cosmic Miner");
                }
            }
        }
        private void Update()
        {
            if (_session == null || _slotManager == null || _slotManager.ActiveSlotIndex < 0)
                return;

            float dt = Time.unscaledDeltaTime;
            _slotManager.ActivePlaytimeSeconds += dt;
            _autoSaveTimer += dt;

            if (_autoSaveTimer >= autoSaveIntervalSeconds)
            {
                _autoSaveTimer = 0f;
                SaveNow();
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                SaveNow();
            }
        }

        private void OnApplicationQuit()
        {
            SaveNow();
        }

        private void OnDestroy()
        {
            UnbindSessionEvents(_session);
            _session?.Dispose();
        }

        public bool StartNewGameInSlot(int slotIndex, string profileName)
        {
            UnbindSessionEvents(_session);
            _session?.Dispose();

            _session = new CosmicOreSession();
            BindSessionEvents(_session);

            _autoSaveTimer = 0f;
            bool saved = _slotManager.SaveSessionToSlot(slotIndex, _session, profileName, 0.0);
            if (saved)
            {
                OnSessionSaved?.Invoke(slotIndex);
            }
            return saved;
        }

        public bool LoadSlot(int slotIndex)
        {
            var result = _slotManager.LoadSlotIntoSession(slotIndex, _session);
            if (!result.IsSuccess)
                return false;

            _autoSaveTimer = 0f;
            LastOfflineReport = result.Data;
            if (result.Data.ClampedSecondsApplied > 0.0)
            {
                OnOfflineProgressApplied?.Invoke(result.Data);
            }
            return true;
        }

        public bool SaveNow()
        {
            if (_session == null || _slotManager == null || _slotManager.ActiveSlotIndex < 0)
                return false;

            bool saved = _slotManager.SaveActiveSession(_session);
            if (saved)
            {
                _autoSaveTimer = 0f;
                OnSessionSaved?.Invoke(_slotManager.ActiveSlotIndex);
            }
            return saved;
        }

        private int FindMostRecentOccupiedSlot()
        {
            SaveSlotMetadata[] slots = _slotManager.GetAllSlotMetadata();
            int bestSlot = -1;
            long latestTicks = 0;

            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] != null && slots[i].isOccupied && slots[i].lastSavedUtcTicks > latestTicks)
                {
                    latestTicks = slots[i].lastSavedUtcTicks;
                    bestSlot = i;
                }
            }
            return bestSlot;
        }

        private void BindSessionEvents(CosmicOreSession session)
        {
            if (session == null) return;
            session.OnAwakeningCompleted += HandleMilestoneSave;
            session.Prestige.OnLayerPrestiged += HandlePrestigeSave;
        }

        private void UnbindSessionEvents(CosmicOreSession session)
        {
            if (session == null) return;
            session.OnAwakeningCompleted -= HandleMilestoneSave;
            session.Prestige.OnLayerPrestiged -= HandlePrestigeSave;
        }

        private void HandleMilestoneSave(int awakeningCount) => SaveNow();
        private void HandlePrestigeSave(int layerIndex, HyperDouble earned) => SaveNow();
    }
}
