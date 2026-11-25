using UnityEngine;

namespace RPGCore
{
    public struct DamageContext
    {
        public CharacterStats AttackerStats;
        public CharacterStats DefenderStats;
        public StatusEffectController DefenderStatuses;
        public float DefenderHealthRatio;
        public bool DefenderIsStunned;

        public float BaseAmount;
        public DamageType Type;
        public float BaseStunBuildUp;
        public float ExtraDamageMultiplier; // e.g. from consumed stacks, combo hit 3, counter-attack
        public float ExtraCritChance;
        public float ExtraArmorPenetration;

        /// <summary>
        /// Set &lt; 0 for normal UnityEngine.Random roll, or 0..1 for deterministic unit tests.
        /// </summary>
        public float CritRollOverride;

        public static DamageContext Create(
            CharacterStats attacker,
            CharacterStats defender,
            StatusEffectController defenderStatuses,
            float defenderHealthRatio,
            bool defenderIsStunned,
            float baseAmount,
            DamageType type,
            float baseStunBuildUp)
        {
            DamageContext ctx = new DamageContext();
            ctx.AttackerStats = attacker;
            ctx.DefenderStats = defender;
            ctx.DefenderStatuses = defenderStatuses;
            ctx.DefenderHealthRatio = defenderHealthRatio;
            ctx.DefenderIsStunned = defenderIsStunned;
            ctx.BaseAmount = baseAmount;
            ctx.Type = type;
            ctx.BaseStunBuildUp = baseStunBuildUp;
            ctx.ExtraDamageMultiplier = 1f;
            ctx.ExtraCritChance = 0f;
            ctx.ExtraArmorPenetration = 0f;
            ctx.CritRollOverride = -1f;
            return ctx;
        }
    }

    public struct DamageResult
    {
        public DamageType Type;
        public float RawAmount;
        public float FinalAmount;
        public float MitigationPercent;
        public float ConditionalBonusPercent;
        public bool WasCrit;
        public float StunBuildUpApplied;
    }

    /// <summary>
    /// Pure deterministic RPG damage, healing, mitigation, piercing, conditional status bonus,
    /// critical hit, and stun build-up calculation engine.
    /// </summary>
    public static class DamageFormulas
    {
        public const float DefenseConstant = 100f;
        public const float MaxMitigation = 0.85f;
        public const float MaxNegativeDefenseAmplify = 0.50f;

        public static DamageResult Calculate(DamageContext ctx)
        {
            DamageResult res = new DamageResult();
            res.Type = ctx.Type;

            float mult = ctx.ExtraDamageMultiplier > 0f ? ctx.ExtraDamageMultiplier : 1f;

            // 1. Healing path
            if (ctx.Type == DamageType.Heal)
            {
                float healPower = ctx.AttackerStats != null ? ctx.AttackerStats.GetStat(StatType.HealingPower) : 0f;
                float rawHeal = ctx.BaseAmount * (1f + healPower / 100f) * mult;
                res.RawAmount = rawHeal;
                res.FinalAmount = Mathf.Max(0f, rawHeal);
                res.MitigationPercent = 0f;
                res.WasCrit = false;
                return res;
            }

            // 2. Pure Stun path
            if (ctx.Type == DamageType.Stun)
            {
                float stunPow = ctx.AttackerStats != null ? ctx.AttackerStats.GetStat(StatType.StunPower) : 0f;
                res.StunBuildUpApplied = Mathf.Max(0f, (ctx.BaseAmount + ctx.BaseStunBuildUp) * (1f + stunPow) * mult);
                res.FinalAmount = 0f;
                return res;
            }

            // 3. Offensive Physical or Magic Damage
            bool isPhysical = RPGEnumHelpers.IsPhysical(ctx.Type);
            float power = 0f;
            float typedDmgBonus = 0f;

            if (ctx.AttackerStats != null)
            {
                power = isPhysical
                    ? ctx.AttackerStats.GetStat(StatType.PhysicalPower)
                    : ctx.AttackerStats.GetStat(StatType.MagicPower);
                typedDmgBonus = GetTypedDamageStat(ctx.AttackerStats, ctx.Type);
            }

            // 4. Conditional Status & Health Threshold Bonuses
            float condDmgBonus = 0f;
            float condCritBonus = 0f;
            if (ctx.AttackerStats != null)
            {
                bool bleeding = ctx.DefenderStatuses != null && ctx.DefenderStatuses.HasEffect(StackEffectType.Bleeding);
                bool poisoned = ctx.DefenderStatuses != null && ctx.DefenderStatuses.HasEffect(StackEffectType.Poison);
                bool burning = ctx.DefenderStatuses != null && ctx.DefenderStatuses.HasEffect(StackEffectType.Burning);
                bool chilled = ctx.DefenderStatuses != null && ctx.DefenderStatuses.HasEffect(StackEffectType.Chill);
                bool vulnerable = ctx.DefenderStatuses != null && ctx.DefenderStatuses.HasEffect(StackEffectType.Vulnerable);

                if (bleeding)
                {
                    condDmgBonus += ctx.AttackerStats.GetStat(StatType.DamageVsBleeding);
                    condCritBonus += ctx.AttackerStats.GetStat(StatType.CritChanceVsBleeding);
                }
                if (poisoned)
                {
                    condDmgBonus += ctx.AttackerStats.GetStat(StatType.DamageVsPoison);
                    condCritBonus += ctx.AttackerStats.GetStat(StatType.CritChanceVsPoison);
                }
                if (burning)
                {
                    condDmgBonus += ctx.AttackerStats.GetStat(StatType.DamageVsBurning);
                    condCritBonus += ctx.AttackerStats.GetStat(StatType.CritChanceVsBurning);
                }
                if (chilled)
                {
                    condDmgBonus += ctx.AttackerStats.GetStat(StatType.DamageVsChilled);
                    condCritBonus += ctx.AttackerStats.GetStat(StatType.CritChanceVsChilled);
                }
                if (ctx.DefenderIsStunned)
                {
                    condDmgBonus += ctx.AttackerStats.GetStat(StatType.DamageVsStunned);
                    condCritBonus += ctx.AttackerStats.GetStat(StatType.CritChanceVsStunned);
                }
                if (ctx.DefenderHealthRatio <= 0.40f)
                {
                    condDmgBonus += ctx.AttackerStats.GetStat(StatType.DamageVsLowHealth40);
                }
                if (ctx.DefenderHealthRatio >= 0.99f)
                {
                    condDmgBonus += ctx.AttackerStats.GetStat(StatType.DamageVsFullHealth);
                }
                if (vulnerable)
                {
                    condDmgBonus += 0.15f;
                }
            }

            float raw = ctx.BaseAmount * (1f + power / 100f) * (1f + typedDmgBonus) * (1f + condDmgBonus) * mult;
            res.ConditionalBonusPercent = condDmgBonus;
            res.RawAmount = raw;

            // 5. Critical Hit Evaluation
            float critChance = ctx.ExtraCritChance + condCritBonus;
            float critDamage = 1.5f;
            if (ctx.AttackerStats != null)
            {
                critChance += ctx.AttackerStats.GetStat(StatType.CritChance);
                critDamage = Mathf.Max(1.1f, ctx.AttackerStats.GetStat(StatType.CritDamage));
            }
            critChance = Mathf.Clamp01(critChance);

            float roll = ctx.CritRollOverride >= 0f ? ctx.CritRollOverride : UnityEngine.Random.value;
            if (critChance > 0f && roll < critChance)
            {
                res.WasCrit = true;
                raw *= critDamage;
            }

            // 6. Armor / Resistance Mitigation after Penetration & Piercing
            float baseDef = 0f;
            float typedDef = 0f;
            if (ctx.DefenderStats != null)
            {
                baseDef = isPhysical
                    ? ctx.DefenderStats.GetStat(StatType.Armor)
                    : ctx.DefenderStats.GetStat(StatType.Resistance);
                typedDef = GetTypedDefenseStat(ctx.DefenderStats, ctx.Type);
            }

            float penPct = ctx.ExtraArmorPenetration;
            float flatPiercing = 0f;
            if (ctx.AttackerStats != null)
            {
                penPct += isPhysical
                    ? ctx.AttackerStats.GetStat(StatType.ArmorPenetration)
                    : ctx.AttackerStats.GetStat(StatType.ResistancePenetration);
                flatPiercing = GetTypedPiercingStat(ctx.AttackerStats, ctx.Type);
            }
            penPct = Mathf.Clamp(penPct, 0f, 0.95f);

            float totalDef = baseDef + typedDef;
            float effectiveDef = totalDef * (1f - penPct) - flatPiercing;

            float postMitigation;
            if (effectiveDef >= 0f)
            {
                float mitigation = Mathf.Min(MaxMitigation, effectiveDef / (effectiveDef + DefenseConstant));
                res.MitigationPercent = mitigation;
                postMitigation = raw * (1f - mitigation);
            }
            else
            {
                float amplify = Mathf.Min(MaxNegativeDefenseAmplify, -effectiveDef / DefenseConstant);
                res.MitigationPercent = -amplify;
                postMitigation = raw * (1f + amplify);
            }

            res.FinalAmount = Mathf.Max(1f, postMitigation);

            // 7. Stun Build-Up Calculation
            if (ctx.BaseStunBuildUp > 0f)
            {
                float stunPow = ctx.AttackerStats != null ? ctx.AttackerStats.GetStat(StatType.StunPower) : 0f;
                res.StunBuildUpApplied = ctx.BaseStunBuildUp * (1f + stunPow) * (res.WasCrit ? 1.25f : 1f);
            }

            return res;
        }

        private static float GetTypedDamageStat(CharacterStats stats, DamageType type)
        {
            switch (type)
            {
                case DamageType.Strike: return stats.GetStat(StatType.StrikeDamage);
                case DamageType.Thrust: return stats.GetStat(StatType.ThrustDamage);
                case DamageType.Blunt: return stats.GetStat(StatType.BluntDamage);
                case DamageType.Fire: return stats.GetStat(StatType.FireDamage);
                case DamageType.Ice: return stats.GetStat(StatType.IceDamage);
                case DamageType.Electric: return stats.GetStat(StatType.ElectricDamage);
                case DamageType.Decay: return stats.GetStat(StatType.DecayDamage);
                case DamageType.Ether: return stats.GetStat(StatType.EtherDamage);
                default: return 0f;
            }
        }

        private static float GetTypedDefenseStat(CharacterStats stats, DamageType type)
        {
            switch (type)
            {
                case DamageType.Strike: return stats.GetStat(StatType.StrikeArmor);
                case DamageType.Thrust: return stats.GetStat(StatType.ThrustArmor);
                case DamageType.Blunt: return stats.GetStat(StatType.BluntArmor);
                case DamageType.Fire: return stats.GetStat(StatType.FireResistance);
                case DamageType.Ice: return stats.GetStat(StatType.IceResistance);
                case DamageType.Electric: return stats.GetStat(StatType.ElectricResistance);
                case DamageType.Decay: return stats.GetStat(StatType.DecayResistance);
                case DamageType.Ether: return stats.GetStat(StatType.EtherResistance);
                default: return 0f;
            }
        }

        private static float GetTypedPiercingStat(CharacterStats stats, DamageType type)
        {
            switch (type)
            {
                case DamageType.Strike: return stats.GetStat(StatType.StrikePiercing);
                case DamageType.Thrust: return stats.GetStat(StatType.ThrustPiercing);
                case DamageType.Blunt: return stats.GetStat(StatType.BluntPiercing);
                case DamageType.Fire: return stats.GetStat(StatType.FirePiercing);
                case DamageType.Ice: return stats.GetStat(StatType.IcePiercing);
                case DamageType.Electric: return stats.GetStat(StatType.ElectricPiercing);
                case DamageType.Decay: return stats.GetStat(StatType.DecayPiercing);
                case DamageType.Ether: return stats.GetStat(StatType.EtherPiercing);
                default: return 0f;
            }
        }
    }
}
