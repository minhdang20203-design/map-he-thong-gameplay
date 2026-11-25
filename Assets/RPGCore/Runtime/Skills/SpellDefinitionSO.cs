using System.Collections.Generic;
using UnityEngine;

namespace RPGCore
{
    /// <summary>
    /// Data asset for a skill/spell matching the 21-column MasterSpellSettings CSV schema,
    /// plus structured runtime gameplay fields for stacking effects, stack consumption, and stun.
    /// </summary>
    [CreateAssetMenu(menuName = "RPG Core/Skills/Spell Definition", fileName = "Spell_New")]
    public class SpellDefinitionSO : ScriptableObject
    {
        [Header("Identity (CSV Columns 1-6)")]
        public string SpellId = "FlameSlash";
        public string DisplayName = "Flame Slash";
        public string Element = "Fire";
        [TextArea(2, 5)] public string Description;
        [TextArea(2, 5)] public string ModifiersText;
        public string EffectsText;
        public Sprite Icon;

        [Header("Costs & Timings (CSV Columns 7-12)")]
        public float StaminaCost = 15f;
        public float ConcentrationCost = 0f;
        [Range(0f, 100f)] public float HealthCostPercent = 0f;
        public float Cooldown = 6f;
        public float CastRadius = 6f;
        public float CastTime = 0f;

        [Header("Targeting & Tags (CSV Columns 13-15)")]
        public CastRestriction CastRestriction = CastRestriction.EnemyOnly;
        public bool FriendlyFire = false;
        public List<string> SpellTags = new List<string>();

        [Header("Damage & Charges (CSV Columns 16-21)")]
        public float BaseDamage = 25f;
        public DamageType DamageType = DamageType.Strike;
        public float SpellRadius = 2.5f;
        public int Charges = 1;
        public float ChargeRecharge = 0f;
        public float ChargeTime = 0f;

        [Header("Runtime Combat Behavior")]
        public bool InterruptibleOnStun = true;
        public float BaseStunBuildUp = 15f;
        public StackEffectDefinitionSO AppliesEffect;
        public int ApplyStackCount = 0;
        public StackEffectType ConsumesEffect = StackEffectType.None;
        public int MaxConsumeStacks = 0;
        public float BonusDamagePctPerConsumedStack = 0.05f;
    }
}
