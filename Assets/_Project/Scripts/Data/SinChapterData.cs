using System.Collections.Generic;
using UnityEngine;
using SevenEmbers.Core;

namespace SevenEmbers.Unity
{
    [CreateAssetMenu(fileName = "Chapter_Wrath", menuName = "Seven Embers/Günah Bölümü (SinChapterData)")]
    public class SinChapterData : ScriptableObject
    {
        public SinId sinId = SinId.Wrath;
        public string chapterName = "Bölüm I — Öfke (Wrath)";
        [TextArea(2, 3)]
        public string chapterIntroLore = "İlk Ocak öfkeyle çatladı. Zincirlerini kıran Kızıl Oni, tahtında seni bekliyor.";

        [Header("Bölüm Düşman Kadrosu")]
        public EnemyProfile[] normalEnemies;
        public EnemyProfile miniBossProfile;
        public EnemyProfile mainBossProfile;

        [Header("Ödüller ve Yadigâr Havuzu")]
        public SinPowerData rewardSinPower;
        public RelicData[] relicPool;

        [Header("Oyuncu Prefab'ı ve Arena")]
        public GameObject playerPrefab;
        public Color arenaAmbientColor = new Color(0.12f, 0.06f, 0.08f, 1f);

        public EnemyProfile FindEnemyProfile(string archetypeId)
        {
            if (miniBossProfile != null && miniBossProfile.archetypeId == archetypeId) return miniBossProfile;
            if (mainBossProfile != null && mainBossProfile.archetypeId == archetypeId) return mainBossProfile;
            if (normalEnemies != null)
            {
                for (int i = 0; i < normalEnemies.Length; i++)
                {
                    if (normalEnemies[i] != null && normalEnemies[i].archetypeId == archetypeId)
                        return normalEnemies[i];
                }
            }
            return (normalEnemies != null && normalEnemies.Length > 0) ? normalEnemies[0] : mainBossProfile;
        }

        public List<RelicSpec> BuildRelicSpecs()
        {
            var list = new List<RelicSpec>();
            if (relicPool == null) return list;
            for (int i = 0; i < relicPool.Length; i++)
            {
                if (relicPool[i] != null) list.Add(relicPool[i].ToSpec());
            }
            return list;
        }
    }
}
