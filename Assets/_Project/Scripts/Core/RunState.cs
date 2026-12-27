using System;
using System.Collections.Generic;

namespace SevenEmbers.Core
{
    public sealed class PersistentSaveData
    {
        public int Version = 1;
        public List<SinId> DefeatedSins = new List<SinId>();
        public List<SinId> UnlockedSinPassives = new List<SinId>();
        public List<SinId> UnlockedSinArts = new List<SinId>();
        public int EquippedSinArt = -1; // -1 = None equipped

        public bool HasDefeated(SinId sin) => DefeatedSins.Contains(sin);
        public bool HasAnySinArt => UnlockedSinArts.Count > 0;

        public SinId? GetEquippedSinArt()
        {
            if (EquippedSinArt < 0) return null;
            return (SinId)EquippedSinArt;
        }

        public void UnlockSinVictory(SinId sin)
        {
            if (!DefeatedSins.Contains(sin)) DefeatedSins.Add(sin);
            if (!UnlockedSinPassives.Contains(sin)) UnlockedSinPassives.Add(sin);
            if (!UnlockedSinArts.Contains(sin)) UnlockedSinArts.Add(sin);
            if (EquippedSinArt < 0) EquippedSinArt = (int)sin;
        }

        public bool TryEquipSinArt(SinId sin)
        {
            if (!UnlockedSinArts.Contains(sin)) return false;
            EquippedSinArt = (int)sin;
            return true;
        }
    }

    /// <summary>
    /// Tracks a single 20-stage expedition run. Death resets stage to 1 and wipes temporary run relics,
    /// while NEVER modifying PersistentSaveData (permanent Sin Powers remain untouched forever).
    /// </summary>
    public sealed class RunState
    {
        public SinId ActiveSin { get; private set; }
        public int CurrentStageNumber { get; private set; }
        public float PlayerMaxHp { get; private set; }
        public float PlayerHp { get; private set; }
        public HealingFlask Flask { get; }
        public List<ActiveRelicInstance> RunRelics { get; } = new List<ActiveRelicInstance>();

        public RunState(SinId activeSin, float baseMaxHp = 100f)
        {
            ActiveSin = activeSin;
            PlayerMaxHp = Math.Max(1f, baseMaxHp);
            PlayerHp = PlayerMaxHp;
            CurrentStageNumber = 1;
            Flask = new HealingFlask(baseMaxCharges: 2, baseHealAmount: 35f, channelDuration: 0.70f);
        }

        public void SetPlayerHp(float hp)
        {
            PlayerHp = hp < 0f ? 0f : (hp > PlayerMaxHp ? PlayerMaxHp : hp);
        }

        public void AddOrUpgradeRelic(RelicSpec spec)
        {
            if (spec == null) return;
            for (int i = 0; i < RunRelics.Count; i++)
            {
                if (RunRelics[i].Spec.RelicId == spec.RelicId)
                {
                    RunRelics[i].Upgrade();
                    return;
                }
            }
            RunRelics.Add(new ActiveRelicInstance(spec, 1));
        }

        public void RestAtSanctuary(bool upgradeFirstRelic, CombatModifierPipeline modifiers = null)
        {
            int bonusFlasks = modifiers != null ? modifiers.GetMaxFlaskBonus() : 0;
            Flask.ApplyMaxChargeBonus(bonusFlasks);
            Flask.RefillAll();
            if (upgradeFirstRelic && RunRelics.Count > 0)
            {
                for (int i = 0; i < RunRelics.Count; i++)
                {
                    if (RunRelics[i].Upgrade()) break;
                }
            }
            else
            {
                SetPlayerHp(PlayerHp + PlayerMaxHp * 0.5f);
            }
        }

        public void AdvanceStage()
        {
            if (CurrentStageNumber < 20) CurrentStageNumber++;
        }

        public void OnMiniBossDefeated(CombatModifierPipeline modifiers = null)
        {
            SetPlayerHp(PlayerMaxHp);
            int bonusFlasks = modifiers != null ? modifiers.GetMaxFlaskBonus() : 0;
            Flask.ApplyMaxChargeBonus(bonusFlasks);
            Flask.RefillAll();
        }

        /// <summary>
        /// Called when player dies inside any chapter: restarts active chapter from Stage 1
        /// and clears temporary run Relics. Permanent Sin powers in PersistentSaveData are untouched.
        /// </summary>
        public void OnPlayerDeath()
        {
            CurrentStageNumber = 1;
            PlayerHp = PlayerMaxHp;
            RunRelics.Clear();
            Flask.ApplyMaxChargeBonus(0);
            Flask.RefillAll();
        }

        public CombatModifierPipeline BuildModifierPipeline(PersistentSaveData save)
        {
            var pipeline = new CombatModifierPipeline();
            if (save != null)
            {
                for (int i = 0; i < save.UnlockedSinPassives.Count; i++)
                {
                    SinId sin = save.UnlockedSinPassives[i];
                    pipeline.AddPermanentSinPassive(sin, GetDefaultPassiveValue(sin));
                }
            }
            pipeline.SetRunRelics(RunRelics);
            return pipeline;
        }

        public static float GetDefaultPassiveValue(SinId sin)
        {
            switch (sin)
            {
                case SinId.Wrath: return 8f;     // Extra burn posture pressure on Perfect Deflect
                case SinId.Gluttony: return 15f; // Heal on Deathblow
                case SinId.Pride: return 6f;     // Extra posture strike on Perfect Deflect
                default: return 1f;
            }
        }
    }
}
