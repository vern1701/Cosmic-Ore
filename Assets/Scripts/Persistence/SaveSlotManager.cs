using System;
using System.IO;
using System.Text;
using CosmicOre.Numbers;
using UnityEngine;

namespace CosmicOre.Persistence
{
    public readonly struct OfflineProgressReport
    {
        public double RawElapsedSeconds { get; }
        public double ClampedSecondsApplied { get; }
        public HyperDouble GoldEarned { get; }
        public HyperDouble ShardsEarned { get; }

        public OfflineProgressReport(double rawElapsedSeconds, double clampedSecondsApplied, HyperDouble goldEarned, HyperDouble shardsEarned)
        {
            RawElapsedSeconds = rawElapsedSeconds;
            ClampedSecondsApplied = clampedSecondsApplied;
            GoldEarned = goldEarned;
            ShardsEarned = shardsEarned;
        }
    }

    public class SaveSlotManager
    {
        public const double DefaultMaxOfflineSeconds = 24.0 * 3600.0;
        public const double OfflineEfficiency = 0.50;

        private readonly AtomicSaveService _saveService;
        private SaveSlotsManifest _manifest;

        public int ActiveSlotIndex { get; private set; } = -1;
        public string ActiveProfileName { get; set; } = "Cosmic Miner";
        public double ActivePlaytimeSeconds { get; set; }
        public double MaxOfflineSeconds { get; set; } = DefaultMaxOfflineSeconds;

        public SaveSlotManager(AtomicSaveService saveService = null)
        {
            _saveService = saveService ?? new AtomicSaveService();
            LoadOrRebuildManifest();
        }

        public SaveSlotMetadata GetSlotMetadata(int slotIndex)
        {
            if (!_saveService.IsValidSlot(slotIndex)) return null;
            return _manifest.slots[slotIndex];
        }

        public SaveSlotMetadata[] GetAllSlotMetadata()
        {
            var copy = new SaveSlotMetadata[AtomicSaveService.MaxSlots];
            Array.Copy(_manifest.slots, copy, AtomicSaveService.MaxSlots);
            return copy;
        }

        public bool SaveActiveSession(CosmicOreSession session, long? utcTicksOverride = null)
        {
            if (!_saveService.IsValidSlot(ActiveSlotIndex)) return false;
            return SaveSessionToSlot(ActiveSlotIndex, session, ActiveProfileName, ActivePlaytimeSeconds, utcTicksOverride);
        }

        public bool SaveSessionToSlot(
            int slotIndex,
            CosmicOreSession session,
            string profileName = null,
            double totalPlaytimeSeconds = 0.0,
            long? utcTicksOverride = null)
        {
            if (!_saveService.IsValidSlot(slotIndex) || session == null) return false;

            string resolvedName = string.IsNullOrWhiteSpace(profileName)
                ? (_manifest.slots[slotIndex]?.profileName ?? $"Slot {slotIndex + 1}")
                : profileName;

            CosmicOreSaveData dto = CosmicOreSaveData.CaptureFromSession(session, resolvedName, totalPlaytimeSeconds, utcTicksOverride);
            string payloadJson = dto.ToJson(prettyPrint: false);

            if (!_saveService.WriteSlotJson(slotIndex, payloadJson, dto.schemaVersion))
                return false;

            ActiveSlotIndex = slotIndex;
            ActiveProfileName = resolvedName;
            ActivePlaytimeSeconds = dto.totalPlaytimeSeconds;

            UpdateManifestEntry(slotIndex, dto);
            SaveManifestToDisk();
            return true;
        }

        public SaveLoadResult<OfflineProgressReport> LoadSlotIntoSession(
            int slotIndex,
            CosmicOreSession targetSession,
            long? currentUtcTicksOverride = null)
        {
            if (targetSession == null) throw new ArgumentNullException(nameof(targetSession));

            SaveLoadResult<string> rawResult = _saveService.ReadSlotJson(slotIndex);
            if (!rawResult.IsSuccess)
            {
                return new SaveLoadResult<OfflineProgressReport>(rawResult.Status, default, rawResult.Message);
            }

            CosmicOreSaveData dto;
            try
            {
                dto = CosmicOreSaveData.FromJson(rawResult.Data);
            }
            catch (FormatException)
            {
                return new SaveLoadResult<OfflineProgressReport>(SaveLoadStatus.CorruptedOrTampered, default, "Failed to deserialize save DTO.");
            }

            dto.ApplyToSession(targetSession);

            ActiveSlotIndex = slotIndex;
            ActiveProfileName = dto.profileName;
            ActivePlaytimeSeconds = dto.totalPlaytimeSeconds;

            long nowTicks = currentUtcTicksOverride ?? DateTime.UtcNow.Ticks;
            OfflineProgressReport report = ApplyUtcOfflineProgress(targetSession, dto.lastSavedUtcTicks, nowTicks);

            UpdateManifestEntry(slotIndex, dto);
            SaveManifestToDisk();

            return new SaveLoadResult<OfflineProgressReport>(rawResult.Status, report, rawResult.Message);
        }

        public void DeleteSlot(int slotIndex)
        {
            if (!_saveService.IsValidSlot(slotIndex)) return;

            _saveService.DeleteSlot(slotIndex);
            _manifest.slots[slotIndex] = CreateEmptyMetadata(slotIndex);
            if (ActiveSlotIndex == slotIndex)
            {
                ActiveSlotIndex = -1;
                ActivePlaytimeSeconds = 0.0;
            }
            SaveManifestToDisk();
        }

        public string ExportSessionToString(CosmicOreSession session, string profileName = null, double totalPlaytimeSeconds = 0.0)
        {
            CosmicOreSaveData dto = CosmicOreSaveData.CaptureFromSession(session, profileName ?? ActiveProfileName, totalPlaytimeSeconds);
            string payloadJson = dto.ToJson(prettyPrint: false);
            return _saveService.ExportToBase64String(payloadJson, dto.schemaVersion);
        }

        public SaveLoadResult<OfflineProgressReport> ImportStringIntoSlot(
            int slotIndex,
            string base64String,
            CosmicOreSession targetSession,
            long? currentUtcTicksOverride = null)
        {
            if (!_saveService.IsValidSlot(slotIndex))
                return new SaveLoadResult<OfflineProgressReport>(SaveLoadStatus.InvalidSlot, default, "Invalid target slot.");

            SaveLoadResult<string> importResult = _saveService.ImportFromBase64String(base64String);
            if (!importResult.IsSuccess)
                return new SaveLoadResult<OfflineProgressReport>(importResult.Status, default, importResult.Message);

            CosmicOreSaveData dto;
            try
            {
                dto = CosmicOreSaveData.FromJson(importResult.Data);
            }
            catch (FormatException)
            {
                return new SaveLoadResult<OfflineProgressReport>(SaveLoadStatus.CorruptedOrTampered, default, "Invalid save payload.");
            }

            if (!_saveService.WriteSlotJson(slotIndex, importResult.Data, dto.schemaVersion))
                return new SaveLoadResult<OfflineProgressReport>(SaveLoadStatus.CorruptedOrTampered, default, "Failed to write imported save.");

            return LoadSlotIntoSession(slotIndex, targetSession, currentUtcTicksOverride);
        }

        public OfflineProgressReport ApplyUtcOfflineProgress(CosmicOreSession session, long lastSavedUtcTicks, long currentUtcTicks)
        {
            if (lastSavedUtcTicks <= 0 || currentUtcTicks <= lastSavedUtcTicks)
            {
                return new OfflineProgressReport(0.0, 0.0, HyperDouble.Zero, HyperDouble.Zero);
            }

            double rawSeconds = TimeSpan.FromTicks(currentUtcTicks - lastSavedUtcTicks).TotalSeconds;
            double clampedSeconds = Math.Max(0.0, Math.Min(MaxOfflineSeconds, rawSeconds));

            session.TickSkills(clampedSeconds);

            HyperDouble dps = session.Mining.EffectiveDps;
            if (clampedSeconds <= 0.0 || dps <= HyperDouble.Zero)
            {
                return new OfflineProgressReport(rawSeconds, clampedSeconds, HyperDouble.Zero, HyperDouble.Zero);
            }

            HyperDouble effectiveOfflineDps = dps * (HyperDouble)OfflineEfficiency;
            HyperDouble totalOfflineDamage = effectiveOfflineDps * (HyperDouble)clampedSeconds;
            HyperDouble oreMaxHp = session.Mining.CurrentOreMaxHp > HyperDouble.Zero
                ? session.Mining.CurrentOreMaxHp
                : (HyperDouble)10.0;

            HyperDouble estimatedBreaks = totalOfflineDamage / oreMaxHp;
            HyperDouble goldPerBreak = session.Mining.CalculateBaseGoldDrop(session.Mining.ExactCurrentFloor);
            HyperDouble shardsPerBreak = session.Mining.CalculateCosmicShardDrop(session.Mining.ExactCurrentFloor);

            HyperDouble goldEarned = estimatedBreaks * goldPerBreak;
            HyperDouble shardsEarned = estimatedBreaks * shardsPerBreak;

            if (goldEarned > HyperDouble.Zero)
                session.Wallet.Add(CurrencyType.Gold, goldEarned);
            if (shardsEarned > HyperDouble.Zero)
                session.Wallet.Add(CurrencyType.CosmicShards, shardsEarned);

            return new OfflineProgressReport(rawSeconds, clampedSeconds, goldEarned, shardsEarned);
        }

        public void LoadOrRebuildManifest()
        {
            string manifestPath = _saveService.GetManifestPath();
            if (File.Exists(manifestPath))
            {
                try
                {
                    string json = File.ReadAllText(manifestPath, Encoding.UTF8);
                    SaveSlotsManifest loaded = JsonUtility.FromJson<SaveSlotsManifest>(json);
                    if (loaded != null && loaded.slots != null && loaded.slots.Length == AtomicSaveService.MaxSlots)
                    {
                        _manifest = loaded;
                        return;
                    }
                }
                catch (Exception)
                {
                }
            }

            RebuildManifestFromDisk();
        }

        public void RebuildManifestFromDisk()
        {
            _manifest = new SaveSlotsManifest();
            for (int i = 0; i < AtomicSaveService.MaxSlots; i++)
            {
                SaveLoadResult<string> res = _saveService.ReadSlotJson(i);
                if (res.IsSuccess)
                {
                    CosmicOreSaveData dto = CosmicOreSaveData.FromJson(res.Data);
                    if (dto != null)
                    {
                        UpdateManifestEntry(i, dto);
                        continue;
                    }
                }
                _manifest.slots[i] = CreateEmptyMetadata(i);
            }
            SaveManifestToDisk();
        }

        private void UpdateManifestEntry(int slotIndex, CosmicOreSaveData dto)
        {
            HyperDouble gold = HyperDouble.Zero;
            if (dto.currencies != null)
            {
                for (int i = 0; i < dto.currencies.Count; i++)
                {
                    if (dto.currencies[i].currencyType == (int)CurrencyType.Gold &&
                        HyperDouble.TryParseStorageString(dto.currencies[i].amount, out HyperDouble parsedGold))
                    {
                        gold = parsedGold;
                        break;
                    }
                }
            }

            int highestFloor = 1;
            if (dto.mining != null &&
                HyperDouble.TryParseStorageString(dto.mining.exactHighestUnlockedFloor, out HyperDouble parsedFloor))
            {
                highestFloor = parsedFloor.Exponent >= 10
                    ? int.MaxValue
                    : (int)Math.Round(parsedFloor.Mantissa * Math.Pow(10.0, (long)parsedFloor.Exponent));
            }

            _manifest.slots[slotIndex] = new SaveSlotMetadata
            {
                slotIndex = slotIndex,
                isOccupied = true,
                profileName = dto.profileName,
                highestFloor = Math.Max(1, highestFloor),
                awakeningCount = dto.awakeningCount,
                formattedGold = gold.ToString(),
                lastSavedUtcTicks = dto.lastSavedUtcTicks,
                totalPlaytimeSeconds = dto.totalPlaytimeSeconds,
                hasBackup = File.Exists(_saveService.GetBackupPath(slotIndex))
            };
        }

        private static SaveSlotMetadata CreateEmptyMetadata(int slotIndex)
        {
            return new SaveSlotMetadata
            {
                slotIndex = slotIndex,
                isOccupied = false,
                profileName = $"Empty Slot {slotIndex + 1}",
                highestFloor = 0,
                awakeningCount = 0,
                formattedGold = "0",
                lastSavedUtcTicks = 0,
                totalPlaytimeSeconds = 0.0,
                hasBackup = false
            };
        }

        private void SaveManifestToDisk()
        {
            Directory.CreateDirectory(_saveService.SaveDirectory);
            string json = JsonUtility.ToJson(_manifest, prettyPrint: true);
            File.WriteAllText(_saveService.GetManifestPath(), json, new UTF8Encoding(false));
        }
    }
}
