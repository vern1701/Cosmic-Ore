using System;
using System.Collections.Generic;
using System.Numerics;
using CosmicOre.Crafting;
using CosmicOre.Numbers;

namespace CosmicOre.Automation
{
    public enum WorkerTaskType
    {
        GoldMining,
        ShardHarvesting,
        ElementiumGathering,
        DustScavenging
    }

    public sealed class RefiningJob
    {
        public CraftingDustTier SourceTier { get; }
        public int BatchCount { get; }
        public double DurationSeconds { get; }
        public double ProgressSeconds { get; internal set; }

        internal RefiningJob(CraftingDustTier sourceTier, int batchCount, double durationSeconds)
        {
            SourceTier = sourceTier;
            BatchCount = batchCount;
            DurationSeconds = durationSeconds;
        }
    }

    public sealed class WorkerAndRefiningModel
    {
        public const int UnlockFloor = 401;
        public const double GoldMiningBaseRate = 1.0;
        public const double ShardHarvestingBaseRate = 0.1;
        public const double ElementiumGatheringBaseRate = 0.01;
        public const double DustScavengingBaseRate = 1.0;
        public const long DustPerRefiningBatch = 10;
        public const double BaseRefiningSecondsPerBatch = 10.0;

        private readonly int[] _assignedWorkers = new int[4];
        private readonly Queue<RefiningJob> _refiningQueue = new Queue<RefiningJob>();
        private HyperDouble _fractionalDustProduction = HyperDouble.Zero;

        public int HighestPassedFloor { get; private set; }
        public bool IsUnlocked => HighestPassedFloor >= UnlockFloor;
        public int TotalWorkersOwned { get; private set; }
        public int WorkerLevel { get; private set; } = 1;
        public int TotalWorkersAssigned =>
            _assignedWorkers[0] + _assignedWorkers[1] + _assignedWorkers[2] + _assignedWorkers[3];
        public IReadOnlyCollection<RefiningJob> RefiningQueue => _refiningQueue;
        public bool AutoUpgradePickaxe { get; set; }
        public bool AutoUpgradeWorkers { get; set; }
        public bool AutoRefineCommonDust { get; set; }
        public HyperDouble FractionalDustProduction => _fractionalDustProduction;

        public WorkerAndRefiningModel(int highestPassedFloor = 0)
        {
            HighestPassedFloor = Math.Max(0, highestPassedFloor);
        }

        public void SetHighestPassedFloor(int floor)
        {
            HighestPassedFloor = Math.Max(HighestPassedFloor, Math.Max(0, floor));
        }

        public int GetAssignedWorkerCount(WorkerTaskType task)
        {
            return _assignedWorkers[GetTaskIndex(task)];
        }

        public HyperDouble GetWorkerHireCost()
        {
            return (HyperDouble)1000.0 * Power(1.35, TotalWorkersOwned);
        }

        public HyperDouble GetWorkerUpgradeCost()
        {
            return (HyperDouble)50.0 * Power(1.5, WorkerLevel - 1);
        }

        public bool HireWorker(CurrencyWallet wallet)
        {
            ValidateWallet(wallet);
            if (!IsUnlocked || TotalWorkersOwned == int.MaxValue)
                return false;

            HyperDouble cost = GetWorkerHireCost();
            if (!wallet.TrySpend(CurrencyType.Gold, cost))
                return false;

            TotalWorkersOwned++;
            return true;
        }

        public bool UpgradeWorkers(CurrencyWallet wallet)
        {
            ValidateWallet(wallet);
            if (!IsUnlocked || WorkerLevel == int.MaxValue)
                return false;

            HyperDouble cost = GetWorkerUpgradeCost();
            if (!wallet.TrySpend(CurrencyType.CosmicShards, cost))
                return false;

            WorkerLevel++;
            return true;
        }

        public bool AssignWorkers(WorkerTaskType task, int count)
        {
            int index = GetTaskIndex(task);
            if (!IsUnlocked || count <= 0 || count > TotalWorkersOwned - TotalWorkersAssigned)
                return false;

            _assignedWorkers[index] += count;
            return true;
        }

        public bool UnassignWorkers(WorkerTaskType task, int count)
        {
            int index = GetTaskIndex(task);
            if (count <= 0 || count > _assignedWorkers[index])
                return false;

            _assignedWorkers[index] -= count;
            return true;
        }

        public void TickProduction(double deltaSeconds, CurrencyWallet wallet, SmithCraftingModel smithModel = null)
        {
            ValidateDeltaSeconds(deltaSeconds);
            ValidateWallet(wallet);
            if (!IsUnlocked || deltaSeconds == 0.0)
                return;

            HyperDouble workerMultiplier = Power(1.15, WorkerLevel - 1);
            AddProduction(wallet, WorkerTaskType.GoldMining, CurrencyType.Gold, GoldMiningBaseRate, workerMultiplier, deltaSeconds);
            AddProduction(wallet, WorkerTaskType.ShardHarvesting, CurrencyType.CosmicShards, ShardHarvestingBaseRate, workerMultiplier, deltaSeconds);
            AddProduction(wallet, WorkerTaskType.ElementiumGathering, CurrencyType.Elementium, ElementiumGatheringBaseRate, workerMultiplier, deltaSeconds);

            if (smithModel != null && _assignedWorkers[(int)WorkerTaskType.DustScavenging] > 0)
            {
                HyperDouble dust = (HyperDouble)_assignedWorkers[(int)WorkerTaskType.DustScavenging] *
                    (HyperDouble)DustScavengingBaseRate * workerMultiplier * (HyperDouble)deltaSeconds + _fractionalDustProduction;
                long wholeDust = GetWholeUnits(dust);
                if (wholeDust > 0)
                {
                    smithModel.AddDust(CraftingDustTier.CommonDust, wholeDust);
                    _fractionalDustProduction = dust - (HyperDouble)wholeDust;
                }
                else
                {
                    _fractionalDustProduction = dust;
                }
            }
        }

        public bool StartRefining(CraftingDustTier sourceTier, int batchCount, SmithCraftingModel smithModel)
        {
            if (smithModel == null)
                throw new ArgumentNullException(nameof(smithModel));
            if (!IsUnlocked)
                return false;
            if (!Enum.IsDefined(typeof(CraftingDustTier), sourceTier))
                throw new ArgumentOutOfRangeException(nameof(sourceTier));
            if (sourceTier == CraftingDustTier.StarlightDust)
                throw new ArgumentOutOfRangeException(nameof(sourceTier), "Starlight Dust is already the highest tier.");
            if (batchCount <= 0)
                throw new ArgumentOutOfRangeException(nameof(batchCount), "Batch count must be positive.");

            long dustCost = checked((long)batchCount * DustPerRefiningBatch);
            double speedMultiplier = ToDouble(Power(1.15, WorkerLevel - 1));
            double duration = BaseRefiningSecondsPerBatch * batchCount / speedMultiplier;
            if (duration < double.Epsilon)
                duration = double.Epsilon;

            var job = new RefiningJob(sourceTier, batchCount, duration);
            if (!smithModel.TryConsumeDust(sourceTier, dustCost))
                return false;

            _refiningQueue.Enqueue(job);
            return true;
        }

        public void TickRefining(double deltaSeconds, SmithCraftingModel smithModel)
        {
            ValidateDeltaSeconds(deltaSeconds);
            if (smithModel == null)
                throw new ArgumentNullException(nameof(smithModel));
            if (!IsUnlocked || deltaSeconds == 0.0)
                return;

            double remainingSeconds = deltaSeconds;
            while (remainingSeconds > 0.0 && _refiningQueue.Count > 0)
            {
                RefiningJob job = _refiningQueue.Peek();
                double secondsRemaining = job.DurationSeconds - job.ProgressSeconds;
                if (remainingSeconds < secondsRemaining)
                {
                    job.ProgressSeconds += remainingSeconds;
                    break;
                }

                remainingSeconds -= secondsRemaining;
                job.ProgressSeconds = job.DurationSeconds;
                long output = job.BatchCount;
                CraftingDustTier outputTier = (CraftingDustTier)((int)job.SourceTier + 1);
                smithModel.AddDust(outputTier, output);
                _refiningQueue.Dequeue();
            }
        }

        public void SetAllAutoToggles(bool enabled)
        {
            AutoUpgradePickaxe = enabled;
            AutoUpgradeWorkers = enabled;
            AutoRefineCommonDust = enabled;
        }

        private void AddProduction(
            CurrencyWallet wallet,
            WorkerTaskType task,
            CurrencyType currency,
            double baseRate,
            HyperDouble workerMultiplier,
            double deltaSeconds)
        {
            int assigned = _assignedWorkers[(int)task];
            if (assigned == 0)
                return;

            HyperDouble amount = (HyperDouble)assigned * (HyperDouble)baseRate * workerMultiplier * (HyperDouble)deltaSeconds;
            wallet.Add(currency, amount);
        }

        private static int GetTaskIndex(WorkerTaskType task)
        {
            if (!Enum.IsDefined(typeof(WorkerTaskType), task))
                throw new ArgumentOutOfRangeException(nameof(task));
            return (int)task;
        }

        private static void ValidateWallet(CurrencyWallet wallet)
        {
            if (wallet == null)
                throw new ArgumentNullException(nameof(wallet));
        }

        private static void ValidateDeltaSeconds(double deltaSeconds)
        {
            if (double.IsNaN(deltaSeconds) || double.IsInfinity(deltaSeconds) || deltaSeconds < 0.0)
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), "Elapsed time must be finite and non-negative.");
        }

        private static HyperDouble Power(double value, int exponent)
        {
            HyperDouble result = HyperDouble.One;
            HyperDouble factor = (HyperDouble)value;
            while (exponent > 0)
            {
                if ((exponent & 1) != 0)
                    result *= factor;
                exponent >>= 1;
                if (exponent > 0)
                    factor *= factor;
            }

            return result;
        }

        private static double ToDouble(HyperDouble value)
        {
            if (value.IsZero)
                return 0.0;
            if (value.Exponent > 308)
                return double.PositiveInfinity;
            if (value.Exponent < -324)
                return 0.0;
            return value.Mantissa * Math.Pow(10.0, (double)value.Exponent);
        }

        public void RestoreState(int highestPassedFloor, int totalWorkersOwned, int workerLevel, int[] assignedWorkers,
            bool autoUpgradePickaxe, bool autoUpgradeWorkers, bool autoRefineCommonDust,
            HyperDouble fractionalDustProduction, IEnumerable<RefiningJob> refiningJobs)
        {
            HighestPassedFloor = Math.Max(0, highestPassedFloor);
            TotalWorkersOwned = Math.Max(0, totalWorkersOwned);
            WorkerLevel = Math.Max(1, workerLevel);
            Array.Clear(_assignedWorkers, 0, _assignedWorkers.Length);
            int assigned = 0;
            if (assignedWorkers != null)
            {
                int count = Math.Min(assignedWorkers.Length, _assignedWorkers.Length);
                for (int i = 0; i < count; i++)
                {
                    _assignedWorkers[i] = Math.Max(0, assignedWorkers[i]);
                    assigned = checked(assigned + _assignedWorkers[i]);
                }
            }
            if (assigned > TotalWorkersOwned)
            {
                int remaining = TotalWorkersOwned;
                for (int i = 0; i < _assignedWorkers.Length; i++)
                {
                    _assignedWorkers[i] = Math.Min(_assignedWorkers[i], remaining);
                    remaining -= _assignedWorkers[i];
                }
            }
            AutoUpgradePickaxe = autoUpgradePickaxe;
            AutoUpgradeWorkers = autoUpgradeWorkers;
            AutoRefineCommonDust = autoRefineCommonDust;
            _fractionalDustProduction = fractionalDustProduction.Sign < 0 ? HyperDouble.Zero : fractionalDustProduction;
            _refiningQueue.Clear();
            if (refiningJobs != null)
            {
                foreach (RefiningJob job in refiningJobs)
                {
                    if (job != null)
                        _refiningQueue.Enqueue(job);
                }
            }
        }

        private static long GetWholeUnits(HyperDouble value)
        {
            if (value <= HyperDouble.Zero)
                return 0;
            if (value.Exponent < BigInteger.Zero)
                return 0;
            if (value.Exponent > 18)
                throw new OverflowException("The dust production exceeds the supported count.");

            double numericValue = value.Mantissa * Math.Pow(10.0, (double)value.Exponent);
            if (numericValue >= 9223372036854775808.0)
                throw new OverflowException("The dust production exceeds the supported count.");
            return (long)numericValue;
        }
    }
}
