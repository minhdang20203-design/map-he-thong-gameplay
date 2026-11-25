using System;
using System.Collections.Generic;
using UnityEngine;

namespace RPGCore
{
    [Serializable]
    public struct RuneStatRoll
    {
        public StatType Stat;
        public StatModMode Mode;
        public float BaseValue;

        public RuneStatRoll(StatType stat, float baseValue, StatModMode mode)
        {
            Stat = stat;
            BaseValue = baseValue;
            Mode = mode;
        }
    }

    /// <summary>
    /// Instance data for an equippable Rune item supporting 6 rarities, 1..5 Stars,
    /// Level upgrades, Primary + Secondary stats, Set membership, and Essence breakdown.
    /// </summary>
    [Serializable]
    public class RuneItemData
    {
        public const int MaxUpgradeLevel = 15;

        public string InstanceId;
        public string RuneName;
        public string SetId;
        public RuneSlotType Slot;
        public RuneRarity Rarity;
        public int Stars;
        public int Level;
        public RuneStatRoll PrimaryStat;
        public List<RuneStatRoll> SecondaryStats = new List<RuneStatRoll>();

        public static float GetRarityMultiplier(RuneRarity rarity)
        {
            switch (rarity)
            {
                case RuneRarity.Normal: return 1.00f;
                case RuneRarity.Uncommon: return 1.15f;
                case RuneRarity.Rare: return 1.35f;
                case RuneRarity.Heroic: return 1.60f;
                case RuneRarity.Mythical: return 1.90f;
                case RuneRarity.Ancient: return 2.30f;
                default: return 1.00f;
            }
        }

        public static Color GetRarityColor(RuneRarity rarity)
        {
            switch (rarity)
            {
                case RuneRarity.Normal: return new Color(0.82f, 0.82f, 0.82f, 1f);
                case RuneRarity.Uncommon: return new Color(0.32f, 0.82f, 0.40f, 1f);
                case RuneRarity.Rare: return new Color(0.28f, 0.60f, 0.96f, 1f);
                case RuneRarity.Heroic: return new Color(0.72f, 0.36f, 0.94f, 1f);
                case RuneRarity.Mythical: return new Color(0.98f, 0.62f, 0.16f, 1f);
                case RuneRarity.Ancient: return new Color(0.95f, 0.25f, 0.32f, 1f);
                default: return Color.white;
            }
        }

        public float GetStarMultiplier()
        {
            int clampedStars = Mathf.Clamp(Stars, 1, 5);
            return 1f + (clampedStars - 1) * 0.12f;
        }

        public float GetScaledPrimaryValue()
        {
            float levelMult = 1f + Level * 0.10f;
            return PrimaryStat.BaseValue * GetRarityMultiplier(Rarity) * GetStarMultiplier() * levelMult;
        }

        public float GetScaledSecondaryValue(int index)
        {
            if (SecondaryStats == null || index < 0 || index >= SecondaryStats.Count)
            {
                return 0f;
            }
            // Secondary stats receive a boost every 3 upgrade levels (+3, +6, +9, +12, +15)
            int milestoneTiers = Level / 3;
            float milestoneMult = 1f + milestoneTiers * 0.15f;
            return SecondaryStats[index].BaseValue * GetRarityMultiplier(Rarity) * milestoneMult;
        }

        public int GetUpgradeEssenceCost()
        {
            if (Level >= MaxUpgradeLevel)
            {
                return 0;
            }
            int rarityBase = ((int)Rarity + 1) * 15;
            return Mathf.RoundToInt(rarityBase * (1f + Level * 0.45f) * GetStarMultiplier());
        }

        public int GetBreakdownEssenceValue()
        {
            int rarityBase = ((int)Rarity + 1) * 20;
            int starsBonus = Mathf.Clamp(Stars, 1, 5) * 12;
            int levelRefund = Level * 10;
            return rarityBase + starsBonus + levelRefund;
        }

        public List<StatModifierEntry> BuildStatEntries()
        {
            List<StatModifierEntry> entries = new List<StatModifierEntry>();
            entries.Add(new StatModifierEntry(PrimaryStat.Stat, GetScaledPrimaryValue(), PrimaryStat.Mode));
            if (SecondaryStats != null)
            {
                for (int i = 0; i < SecondaryStats.Count; i++)
                {
                    entries.Add(new StatModifierEntry(SecondaryStats[i].Stat, GetScaledSecondaryValue(i), SecondaryStats[i].Mode));
                }
            }
            return entries;
        }

        public static RuneItemData CreateSample(
            string id,
            string name,
            string setId,
            RuneSlotType slot,
            RuneRarity rarity,
            int stars,
            RuneStatRoll primary,
            params RuneStatRoll[] secondaries)
        {
            RuneItemData r = new RuneItemData();
            r.InstanceId = id;
            r.RuneName = name;
            r.SetId = setId;
            r.Slot = slot;
            r.Rarity = rarity;
            r.Stars = Mathf.Clamp(stars, 1, 5);
            r.Level = 0;
            r.PrimaryStat = primary;
            r.SecondaryStats = new List<RuneStatRoll>();
            if (secondaries != null)
            {
                for (int i = 0; i < secondaries.Length; i++)
                {
                    r.SecondaryStats.Add(secondaries[i]);
                }
            }
            return r;
        }
    }
}
