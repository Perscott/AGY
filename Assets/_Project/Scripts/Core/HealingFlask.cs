using System;

namespace SevenEmbers.Core
{
    /// <summary>
    /// In-combat healing flask ("Ocak Matarası") with limited charges and a punishable drink channel.
    /// </summary>
    public sealed class HealingFlask
    {
        public const float CommitThresholdSeconds = 0.15f;

        public int MaxCharges { get; private set; }
        public int CurrentCharges { get; private set; }
        public float BaseHealAmount { get; }
        public float ChannelDuration { get; }
        public bool IsChanneling { get; private set; }
        public float ChannelElapsed { get; private set; }

        public HealingFlask(int baseMaxCharges = 2, float baseHealAmount = 35f, float channelDuration = 0.70f)
        {
            MaxCharges = Math.Max(1, baseMaxCharges);
            CurrentCharges = MaxCharges;
            BaseHealAmount = Math.Max(1f, baseHealAmount);
            ChannelDuration = Math.Max(0.1f, channelDuration);
        }

        public void ApplyMaxChargeBonus(int bonusCharges)
        {
            int targetMax = Math.Max(1, 2 + bonusCharges);
            int diff = targetMax - MaxCharges;
            MaxCharges = targetMax;
            if (diff > 0) CurrentCharges = Math.Min(MaxCharges, CurrentCharges + diff);
            else if (CurrentCharges > MaxCharges) CurrentCharges = MaxCharges;
        }

        public bool StartDrink()
        {
            if (IsChanneling || CurrentCharges <= 0) return false;
            IsChanneling = true;
            ChannelElapsed = 0f;
            return true;
        }

        public bool Tick(float dt, float healMultiplier, out float healedAmount)
        {
            healedAmount = 0f;
            if (!IsChanneling || dt <= 0f) return false;
            ChannelElapsed += dt;
            if (ChannelElapsed >= ChannelDuration)
            {
                IsChanneling = false;
                ChannelElapsed = 0f;
                CurrentCharges = Math.Max(0, CurrentCharges - 1);
                healedAmount = BaseHealAmount * Math.Max(0.1f, healMultiplier);
                return true;
            }
            return false;
        }

        public void Interrupt()
        {
            if (!IsChanneling) return;
            // If interrupted after passing commit threshold, the sip is wasted (punishes reckless healing)
            if (ChannelElapsed >= CommitThresholdSeconds)
            {
                CurrentCharges = Math.Max(0, CurrentCharges - 1);
            }
            IsChanneling = false;
            ChannelElapsed = 0f;
        }

        public void RefillAll()
        {
            IsChanneling = false;
            ChannelElapsed = 0f;
            CurrentCharges = MaxCharges;
        }
    }
}
