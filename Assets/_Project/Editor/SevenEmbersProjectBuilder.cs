using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using SevenEmbers.Unity;

namespace SevenEmbers.Editor
{
    /// <summary>
    /// One-click Unity Editor & GameCI batchmode builder for Seven Embers Chapter 1 (Wrath):
    /// Generates all ScriptableObjects, articulated 3D character prefabs, dark-fantasy lit scenes
    /// (live 3D Campfire Main Menu, 20-Stage Map, Ritual Arena), Landscape Android 60 FPS settings,
    /// and Android APK build command.
    /// </summary>
    public static class SevenEmbersProjectBuilder
    {
        private const string SceneDir = "Assets/_Project/Scenes";

        [MenuItem("Seven Embers/1. Build Wrath Vertical Slice (Assets, Characters & Scenes)")]
        public static void BuildWrathVerticalSlice()
        {
            Directory.CreateDirectory(SceneDir);
            ConfigureAndroidLandscapeSettings();

            var wrathChapter = WrathAssetFactory.BuildAllWrathAssets();

            string sBootstrap = BuildBootstrapScene(wrathChapter);
            string sHub = BuildSanctuaryScene(wrathChapter);
            string sMap = BuildMapScene();
            string sArena = BuildArenaScene();

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(sBootstrap, true),
                new EditorBuildSettingsScene(sHub, true),
                new EditorBuildSettingsScene(sMap, true),
                new EditorBuildSettingsScene(sArena, true)
            };

            EditorSceneManager.OpenScene(sBootstrap);
            AssetDatabase.SaveAssets();
            Debug.Log("[Seven Embers] Bölüm I (Öfke) dikey dilimi başarıyla kuruldu!");
        }

        [MenuItem("Seven Embers/2. Configure Android Landscape Settings")]
        public static void ConfigureAndroidLandscapeSettings()
        {
            PlayerSettings.companyName = "Perscott";
            PlayerSettings.productName = "Seven Embers";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.perscott.sevenembers");
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        }

        [MenuItem("Seven Embers/3. Build Android APK")]
        public static void BuildAndroidApk()
        {
            BuildAndroidApkInternal("Builds/Android/SevenEmbers_Wrath.apk", exitOnFailure: false);
        }

        /// <summary>
        /// Entry point called by GameCI (game-ci/unity-builder@v4) in GitHub Actions.
        /// Generates all Wrath scenes/prefabs/assets on the fly, switches target to Android,
        /// and writes the APK into build/Android/SevenEmbers_Wrath.apk.
        /// </summary>
        public static void BuildAndroidApkForCI()
        {
            BuildAndroidApkInternal("build/Android/SevenEmbers_Wrath.apk", exitOnFailure: true);
        }

        private static void BuildAndroidApkInternal(string outputApkPath, bool exitOnFailure)
        {
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            EditorUserBuildSettings.buildAppBundle = false;

            BuildWrathVerticalSlice();

            string dir = Path.GetDirectoryName(outputApkPath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            string[] scenes =
            {
                $"{SceneDir}/Bootstrap.unity",
                $"{SceneDir}/Hub_Sanctuary.unity",
                $"{SceneDir}/Map_Expedition.unity",
                $"{SceneDir}/Arena_Combat.unity"
            };
            var opts = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outputApkPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(opts);
            if (report == null || report.summary.result != BuildResult.Succeeded)
            {
                Debug.LogError("[Seven Embers] Android APK build failed!");
                if (exitOnFailure) EditorApplication.Exit(1);
                return;
            }
            Debug.Log("[Seven Embers] Android APK built successfully at: " + outputApkPath);
        }

        private static string BuildBootstrapScene(SinChapterData wrathChapter)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var go = new GameObject("GameSessionManager");
            var session = go.AddComponent<GameSessionManager>();
            session.wrathChapterData = wrathChapter;
            string path = $"{SceneDir}/Bootstrap.unity";
            EditorSceneManager.SaveScene(scene, path);
            return path;
        }

        private static string BuildSanctuaryScene(SinChapterData wrathChapter)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ApplyDarkFantasyAtmosphere(fogDensity: 0.042f);

            // Camera framing the 3D İlk Ocak Campfire & Ember Warrior on the left, menu cards cleanly on the right
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.04f, 0.03f, 0.06f, 1f);
            cam.fieldOfView = 42f;
            camGo.transform.position = new Vector3(1.1f, 2.75f, -6.8f);
            camGo.transform.LookAt(new Vector3(0.45f, 1.35f, 0.6f));

            // Dim cool moonlight directional light
            CreateLight("MoonLight", LightType.Directional, new Vector3(0f, 8f, -4f), new Vector3(34f, -25f, 0f), new Color(0.55f, 0.64f, 0.88f), 0.36f, 0f);

            // 3D Dark Stone Sanctuary Floor & First Campfire (İlk Ocak)
            var floorMat = StylizedCharacterPrefabFactory.GetOrCreateStandardMat("Mat_ArenaObsidianFloor", new Color(0.09f, 0.08f, 0.11f), 0.25f, 0.38f);
            var stoneMat = StylizedCharacterPrefabFactory.GetOrCreateStandardMat("Mat_ArenaBasaltPillar", new Color(0.14f, 0.13f, 0.17f), 0.20f, 0.32f);
            var woodMat = StylizedCharacterPrefabFactory.GetOrCreateStandardMat("Mat_CharredWood", new Color(0.16f, 0.10f, 0.07f), 0.05f, 0.20f);
            var emberMat = StylizedCharacterPrefabFactory.GetOrCreateStandardMat("Mat_CampfireFlame", new Color(1f, 0.44f, 0.12f), 0f, 0.5f, true, 2.8f);
            var goldEmberMat = StylizedCharacterPrefabFactory.GetOrCreateStandardMat("Mat_CampfireCore", new Color(1f, 0.80f, 0.28f), 0f, 0.6f, true, 3.2f);
            var runeMat = StylizedCharacterPrefabFactory.GetOrCreateStandardMat("Mat_ArenaEmberRune", new Color(0.95f, 0.30f, 0.12f), 0.2f, 0.5f, true, 1.85f);

            var hubRoot = new GameObject("FirstSanctuary3D");
            StylizedCharacterPrefabFactory.AddPart(hubRoot.transform, "SanctuaryFloor", PrimitiveType.Cylinder, new Vector3(0f, -0.25f, 0f), new Vector3(18f, 0.5f, 18f), floorMat);
            StylizedCharacterPrefabFactory.AddPart(hubRoot.transform, "InnerRuneRing", PrimitiveType.Cylinder, new Vector3(-1.35f, 0.01f, -0.2f), new Vector3(3.1f, 0.02f, 3.1f), runeMat);
            StylizedCharacterPrefabFactory.AddPart(hubRoot.transform, "InnerDarkDisk", PrimitiveType.Cylinder, new Vector3(-1.35f, 0.02f, -0.2f), new Vector3(2.85f, 0.02f, 2.85f), floorMat);

            // Campfire Hearth
            var fireGo = new GameObject("IlkOcak_Campfire");
            fireGo.transform.SetParent(hubRoot.transform, false);
            fireGo.transform.position = new Vector3(-1.35f, 0f, -0.2f);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI * 0.25f;
                StylizedCharacterPrefabFactory.AddPart(fireGo.transform, "HearthStone_" + i, PrimitiveType.Cube, new Vector3(Mathf.Cos(a) * 0.85f, 0.12f, Mathf.Sin(a) * 0.85f), new Vector3(0.38f, 0.24f, 0.34f), stoneMat);
            }
            var logA = StylizedCharacterPrefabFactory.AddPart(fireGo.transform, "LogA", PrimitiveType.Cylinder, new Vector3(0f, 0.14f, 0f), new Vector3(0.16f, 0.55f, 0.16f), woodMat);
            logA.transform.localRotation = Quaternion.Euler(0f, 30f, 78f);
            var logB = StylizedCharacterPrefabFactory.AddPart(fireGo.transform, "LogB", PrimitiveType.Cylinder, new Vector3(0f, 0.16f, 0f), new Vector3(0.16f, 0.55f, 0.16f), woodMat);
            logB.transform.localRotation = Quaternion.Euler(0f, -35f, -78f);
            StylizedCharacterPrefabFactory.AddPart(fireGo.transform, "EmberBed", PrimitiveType.Cylinder, new Vector3(0f, 0.08f, 0f), new Vector3(0.95f, 0.08f, 0.95f), emberMat);

            var flamePivot = new GameObject("FlameCore");
            flamePivot.transform.SetParent(fireGo.transform, false);
            flamePivot.transform.localPosition = new Vector3(0f, 0.32f, 0f);
            StylizedCharacterPrefabFactory.AddPart(flamePivot.transform, "OuterFlame", PrimitiveType.Cube, new Vector3(0f, 0.24f, 0f), new Vector3(0.38f, 0.68f, 0.38f), emberMat);
            StylizedCharacterPrefabFactory.AddPart(flamePivot.transform, "InnerFlame", PrimitiveType.Cube, new Vector3(0f, 0.16f, 0f), new Vector3(0.22f, 0.45f, 0.22f), goldEmberMat);
            // Coiled sword planted into the bonfire!
            var bonfireSword = StylizedCharacterPrefabFactory.AddPart(fireGo.transform, "BonfireBlade", PrimitiveType.Cube, new Vector3(0.05f, 0.72f, 0f), new Vector3(0.06f, 1.35f, 0.12f), goldEmberMat);
            bonfireSword.transform.localRotation = Quaternion.Euler(0f, 0f, -12f);

            var fireLight = CreateLight("CampfireLight", LightType.Point, new Vector3(-1.35f, 1.45f, -0.2f), Vector3.zero, new Color(1f, 0.50f, 0.16f), 3.4f, 12f);
            var flicker = fireGo.AddComponent<CampfireFlicker>();
            flicker.fireLight = fireLight;
            flicker.flameCore = flamePivot.transform;
            flicker.baseIntensity = 3.4f;

            // Distant Dark Stone Torii Archway + Towering Wrath Boss Silhouette in the fog
            BuildObsidianGateArch(hubRoot.transform, new Vector3(-1.4f, 0f, 5.2f), stoneMat, runeMat);
            CreateLight("GateCrimsonGlow", LightType.Point, new Vector3(-1.4f, 2.8f, 4.4f), Vector3.zero, new Color(1f, 0.22f, 0.14f), 2.4f, 9f);

            // Live 3D Ember Warrior standing beside the campfire (decorative idle only)
            if (wrathChapter != null && wrathChapter.playerPrefab != null)
            {
                var heroDisplay = Object.Instantiate(wrathChapter.playerPrefab, new Vector3(-2.75f, 0f, -0.65f), Quaternion.Euler(0f, 25f, 0f));
                heroDisplay.name = "Hero_Display";
                var fc = heroDisplay.GetComponent<FighterController>();
                if (fc != null) fc.enabled = false;
            }

            // Distant Wrath Boss silhouette looming under the obsidian gate
            var bossProfile = wrathChapter != null ? wrathChapter.FindEnemyProfile(SevenEmbers.Core.ExpeditionMapGenerator.WrathMainBoss) : null;
            if (bossProfile != null && bossProfile.characterPrefab != null)
            {
                var bossDisplay = Object.Instantiate(bossProfile.characterPrefab, new Vector3(-1.35f, 0f, 4.6f), Quaternion.Euler(0f, -80f, 0f));
                bossDisplay.name = "WrathBoss_Silhouette";
                var eb = bossDisplay.GetComponent<EnemyBrain>();
                if (eb != null) eb.enabled = false;
                var bp = bossDisplay.GetComponent<BossPhaseController>();
                if (bp != null) bp.enabled = false;
            }

            // Sleek Dark-Fantasy UI Overlay over the live 3D Campfire
            var canvas = CreateUiCanvas();
            var ui = canvas.gameObject.AddComponent<SanctuaryUI>();

            // Top Banner (translucent dark obsidian)
            var topBar = CreateBox(canvas.transform, "TopBanner", new Vector2(0f, 212f), new Vector2(1220f, 94f), new Color(0.05f, 0.04f, 0.08f, 0.78f));
            ui.titleText = CreateText(topBar.transform, "Title", "SEVEN EMBERS — YEDİ OCAK", 32, new Vector2(0f, 18f), new Vector2(900f, 42f), new Color(1f, 0.85f, 0.50f));
            ui.subtitleText = CreateText(topBar.transform, "Subtitle", "Karanlık yutar. Sadece çelik ve zamanlama hayatta tutar.", 15, new Vector2(0f, -12f), new Vector2(860f, 24f), new Color(0.84f, 0.78f, 0.72f));
            ui.sinGatesStripText = CreateText(topBar.transform, "SinGatesStrip", "[▶ I. ÖFKE — AKTİF] · 🔒 II..VII", 14, new Vector2(0f, -34f), new Vector2(1180f, 22f), new Color(1f, 0.68f, 0.36f));

            // Right-Side Action Card (keeps left 3D Campfire & Warrior fully visible!)
            var menuCard = CreateBox(canvas.transform, "MenuCard", new Vector2(315f, -10f), new Vector2(540f, 316f), new Color(0.06f, 0.05f, 0.09f, 0.84f));
            ui.enterWrathButton = CreateButton(menuCard.transform, "BtnWrathGate", "⚔ BÖLÜM I: ÖFKE — 20 AŞAMALI SEFER", new Vector2(0f, 108f), new Vector2(490f, 64f), new Color(0.76f, 0.15f, 0.14f));
            CreateText(menuCard.transform, "QuickDuelHeader", "— HIZLI DÜELLO / PRATİK MODU —", 15, new Vector2(0f, 52f), new Vector2(460f, 24f), new Color(1f, 0.78f, 0.44f));
            ui.quickDuelStage1Button = CreateButton(menuCard.transform, "BtnDuel1", "1. Aşama: Kızıl Kılıççı (Normal)", new Vector2(0f, 12f), new Vector2(490f, 44f), new Color(0.24f, 0.18f, 0.28f));
            ui.quickDuelMiniBossButton = CreateButton(menuCard.transform, "BtnDuel10", "10. Aşama: Demir Gardiyan (Mini-Boss)", new Vector2(0f, -40f), new Vector2(490f, 44f), new Color(0.46f, 0.18f, 0.18f));
            ui.quickDuelBossButton = CreateButton(menuCard.transform, "BtnDuel20", "20. Aşama: ÖFKE — Kızıl Oni (2 Faz Boss)", new Vector2(0f, -92f), new Vector2(490f, 44f), new Color(0.58f, 0.12f, 0.16f));
            ui.controlsGuideButton = CreateButton(menuCard.transform, "BtnGuide", "📖 KONTROL & SAVAŞ REHBERİ", new Vector2(0f, -138f), new Vector2(320f, 34f), new Color(0.18f, 0.24f, 0.34f));

            // Bottom Permanent Sin Seals Bar
            var bottomBar = CreateBox(canvas.transform, "BottomSealsBar", new Vector2(0f, -216f), new Vector2(1220f, 68f), new Color(0.05f, 0.04f, 0.08f, 0.80f));
            ui.permanentPowersText = CreateText(bottomBar.transform, "Powers", "Kalıcı Günah Mühürleri yükleniyor...", 16, Vector2.zero, new Vector2(1160f, 58f), new Color(0.92f, 0.88f, 0.82f));

            // Controls & Discipline Guide Modal
            var guideModal = CreatePanel(canvas.transform, "ControlsGuideModal", new Color(0.04f, 0.04f, 0.07f, 0.95f));
            CreateText(guideModal.transform, "GuideTitle", "SEVEN EMBERS — SAVAŞ DİSİPLİNİ & KONTROLLER", 28, new Vector2(0f, 190f), new Vector2(960f, 46f), new Color(1f, 0.82f, 0.38f));
            string guideBody =
                "• SOL EKRAN (0ms Anlık): Tam darbe anında bas → KUSURSUZ DEFLECT (düşman duruşunu kırar, karşı vuruş açar!). Basılı tut → Blok.\n" +
                "• SAĞ EKRAN: Saldırı / İnfaz. DİKKAT: Rastgele saldırı spam'larsan düşman bloklar ve 2. blokta KARŞI SALDIRIYA GEÇER!\n" +
                "• 4 YÖNLÜ SWIPE (Ekranın her yerinden kaydır — Kırmızı Tehlikeli Saldırılar için):\n" +
                "    ↑ YUKARI KAYDIR: Yerden süpürme saldırısının üstünden ZIPLA!\n" +
                "    ← veya → YANA KAYDIR: İleri saplama mızrağından YANA KAÇ!\n" +
                "    ↓ AŞAĞI KAYDIR: Ağır ezici darbeden GERİ KAÇ!\n" +
                "• İNFAZ (MÜHÜR KIRMA): Düşmanın sarı duruş barı dolunca diz çöker — SAĞ EKRANA DOKUN ve fazı anında bitir!\n" +
                "• OCAK MATARASI (Alt Orta): Can yeniler (0.7 sn savunmasız). SOL+SAĞ BASILI TUT: Öfke yenilince açılan Günah Yeteneği!";
            CreateText(guideModal.transform, "GuideBody", guideBody, 17, new Vector2(0f, 10f), new Vector2(1060f, 270f), new Color(0.92f, 0.90f, 0.88f));
            ui.closeControlsButton = CreateButton(guideModal.transform, "BtnCloseGuide", "ANLADIM — KAPAT", new Vector2(0f, -185f), new Vector2(280f, 54f), new Color(0.72f, 0.18f, 0.16f));
            guideModal.SetActive(false);
            ui.controlsModal = guideModal;

            string path = $"{SceneDir}/Hub_Sanctuary.unity";
            EditorSceneManager.SaveScene(scene, path);
            return path;
        }

        private static string BuildMapScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.04f, 0.08f, 1f);

            var canvas = CreateUiCanvas();
            var mapUi = canvas.gameObject.AddComponent<MapUI>();

            var bg = CreatePanel(canvas.transform, "Backdrop", new Color(0.06f, 0.05f, 0.09f, 1f));
            mapUi.headerText = CreateText(bg.transform, "Header", "Bölüm I: Öfke — Aşama 1 / 20", 30, new Vector2(0f, 212f), new Vector2(960f, 48f), new Color(1f, 0.84f, 0.52f));
            mapUi.stageStripText = CreateText(bg.transform, "StageStrip", "[●1] - 2 - ... - ⚔10 - ... - ☠20", 15, new Vector2(0f, 164f), new Vector2(1200f, 34f), new Color(1f, 0.66f, 0.34f));
            mapUi.statusText = CreateText(bg.transform, "Status", "Can: 100/100 | Matara: 2/2", 19, new Vector2(0f, 122f), new Vector2(900f, 36f), new Color(0.84f, 0.88f, 0.94f));

            var choicesGo = new GameObject("ChoicesRow");
            choicesGo.transform.SetParent(bg.transform, false);
            var hlg = choicesGo.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 28f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            var crt = choicesGo.GetComponent<RectTransform>();
            crt.anchoredPosition = new Vector2(0f, -15f);
            crt.sizeDelta = new Vector2(960f, 170f);
            mapUi.choicesContainer = choicesGo.transform;

            mapUi.retreatToHubButton = CreateButton(bg.transform, "BtnHub", "◀ İlk Ocak'a Dön", new Vector2(0f, -205f), new Vector2(260f, 54f), new Color(0.22f, 0.20f, 0.28f));

            // Rest Sanctuary Modal
            var rest = CreatePanel(canvas.transform, "RestModal", new Color(0.05f, 0.05f, 0.08f, 0.95f));
            CreateText(rest.transform, "RestTitle", "SÖNÜK OCAK — BİR SEÇİM YAP", 28, new Vector2(0f, 110f), new Vector2(720f, 50f), new Color(1f, 0.78f, 0.35f));
            mapUi.restHealButton = CreateButton(rest.transform, "BtnRestHeal", "DİNLEN (+%50 Can & Matara Doldur)", new Vector2(-210f, -20f), new Vector2(360f, 84f), new Color(0.16f, 0.44f, 0.32f));
            mapUi.restUpgradeButton = CreateButton(rest.transform, "BtnRestUpgrade", "YADİGÂR YÜKSELT (+Matara Doldur)", new Vector2(210f, -20f), new Vector2(360f, 84f), new Color(0.56f, 0.30f, 0.12f));
            rest.SetActive(false);
            mapUi.restModal = rest;

            string path = $"{SceneDir}/Map_Expedition.unity";
            EditorSceneManager.SaveScene(scene, path);
            return path;
        }

        private static string BuildArenaScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ApplyDarkFantasyAtmosphere(fogDensity: 0.036f);

            // 1. Dark Obsidian Ritual Arena + Glowing Ember Rune Rings + 6 Basalt Monolith Pillars + Obsidian Gate
            var floorMat = StylizedCharacterPrefabFactory.GetOrCreateStandardMat("Mat_ArenaObsidianFloor", new Color(0.08f, 0.08f, 0.11f), 0.28f, 0.42f);
            var rimMat = StylizedCharacterPrefabFactory.GetOrCreateStandardMat("Mat_ArenaBasaltRim", new Color(0.14f, 0.13f, 0.17f), 0.32f, 0.38f);
            var pillarMat = StylizedCharacterPrefabFactory.GetOrCreateStandardMat("Mat_ArenaBasaltPillar", new Color(0.13f, 0.12f, 0.16f), 0.25f, 0.35f);
            var runeMat = StylizedCharacterPrefabFactory.GetOrCreateStandardMat("Mat_ArenaEmberRune", new Color(0.95f, 0.30f, 0.12f), 0.15f, 0.5f, true, 1.95f);
            var brazierMat = StylizedCharacterPrefabFactory.GetOrCreateStandardMat("Mat_BrazierFlame", new Color(1f, 0.58f, 0.16f), 0f, 0.6f, true, 2.8f);

            var arenaRoot = new GameObject("WrathRitualArena");
            StylizedCharacterPrefabFactory.AddPart(arenaRoot.transform, "ArenaStoneFloor", PrimitiveType.Cylinder, new Vector3(0f, -0.28f, 0f), new Vector3(18f, 0.56f, 14f), floorMat);
            StylizedCharacterPrefabFactory.AddPart(arenaRoot.transform, "ArenaOuterStep", PrimitiveType.Cylinder, new Vector3(0f, -0.45f, 0f), new Vector3(20.5f, 0.50f, 16.5f), rimMat);

            // Concentric glowing ember ritual floor inlays (gives rich contrast & clear combat spacing!)
            StylizedCharacterPrefabFactory.AddPart(arenaRoot.transform, "EmberRingOuter", PrimitiveType.Cylinder, new Vector3(0f, 0.005f, 0f), new Vector3(9.4f, 0.01f, 7.2f), runeMat);
            StylizedCharacterPrefabFactory.AddPart(arenaRoot.transform, "FloorMaskOuter", PrimitiveType.Cylinder, new Vector3(0f, 0.012f, 0f), new Vector3(9.05f, 0.01f, 6.85f), floorMat);
            StylizedCharacterPrefabFactory.AddPart(arenaRoot.transform, "EmberRingInner", PrimitiveType.Cylinder, new Vector3(0f, 0.018f, 0f), new Vector3(4.6f, 0.01f, 3.6f), runeMat);
            StylizedCharacterPrefabFactory.AddPart(arenaRoot.transform, "FloorMaskInner", PrimitiveType.Cylinder, new Vector3(0f, 0.024f, 0f), new Vector3(4.35f, 0.01f, 3.35f), floorMat);

            // 6 Dark Basalt Monoliths with glowing amber rune strips & fire braziers
            for (int i = 0; i < 6; i++)
            {
                float ang = (i / 5f) * Mathf.PI + 0.12f;
                Vector3 basePos = new Vector3(Mathf.Cos(ang) * 7.6f, 0f, Mathf.Sin(ang) * 5.6f);
                var pGo = new GameObject($"MonolithPillar_{i}");
                pGo.transform.SetParent(arenaRoot.transform, false);
                pGo.transform.position = basePos;
                StylizedCharacterPrefabFactory.AddPart(pGo.transform, "BasePlinth", PrimitiveType.Cube, new Vector3(0f, 0.35f, 0f), new Vector3(1.35f, 0.70f, 1.35f), rimMat);
                StylizedCharacterPrefabFactory.AddPart(pGo.transform, "Shaft", PrimitiveType.Cube, new Vector3(0f, 2.55f, 0f), new Vector3(0.92f, 4.10f, 0.92f), pillarMat);
                StylizedCharacterPrefabFactory.AddPart(pGo.transform, "RuneBand", PrimitiveType.Cube, new Vector3(0f, 2.60f, 0f), new Vector3(0.98f, 0.24f, 0.98f), runeMat);
                StylizedCharacterPrefabFactory.AddPart(pGo.transform, "BrazierCap", PrimitiveType.Cube, new Vector3(0f, 4.72f, 0f), new Vector3(1.18f, 0.28f, 1.18f), rimMat);
                StylizedCharacterPrefabFactory.AddPart(pGo.transform, "BrazierFire", PrimitiveType.Cube, new Vector3(0f, 5.05f, 0f), new Vector3(0.42f, 0.45f, 0.42f), brazierMat);
            }

            // Distant Dark Obsidian Gate behind the arena
            BuildObsidianGateArch(arenaRoot.transform, new Vector3(0f, 0f, 6.8f), pillarMat, runeMat);

            // Dramatic Dark-Fantasy 3-Point Lighting (NOT blinding white!)
            CreateLight("ArenaMoonlight", LightType.Directional, new Vector3(0f, 10f, -5f), new Vector3(38f, -18f, 0f), new Color(0.60f, 0.68f, 0.92f), 0.44f, 0f);
            CreateLight("ArenaEmberKeyLight", LightType.Point, new Vector3(0f, 4.4f, -1.5f), Vector3.zero, new Color(1f, 0.48f, 0.20f), 2.9f, 16f);
            CreateLight("ArenaBackCrimsonRim", LightType.Point, new Vector3(0.8f, 3.2f, 5.0f), Vector3.zero, new Color(1f, 0.20f, 0.14f), 2.4f, 13f);

            // 2. Locked 3/4 Landscape Camera
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var mainCam = camGo.AddComponent<Camera>();
            mainCam.clearFlags = CameraClearFlags.SolidColor;
            mainCam.backgroundColor = new Color(0.05f, 0.04f, 0.07f, 1f);
            var camRig = camGo.AddComponent<CameraRigController>();

            // 3. Input Router & Arena Controller
            var controllerGo = new GameObject("ArenaSceneController");
            var inputRouter = controllerGo.AddComponent<CombatInputRouter>();
            var arenaCtrl = controllerGo.AddComponent<ArenaSceneController>();
            arenaCtrl.inputRouter = inputRouter;
            arenaCtrl.cameraRig = camRig;

            // 4. Minimalist Landscape Combat HUD + Relic Picker
            var canvas = CreateUiCanvas();
            var hud = canvas.gameObject.AddComponent<CombatHUD>();
            arenaCtrl.hud = hud;

            // Top-Left Safe Menu Button + Top-Right Stage Badge
            hud.menuButton = CreateButton(canvas.transform, "BtnMenu", "◀ MENÜ", new Vector2(-555f, 224f), new Vector2(124f, 40f), new Color(0.16f, 0.15f, 0.22f, 0.88f));
            hud.stageInfoText = CreateText(canvas.transform, "StageInfo", "BÖLÜM I: ÖFKE", 15, new Vector2(490f, 224f), new Vector2(260f, 32f), new Color(1f, 0.78f, 0.46f));

            hud.bossNameText = CreateText(canvas.transform, "BossName", "ÖFKE — KIZIL ONİ", 23, new Vector2(0f, 228f), new Vector2(720f, 34f), new Color(1f, 0.90f, 0.72f));
            hud.bossHpSlider = CreateBarSlider(canvas.transform, "BossHpBar", new Vector2(0f, 196f), new Vector2(560f, 18f), new Color(0.84f, 0.18f, 0.16f));
            hud.bossPostureSlider = CreateBarSlider(canvas.transform, "BossPostureBar", new Vector2(0f, 174f), new Vector2(460f, 12f), new Color(0.98f, 0.78f, 0.22f));

            // 2 Sekiro Phase Orbs next to Boss HP
            hud.phaseOrbImages = new Image[2];
            for (int i = 0; i < 2; i++)
            {
                var orbGo = new GameObject("PhaseOrb_" + i);
                orbGo.transform.SetParent(canvas.transform, false);
                var img = orbGo.AddComponent<Image>();
                img.color = new Color(0.95f, 0.25f, 0.18f, 1f);
                var rt = orbGo.GetComponent<RectTransform>();
                rt.anchoredPosition = new Vector2(-310f - i * 30f, 196f);
                rt.sizeDelta = new Vector2(20f, 20f);
                hud.phaseOrbImages[i] = img;
            }

            // Player HUD (Bottom-Left)
            hud.playerHpSlider = CreateBarSlider(canvas.transform, "PlayerHpBar", new Vector2(-280f, -195f), new Vector2(280f, 18f), new Color(0.18f, 0.76f, 0.45f));
            hud.playerHpText = CreateText(canvas.transform, "PlayerHpText", "CAN: 100 / 100", 15, new Vector2(-280f, -172f), new Vector2(240f, 24f), Color.white);
            hud.playerPostureSlider = CreateBarSlider(canvas.transform, "PlayerPostureBar", new Vector2(-280f, -216f), new Vector2(280f, 10f), new Color(0.32f, 0.74f, 0.98f));

            // Safe-Zone Flask Button (Bottom-Center, outside Left/Right tap halves)
            hud.flaskButton = CreateButton(canvas.transform, "BtnFlask", "🔥 Matara (2)", new Vector2(0f, -200f), new Vector2(154f, 52f), new Color(0.58f, 0.26f, 0.10f));
            hud.flaskCountText = hud.flaskButton.GetComponentInChildren<Text>();

            // Sin Art Bar (Bottom-Right, hidden until Wrath is defeated!)
            var sinArtGo = new GameObject("SinArtPanel");
            sinArtGo.transform.SetParent(canvas.transform, false);
            var srt = sinArtGo.AddComponent<RectTransform>();
            srt.anchoredPosition = new Vector2(280f, -198f);
            srt.sizeDelta = new Vector2(280f, 52f);
            hud.sinArtPanel = sinArtGo;
            hud.sinArtSlider = CreateBarSlider(sinArtGo.transform, "SinArtBar", new Vector2(0f, -8f), new Vector2(260f, 14f), new Color(0.95f, 0.35f, 0.15f));
            hud.sinArtLabel = CreateText(sinArtGo.transform, "SinArtLabel", "Günah Yeteneği %0", 15, new Vector2(0f, 14f), new Vector2(260f, 24f), new Color(1f, 0.75f, 0.45f));

            // Center Callout
            hud.calloutTitle = CreateText(canvas.transform, "CalloutTitle", "", 30, new Vector2(0f, 105f), new Vector2(860f, 44f), Color.white);
            hud.calloutSub = CreateText(canvas.transform, "CalloutSub", "", 18, new Vector2(0f, 66f), new Vector2(860f, 32f), new Color(1f, 0.88f, 0.65f));

            // Subtle translucent corner hints (non-blocking)
            CreateText(canvas.transform, "HintLeft", "SOL EKRAN: DEFLECT / BLOK   |   4 YÖN SWIPE: KAÇINMA", 13, new Vector2(-240f, -244f), new Vector2(460f, 22f), new Color(1f, 1f, 1f, 0.55f));
            CreateText(canvas.transform, "HintRight", "SAĞ EKRAN: SALDIR / İNFAZ", 13, new Vector2(260f, -244f), new Vector2(360f, 22f), new Color(1f, 1f, 1f, 0.55f));

            // Relic Picker Modal
            var relicPanel = CreatePanel(canvas.transform, "RelicPickerModal", new Color(0.05f, 0.04f, 0.08f, 0.95f));
            CreateText(relicPanel.transform, "RelicHeader", "AŞAMA TEMİZLENDİ — BİR YADİGÂR SEÇ", 26, new Vector2(0f, 140f), new Vector2(760f, 46f), new Color(1f, 0.82f, 0.38f));
            var cardsGo = new GameObject("RelicCards");
            cardsGo.transform.SetParent(relicPanel.transform, false);
            var hlg = cardsGo.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 22f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            cardsGo.GetComponent<RectTransform>().sizeDelta = new Vector2(880f, 200f);
            var picker = relicPanel.AddComponent<RelicPickerUI>();
            picker.panelRoot = relicPanel;
            picker.cardsContainer = cardsGo.transform;
            relicPanel.SetActive(false);
            arenaCtrl.relicPicker = picker;

            string path = $"{SceneDir}/Arena_Combat.unity";
            EditorSceneManager.SaveScene(scene, path);
            return path;
        }

        private static void ApplyDarkFantasyAtmosphere(float fogDensity)
        {
            RenderSettings.ambientLight = new Color(0.14f, 0.12f, 0.17f, 1f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.05f, 0.04f, 0.07f, 1f);
            RenderSettings.fogDensity = fogDensity;
        }

        private static Light CreateLight(string name, LightType type, Vector3 pos, Vector3 eulerRot, Color color, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.position = pos;
            go.transform.localRotation = Quaternion.Euler(eulerRot.x, eulerRot.y, eulerRot.z);
            var l = go.AddComponent<Light>();
            l.type = type;
            l.color = color;
            l.intensity = intensity;
            if (range > 0f) l.range = range;
            return l;
        }

        private static void BuildObsidianGateArch(Transform parent, Vector3 pos, Material stoneMat, Material runeMat)
        {
            var gate = new GameObject("ObsidianSinGate");
            gate.transform.SetParent(parent, false);
            gate.transform.position = pos;
            StylizedCharacterPrefabFactory.AddPart(gate.transform, "GateColL", PrimitiveType.Cube, new Vector3(-2.6f, 2.8f, 0f), new Vector3(0.85f, 5.6f, 0.85f), stoneMat);
            StylizedCharacterPrefabFactory.AddPart(gate.transform, "GateColR", PrimitiveType.Cube, new Vector3(2.6f, 2.8f, 0f), new Vector3(0.85f, 5.6f, 0.85f), stoneMat);
            StylizedCharacterPrefabFactory.AddPart(gate.transform, "GateBeamTop", PrimitiveType.Cube, new Vector3(0f, 5.5f, 0f), new Vector3(6.8f, 0.72f, 1.05f), stoneMat);
            StylizedCharacterPrefabFactory.AddPart(gate.transform, "GateBeamSub", PrimitiveType.Cube, new Vector3(0f, 4.7f, 0f), new Vector3(5.6f, 0.36f, 0.65f), stoneMat);
            StylizedCharacterPrefabFactory.AddPart(gate.transform, "GateRuneSeal", PrimitiveType.Cube, new Vector3(0f, 5.1f, -0.38f), new Vector3(1.1f, 0.55f, 0.14f), runeMat);
        }

        private static Canvas CreateUiCanvas()
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();

            var go = new GameObject("Canvas");
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 540f);
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        private static GameObject CreatePanel(Transform parent, string name, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return go;
        }

        private static GameObject CreateBox(Transform parent, string name, Vector2 pos, Vector2 size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return go;
        }

        private static Text CreateText(Transform parent, string name, string content, int fontSize, Vector2 pos, Vector2 size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var txt = go.AddComponent<Text>();
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.text = content;
            txt.fontSize = fontSize;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = color;
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return txt;
        }

        private static Button CreateButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            CreateText(go.transform, "Label", label, 17, Vector2.zero, size, Color.white);
            return btn;
        }

        private static Slider CreateBarSlider(Transform parent, string name, Vector2 pos, Vector2 size, Color fillColor)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var bg = go.AddComponent<Image>();
            bg.color = new Color(0.10f, 0.09f, 0.14f, 0.92f);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var fillArea = new GameObject("FillArea");
            fillArea.transform.SetParent(go.transform, false);
            var fart = fillArea.AddComponent<RectTransform>();
            fart.anchorMin = Vector2.zero;
            fart.anchorMax = Vector2.one;
            fart.offsetMin = Vector2.zero;
            fart.offsetMax = Vector2.zero;

            var fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(fillArea.transform, false);
            var fillImg = fillGo.AddComponent<Image>();
            fillImg.color = fillColor;
            var frt = fillGo.GetComponent<RectTransform>();
            frt.anchorMin = Vector2.zero;
            frt.anchorMax = Vector2.one;
            frt.offsetMin = Vector2.zero;
            frt.offsetMax = Vector2.zero;

            var slider = go.AddComponent<Slider>();
            slider.interactable = false;
            slider.fillRect = frt;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            return slider;
        }
    }
}
