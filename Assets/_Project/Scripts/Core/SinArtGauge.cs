using System;

namespace SevenEmbers.Core
{
    /// <summary>
    /// Slow-charging Sin Art gauge triggered by Dual-Hold (Left + Right).
    /// Locked completely until the player defeats their first Sin Boss (Wrath).
    /// </summary>
    public sealed class SinArtGauge
    {
        public const float DefaultPassiveRatePerSecond = 0.015f;

        public bool IsUnlocked { get; private set; }
        public float CurrentValue { get; private set; }
        public float PassiveRatePerSecond { get; set; }
        public bool IsReady => IsUnlocked && CurrentValue >= 1f;

        public SinArtGauge(bool isUnlocked = false, float passiveRatePerSecond = DefaultPassiveRatePerSecond)
        {
            IsUnlocked = isUnlocked;
            PassiveRatePerSecond = Math.Max(0f, passiveRatePerSecond);
            CurrentValue = 0f;
        }

        public void Unlock()
        {
            IsUnlocked = true;
        }

        public void TickPassive(float dt)
        {
            if (!IsUnlocked || dt <= 0f || CurrentValue >= 1f) return;
            CurrentValue = Math.Min(1f, CurrentValue + PassiveRatePerSecond * dt);
        }

        public void AddGain(float amount)
        {
            if (!IsUnlocked || amount <= 0f) return;
            CurrentValue = Math.Min(1f, CurrentValue + amount);
        }

        public bool TryConsume()
        {
            if (!IsReady) return false;
            CurrentValue = 0f;
            return true;
        }

        public void ResetCharge()
        {
            CurrentValue = 0f;
        }
    }
}
