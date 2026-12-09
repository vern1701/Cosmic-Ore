using CosmicOre.Numbers;
using System;
using System.Collections.Generic;

namespace CosmicOre.Numbers
{
    public enum ActiveSkillId
    {
        PowerStrike = 0,
        CriticalSurge = 1,
        Overdrive = 2,
        GoldRush = 3
    }

    public sealed class ActiveSkillState
    {
        public ActiveSkillId Id { get; }
        public string Name { get; }
        public double CooldownDuration { get; }
        public double ActiveDuration { get; }
        public double RemainingCooldown { get; private set; }
        public double RemainingActiveTime { get; private set; }

        public bool IsActive => RemainingActiveTime > 0.0;
        public bool IsReady => RemainingCooldown <= 0.0 && !IsActive;

        public ActiveSkillState(ActiveSkillId id, string name, double cooldownDuration, double activeDuration)
        {
            Id = id;
            Name = name;
            CooldownDuration = Math.Max(0.0, cooldownDuration);
            ActiveDuration = Math.Max(0.0, activeDuration);
        }

        public bool TryActivate()
        {
            if (!IsReady)
            {
                return false;
            }

            RemainingActiveTime = ActiveDuration;
            RemainingCooldown = CooldownDuration;
            return true;
        }

        public void Tick(double deltaSeconds)
        {
            if (deltaSeconds <= 0.0)
            {
                return;
            }

            if (RemainingActiveTime > 0.0)
            {
                RemainingActiveTime = Math.Max(0.0, RemainingActiveTime - deltaSeconds);
            }

            if (RemainingCooldown > 0.0)
            {
                RemainingCooldown = Math.Max(0.0, RemainingCooldown - deltaSeconds);
            }
        }

        public void Reset()
        {
            RemainingActiveTime = 0.0;
            RemainingCooldown = 0.0;
        }

        public void RestoreTimers(double remainingCooldown, double remainingActiveTime)
        {
            RemainingCooldown = Math.Max(0.0, remainingCooldown);
            RemainingActiveTime = Math.Max(0.0, remainingActiveTime);
        }
    } // <-- This closes ActiveSkillState


    public sealed class ActiveSkillModel
        {
            private readonly Dictionary<ActiveSkillId, ActiveSkillState> _skills;
            private readonly List<ActiveSkillState> _orderedSkills;

            public IReadOnlyList<ActiveSkillState> Skills => _orderedSkills;

            public ActiveSkillModel()
            {
                _orderedSkills = new List<ActiveSkillState>
            {
                new ActiveSkillState(ActiveSkillId.PowerStrike, "Power Strike", cooldownDuration: 30.0, activeDuration: 0.0),
                new ActiveSkillState(ActiveSkillId.CriticalSurge, "Critical Surge", cooldownDuration: 60.0, activeDuration: 15.0),
                new ActiveSkillState(ActiveSkillId.Overdrive, "Overdrive", cooldownDuration: 90.0, activeDuration: 20.0),
                new ActiveSkillState(ActiveSkillId.GoldRush, "Gold Rush", cooldownDuration: 120.0, activeDuration: 20.0)
            };

                _skills = new Dictionary<ActiveSkillId, ActiveSkillState>(_orderedSkills.Count);
                for (int i = 0; i < _orderedSkills.Count; i++)
                {
                    _skills[_orderedSkills[i].Id] = _orderedSkills[i];
                }
            }

            public ActiveSkillState GetSkill(ActiveSkillId id)
            {
                return _skills[id];
            }

            public bool TryActivate(ActiveSkillId id)
            {
                return _skills.TryGetValue(id, out ActiveSkillState skill) && skill.TryActivate();
            }

            public void Tick(double deltaSeconds)
            {
                for (int i = 0; i < _orderedSkills.Count; i++)
                {
                    _orderedSkills[i].Tick(deltaSeconds);
                }
            }

            public double GetBonusCritChance()
            {
                return _skills[ActiveSkillId.CriticalSurge].IsActive ? 0.50 : 0.0;
            }

            public double GetDamageMultiplier()
            {
                return _skills[ActiveSkillId.Overdrive].IsActive ? 2.0 : 1.0;
            }

            public double GetGoldMultiplier()
            {
                return _skills[ActiveSkillId.GoldRush].IsActive ? 2.0 : 1.0;
            }

        public void ResetAll()
        {
            for (int i = 0; i < _orderedSkills.Count; i++)
            {
                _orderedSkills[i].Reset();
            }
        }

        public void RestoreSkillTimers(ActiveSkillId id, double remainingCooldown, double remainingActiveTime)
        {
            if (_skills.TryGetValue(id, out ActiveSkillState skill))
            {
                skill.RestoreTimers(remainingCooldown, remainingActiveTime);
            }
        }
    } // <-- This closes ActiveSkillModel
} // <-- This closes namespace CosmicOre.Numbers
