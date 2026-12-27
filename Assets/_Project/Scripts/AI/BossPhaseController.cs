using System;
using UnityEngine;
using SevenEmbers.Core;

namespace SevenEmbers.Unity
{
    public class BossPhaseController : MonoBehaviour
    {
        public EnemyProfile Profile { get; private set; }
        public BossPhaseState PhaseState { get; private set; }
        public GameObject phase2VisualAura;

        public event Action<int, string> OnPhaseShifted; // phaseIndex, quote
        public event Action OnDefeated;

        public void Initialize(EnemyProfile profile)
        {
            Profile = profile;
            PhaseState = new BossPhaseState(profile.BuildPhaseSpecs());
            PhaseState.OnPhaseAdvanced += HandlePhaseAdvanced;
            PhaseState.OnBossDefeated += HandleDefeated;
            if (phase2VisualAura != null) phase2VisualAura.SetActive(false);
        }

        private void OnDestroy()
        {
            if (PhaseState != null)
            {
                PhaseState.OnPhaseAdvanced -= HandlePhaseAdvanced;
                PhaseState.OnBossDefeated -= HandleDefeated;
            }
        }

        private void HandlePhaseAdvanced(int newPhaseIndex)
        {
            if (phase2VisualAura != null) phase2VisualAura.SetActive(true);
            string quote = string.Empty;
            if (Profile != null && Profile.phases != null && newPhaseIndex < Profile.phases.Length)
            {
                quote = Profile.phases[newPhaseIndex].phaseTransitionQuote;
            }
            ProceduralSfxGenerator.PlayPhaseShiftRoar();
            OnPhaseShifted?.Invoke(newPhaseIndex, quote);
        }

        private void HandleDefeated()
        {
            OnDefeated?.Invoke();
        }
    }
}
