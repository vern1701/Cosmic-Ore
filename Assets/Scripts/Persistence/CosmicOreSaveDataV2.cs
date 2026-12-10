using System;
using System.Collections.Generic;
using System.Globalization;
using CosmicOre.Automation;
using CosmicOre.Combat;
using CosmicOre.Crafting;
using CosmicOre.Economy;
using CosmicOre.Equipment;
using CosmicOre.Numbers;
using CosmicOre.Progression;
using CosmicOre.Security;
using CosmicOre.Systems;
using UnityEngine;

namespace CosmicOre.Persistence
{
    [Serializable]
    public sealed class TaskEntryV2Dto
    {
        public string taskId;
        public string title;
        public bool isMilestone;
        public bool isAccepted;
        public int rarityTierIndex;
        public int objectiveType;
        public string targetAmount;
        public string currentProgress;
        public int rewardType;
        public string rewardAmount;
    }

    [Serializable]
    public sealed class TaskSlotsV2Dto
    {
        public int unlockedSlots;
        public int completedTaskCount;
        public int bountySequence;
        public string permanentTaskDpsMultiplier;
        public List<TaskEntryV2Dto> activeTasks = new List<TaskEntryV2Dto>();
        public List<TaskEntryV2Dto> remainingMilestones = new List<TaskEntryV2Dto>();
    }

    [Serializable]
    public sealed class PrestigeRunV2Dto
    {
        public int runNumber;
        public int prestigeLayer;
        public string layerName;
        public string highestFloorReached;
        public double runDurationSeconds;
        public long totalClicks;
        public string essencesEarned;
        public long timestampUtcSeconds;
    }

    [Serializable]
    public sealed class PrestigeHistoryV2Dto
    {
        public int totalPrestigeCount;
        public string lifetimeHighestFloor;
        public string lifetimeEssencesEarned;
        public long lifetimeTotalClicks;
        public string fastestRunSeconds;
        public long currentRunClicks;
        public double currentRunDurationSeconds;
        public List<int> layerIndices = new List<int>();
        public List<int> layerResetCounts = new List<int>();
        public List<PrestigeRunV2Dto> recentRuns = new List<PrestigeRunV2Dto>();
    }

    [Serializable]
    public sealed class CharacterProgressionV2Dto
    {
        public int level = 1;
        public string currentXp;
        public int unspentStatPoints;
        public int unspentTalentPoints;
        public int[] attributePoints = new int[5];
    }

    [Serializable]
    public sealed class EquipmentItemV2Dto
    {
        public string id;
        public string name;
        public int slot;
        public string setId;
        public int rarityTier;
        public int itemLevel;
        public int enhancementLevel;
        public bool equipped;
        public List<RuneV2Dto> runes = new List<RuneV2Dto>();
    }

    [Serializable]
    public sealed class RuneV2Dto
    {
        public int socketIndex;
        public int statType;
        public double value;
    }

    [Serializable]
    public sealed class EquipmentLoadoutV2Dto
    {
        public int highestPassedFloor;
        public List<EquipmentItemV2Dto> items = new List<EquipmentItemV2Dto>();
    }

    [Serializable]
    public sealed class SmithCraftingV2Dto
    {
        public int highestPassedFloor;
        public long[] dustCounts = new long[4];
    }

    [Serializable]
    public sealed class PassiveSkillTreeV2Dto
    {
        public int highestPassedFloor;
        public List<IdCountV2Dto> nodeRanks = new List<IdCountV2Dto>();
    }

    [Serializable]
    public sealed class IdCountV2Dto
    {
        public string id;
        public int count;
    }

    [Serializable]
    public sealed class RefiningJobV2Dto
    {
        public int sourceTier;
        public int batchCount;
        public double durationSeconds;
        public double progressSeconds;
    }

    [Serializable]
    public sealed class WorkerAndRefiningV2Dto
    {
        public int highestPassedFloor;
        public int totalWorkersOwned;
        public int workerLevel = 1;
        public int[] assignedWorkers = new int[4];
        public bool autoUpgradePickaxe;
        public bool autoUpgradeWorkers;
        public bool autoRefineCommonDust;
        public string fractionalDustProduction;
        public List<RefiningJobV2Dto> refiningQueue = new List<RefiningJobV2Dto>();
    }

    [Serializable]
    public sealed class ActiveResearchV2Dto
    {
        public string topicId;
        public string spentTaskium;
        public double totalDurationSeconds;
        public double elapsedSeconds;
    }

    [Serializable]
    public sealed class LibraryResearchV2Dto
    {
        public int highestPassedFloor;
        public List<IdCountV2Dto> completedTiers = new List<IdCountV2Dto>();
        public List<string> discoveredBiomes = new List<string>();
        public List<string> unlockedLoreEntries = new List<string>();
        public ActiveResearchV2Dto activeResearch;
    }

    [Serializable]
    public sealed class TradeOfferV2Dto
    {
        public string offerId;
        public int inputCurrency;
        public string inputAmount;
        public int outputCurrency;
        public string outputAmount;
        public int maxPurchases;
        public int purchasesMade;
    }

    [Serializable]
    public sealed class TradingPostV2Dto
    {
        public int highestPassedFloor;
        public double secondsUntilRefresh;
        public int rotationSeed;
        public int rotationIndex;
        public List<TradeOfferV2Dto> offers = new List<TradeOfferV2Dto>();
    }

    [Serializable]
    public sealed class WheelSegmentV2Dto
    {
        public string segmentId;
        public string label;
        public int rewardCurrency;
        public string baseAmount;
        public double weight;
    }

    [Serializable]
    public sealed class DailyWheelV2Dto
    {
        public int highestPassedFloor;
        public int currentStreakDays;
        public long lastClaimUtcDayNumber = -1;
        public int freeSpinsAvailable;
        public int bonusSpinTokens;
        public long lastFreeSpinGrantUtcDayNumber = -1;
        public List<WheelSegmentV2Dto> segments = new List<WheelSegmentV2Dto>();
    }

    [Serializable]
    public sealed class ActiveDungeonV2Dto
    {
        public int tier;
        public double timeLimitSeconds;
        public double elapsedSeconds;
        public string bossStartingHp;
        public string bossCurrentHp;
        public string damageDealt;
        public bool isActive;
        public bool wasVictorious;
        public bool wasFailed;
    }

    [Serializable]
    public sealed class DungeonAbyssV2Dto
    {
        public int highestPassedFloor;
        public int highestDungeonCleared;
        public int currentWeather;
        public bool isInAbyss;
        public int currentAbyssDepth;
        public int highestAbyssDepth;
        public string currentAbyssEnemyHp;
        public ActiveDungeonV2Dto currentDungeonRun;
    }

    [Serializable]
    public sealed class PetV2Dto
    {
        public string petId;
        public string name;
        public int rarityTier;
        public int level;
        public int bonusType;
        public double baseBonusPerLevel;
    }

    [Serializable]
    public sealed class GolemV2Dto
    {
        public string golemId;
        public string name;
        public int coreLevel;
        public double baseShieldShatterRatio;
        public double passiveDpsBonusPerLevel;
    }

    [Serializable]
    public sealed class RelicV2Dto
    {
        public string relicId;
        public string name;
        public int rank;
        public int maxRank;
        public int bonusType;
        public double bonusPerRank;
    }

    [Serializable]
    public sealed class PetGolemRelicV2Dto
    {
        public int highestPassedFloor;
        public int maxActivePetSlots = 3;
        public List<PetV2Dto> pets = new List<PetV2Dto>();
        public List<string> activePetIds = new List<string>();
        public List<GolemV2Dto> golems = new List<GolemV2Dto>();
        public string activeGolemId;
        public List<RelicV2Dto> relics = new List<RelicV2Dto>();
    }

    [Serializable]
    public sealed class AntiCheatV2Dto
    {
        public int totalFlaggedAnomalies;
    }

    public partial class CosmicOreSaveData
    {
        public TaskSlotsV2Dto phase6ATasks;
        public PrestigeHistoryV2Dto phase6APrestigeHistory;
        public CharacterProgressionV2Dto phase6BCharacter;
        public EquipmentLoadoutV2Dto phase6BEquipment;
        public SmithCraftingV2Dto phase6BSmithCrafting;
        public PassiveSkillTreeV2Dto phase6CPassiveSkills;
        public WorkerAndRefiningV2Dto phase6CWorkers;
        public LibraryResearchV2Dto phase6CLibraryResearch;
        public TradingPostV2Dto phase6CTradingPost;
        public DailyWheelV2Dto phase6CDailyWheel;
        public DungeonAbyssV2Dto phase6DDungeonAbyss;
        public PetGolemRelicV2Dto phase6DCompanions;
        public AntiCheatV2Dto phase6DAntiCheat;

        public string ToJson(bool prettyPrint = false)
        {
            schemaVersion = CurrentSchemaVersion;
            return JsonUtility.ToJson(this, prettyPrint);
        }

        public static CosmicOreSaveData FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                throw new ArgumentException("Save JSON cannot be empty.", nameof(json));

            CosmicOreSaveData data = JsonUtility.FromJson<CosmicOreSaveData>(json);
            if (data == null)
                throw new FormatException("The save payload did not contain a valid save object.");
            if (data.schemaVersion <= 0 || json.IndexOf("\"schemaVersion\"", StringComparison.Ordinal) < 0)
                data.schemaVersion = 1;
            return data;
        }

        private void CapturePhase6FromSession(CosmicOreSession session)
        {
            TaskSlotSnapshot tasks = session.Tasks.CaptureState();
            phase6ATasks = new TaskSlotsV2Dto
            {
                unlockedSlots = tasks.UnlockedSlots,
                completedTaskCount = tasks.CompletedTaskCount,
                bountySequence = tasks.BountySequence,
                permanentTaskDpsMultiplier = Encode(tasks.PermanentTaskDpsMultiplier)
            };
            AddTasks(phase6ATasks.activeTasks, tasks.ActiveTasks);
            AddTasks(phase6ATasks.remainingMilestones, tasks.RemainingMilestones);

            PrestigeHistorySnapshot history = session.PrestigeHistory.CaptureState();
            phase6APrestigeHistory = new PrestigeHistoryV2Dto
            {
                totalPrestigeCount = history.TotalPrestigeCount,
                lifetimeHighestFloor = Encode(history.LifetimeHighestFloor),
                lifetimeEssencesEarned = Encode(history.LifetimeEssencesEarned),
                lifetimeTotalClicks = history.LifetimeTotalClicks,
                fastestRunSeconds = EncodeDouble(history.FastestRunSeconds),
                currentRunClicks = history.CurrentRunClicks,
                currentRunDurationSeconds = history.CurrentRunDurationSeconds,
                layerIndices = history.LayerIndices,
                layerResetCounts = history.LayerResetCounts
            };
            foreach (PrestigeRunRecord run in history.RecentRuns)
                phase6APrestigeHistory.recentRuns.Add(new PrestigeRunV2Dto
                {
                    runNumber = run.RunNumber,
                    prestigeLayer = run.PrestigeLayer,
                    layerName = run.LayerName,
                    highestFloorReached = Encode(run.HighestFloorReached),
                    runDurationSeconds = run.RunDurationSeconds,
                    totalClicks = run.TotalClicks,
                    essencesEarned = Encode(run.EssencesEarned),
                    timestampUtcSeconds = run.TimestampUtcSeconds
                });

            CharacterProgressionV2Dto character = new CharacterProgressionV2Dto
            {
                level = session.CharacterProgression.Level,
                currentXp = Encode(session.CharacterProgression.CurrentXp),
                unspentStatPoints = session.CharacterProgression.UnspentStatPoints,
                unspentTalentPoints = session.CharacterProgression.UnspentTalentPoints,
                attributePoints = session.CharacterProgression.CaptureAttributePoints()
            };
            phase6BCharacter = character;

            phase6BEquipment = new EquipmentLoadoutV2Dto { highestPassedFloor = session.Equipment.HighestPassedFloor };
            foreach (KeyValuePair<EquipmentSlot, EquipmentItem> entry in session.Equipment.EquippedItems)
                if (entry.Value != null) phase6BEquipment.items.Add(CaptureItem(entry.Value, true));
            foreach (EquipmentItem item in session.Equipment.Inventory)
                phase6BEquipment.items.Add(CaptureItem(item, false));

            phase6BSmithCrafting = new SmithCraftingV2Dto { highestPassedFloor = session.SmithCrafting.HighestPassedFloor };
            for (int i = 0; i < phase6BSmithCrafting.dustCounts.Length; i++)
                phase6BSmithCrafting.dustCounts[i] = session.SmithCrafting.GetDustCount((CraftingDustTier)i);

            phase6CPassiveSkills = new PassiveSkillTreeV2Dto { highestPassedFloor = session.PassiveSkills.HighestPassedFloor };
            foreach (KeyValuePair<string, int> entry in session.PassiveSkills.CaptureNodeRanks())
                phase6CPassiveSkills.nodeRanks.Add(new IdCountV2Dto { id = entry.Key, count = entry.Value });

            phase6CWorkers = new WorkerAndRefiningV2Dto
            {
                highestPassedFloor = session.Workers.HighestPassedFloor,
                totalWorkersOwned = session.Workers.TotalWorkersOwned,
                workerLevel = session.Workers.WorkerLevel,
                assignedWorkers = CaptureAssignedWorkers(session.Workers),
                autoUpgradePickaxe = session.Workers.AutoUpgradePickaxe,
                autoUpgradeWorkers = session.Workers.AutoUpgradeWorkers,
                autoRefineCommonDust = session.Workers.AutoRefineCommonDust,
                fractionalDustProduction = Encode(session.Workers.FractionalDustProduction)
            };
            foreach (RefiningJob job in session.Workers.RefiningQueue)
                phase6CWorkers.refiningQueue.Add(new RefiningJobV2Dto
                {
                    sourceTier = (int)job.SourceTier,
                    batchCount = job.BatchCount,
                    durationSeconds = job.DurationSeconds,
                    progressSeconds = job.ProgressSeconds
                });

            LibraryResearchModel research = session.LibraryResearch;
            phase6CLibraryResearch = new LibraryResearchV2Dto { highestPassedFloor = research.HighestPassedFloor };
            foreach (KeyValuePair<string, int> entry in research.CaptureCompletedTiers())
                phase6CLibraryResearch.completedTiers.Add(new IdCountV2Dto { id = entry.Key, count = entry.Value });
            phase6CLibraryResearch.discoveredBiomes = research.CaptureDiscoveredBiomes();
            phase6CLibraryResearch.unlockedLoreEntries = research.CaptureUnlockedLoreEntries();
            if (research.ActiveResearch != null)
                phase6CLibraryResearch.activeResearch = new ActiveResearchV2Dto
                {
                    topicId = research.ActiveResearch.TopicId,
                    spentTaskium = Encode(research.ActiveResearch.SpentTaskium),
                    totalDurationSeconds = research.ActiveResearch.TotalDurationSeconds,
                    elapsedSeconds = research.ActiveResearch.ElapsedSeconds
                };

            phase6CTradingPost = new TradingPostV2Dto
            {
                highestPassedFloor = session.TradingPost.HighestPassedFloor,
                secondsUntilRefresh = session.TradingPost.SecondsUntilRefresh,
                rotationSeed = session.TradingPost.RotationSeed,
                rotationIndex = session.TradingPost.RotationIndex
            };
            foreach (TradeOffer offer in session.TradingPost.Offers)
                phase6CTradingPost.offers.Add(new TradeOfferV2Dto
                {
                    offerId = offer.OfferId,
                    inputCurrency = (int)offer.InputCurrency,
                    inputAmount = Encode(offer.InputAmount),
                    outputCurrency = (int)offer.OutputCurrency,
                    outputAmount = Encode(offer.OutputAmount),
                    maxPurchases = offer.MaxPurchases,
                    purchasesMade = offer.PurchasesMade
                });

            DailyWheelModel wheel = session.DailyWheel;
            phase6CDailyWheel = new DailyWheelV2Dto
            {
                highestPassedFloor = wheel.HighestPassedFloor,
                currentStreakDays = wheel.CurrentStreakDays,
                lastClaimUtcDayNumber = wheel.LastClaimUtcDayNumber,
                freeSpinsAvailable = wheel.FreeSpinsAvailable,
                bonusSpinTokens = wheel.BonusSpinTokens,
                lastFreeSpinGrantUtcDayNumber = wheel.LastFreeSpinGrantUtcDayNumber
            };
            foreach (WheelRewardSegment segment in wheel.Segments)
                phase6CDailyWheel.segments.Add(new WheelSegmentV2Dto
                {
                    segmentId = segment.SegmentId,
                    label = segment.Label,
                    rewardCurrency = (int)segment.RewardCurrency,
                    baseAmount = Encode(segment.BaseAmount),
                    weight = segment.Weight
                });

            DungeonAbyssModel dungeon = session.DungeonAbyss;
            phase6DDungeonAbyss = new DungeonAbyssV2Dto
            {
                highestPassedFloor = dungeon.HighestPassedFloor,
                highestDungeonCleared = dungeon.HighestDungeonCleared,
                currentWeather = (int)dungeon.CurrentWeather,
                isInAbyss = dungeon.IsInAbyss,
                currentAbyssDepth = dungeon.CurrentAbyssDepth,
                highestAbyssDepth = dungeon.HighestAbyssDepth,
                currentAbyssEnemyHp = Encode(dungeon.CurrentAbyssEnemyHp)
            };
            if (dungeon.CurrentDungeonRun != null)
            {
                ActiveDungeonRun run = dungeon.CurrentDungeonRun;
                phase6DDungeonAbyss.currentDungeonRun = new ActiveDungeonV2Dto
                {
                    tier = run.TierDefinition.Tier,
                    timeLimitSeconds = run.TimeLimitSeconds,
                    elapsedSeconds = run.ElapsedSeconds,
                    bossStartingHp = Encode(run.BossStartingHp),
                    bossCurrentHp = Encode(run.BossCurrentHp),
                    damageDealt = Encode(run.DamageDealt),
                    isActive = run.IsActive,
                    wasVictorious = run.WasVictorious,
                    wasFailed = run.WasFailed
                };
            }

            PetGolemRelicModel companions = session.Companions;
            phase6DCompanions = new PetGolemRelicV2Dto
            {
                highestPassedFloor = companions.HighestPassedFloor,
                maxActivePetSlots = companions.MaxActivePetSlots,
                activePetIds = companions.CaptureActivePetIds()
            };
            foreach (PetInstance pet in companions.CapturePets())
                phase6DCompanions.pets.Add(new PetV2Dto
                {
                    petId = pet.PetId,
                    name = pet.Name,
                    rarityTier = pet.RarityTier,
                    level = pet.Level,
                    bonusType = (int)pet.BonusType,
                    baseBonusPerLevel = pet.BaseBonusPerLevel
                });
            foreach (GolemConstruct golem in companions.CaptureGolems())
                phase6DCompanions.golems.Add(new GolemV2Dto
                {
                    golemId = golem.GolemId,
                    name = golem.Name,
                    coreLevel = golem.CoreLevel,
                    baseShieldShatterRatio = golem.BaseShieldShatterRatio,
                    passiveDpsBonusPerLevel = golem.PassiveDpsBonusPerLevel
                });
            foreach (RelicArtifact relic in companions.CaptureRelics())
                phase6DCompanions.relics.Add(new RelicV2Dto
                {
                    relicId = relic.RelicId,
                    name = relic.Name,
                    rank = relic.Rank,
                    maxRank = relic.MaxRank,
                    bonusType = (int)relic.BonusType,
                    bonusPerRank = relic.BonusPerRank
                });
            phase6DCompanions.activeGolemId = companions.ActiveGolemId;
            phase6DAntiCheat = new AntiCheatV2Dto { totalFlaggedAnomalies = session.AntiCheat.TotalFlaggedAnomalies };
        }

        private void ApplyPhase6ToSession(CosmicOreSession session)
        {
            if (schemaVersion <= 1)
            {
                session.Tasks.RestoreState(new TaskSlotManager().CaptureState());
                return;
            }

            if (phase6ATasks != null)
            {
                TaskSlotSnapshot snapshot = new TaskSlotSnapshot
                {
                    UnlockedSlots = phase6ATasks.unlockedSlots,
                    CompletedTaskCount = phase6ATasks.completedTaskCount,
                    BountySequence = phase6ATasks.bountySequence,
                    PermanentTaskDpsMultiplier = Parse(phase6ATasks.permanentTaskDpsMultiplier, HyperDouble.One),
                    ActiveTasks = RestoreTasks(phase6ATasks.activeTasks),
                    RemainingMilestones = RestoreTasks(phase6ATasks.remainingMilestones)
                };
                session.Tasks.RestoreState(snapshot);
            }
            if (phase6APrestigeHistory != null)
                session.PrestigeHistory.RestoreState(RestoreHistory(phase6APrestigeHistory));
            if (phase6BCharacter != null)
                session.CharacterProgression.RestoreState(phase6BCharacter.level,
                    Parse(phase6BCharacter.currentXp, HyperDouble.Zero), phase6BCharacter.unspentStatPoints,
                    phase6BCharacter.unspentTalentPoints, phase6BCharacter.attributePoints);
            if (phase6BEquipment != null)
                RestoreEquipment(session.Equipment, phase6BEquipment);
            if (phase6BSmithCrafting != null)
                session.SmithCrafting.RestoreState(phase6BSmithCrafting.highestPassedFloor, phase6BSmithCrafting.dustCounts);
            if (phase6CPassiveSkills != null)
                session.PassiveSkills.RestoreState(phase6CPassiveSkills.highestPassedFloor, RestoreIdCounts(phase6CPassiveSkills.nodeRanks));
            if (phase6CWorkers != null)
                RestoreWorkers(session.Workers, phase6CWorkers);
            if (phase6CLibraryResearch != null)
                RestoreResearch(session.LibraryResearch, phase6CLibraryResearch);
            if (phase6CTradingPost != null)
                RestoreTradingPost(session.TradingPost, phase6CTradingPost);
            if (phase6CDailyWheel != null)
                RestoreDailyWheel(session.DailyWheel, phase6CDailyWheel);
            if (phase6DDungeonAbyss != null)
                RestoreDungeon(session.DungeonAbyss, phase6DDungeonAbyss);
            if (phase6DCompanions != null)
                RestoreCompanions(session.Companions, phase6DCompanions);
            if (phase6DAntiCheat != null)
                session.AntiCheat.RestoreFlaggedAnomalies(Math.Max(0, phase6DAntiCheat.totalFlaggedAnomalies));
        }

        private static string Encode(HyperDouble value) => value.ToStorageString();

        private static string EncodeDouble(double value)
        {
            if (double.IsPositiveInfinity(value)) return "Infinity";
            if (double.IsNegativeInfinity(value)) return "-Infinity";
            if (double.IsNaN(value)) return "NaN";
            return value.ToString("R", CultureInfo.InvariantCulture);
        }

        private static double ParseDouble(string value, double fallback)
        {
            if (string.Equals(value, "Infinity", StringComparison.Ordinal)) return double.PositiveInfinity;
            if (string.Equals(value, "-Infinity", StringComparison.Ordinal)) return double.NegativeInfinity;
            if (string.Equals(value, "NaN", StringComparison.Ordinal)) return double.NaN;
            return double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed) ? parsed : fallback;
        }

        private static HyperDouble Parse(string value, HyperDouble fallback)
        {
            return HyperDouble.TryParseStorageString(value, out HyperDouble parsed) ? parsed : fallback;
        }

        private static void AddTasks(List<TaskEntryV2Dto> destination, List<CosmicTask> tasks)
        {
            foreach (CosmicTask task in tasks)
                destination.Add(new TaskEntryV2Dto
                {
                    taskId = task.TaskId,
                    title = task.Title,
                    isMilestone = task.IsMilestone,
                    isAccepted = task.IsAccepted,
                    rarityTierIndex = task.RarityTierIndex,
                    objectiveType = (int)task.ObjectiveType,
                    targetAmount = Encode(task.TargetAmount),
                    currentProgress = Encode(task.CurrentProgress),
                    rewardType = (int)task.RewardType,
                    rewardAmount = Encode(task.RewardAmount)
                });
        }

        private static List<CosmicTask> RestoreTasks(List<TaskEntryV2Dto> entries)
        {
            var tasks = new List<CosmicTask>();
            if (entries == null) return tasks;
            foreach (TaskEntryV2Dto entry in entries)
            {
                if (entry == null || string.IsNullOrWhiteSpace(entry.taskId) ||
                    !Enum.IsDefined(typeof(TaskObjectiveType), entry.objectiveType) ||
                    !Enum.IsDefined(typeof(TaskRewardType), entry.rewardType)) continue;
                tasks.Add(new CosmicTask(entry.taskId, entry.title, entry.isMilestone, Math.Max(0, entry.rarityTierIndex),
                    (TaskObjectiveType)entry.objectiveType, Parse(entry.targetAmount, HyperDouble.One),
                    (TaskRewardType)entry.rewardType, Parse(entry.rewardAmount, HyperDouble.Zero),
                    entry.isAccepted, Parse(entry.currentProgress, HyperDouble.Zero)));
            }
            return tasks;
        }

        private static PrestigeHistorySnapshot RestoreHistory(PrestigeHistoryV2Dto dto)
        {
            var snapshot = new PrestigeHistorySnapshot
            {
                TotalPrestigeCount = dto.totalPrestigeCount,
                LifetimeHighestFloor = Parse(dto.lifetimeHighestFloor, HyperDouble.One),
                LifetimeEssencesEarned = Parse(dto.lifetimeEssencesEarned, HyperDouble.Zero),
                LifetimeTotalClicks = dto.lifetimeTotalClicks,
                FastestRunSeconds = ParseDouble(dto.fastestRunSeconds, double.PositiveInfinity),
                CurrentRunClicks = dto.currentRunClicks,
                CurrentRunDurationSeconds = dto.currentRunDurationSeconds,
                LayerIndices = dto.layerIndices ?? new List<int>(),
                LayerResetCounts = dto.layerResetCounts ?? new List<int>()
            };
            if (dto.recentRuns != null)
                foreach (PrestigeRunV2Dto run in dto.recentRuns)
                    if (run != null)
                        snapshot.RecentRuns.Add(new PrestigeRunRecord(run.runNumber, run.prestigeLayer, run.layerName,
                            Parse(run.highestFloorReached, HyperDouble.One), run.runDurationSeconds, run.totalClicks,
                            Parse(run.essencesEarned, HyperDouble.Zero), run.timestampUtcSeconds));
            return snapshot;
        }

        private static EquipmentItemV2Dto CaptureItem(EquipmentItem item, bool equipped)
        {
            var dto = new EquipmentItemV2Dto
            {
                id = item.Id,
                name = item.Name,
                slot = (int)item.Slot,
                setId = item.SetId,
                rarityTier = item.RarityTier,
                itemLevel = item.ItemLevel,
                enhancementLevel = item.EnhancementLevel,
                equipped = equipped
            };
            for (int i = 0; i < item.Runes.Count; i++)
                if (item.Runes[i] != null)
                    dto.runes.Add(new RuneV2Dto { socketIndex = i, statType = (int)item.Runes[i].StatType, value = item.Runes[i].Value });
            return dto;
        }

        private static void RestoreEquipment(EquipmentLoadoutModel model, EquipmentLoadoutV2Dto dto)
        {
            var equipped = new List<EquipmentItem>();
            var inventory = new List<EquipmentItem>();
            if (dto.items != null)
                foreach (EquipmentItemV2Dto itemDto in dto.items)
                {
                    if (itemDto == null || !Enum.IsDefined(typeof(EquipmentSlot), itemDto.slot)) continue;
                    try
                    {
                        var item = new EquipmentItem(itemDto.id, itemDto.name, (EquipmentSlot)itemDto.slot,
                            itemDto.rarityTier, itemDto.itemLevel, itemDto.setId, itemDto.enhancementLevel);
                        if (itemDto.runes != null)
                            foreach (RuneV2Dto rune in itemDto.runes)
                                if (rune != null && rune.socketIndex >= 0 && rune.socketIndex < item.Runes.Count &&
                                    Enum.IsDefined(typeof(RuneStatType), rune.statType) && !double.IsNaN(rune.value) && !double.IsInfinity(rune.value))
                                    item.Runes[rune.socketIndex] = new SocketedRune((RuneStatType)rune.statType, rune.value);
                        (itemDto.equipped ? equipped : inventory).Add(item);
                    }
                    catch (ArgumentException exception)
                    {
                        throw new FormatException("The save contains an invalid equipment item.", exception);
                    }
                }
            model.RestoreState(dto.highestPassedFloor, equipped, inventory);
        }

        private static IEnumerable<KeyValuePair<string, int>> RestoreIdCounts(List<IdCountV2Dto> values)
        {
            var pairs = new List<KeyValuePair<string, int>>();
            if (values != null)
                foreach (IdCountV2Dto value in values)
                    if (value != null && !string.IsNullOrWhiteSpace(value.id)) pairs.Add(new KeyValuePair<string, int>(value.id, value.count));
            return pairs;
        }

        private static int[] CaptureAssignedWorkers(WorkerAndRefiningModel workers)
        {
            var counts = new int[Enum.GetValues(typeof(WorkerTaskType)).Length];
            for (int i = 0; i < counts.Length; i++) counts[i] = workers.GetAssignedWorkerCount((WorkerTaskType)i);
            return counts;
        }

        private static void RestoreWorkers(WorkerAndRefiningModel model, WorkerAndRefiningV2Dto dto)
        {
            var jobs = new List<RefiningJob>();
            if (dto.refiningQueue != null)
                foreach (RefiningJobV2Dto job in dto.refiningQueue)
                    if (job != null && Enum.IsDefined(typeof(CraftingDustTier), job.sourceTier) && job.sourceTier < (int)CraftingDustTier.StarlightDust &&
                        job.batchCount > 0 && job.durationSeconds > 0 && !double.IsNaN(job.durationSeconds) && !double.IsInfinity(job.durationSeconds))
                    {
                        var restored = new RefiningJob((CraftingDustTier)job.sourceTier, job.batchCount, job.durationSeconds);
                        restored.ProgressSeconds = Math.Max(0.0, Math.Min(job.durationSeconds, job.progressSeconds));
                        jobs.Add(restored);
                    }
            model.RestoreState(dto.highestPassedFloor, dto.totalWorkersOwned, dto.workerLevel, dto.assignedWorkers,
                dto.autoUpgradePickaxe, dto.autoUpgradeWorkers, dto.autoRefineCommonDust,
                Parse(dto.fractionalDustProduction, HyperDouble.Zero), jobs);
        }

        private static void RestoreResearch(LibraryResearchModel model, LibraryResearchV2Dto dto)
        {
            ActiveResearchV2Dto active = dto.activeResearch;
            model.RestoreState(dto.highestPassedFloor, RestoreIdCounts(dto.completedTiers), dto.discoveredBiomes,
                dto.unlockedLoreEntries, active == null ? null : active.topicId,
                active == null ? HyperDouble.Zero : Parse(active.spentTaskium, HyperDouble.Zero),
                active == null ? 0.0 : active.totalDurationSeconds,
                active == null ? 0.0 : active.elapsedSeconds);
        }

        private static void RestoreTradingPost(TradingPostModel model, TradingPostV2Dto dto)
        {
            var offers = new List<TradeOffer>();
            if (dto.offers != null)
                foreach (TradeOfferV2Dto offer in dto.offers)
                    if (offer != null && !string.IsNullOrWhiteSpace(offer.offerId) &&
                        Enum.IsDefined(typeof(CurrencyType), offer.inputCurrency) && Enum.IsDefined(typeof(CurrencyType), offer.outputCurrency) && offer.maxPurchases > 0)
                    {
                        var restored = new TradeOffer(offer.offerId, (CurrencyType)offer.inputCurrency,
                            Parse(offer.inputAmount, HyperDouble.Zero), (CurrencyType)offer.outputCurrency,
                            Parse(offer.outputAmount, HyperDouble.Zero), offer.maxPurchases)
                        { PurchasesMade = Math.Max(0, Math.Min(offer.maxPurchases, offer.purchasesMade)) };
                        offers.Add(restored);
                    }
            model.RestoreState(dto.highestPassedFloor, dto.secondsUntilRefresh, dto.rotationSeed, dto.rotationIndex, offers);
        }

        private static void RestoreDailyWheel(DailyWheelModel model, DailyWheelV2Dto dto)
        {
            var segments = new List<WheelRewardSegment>();
            if (dto.segments != null)
                foreach (WheelSegmentV2Dto segment in dto.segments)
                    if (segment != null && Enum.IsDefined(typeof(CurrencyType), segment.rewardCurrency))
                        try { segments.Add(new WheelRewardSegment(segment.segmentId, segment.label,
                            (CurrencyType)segment.rewardCurrency, Parse(segment.baseAmount, HyperDouble.Zero), segment.weight)); }
                        catch (ArgumentException exception)
                        {
                            throw new FormatException("The save contains an invalid daily wheel segment.", exception);
                        }
            model.RestoreState(dto.highestPassedFloor, dto.currentStreakDays, dto.lastClaimUtcDayNumber,
                dto.freeSpinsAvailable, dto.bonusSpinTokens, dto.lastFreeSpinGrantUtcDayNumber, segments);
        }

        private static void RestoreDungeon(DungeonAbyssModel model, DungeonAbyssV2Dto dto)
        {
            ActiveDungeonRun run = null;
            ActiveDungeonV2Dto runDto = dto.currentDungeonRun;
            if (runDto != null && runDto.tier > 0 && runDto.timeLimitSeconds > 0 &&
                !double.IsNaN(runDto.timeLimitSeconds) && !double.IsInfinity(runDto.timeLimitSeconds))
            {
                run = new ActiveDungeonRun(model.GetDungeonTierDefinition(runDto.tier), runDto.timeLimitSeconds,
                    Parse(runDto.bossStartingHp, HyperDouble.One));
                run.ElapsedSeconds = Math.Max(0.0, Math.Min(runDto.timeLimitSeconds, runDto.elapsedSeconds));
                run.BossCurrentHp = Parse(runDto.bossCurrentHp, run.BossStartingHp);
                run.DamageDealt = Parse(runDto.damageDealt, HyperDouble.Zero);
                run.IsActive = runDto.isActive;
                run.WasVictorious = runDto.wasVictorious;
                run.WasFailed = runDto.wasFailed;
            }
            model.RestoreState(dto.highestPassedFloor, dto.highestDungeonCleared,
                Enum.IsDefined(typeof(BiomeWeatherType), dto.currentWeather) ? (BiomeWeatherType)dto.currentWeather : BiomeWeatherType.Clear,
                dto.isInAbyss, dto.currentAbyssDepth, dto.highestAbyssDepth,
                Parse(dto.currentAbyssEnemyHp, HyperDouble.Zero), run);
        }

        private static void RestoreCompanions(PetGolemRelicModel model, PetGolemRelicV2Dto dto)
        {
            var pets = new List<PetInstance>();
            var golems = new List<GolemConstruct>();
            var relics = new List<RelicArtifact>();
            if (dto.pets != null)
                foreach (PetV2Dto pet in dto.pets)
                    if (pet != null && Enum.IsDefined(typeof(CompanionBonusType), pet.bonusType))
                        try { pets.Add(new PetInstance(pet.petId, pet.name, pet.rarityTier, pet.level,
                            (CompanionBonusType)pet.bonusType, pet.baseBonusPerLevel)); }
                        catch (ArgumentException exception)
                        {
                            throw new FormatException("The save contains an invalid pet.", exception);
                        }
            if (dto.golems != null)
                foreach (GolemV2Dto golem in dto.golems)
                    if (golem != null)
                        try { golems.Add(new GolemConstruct(golem.golemId, golem.name, golem.coreLevel,
                            golem.baseShieldShatterRatio, golem.passiveDpsBonusPerLevel)); }
                        catch (ArgumentException exception)
                        {
                            throw new FormatException("The save contains an invalid golem.", exception);
                        }
            if (dto.relics != null)
                foreach (RelicV2Dto relic in dto.relics)
                    if (relic != null && Enum.IsDefined(typeof(CompanionBonusType), relic.bonusType))
                        try { relics.Add(new RelicArtifact(relic.relicId, relic.name, relic.rank, relic.maxRank,
                            (CompanionBonusType)relic.bonusType, relic.bonusPerRank)); }
                        catch (ArgumentException exception)
                        {
                            throw new FormatException("The save contains an invalid relic.", exception);
                        }
            model.RestoreState(dto.highestPassedFloor, dto.maxActivePetSlots, pets, dto.activePetIds,
                golems, dto.activeGolemId, relics);
        }
    }
}
