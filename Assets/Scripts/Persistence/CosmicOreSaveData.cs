using System;
using System.Collections.Generic;
using CosmicOre.Numbers;

namespace CosmicOre.Persistence
{
    [Serializable]
    public class CurrencyEntryDto
    {
        public int currencyType;
        public string amount;
    }

    [Serializable]
    public class MiningLoopDto
    {
        public string exactCurrentFloor;
        public string exactHighestUnlockedFloor;
        public int rocksBrokenOnFloor;
        public bool autoAdvance;
        public string currentOreMaxHp;
        public string currentOreHp;
        public string currentShieldMaxHp;
        public string currentShieldHp;
        public double bossTimerRemaining;
        public double bossTimerMax;
    }

    [Serializable]
    public class PickaxeEntryDto
    {
        public int index;
        public long level;
        public string masteryXp;
        public long masteryLevel;
        public string nextMasteryXpRequired;
    }

    [Serializable]
    public class ActiveSkillDto
    {
        public int skillId;
        public double remainingCooldown;
        public double remainingActiveTime;
    }

    [Serializable]
    public class PrestigeLayerDto
    {
        public int layerIndex;
        public string currencyBalance;
        public string lifetimeCurrencyEarned;
        public long prestigeCount;
        public int[] upgradeLevels;
    }

    [Serializable]
    public partial class CosmicOreSaveData
    {
        public const int CurrentSchemaVersion = 2;
        public int schemaVersion = CurrentSchemaVersion;
        public string profileName = "Cosmic Miner";
        public long lastSavedUtcTicks;
        public double totalPlaytimeSeconds;

        public string baseUnarmedClickDamage;
        public string baseMasteryXpPerBreak;
        public string masteryXpMultiplier;
        public int awakeningCount;

        public List<CurrencyEntryDto> currencies = new List<CurrencyEntryDto>();
        public MiningLoopDto mining = new MiningLoopDto();
        public int pickaxeHighestPassedFloor;
        public List<PickaxeEntryDto> pickaxes = new List<PickaxeEntryDto>();
        public List<ActiveSkillDto> skills = new List<ActiveSkillDto>();
        public List<PrestigeLayerDto> prestigeLayers = new List<PrestigeLayerDto>();
        public static CosmicOreSaveData CaptureFromSession(
            CosmicOreSession session,
            string profileName = "Cosmic Miner",
            double totalPlaytimeSeconds = 0.0,
            long? utcTicksOverride = null)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));

            var dto = new CosmicOreSaveData
            {
                schemaVersion = CurrentSchemaVersion,
                profileName = string.IsNullOrWhiteSpace(profileName) ? "Cosmic Miner" : profileName,
                lastSavedUtcTicks = utcTicksOverride ?? DateTime.UtcNow.Ticks,
                totalPlaytimeSeconds = Math.Max(0.0, totalPlaytimeSeconds),
                baseUnarmedClickDamage = session.BaseUnarmedClickDamage.ToStorageString(),
                baseMasteryXpPerBreak = session.BaseMasteryXpPerBreak.ToStorageString(),
                masteryXpMultiplier = session.MasteryXpMultiplier.ToStorageString(),
                awakeningCount = session.AwakeningCount
            };

            foreach (CurrencyType type in Enum.GetValues(typeof(CurrencyType)))
            {
                HyperDouble bal = session.Wallet.GetBalance(type);
                if (!bal.IsZero)
                {
                    dto.currencies.Add(new CurrencyEntryDto
                    {
                        currencyType = (int)type,
                        amount = bal.ToStorageString()
                    });
                }
            }

            dto.mining = new MiningLoopDto
            {
                exactCurrentFloor = session.Mining.ExactCurrentFloor.ToStorageString(),
                exactHighestUnlockedFloor = session.Mining.ExactHighestUnlockedFloor.ToStorageString(),
                rocksBrokenOnFloor = session.Mining.RocksBrokenOnFloor,
                autoAdvance = session.Mining.AutoAdvance,
                currentOreMaxHp = session.Mining.CurrentOreMaxHp.ToStorageString(),
                currentOreHp = session.Mining.CurrentOreHp.ToStorageString(),
                currentShieldMaxHp = session.Mining.CurrentShieldMaxHp.ToStorageString(),
                currentShieldHp = session.Mining.CurrentShieldHp.ToStorageString(),
                bossTimerRemaining = session.Mining.BossTimerRemaining,
                bossTimerMax = session.Mining.BossTimerMax
            };

            dto.pickaxeHighestPassedFloor = session.Pickaxes.HighestPassedFloor;
            for (int i = 0; i < session.Pickaxes.Count; i++)
            {
                PickaxeEntry p = session.Pickaxes.Pickaxes[i];
                if (p.Level > 0 || p.MasteryLevel > 0 || !p.MasteryXp.IsZero)
                {
                    dto.pickaxes.Add(new PickaxeEntryDto
                    {
                        index = p.Index,
                        level = p.Level,
                        masteryXp = p.MasteryXp.ToStorageString(),
                        masteryLevel = p.MasteryLevel,
                        nextMasteryXpRequired = p.NextMasteryXpRequired.ToStorageString()
                    });
                }
            }

            for (int i = 0; i < session.Skills.Skills.Count; i++)
            {
                ActiveSkillState s = session.Skills.Skills[i];
                dto.skills.Add(new ActiveSkillDto
                {
                    skillId = (int)s.Id,
                    remainingCooldown = s.RemainingCooldown,
                    remainingActiveTime = s.RemainingActiveTime
                });
            }

            for (int i = 0; i < session.Prestige.Count; i++)
            {
                PrestigeLayerState layer = session.Prestige.GetLayer(i);
                int[] levelsCopy = new int[layer.UpgradeLevels.Length];
                Array.Copy(layer.UpgradeLevels, levelsCopy, levelsCopy.Length);

                dto.prestigeLayers.Add(new PrestigeLayerDto
                {
                    layerIndex = i,
                    currencyBalance = layer.CurrencyBalance.ToStorageString(),
                    lifetimeCurrencyEarned = layer.LifetimeCurrencyEarned.ToStorageString(),
                    prestigeCount = layer.PrestigeCount,
                    upgradeLevels = levelsCopy
                });
            }

            dto.CapturePhase6FromSession(session);
            return dto;
        }

        public void ApplyToSession(CosmicOreSession session)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));

            session.BaseUnarmedClickDamage = ParseOrDefault(baseUnarmedClickDamage, (HyperDouble)1.0);
            session.BaseMasteryXpPerBreak = ParseOrDefault(baseMasteryXpPerBreak, (HyperDouble)1.0);
            session.MasteryXpMultiplier = ParseOrDefault(masteryXpMultiplier, (HyperDouble)1.0);
            session.SetAwakeningCount(awakeningCount);

            foreach (CurrencyType type in Enum.GetValues(typeof(CurrencyType)))
            {
                session.Wallet.SetBalance(type, HyperDouble.Zero);
            }
            if (currencies != null)
            {
                for (int i = 0; i < currencies.Count; i++)
                {
                    var entry = currencies[i];
                    if (Enum.IsDefined(typeof(CurrencyType), entry.currencyType))
                    {
                        session.Wallet.SetBalance((CurrencyType)entry.currencyType, ParseOrDefault(entry.amount, HyperDouble.Zero));
                    }
                }
            }

            if (prestigeLayers != null)
            {
                for (int i = 0; i < prestigeLayers.Count; i++)
                {
                    PrestigeLayerDto pDto = prestigeLayers[i];
                    session.Prestige.RestoreLayerState(
                        pDto.layerIndex,
                        ParseOrDefault(pDto.currencyBalance, HyperDouble.Zero),
                        ParseOrDefault(pDto.lifetimeCurrencyEarned, HyperDouble.Zero),
                        pDto.prestigeCount,
                        pDto.upgradeLevels);
                }
            }

            var restoredPickaxes = new List<(int index, long level, HyperDouble masteryXp, long masteryLevel, HyperDouble nextMasteryXpRequired)>();
            if (pickaxes != null)
            {
                for (int i = 0; i < pickaxes.Count; i++)
                {
                    PickaxeEntryDto pk = pickaxes[i];
                    restoredPickaxes.Add((
                        pk.index,
                        pk.level,
                        ParseOrDefault(pk.masteryXp, HyperDouble.Zero),
                        pk.masteryLevel,
                        ParseOrDefault(pk.nextMasteryXpRequired, (HyperDouble)100.0)));
                }
            }
            session.Pickaxes.RestoreState(pickaxeHighestPassedFloor, restoredPickaxes);

            session.Skills.ResetAll();
            if (skills != null)
            {
                for (int i = 0; i < skills.Count; i++)
                {
                    ActiveSkillDto sk = skills[i];
                    if (Enum.IsDefined(typeof(ActiveSkillId), sk.skillId))
                    {
                        session.Skills.RestoreSkillTimers((ActiveSkillId)sk.skillId, sk.remainingCooldown, sk.remainingActiveTime);
                    }
                }
            }

            session.SyncStatsFromPickaxes();

            if (mining != null)
            {
                session.Mining.RestoreState(
                    ParseOrDefault(mining.exactCurrentFloor, (HyperDouble)1.0),
                    ParseOrDefault(mining.exactHighestUnlockedFloor, (HyperDouble)1.0),
                    mining.rocksBrokenOnFloor,
                    mining.autoAdvance,
                    ParseOrDefault(mining.currentOreMaxHp, (HyperDouble)10.0),
                    ParseOrDefault(mining.currentOreHp, (HyperDouble)10.0),
                    ParseOrDefault(mining.currentShieldMaxHp, HyperDouble.Zero),
                    ParseOrDefault(mining.currentShieldHp, HyperDouble.Zero),
                    mining.bossTimerRemaining,
                    mining.bossTimerMax);
            }

            ApplyPhase6ToSession(session);
        }

        private static HyperDouble ParseOrDefault(string raw, HyperDouble fallback)
        {
            return HyperDouble.TryParseStorageString(raw, out HyperDouble parsed) ? parsed : fallback;
        }
    }
}
