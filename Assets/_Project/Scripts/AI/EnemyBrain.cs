using System;
using UnityEngine;
using SevenEmbers.Core;

namespace SevenEmbers.Unity
{
    public enum EnemyStrikeResult
    {
        Ignored,
        CleanHit,
        BlockedByEnemy,
        CounterTriggered
    }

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
        public ProceduralCombatAnimator proceduralAnimator;

        public bool IsDead => PhaseController != null && PhaseController.PhaseState != null && PhaseController.PhaseState.IsDefeated;
        public bool IsStaggered => PhaseController != null && PhaseController.PhaseState != null && PhaseController.PhaseState.IsStaggered;
        public bool IsVulnerableToFullDamage => IsStaggered || _recoveryPunishTimer > 0f;

        public event Action<EnemyBrain, AttackMoveData> OnAttackImpactReady;
        public event Action<EnemyBrain, AttackCategory> OnPerilousTelegraphShown;

        private CombatDirector _director;
        private Vector3 _slotPos;
        private ComboChain _activeChain;
        private int _chainStepIndex;
        private AttackMoveData _activeMove;
        private float _idleTimer = 1.0f;
        private float _scheduledDelay;
        private float _moveElapsed;
        private float _recoveryPunishTimer;
        private int _spamHitsBlocked;
        private bool _inWindup;
        private bool _hasToken;
        private bool _wasStaggeredLastFrame;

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
            if (proceduralAnimator == null) proceduralAnimator = GetComponent<ProceduralCombatAnimator>();

            PhaseController.Initialize(profile);
            EventBridge.TelegraphStarted += HandleTelegraphStarted;
            EventBridge.AttackImpacted += HandleAttackImpacted;

            _director.RegisterEnemy(enemyId, isPrimary);
            _idleTimer = isPrimary ? 0.85f : 1.75f;
            _spamHitsBlocked = 0;
            _recoveryPunishTimer = 0f;
            proceduralAnimator?.SetIdle();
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

            if (_recoveryPunishTimer > 0f) _recoveryPunishTimer -= dt;

            if (IsStaggered)
            {
                CancelActiveAttack();
                if (!_wasStaggeredLastFrame)
                {
                    proceduralAnimator?.SetStaggered();
                    _wasStaggeredLastFrame = true;
                }
                MoveTowardSlot(_slotPos, dt);
                return;
            }
            else if (_wasStaggeredLastFrame)
            {
                _wasStaggeredLastFrame = false;
                proceduralAnimator?.SetIdle();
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
                float windupDur = Mathf.Max(0.12f, _activeMove.windupDuration);
                float norm = Mathf.Clamp01(_moveElapsed / windupDur);
                EventBridge.TickNormalizedFallback(norm, _activeMove);

                // Drive live procedural windup posture BEFORE impact
                if (_moveElapsed < windupDur)
                {
                    proceduralAnimator?.SetWindup(_activeMove.attackCategory, norm);
                }

                // Step forward noticeably on strike release so distance/impact feels weighty
                float lungeFactor = _moveElapsed < windupDur ? (norm * norm * 0.45f) : 1.0f;
                Vector3 lungePos = _slotPos + new Vector3(-1.55f * lungeFactor, 0f, 0.15f * lungeFactor);
                MoveTowardSlot(lungePos, dt * 1.6f);

                if (_moveElapsed >= windupDur + _activeMove.recoveryDuration)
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

        /// <summary>
        /// Called when the player perfectly deflects or dodges this enemy's strike.
        /// Deals full posture damage and opens a brief counter-slash vulnerability window.
        /// </summary>
        public void ApplyDeflectPostureDamage(float postureDamage)
        {
            if (IsDead) return;
            _spamHitsBlocked = 0;
            _recoveryPunishTimer = 1.25f;
            PhaseController.PhaseState.ApplyDamage(0f, postureDamage);
            HandlePostDamageState();
        }

        /// <summary>
        /// Enforces Sekiro combat discipline: attacking during an enemy's neutral guard
        /// gets parried/blocked (minimal damage) and after 2 spammed hits triggers an
        /// immediate counter-slash! Full damage lands during punish windows, stagger, or Sin Art.
        /// </summary>
        public EnemyStrikeResult ReceivePlayerStrike(float hpDamage, float postureDamage, bool isPunishWindow = false, bool isSinArt = false)
        {
            if (IsDead) return EnemyStrikeResult.Ignored;

            bool canDealFull = isSinArt || isPunishWindow || IsVulnerableToFullDamage;
            if (!canDealFull)
            {
                // Enemy guards the reckless spam slash!
                PhaseController.PhaseState.ApplyDamage(hpDamage * 0.15f, Mathf.Min(3f, postureDamage * 0.25f));
                _spamHitsBlocked++;
                ProceduralSfxGenerator.PlayBlockThud();
                proceduralAnimator?.TriggerEnemyGuard(0.22f);

                if (HandlePostDamageState()) return EnemyStrikeResult.BlockedByEnemy;

                if (_spamHitsBlocked >= 2 && !_inWindup)
                {
                    _spamHitsBlocked = 0;
                    ForceCounterAttack();
                    return EnemyStrikeResult.CounterTriggered;
                }
                return EnemyStrikeResult.BlockedByEnemy;
            }

            // Full clean hit during earned punish window / stagger / Sin Art
            _spamHitsBlocked = 0;
            PhaseController.PhaseState.ApplyDamage(hpDamage, postureDamage);
            if (!IsStaggered && !IsDead)
            {
                proceduralAnimator?.TriggerHurt(0.22f);
            }
            HandlePostDamageState();
            return EnemyStrikeResult.CleanHit;
        }

        public bool ReceiveDeathblow()
        {
            if (IsDead || !IsStaggered) return false;
            CancelActiveAttack();
            _spamHitsBlocked = 0;
            _wasStaggeredLastFrame = false;
            bool ok = PhaseController.PhaseState.ExecuteDeathblow();
            if (ok)
            {
                ProceduralSfxGenerator.PlayDeathblow();
                if (IsDead)
                {
                    _director?.UnregisterEnemy(EnemyId);
                    animator?.SetTrigger("Die");
                    proceduralAnimator?.TriggerDeath();
                }
                else
                {
                    _idleTimer = 1.25f;
                    animator?.SetTrigger("PhaseShift");
                    proceduralAnimator?.SetIdle();
                }
            }
            return ok;
        }

        private bool HandlePostDamageState()
        {
            if (IsDead)
            {
                CancelActiveAttack();
                _director?.UnregisterEnemy(EnemyId);
                animator?.SetTrigger("Die");
                proceduralAnimator?.TriggerDeath();
                return true;
            }
            if (IsStaggered)
            {
                CancelActiveAttack();
                animator?.SetTrigger("Stagger");
                proceduralAnimator?.SetStaggered();
                _wasStaggeredLastFrame = true;
                ProceduralSfxGenerator.PlayStaggerChime();
                return true;
            }
            return false;
        }

        private void ForceCounterAttack()
        {
            if (IsDead || IsStaggered || Profile == null || Profile.phases == null || Profile.phases.Length == 0) return;
            int idx = Mathf.Clamp(PhaseController.PhaseState.CurrentPhaseIndex, 0, Profile.phases.Length - 1);
            var phase = Profile.phases[idx];
            if (phase.comboChains == null || phase.comboChains.Length == 0) return;

            var chosen = phase.comboChains[0];
            if (chosen == null || chosen.steps == null || chosen.steps.Length == 0 || chosen.steps[0] == null) return;

            _activeChain = chosen;
            _chainStepIndex = 0;
            _activeMove = chosen.steps[0];
            _scheduledDelay = 0f;
            BeginCurrentStepWindup();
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
            proceduralAnimator?.SetWindup(_activeMove.attackCategory, 0.05f);
        }

        private void HandleTelegraphStarted()
        {
            if (_activeMove == null) return;
            TelegraphVisuals?.ShowForAttack(_activeMove.attackCategory);
            if (_activeMove.attackCategory != AttackCategory.Normal)
            {
                OnPerilousTelegraphShown?.Invoke(this, _activeMove.attackCategory);
            }
        }

        private void HandleAttackImpacted()
        {
            TelegraphVisuals?.HideAll();
            if (_activeMove != null && !IsDead && !IsStaggered)
            {
                proceduralAnimator?.TriggerStrike(_activeMove.attackCategory, Mathf.Max(0.24f, _activeMove.recoveryDuration));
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
                // Brief recovery opening after enemy finishes a combo chain so skilled players can punish
                _recoveryPunishTimer = 0.65f;
                float rec = _activeChain != null ? _activeChain.recoverAfterChain : 1.0f;
                int pIdx = Mathf.Clamp(PhaseController.PhaseState.CurrentPhaseIndex, 0, Profile.phases.Length - 1);
                float aggr = Mathf.Max(0.5f, Profile.phases[pIdx].aggressionRate);
                _idleTimer = rec / aggr;
                _activeMove = null;
                _activeChain = null;
                proceduralAnimator?.SetIdle();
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
            transform.position = Vector3.Lerp(transform.position, target, Mathf.Clamp01(dt * 11f));
        }
    }
}
