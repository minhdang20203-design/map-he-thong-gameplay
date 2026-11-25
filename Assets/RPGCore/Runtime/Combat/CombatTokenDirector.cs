using System.Collections.Generic;
using UnityEngine;

namespace RPGCore
{
    /// <summary>
    /// Token-based AI Combat Coordinator. Prevents groups of enemies from all attacking
    /// simultaneously by managing a shared token pool that regenerates on a fixed interval.
    /// </summary>
    public class CombatTokenDirector : MonoBehaviour
    {
        public static CombatTokenDirector Instance { get; private set; }

        [Header("Encounter Token Budget")]
        public int MaxTokens = 4;
        public float TokenRegenInterval = 1.25f;

        public int AvailableTokens { get; private set; }
        private float _regenTimer;
        private readonly Dictionary<EnemyCombatAI2D, int> _heldTokens = new Dictionary<EnemyCombatAI2D, int>();

        private void Awake()
        {
            Instance = this;
            AvailableTokens = MaxTokens;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        public void Tick(float deltaTime)
        {
            if (AvailableTokens >= MaxTokens || deltaTime <= 0f)
            {
                return;
            }

            _regenTimer += deltaTime;
            if (_regenTimer >= TokenRegenInterval)
            {
                _regenTimer -= TokenRegenInterval;
                int heldTotal = GetTotalHeldTokens();
                if (AvailableTokens + heldTotal < MaxTokens)
                {
                    AvailableTokens++;
                }
            }
        }

        public bool TryAcquireTokens(EnemyCombatAI2D requester, int cost)
        {
            if (requester == null || cost <= 0)
            {
                return true;
            }
            if (AvailableTokens < cost)
            {
                return false;
            }

            AvailableTokens -= cost;
            int current;
            if (_heldTokens.TryGetValue(requester, out current))
            {
                _heldTokens[requester] = current + cost;
            }
            else
            {
                _heldTokens[requester] = cost;
            }
            return true;
        }

        public void ReleaseTokens(EnemyCombatAI2D requester)
        {
            if (requester == null)
            {
                return;
            }
            int held;
            if (_heldTokens.TryGetValue(requester, out held))
            {
                _heldTokens.Remove(requester);
                AvailableTokens = Mathf.Min(MaxTokens, AvailableTokens + held);
            }
        }

        public int GetTotalHeldTokens()
        {
            int sum = 0;
            foreach (KeyValuePair<EnemyCombatAI2D, int> kv in _heldTokens)
            {
                sum += kv.Value;
            }
            return sum;
        }
    }
}
