using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using CosmicOre.Numbers;
using UnityEngine;

namespace CosmicOre.Persistence
{
    [Serializable]
    public class SignedSaveEnvelope
    {
        public int schemaVersion = CosmicOreSaveData.CurrentSchemaVersion;
        public string payloadJson;
        public string hmacSha256;
    }

    [Serializable]
    public class SaveSlotMetadata
    {
        public int slotIndex;
        public bool isOccupied;
        public string profileName;
        public int highestFloor;
        public int awakeningCount;
        public string formattedGold;
        public long lastSavedUtcTicks;
        public double totalPlaytimeSeconds;
        public bool hasBackup;
    }

    [Serializable]
    public class SaveSlotsManifest
    {
        public int version = 1;
        public SaveSlotMetadata[] slots = new SaveSlotMetadata[3];
    }

    public enum SaveLoadStatus
    {
        Success,
        RecoveredFromBackup,
        NotFound,
        CorruptedOrTampered,
        InvalidSlot
    }

    public readonly struct SaveLoadResult<T>
    {
        public SaveLoadStatus Status { get; }
        public T Data { get; }
        public string Message { get; }

        public bool IsSuccess => Status == SaveLoadStatus.Success || Status == SaveLoadStatus.RecoveredFromBackup;

        public SaveLoadResult(SaveLoadStatus status, T data, string message)
        {
            Status = status;
            Data = data;
            Message = message;
        }
    }

    /// <summary>
    /// Handles atomic Write-Verify-Swap file I/O, HMAC-SHA256 integrity verification,
    /// .bak fallback recovery, and Base64 string import/export for 3 fixed save slots.
    /// </summary>
    public class AtomicSaveService
    {
        public const int MaxSlots = 3;
        private readonly string _saveDirectory;
        private readonly byte[] _hmacKey;

        public string SaveDirectory => _saveDirectory;

        public AtomicSaveService(string saveDirectory = null, string secretPepper = "CosmicOre_Phase5_Integrity_v1")
        {
            _saveDirectory = string.IsNullOrWhiteSpace(saveDirectory)
                ? Path.Combine(Application.persistentDataPath, "Saves")
                : saveDirectory;

            _hmacKey = Encoding.UTF8.GetBytes(secretPepper);
            Directory.CreateDirectory(_saveDirectory);
        }

        public string GetPrimaryPath(int slotIndex) => Path.Combine(_saveDirectory, $"slot_{slotIndex}.json");
        public string GetTempPath(int slotIndex) => Path.Combine(_saveDirectory, $"slot_{slotIndex}.tmp");
        public string GetBackupPath(int slotIndex) => Path.Combine(_saveDirectory, $"slot_{slotIndex}.bak");
        public string GetManifestPath() => Path.Combine(_saveDirectory, "slots_manifest.json");

        public bool IsValidSlot(int slotIndex) => slotIndex >= 0 && slotIndex < MaxSlots;

        public bool WriteSlotJson(int slotIndex, string payloadJson, int schemaVersion = CosmicOreSaveData.CurrentSchemaVersion)
        {
            if (!IsValidSlot(slotIndex) || string.IsNullOrEmpty(payloadJson))
                return false;

            Directory.CreateDirectory(_saveDirectory);

            string envelopeJson = WrapAndSign(payloadJson, schemaVersion);
            string tempPath = GetTempPath(slotIndex);
            string primaryPath = GetPrimaryPath(slotIndex);
            string backupPath = GetBackupPath(slotIndex);

            // 1. Write to temp file and flush to disk
            using (var fs = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None, 4096, FileOptions.WriteThrough))
            using (var writer = new StreamWriter(fs, new UTF8Encoding(false)))
            {
                writer.Write(envelopeJson);
                writer.Flush();
            }

            // 2. Verify temp file integrity before touching primary/backup
            if (!TryReadAndVerifyFile(tempPath, out _))
            {
                if (File.Exists(tempPath)) File.Delete(tempPath);
                return false;
            }

            // 3. Rotate existing primary to .bak, then promote .tmp to primary
            if (File.Exists(primaryPath))
            {
                File.Copy(primaryPath, backupPath, overwrite: true);
                File.Delete(primaryPath);
            }

            File.Move(tempPath, primaryPath);
            return true;
        }

        public SaveLoadResult<string> ReadSlotJson(int slotIndex)
        {
            if (!IsValidSlot(slotIndex))
                return new SaveLoadResult<string>(SaveLoadStatus.InvalidSlot, null, $"Slot {slotIndex} is out of range.");

            string primaryPath = GetPrimaryPath(slotIndex);
            string backupPath = GetBackupPath(slotIndex);

            bool primaryExists = File.Exists(primaryPath);
            bool backupExists = File.Exists(backupPath);

            if (!primaryExists && !backupExists)
                return new SaveLoadResult<string>(SaveLoadStatus.NotFound, null, $"No save files found for slot {slotIndex}.");

            if (primaryExists && TryReadAndVerifyFile(primaryPath, out SignedSaveEnvelope primaryEnv))
            {
                return new SaveLoadResult<string>(SaveLoadStatus.Success, primaryEnv.payloadJson, "Loaded primary save.");
            }

            if (backupExists && TryReadAndVerifyFile(backupPath, out SignedSaveEnvelope backupEnv))
            {
                // Restore healthy backup over corrupted primary
                File.Copy(backupPath, primaryPath, overwrite: true);
                return new SaveLoadResult<string>(SaveLoadStatus.RecoveredFromBackup, backupEnv.payloadJson, "Recovered from .bak file.");
            }

            return new SaveLoadResult<string>(SaveLoadStatus.CorruptedOrTampered, null, $"Save slot {slotIndex} failed HMAC verification.");
        }

        public void DeleteSlot(int slotIndex)
        {
            if (!IsValidSlot(slotIndex)) return;

            string[] paths = { GetPrimaryPath(slotIndex), GetTempPath(slotIndex), GetBackupPath(slotIndex) };
            for (int i = 0; i < paths.Length; i++)
            {
                if (File.Exists(paths[i]))
                    File.Delete(paths[i]);
            }
        }

        public string ExportToBase64String(string payloadJson, int schemaVersion = CosmicOreSaveData.CurrentSchemaVersion)
        {
            string envelopeJson = WrapAndSign(payloadJson, schemaVersion);
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(envelopeJson));
        }

        public SaveLoadResult<string> ImportFromBase64String(string base64Text)
        {
            if (string.IsNullOrWhiteSpace(base64Text))
                return new SaveLoadResult<string>(SaveLoadStatus.CorruptedOrTampered, null, "Empty import string.");

            try
            {
                byte[] raw = Convert.FromBase64String(base64Text.Trim());
                string envelopeJson = Encoding.UTF8.GetString(raw);
                if (TryVerifyEnvelopeJson(envelopeJson, out SignedSaveEnvelope env))
                {
                    return new SaveLoadResult<string>(SaveLoadStatus.Success, env.payloadJson, "Import string verified.");
                }
            }
            catch (FormatException)
            {
                // Fall through to CorruptedOrTampered
            }

            return new SaveLoadResult<string>(SaveLoadStatus.CorruptedOrTampered, null, "Import string is invalid or tampered.");
        }

        private string WrapAndSign(string payloadJson, int schemaVersion)
        {
            var envelope = new SignedSaveEnvelope
            {
                schemaVersion = schemaVersion,
                payloadJson = payloadJson,
                hmacSha256 = ComputeHmac(payloadJson)
            };
            return JsonUtility.ToJson(envelope, prettyPrint: true);
        }

        private bool TryReadAndVerifyFile(string path, out SignedSaveEnvelope envelope)
        {
            envelope = null;
            try
            {
                string raw = File.ReadAllText(path, Encoding.UTF8);
                return TryVerifyEnvelopeJson(raw, out envelope);
            }
            catch (Exception)
            {
                return false;
            }
        }

        private bool TryVerifyEnvelopeJson(string envelopeJson, out SignedSaveEnvelope envelope)
        {
            envelope = null;
            if (string.IsNullOrWhiteSpace(envelopeJson))
                return false;

            try
            {
                envelope = JsonUtility.FromJson<SignedSaveEnvelope>(envelopeJson);
                if (envelope == null || string.IsNullOrEmpty(envelope.payloadJson) || string.IsNullOrEmpty(envelope.hmacSha256))
                    return false;

                string expected = ComputeHmac(envelope.payloadJson);
                return ConstantTimeEquals(expected, envelope.hmacSha256);
            }
            catch (Exception)
            {
                return false;
            }
        }

        private string ComputeHmac(string text)
        {
            using (var hmac = new HMACSHA256(_hmacKey))
            {
                byte[] hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(text));
                var sb = new StringBuilder(hash.Length * 2);
                for (int i = 0; i < hash.Length; i++)
                    sb.Append(hash[i].ToString("x2"));
                return sb.ToString();
            }
        }

        private static bool ConstantTimeEquals(string a, string b)
        {
            if (a == null || b == null || a.Length != b.Length)
                return false;

            int diff = 0;
            for (int i = 0; i < a.Length; i++)
                diff |= a[i] ^ b[i];
            return diff == 0;
        }
    }
}
