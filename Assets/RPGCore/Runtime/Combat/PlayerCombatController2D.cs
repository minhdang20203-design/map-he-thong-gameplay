using System;
using System.Collections.Generic;
using UnityEngine;

namespace RPGCore
{
    /// <summary>
    /// Action-RPG 2D Player controller featuring:
    /// - 8-directional movement & facing (Unity 2022.3 LTS + Unity 6 compatible)
    /// - 3-hit melee combo (Attack1/Attack2/Attack3) & Ranged attack stance
    /// - Input Buffering for responsive attack/spell chaining
    /// - Parry & Perfect Parry (stamina refund, reflect stun, counter-attack window, guard break)
    /// - Weapon Swap (Melee <-> Ranged) granting VersatileWarrior stack buff
    /// </summary>
    [RequireComponent(typeof(CombatUnit2D))]
    public class PlayerCombatController2D : MonoBehaviour
    {
        [Header("Melee Combo & Ranged Parameters")]
        public float MeleeRange = 2.1f;
        public float RangedRange = 6.5f;
        public float BaseMeleeDamage = 18f;
        public float BaseRangedDamage = 14f;
        public float AttackStaminaCost = 10f;
        public float BaseAttackDuration = 0.34f;
        public float ComboResetWindow = 0.85f;
        public float InputBufferWindow = 0.22f;

        [Header("Parry & Perfect Parry Parameters")]
        public float PerfectParryWindow = 0.22f;
        public float ParryRaiseStaminaCost = 8f;
        public float BlockStaminaPerDamage = 0.65f;
        public float PerfectParryReflectStun = 45f;
        public float GuardBreakStunDuration = 1.8f;
        public float CounterAttackWindow = 1.6f;
        public float CounterAttackDamageMultiplier = 1.75f;

        [Header("Weapon Swap Parameters")]
        public float WeaponSwapCooldown = 3.0f;
        public StackEffectDefinitionSO VersatileWarriorEffect;

        [Header("Optional Animator Bridge")]
        public Animator CharacterAnimator;
        public bool EnableKeyboardControls = true;

        public FacingDirection8 Facing { get; private set; }
        public Vector2 FacingVector { get; private set; }
        public PlayerAnimState CurrentAnimState { get; private set; }
        public WeaponStance CurrentStance { get; private set; }
        public int CurrentComboStep { get; private set; }
        public bool IsBlocking { get; private set; }
        public bool IsInPerfectParryWindow
        {
            get { return IsBlocking && (Time.time - _blockStartTime) <= PerfectParryWindow; }
        }
        public bool HasCounterReady
        {
            get { return _counterWindowRemaining > 0f; }
        }
        public float WeaponSwapCooldownRemaining
        {
            get { return _weaponSwapCdRemaining; }
        }

        private CombatUnit2D _unit;
        private CharacterStats _stats;
        private Rigidbody2D _rb;
        private SpellCaster _caster;

        private float _actionLockTimer;
        private float _comboResetTimer;
        private float _blockStartTime;
        private float _lastBlockRaiseStaminaSpent;
        private float _counterWindowRemaining;
        private float _weaponSwapCdRemaining;

        private BufferedActionType _bufferedAction = BufferedActionType.None;
        private string _bufferedSpellId;
        private CombatUnit2D _bufferedSpellTarget;
        private float _bufferExpireTime;

        public event Action<PlayerAnimState, FacingDirection8> OnAnimationStateChanged;
        public event Action<CombatUnit2D> OnPerfectParry;
        public event Action<WeaponStance> OnWeaponSwapped;
        public event Action<string> OnCombatLog;

        private void Awake()
        {
            _unit = GetComponent<CombatUnit2D>();
            _stats = GetComponent<CharacterStats>();
            _rb = GetComponent<Rigidbody2D>();
            _caster = GetComponent<SpellCaster>();

            Facing = FacingDirection8.South;
            FacingVector = Vector2.down;
            CurrentStance = WeaponStance.Melee;
            CurrentAnimState = PlayerAnimState.Idle;

            if (_unit != null)
            {
                _unit.BlockHandler = HandleIncomingBlock;
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (_unit == null || _unit.IsDead)
            {
                SetAnimState(PlayerAnimState.Die);
                SetVelocity(Vector2.zero);
                return;
            }

            if (_actionLockTimer > 0f)
            {
                _actionLockTimer = Mathf.Max(0f, _actionLockTimer - dt);
            }
            if (_comboResetTimer > 0f)
            {
                _comboResetTimer = Mathf.Max(0f, _comboResetTimer - dt);
                if (_comboResetTimer <= 0f)
                {
                    CurrentComboStep = 0;
                }
            }
            if (_counterWindowRemaining > 0f)
            {
                _counterWindowRemaining = Mathf.Max(0f, _counterWindowRemaining - dt);
            }
            if (_weaponSwapCdRemaining > 0f)
            {
                _weaponSwapCdRemaining = Mathf.Max(0f, _weaponSwapCdRemaining - dt);
            }

            if (_unit.IsStunned)
            {
                IsBlocking = false;
                SetAnimState(PlayerAnimState.Stun);
                SetVelocity(Vector2.zero);
                return;
            }

            if (EnableKeyboardControls)
            {
                ReadKeyboardInput();
            }

            // Execute buffered action as soon as action lock finishes
            if (_actionLockTimer <= 0f && _bufferedAction != BufferedActionType.None)
            {
                if (Time.time <= _bufferExpireTime)
                {
                    BufferedActionType act = _bufferedAction;
                    string spId = _bufferedSpellId;
                    CombatUnit2D spTarget = _bufferedSpellTarget;
                    _bufferedAction = BufferedActionType.None;
                    ExecuteBufferedAction(act, spId, spTarget);
                }
                else
                {
                    _bufferedAction = BufferedActionType.None;
                }
            }
        }

        private void ReadKeyboardInput()
        {
            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");
            MoveInput(new Vector2(h, v));

            if (Input.GetKeyDown(KeyCode.J))
            {
                RequestAttack();
            }
            if (Input.GetKeyDown(KeyCode.K))
            {
                StartParryHold();
            }
            if (Input.GetKeyUp(KeyCode.K))
            {
                StopParryHold();
            }
            if (Input.GetKeyDown(KeyCode.Q))
            {
                RequestWeaponSwap();
            }
        }

        public void MoveInput(Vector2 rawInput)
        {
            if (_unit == null || _unit.IsDead || _unit.IsStunned)
            {
                SetVelocity(Vector2.zero);
                return;
            }

            Vector2 dir = rawInput.sqrMagnitude > 1f ? rawInput.normalized : rawInput;
            if (dir.sqrMagnitude > 0.01f)
            {
                FacingVector = dir.normalized;
                Facing = RPGEnumHelpers.VectorToDirection8(FacingVector.x, FacingVector.y);
            }

            if (_actionLockTimer > 0f || IsBlocking)
            {
                SetVelocity(Vector2.zero);
                return;
            }

            float speed = _stats != null ? _stats.GetStat(StatType.MoveSpeed) : 5f;
            SetVelocity(dir * speed);

            if (dir.sqrMagnitude > 0.01f)
            {
                SetAnimState(PlayerAnimState.RunLoop);
            }
            else
            {
                SetAnimState(PlayerAnimState.Idle);
            }
        }

        public void RequestAttack()
        {
            if (_unit == null || _unit.IsDead || _unit.IsStunned)
            {
                return;
            }

            if (_actionLockTimer > 0f)
            {
                QueueBuffer(BufferedActionType.Attack, null, null);
                return;
            }

            PerformAttack();
        }

        public void RequestCastSpell(string spellId, CombatUnit2D target)
        {
            if (_unit == null || _unit.IsDead || _unit.IsStunned)
            {
                return;
            }
            if (_actionLockTimer > 0f)
            {
                QueueBuffer(BufferedActionType.Spell, spellId, target);
                return;
            }

            if (_caster != null)
            {
                string reason;
                if (_caster.TryCast(spellId, target, out reason))
                {
                    SetAnimState(PlayerAnimState.Cast);
                    _actionLockTimer = 0.25f;
                }
                else
                {
                    Log(string.Format("Spell failed: {0}", reason));
                }
            }
        }

        public void StartParryHold()
        {
            if (_unit == null || _unit.IsDead || _unit.IsStunned || IsBlocking)
            {
                return;
            }
            if (_actionLockTimer > 0f)
            {
                QueueBuffer(BufferedActionType.Parry, null, null);
                return;
            }

            if (!_unit.SpendStamina(ParryRaiseStaminaCost))
            {
                Log("Not enough Stamina to raise Parry!");
                return;
            }

            IsBlocking = true;
            _blockStartTime = Time.time;
            _lastBlockRaiseStaminaSpent = ParryRaiseStaminaCost;
            SetVelocity(Vector2.zero);
            SetAnimState(PlayerAnimState.ParryHold);
            Log("Parry raised (Perfect Parry window active!)");
        }

        public void StopParryHold()
        {
            if (!IsBlocking)
            {
                return;
            }
            IsBlocking = false;
            if (_actionLockTimer <= 0f)
            {
                SetAnimState(PlayerAnimState.Idle);
            }
        }

        public void RequestWeaponSwap()
        {
            if (_unit == null || _unit.IsDead || _unit.IsStunned)
            {
                return;
            }
            if (_weaponSwapCdRemaining > 0f)
            {
                Log(string.Format("Weapon Swap on cooldown ({0:0.0}s).", _weaponSwapCdRemaining));
                return;
            }
            if (_actionLockTimer > 0f)
            {
                QueueBuffer(BufferedActionType.WeaponSwap, null, null);
                return;
            }

            IsBlocking = false;
            CurrentStance = CurrentStance == WeaponStance.Melee ? WeaponStance.Ranged : WeaponStance.Melee;
            CurrentComboStep = 0;
            _weaponSwapCdRemaining = WeaponSwapCooldown;
            _actionLockTimer = 0.25f;
            SetAnimState(PlayerAnimState.WeaponSwap);

            // Grant VersatileWarrior stack buff on stance swap
            if (VersatileWarriorEffect != null && _unit.Statuses != null)
            {
                _unit.Statuses.ApplyStacks(VersatileWarriorEffect, 1, _unit);
            }

            if (OnWeaponSwapped != null)
            {
                OnWeaponSwapped(CurrentStance);
            }
            Log(string.Format("Swapped stance -> {0} (+VersatileWarrior!)", CurrentStance));
        }

        private void PerformAttack()
        {
            IsBlocking = false;
            if (!_unit.SpendStamina(AttackStaminaCost))
            {
                Log("Not enough Stamina to attack!");
                return;
            }

            float atkSpeed = _stats != null ? Mathf.Max(0.4f, _stats.GetStat(StatType.AttackSpeed)) : 1f;
            _actionLockTimer = BaseAttackDuration / atkSpeed;

            bool isCounter = _counterWindowRemaining > 0f;
            float dmgMult = 1f;
            float extraCrit = 0f;
            float stunBuild = 12f;
            DamageType dmgType = DamageType.Strike;
            float range = MeleeRange;
            float baseDmg = BaseMeleeDamage;

            if (isCounter)
            {
                _counterWindowRemaining = 0f;
                dmgMult = CounterAttackDamageMultiplier;
                extraCrit = 0.35f;
                stunBuild = 30f;
                SetAnimState(PlayerAnimState.ParryCounter);
                Log("COUNTER-ATTACK unleashed!");
            }
            else if (CurrentStance == WeaponStance.Ranged)
            {
                dmgType = DamageType.Thrust;
                range = RangedRange;
                baseDmg = BaseRangedDamage;
                SetAnimState(PlayerAnimState.RangedAttack);
            }
            else
            {
                CurrentComboStep = (CurrentComboStep % 3) + 1;
                _comboResetTimer = ComboResetWindow;

                if (CurrentComboStep == 1)
                {
                    SetAnimState(PlayerAnimState.Attack1);
                    dmgType = DamageType.Strike;
                    dmgMult = 1.0f;
                }
                else if (CurrentComboStep == 2)
                {
                    SetAnimState(PlayerAnimState.Attack2);
                    dmgType = DamageType.Thrust;
                    dmgMult = 1.15f;
                }
                else
                {
                    SetAnimState(PlayerAnimState.Attack3);
                    dmgType = DamageType.Blunt;
                    dmgMult = 1.45f;
                    stunBuild = 28f;
                }
            }

            List<CombatUnit2D> targets = FindEnemiesInRange(range);
            if (targets.Count == 0)
            {
                Log(string.Format("{0} ({1}) missed (no enemy in {2:0.0}m).", CurrentAnimState, dmgType, range));
                return;
            }

            for (int i = 0; i < targets.Count; i++)
            {
                DamageResult res = targets[i].ReceiveAttack(_unit, baseDmg, dmgType, stunBuild, dmgMult, extraCrit);
                Log(string.Format("{0} hit {1} for {2:0.0} {3}{4}",
                    CurrentAnimState,
                    targets[i].UnitName,
                    res.FinalAmount,
                    dmgType,
                    res.WasCrit ? " [CRIT!]" : string.Empty));
            }
        }

        private BlockOutcome HandleIncomingBlock(CombatUnit2D attacker, ref float damageAmount, ref float stunBuildUp)
        {
            if (!IsBlocking)
            {
                return BlockOutcome.None;
            }

            // 1. Perfect Parry window check
            if (IsInPerfectParryWindow)
            {
                damageAmount = 0f;
                stunBuildUp = 0f;
                _unit.RefundStamina(_lastBlockRaiseStaminaSpent);
                _lastBlockRaiseStaminaSpent = 0f;
                _counterWindowRemaining = CounterAttackWindow;
                IsBlocking = false;

                if (attacker != null && !attacker.IsDead)
                {
                    attacker.AddStunBuildUp(PerfectParryReflectStun);
                }

                if (OnPerfectParry != null)
                {
                    OnPerfectParry(attacker);
                }
                Log("PERFECT PARRY! Stamina refunded, attacker staggered, Counter-Attack ready!");
                return BlockOutcome.PerfectParry;
            }

            // 2. Standard Block check
            float efficiency = _stats != null ? _stats.GetStat(StatType.GuardEfficiency) : 0.65f;
            float stamNeeded = damageAmount * BlockStaminaPerDamage;
            if (_unit.CurrentStamina < stamNeeded)
            {
                // Guard Break!
                _unit.DrainStaminaToZero();
                IsBlocking = false;
                _unit.TriggerImmediateStun(GuardBreakStunDuration);
                Log("GUARD BREAK! Out of Stamina -> Stunned!");
                return BlockOutcome.GuardBroken;
            }

            _unit.SpendStamina(stamNeeded);
            damageAmount *= (1f - efficiency);
            stunBuildUp *= 0.35f;
            Log(string.Format("Blocked! Reduced damage by {0:0}% (spent {1:0.0} Stamina).", efficiency * 100f, stamNeeded));
            return BlockOutcome.Blocked;
        }

        private void QueueBuffer(BufferedActionType type, string spellId, CombatUnit2D target)
        {
            _bufferedAction = type;
            _bufferedSpellId = spellId;
            _bufferedSpellTarget = target;
            _bufferExpireTime = Time.time + InputBufferWindow;
        }

        private void ExecuteBufferedAction(BufferedActionType type, string spellId, CombatUnit2D target)
        {
            if (type == BufferedActionType.Attack)
            {
                PerformAttack();
            }
            else if (type == BufferedActionType.Parry)
            {
                StartParryHold();
            }
            else if (type == BufferedActionType.WeaponSwap)
            {
                RequestWeaponSwap();
            }
            else if (type == BufferedActionType.Spell)
            {
                RequestCastSpell(spellId, target);
            }
        }

        private List<CombatUnit2D> FindEnemiesInRange(float range)
        {
            List<CombatUnit2D> result = new List<CombatUnit2D>();
#if UNITY_6000_0_OR_NEWER
            CombatUnit2D[] all = UnityEngine.Object.FindObjectsByType<CombatUnit2D>(FindObjectsSortMode.None);
#else
            CombatUnit2D[] all = UnityEngine.Object.FindObjectsOfType<CombatUnit2D>();
#endif
            float sqrRange = range * range;
            Vector2 pos = transform.position;
            for (int i = 0; i < all.Length; i++)
            {
                CombatUnit2D other = all[i];
                if (other == null || other == _unit || other.IsDead || other.IsPlayerTeam == _unit.IsPlayerTeam)
                {
                    continue;
                }
                Vector2 delta = (Vector2)other.transform.position - pos;
                if (delta.sqrMagnitude <= sqrRange)
                {
                    result.Add(other);
                }
            }
            return result;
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

        private void SetAnimState(PlayerAnimState next)
        {
            if (CurrentAnimState == next)
            {
                return;
            }
            CurrentAnimState = next;
            if (CharacterAnimator != null && CharacterAnimator.runtimeAnimatorController != null)
            {
                string clipName = string.Format("{0}_{1}", next, RPGEnumHelpers.GetDirectionSuffix(Facing));
                CharacterAnimator.Play(clipName);
            }
            if (OnAnimationStateChanged != null)
            {
                OnAnimationStateChanged(next, Facing);
            }
        }

        private void Log(string msg)
        {
            if (OnCombatLog != null)
            {
                OnCombatLog(msg);
            }
        }
    }
}
