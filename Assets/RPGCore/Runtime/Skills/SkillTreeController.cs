using System;
using System.Collections.Generic;
using UnityEngine;

namespace RPGCore
{
    public enum SkillNodeVisualState
    {
        Locked,
        ExclusiveLocked,
        Available,
        Invested,
        Maxed
    }

    /// <summary>
    /// Manages a character's Skill Tree graph: investing points, enforcing prerequisites and
    /// MutuallyExclusiveWith branch locks, safe graph-validated refunding, Respec (Gold or Free),
    /// live keyword search, and syncing stats & spell upgrades to CharacterStats and SpellCaster.
    /// </summary>
    public class SkillTreeController : MonoBehaviour
    {
        public List<SkillTreeNodeSO> AllNodes = new List<SkillTreeNodeSO>();
        public int AvailableSkillPoints = 6;
        public int RespecCostPerPoint = 25;

        private readonly Dictionary<string, SkillTreeNodeSO> _nodeLookup = new Dictionary<string, SkillTreeNodeSO>();
        private readonly Dictionary<string, int> _investedPoints = new Dictionary<string, int>();

        private CharacterStats _stats;
        private SpellCaster _caster;

        public event Action OnTreeChanged;

        private void Awake()
        {
            _stats = GetComponent<CharacterStats>();
            _caster = GetComponent<SpellCaster>();
            RebuildLookup();
        }

        public void Bind(CharacterStats stats, SpellCaster caster)
        {
            _stats = stats;
            _caster = caster;
            SyncAllEffects();
        }

        public void RebuildLookup()
        {
            _nodeLookup.Clear();
            for (int i = 0; i < AllNodes.Count; i++)
            {
                SkillTreeNodeSO node = AllNodes[i];
                if (node != null && !string.IsNullOrEmpty(node.NodeId))
                {
                    _nodeLookup[node.NodeId] = node;
                    if (node.StartUnlocked && GetPoints(node.NodeId) == 0)
                    {
                        _investedPoints[node.NodeId] = 1;
                    }
                }
            }
            SyncAllEffects();
        }

        public int GetPoints(string nodeId)
        {
            int pts;
            if (!string.IsNullOrEmpty(nodeId) && _investedPoints.TryGetValue(nodeId, out pts))
            {
                return pts;
            }
            return 0;
        }

        public int GetTotalInvestedPoints()
        {
            int total = 0;
            foreach (KeyValuePair<string, int> kv in _investedPoints)
            {
                total += kv.Value;
            }
            return total;
        }

        public bool IsLockedByMutualExclusion(SkillTreeNodeSO node, out SkillTreeNodeSO conflictingNode)
        {
            conflictingNode = null;
            if (node == null)
            {
                return false;
            }

            // Direct exclusion list on this node
            if (node.MutuallyExclusiveWith != null)
            {
                for (int i = 0; i < node.MutuallyExclusiveWith.Count; i++)
                {
                    SkillTreeNodeSO other = node.MutuallyExclusiveWith[i];
                    if (other != null && GetPoints(other.NodeId) > 0)
                    {
                        conflictingNode = other;
                        return true;
                    }
                }
            }

            // Symmetric check: another invested node lists this node as mutually exclusive
            foreach (KeyValuePair<string, int> kv in _investedPoints)
            {
                if (kv.Value <= 0 || kv.Key == node.NodeId)
                {
                    continue;
                }
                SkillTreeNodeSO investedNode;
                if (_nodeLookup.TryGetValue(kv.Key, out investedNode) && investedNode.MutuallyExclusiveWith != null)
                {
                    for (int i = 0; i < investedNode.MutuallyExclusiveWith.Count; i++)
                    {
                        if (investedNode.MutuallyExclusiveWith[i] == node)
                        {
                            conflictingNode = investedNode;
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        public bool CanInvest(string nodeId, out string reason)
        {
            reason = string.Empty;
            SkillTreeNodeSO node;
            if (!_nodeLookup.TryGetValue(nodeId, out node))
            {
                reason = "Node not found.";
                return false;
            }

            if (AvailableSkillPoints <= 0)
            {
                reason = "No available skill points.";
                return false;
            }

            int current = GetPoints(nodeId);
            if (current >= Mathf.Max(1, node.MaximumPoints))
            {
                reason = "Node is already at maximum rank.";
                return false;
            }

            SkillTreeNodeSO conflict;
            if (IsLockedByMutualExclusion(node, out conflict))
            {
                reason = string.Format("Locked by mutually exclusive choice: {0}.", conflict.DisplayName);
                return false;
            }

            int totalSpent = GetTotalInvestedPoints();
            if (totalSpent < node.AdditionalBranchPointsRequired)
            {
                reason = string.Format("Requires {0} total points in tree (have {1}).", node.AdditionalBranchPointsRequired, totalSpent);
                return false;
            }

            if (!node.IsStartingNode && node.Prerequisites != null && node.Prerequisites.Count > 0)
            {
                for (int i = 0; i < node.Prerequisites.Count; i++)
                {
                    SkillTreeNodeSO pre = node.Prerequisites[i];
                    if (pre != null && GetPoints(pre.NodeId) <= 0)
                    {
                        reason = string.Format("Requires prerequisite: {0}.", pre.DisplayName);
                        return false;
                    }
                }
            }

            return true;
        }

        public bool InvestPoint(string nodeId, out string reason)
        {
            if (!CanInvest(nodeId, out reason))
            {
                return false;
            }

            AvailableSkillPoints--;
            _investedPoints[nodeId] = GetPoints(nodeId) + 1;
            SyncAllEffects();
            if (OnTreeChanged != null)
            {
                OnTreeChanged();
            }
            return true;
        }

        /// <summary>
        /// Checks whether reducing nodeId by 1 point keeps every other invested node valid
        /// (no orphaned downstream prerequisites and no broken branch point gates).
        /// </summary>
        public bool CanRefund(string nodeId, out string reason)
        {
            reason = string.Empty;
            SkillTreeNodeSO node;
            if (!_nodeLookup.TryGetValue(nodeId, out node))
            {
                reason = "Node not found.";
                return false;
            }

            int current = GetPoints(nodeId);
            if (current <= 0)
            {
                reason = "No points invested in this node.";
                return false;
            }

            if (node.StartUnlocked && current <= 1)
            {
                reason = "Starting unlocked node cannot be refunded below 1.";
                return false;
            }

            // Temporarily simulate decrement
            int simulatedNewRank = current - 1;
            int simulatedTotal = GetTotalInvestedPoints() - 1;

            foreach (KeyValuePair<string, int> kv in _investedPoints)
            {
                if (kv.Value <= 0 || kv.Key == nodeId)
                {
                    continue;
                }

                SkillTreeNodeSO other;
                if (!_nodeLookup.TryGetValue(kv.Key, out other))
                {
                    continue;
                }

                // If node drops to 0, ensure no invested node requires it as a prerequisite
                if (simulatedNewRank == 0 && other.Prerequisites != null)
                {
                    for (int i = 0; i < other.Prerequisites.Count; i++)
                    {
                        if (other.Prerequisites[i] == node)
                        {
                            reason = string.Format("Cannot refund: required by {0}.", other.DisplayName);
                            return false;
                        }
                    }
                }

                // Check branch points gate: total excluding 'other' itself must still satisfy its requirement
                if (other.AdditionalBranchPointsRequired > 0)
                {
                    int totalBeforeOther = simulatedTotal - kv.Value;
                    if (totalBeforeOther < other.AdditionalBranchPointsRequired)
                    {
                        reason = string.Format("Cannot refund: {0} requires {1} branch points.", other.DisplayName, other.AdditionalBranchPointsRequired);
                        return false;
                    }
                }
            }

            return true;
        }

        public bool RefundPoint(string nodeId, out string reason)
        {
            if (!CanRefund(nodeId, out reason))
            {
                return false;
            }

            int next = GetPoints(nodeId) - 1;
            if (next <= 0)
            {
                _investedPoints.Remove(nodeId);
            }
            else
            {
                _investedPoints[nodeId] = next;
            }

            AvailableSkillPoints++;
            SyncAllEffects();
            if (OnTreeChanged != null)
            {
                OnTreeChanged();
            }
            return true;
        }

        public bool RespecAll(bool freeRespec, ref int playerGold, out string message)
        {
            int refundablePoints = 0;
            foreach (KeyValuePair<string, int> kv in _investedPoints)
            {
                SkillTreeNodeSO node;
                if (_nodeLookup.TryGetValue(kv.Key, out node) && node.StartUnlocked)
                {
                    refundablePoints += Mathf.Max(0, kv.Value - 1);
                }
                else
                {
                    refundablePoints += kv.Value;
                }
            }

            if (refundablePoints <= 0)
            {
                message = "Nothing to respec.";
                return false;
            }

            int goldCost = freeRespec ? 0 : refundablePoints * RespecCostPerPoint;
            if (playerGold < goldCost)
            {
                message = string.Format("Need {0} Gold to respec (have {1}).", goldCost, playerGold);
                return false;
            }

            playerGold -= goldCost;
            _investedPoints.Clear();
            foreach (KeyValuePair<string, SkillTreeNodeSO> kv in _nodeLookup)
            {
                if (kv.Value.StartUnlocked)
                {
                    _investedPoints[kv.Key] = 1;
                }
            }

            AvailableSkillPoints += refundablePoints;
            SyncAllEffects();
            if (OnTreeChanged != null)
            {
                OnTreeChanged();
            }

            message = string.Format("Respecced {0} points (cost: {1} Gold).", refundablePoints, goldCost);
            return true;
        }

        public SkillNodeVisualState GetNodeVisualState(string nodeId)
        {
            SkillTreeNodeSO node;
            if (!_nodeLookup.TryGetValue(nodeId, out node))
            {
                return SkillNodeVisualState.Locked;
            }

            int pts = GetPoints(nodeId);
            if (pts >= Mathf.Max(1, node.MaximumPoints))
            {
                return SkillNodeVisualState.Maxed;
            }
            if (pts > 0)
            {
                return SkillNodeVisualState.Invested;
            }

            SkillTreeNodeSO conflict;
            if (IsLockedByMutualExclusion(node, out conflict))
            {
                return SkillNodeVisualState.ExclusiveLocked;
            }

            string unused;
            if (CanInvest(nodeId, out unused))
            {
                return SkillNodeVisualState.Available;
            }
            return SkillNodeVisualState.Locked;
        }

        public List<SkillTreeNodeSO> SearchNodes(string keyword)
        {
            List<SkillTreeNodeSO> matches = new List<SkillTreeNodeSO>();
            if (string.IsNullOrEmpty(keyword))
            {
                return matches;
            }

            string lower = keyword.ToLowerInvariant();
            for (int i = 0; i < AllNodes.Count; i++)
            {
                SkillTreeNodeSO n = AllNodes[i];
                if (n == null)
                {
                    continue;
                }
                bool hit = (n.DisplayName != null && n.DisplayName.ToLowerInvariant().Contains(lower))
                        || (n.Description != null && n.Description.ToLowerInvariant().Contains(lower))
                        || (n.SpellUpgradeName != null && n.SpellUpgradeName.ToLowerInvariant().Contains(lower));
                if (hit)
                {
                    matches.Add(n);
                }
            }
            return matches;
        }

        public void SyncAllEffects()
        {
            if (_stats != null)
            {
                _stats.RemoveModifiersBySource(this);
            }

            Dictionary<string, SpellUpgradeBonus> spellTotals = new Dictionary<string, SpellUpgradeBonus>();

            foreach (KeyValuePair<string, int> kv in _investedPoints)
            {
                if (kv.Value <= 0)
                {
                    continue;
                }
                SkillTreeNodeSO node;
                if (!_nodeLookup.TryGetValue(kv.Key, out node))
                {
                    continue;
                }

                // 1. Apply per-rank stat modifiers
                if (_stats != null && node.StatImprovementsPerRank != null)
                {
                    for (int i = 0; i < node.StatImprovementsPerRank.Count; i++)
                    {
                        StatModifierEntry entry = node.StatImprovementsPerRank[i];
                        _stats.AddModifier(new StatModifier(entry.Stat, entry.Value * kv.Value, entry.Mode, this));
                    }
                }

                // 2. Unlock spell
                if (_caster != null && node.UnlockSpell != null)
                {
                    _caster.LearnSpell(node.UnlockSpell);
                }

                // 3. Accumulate spell upgrade bonuses
                if (!string.IsNullOrEmpty(node.AssociatedSpellId))
                {
                    SpellUpgradeBonus agg;
                    if (!spellTotals.TryGetValue(node.AssociatedSpellId, out agg))
                    {
                        agg = new SpellUpgradeBonus();
                        spellTotals[node.AssociatedSpellId] = agg;
                    }
                    agg.DamageBonusPercent += node.SpellDamageBonusPerRank * kv.Value;
                    agg.CooldownReductionPercent += node.SpellCooldownReductionPerRank * kv.Value;
                    agg.ExtraApplyStacks += node.SpellExtraStacksPerRank * kv.Value;
                }
            }

            if (_caster != null)
            {
                _caster.ClearSpellUpgrades();
                foreach (KeyValuePair<string, SpellUpgradeBonus> kv in spellTotals)
                {
                    _caster.SetSpellUpgradeBonus(kv.Key, kv.Value.DamageBonusPercent, kv.Value.CooldownReductionPercent, kv.Value.ExtraApplyStacks);
                }
            }
        }
    }
}
