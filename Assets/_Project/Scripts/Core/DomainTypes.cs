using System;
using System.Collections.Generic;

namespace SevenEmbers.Core
{
    public enum SinId
    {
        Wrath = 0,
        Sloth = 1,
        Greed = 2,
        Envy = 3,
        Gluttony = 4,
        Lust = 5,
        Pride = 6
    }

    public enum AttackCategory
    {
        Normal = 0,
        Sweep_Jump = 1,
        Thrust_Sidestep = 2,
        Heavy_Backstep = 3
    }

    public enum DodgeDirection
    {
        None = 0,
        Up = 1,
        Down = 2,
        Left = 3,
        Right = 4
    }

    public enum DefenseAction
    {
        None = 0,
        PerfectDeflect = 1,
        Block = 2,
        Dodge = 3
    }

    public enum CombatOutcome
    {
        CleanHit = 0,
        Blocked = 1,
        PerfectDeflect = 2,
        FlexibleNormalDodge = 3,
        PerfectPerilousDodge = 4,
        GuardBroken = 5
    }

    public enum StageNodeType
    {
        Combat = 0,
        RestSanctuary = 1,
        EliteTrial = 2,
        MiniBoss = 3,
        MainBoss = 4
    }

    public enum RelicModifierType
    {
        DeflectPostureBonus = 0,
        BlockChipReduction = 1,
        PostDodgeAttackBonus = 2,
        MaxFlaskCharges = 3,
        FlaskHealBonus = 4,
        DeathblowHeal = 5,
        MaxPlayerPostureBonus = 6,
        SinArtGaugeGainBonus = 7
    }

    public enum ModifierHook
    {
        OnPerfectDeflect = 0,
        OnPerfectDodge = 1,
        OnDeathblow = 2,
        OnBlock = 3,
        OnStageReward = 4,
        StatQuery = 5
    }

    public sealed class AttackSpec
    {
        public string MoveId { get; }
        public string DisplayName { get; }
        public AttackCategory Category { get; }
        public float Damage { get; }
        public float PostureDamage { get; }
        public float WindupDuration { get; }
        public float DeflectWindowDuration { get; }
        public float DeflectWindowStartNorm { get; }
        public float ImpactTimeNorm { get; }

        public bool IsPerilous => Category != AttackCategory.Normal;

        public AttackSpec(
            string moveId,
            string displayName,
            AttackCategory category,
            float damage,
            float postureDamage,
            float windupDuration = 0.65f,
            float deflectWindowDuration = 0.18f,
            float deflectWindowStartNorm = 0.62f,
            float impactTimeNorm = 0.85f)
        {
            MoveId = moveId ?? string.Empty;
            DisplayName = displayName ?? string.Empty;
            Category = category;
            Damage = Math.Max(0f, damage);
            PostureDamage = Math.Max(0f, postureDamage);
            WindupDuration = Math.Max(0.1f, windupDuration);
            DeflectWindowDuration = Math.Max(0.05f, deflectWindowDuration);
            DeflectWindowStartNorm = Clamp01(deflectWindowStartNorm);
            ImpactTimeNorm = Clamp01(impactTimeNorm);
        }

        public bool MatchesDodge(DodgeDirection dir)
        {
            switch (Category)
            {
                case AttackCategory.Sweep_Jump:
                    return dir == DodgeDirection.Up;
                case AttackCategory.Heavy_Backstep:
                    return dir == DodgeDirection.Down;
                case AttackCategory.Thrust_Sidestep:
                    return dir == DodgeDirection.Left || dir == DodgeDirection.Right;
                default:
                    return false;
            }
        }

        private static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
    }

    public sealed class PhaseSpec
    {
        public string PhaseName { get; }
        public float MaxHp { get; }
        public float MaxPosture { get; }
        public float BasePostureDecayPerSecond { get; }
        public IReadOnlyList<AttackSpec> Moves { get; }

        public PhaseSpec(
            string phaseName,
            float maxHp,
            float maxPosture,
            float basePostureDecayPerSecond,
            IReadOnlyList<AttackSpec> moves)
        {
            PhaseName = phaseName ?? "Phase";
            MaxHp = Math.Max(1f, maxHp);
            MaxPosture = Math.Max(1f, maxPosture);
            BasePostureDecayPerSecond = Math.Max(0f, basePostureDecayPerSecond);
            Moves = moves ?? Array.Empty<AttackSpec>();
        }
    }

    public sealed class RelicSpec
    {
        public string RelicId { get; }
        public string DisplayName { get; }
        public string Description { get; }
        public RelicModifierType ModifierType { get; }
        public float[] TierValues { get; }

        public RelicSpec(
            string relicId,
            string displayName,
            string description,
            RelicModifierType modifierType,
            float[] tierValues)
        {
            RelicId = relicId ?? string.Empty;
            DisplayName = displayName ?? string.Empty;
            Description = description ?? string.Empty;
            ModifierType = modifierType;
            if (tierValues == null || tierValues.Length < 3)
            {
                throw new ArgumentException("TierValues must have at least 3 tiers.", nameof(tierValues));
            }
            TierValues = (float[])tierValues.Clone();
        }
    }

    public sealed class ActiveRelicInstance
    {
        public const int MaxTier = 3;
        public RelicSpec Spec { get; }
        public int Tier { get; private set; }

        public float CurrentValue => Spec.TierValues[Tier - 1];
        public bool CanUpgrade => Tier < MaxTier;

        public ActiveRelicInstance(RelicSpec spec, int initialTier = 1)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            Tier = initialTier < 1 ? 1 : (initialTier > MaxTier ? MaxTier : initialTier);
        }

        public bool Upgrade()
        {
            if (Tier >= MaxTier) return false;
            Tier++;
            return true;
        }
    }

    public sealed class SinPowerSpec
    {
        public SinId SinId { get; }
        public string PowerName { get; }
        public string LoreText { get; }
        public float PassiveValue { get; }
        public string ActiveArtName { get; }
        public float ActiveArtDamage { get; }
        public float ActiveArtPostureDamage { get; }

        public SinPowerSpec(
            SinId sinId,
            string powerName,
            string loreText,
            float passiveValue,
            string activeArtName,
            float activeArtDamage,
            float activeArtPostureDamage)
        {
            SinId = sinId;
            PowerName = powerName ?? string.Empty;
            LoreText = loreText ?? string.Empty;
            PassiveValue = passiveValue;
            ActiveArtName = activeArtName ?? string.Empty;
            ActiveArtDamage = Math.Max(0f, activeArtDamage);
            ActiveArtPostureDamage = Math.Max(0f, activeArtPostureDamage);
        }
    }
}
