using System;
using System.Collections.Generic;
using UnityEngine;
using SevenEmbers.Core;

namespace SevenEmbers.Unity
{
    [Serializable]
    public class ComboChain
    {
        public string chainName = "Kombo";
        public AttackMoveData[] steps;
        public float recoverAfterChain = 0.9f;
    }

    [Serializable]
    public class BossPhaseData
    {
        [Tooltip("Faz adı (örn. Faz 1: Zincirli Öfke, Faz 2: Alevli Kırılım)")]
        public string phaseName = "Faz 1";
        public float phaseMaxHp = 280f;
        public float phaseMaxPosture = 100f;
        public float basePostureDecayPerSecond = 6f;
        [Tooltip("Faz geçişinde oynatılacak animasyon trigger'ı")]
        public string phaseTransitionTrigger = "PhaseShift";
        [Tooltip("Faz geçişinde ekranda belirecek kısa replik")]
        public string phaseTransitionQuote;
        [Tooltip("Bu fazda kullanılabilecek saldırı kombo zincirleri")]
        public ComboChain[] comboChains;
        [Range(0.5f, 2f)]
        [Tooltip("Saldırı sıklığı çarpanı")]
        public float aggressionRate = 1.0f;

        public PhaseSpec ToSpec()
        {
            var moves = new List<AttackSpec>();
            if (comboChains != null)
            {
                for (int i = 0; i < comboChains.Length; i++)
                {
                    var steps = comboChains[i]?.steps;
                    if (steps == null) continue;
                    for (int j = 0; j < steps.Length; j++)
                    {
                        if (steps[j] != null) moves.Add(steps[j].ToSpec());
                    }
                }
            }
            return new PhaseSpec(phaseName, phaseMaxHp, phaseMaxPosture, basePostureDecayPerSecond, moves);
        }
    }
}
