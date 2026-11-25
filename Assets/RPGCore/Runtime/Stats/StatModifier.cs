using System;

namespace RPGCore
{
    public enum StatModMode
    {
        Flat = 0,
        PercentAdd = 1,
        PercentMult = 2
    }

    [Serializable]
    public struct StatModifierEntry
    {
        public StatType Stat;
        public StatModMode Mode;
        public float Value;

        public StatModifierEntry(StatType stat, float value, StatModMode mode)
        {
            Stat = stat;
            Value = value;
            Mode = mode;
        }
    }

    public class StatModifier
    {
        public StatType Stat;
        public StatModMode Mode;
        public float Value;
        public object Source;

        public StatModifier(StatType stat, float value, StatModMode mode, object source)
        {
            Stat = stat;
            Value = value;
            Mode = mode;
            Source = source;
        }
    }

    [Serializable]
    public struct AttributeBonusEntry
    {
        public AttributeType Attribute;
        public int Bonus;

        public AttributeBonusEntry(AttributeType attribute, int bonus)
        {
            Attribute = attribute;
            Bonus = bonus;
        }
    }
}
