using System;
using System.Collections.Generic;
using UnityEngine;

namespace RPGCore
{
    [Serializable]
    public class ActiveStackEffect
    {
        public StackEffectDefinitionSO Definition;
        public int Stacks;
        public float RemainingDuration;
        public float TickTimer;
        public CombatUnit2D LastSource;
    }

    /// <summary>
    /// Tracks stacking buffs and debuffs (Bleeding, Burning, Poison, Chill, Rage, VersatileWarrior, etc.),
    /// ticks DoT/HoT effects, pushes per-stack StatModifiers into CharacterStats, and supports stack consumption
    /// for spell synergies (e.g. "+5% damage per Bleeding stack consumed").
    /// </summary>
    public class StatusEffectController : MonoBehaviour
    {
        private readonly Dictionary<StackEffectType, ActiveStackEffect> _active = new Dictionary<StackEffectType, ActiveStackEffect>();
        private readonly List<StackEffectType> _expiredBuffer = new List<StackEffectType>();

        private CharacterStats _stats;
        private CombatUnit2D _owner;

        public event Action<StackEffectType, int> OnStacksChanged;

        private void Awake()
        {
            _stats = GetComponent<CharacterStats>();
            _owner = GetComponent<CombatUnit2D>();
        }

        public void Bind(CharacterStats stats, CombatUnit2D owner)
        {
            _stats = stats;
            _owner = owner;
        }

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        public void Tick(float deltaTime)
        {
            if (_active.Count == 0 || deltaTime <= 0f)
            {
                return;
            }

            _expiredBuffer.Clear();

            foreach (KeyValuePair<StackEffectType, ActiveStackEffect> kv in _active)
            {
                ActiveStackEffect inst = kv.Value;
                inst.RemainingDuration -= deltaTime;

                if (inst.Definition != null && inst.Definition.TickBaseDamagePerStack > 0f && inst.Definition.TickInterval > 0f)
                {
                    inst.TickTimer += deltaTime;
                    while (inst.TickTimer >= inst.Definition.TickInterval)
                    {
                        inst.TickTimer -= inst.Definition.TickInterval;
                        if (_owner != null && !_owner.IsDead)
                        {
                            float tickDmg = inst.Definition.TickBaseDamagePerStack * inst.Stacks;
                            _owner.ApplyPeriodicEffect(tickDmg, inst.Definition.TickDamageType, inst.LastSource);
                        }
                    }
                }

                if (inst.RemainingDuration <= 0f)
                {
                    _expiredBuffer.Add(kv.Key);
                }
            }

            for (int i = 0; i < _expiredBuffer.Count; i++)
            {
                RemoveEffect(_expiredBuffer[i]);
            }
        }

        public int ApplyStacks(StackEffectDefinitionSO def, int stacksToAdd, CombatUnit2D source)
        {
            if (def == null || def.EffectType == StackEffectType.None || stacksToAdd <= 0)
            {
                return 0;
            }

            ActiveStackEffect inst;
            if (!_active.TryGetValue(def.EffectType, out inst))
            {
                inst = new ActiveStackEffect();
                inst.Definition = def;
                inst.Stacks = 0;
                inst.RemainingDuration = def.DefaultDuration;
                inst.TickTimer = 0f;
                _active[def.EffectType] = inst;
            }

            int maxLimit = Mathf.Max(1, def.StackLimit);
            int prev = inst.Stacks;
            inst.Stacks = Mathf.Min(maxLimit, inst.Stacks + stacksToAdd);
            inst.LastSource = source;
            if (def.RefreshDurationOnApply || prev == 0)
            {
                inst.RemainingDuration = def.DefaultDuration;
            }

            SyncModifiersFor(inst);
            if (OnStacksChanged != null)
            {
                OnStacksChanged(def.EffectType, inst.Stacks);
            }
            return inst.Stacks - prev;
        }

        public int ConsumeStacks(StackEffectType type, int maxToConsume)
        {
            if (maxToConsume <= 0)
            {
                return 0;
            }
            ActiveStackEffect inst;
            if (!_active.TryGetValue(type, out inst) || inst.Stacks <= 0)
            {
                return 0;
            }

            int consumed = Mathf.Min(inst.Stacks, maxToConsume);
            inst.Stacks -= consumed;
            if (inst.Stacks <= 0)
            {
                RemoveEffect(type);
            }
            else
            {
                SyncModifiersFor(inst);
                if (OnStacksChanged != null)
                {
                    OnStacksChanged(type, inst.Stacks);
                }
            }
            return consumed;
        }

        public void RemoveEffect(StackEffectType type)
        {
            ActiveStackEffect inst;
            if (_active.TryGetValue(type, out inst))
            {
                if (_stats != null)
                {
                    _stats.RemoveModifiersBySource(inst);
                }
                _active.Remove(type);
                if (OnStacksChanged != null)
                {
                    OnStacksChanged(type, 0);
                }
            }
        }

        public void ClearAll()
        {
            List<StackEffectType> keys = new List<StackEffectType>(_active.Keys);
            for (int i = 0; i < keys.Count; i++)
            {
                RemoveEffect(keys[i]);
            }
        }

        public int GetStacks(StackEffectType type)
        {
            ActiveStackEffect inst;
            if (_active.TryGetValue(type, out inst))
            {
                return inst.Stacks;
            }
            return 0;
        }

        public bool HasEffect(StackEffectType type)
        {
            return GetStacks(type) > 0;
        }

        public List<ActiveStackEffect> GetActiveSnapshot()
        {
            return new List<ActiveStackEffect>(_active.Values);
        }

        private void SyncModifiersFor(ActiveStackEffect inst)
        {
            if (_stats == null || inst == null || inst.Definition == null)
            {
                return;
            }

            _stats.RemoveModifiersBySource(inst);
            if (inst.Definition.PerStackModifiers == null || inst.Stacks <= 0)
            {
                return;
            }

            for (int i = 0; i < inst.Definition.PerStackModifiers.Count; i++)
            {
                StatModifierEntry entry = inst.Definition.PerStackModifiers[i];
                _stats.AddModifier(new StatModifier(entry.Stat, entry.Value * inst.Stacks, entry.Mode, inst));
            }
        }
    }
}
