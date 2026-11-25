using System;
using UnityEngine;

namespace RPGCore
{
    public enum BlockOutcome
    {
        None,
        Blocked,
        PerfectParry,
        GuardBroken
    }

    public delegate BlockOutcome IncomingBlockHandler(CombatUnit2D attacker, ref float damageAmount, ref float stunBuildUp);

    public struct DamagePopupData
    {
        public float Amount;
        public DamageType Type;
        public bool WasCrit;
        public BlockOutcome BlockResult;
        public Vector3 WorldPosition;
        public string LabelOverride;
    }

    /// <summary>
    /// Core combatant component (Player or Enemy) managing Health, Stamina, Concentration,
    /// Stun Build-up / Stun state, Damage intake via DamageFormulas, and Damage Popup events.
    /// </summary>
    [RequireComponent(typeof(CharacterStats))]
    public class CombatUnit2D : MonoBehaviour
    {
        public string UnitName = "Unit";
        public bool IsPlayerTeam = true;
        public float StunDuration = 2.0f;
        public float StunDecayPerSecond = 8f;

        public CharacterStats Stats { get; private set; }
        public StatusEffectController Statuses { get; private set; }

        public float CurrentHealth { get; private set; }
        public float CurrentStamina { get; private set; }
        public float CurrentConcentration { get; private set; }
        public float CurrentStunBuildUp { get; private set; }
        public float StunRemaining { get; private set; }
        public bool IsDead { get; private set; }

        public bool IsStunned
        {
            get { return StunRemaining > 0f; }
        }

        public float MaxHealth
        {
            get { return Stats != null ? Stats.GetStat(StatType.MaxHealth) : 100f; }
        }

        public float MaxStamina
        {
            get { return Stats != null ? Stats.GetStat(StatType.MaxStamina) : 100f; }
        }

        public float MaxConcentration
        {
            get { return Stats != null ? Stats.GetStat(StatType.MaxConcentration) : 80f; }
        }

        public float MaxStunThreshold
        {
            get { return Stats != null ? Stats.GetStat(StatType.MaxStunThreshold) : 100f; }
        }

        public float HealthRatio
        {
            get { return MaxHealth > 0f ? Mathf.Clamp01(CurrentHealth / MaxHealth) : 0f; }
        }

        public IncomingBlockHandler BlockHandler;

        public event Action<DamagePopupData> OnDamagePopup;
        public event Action<CombatUnit2D> OnUnitStunned;
        public event Action<CombatUnit2D> OnUnitDied;

        private void Awake()
        {
            Stats = GetComponent<CharacterStats>();
            Statuses = GetComponent<StatusEffectController>();
            if (Statuses == null)
            {
                Statuses = gameObject.AddComponent<StatusEffectController>();
            }
            Statuses.Bind(Stats, this);

            if (Stats != null)
            {
                Stats.OnStatsChanged += HandleStatsChanged;
            }
            ResetResourcesFull();
        }

        private void OnDestroy()
        {
            if (Stats != null)
            {
                Stats.OnStatsChanged -= HandleStatsChanged;
            }
        }

        public void InitializeManual(CharacterStats stats, StatusEffectController statuses)
        {
            Stats = stats;
            Statuses = statuses;
            if (Statuses != null)
            {
                Statuses.Bind(Stats, this);
            }
            ResetResourcesFull();
        }

        public void ResetResourcesFull()
        {
            IsDead = false;
            StunRemaining = 0f;
            CurrentStunBuildUp = 0f;
            CurrentHealth = MaxHealth;
            CurrentStamina = MaxStamina;
            CurrentConcentration = MaxConcentration;
        }

        private void HandleStatsChanged()
        {
            CurrentHealth = Mathf.Min(CurrentHealth, MaxHealth);
            CurrentStamina = Mathf.Min(CurrentStamina, MaxStamina);
            CurrentConcentration = Mathf.Min(CurrentConcentration, MaxConcentration);
        }

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        public void Tick(float deltaTime)
        {
            if (IsDead || deltaTime <= 0f)
            {
                return;
            }

            if (StunRemaining > 0f)
            {
                StunRemaining = Mathf.Max(0f, StunRemaining - deltaTime);
            }
            else if (CurrentStunBuildUp > 0f)
            {
                CurrentStunBuildUp = Mathf.Max(0f, CurrentStunBuildUp - StunDecayPerSecond * deltaTime);
            }

            if (Stats != null)
            {
                CurrentHealth = Mathf.Min(MaxHealth, CurrentHealth + Stats.GetStat(StatType.HealthRegen) * deltaTime);
                CurrentStamina = Mathf.Min(MaxStamina, CurrentStamina + Stats.GetStat(StatType.StaminaRegen) * deltaTime);
                CurrentConcentration = Mathf.Min(MaxConcentration, CurrentConcentration + Stats.GetStat(StatType.ConcentrationRegen) * deltaTime);
            }
        }

        public bool SpendStamina(float amount)
        {
            if (amount <= 0f)
            {
                return true;
            }
            if (CurrentStamina < amount)
            {
                return false;
            }
            CurrentStamina = Mathf.Max(0f, CurrentStamina - amount);
            return true;
        }

        public void DrainStaminaToZero()
        {
            CurrentStamina = 0f;
        }

        public void RefundStamina(float amount)
        {
            if (amount > 0f)
            {
                CurrentStamina = Mathf.Min(MaxStamina, CurrentStamina + amount);
            }
        }

        public bool SpendConcentration(float amount)
        {
            if (amount <= 0f)
            {
                return true;
            }
            if (CurrentConcentration < amount)
            {
                return false;
            }
            CurrentConcentration = Mathf.Max(0f, CurrentConcentration - amount);
            return true;
        }

        public void SpendHealthRaw(float amount)
        {
            if (amount > 0f && !IsDead)
            {
                CurrentHealth = Mathf.Max(1f, CurrentHealth - amount);
            }
        }

        public void ApplyHeal(float amount)
        {
            if (IsDead || amount <= 0f)
            {
                return;
            }
            CurrentHealth = Mathf.Min(MaxHealth, CurrentHealth + amount);
            EmitPopup(amount, DamageType.Heal, false, BlockOutcome.None, null);
        }

        public DamageResult ReceiveAttack(
            CombatUnit2D attacker,
            float baseDamage,
            DamageType damageType,
            float baseStunBuildUp,
            float extraDamageMultiplier,
            float extraCritChance)
        {
            if (IsDead)
            {
                return new DamageResult();
            }

            DamageContext ctx = DamageContext.Create(
                attacker != null ? attacker.Stats : null,
                Stats,
                Statuses,
                HealthRatio,
                IsStunned,
                baseDamage,
                damageType,
                baseStunBuildUp);
            ctx.ExtraDamageMultiplier = extraDamageMultiplier;
            ctx.ExtraCritChance = extraCritChance;

            DamageResult result = DamageFormulas.Calculate(ctx);

            float appliedDamage = result.FinalAmount;
            float appliedStun = result.StunBuildUpApplied;
            BlockOutcome blockOutcome = BlockOutcome.None;

            if (BlockHandler != null)
            {
                blockOutcome = BlockHandler(attacker, ref appliedDamage, ref appliedStun);
                result.FinalAmount = appliedDamage;
                result.StunBuildUpApplied = appliedStun;
            }

            if (appliedDamage > 0f)
            {
                CurrentHealth = Mathf.Max(0f, CurrentHealth - appliedDamage);
            }

            if (appliedStun > 0f && !IsDead)
            {
                AddStunBuildUp(appliedStun);
            }

            string label = null;
            if (blockOutcome == BlockOutcome.PerfectParry)
            {
                label = "PERFECT PARRY!";
            }
            else if (blockOutcome == BlockOutcome.GuardBroken)
            {
                label = "GUARD BREAK!";
            }

            EmitPopup(appliedDamage, damageType, result.WasCrit, blockOutcome, label);

            if (CurrentHealth <= 0f && !IsDead)
            {
                IsDead = true;
                if (OnUnitDied != null)
                {
                    OnUnitDied(this);
                }
            }

            return result;
        }

        public void ApplyPeriodicEffect(float baseDamage, DamageType type, CombatUnit2D source)
        {
            if (IsDead || baseDamage <= 0f)
            {
                return;
            }
            if (type == DamageType.Heal)
            {
                ApplyHeal(baseDamage);
                return;
            }

            DamageContext ctx = DamageContext.Create(
                source != null ? source.Stats : null,
                Stats,
                Statuses,
                HealthRatio,
                IsStunned,
                baseDamage,
                type,
                0f);
            DamageResult res = DamageFormulas.Calculate(ctx);
            CurrentHealth = Mathf.Max(0f, CurrentHealth - res.FinalAmount);
            EmitPopup(res.FinalAmount, type, res.WasCrit, BlockOutcome.None, null);

            if (CurrentHealth <= 0f && !IsDead)
            {
                IsDead = true;
                if (OnUnitDied != null)
                {
                    OnUnitDied(this);
                }
            }
        }

        public void AddStunBuildUp(float amount)
        {
            if (IsDead || IsStunned || amount <= 0f)
            {
                return;
            }
            CurrentStunBuildUp += amount;
            if (CurrentStunBuildUp >= MaxStunThreshold)
            {
                TriggerImmediateStun(StunDuration);
            }
        }

        public void TriggerImmediateStun(float duration)
        {
            CurrentStunBuildUp = 0f;
            StunRemaining = Mathf.Max(StunRemaining, duration);
            EmitPopup(0f, DamageType.Stun, false, BlockOutcome.None, "STUNNED!");
            if (OnUnitStunned != null)
            {
                OnUnitStunned(this);
            }
        }

        private void EmitPopup(float amount, DamageType type, bool wasCrit, BlockOutcome block, string labelOverride)
        {
            if (OnDamagePopup != null)
            {
                DamagePopupData data = new DamagePopupData();
                data.Amount = amount;
                data.Type = type;
                data.WasCrit = wasCrit;
                data.BlockResult = block;
                data.WorldPosition = transform.position + Vector3.up * 0.9f;
                data.LabelOverride = labelOverride;
                OnDamagePopup(data);
            }
        }
    }
}
