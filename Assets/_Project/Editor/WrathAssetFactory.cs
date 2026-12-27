using System.IO;
using UnityEditor;
using UnityEngine;
using SevenEmbers.Core;
using SevenEmbers.Unity;

namespace SevenEmbers.Editor
{
    /// <summary>
    /// Creates all ScriptableObject assets for Chapter 1: Öfke (Wrath):
    /// 22+ unique AttackMoveData assets, 4 normal Wrath enemy archetypes, Stage 10 Iron Jailer Mini-Boss,
    /// Stage 20 2-Phase Chained Crimson Oni Boss, 8 upgradeable run Relics, Wrath permanent SinPowerData,
    /// and Chapter_Wrath SinChapterData.
    /// </summary>
    public static class WrathAssetFactory
    {
        private const string DataRoot = "Assets/_Project/Data";

        public static SinChapterData BuildAllWrathAssets()
        {
            Directory.CreateDirectory($"{DataRoot}/Moves");
            Directory.CreateDirectory($"{DataRoot}/Enemies");
            Directory.CreateDirectory($"{DataRoot}/Relics");
            Directory.CreateDirectory($"{DataRoot}/SinPowers");
            Directory.CreateDirectory($"{DataRoot}/Chapters");

            // 1. Stylized 3D Character Prefabs
            var playerPrefab = StylizedCharacterPrefabFactory.CreatePlayerPrefab();
            var swordsmanPrefab = StylizedCharacterPrefabFactory.CreateWrathEnemyPrefab("Enemy_Wrath_Swordsman", "Swordsman", new Color(0.42f, 0.14f, 0.16f), new Color(0.95f, 0.35f, 0.25f), 1.0f);
            var spearmanPrefab = StylizedCharacterPrefabFactory.CreateWrathEnemyPrefab("Enemy_Wrath_Spearman", "Spearman", new Color(0.32f, 0.12f, 0.18f), new Color(1.0f, 0.48f, 0.20f), 1.02f);
            var reaperPrefab = StylizedCharacterPrefabFactory.CreateWrathEnemyPrefab("Enemy_Wrath_Reaper", "Reaper", new Color(0.24f, 0.14f, 0.20f), new Color(0.95f, 0.22f, 0.35f), 1.05f);
            var axemanPrefab = StylizedCharacterPrefabFactory.CreateWrathEnemyPrefab("Enemy_Wrath_Axeman", "Axeman", new Color(0.38f, 0.16f, 0.12f), new Color(1.0f, 0.56f, 0.16f), 1.16f);
            var miniBossPrefab = StylizedCharacterPrefabFactory.CreateWrathEnemyPrefab("MiniBoss_Wrath_IronJailer", "IronJailer", new Color(0.26f, 0.12f, 0.14f), new Color(0.96f, 0.30f, 0.18f), 1.28f);
            var mainBossPrefab = StylizedCharacterPrefabFactory.CreateWrathEnemyPrefab("Boss_Wrath_ChainedOni", "ChainedOni", new Color(0.48f, 0.10f, 0.12f), new Color(1.0f, 0.42f, 0.14f), 1.42f);

            // 2. Distinct Moves per Archetype & Boss Phase
            var swQuick = CreateMove("Move_SW_QuickSlash", "Hızlı Kesik", AttackCategory.Normal, 14f, 18f, 0.58f, 0.35f);
            var swCross = CreateMove("Move_SW_CrossCut", "Çapraz Kesik", AttackCategory.Normal, 16f, 20f, 0.48f, 0.42f);
            var swFinisher = CreateMove("Move_SW_Overhead", "Kızıl İniş", AttackCategory.Normal, 20f, 24f, 0.68f, 0.55f);

            var spJab = CreateMove("Move_SP_Jab", "Mızrak Dürtüsü", AttackCategory.Normal, 13f, 16f, 0.52f, 0.35f);
            var spThrust = CreateMove("Move_SP_CrimsonThrust", "Kor Saplaması", AttackCategory.Thrust_Sidestep, 24f, 26f, 0.78f, 0.62f);
            var spDouble = CreateMove("Move_SP_RapidPoke", "Çift Dürtü", AttackCategory.Normal, 15f, 18f, 0.44f, 0.40f);

            var rpSlash = CreateMove("Move_RP_ArcCut", "Kül Biçişi", AttackCategory.Normal, 15f, 18f, 0.60f, 0.38f);
            var rpSweep = CreateMove("Move_RP_LowSweep", "Yerden Orak Süpürmesi", AttackCategory.Sweep_Jump, 25f, 26f, 0.76f, 0.60f);
            var rpSpin = CreateMove("Move_RP_SpinCut", "Dönen Kesik", AttackCategory.Normal, 18f, 22f, 0.50f, 0.48f);

            var axChop = CreateMove("Move_AX_HeavyChop", "Ağır Balta İnişi", AttackCategory.Normal, 22f, 28f, 0.84f, 0.52f);
            var axSlam = CreateMove("Move_AX_EarthSlam", "Zemin Yaran Darbe", AttackCategory.Heavy_Backstep, 30f, 32f, 0.96f, 0.72f);

            // Stage 10 Mini-Boss (Iron Jailer) unique moves
            var jbChain = CreateMove("Move_JB_ChainSlash", "Zincir Savurması", AttackCategory.Normal, 20f, 24f, 0.62f, 0.40f);
            var jbSweep = CreateMove("Move_JB_FloorDrag", "Zincir Süpürmesi", AttackCategory.Sweep_Jump, 26f, 28f, 0.78f, 0.58f);
            var jbCrush = CreateMove("Move_JB_IronCrush", "Demir Ezici", AttackCategory.Heavy_Backstep, 32f, 34f, 0.92f, 0.70f);
            var jbHook = CreateMove("Move_JB_LockThrust", "Kilit Saplaması", AttackCategory.Thrust_Sidestep, 26f, 28f, 0.74f, 0.60f);

            // Stage 20 Main Boss (Öfke — Chained Crimson Oni) Phase 1 & Phase 2 unique moves
            var wrP1Cut1 = CreateMove("Move_WR_P1_Slash1", "Kızıl Odachi I", AttackCategory.Normal, 20f, 24f, 0.60f, 0.30f);
            var wrP1Cut2 = CreateMove("Move_WR_P1_Slash2", "Kızıl Odachi II", AttackCategory.Normal, 20f, 24f, 0.42f, 0.34f);
            var wrP1Cut3 = CreateMove("Move_WR_P1_Cleave", "Öfke Kırıcısı", AttackCategory.Normal, 26f, 30f, 0.68f, 0.52f);
            var wrP1FireSweep = CreateMove("Move_WR_P1_FireSweep", "Yerden Alev Süpürmesi", AttackCategory.Sweep_Jump, 30f, 32f, 0.80f, 0.60f);

            var wrP2Flurry1 = CreateMove("Move_WR_P2_Fury1", "Alevli Öfke I", AttackCategory.Normal, 22f, 26f, 0.50f, 0.24f);
            var wrP2Flurry2 = CreateMove("Move_WR_P2_Fury2", "Alevli Öfke II", AttackCategory.Normal, 22f, 26f, 0.36f, 0.24f);
            var wrP2Thrust = CreateMove("Move_WR_P2_CrimsonPierce", "Zincir Kıran Saplama", AttackCategory.Thrust_Sidestep, 34f, 34f, 0.76f, 0.58f);
            var wrP2GroundSplit = CreateMove("Move_WR_P2_EarthSplit", "Kor Yaran Kıyamet", AttackCategory.Heavy_Backstep, 38f, 38f, 0.92f, 0.74f);

            // 3. Enemy Profiles
            var pSwordsman = CreateEnemyProfile(ExpeditionMapGenerator.WrathSwordsman, "Kızıl Kılıççı", "", false, false, swordsmanPrefab, 1.0f, new[]
            {
                MakePhase("Tek Faz", 110f, 65f, 5f, 1.0f, "", new[]
                {
                    MakeChain("Çift Kesik", 0.95f, swQuick, swCross),
                    MakeChain("Üçlü Disiplin", 1.15f, swQuick, swCross, swFinisher)
                })
            });

            var pSpearman = CreateEnemyProfile(ExpeditionMapGenerator.WrathSpearman, "Kor Mızrakçı", "", false, false, spearmanPrefab, 1.02f, new[]
            {
                MakePhase("Tek Faz", 105f, 65f, 5f, 1.0f, "", new[]
                {
                    MakeChain("Dürtü + Saplama", 1.05f, spJab, spThrust),
                    MakeChain("Seri Mızrak", 0.95f, spJab, spDouble, spThrust)
                })
            });

            var pReaper = CreateEnemyProfile(ExpeditionMapGenerator.WrathReaper, "Kül Orakçısı", "", false, false, reaperPrefab, 1.05f, new[]
            {
                MakePhase("Tek Faz", 115f, 70f, 5f, 1.0f, "", new[]
                {
                    MakeChain("Kesik + Yerden Süpürme", 1.05f, rpSlash, rpSweep),
                    MakeChain("Dönen Orak", 1.10f, rpSlash, rpSpin, rpSweep)
                })
            });

            var pAxeman = CreateEnemyProfile(ExpeditionMapGenerator.WrathAxeman, "Kül Baltacı", "", false, false, axemanPrefab, 1.15f, new[]
            {
                MakePhase("Tek Faz", 145f, 80f, 4.5f, 0.95f, "", new[]
                {
                    MakeChain("Ağır Kesik + Zemin Darbesi", 1.25f, axChop, axSlam),
                    MakeChain("Çift Balta", 1.15f, axChop, axChop)
                })
            });

            var pMiniBoss = CreateEnemyProfile(
                ExpeditionMapGenerator.WrathMiniBoss,
                "Demir Gardiyan",
                "\"Zincirleri geçemeyen, Öfke'nin karşısına çıkamaz.\"",
                false, true, miniBossPrefab, 1.28f,
                new[]
                {
                    MakePhase("Gardiyan", 280f, 110f, 6f, 1.05f, "", new[]
                    {
                        MakeChain("Zincir ve Süpürme", 1.10f, jbChain, jbChain, jbSweep),
                        MakeChain("Kilit Saplaması", 1.05f, jbChain, jbHook),
                        MakeChain("Demir Yargı", 1.25f, jbSweep, jbCrush)
                    })
                });

            var pMainBoss = CreateEnemyProfile(
                ExpeditionMapGenerator.WrathMainBoss,
                "ÖFKE — ZİNCİR KIRAN KIZIL ONİ",
                "\"Kılıcın titriyorsa ocağın çoktan sönmüş demektir!\"",
                true, false, mainBossPrefab, 1.42f,
                new[]
                {
                    MakePhase("Faz 1: Zincirli Öfke", 360f, 125f, 6.5f, 1.05f, "", new[]
                    {
                        MakeChain("Kızıl Üçlü", 1.05f, wrP1Cut1, wrP1Cut2, wrP1Cut3),
                        MakeChain("Alev Süpürmesi", 1.15f, wrP1Cut1, wrP1FireSweep),
                        MakeChain("Hızlı Öfke", 0.95f, wrP1Cut1, wrP1Cut2, wrP1FireSweep)
                    }),
                    MakePhase("Faz 2: Kırılan Zincirler", 420f, 145f, 7.5f, 1.25f, "\"ZİNCİRLERİM YANDI — ŞİMDİ GERÇEK ÖFKEYİ TADACAKSIN!\"", new[]
                    {
                        MakeChain("Alev Fırtınası", 1.00f, wrP2Flurry1, wrP2Flurry2, wrP2Flurry1, wrP2Thrust),
                        MakeChain("Kor Kıyameti", 1.20f, wrP1FireSweep, wrP2GroundSplit),
                        MakeChain("Öfke Zirvesi", 1.10f, wrP2Flurry1, wrP2Flurry2, wrP2GroundSplit)
                    })
                });

            // 4. 8 Upgradeable Run Relics (Faz 1)
            var relics = new[]
            {
                CreateRelic("relic_steel_honing", "Çelik Bileme", "Kusursuz deflect düşman duruşuna ekstra %15 / %25 / %35 vurur.", RelicModifierType.DeflectPostureBonus, 0.15f, 0.25f, 0.35f),
                CreateRelic("relic_iron_will", "Demir İrade", "Erken blokta alınan can kaybını %25 / %40 / %55 azaltır.", RelicModifierType.BlockChipReduction, 0.25f, 0.40f, 0.55f),
                CreateRelic("relic_ash_step", "Kül Adımı", "Kusursuz kaçınma sonrası ilk saldırı +%25 / +%40 / +%60 hasar verir.", RelicModifierType.PostDodgeAttackBonus, 0.25f, 0.40f, 0.60f),
                CreateRelic("relic_wide_flask", "Geniş Matara", "Ocak Matarası kapasitesini +1 / +1 / +2 artırır.", RelicModifierType.MaxFlaskCharges, 1f, 1f, 2f),
                CreateRelic("relic_ember_nectar", "Kor Özütü", "Ocak Matarası iyileştirmesini +%20 / +%35 / +%55 artırır.", RelicModifierType.FlaskHealBonus, 0.20f, 0.35f, 0.55f),
                CreateRelic("relic_execution_spark", "İnfaz Kıvılcımı", "Her Mühür Kırma İnfazında +12 / +20 / +30 Can yeniler.", RelicModifierType.DeathblowHeal, 12f, 20f, 30f),
                CreateRelic("relic_unyielding_stance", "Sarsılmaz Duruş", "Oyuncu maksimum dengesini +%20 / +%35 / +%50 artırır.", RelicModifierType.MaxPlayerPostureBonus, 0.20f, 0.35f, 0.50f),
                CreateRelic("relic_sin_echo", "Günah Yankısı", "Günah Yeteneği bar dolum hızını +%20 / +%35 / +%50 artırır.", RelicModifierType.SinArtGaugeGainBonus, 0.20f, 0.35f, 0.50f)
            };

            // 5. Permanent Wrath Sin Power ("Öfke Mührü" + "Kızıl Patlama")
            var wrathPower = ScriptableObject.CreateInstance<SinPowerData>();
            wrathPower.sinId = SinId.Wrath;
            wrathPower.powerName = "Öfke Mührü";
            wrathPower.loreText = "Zincirlerini kıran kor, savuşturulan her darbede rakibin duruşunu yakar.";
            wrathPower.passiveValue = 8f;
            wrathPower.activeArtName = "Kızıl Patlama";
            wrathPower.activeArtDescription = "Sol ve Sağ yarıya aynı anda basılı tutulduğunda ağır duruş kıran alevli şok darbesi vurur.";
            wrathPower.activeArtDamage = 80f;
            wrathPower.activeArtPostureDamage = 52f;
            wrathPower = SaveAsset(wrathPower, $"{DataRoot}/SinPowers/SinPower_Wrath.asset");

            // 6. Chapter 1: Wrath SinChapterData
            var chapter = ScriptableObject.CreateInstance<SinChapterData>();
            chapter.sinId = SinId.Wrath;
            chapter.chapterName = "Bölüm I — Öfke (Wrath)";
            chapter.chapterIntroLore = "İlk Ocak öfkeyle çatladı. 20 aşamayı aş, Demir Gardiyan'ı devir ve Kızıl Oni'yi mühürle.";
            chapter.normalEnemies = new[] { pSwordsman, pSpearman, pReaper, pAxeman };
            chapter.miniBossProfile = pMiniBoss;
            chapter.mainBossProfile = pMainBoss;
            chapter.rewardSinPower = wrathPower;
            chapter.relicPool = relics;
            chapter.playerPrefab = playerPrefab;
            chapter = SaveAsset(chapter, $"{DataRoot}/Chapters/Chapter_Wrath.asset");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return chapter;
        }

        private static AttackMoveData CreateMove(string id, string name, AttackCategory cat, float dmg, float posture, float windup, float recover)
        {
            var m = ScriptableObject.CreateInstance<AttackMoveData>();
            m.moveId = id;
            m.displayName = name;
            m.attackCategory = cat;
            m.damage = dmg;
            m.postureDamage = posture;
            m.windupDuration = windup;
            m.recoveryDuration = recover;
            m.deflectWindowDuration = 0.18f;
            m.telegraphStartNorm = 0.15f;
            m.deflectWindowStartNorm = 0.62f;
            m.impactTimeNorm = 0.86f;
            return SaveAsset(m, $"{DataRoot}/Moves/{id}.asset");
        }

        private static EnemyProfile CreateEnemyProfile(string id, string name, string quote, bool isBoss, bool isMiniBoss, GameObject prefab, float scale, BossPhaseData[] phases)
        {
            var p = ScriptableObject.CreateInstance<EnemyProfile>();
            p.archetypeId = id;
            p.displayName = name;
            p.loreQuote = quote;
            p.isBoss = isBoss;
            p.isMiniBoss = isMiniBoss;
            p.characterPrefab = prefab;
            p.characterScale = scale;
            p.phases = phases;
            return SaveAsset(p, $"{DataRoot}/Enemies/Enemy_{id}.asset");
        }

        private static BossPhaseData MakePhase(string name, float hp, float posture, float decay, float aggr, string quote, ComboChain[] chains)
        {
            return new BossPhaseData
            {
                phaseName = name,
                phaseMaxHp = hp,
                phaseMaxPosture = posture,
                basePostureDecayPerSecond = decay,
                aggressionRate = aggr,
                phaseTransitionQuote = quote,
                comboChains = chains
            };
        }

        private static ComboChain MakeChain(string name, float recover, params AttackMoveData[] steps)
        {
            return new ComboChain { chainName = name, recoverAfterChain = recover, steps = steps };
        }

        private static RelicData CreateRelic(string id, string name, string desc, RelicModifierType type, float t1, float t2, float t3)
        {
            var r = ScriptableObject.CreateInstance<RelicData>();
            r.relicId = id;
            r.displayName = name;
            r.description = desc;
            r.modifierType = type;
            r.tierValues = new[] { t1, t2, t3 };
            return SaveAsset(r, $"{DataRoot}/Relics/{id}.asset");
        }

        private static T SaveAsset<T>(T asset, string path) where T : Object
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
