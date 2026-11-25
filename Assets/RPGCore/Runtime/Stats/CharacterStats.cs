using System;
using System.Collections.Generic;
using UnityEngine;

namespace RPGCore
{
    /// <summary>
    /// Single source of truth for an entity's 8 core attributes and all derived combat stats.
    /// Supports source-tagged Flat, PercentAdd, and PercentMult modifiers from Race/Class,
    /// Skill Tree nodes, Rune equipment, Set Bonuses, and active Status Effects.
    /// </summary>
    public class CharacterStats : MonoBehaviour
    {
        [Header("Base Core Attributes (8 Attributes)")]
        [SerializeField] private int[] _baseAttributes = new int[8] { 10, 10, 10, 10, 10, 10, 10, 10 };

        [Header("Base Baseline Stats (Before Attributes & Modifiers)")]
        public float BaseMaxHealth = 120f;
        public float BaseHealthRegen = 1.5f;
        public float BaseMaxStamina = 100f;
        public float BaseStaminaRegen = 14f;
        public float BaseMaxConcentration = 80f;
        public float BaseConcentrationRegen = 8f;
        public float BaseMoveSpeed = 5.0f;
        public float BaseAttackSpeed = 1.0f;
        public float BaseCritChance = 0.08f;
        public float BaseCritDamage = 1.5f;
        public float BaseGuardEfficiency = 0.65f;
        public float BaseMaxStunThreshold = 100f;

        private readonly Dictionary<AttributeType, int> _attributeBonuses = new Dictionary<AttributeType, int>();
        private readonly List<StatModifier> _modifiers = new List<StatModifier>();
        private readonly Dictionary<StatType, float> _cachedStats = new Dictionary<StatType, float>();
        private bool _isDirty = true;

        public event Action OnStatsChanged;

        private void Awake()
        {
            EnsureAttributeArraySize();
            MarkDirty();
        }

        private void EnsureAttributeArraySize()
        {
            if (_baseAttributes == null || _baseAttributes.Length != 8)
            {
                _baseAttributes = new int[8] { 10, 10, 10, 10, 10, 10, 10, 10 };
            }
        }

        public int GetBaseAttribute(AttributeType attr)
        {
            EnsureAttributeArraySize();
            return _baseAttributes[(int)attr];
        }

        public void SetBaseAttribute(AttributeType attr, int value)
        {
            EnsureAttributeArraySize();
            _baseAttributes[(int)attr] = Mathf.Max(1, value);
            MarkDirty();
        }

        public void SetAttributeBonus(AttributeType attr, int bonus)
        {
            _attributeBonuses[attr] = bonus;
            MarkDirty();
        }

        public void ClearAttributeBonuses()
        {
            _attributeBonuses.Clear();
            MarkDirty();
        }

        public int GetAttribute(AttributeType attr)
        {
            EnsureAttributeArraySize();
            int baseVal = _baseAttributes[(int)attr];
            int bonus;
            if (_attributeBonuses.TryGetValue(attr, out bonus))
            {
                return Mathf.Max(1, baseVal + bonus);
            }
            return baseVal;
        }

        public void AddModifier(StatModifier modifier)
        {
            if (modifier == null)
            {
                return;
            }
            _modifiers.Add(modifier);
            MarkDirty();
        }

        public void AddModifiers(IEnumerable<StatModifierEntry> entries, object source)
        {
            if (entries == null)
            {
                return;
            }
            foreach (StatModifierEntry e in entries)
            {
                _modifiers.Add(new StatModifier(e.Stat, e.Value, e.Mode, source));
            }
            MarkDirty();
        }

        public int RemoveModifiersBySource(object source)
        {
            if (source == null)
            {
                return 0;
            }
            int removed = 0;
            for (int i = _modifiers.Count - 1; i >= 0; i--)
            {
                if (object.Equals(_modifiers[i].Source, source))
                {
                    _modifiers.RemoveAt(i);
                    removed++;
                }
            }
            if (removed > 0)
            {
                MarkDirty();
            }
            return removed;
        }

        public void ClearAllModifiers()
        {
            _modifiers.Clear();
            MarkDirty();
        }

        public void MarkDirty()
        {
            _isDirty = true;
            if (OnStatsChanged != null)
            {
                OnStatsChanged();
            }
        }

        public float GetStat(StatType stat)
        {
            if (_isDirty)
            {
                RecalculateAll();
            }
            float val;
            if (_cachedStats.TryGetValue(stat, out val))
            {
                return val;
            }
            return 0f;
        }

        public void RecalculateAll()
        {
            _cachedStats.Clear();

            int memory = GetAttribute(AttributeType.Memory);
            int charisma = GetAttribute(AttributeType.Charisma);
            int adventure = GetAttribute(AttributeType.Adventure);
            int physique = GetAttribute(AttributeType.Physique);
            int intelligence = GetAttribute(AttributeType.Intelligence);
            int agility = GetAttribute(AttributeType.Agility);
            int strength = GetAttribute(AttributeType.Strength);
            int energy = GetAttribute(AttributeType.Energy);

            // Derive baseline stats from the 8 core attributes
            Dictionary<StatType, float> baseValues = new Dictionary<StatType, float>();
            baseValues[StatType.MaxHealth] = BaseMaxHealth + physique * 12f + strength * 3f;
            baseValues[StatType.HealthRegen] = BaseHealthRegen + physique * 0.15f;
            baseValues[StatType.MaxStamina] = BaseMaxStamina + strength * 4f + adventure * 3f + energy * 2f;
            baseValues[StatType.StaminaRegen] = BaseStaminaRegen + energy * 0.8f + agility * 0.3f;
            baseValues[StatType.MaxConcentration] = BaseMaxConcentration + intelligence * 5f + memory * 4f;
            baseValues[StatType.ConcentrationRegen] = BaseConcentrationRegen + energy * 0.6f + memory * 0.35f;

            baseValues[StatType.PhysicalPower] = strength * 2.5f + agility * 0.75f;
            baseValues[StatType.MagicPower] = intelligence * 2.5f + memory * 0.75f;
            baseValues[StatType.AttackSpeed] = BaseAttackSpeed + agility * 0.012f;
            baseValues[StatType.SpellHaste] = memory * 0.015f;
            baseValues[StatType.MoveSpeed] = BaseMoveSpeed + agility * 0.05f + adventure * 0.03f;
            baseValues[StatType.CritChance] = BaseCritChance + agility * 0.005f + adventure * 0.003f;
            baseValues[StatType.CritDamage] = BaseCritDamage + adventure * 0.015f;
            baseValues[StatType.HealingPower] = charisma * 2.0f + intelligence * 0.5f;
            baseValues[StatType.GuardEfficiency] = Mathf.Clamp(BaseGuardEfficiency + physique * 0.005f, 0.2f, 0.9f);
            baseValues[StatType.StunPower] = strength * 0.01f;
            baseValues[StatType.MaxStunThreshold] = BaseMaxStunThreshold + physique * 4f;

            baseValues[StatType.Armor] = physique * 1.5f;
            baseValues[StatType.Resistance] = memory * 1.2f + charisma * 0.6f;

            // Gather all StatTypes to compute
            Array allStats = Enum.GetValues(typeof(StatType));
            for (int s = 0; s < allStats.Length; s++)
            {
                StatType st = (StatType)allStats.GetValue(s);
                float baseVal;
                if (!baseValues.TryGetValue(st, out baseVal))
                {
                    baseVal = 0f;
                }

                float flatSum = 0f;
                float percentAddSum = 0f;
                float percentMultProduct = 1f;

                for (int i = 0; i < _modifiers.Count; i++)
                {
                    StatModifier mod = _modifiers[i];
                    if (mod.Stat != st)
                    {
                        continue;
                    }
                    if (mod.Mode == StatModMode.Flat)
                    {
                        flatSum += mod.Value;
                    }
                    else if (mod.Mode == StatModMode.PercentAdd)
                    {
                        percentAddSum += mod.Value;
                    }
                    else if (mod.Mode == StatModMode.PercentMult)
                    {
                        percentMultProduct *= (1f + mod.Value);
                    }
                }

                float finalValue = (baseVal + flatSum) * (1f + percentAddSum) * percentMultProduct;

                if (st == StatType.MaxHealth || st == StatType.MaxStamina || st == StatType.MaxConcentration)
                {
                    finalValue = Mathf.Max(1f, finalValue);
                }
                else if (st == StatType.AttackSpeed || st == StatType.MoveSpeed)
                {
                    finalValue = Mathf.Max(0.2f, finalValue);
                }
                else if (st == StatType.CritChance)
                {
                    finalValue = Mathf.Clamp01(finalValue);
                }
                else if (st == StatType.GuardEfficiency)
                {
                    finalValue = Mathf.Clamp(finalValue, 0.1f, 0.95f);
                }

                _cachedStats[st] = finalValue;
            }

            _isDirty = false;
        }
    }
}
