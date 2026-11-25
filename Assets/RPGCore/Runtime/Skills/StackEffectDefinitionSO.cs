using System.Collections.Generic;
using UnityEngine;

namespace RPGCore
{
    [CreateAssetMenu(menuName = "RPG Core/Skills/Stack Effect Definition", fileName = "StackEffect_New")]
    public class StackEffectDefinitionSO : ScriptableObject
    {
        public StackEffectType EffectType = StackEffectType.Bleeding;
        public string DisplayName = "Bleeding";
        [TextArea(2, 4)] public string Description = "Deals periodic physical damage over time.";
        public bool IsDebuff = true;

        [Header("Stacking Rules")]
        public int StackLimit = 10;
        public float DefaultDuration = 6.0f;
        public bool RefreshDurationOnApply = true;

        [Header("Periodic Damage / Heal (Optional)")]
        public float TickInterval = 1.0f;
        public float TickBaseDamagePerStack = 0f;
        public DamageType TickDamageType = DamageType.Strike;

        [Header("Per-Stack Stat Modifiers")]
        public List<StatModifierEntry> PerStackModifiers = new List<StatModifierEntry>();
    }
}
