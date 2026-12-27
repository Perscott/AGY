using System;

namespace SevenEmbers.Core
{
    public sealed class PostureSystem
    {
        public float MaxPosture { get; private set; }
        public float CurrentPosture { get; private set; }
        public float BaseDecayPerSecond { get; set; }
        public bool IsBroken { get; private set; }
        public float Ratio => MaxPosture > 0f ? CurrentPosture / MaxPosture : 0f;

        public PostureSystem(float maxPosture, float baseDecayPerSecond = 8f)
        {
            MaxPosture = Math.Max(1f, maxPosture);
            BaseDecayPerSecond = Math.Max(0f, baseDecayPerSecond);
            CurrentPosture = 0f;
            IsBroken = false;
        }

        public void SetMaxPosture(float newMaxPosture)
        {
            MaxPosture = Math.Max(1f, newMaxPosture);
            if (CurrentPosture > MaxPosture)
            {
                CurrentPosture = MaxPosture;
            }
        }

        /// <summary>
        /// Adds posture damage. When allowBreak is false (e.g. player Perfect Deflect),
        /// posture caps at MaxPosture - 1 so guard break is never triggered.
        /// </summary>
        public bool AddPosture(float amount, bool allowBreak)
        {
            if (amount <= 0f) return false;
            CurrentPosture += amount;
            if (!allowBreak)
            {
                float cap = Math.Max(0f, MaxPosture - 1f);
                if (CurrentPosture > cap) CurrentPosture = cap;
                return false;
            }

            if (CurrentPosture >= MaxPosture)
            {
                CurrentPosture = MaxPosture;
                IsBroken = true;
                return true;
            }
            return false;
        }

        /// <summary>
        /// Sekiro-style posture decay: slows down progressively as remaining HP ratio drops.
        /// </summary>
        public void TickDecay(float dt, float hpRatio)
        {
            if (dt <= 0f || CurrentPosture <= 0f || IsBroken) return;
            float hpScale;
            if (hpRatio > 0.75f) hpScale = 1.0f;
            else if (hpRatio > 0.50f) hpScale = 0.66f;
            else if (hpRatio > 0.25f) hpScale = 0.33f;
            else hpScale = 0.15f;

            CurrentPosture = Math.Max(0f, CurrentPosture - BaseDecayPerSecond * hpScale * dt);
        }

        public void RecoverFromBreak(float residualRatio = 0f)
        {
            IsBroken = false;
            float clamped = residualRatio < 0f ? 0f : (residualRatio > 0.9f ? 0.9f : residualRatio);
            CurrentPosture = MaxPosture * clamped;
        }

        public void Reset()
        {
            CurrentPosture = 0f;
            IsBroken = false;
        }
    }
}
