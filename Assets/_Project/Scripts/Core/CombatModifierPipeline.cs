using System;
using System.Collections.Generic;

namespace SevenEmbers.Core
{
    /// <summary>
    /// Composable modifier pipeline stacking permanent Sin passives (across all future runs/chapters)
    /// together with run-only upgradeable Relics.
    /// </summary>
    public sealed class CombatModifierPipeline
    {
        private readonly Dictionary<SinId, float> _permanentSinPassives = new Dictionary<SinId, float>();
        private readonly List<ActiveRelicInstance> _runRelics = new List<ActiveRelicInstance>();

        public void AddPermanentSinPassive(SinId sinId, float value)
        {
            _permanentSinPassives[sinId] = value;
        }

        public bool HasPermanentSinPassive(SinId sinId) => _permanentSinPassives.ContainsKey(sinId);

        public IReadOnlyCollection<SinId> GetActivePermanentSins() => _permanentSinPassives.Keys;

        public void SetRunRelics(IReadOnlyList<ActiveRelicInstance> relics)
        {
            _runRelics.Clear();
            if (relics == null) return;
            for (int i = 0; i < relics.Count; i++)
            {
                if (relics[i] != null) _runRelics.Add(relics[i]);
            }
        }

        public void ClearRunRelics()
        {
            _runRelics.Clear();
        }

        public float GetPostureDamageMultiplier()
        {
            float bonus = SumRelics(RelicModifierType.DeflectPostureBonus);
            return 1f + bonus;
        }

        public float GetPerfectDeflectBonusPosture()
        {
            // Wrath permanent passive ("Öfke Mührü"): extra burn posture pressure on Perfect Deflect
            float bonus = 0f;
            if (_permanentSinPassives.TryGetValue(SinId.Wrath, out float wrathVal))
            {
                bonus += wrathVal;
            }
            if (_permanentSinPassives.TryGetValue(SinId.Pride, out float prideVal))
            {
                bonus += prideVal;
            }
            return bonus;
        }

        public float GetBlockChipReduction()
        {
            float raw = SumRelics(RelicModifierType.BlockChipReduction);
            return raw > 0.75f ? 0.75f : raw;
        }

        public float GetPostDodgeAttackMultiplier()
        {
            return 1f + SumRelics(RelicModifierType.PostDodgeAttackBonus);
        }

        public int GetMaxFlaskBonus()
        {
            return (int)Math.Round(SumRelics(RelicModifierType.MaxFlaskCharges));
        }

        public float GetFlaskHealMultiplier()
        {
            return 1f + SumRelics(RelicModifierType.FlaskHealBonus);
        }

        public float GetDeathblowHealAmount()
        {
            float heal = SumRelics(RelicModifierType.DeathblowHeal);
            if (_permanentSinPassives.TryGetValue(SinId.Gluttony, out float gluttonyHeal))
            {
                heal += gluttonyHeal;
            }
            return heal;
        }

        public float GetMaxPlayerPostureMultiplier()
        {
            return 1f + SumRelics(RelicModifierType.MaxPlayerPostureBonus);
        }

        public float GetSinArtGaugeGainMultiplier()
        {
            return 1f + SumRelics(RelicModifierType.SinArtGaugeGainBonus);
        }

        private float SumRelics(RelicModifierType type)
        {
            float sum = 0f;
            for (int i = 0; i < _runRelics.Count; i++)
            {
                if (_runRelics[i].Spec.ModifierType == type)
                {
                    sum += _runRelics[i].CurrentValue;
                }
            }
            return sum;
        }
    }
}
