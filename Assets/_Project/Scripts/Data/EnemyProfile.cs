using System.Collections.Generic;
using UnityEngine;
using SevenEmbers.Core;

namespace SevenEmbers.Unity
{
    [CreateAssetMenu(fileName = "Enemy_New", menuName = "Seven Embers/Düşman veya Boss Profili (EnemyProfile)")]
    public class EnemyProfile : ScriptableObject
    {
        [Header("Kimlik ve Hikâye")]
        public string archetypeId;
        public string displayName;
        [TextArea(2, 3)]
        [Tooltip("Boss kapısında görünecek tek çarpıcı hikâye repliği")]
        public string loreQuote;
        public bool isBoss;
        public bool isMiniBoss;

        [Header("3D Model ve Renk Kimliği")]
        [Tooltip("Humanoid Rig'li 3D karakter prefab'ı (Mixamo/Blender sürükle-bırak değişebilir)")]
        public GameObject characterPrefab;
        public Color auraColor = new Color(0.92f, 0.25f, 0.20f, 1f);
        public float characterScale = 1.0f;

        [Header("Fazlar (Normal düşman = 1 faz, Günah Boss'u = 2+ faz küresi)")]
        public BossPhaseData[] phases;

        public List<PhaseSpec> BuildPhaseSpecs()
        {
            var list = new List<PhaseSpec>();
            if (phases != null && phases.Length > 0)
            {
                for (int i = 0; i < phases.Length; i++)
                {
                    if (phases[i] != null) list.Add(phases[i].ToSpec());
                }
            }
            if (list.Count == 0)
            {
                list.Add(new PhaseSpec("Varsayılan Faz", 100f, 60f, 5f, new AttackSpec[0]));
            }
            return list;
        }
    }
}
