using UnityEngine;
using SevenEmbers.Core;

namespace SevenEmbers.Unity
{
    /// <summary>
    /// Displays clear 3D visual cues ONLY for Perilous/Unblockable attacks:
    /// - Sweep_Jump: horizontal crimson ground arc (jump up)
    /// - Thrust_Sidestep: forward crimson lance line (sidestep left/right)
    /// - Heavy_Backstep: overhead/ground shock ring (backstep down)
    /// Strictly NEVER shows a timing ring for Normal deflectable attacks.
    /// </summary>
    public class TelegraphVisualController : MonoBehaviour
    {
        public GameObject groundSweepCue;
        public GameObject thrustBeamCue;
        public GameObject heavyShockRingCue;

        public void HideAll()
        {
            if (groundSweepCue != null) groundSweepCue.SetActive(false);
            if (thrustBeamCue != null) thrustBeamCue.SetActive(false);
            if (heavyShockRingCue != null) heavyShockRingCue.SetActive(false);
        }

        public void ShowForAttack(AttackCategory category)
        {
            HideAll();
            switch (category)
            {
                case AttackCategory.Sweep_Jump:
                    if (groundSweepCue != null) groundSweepCue.SetActive(true);
                    ProceduralSfxGenerator.PlayPerilousWarning();
                    break;
                case AttackCategory.Thrust_Sidestep:
                    if (thrustBeamCue != null) thrustBeamCue.SetActive(true);
                    ProceduralSfxGenerator.PlayPerilousWarning();
                    break;
                case AttackCategory.Heavy_Backstep:
                    if (heavyShockRingCue != null) heavyShockRingCue.SetActive(true);
                    ProceduralSfxGenerator.PlayPerilousWarning();
                    break;
                case AttackCategory.Normal:
                default:
                    // Spec rule: no timing ring indicator for normal deflectable attacks
                    break;
            }
        }
    }
}
