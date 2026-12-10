using System;
using System.Collections.Generic;
using System.Globalization;
using CosmicOre.Numbers;

namespace CosmicOre.Systems
{
    public readonly struct PrestigeRunRecord
    {
        public int RunNumber { get; }
        public int PrestigeLayer { get; }
        public string LayerName { get; }
        public HyperDouble HighestFloorReached { get; }
        public double RunDurationSeconds { get; }
        public long TotalClicks { get; }
        public HyperDouble EssencesEarned { get; }
        public long TimestampUtcSeconds { get; }

        public PrestigeRunRecord(
            int runNumber,
            int prestigeLayer,
            string layerName,
            HyperDouble highestFloorReached,
            double runDurationSeconds,
            long totalClicks,
            HyperDouble essencesEarned,
            long timestampUtcSeconds)
        {
            RunNumber = runNumber;
            PrestigeLayer = prestigeLayer;
            LayerName = layerName ?? $"Layer {prestigeLayer}";
            HighestFloorReached = highestFloorReached;
            RunDurationSeconds = Math.Max(0.0, runDurationSeconds);
            TotalClicks = Math.Max(0L, totalClicks);
            EssencesEarned = essencesEarned;
            TimestampUtcSeconds = timestampUtcSeconds;
        }
    }

    public sealed class PrestigeHistorySnapshot
    {
        public int TotalPrestigeCount;
        public HyperDouble LifetimeHighestFloor;
        public HyperDouble LifetimeEssencesEarned;
        public long LifetimeTotalClicks;
        public double FastestRunSeconds;
        public long CurrentRunClicks;
        public double CurrentRunDurationSeconds;
        public List<int> LayerIndices = new List<int>();
        public List<int> LayerResetCounts = new List<int>();
        public List<PrestigeRunRecord> RecentRuns = new List<PrestigeRunRecord>();
    }

    public sealed class PrestigeHistoryModel
    {
        public const int MaxStoredRecentRuns = 100;

        private readonly List<PrestigeRunRecord> _recentRuns = new List<PrestigeRunRecord>();
        private readonly Dictionary<int, int> _resetsPerLayer = new Dictionary<int, int>();

        public int TotalPrestigeCount { get; private set; }
        public HyperDouble LifetimeHighestFloor { get; private set; } = 1;
        public HyperDouble LifetimeEssencesEarned { get; private set; } = 0;
        public long LifetimeTotalClicks { get; private set; }
        public double FastestRunSeconds { get; private set; } = double.PositiveInfinity;

        public long CurrentRunClicks { get; private set; }
        public double CurrentRunDurationSeconds { get; private set; }

        public IReadOnlyList<PrestigeRunRecord> RecentRuns => _recentRuns;
        public void RecordClick(long count = 1)
        {
            if (count <= 0) return;
            CurrentRunClicks += count;
            LifetimeTotalClicks += count;
        }

        public void AdvanceRunTime(double deltaSeconds)
        {
            if (deltaSeconds <= 0.0) return;
            CurrentRunDurationSeconds += deltaSeconds;
        }

        public int GetResetCountForLayer(int prestigeLayer)
        {
            return _resetsPerLayer.TryGetValue(prestigeLayer, out int count) ? count : 0;
        }

        public void RecordPrestigeRun(
            int prestigeLayer,
            string layerName,
            HyperDouble highestFloorReached,
            HyperDouble essencesEarned,
            long timestampUtcSeconds)
        {
            TotalPrestigeCount++;

            int currentLayerCount = GetResetCountForLayer(prestigeLayer);
            _resetsPerLayer[prestigeLayer] = currentLayerCount + 1;

            if (highestFloorReached > LifetimeHighestFloor)
                LifetimeHighestFloor = highestFloorReached;

            if (essencesEarned > 0)
                LifetimeEssencesEarned += essencesEarned;

            double runDuration = Math.Max(0.0, CurrentRunDurationSeconds);
            if (runDuration < FastestRunSeconds)
                FastestRunSeconds = runDuration;

            var record = new PrestigeRunRecord(
                TotalPrestigeCount,
                prestigeLayer,
                layerName,
                highestFloorReached,
                runDuration,
                CurrentRunClicks,
                essencesEarned,
                timestampUtcSeconds);

            _recentRuns.Add(record);
            if (_recentRuns.Count > MaxStoredRecentRuns)
            {
                _recentRuns.RemoveAt(0);
            }

            // Reset per-run counters for the next run
            CurrentRunClicks = 0;
            CurrentRunDurationSeconds = 0.0;
        }

        public static string FormatRunDuration(double totalSeconds)
        {
            if (double.IsNaN(totalSeconds) || double.IsInfinity(totalSeconds) || totalSeconds < 0.0)
                return "--d --h --m --s";

            long wholeSeconds = (long)Math.Floor(totalSeconds);
            long days = wholeSeconds / 86400;
            long hours = (wholeSeconds % 86400) / 3600;
            long minutes = (wholeSeconds % 3600) / 60;
            long seconds = wholeSeconds % 60;

            return $"{days}d:{hours:00}h:{minutes:00}m:{seconds:00}s";
        }

        public static string FormatTimestamp(long utcSeconds, bool useLocalTimezone)
        {
            DateTimeOffset dto = DateTimeOffset.FromUnixTimeSeconds(utcSeconds);
            if (useLocalTimezone)
            {
                DateTimeOffset local = dto.ToLocalTime();
                return local.ToString("yyyy-MM-dd HH:mm:ss zzz", CultureInfo.InvariantCulture);
            }

            return dto.ToString("yyyy-MM-dd HH:mm:ss 'UTC'", CultureInfo.InvariantCulture);
        }

        public PrestigeHistorySnapshot CaptureState()
        {
            var snap = new PrestigeHistorySnapshot
            {
                TotalPrestigeCount = TotalPrestigeCount,
                LifetimeHighestFloor = LifetimeHighestFloor,
                LifetimeEssencesEarned = LifetimeEssencesEarned,
                LifetimeTotalClicks = LifetimeTotalClicks,
                FastestRunSeconds = FastestRunSeconds,
                CurrentRunClicks = CurrentRunClicks,
                CurrentRunDurationSeconds = CurrentRunDurationSeconds,
                RecentRuns = new List<PrestigeRunRecord>(_recentRuns)
            };

            foreach (var kvp in _resetsPerLayer)
            {
                snap.LayerIndices.Add(kvp.Key);
                snap.LayerResetCounts.Add(kvp.Value);
            }

            return snap;
        }

        public void RestoreState(PrestigeHistorySnapshot snap)
        {
            if (snap == null) return;

            TotalPrestigeCount = Math.Max(0, snap.TotalPrestigeCount);
            LifetimeHighestFloor = snap.LifetimeHighestFloor > 0 ? snap.LifetimeHighestFloor : (HyperDouble)1.0;
            LifetimeEssencesEarned = snap.LifetimeEssencesEarned > 0 ? snap.LifetimeEssencesEarned : HyperDouble.Zero;
            LifetimeTotalClicks = Math.Max(0L, snap.LifetimeTotalClicks);
            FastestRunSeconds = double.IsPositiveInfinity(snap.FastestRunSeconds) || double.IsNaN(snap.FastestRunSeconds)
                ? double.PositiveInfinity
                : Math.Max(0.0, snap.FastestRunSeconds);
            CurrentRunClicks = Math.Max(0L, snap.CurrentRunClicks);
            CurrentRunDurationSeconds = Math.Max(0.0, snap.CurrentRunDurationSeconds);

            _resetsPerLayer.Clear();
            if (snap.LayerIndices != null && snap.LayerResetCounts != null)
            {
                int count = Math.Min(snap.LayerIndices.Count, snap.LayerResetCounts.Count);
                for (int i = 0; i < count; i++)
                {
                    _resetsPerLayer[snap.LayerIndices[i]] = Math.Max(0, snap.LayerResetCounts[i]);
                }
            }

            _recentRuns.Clear();
            if (snap.RecentRuns != null)
            {
                int start = Math.Max(0, snap.RecentRuns.Count - MaxStoredRecentRuns);
                for (int i = start; i < snap.RecentRuns.Count; i++)
                {
                    _recentRuns.Add(snap.RecentRuns[i]);
                }
            }
        }
    }
}
