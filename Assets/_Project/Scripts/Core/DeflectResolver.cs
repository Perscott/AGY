using System;

namespace SevenEmbers.Core
{
    public readonly struct CombatResolution
    {
        public CombatOutcome Outcome { get; }
        public float PlayerHpDamage { get; }
        public float PlayerPostureDamage { get; }
        public float EnemyPostureDamage { get; }
        public float SinArtGaugeGain { get; }
        public bool OpensCounterWindow { get; }
        public bool AllowPlayerGuardBreak { get; }

        public CombatResolution(
            CombatOutcome outcome,
            float playerHpDamage,
            float playerPostureDamage,
            float enemyPostureDamage,
            float sinArtGaugeGain,
            bool opensCounterWindow,
            bool allowPlayerGuardBreak)
        {
            Outcome = outcome;
            PlayerHpDamage = playerHpDamage;
            PlayerPostureDamage = playerPostureDamage;
            EnemyPostureDamage = enemyPostureDamage;
            SinArtGaugeGain = sinArtGaugeGain;
            OpensCounterWindow = opensCounterWindow;
            AllowPlayerGuardBreak = allowPlayerGuardBreak;
        }
    }

    public static class DeflectResolver
    {
        public const float BaseBlockChipRatio = 0.25f;
        public const float PerfectDeflectGaugeGain = 0.12f;
        public const float PerfectPerilousDodgeGaugeGain = 0.14f;
        public const float SweepJumpStompBonusPosture = 18f;

        public static CombatResolution Resolve(
            AttackSpec attack,
            DefenseAction defense,
            DodgeDirection dodgeDir,
            CombatModifierPipeline modifiers)
        {
            if (attack == null) throw new ArgumentNullException(nameof(attack));
            float postureMult = modifiers != null ? modifiers.GetPostureDamageMultiplier() : 1f;
            float deflectBonusPosture = modifiers != null ? modifiers.GetPerfectDeflectBonusPosture() : 0f;
            float chipReduction = modifiers != null ? modifiers.GetBlockChipReduction() : 0f;
            float gaugeMult = modifiers != null ? modifiers.GetSinArtGaugeGainMultiplier() : 1f;

            // 1. Perilous attacks (Sweep_Jump, Thrust_Sidestep, Heavy_Backstep)
            //    Cannot be deflected or blocked; ONLY the matching directional swipe evades them.
            if (attack.IsPerilous)
            {
                if (defense == DefenseAction.Dodge && attack.MatchesDodge(dodgeDir))
                {
                    float enemyPosture = attack.Category == AttackCategory.Sweep_Jump
                        ? SweepJumpStompBonusPosture * postureMult
                        : 8f * postureMult;
                    return new CombatResolution(
                        CombatOutcome.PerfectPerilousDodge,
                        playerHpDamage: 0f,
                        playerPostureDamage: 0f,
                        enemyPostureDamage: enemyPosture,
                        sinArtGaugeGain: PerfectPerilousDodgeGaugeGain * gaugeMult,
                        opensCounterWindow: true,
                        allowPlayerGuardBreak: false);
                }

                // Mismatched swipe direction, deflect tap, block, or no action => Clean Hit
                return new CombatResolution(
                    CombatOutcome.CleanHit,
                    playerHpDamage: attack.Damage,
                    playerPostureDamage: attack.PostureDamage,
                    enemyPostureDamage: 0f,
                    sinArtGaugeGain: 0f,
                    opensCounterWindow: false,
                    allowPlayerGuardBreak: true);
            }

            // 2. Normal attacks (Deflectable, Blockable, or Flexibly Dodgeable with 0 posture/gauge)
            if (defense == DefenseAction.PerfectDeflect)
            {
                float enemyPosture = attack.PostureDamage * postureMult + deflectBonusPosture;
                float playerPosture = attack.PostureDamage * 0.25f;
                return new CombatResolution(
                    CombatOutcome.PerfectDeflect,
                    playerHpDamage: 0f,
                    playerPostureDamage: playerPosture,
                    enemyPostureDamage: enemyPosture,
                    sinArtGaugeGain: PerfectDeflectGaugeGain * gaugeMult,
                    opensCounterWindow: true,
                    allowPlayerGuardBreak: false);
            }

            if (defense == DefenseAction.Block)
            {
                float chip = Math.Max(1f, attack.Damage * BaseBlockChipRatio * (1f - chipReduction));
                return new CombatResolution(
                    CombatOutcome.Blocked,
                    playerHpDamage: chip,
                    playerPostureDamage: attack.PostureDamage * 0.85f,
                    enemyPostureDamage: 0f,
                    sinArtGaugeGain: 0f,
                    opensCounterWindow: false,
                    allowPlayerGuardBreak: true);
            }

            if (defense == DefenseAction.Dodge && dodgeDir != DodgeDirection.None)
            {
                // Flexible normal dodge: avoids damage cleanly, but deals 0 enemy posture & 0 Sin Art gauge
                return new CombatResolution(
                    CombatOutcome.FlexibleNormalDodge,
                    playerHpDamage: 0f,
                    playerPostureDamage: 0f,
                    enemyPostureDamage: 0f,
                    sinArtGaugeGain: 0f,
                    opensCounterWindow: false,
                    allowPlayerGuardBreak: false);
            }

            return new CombatResolution(
                CombatOutcome.CleanHit,
                playerHpDamage: attack.Damage,
                playerPostureDamage: attack.PostureDamage,
                enemyPostureDamage: 0f,
                sinArtGaugeGain: 0f,
                opensCounterWindow: false,
                allowPlayerGuardBreak: true);
        }
    }
}
