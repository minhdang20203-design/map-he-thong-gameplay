using System;
using System.Collections.Generic;
using UnityEngine;

namespace RPGCore
{
    [Serializable]
    public class EnemyAttackRoutine
    {
        public string RoutineName = "Heavy Swing";
        public int TokenCost = 1;
        public float Weight = 1.0f;
        public float Cooldown = 2.5f;
        public float Range = 2.4f;
        public float WindUpTime = 0.65f;
        public float BaseDamage = 20f;
        public DamageType DamageType = DamageType.Strike;
        public float StunBuildUp = 20f;

        [NonSerialized] public float CooldownRemaining;
    }

    public enum EnemyAIState
    {
        Idle,
        Chase,
        Kite,
        WindUp,
        Recover,
        Stunned,
        Dead
    }

    /// <summary>
    /// Token-coordinated 2D Enemy AI supporting Melee/Ranged roles, weighted attack routines,
    /// telegraphed wind-ups (for Perfect Parry readability), and stun interruption.
    /// </summary>
    [RequireComponent(typeof(CombatUnit2D))]
    public class EnemyCombatAI2D : MonoBehaviour
    {
        public EnemyRole Role = EnemyRole.StandardMelee;
        public CombatUnit2D Target;
        public bool AutoEngage = false;
        public float PreferredRange = 2.0f;
        public float KiteMinRange = 3.5f;
        public List<EnemyAttackRoutine> Routines = new List<EnemyAttackRoutine>();

        public EnemyAIState CurrentState { get; private set; }
        public EnemyAttackRoutine ActiveRoutine { get; private set; }
        public float WindUpRemaining { get; private set; }

        private CombatUnit2D _unit;
        private CharacterStats _stats;
        private Rigidbody2D _rb;
        private float _recoverTimer;

        public event Action<EnemyCombatAI2D, EnemyAttackRoutine> OnTelegraphStarted;
        public event Action<string> OnAILog;

        private void Awake()
        {
            _unit = GetComponent<CombatUnit2D>();
            _stats = GetComponent<CharacterStats>();
            _rb = GetComponent<Rigidbody2D>();

            if (Routines.Count == 0)
            {
                EnemyAttackRoutine basic = new EnemyAttackRoutine();
                basic.RoutineName = "Telegraphed Cleave";
                basic.TokenCost = 1;
                basic.Weight = 1f;
                basic.Cooldown = 2.2f;
                basic.Range = 2.6f;
                basic.WindUpTime = 0.65f;
                basic.BaseDamage = 22f;
                basic.DamageType = DamageType.Strike;
                basic.StunBuildUp = 22f;
                Routines.Add(basic);
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (_unit == null || _unit.IsDead)
            {
                ReleaseHeldTokens();
                CurrentState = EnemyAIState.Dead;
                SetVelocity(Vector2.zero);
                return;
            }

            // Tick routine cooldowns
            for (int i = 0; i < Routines.Count; i++)
            {
                if (Routines[i].CooldownRemaining > 0f)
                {
                    Routines[i].CooldownRemaining = Mathf.Max(0f, Routines[i].CooldownRemaining - dt);
                }
            }

            if (_unit.IsStunned)
            {
                if (ActiveRoutine != null)
                {
                    ActiveRoutine = null;
                    ReleaseHeldTokens();
                }
                CurrentState = EnemyAIState.Stunned;
                SetVelocity(Vector2.zero);
                return;
            }

            if (CurrentState == EnemyAIState.WindUp && ActiveRoutine != null)
            {
                SetVelocity(Vector2.zero);
                WindUpRemaining -= dt;
                if (WindUpRemaining <= 0f)
                {
                    ExecuteActiveRoutine();
                }
                return;
            }

            if (CurrentState == EnemyAIState.Recover)
            {
                SetVelocity(Vector2.zero);
                _recoverTimer -= dt;
                if (_recoverTimer <= 0f)
                {
                    CurrentState = EnemyAIState.Idle;
                }
                return;
            }

            if (!AutoEngage || Target == null || Target.IsDead)
            {
                CurrentState = EnemyAIState.Idle;
                SetVelocity(Vector2.zero);
                return;
            }

            Vector2 toTarget = (Vector2)Target.transform.position - (Vector2)transform.position;
            float dist = toTarget.magnitude;
            float moveSpeed = _stats != null ? _stats.GetStat(StatType.MoveSpeed) * 0.65f : 3f;

            bool isRanged = Role == EnemyRole.StandardRanged || Role == EnemyRole.EliteRanged;
            if (isRanged && dist < KiteMinRange)
            {
                CurrentState = EnemyAIState.Kite;
                SetVelocity(-toTarget.normalized * moveSpeed);
                return;
            }

            if (dist > PreferredRange)
            {
                CurrentState = EnemyAIState.Chase;
                SetVelocity(toTarget.normalized * moveSpeed);
                return;
            }

            SetVelocity(Vector2.zero);
            TryStartWeightedRoutine(dist);
        }

        /// <summary>
        /// Forces an immediate telegraphed attack (ideal for Perfect Parry testing in sandbox).
        /// </summary>
        public bool TriggerTestTelegraphedAttack(CombatUnit2D targetOverride)
        {
            if (_unit == null || _unit.IsDead || _unit.IsStunned || Routines.Count == 0)
            {
                return false;
            }
            if (targetOverride != null)
            {
                Target = targetOverride;
            }
            StartRoutine(Routines[0], false);
            return true;
        }

        private void TryStartWeightedRoutine(float distToTarget)
        {
            List<EnemyAttackRoutine> ready = new List<EnemyAttackRoutine>();
            float totalWeight = 0f;

            for (int i = 0; i < Routines.Count; i++)
            {
                EnemyAttackRoutine r = Routines[i];
                if (r.CooldownRemaining <= 0f && distToTarget <= r.Range)
                {
                    ready.Add(r);
                    totalWeight += Mathf.Max(0.01f, r.Weight);
                }
            }

            if (ready.Count == 0)
            {
                return;
            }

            float pick = UnityEngine.Random.value * totalWeight;
            EnemyAttackRoutine chosen = ready[0];
            float acc = 0f;
            for (int i = 0; i < ready.Count; i++)
            {
                acc += Mathf.Max(0.01f, ready[i].Weight);
                if (pick <= acc)
                {
                    chosen = ready[i];
                    break;
                }
            }

            StartRoutine(chosen, true);
        }

        private void StartRoutine(EnemyAttackRoutine routine, bool requireTokens)
        {
            if (requireTokens && CombatTokenDirector.Instance != null)
            {
                if (!CombatTokenDirector.Instance.TryAcquireTokens(this, routine.TokenCost))
                {
                    return;
                }
            }

            ActiveRoutine = routine;
            WindUpRemaining = routine.WindUpTime;
            CurrentState = EnemyAIState.WindUp;

            if (OnTelegraphStarted != null)
            {
                OnTelegraphStarted(this, routine);
            }
            Log(string.Format("[TELEGRAPH] {0} winding up '{1}' ({2:0.00}s) — press K to Perfect Parry!",
                _unit.UnitName, routine.RoutineName, routine.WindUpTime));
        }

        private void ExecuteActiveRoutine()
        {
            EnemyAttackRoutine r = ActiveRoutine;
            ActiveRoutine = null;
            r.CooldownRemaining = r.Cooldown;
            ReleaseHeldTokens();

            if (Target != null && !Target.IsDead)
            {
                DamageResult res = Target.ReceiveAttack(_unit, r.BaseDamage, r.DamageType, r.StunBuildUp, 1f, 0f);
                Log(string.Format("{0} executed '{1}' -> {2:0.0} {3}.",
                    _unit.UnitName, r.RoutineName, res.FinalAmount, r.DamageType));
            }

            _recoverTimer = 0.45f;
            CurrentState = EnemyAIState.Recover;
        }

        private void ReleaseHeldTokens()
        {
            if (CombatTokenDirector.Instance != null)
            {
                CombatTokenDirector.Instance.ReleaseTokens(this);
            }
        }

        private void SetVelocity(Vector2 vel)
        {
            if (_rb != null)
            {
#if UNITY_6000_0_OR_NEWER
                _rb.linearVelocity = vel;
#else
                _rb.velocity = vel;
#endif
            }
            else if (vel.sqrMagnitude > 0.0001f)
            {
                transform.position += (Vector3)(vel * Time.deltaTime);
            }
        }

        private void Log(string msg)
        {
            if (OnAILog != null)
            {
                OnAILog(msg);
            }
        }
    }
}
