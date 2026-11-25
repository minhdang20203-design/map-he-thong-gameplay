using System.Collections.Generic;
using UnityEngine;

namespace RPGCore
{
    /// <summary>
    /// Represents a single node in a branching Skill Tree.
    /// Supports prerequisites, branch point gates, mutually exclusive choices,
    /// spell unlocks, spell upgrades, and per-rank stat bonuses.
    /// </summary>
    [CreateAssetMenu(menuName = "RPG Core/Skills/Skill Tree Node", fileName = "SkillNode_New")]
    public class SkillTreeNodeSO : ScriptableObject
    {
        [Header("Identity")]
        public string NodeId = "Node_Root";
        public string DisplayName = "Vanguard Foundation";
        [TextArea(2, 4)] public string Description;
        public Sprite Icon;

        [Header("Graph & Unlock Rules")]
        public bool IsStartingNode = false;
        public bool StartUnlocked = false;
        public int MaximumPoints = 1;
        public int AdditionalBranchPointsRequired = 0;
        public List<SkillTreeNodeSO> Prerequisites = new List<SkillTreeNodeSO>();
        public List<SkillTreeNodeSO> MutuallyExclusiveWith = new List<SkillTreeNodeSO>();

        [Header("Spell Unlock / Upgrade")]
        public SpellDefinitionSO UnlockSpell;
        public string AssociatedSpellId;
        public string SpellUpgradeName;
        public float SpellDamageBonusPerRank = 0f;
        public float SpellCooldownReductionPerRank = 0f;
        public int SpellExtraStacksPerRank = 0;

        [Header("Stat Bonuses (Per Point Invested)")]
        public List<StatModifierEntry> StatImprovementsPerRank = new List<StatModifierEntry>();
    }
}
