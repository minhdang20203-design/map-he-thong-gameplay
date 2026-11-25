using System;
using System.Collections.Generic;
using UnityEngine;

namespace RPGCore
{
    /// <summary>
    /// Manages the 6 Rune equipment slots, Rune bag inventory, Essence currency,
    /// upgrading/salvaging runes, and automatically activating Rune Set Bonuses (e.g. 3/6 pieces)
    /// into CharacterStats.
    /// </summary>
    public class RuneEquipmentManager : MonoBehaviour
    {
        public List<RuneSetDefinitionSO> RegisteredSets = new List<RuneSetDefinitionSO>();
        public int Essence = 250;

        private readonly Dictionary<RuneSlotType, RuneItemData> _equipped = new Dictionary<RuneSlotType, RuneItemData>();
        private readonly List<RuneItemData> _bag = new List<RuneItemData>();
        private CharacterStats _stats;

        public event Action OnEquipmentChanged;

        private void Awake()
        {
            _stats = GetComponent<CharacterStats>();
        }

        public void Bind(CharacterStats stats)
        {
            _stats = stats;
            RecalculateEquipmentModifiers();
        }

        public void AddToBag(RuneItemData rune)
        {
            if (rune == null)
            {
                return;
            }
            _bag.Add(rune);
            NotifyChanged();
        }

        public List<RuneItemData> GetBagRunes()
        {
            return _bag;
        }

        public RuneItemData GetEquipped(RuneSlotType slot)
        {
            RuneItemData item;
            if (_equipped.TryGetValue(slot, out item))
            {
                return item;
            }
            return null;
        }

        public bool EquipRune(RuneItemData rune)
        {
            if (rune == null)
            {
                return false;
            }

            // If slot already occupied, return previous rune to bag
            RuneItemData existing;
            if (_equipped.TryGetValue(rune.Slot, out existing) && existing != null)
            {
                if (!_bag.Contains(existing))
                {
                    _bag.Add(existing);
                }
            }

            _bag.Remove(rune);
            _equipped[rune.Slot] = rune;
            RecalculateEquipmentModifiers();
            NotifyChanged();
            return true;
        }

        public bool UnequipSlot(RuneSlotType slot)
        {
            RuneItemData existing;
            if (!_equipped.TryGetValue(slot, out existing) || existing == null)
            {
                return false;
            }

            _equipped.Remove(slot);
            _bag.Add(existing);
            RecalculateEquipmentModifiers();
            NotifyChanged();
            return true;
        }

        public bool UpgradeRune(RuneItemData rune, out string message)
        {
            if (rune == null)
            {
                message = "No rune selected.";
                return false;
            }
            if (rune.Level >= RuneItemData.MaxUpgradeLevel)
            {
                message = "Rune is already max level.";
                return false;
            }

            int cost = rune.GetUpgradeEssenceCost();
            if (Essence < cost)
            {
                message = string.Format("Need {0} Essence (have {1}).", cost, Essence);
                return false;
            }

            Essence -= cost;
            rune.Level++;
            RecalculateEquipmentModifiers();
            NotifyChanged();
            message = string.Format("Upgraded {0} to +{1} (cost {2} Essence).", rune.RuneName, rune.Level, cost);
            return true;
        }

        public int BreakdownRune(RuneItemData rune)
        {
            if (rune == null)
            {
                return 0;
            }

            // Remove from bag or equipped slot
            _bag.Remove(rune);
            RuneItemData eq;
            if (_equipped.TryGetValue(rune.Slot, out eq) && eq == rune)
            {
                _equipped.Remove(rune.Slot);
            }

            int gained = rune.GetBreakdownEssenceValue();
            Essence += gained;
            RecalculateEquipmentModifiers();
            NotifyChanged();
            return gained;
        }

        public Dictionary<string, int> GetEquippedSetCounts()
        {
            Dictionary<string, int> counts = new Dictionary<string, int>();
            foreach (KeyValuePair<RuneSlotType, RuneItemData> kv in _equipped)
            {
                RuneItemData r = kv.Value;
                if (r == null || string.IsNullOrEmpty(r.SetId))
                {
                    continue;
                }
                int cur;
                if (counts.TryGetValue(r.SetId, out cur))
                {
                    counts[r.SetId] = cur + 1;
                }
                else
                {
                    counts[r.SetId] = 1;
                }
            }
            return counts;
        }

        public RuneSetDefinitionSO FindSetDefinition(string setId)
        {
            if (string.IsNullOrEmpty(setId) || RegisteredSets == null)
            {
                return null;
            }
            for (int i = 0; i < RegisteredSets.Count; i++)
            {
                if (RegisteredSets[i] != null && RegisteredSets[i].SetId == setId)
                {
                    return RegisteredSets[i];
                }
            }
            return null;
        }

        public List<string> GetActiveSetBonusSummaries()
        {
            List<string> summaries = new List<string>();
            Dictionary<string, int> counts = GetEquippedSetCounts();
            foreach (KeyValuePair<string, int> kv in counts)
            {
                RuneSetDefinitionSO setDef = FindSetDefinition(kv.Key);
                if (setDef == null || setDef.BonusTiers == null)
                {
                    continue;
                }
                for (int i = 0; i < setDef.BonusTiers.Count; i++)
                {
                    RuneSetBonusTier tier = setDef.BonusTiers[i];
                    if (kv.Value >= tier.RequiredPieces)
                    {
                        summaries.Add(string.Format("[{0} ({1}/{2})] {3}: {4}",
                            setDef.DisplayName, kv.Value, tier.RequiredPieces, tier.BonusTitle, tier.Description));
                    }
                }
            }
            return summaries;
        }

        public void RecalculateEquipmentModifiers()
        {
            if (_stats == null)
            {
                return;
            }

            _stats.RemoveModifiersBySource(this);

            // 1. Add individual equipped rune stats
            foreach (KeyValuePair<RuneSlotType, RuneItemData> kv in _equipped)
            {
                if (kv.Value != null)
                {
                    _stats.AddModifiers(kv.Value.BuildStatEntries(), this);
                }
            }

            // 2. Add active Rune Set Bonuses
            Dictionary<string, int> counts = GetEquippedSetCounts();
            foreach (KeyValuePair<string, int> kv in counts)
            {
                RuneSetDefinitionSO setDef = FindSetDefinition(kv.Key);
                if (setDef == null || setDef.BonusTiers == null)
                {
                    continue;
                }
                for (int i = 0; i < setDef.BonusTiers.Count; i++)
                {
                    RuneSetBonusTier tier = setDef.BonusTiers[i];
                    if (kv.Value >= tier.RequiredPieces && tier.Modifiers != null)
                    {
                        _stats.AddModifiers(tier.Modifiers, this);
                    }
                }
            }
        }

        private void NotifyChanged()
        {
            if (OnEquipmentChanged != null)
            {
                OnEquipmentChanged();
            }
        }
    }
}
