using System;
using System.Collections.Generic;
using UnityEngine;

namespace RPGCore
{
    public class SpellRuntimeState
    {
        public SpellDefinitionSO Definition;
        public float CooldownRemaining;
        public int CurrentCharges;
        public float ChargeRechargeTimer;
    }

    public class SpellUpgradeBonus
    {
        public float DamageBonusPercent;
        public float CooldownReductionPercent;
        public int ExtraApplyStacks;
    }

    /// <summary>
    /// Executes spells with Stamina/Concentration/HP% costs, Cooldowns (scaled by SpellHaste),
    /// multi-charge recharge timers, cast times, stun interruption, SkillTree upgrade hooks,
    /// and automatic stack effect application/consumption.
    /// </summary>
    public class SpellCaster : MonoBehaviour
    {
        public List<SpellDefinitionSO> StartingSpells = new List<SpellDefinitionSO>();

        private readonly Dictionary<string, SpellRuntimeState> _knownSpells = new Dictionary<string, SpellRuntimeState>();
        private readonly Dictionary<string, SpellUpgradeBonus> _upgradeBonuses = new Dictionary<string, SpellUpgradeBonus>();

        private CombatUnit2D _unit;
        private CharacterStats _stats;
        private StatusEffectController _statuses;

        private SpellDefinitionSO _castingSpell;
        private CombatUnit2D _castingTarget;
        private float _castRemaining;

        public bool IsCasting
        {
            get { return _castingSpell != null; }
        }

        public event Action<SpellDefinitionSO, CombatUnit2D, DamageResult> OnSpellExecuted;
        public event Action<SpellDefinitionSO> OnSpellInterrupted;

        private void Awake()
        {
            _unit = GetComponent<CombatUnit2D>();
            _stats = GetComponent<CharacterStats>();
            _statuses = GetComponent<StatusEffectController>();

            for (int i = 0; i < StartingSpells.Count; i++)
            {
                LearnSpell(StartingSpells[i]);
            }
        }

        public void Bind(CombatUnit2D unit, CharacterStats stats, StatusEffectController statuses)
        {
            _unit = unit;
            _stats = stats;
            _statuses = statuses;
        }

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return;
            }

            // Interrupt active cast if stunned or dead
            if (_castingSpell != null && _unit != null && (_unit.IsDead || (_unit.IsStunned && _castingSpell.InterruptibleOnStun)))
            {
                SpellDefinitionSO interrupted = _castingSpell;
                _castingSpell = null;
                _castingTarget = null;
                _castRemaining = 0f;
                if (OnSpellInterrupted != null)
                {
                    OnSpellInterrupted(interrupted);
                }
            }

            // Advance active cast timer
            if (_castingSpell != null)
            {
                _castRemaining -= deltaTime;
                if (_castRemaining <= 0f)
                {
                    SpellDefinitionSO doneSpell = _castingSpell;
                    CombatUnit2D doneTarget = _castingTarget;
                    _castingSpell = null;
                    _castingTarget = null;
                    ExecuteSpellPayload(doneSpell, doneTarget);
                }
            }

            // Tick cooldowns & charges
            foreach (KeyValuePair<string, SpellRuntimeState> kv in _knownSpells)
            {
                SpellRuntimeState st = kv.Value;
                if (st.CooldownRemaining > 0f)
                {
                    st.CooldownRemaining = Mathf.Max(0f, st.CooldownRemaining - deltaTime);
                }

                int maxCharges = Mathf.Max(1, st.Definition.Charges);
                if (maxCharges > 1 && st.CurrentCharges < maxCharges)
                {
                    float recharge = st.Definition.ChargeRecharge > 0f ? st.Definition.ChargeRecharge : st.Definition.Cooldown;
                    if (recharge <= 0f)
                    {
                        st.CurrentCharges = maxCharges;
                    }
                    else
                    {
                        st.ChargeRechargeTimer += deltaTime;
                        if (st.ChargeRechargeTimer >= recharge)
                        {
                            st.ChargeRechargeTimer -= recharge;
                            st.CurrentCharges++;
                        }
                    }
                }
            }
        }

        public void LearnSpell(SpellDefinitionSO spell)
        {
            if (spell == null || string.IsNullOrEmpty(spell.SpellId))
            {
                return;
            }
            if (!_knownSpells.ContainsKey(spell.SpellId))
            {
                SpellRuntimeState st = new SpellRuntimeState();
                st.Definition = spell;
                st.CurrentCharges = Mathf.Max(1, spell.Charges);
                st.CooldownRemaining = 0f;
                st.ChargeRechargeTimer = 0f;
                _knownSpells[spell.SpellId] = st;
            }
        }

        public void UnlearnSpell(string spellId)
        {
            if (!string.IsNullOrEmpty(spellId))
            {
                _knownSpells.Remove(spellId);
            }
        }

        public bool KnowsSpell(string spellId)
        {
            return !string.IsNullOrEmpty(spellId) && _knownSpells.ContainsKey(spellId);
        }

        public List<SpellRuntimeState> GetKnownSpells()
        {
            return new List<SpellRuntimeState>(_knownSpells.Values);
        }

        public void SetSpellUpgradeBonus(string spellId, float damageBonusPct, float cooldownReductionPct, int extraStacks)
        {
            if (string.IsNullOrEmpty(spellId))
            {
                return;
            }
            SpellUpgradeBonus bonus = new SpellUpgradeBonus();
            bonus.DamageBonusPercent = damageBonusPct;
            bonus.CooldownReductionPercent = Mathf.Clamp(cooldownReductionPct, 0f, 0.75f);
            bonus.ExtraApplyStacks = extraStacks;
            _upgradeBonuses[spellId] = bonus;
        }

        public void ClearSpellUpgrades()
        {
            _upgradeBonuses.Clear();
        }

        public bool CanCast(string spellId, CombatUnit2D target, out string failReason)
        {
            failReason = string.Empty;
            if (_unit == null || _unit.IsDead)
            {
                failReason = "Unit is dead.";
                return false;
            }
            if (_unit.IsStunned)
            {
                failReason = "Unit is stunned.";
                return false;
            }
            if (IsCasting)
            {
                failReason = "Already casting.";
                return false;
            }

            SpellRuntimeState state;
            if (!_knownSpells.TryGetValue(spellId, out state))
            {
                failReason = "Spell not learned.";
                return false;
            }

            SpellDefinitionSO def = state.Definition;
            int maxCharges = Mathf.Max(1, def.Charges);
            if (maxCharges > 1)
            {
                if (state.CurrentCharges <= 0)
                {
                    failReason = "No charges available.";
                    return false;
                }
            }
            else if (state.CooldownRemaining > 0f)
            {
                failReason = string.Format("On cooldown ({0:0.0}s).", state.CooldownRemaining);
                return false;
            }

            if (_unit.CurrentStamina < def.StaminaCost)
            {
                failReason = "Not enough Stamina.";
                return false;
            }
            if (_unit.CurrentConcentration < def.ConcentrationCost)
            {
                failReason = "Not enough Concentration.";
                return false;
            }
            if (def.CastRestriction == CastRestriction.EnemyOnly && target == null)
            {
                failReason = "Requires enemy target.";
                return false;
            }

            return true;
        }

        public bool TryCast(string spellId, CombatUnit2D target, out string failReason)
        {
            if (!CanCast(spellId, target, out failReason))
            {
                return false;
            }

            SpellRuntimeState state = _knownSpells[spellId];
            SpellDefinitionSO def = state.Definition;

            // Spend resources
            _unit.SpendStamina(def.StaminaCost);
            _unit.SpendConcentration(def.ConcentrationCost);
            if (def.HealthCostPercent > 0f)
            {
                float hpCost = _unit.MaxHealth * (def.HealthCostPercent / 100f);
                _unit.SpendHealthRaw(hpCost);
            }

            // Apply cooldown / charge spend
            float haste = _stats != null ? _stats.GetStat(StatType.SpellHaste) : 0f;
            SpellUpgradeBonus upg;
            float cdr = 0f;
            if (_upgradeBonuses.TryGetValue(spellId, out upg))
            {
                cdr = upg.CooldownReductionPercent;
            }
            float effectiveCd = def.Cooldown * (1f - cdr) / (1f + Mathf.Max(0f, haste));

            int maxCharges = Mathf.Max(1, def.Charges);
            if (maxCharges > 1)
            {
                state.CurrentCharges = Mathf.Max(0, state.CurrentCharges - 1);
            }
            else
            {
                state.CooldownRemaining = effectiveCd;
            }

            float effectiveCastTime = def.CastTime / (1f + Mathf.Max(0f, haste));
            if (effectiveCastTime > 0.01f)
            {
                _castingSpell = def;
                _castingTarget = target;
                _castRemaining = effectiveCastTime;
            }
            else
            {
                ExecuteSpellPayload(def, target);
            }

            return true;
        }

        private void ExecuteSpellPayload(SpellDefinitionSO def, CombatUnit2D target)
        {
            CombatUnit2D resolvedTarget = target;
            if (def.CastRestriction == CastRestriction.SelfOnly || (def.DamageType == DamageType.Heal && resolvedTarget == null))
            {
                resolvedTarget = _unit;
            }

            float damageMult = 1f;
            int extraStacks = 0;

            SpellUpgradeBonus upg;
            if (_upgradeBonuses.TryGetValue(def.SpellId, out upg))
            {
                damageMult += upg.DamageBonusPercent;
                extraStacks = upg.ExtraApplyStacks;
            }

            // Optional stack consumption synergy on target
            if (resolvedTarget != null && def.ConsumesEffect != StackEffectType.None && def.MaxConsumeStacks > 0)
            {
                StatusEffectController targetStatuses = resolvedTarget.Statuses;
                if (targetStatuses != null)
                {
                    int consumed = targetStatuses.ConsumeStacks(def.ConsumesEffect, def.MaxConsumeStacks);
                    if (consumed > 0)
                    {
                        damageMult += consumed * def.BonusDamagePctPerConsumedStack;
                    }
                }
            }

            DamageResult result = new DamageResult();
            if (resolvedTarget != null)
            {
                if (def.DamageType == DamageType.Heal)
                {
                    DamageContext healCtx = DamageContext.Create(
                        _stats,
                        resolvedTarget.Stats,
                        resolvedTarget.Statuses,
                        resolvedTarget.HealthRatio,
                        resolvedTarget.IsStunned,
                        def.BaseDamage,
                        DamageType.Heal,
                        0f);
                    healCtx.ExtraDamageMultiplier = damageMult;
                    result = DamageFormulas.Calculate(healCtx);
                    resolvedTarget.ApplyHeal(result.FinalAmount);
                }
                else if (def.BaseDamage > 0f || def.BaseStunBuildUp > 0f)
                {
                    result = resolvedTarget.ReceiveAttack(
                        _unit,
                        def.BaseDamage,
                        def.DamageType,
                        def.BaseStunBuildUp,
                        damageMult,
                        0f);
                }

                // Apply stack effect after impact
                if (def.AppliesEffect != null && (def.ApplyStackCount + extraStacks) > 0 && resolvedTarget.Statuses != null)
                {
                    resolvedTarget.Statuses.ApplyStacks(def.AppliesEffect, def.ApplyStackCount + extraStacks, _unit);
                }
            }
            else if (def.AppliesEffect != null && !def.AppliesEffect.IsDebuff && _statuses != null)
            {
                _statuses.ApplyStacks(def.AppliesEffect, Mathf.Max(1, def.ApplyStackCount + extraStacks), _unit);
            }

            if (OnSpellExecuted != null)
            {
                OnSpellExecuted(def, resolvedTarget, result);
            }
        }
    }
}
