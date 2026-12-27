using System;
using UnityEngine;
using SevenEmbers.Core;

namespace SevenEmbers.Unity
{
    [RequireComponent(typeof(AnimationEventBridge))]
    [RequireComponent(typeof(BossPhaseController))]
    public class EnemyBrain : MonoBehaviour
    {
        public int EnemyId { get; private set; }
        public EnemyProfile Profile { get; private set; }
        public BossPhaseController PhaseController { get; private set; }
        public AnimationEventBridge EventBridge { get; private set; }
        public TelegraphVisualController TelegraphVisuals;
        public Animator animator;

        public bool IsDead => PhaseController != null && PhaseController.PhaseState != null && PhaseController.PhaseState.IsDefeated;
        public bool IsStaggered => PhaseController != null && PhaseController.PhaseState != null && PhaseController.PhaseState.IsStaggered;

        public event Action<EnemyBrain, AttackMoveData> OnAttackImpactReady;

        private CombatDirector _director;
        private Vector3 _slotPos;
        private ComboChain _activeChain;
        private int _chainStepIndex;
        private AttackMoveData _activeMove;
        private float _idleTimer = 1.0f;
        private float _scheduledDelay;
        private float _moveElapsed;
        private bool _inWindup;
        private bool _hasToken;

        public void Initialize(int enemyId, EnemyProfile profile, CombatDirector director, Vector3 slotPos, bool isPrimary)
        {
            EnemyId = enemyId;
            Profile = profile;
            _director = director;
            _slotPos = slotPos;
            transform.position = slotPos;

            PhaseController = GetComponent<BossPhaseController>();
            EventBridge = GetComponent<AnimationEventBridge>();
            if (TelegraphVisuals == null) TelegraphVisuals = GetComponentInChildren<TelegraphVisualController>();

            PhaseController.Initialize(profile);
            EventBridge.TelegraphStarted += HandleTelegraphStarted;
            EventBridge.AttackImpacted += HandleAttackImpacted;

            _director.RegisterEnemy(enemyId, isPrimary);
            _idleTimer = isPrimary ? 0.9f : 1.75f;
        }

        private void OnDestroy()
        {
            if (EventBridge != null)
            {
                EventBridge.TelegraphStarted -= HandleTelegraphStarted;
                EventBridge.AttackImpacted -= HandleAttackImpacted;
            }
            _director?.UnregisterEnemy(EnemyId);
        }

        private void Update()
        {
            if (IsDead || PhaseController?.PhaseState == null) return;
            float dt = Time.deltaTime;
            PhaseController.PhaseState.Tick(dt);

            if (IsStaggered)
            {
                CancelActiveAttack();
                MoveTowardSlot(_slotPos, dt);
                return;
            }

            if (_scheduledDelay > 0f)
            {
                _scheduledDelay -= dt;
                if (_scheduledDelay <= 0f) BeginCurrentStepWindup();
                return;
            }

            if (_inWindup && _activeMove != null)
            {
                _moveElapsed += dt;
                float norm = Mathf.Clamp01(_moveElapsed / Mathf.Max(0.1f, _activeMove.windupDuration));
                EventBridge.TickNormalizedFallback(norm, _activeMove);

                Vector3 lungePos = _slotPos + new Vector3(-1.35f * norm * norm, 0f, 0.25f * norm);
                MoveTowardSlot(lungePos, dt * 1.4f);

                if (_moveElapsed >= _activeMove.windupDuration + _activeMove.recoveryDuration)
                {
                    AdvanceChainOrRecover();
                }
                return;
            }

            MoveTowardSlot(_slotPos, dt);
            _idleTimer -= dt;
            if (_idleTimer <= 0f)
            {
                TryStartComboChain();
            }
        }

        public void ReceivePlayerStrike(float hpDamage, float postureDamage)
        {
            if (IsDead) return;
            PhaseController.PhaseState.ApplyDamage(hpDamage, postureDamage);
            if (IsDead)
            {
                CancelActiveAttack();
                _director?.UnregisterEnemy(EnemyId);
                animator?.SetTrigger("Die");
            }
            else if (IsStaggered)
            {
                CancelActiveAttack();
                animator?.SetTrigger("Stagger");
                ProceduralSfxGenerator.PlayStaggerChime();
            }
        }

        public bool ReceiveDeathblow()
        {
            if (IsDead || !IsStaggered) return false;
            CancelActiveAttack();
            bool ok = PhaseController.PhaseState.ExecuteDeathblow();
            if (ok)
            {
                ProceduralSfxGenerator.PlayDeathblow();
                if (IsDead)
                {
                    _director?.UnregisterEnemy(EnemyId);
                    animator?.SetTrigger("Die");
                }
                else
                {
                    _idleTimer = 1.25f;
                    animator?.SetTrigger("PhaseShift");
                }
            }
            return ok;
        }

        private void TryStartComboChain()
        {
            if (Profile == null || Profile.phases == null || Profile.phases.Length == 0) return;
            int idx = Mathf.Clamp(PhaseController.PhaseState.CurrentPhaseIndex, 0, Profile.phases.Length - 1);
            var phase = Profile.phases[idx];
            if (phase.comboChains == null || phase.comboChains.Length == 0) return;

            var chosen = phase.comboChains[UnityEngine.Random.Range(0, phase.comboChains.Length)];
            if (chosen == null || chosen.steps == null || chosen.steps.Length == 0 || chosen.steps[0] == null) return;

            if (_director.TryClaimAttackToken(EnemyId, Time.time, chosen.steps[0].windupDuration, out float delay))
            {
                _hasToken = true;
                _activeChain = chosen;
                _chainStepIndex = 0;
                _activeMove = chosen.steps[0];
                if (delay > 0.01f)
                {
                    _scheduledDelay = delay;
                }
                else
                {
                    BeginCurrentStepWindup();
                }
            }
            else
            {
                _idleTimer = 0.45f;
            }
        }

        private void BeginCurrentStepWindup()
        {
            if (_activeMove == null) return;
            _inWindup = true;
            _moveElapsed = 0f;
            EventBridge.BeginMoveTracking();
            animator?.SetTrigger(_activeMove.animationTrigger);
        }

        private void HandleTelegraphStarted()
        {
            if (_activeMove != null)
                TelegraphVisuals?.ShowForAttack(_activeMove.attackCategory);
        }

        private void HandleAttackImpacted()
        {
            TelegraphVisuals?.HideAll();
            if (_activeMove != null && !IsDead && !IsStaggered)
            {
                OnAttackImpactReady?.Invoke(this, _activeMove);
            }
        }

        private void AdvanceChainOrRecover()
        {
            _inWindup = false;
            TelegraphVisuals?.HideAll();
            _chainStepIndex++;
            if (_activeChain != null && _activeChain.steps != null && _chainStepIndex < _activeChain.steps.Length)
            {
                _activeMove = _activeChain.steps[_chainStepIndex];
                BeginCurrentStepWindup();
            }
            else
            {
                float rec = _activeChain != null ? _activeChain.recoverAfterChain : 1.0f;
                int pIdx = Mathf.Clamp(PhaseController.PhaseState.CurrentPhaseIndex, 0, Profile.phases.Length - 1);
                float aggr = Mathf.Max(0.5f, Profile.phases[pIdx].aggressionRate);
                _idleTimer = rec / aggr;
                _activeMove = null;
                _activeChain = null;
                if (_hasToken)
                {
                    _director?.ReleaseAttackToken(EnemyId);
                    _hasToken = false;
                }
            }
        }

        private void CancelActiveAttack()
        {
            _inWindup = false;
            _scheduledDelay = 0f;
            _activeMove = null;
            _activeChain = null;
            TelegraphVisuals?.HideAll();
            if (_hasToken)
            {
                _director?.ReleaseAttackToken(EnemyId);
                _hasToken = false;
            }
        }

        private void MoveTowardSlot(Vector3 target, float dt)
        {
            transform.position = Vector3.Lerp(transform.position, target, Mathf.Clamp01(dt * 10f));
        }
    }
}
