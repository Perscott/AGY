using System;
using UnityEngine;

namespace SevenEmbers.Unity
{
    /// <summary>
    /// Hybrid timing bridge supporting both Unity Animation Events (placed on custom/Mixamo clips)
    /// and normalized-time fallback from AttackMoveData so swapping Mixamo FBX clips never breaks combat timing.
    /// </summary>
    public class AnimationEventBridge : MonoBehaviour
    {
        public event Action TelegraphStarted;
        public event Action DeflectWindowOpened;
        public event Action AttackImpacted;

        private bool _telegraphFired;
        private bool _windowFired;
        private bool _impactFired;

        public void BeginMoveTracking()
        {
            _telegraphFired = false;
            _windowFired = false;
            _impactFired = false;
        }

        // Invoked by Unity Animation Events on custom/Mixamo AnimationClips
        public void OnTelegraphStart()
        {
            if (_telegraphFired) return;
            _telegraphFired = true;
            TelegraphStarted?.Invoke();
        }

        public void OnDeflectWindowOpen()
        {
            if (_windowFired) return;
            _windowFired = true;
            DeflectWindowOpened?.Invoke();
        }

        public void OnAttackImpact()
        {
            if (_impactFired) return;
            _impactFired = true;
            AttackImpacted?.Invoke();
        }

        /// <summary>
        /// Fallback driver called during windup progression (0..1) if Animation Events have not yet fired.
        /// </summary>
        public void TickNormalizedFallback(float normalizedProgress, AttackMoveData move)
        {
            if (move == null) return;
            if (!_telegraphFired && normalizedProgress >= move.telegraphStartNorm)
                OnTelegraphStart();
            if (!_windowFired && normalizedProgress >= move.deflectWindowStartNorm)
                OnDeflectWindowOpen();
            if (!_impactFired && normalizedProgress >= move.impactTimeNorm)
                OnAttackImpact();
        }
    }
}
