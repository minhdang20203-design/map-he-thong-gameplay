using System;
using System.Collections.Generic;
using UnityEngine;

namespace RPGCore
{
    [Serializable]
    public class RuneSetBonusTier
    {
        public int RequiredPieces = 3;
        public string BonusTitle = "3-Piece Set Bonus";
        [TextArea(1, 3)] public string Description;
        public List<StatModifierEntry> Modifiers = new List<StatModifierEntry>();
    }

    [CreateAssetMenu(menuName = "RPG Core/Equipment/Rune Set Definition", fileName = "RuneSet_New")]
    public class RuneSetDefinitionSO : ScriptableObject
    {
        public string SetId = "Pyreweaver";
        public string DisplayName = "Pyreweaver";
        [TextArea(2, 4)] public string Description = "Empowers Fire damage and critical strikes against Burning foes.";
        public Color SetAccentColor = new Color(0.95f, 0.45f, 0.15f, 1f);
        public List<RuneSetBonusTier> BonusTiers = new List<RuneSetBonusTier>();
    }
}
