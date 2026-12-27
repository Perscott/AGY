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
    /// Generates all ScriptableObjects, stylized 3D character prefabs, all 4 scenes,
    /// Landscape Android 60 FPS settings, and Android APK build command.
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
            string sHub = BuildSanctuaryScene();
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
            Debug.Log("[Seven Embers] Bölüm I (Öfke) dikey dilimi başarıyla kuruldu! Play'e basıp oynayabilir veya 'Seven Embers -> 3. Build Android APK' ile APK alabilirsin.");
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
            // Ensure Android build target is active in headless Linux CI containers
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            EditorUserBuildSettings.buildAppBundle = false;

            // Always build fresh Wrath assets, 3D character prefabs, and all 4 scenes before packaging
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

        private static string BuildSanctuaryScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var canvas = CreateUiCanvas();
            var ui = canvas.gameObject.AddComponent<SanctuaryUI>();

            var panel = CreatePanel(canvas.transform, "Backdrop", new Color(0.05f, 0.04f, 0.07f, 1f));
            ui.titleText = CreateText(panel.transform, "Title", "SEVEN EMBERS — İLK OCAK", 36, new Vector2(0f, 140f), new Vector2(820f, 70f), new Color(1f, 0.85f, 0.55f));
            ui.permanentPowersText = CreateText(panel.transform, "Powers", "Kalıcı Günah Mühürleri yükleniyor...", 20, new Vector2(0f, 35f), new Vector2(860f, 110f), new Color(0.88f, 0.85f, 0.82f));
            ui.enterWrathButton = CreateButton(panel.transform, "BtnWrathGate", "BÖLÜM I: ÖFKE KAPISINA GİR (20 AŞAMA)", new Vector2(0f, -110f), new Vector2(540f, 84f), new Color(0.74f, 0.16f, 0.16f));

            string path = $"{SceneDir}/Hub_Sanctuary.unity";
            EditorSceneManager.SaveScene(scene, path);
            return path;
        }

        private static string BuildMapScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var canvas = CreateUiCanvas();
            var mapUi = canvas.gameObject.AddComponent<MapUI>();

            var bg = CreatePanel(canvas.transform, "Backdrop", new Color(0.06f, 0.05f, 0.09f, 1f));
            mapUi.headerText = CreateText(bg.transform, "Header", "Bölüm I: Öfke — Aşama 1 / 20", 30, new Vector2(0f, 200f), new Vector2(860f, 55f), new Color(1f, 0.84f, 0.52f));
            mapUi.statusText = CreateText(bg.transform, "Status", "Can: 100/100 | Matara: 2/2", 20, new Vector2(0f, 145f), new Vector2(860f, 40f), new Color(0.80f, 0.84f, 0.90f));

            var choicesGo = new GameObject("ChoicesRow");
            choicesGo.transform.SetParent(bg.transform, false);
            var hlg = choicesGo.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 28f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            var crt = choicesGo.GetComponent<RectTransform>();
            crt.anchoredPosition = new Vector2(0f, 0f);
            crt.sizeDelta = new Vector2(900f, 160f);
            mapUi.choicesContainer = choicesGo.transform;

            mapUi.retreatToHubButton = CreateButton(bg.transform, "BtnHub", "İlk Ocak'a Dön", new Vector2(0f, -200f), new Vector2(260f, 56f), new Color(0.22f, 0.20f, 0.28f));

            // Rest Sanctuary Modal
            var rest = CreatePanel(canvas.transform, "RestModal", new Color(0.05f, 0.05f, 0.08f, 0.94f));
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
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // 1. Dark Stone Ritual Arena + 6 Glowing Monolith Pillars
            var arenaRoot = new GameObject("WrathRitualArena");
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            floor.name = "ArenaStoneFloor";
            floor.transform.SetParent(arenaRoot.transform, false);
            floor.transform.position = new Vector3(0f, -0.25f, 0f);
            floor.transform.localScale = new Vector3(16f, 0.5f, 12f);

            for (int i = 0; i < 6; i++)
            {
                float ang = (i / 5f) * Mathf.PI + 0.15f;
                var pillar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                pillar.name = $"MonolithPillar_{i}";
                pillar.transform.SetParent(arenaRoot.transform, false);
                pillar.transform.position = new Vector3(Mathf.Cos(ang) * 7.2f, 2.4f, Mathf.Sin(ang) * 5.2f);
                pillar.transform.localScale = new Vector3(0.9f, 4.8f, 0.9f);
            }

            // 2. Locked 3/4 Landscape Camera
            var mainCam = Camera.main;
            if (mainCam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                mainCam = camGo.AddComponent<Camera>();
            }
            mainCam.clearFlags = CameraClearFlags.SolidColor;
            mainCam.backgroundColor = new Color(0.05f, 0.04f, 0.08f, 1f);
            var camRig = mainCam.gameObject.AddComponent<CameraRigController>();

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

            hud.bossNameText = CreateText(canvas.transform, "BossName", "ÖFKE — KIZIL ONİ", 24, new Vector2(0f, 225f), new Vector2(680f, 36f), new Color(1f, 0.90f, 0.72f));
            hud.bossHpSlider = CreateBarSlider(canvas.transform, "BossHpBar", new Vector2(0f, 192f), new Vector2(560f, 18f), new Color(0.84f, 0.18f, 0.16f));
            hud.bossPostureSlider = CreateBarSlider(canvas.transform, "BossPostureBar", new Vector2(0f, 170f), new Vector2(460f, 12f), new Color(0.98f, 0.78f, 0.22f));

            // 2 Sekiro Phase Orbs next to Boss HP
            hud.phaseOrbImages = new Image[2];
            for (int i = 0; i < 2; i++)
            {
                var orbGo = new GameObject("PhaseOrb_" + i);
                orbGo.transform.SetParent(canvas.transform, false);
                var img = orbGo.AddComponent<Image>();
                img.color = new Color(0.95f, 0.25f, 0.18f, 1f);
                var rt = orbGo.GetComponent<RectTransform>();
                rt.anchoredPosition = new Vector2(-310f - i * 30f, 192f);
                rt.sizeDelta = new Vector2(20f, 20f);
                hud.phaseOrbImages[i] = img;
            }

            // Player HUD (Bottom-Left)
            hud.playerHpSlider = CreateBarSlider(canvas.transform, "PlayerHpBar", new Vector2(-280f, -195f), new Vector2(280f, 18f), new Color(0.18f, 0.76f, 0.45f));
            hud.playerHpText = CreateText(canvas.transform, "PlayerHpText", "100 / 100", 16, new Vector2(-280f, -172f), new Vector2(200f, 24f), Color.white);
            hud.playerPostureSlider = CreateBarSlider(canvas.transform, "PlayerPostureBar", new Vector2(-280f, -216f), new Vector2(280f, 10f), new Color(0.32f, 0.74f, 0.98f));

            // Safe-Zone Flask Button (Bottom-Center, outside Left/Right tap halves)
            hud.flaskButton = CreateButton(canvas.transform, "BtnFlask", "Matara (2)", new Vector2(0f, -200f), new Vector2(140f, 52f), new Color(0.55f, 0.28f, 0.10f));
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
            hud.calloutTitle = CreateText(canvas.transform, "CalloutTitle", "", 30, new Vector2(0f, 95f), new Vector2(780f, 44f), Color.white);
            hud.calloutSub = CreateText(canvas.transform, "CalloutSub", "", 18, new Vector2(0f, 56f), new Vector2(780f, 32f), new Color(1f, 0.88f, 0.65f));

            // Subtle translucent corner hints (non-blocking)
            CreateText(canvas.transform, "HintLeft", "SOL EKRAN: DEFLECT / BLOK  |  4 YÖN SWIPE: KAÇINMA", 13, new Vector2(-240f, -242f), new Vector2(420f, 22f), new Color(1f, 1f, 1f, 0.45f));
            CreateText(canvas.transform, "HintRight", "SAĞ EKRAN: SALDIR / İNFAZ", 13, new Vector2(260f, -242f), new Vector2(360f, 22f), new Color(1f, 1f, 1f, 0.45f));

            // Relic Picker Modal
            var relicPanel = CreatePanel(canvas.transform, "RelicPickerModal", new Color(0.05f, 0.04f, 0.08f, 0.94f));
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
            CreateText(go.transform, "Label", label, 18, Vector2.zero, size, Color.white);
            return btn;
        }

        private static Slider CreateBarSlider(Transform parent, string name, Vector2 pos, Vector2 size, Color fillColor)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var bg = go.AddComponent<Image>();
            bg.color = new Color(0.12f, 0.11f, 0.15f, 0.9f);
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
