using System;
using System.Collections.Generic;

namespace SevenEmbers.Core
{
    /// <summary>
    /// Sekiro-style Phase-Orb boss state machine.
    /// Filling Posture to 100% opens a Deathblow that immediately ends the current phase
    /// regardless of remaining HP and advances to the next phase with fresh HP and Posture.
    /// </summary>
    public sealed class BossPhaseState
    {
        private readonly IReadOnlyList<PhaseSpec> _phases;

        public int CurrentPhaseIndex { get; private set; }
        public int TotalPhases => _phases.Count;
        public int RemainingPhaseOrbs => IsDefeated ? 0 : (_phases.Count - CurrentPhaseIndex);
        public PhaseSpec CurrentPhase => _phases[CurrentPhaseIndex];

        public float CurrentHp { get; private set; }
        public float MaxHp => CurrentPhase.MaxHp;
        public float HpRatio => MaxHp > 0f ? CurrentHp / MaxHp : 0f;

        public PostureSystem Posture { get; private set; }
        public bool IsStaggered { get; private set; }
        public float StaggerRemaining { get; private set; }
        public bool IsDefeated { get; private set; }

        public event Action<int> OnPhaseAdvanced;
        public event Action OnBossDefeated;

        public BossPhaseState(IReadOnlyList<PhaseSpec> phases)
        {
            if (phases == null || phases.Count == 0)
                throw new ArgumentException("Boss requires at least 1 phase.", nameof(phases));
            _phases = phases;
            EnterPhase(0);
        }

        private void EnterPhase(int index)
        {
            CurrentPhaseIndex = index;
            CurrentHp = CurrentPhase.MaxHp;
            Posture = new PostureSystem(CurrentPhase.MaxPosture, CurrentPhase.BasePostureDecayPerSecond);
            IsStaggered = false;
            StaggerRemaining = 0f;
            IsDefeated = false;
        }

        public void ApplyDamage(float hpDamage, float postureDamage, float staggerDuration = 2.6f)
        {
            if (IsDefeated) return;
            if (hpDamage > 0f)
                CurrentHp = Math.Max(0f, CurrentHp - hpDamage);

            bool postureBroke = postureDamage > 0f && Posture.AddPosture(postureDamage, allowBreak: true);
            if (CurrentHp <= 0f || postureBroke)
            {
                IsStaggered = true;
                StaggerRemaining = Math.Max(0.5f, staggerDuration);
                if (CurrentHp <= 0f)
                {
                    // Depleting HP to 0 also finishes the phase via immediate deathblow/transition
                    AdvancePhaseOrDefeat();
                }
            }
        }

        /// <summary>
        /// Executes Deathblow (Mühür Kırma İnfazı) on a staggered boss, immediately ending the
        /// current phase regardless of remaining HP.
        /// </summary>
        public bool ExecuteDeathblow()
        {
            if (IsDefeated || !IsStaggered) return false;
            AdvancePhaseOrDefeat();
            return true;
        }

        public void Tick(float dt)
        {
            if (IsDefeated || dt <= 0f) return;
            if (IsStaggered)
            {
                StaggerRemaining -= dt;
                if (StaggerRemaining <= 0f)
                {
                    IsStaggered = false;
                    Posture.RecoverFromBreak(0.45f);
                }
                return;
            }
            Posture.TickDecay(dt, HpRatio);
        }

        private void AdvancePhaseOrDefeat()
        {
            IsStaggered = false;
            if (CurrentPhaseIndex + 1 < _phases.Count)
            {
                EnterPhase(CurrentPhaseIndex + 1);
                OnPhaseAdvanced?.Invoke(CurrentPhaseIndex);
            }
            else
            {
                CurrentHp = 0f;
                IsDefeated = true;
                OnBossDefeated?.Invoke();
            }
        }
    }
}
