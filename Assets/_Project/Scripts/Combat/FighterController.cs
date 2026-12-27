using System;
using UnityEngine;
using SevenEmbers.Core;

namespace SevenEmbers.Unity
{
    public enum PlayerActionState
    {
        Idle,
        DeflectStartup,
        Blocking,
        Attacking,
        Dodging,
        ChannelingFlask,
        SinArtActive,
        GuardBroken,
        Hurt,
        Dead
    }

    public class FighterController : MonoBehaviour
    {
        [Header("Dövüş Ayarları")]
        public float baseMaxHp = 100f;
        public float baseMaxPosture = 100f;
        public float perfectDeflectWindowSec = 0.18f;
        public float dodgeDurationSec = 0.36f;
        public float dodgeIframeSec = 0.28f;
        public float attackDurationSec = 0.38f;
        public float baseAttackDamage = 18f;
        public float baseAttackPostureDamage = 12f;
        public float guardBreakStunSec = 0.85f;

        [Header("Görsel ve Referanslar")]
        public Transform modelRoot;
        public Animator animator;
        public ProceduralCombatAnimator proceduralAnimator;

        public PlayerActionState ActionState { get; private set; } = PlayerActionState.Idle;
        public float CurrentHp { get; private set; }
        public float MaxHp { get; private set; }
        public PostureSystem Posture { get; private set; }
        public SinArtGauge SinArtGauge { get; private set; }
        public HealingFlask Flask { get; private set; }
        public DodgeDirection ActiveDodgeDir { get; private set; } = DodgeDirection.None;
        public bool HasPostDodgeCounterBuff { get; private set; }
        public bool HasCounterPunishWindow => HasPostDodgeCounterBuff || _postDeflectPunishTimer > 0f;

        public event Action<CombatResolution> OnDefenseResolved;
        public event Action<float, float, bool, bool> OnPlayerAttackStrike; // hpDmg, postureDmg, isPunishWindow, isSinArt
        public event Action OnPlayerDeathblowRequested;
        public event Action OnPlayerDied;

        private CombatModifierPipeline _modifiers;
        private Vector3 _homePos;
        private float _stateTimer;
        private float _deflectStartTime = -99f;
        private float _dodgeIframeTimer;
        private float _counterBuffTimer;
        private float _postDeflectPunishTimer;
        private bool _holdingBlock;

        public void Initialize(RunState runState, PersistentSaveData save, Vector3 homePos)
        {
            _homePos = homePos;
            transform.position = homePos;
            _modifiers = runState.BuildModifierPipeline(save);
            if (proceduralAnimator == null) proceduralAnimator = GetComponent<ProceduralCombatAnimator>();

            MaxHp = runState.PlayerMaxHp;
            CurrentHp = runState.PlayerHp;

            float scaledPosture = baseMaxPosture * _modifiers.GetMaxPlayerPostureMultiplier();
            Posture = new PostureSystem(scaledPosture, 12f);

            bool sinArtUnlocked = save != null && save.HasAnySinArt;
            SinArtGauge = new SinArtGauge(sinArtUnlocked);

            Flask = runState.Flask;
            Flask.ApplyMaxChargeBonus(_modifiers.GetMaxFlaskBonus());

            ActionState = PlayerActionState.Idle;
            _stateTimer = 0f;
            _holdingBlock = false;
            _postDeflectPunishTimer = 0f;
            proceduralAnimator?.SetIdle();
        }

        private void Update()
        {
            if (ActionState == PlayerActionState.Dead) return;
            float dt = Time.deltaTime;

            SinArtGauge?.TickPassive(dt);

            if (_dodgeIframeTimer > 0f) _dodgeIframeTimer -= dt;
            if (_postDeflectPunishTimer > 0f) _postDeflectPunishTimer -= dt;
            if (_counterBuffTimer > 0f)
            {
                _counterBuffTimer -= dt;
                if (_counterBuffTimer <= 0f) HasPostDodgeCounterBuff = false;
            }

            if (ActionState == PlayerActionState.ChannelingFlask && Flask != null)
            {
                if (Flask.Tick(dt, _modifiers != null ? _modifiers.GetFlaskHealMultiplier() : 1f, out float healed))
                {
                    CurrentHp = Mathf.Min(MaxHp, CurrentHp + healed);
                    ActionState = PlayerActionState.Idle;
                    proceduralAnimator?.SetIdle();
                    ProceduralSfxGenerator.PlayFlaskHeal();
                }
            }

            if (_stateTimer > 0f)
            {
                _stateTimer -= dt;
                if (_stateTimer <= 0f)
                {
                    if (ActionState == PlayerActionState.GuardBroken)
                        Posture.RecoverFromBreak(0.25f);
                    if (ActionState == PlayerActionState.DeflectStartup && _holdingBlock)
                    {
                        ActionState = PlayerActionState.Blocking;
                        proceduralAnimator?.SetDeflectOrBlock(false);
                    }
                    else if (ActionState != PlayerActionState.ChannelingFlask)
                    {
                        ActionState = _holdingBlock ? PlayerActionState.Blocking : PlayerActionState.Idle;
                        ActiveDodgeDir = DodgeDirection.None;
                        if (ActionState == PlayerActionState.Blocking)
                            proceduralAnimator?.SetDeflectOrBlock(false);
                        else
                            proceduralAnimator?.SetIdle();
                    }
                }
            }

            if (ActionState == PlayerActionState.Idle)
            {
                Posture?.TickDecay(dt, MaxHp > 0f ? CurrentHp / MaxHp : 1f);
            }

            UpdateKinematicSlotVisual(dt);
        }

        public void HandleInputCommand(InputCommand cmd, bool targetIsStaggered, SinPowerData equippedSinPower)
        {
            if (ActionState == PlayerActionState.Dead || ActionState == PlayerActionState.GuardBroken) return;

            switch (cmd.Kind)
            {
                case InputCommandKind.DeflectStart:
                    if (ActionState == PlayerActionState.ChannelingFlask) Flask.Interrupt();
                    if (ActionState == PlayerActionState.SinArtActive) return;
                    _holdingBlock = true;
                    _deflectStartTime = Time.time;
                    ActionState = PlayerActionState.DeflectStartup;
                    _stateTimer = perfectDeflectWindowSec;
                    animator?.SetTrigger("Deflect");
                    proceduralAnimator?.SetDeflectOrBlock(true);
                    break;

                case InputCommandKind.BlockRelease:
                    _holdingBlock = false;
                    if (ActionState == PlayerActionState.Blocking || ActionState == PlayerActionState.DeflectStartup)
                    {
                        ActionState = PlayerActionState.Idle;
                        proceduralAnimator?.SetIdle();
                    }
                    break;

                case InputCommandKind.AttackTap:
                    if (ActionState == PlayerActionState.Attacking || ActionState == PlayerActionState.SinArtActive || ActionState == PlayerActionState.Hurt) return;
                    if (ActionState == PlayerActionState.ChannelingFlask) Flask.Interrupt();
                    _holdingBlock = false;
                    if (targetIsStaggered)
                    {
                        ActionState = PlayerActionState.Attacking;
                        _stateTimer = 0.48f;
                        animator?.SetTrigger("Deathblow");
                        proceduralAnimator?.TriggerSinArt(0.48f);
                        OnPlayerDeathblowRequested?.Invoke();
                        float deathblowHeal = _modifiers != null ? _modifiers.GetDeathblowHealAmount() : 0f;
                        if (deathblowHeal > 0f) CurrentHp = Mathf.Min(MaxHp, CurrentHp + deathblowHeal);
                        return;
                    }
                    ActionState = PlayerActionState.Attacking;
                    _stateTimer = attackDurationSec;
                    animator?.SetTrigger("Attack");
                    proceduralAnimator?.TriggerStrike(AttackCategory.Normal, attackDurationSec);

                    bool isPunish = HasCounterPunishWindow;
                    float dmgMult = HasPostDodgeCounterBuff && _modifiers != null ? _modifiers.GetPostDodgeAttackMultiplier() : 1f;
                    if (_postDeflectPunishTimer > 0f) dmgMult *= 1.25f;
                    HasPostDodgeCounterBuff = false;
                    _postDeflectPunishTimer = 0f;

                    OnPlayerAttackStrike?.Invoke(baseAttackDamage * dmgMult, baseAttackPostureDamage, isPunish, false);
                    ProceduralSfxGenerator.PlaySlash(false);
                    break;

                case InputCommandKind.SwipeDodge:
                case InputCommandKind.CancelIntoSwipeDodge:
                    if (ActionState == PlayerActionState.SinArtActive) return;
                    if (ActionState == PlayerActionState.ChannelingFlask) Flask.Interrupt();
                    _holdingBlock = false;
                    ActiveDodgeDir = cmd.DodgeDirection;
                    ActionState = PlayerActionState.Dodging;
                    _stateTimer = dodgeDurationSec;
                    _dodgeIframeTimer = dodgeIframeSec;
                    animator?.SetTrigger("Dodge_" + cmd.DodgeDirection);
                    proceduralAnimator?.TriggerDodge(cmd.DodgeDirection, dodgeDurationSec);
                    ProceduralSfxGenerator.PlaySwipe();
                    break;

                case InputCommandKind.SinArtActivate:
                    if (SinArtGauge == null || !SinArtGauge.TryConsume()) return;
                    _holdingBlock = false;
                    ActionState = PlayerActionState.SinArtActive;
                    _stateTimer = 0.55f;
                    animator?.SetTrigger("SinArt");
                    proceduralAnimator?.TriggerSinArt(0.55f);
                    float artDmg = equippedSinPower != null ? equippedSinPower.activeArtDamage : 70f;
                    float artPosture = equippedSinPower != null ? equippedSinPower.activeArtPostureDamage : 45f;
                    OnPlayerAttackStrike?.Invoke(artDmg, artPosture, true, true);
                    ProceduralSfxGenerator.PlaySlash(true);
                    break;

                case InputCommandKind.FlaskUse:
                    if (ActionState != PlayerActionState.Idle && ActionState != PlayerActionState.Blocking) return;
                    if (Flask != null && Flask.StartDrink())
                    {
                        _holdingBlock = false;
                        ActionState = PlayerActionState.ChannelingFlask;
                        animator?.SetTrigger("Flask");
                        proceduralAnimator?.TriggerFlask(0.70f);
                    }
                    break;
            }
        }

        public CombatResolution ReceiveEnemyAttack(AttackSpec attack)
        {
            if (ActionState == PlayerActionState.Dead)
                return new CombatResolution(CombatOutcome.CleanHit, 0f, 0f, 0f, 0f, false, false);

            bool caughtRecklesslyAttacking = ActionState == PlayerActionState.Attacking;

            DefenseAction defense = DefenseAction.None;
            DodgeDirection dodgeDir = DodgeDirection.None;

            if (_dodgeIframeTimer > 0f && ActionState == PlayerActionState.Dodging)
            {
                defense = DefenseAction.Dodge;
                dodgeDir = ActiveDodgeDir;
            }
            else if (Time.time - _deflectStartTime <= perfectDeflectWindowSec &&
                     (ActionState == PlayerActionState.DeflectStartup || ActionState == PlayerActionState.Blocking))
            {
                defense = DefenseAction.PerfectDeflect;
            }
            else if (ActionState == PlayerActionState.Blocking || _holdingBlock)
            {
                defense = DefenseAction.Block;
            }

            CombatResolution res = DeflectResolver.Resolve(attack, defense, dodgeDir, _modifiers);

            if (res.Outcome == CombatOutcome.CleanHit && caughtRecklesslyAttacking)
            {
                // Punish reckless attack-mashing with +35% counter-hit damage!
                res = new CombatResolution(
                    res.Outcome,
                    res.PlayerHpDamage * 1.35f,
                    res.PlayerPostureDamage * 1.25f,
                    res.EnemyPostureDamage,
                    res.SinArtGaugeGain,
                    res.OpensCounterWindow,
                    res.AllowPlayerGuardBreak);
            }

            if (res.Outcome == CombatOutcome.CleanHit && ActionState == PlayerActionState.ChannelingFlask)
            {
                Flask.Interrupt();
            }

            if (res.PlayerHpDamage > 0f)
            {
                CurrentHp = Mathf.Max(0f, CurrentHp - res.PlayerHpDamage);
            }

            bool broke = Posture.AddPosture(res.PlayerPostureDamage, res.AllowPlayerGuardBreak);
            if (broke)
            {
                ActionState = PlayerActionState.GuardBroken;
                _stateTimer = guardBreakStunSec;
                _holdingBlock = false;
                proceduralAnimator?.SetStaggered();
                res = new CombatResolution(CombatOutcome.GuardBroken, res.PlayerHpDamage, res.PlayerPostureDamage, 0f, 0f, false, true);
            }

            if (res.SinArtGaugeGain > 0f)
            {
                SinArtGauge?.AddGain(res.SinArtGaugeGain);
            }

            if (res.OpensCounterWindow)
            {
                HasPostDodgeCounterBuff = true;
                _counterBuffTimer = 1.5f;
            }

            if (res.Outcome == CombatOutcome.CleanHit)
            {
                ActionState = PlayerActionState.Hurt;
                _stateTimer = 0.30f;
                proceduralAnimator?.TriggerHurt(0.30f);
                ProceduralSfxGenerator.PlayPlayerHit();
            }
            else if (res.Outcome == CombatOutcome.PerfectDeflect)
            {
                _postDeflectPunishTimer = 1.25f;
                proceduralAnimator?.SetDeflectOrBlock(true);
                ProceduralSfxGenerator.PlayDeflectClang();
            }
            else if (res.Outcome == CombatOutcome.Blocked)
            {
                proceduralAnimator?.SetDeflectOrBlock(false);
                ProceduralSfxGenerator.PlayBlockThud();
            }

            OnDefenseResolved?.Invoke(res);

            if (CurrentHp <= 0f)
            {
                ActionState = PlayerActionState.Dead;
                proceduralAnimator?.TriggerDeath();
                OnPlayerDied?.Invoke();
            }

            return res;
        }

        private void UpdateKinematicSlotVisual(float dt)
        {
            Vector3 target = _homePos;
            switch (ActionState)
            {
                case PlayerActionState.Attacking:
                case PlayerActionState.SinArtActive:
                    target = _homePos + new Vector3(1.55f, 0f, -0.20f);
                    break;
                case PlayerActionState.Dodging:
                    if (ActiveDodgeDir == DodgeDirection.Up) target = _homePos + new Vector3(0.30f, 1.65f, 0f);
                    else if (ActiveDodgeDir == DodgeDirection.Down) target = _homePos + new Vector3(-1.55f, 0f, 0.25f);
                    else if (ActiveDodgeDir == DodgeDirection.Left) target = _homePos + new Vector3(0f, 0f, -1.40f);
                    else if (ActiveDodgeDir == DodgeDirection.Right) target = _homePos + new Vector3(0f, 0f, 1.40f);
                    break;
                case PlayerActionState.Hurt:
                case PlayerActionState.GuardBroken:
                    target = _homePos + new Vector3(-0.75f, 0f, 0.15f);
                    break;
            }
            transform.position = Vector3.Lerp(transform.position, target, Mathf.Clamp01(dt * 15f));
        }
    }
}
