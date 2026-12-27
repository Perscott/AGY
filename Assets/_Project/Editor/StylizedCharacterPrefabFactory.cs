using System.IO;
using UnityEditor;
using UnityEngine;
using SevenEmbers.Unity;

namespace SevenEmbers.Editor
{
    /// <summary>
    /// Builds articulated stylized 3D dark-fantasy character prefabs for Chapter 1 (Wrath)
    /// using Built-In Standard shaders (zero pink URP shaders), multi-part samurai/oni silhouettes,
    /// TrailRenderer slash arcs, and ProceduralCombatAnimator rigs.
    /// Every prefab keeps visuals under "ModelRoot" for future 1-click Mixamo/Blender Humanoid swap.
    /// </summary>
    public static class StylizedCharacterPrefabFactory
    {
        private const string PrefabDir = "Assets/_Project/Prefabs/Characters";
        private const string MatDir = "Assets/_Project/Art/Materials";

        public static void EnsureFolders()
        {
            Directory.CreateDirectory(PrefabDir);
            Directory.CreateDirectory(MatDir);
        }

        public static Material GetOrCreateStandardMat(
            string matName,
            Color albedo,
            float metallic = 0.25f,
            float smoothness = 0.45f,
            bool emissive = false,
            float emissionIntensity = 1.6f)
        {
            EnsureFolders();
            string path = $"{MatDir}/{matName}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);

            Shader shader = Shader.Find("Standard") ?? Shader.Find("Legacy Shaders/Diffuse");
            Material mat;
            bool created = false;
            if (existing != null)
            {
                mat = existing;
                if (shader != null) mat.shader = shader;
            }
            else
            {
                mat = new Material(shader);
                created = true;
            }

            mat.color = albedo;
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Glossiness", smoothness);

            if (emissive)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", albedo * emissionIntensity);
            }
            else
            {
                mat.SetColor("_EmissionColor", Color.black);
            }

            if (created)
            {
                AssetDatabase.CreateAsset(mat, path);
            }
            return mat;
        }

        private static Material GetOrCreateTrailMat()
        {
            EnsureFolders();
            string path = $"{MatDir}/Mat_WeaponTrail.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Particles/Standard Unlit")
                ?? Shader.Find("Sprites/Default")
                ?? Shader.Find("Standard");
            Material mat;
            bool created = false;
            if (existing != null)
            {
                mat = existing;
                if (shader != null) mat.shader = shader;
            }
            else
            {
                mat = new Material(shader);
                created = true;
            }
            mat.color = Color.white;
            if (created) AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        public static GameObject CreatePlayerPrefab()
        {
            EnsureFolders();
            var root = new GameObject("Player_EmberWarrior");
            var fighter = root.AddComponent<FighterController>();
            var procAnim = root.AddComponent<ProceduralCombatAnimator>();
            procAnim.isEnemy = false;
            fighter.proceduralAnimator = procAnim;

            var model = new GameObject("ModelRoot");
            model.transform.SetParent(root.transform, false);
            // Player faces RIGHT (+X), so ModelRoot's local +Z points along +X
            model.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            fighter.modelRoot = model.transform;

            var robeMat = GetOrCreateStandardMat("Mat_PlayerRobe", new Color(0.11f, 0.11f, 0.16f), 0.12f, 0.35f);
            var armorMat = GetOrCreateStandardMat("Mat_PlayerArmor", new Color(0.22f, 0.22f, 0.28f), 0.55f, 0.62f);
            var scarfMat = GetOrCreateStandardMat("Mat_PlayerScarf", new Color(0.86f, 0.16f, 0.14f), 0.1f, 0.3f, true, 0.55f);
            var hatMat = GetOrCreateStandardMat("Mat_PlayerHat", new Color(0.26f, 0.20f, 0.15f), 0.15f, 0.32f);
            var hatRimMat = GetOrCreateStandardMat("Mat_PlayerHatRim", new Color(0.75f, 0.52f, 0.20f), 0.7f, 0.65f);
            var eyeMat = GetOrCreateStandardMat("Mat_PlayerEyes", new Color(0.95f, 0.92f, 0.78f), 0f, 0.8f, true, 2.2f);
            var bladeMat = GetOrCreateStandardMat("Mat_PlayerBlade", new Color(0.88f, 0.94f, 1.0f), 0.85f, 0.90f, true, 0.55f);
            var ringMat = GetOrCreateStandardMat("Mat_PlayerRing", new Color(0.32f, 0.82f, 1.0f), 0.2f, 0.5f, true, 1.1f);
            var shadowMat = GetOrCreateStandardMat("Mat_GroundShadow", new Color(0.03f, 0.03f, 0.04f), 0f, 0.05f);

            // Ground shadow + stance ring
            AddPart(root.transform, "GroundShadow", PrimitiveType.Cylinder, new Vector3(0f, 0.02f, 0f), new Vector3(1.15f, 0.02f, 1.15f), shadowMat);
            AddPart(root.transform, "StanceRing", PrimitiveType.Cylinder, new Vector3(0f, 0.01f, 0f), new Vector3(1.30f, 0.01f, 1.30f), ringMat);

            // Articulated Legs
            BuildArticulatedLegs(model.transform, robeMat, armorMat, out var lLeg, out var rLeg);
            procAnim.leftLegPivot = lLeg;
            procAnim.rightLegPivot = rLeg;

            // Torso Pivot
            var torso = CreatePivot(model.transform, "TorsoPivot", new Vector3(0f, 1.02f, 0f));
            procAnim.torsoPivot = torso;
            AddPart(torso, "WaistObi", PrimitiveType.Cube, new Vector3(0f, 0.08f, 0f), new Vector3(0.56f, 0.24f, 0.36f), scarfMat);
            AddPart(torso, "Cuirass", PrimitiveType.Cube, new Vector3(0f, 0.45f, 0f), new Vector3(0.62f, 0.62f, 0.38f), armorMat);
            AddPart(torso, "ChestPlates", PrimitiveType.Cube, new Vector3(0f, 0.48f, 0.06f), new Vector3(0.54f, 0.44f, 0.34f), robeMat);
            AddPart(torso, "ScarfCollar", PrimitiveType.Cylinder, new Vector3(0f, 0.78f, 0f), new Vector3(0.66f, 0.11f, 0.52f), scarfMat);
            AddPart(torso, "PauldronL", PrimitiveType.Cube, new Vector3(-0.40f, 0.66f, 0f), new Vector3(0.24f, 0.24f, 0.38f), armorMat);
            AddPart(torso, "PauldronR", PrimitiveType.Cube, new Vector3(0.40f, 0.66f, 0f), new Vector3(0.24f, 0.24f, 0.38f), armorMat);

            // Flowing Crimson Scarf / Cloak
            var cape = CreatePivot(torso, "CapePivot", new Vector3(0f, 0.72f, -0.20f));
            procAnim.capePivot = cape;
            AddPart(cape, "ScarfTailA", PrimitiveType.Cube, new Vector3(-0.10f, -0.42f, -0.08f), new Vector3(0.24f, 0.85f, 0.06f), scarfMat);
            AddPart(cape, "ScarfTailB", PrimitiveType.Cube, new Vector3(0.12f, -0.34f, -0.10f), new Vector3(0.16f, 0.68f, 0.05f), scarfMat);

            // Head Pivot + Conical Layered Ronin Kasa Hat
            var head = CreatePivot(torso, "HeadPivot", new Vector3(0f, 0.86f, 0f));
            procAnim.headPivot = head;
            AddPart(head, "HeadMask", PrimitiveType.Sphere, new Vector3(0f, 0.18f, 0f), new Vector3(0.38f, 0.40f, 0.38f), robeMat);
            AddPart(head, "EyeSlit", PrimitiveType.Cube, new Vector3(0f, 0.20f, 0.17f), new Vector3(0.24f, 0.06f, 0.06f), eyeMat);
            // Layered conical straw-iron Kasa hat
            AddPart(head, "KasaBrim", PrimitiveType.Cylinder, new Vector3(0f, 0.38f, 0f), new Vector3(1.26f, 0.04f, 1.26f), hatMat);
            AddPart(head, "KasaMid", PrimitiveType.Cylinder, new Vector3(0f, 0.45f, 0f), new Vector3(0.86f, 0.05f, 0.86f), hatMat);
            AddPart(head, "KasaCrown", PrimitiveType.Cylinder, new Vector3(0f, 0.52f, 0f), new Vector3(0.42f, 0.05f, 0.42f), hatRimMat);

            // Offhand Arm (Left)
            var offArm = CreatePivot(torso, "OffhandArmPivot", new Vector3(-0.38f, 0.64f, 0.04f));
            procAnim.offhandArmPivot = offArm;
            AddPart(offArm, "UpperArmL", PrimitiveType.Cube, new Vector3(0f, -0.22f, 0f), new Vector3(0.18f, 0.44f, 0.18f), robeMat);
            AddPart(offArm, "GauntletL", PrimitiveType.Cube, new Vector3(0f, -0.52f, 0.12f), new Vector3(0.16f, 0.32f, 0.16f), armorMat);

            // Weapon Arm (Right) + Detailed Katana + TrailRenderer
            var wArm = CreatePivot(torso, "WeaponArmPivot", new Vector3(0.38f, 0.64f, 0.04f));
            procAnim.weaponArmPivot = wArm;
            AddPart(wArm, "UpperArmR", PrimitiveType.Cube, new Vector3(0f, -0.22f, 0f), new Vector3(0.18f, 0.44f, 0.18f), robeMat);
            AddPart(wArm, "GauntletR", PrimitiveType.Cube, new Vector3(0f, -0.50f, 0.14f), new Vector3(0.17f, 0.32f, 0.17f), armorMat);

            // Katana extending forward-up from hand
            var weaponRoot = CreatePivot(wArm, "KatanaRoot", new Vector3(0f, -0.60f, 0.22f));
            weaponRoot.localRotation = Quaternion.Euler(52f, 0f, 0f);
            AddPart(weaponRoot, "KatanaHilt", PrimitiveType.Cylinder, new Vector3(0f, -0.14f, 0f), new Vector3(0.07f, 0.20f, 0.07f), scarfMat);
            AddPart(weaponRoot, "KatanaTsuba", PrimitiveType.Cylinder, new Vector3(0f, 0.06f, 0f), new Vector3(0.22f, 0.025f, 0.22f), hatRimMat);
            var bladeGo = AddPart(weaponRoot, "KatanaBlade", PrimitiveType.Cube, new Vector3(0f, 0.88f, 0f), new Vector3(0.055f, 1.62f, 0.10f), bladeMat);
            procAnim.weaponRenderer = bladeGo.GetComponent<MeshRenderer>();
            procAnim.weaponTrail = AttachWeaponTrail(weaponRoot, new Vector3(0f, 1.65f, 0f), 0.20f);

            return SaveAndCleanup(root, $"{PrefabDir}/Player_EmberWarrior.prefab");
        }

        public static GameObject CreateWrathEnemyPrefab(string prefabName, string styleKey, Color armorColor, Color glowColor, float scale)
        {
            EnsureFolders();
            var root = new GameObject(prefabName);
            root.AddComponent<AnimationEventBridge>();
            var phaseCtrl = root.AddComponent<BossPhaseController>();
            var brain = root.AddComponent<EnemyBrain>();
            var telegraph = root.AddComponent<TelegraphVisualController>();
            var procAnim = root.AddComponent<ProceduralCombatAnimator>();
            procAnim.isEnemy = true;
            brain.TelegraphVisuals = telegraph;
            brain.proceduralAnimator = procAnim;

            var model = new GameObject("ModelRoot");
            model.transform.SetParent(root.transform, false);
            // Enemies face LEFT (-X), so ModelRoot's local +Z points along -X (straight toward player!)
            model.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);

            var armorMat = GetOrCreateStandardMat("Mat_" + styleKey + "_Armor", armorColor, 0.48f, 0.52f);
            var trimMat = GetOrCreateStandardMat("Mat_" + styleKey + "_Trim", Color.Lerp(armorColor, new Color(0.65f, 0.45f, 0.22f), 0.45f), 0.72f, 0.65f);
            var glowMat = GetOrCreateStandardMat("Mat_" + styleKey + "_Glow", glowColor, 0.3f, 0.75f, true, 1.95f);
            var darkMat = GetOrCreateStandardMat("Mat_ObsidianCloth", new Color(0.09f, 0.08f, 0.11f), 0.12f, 0.30f);
            var steelMat = GetOrCreateStandardMat("Mat_DarkSteel", new Color(0.32f, 0.31f, 0.36f), 0.80f, 0.72f);
            var cueMat = GetOrCreateStandardMat("Mat_PerilousCue", new Color(1f, 0.14f, 0.12f), 0f, 0.4f, true, 2.5f);
            var ringMat = GetOrCreateStandardMat("Mat_EnemyRing", new Color(0.95f, 0.22f, 0.16f), 0.1f, 0.4f, true, 1.15f);
            var shadowMat = GetOrCreateStandardMat("Mat_GroundShadow", new Color(0.03f, 0.03f, 0.04f), 0f, 0.05f);

            // Ground shadow + crimson ring
            AddPart(root.transform, "GroundShadow", PrimitiveType.Cylinder, new Vector3(0f, 0.02f, 0f), new Vector3(1.30f, 0.02f, 1.30f), shadowMat);
            AddPart(root.transform, "EnemyRing", PrimitiveType.Cylinder, new Vector3(0f, 0.01f, 0f), new Vector3(1.46f, 0.01f, 1.46f), ringMat);

            // Articulated Legs
            BuildArticulatedLegs(model.transform, darkMat, armorMat, out var lLeg, out var rLeg);
            procAnim.leftLegPivot = lLeg;
            procAnim.rightLegPivot = rLeg;

            // Torso Pivot
            var torso = CreatePivot(model.transform, "TorsoPivot", new Vector3(0f, 1.02f, 0f));
            procAnim.torsoPivot = torso;
            bool isHeavy = styleKey == "Axeman" || styleKey == "IronJailer" || styleKey == "ChainedOni";
            float torsoW = isHeavy ? 0.86f : 0.68f;
            float torsoD = isHeavy ? 0.52f : 0.42f;
            AddPart(torso, "WaistGuard", PrimitiveType.Cube, new Vector3(0f, 0.08f, 0f), new Vector3(torsoW * 0.92f, 0.26f, torsoD * 0.92f), darkMat);
            AddPart(torso, "ArmorTorso", PrimitiveType.Cube, new Vector3(0f, 0.48f, 0f), new Vector3(torsoW, 0.68f, torsoD), armorMat);
            AddPart(torso, "ChestEmberCore", PrimitiveType.Cube, new Vector3(0f, 0.52f, torsoD * 0.50f), new Vector3(0.24f, 0.34f, 0.08f), glowMat);
            AddPart(torso, "ShoulderL", PrimitiveType.Cube, new Vector3(-(torsoW * 0.64f), 0.72f, 0f), new Vector3(0.32f, 0.28f, 0.44f), trimMat);
            AddPart(torso, "ShoulderR", PrimitiveType.Cube, new Vector3(torsoW * 0.64f, 0.72f, 0f), new Vector3(0.32f, 0.28f, 0.44f), trimMat);

            // Flowing Tattered Back Cloak
            var cape = CreatePivot(torso, "CapePivot", new Vector3(0f, 0.74f, -(torsoD * 0.54f)));
            procAnim.capePivot = cape;
            AddPart(cape, "TatteredCloak", PrimitiveType.Cube, new Vector3(0f, -0.48f, -0.06f), new Vector3(torsoW * 0.85f, 0.96f, 0.06f), darkMat);

            // Head Pivot
            var head = CreatePivot(torso, "HeadPivot", new Vector3(0f, 0.90f, 0f));
            procAnim.headPivot = head;
            AddPart(head, "HelmBase", PrimitiveType.Cube, new Vector3(0f, 0.22f, 0f), new Vector3(0.46f, 0.46f, 0.46f), darkMat);
            AddPart(head, "GlowingEyes", PrimitiveType.Cube, new Vector3(0f, 0.24f, 0.22f), new Vector3(0.30f, 0.08f, 0.06f), glowMat);

            // Offhand Arm (Left)
            var offArm = CreatePivot(torso, "OffhandArmPivot", new Vector3(-(torsoW * 0.62f), 0.66f, 0.04f));
            procAnim.offhandArmPivot = offArm;
            AddPart(offArm, "UpperArmL", PrimitiveType.Cube, new Vector3(0f, -0.24f, 0f), new Vector3(0.22f, 0.46f, 0.22f), armorMat);
            AddPart(offArm, "ForearmL", PrimitiveType.Cube, new Vector3(0f, -0.54f, 0.14f), new Vector3(0.19f, 0.34f, 0.19f), steelMat);

            // Weapon Arm (Right)
            var wArm = CreatePivot(torso, "WeaponArmPivot", new Vector3(torsoW * 0.62f, 0.66f, 0.04f));
            procAnim.weaponArmPivot = wArm;
            AddPart(wArm, "UpperArmR", PrimitiveType.Cube, new Vector3(0f, -0.24f, 0f), new Vector3(0.22f, 0.46f, 0.22f), armorMat);
            AddPart(wArm, "ForearmR", PrimitiveType.Cube, new Vector3(0f, -0.54f, 0.14f), new Vector3(0.19f, 0.34f, 0.19f), steelMat);

            var weaponRoot = CreatePivot(wArm, "WeaponRoot", new Vector3(0f, -0.62f, 0.24f));
            weaponRoot.localRotation = Quaternion.Euler(52f, 0f, 0f);

            GameObject mainBladeObj;
            Vector3 trailTipPos = new Vector3(0f, 1.85f, 0f);
            float trailWidth = 0.24f;

            // Archetype-specific helmet + lore-matched multi-part weapon
            switch (styleKey)
            {
                case "Spearman":
                    // Tall pointed jingasa war-hat + blazing Ember Lance
                    AddPart(head, "JingasaBrim", PrimitiveType.Cylinder, new Vector3(0f, 0.44f, 0f), new Vector3(0.95f, 0.05f, 0.95f), trimMat);
                    AddPart(head, "JingasaTop", PrimitiveType.Cylinder, new Vector3(0f, 0.54f, 0f), new Vector3(0.45f, 0.10f, 0.45f), armorMat);
                    AddPart(weaponRoot, "LanceShaft", PrimitiveType.Cylinder, new Vector3(0f, 0.65f, 0f), new Vector3(0.08f, 1.55f, 0.08f), darkMat);
                    AddPart(weaponRoot, "LanceTassel", PrimitiveType.Cube, new Vector3(0f, 1.72f, 0f), new Vector3(0.20f, 0.22f, 0.20f), trimMat);
                    mainBladeObj = AddPart(weaponRoot, "EmberSpearhead", PrimitiveType.Cube, new Vector3(0f, 2.28f, 0f), new Vector3(0.12f, 0.85f, 0.18f), glowMat);
                    trailTipPos = new Vector3(0f, 2.65f, 0f);
                    break;

                case "Reaper":
                    // Deep hooded executioner cowl + huge curved Ash Scythe
                    AddPart(head, "ReaperHood", PrimitiveType.Cube, new Vector3(0f, 0.32f, -0.04f), new Vector3(0.62f, 0.54f, 0.62f), armorMat);
                    AddPart(weaponRoot, "ScytheShaft", PrimitiveType.Cylinder, new Vector3(0f, 0.72f, 0f), new Vector3(0.08f, 1.45f, 0.08f), darkMat);
                    var scytheHead = AddPart(weaponRoot, "ScytheCross", PrimitiveType.Cube, new Vector3(0f, 1.98f, 0.24f), new Vector3(0.14f, 0.22f, 0.68f), steelMat);
                    scytheHead.transform.localRotation = Quaternion.Euler(14f, 0f, 0f);
                    mainBladeObj = AddPart(weaponRoot, "ScytheBlade", PrimitiveType.Cube, new Vector3(0f, 1.75f, 0.72f), new Vector3(0.08f, 0.24f, 1.28f), glowMat);
                    mainBladeObj.transform.localRotation = Quaternion.Euler(28f, 0f, 0f);
                    trailTipPos = new Vector3(0f, 1.55f, 1.25f);
                    trailWidth = 0.30f;
                    break;

                case "Axeman":
                    // Spiked iron brute pauldrons + horned iron helm + colossal Ember Greataxe
                    AddPart(head, "BruteHelm", PrimitiveType.Cylinder, new Vector3(0f, 0.34f, 0f), new Vector3(0.60f, 0.28f, 0.60f), steelMat);
                    var axHornL = AddPart(head, "HornL", PrimitiveType.Cylinder, new Vector3(-0.30f, 0.52f, 0.05f), new Vector3(0.10f, 0.28f, 0.10f), glowMat);
                    axHornL.transform.localRotation = Quaternion.Euler(0f, 0f, 34f);
                    var axHornR = AddPart(head, "HornR", PrimitiveType.Cylinder, new Vector3(0.30f, 0.52f, 0.05f), new Vector3(0.10f, 0.28f, 0.10f), glowMat);
                    axHornR.transform.localRotation = Quaternion.Euler(0f, 0f, -34f);
                    AddPart(weaponRoot, "AxeShaft", PrimitiveType.Cylinder, new Vector3(0f, 0.72f, 0f), new Vector3(0.11f, 1.25f, 0.11f), darkMat);
                    AddPart(weaponRoot, "AxeCore", PrimitiveType.Cube, new Vector3(0f, 1.75f, 0f), new Vector3(0.24f, 0.52f, 0.32f), steelMat);
                    mainBladeObj = AddPart(weaponRoot, "AxeBlades", PrimitiveType.Cube, new Vector3(0f, 1.78f, 0f), new Vector3(0.12f, 0.88f, 1.12f), glowMat);
                    trailTipPos = new Vector3(0f, 2.05f, 0.48f);
                    trailWidth = 0.34f;
                    break;

                case "IronJailer":
                    // Stage 10 Mini-Boss: Iron Cage Helmet + Glowing Chain Harness + Executioner Cleaver
                    AddPart(head, "IronCageTop", PrimitiveType.Cylinder, new Vector3(0f, 0.42f, 0f), new Vector3(0.72f, 0.36f, 0.72f), steelMat);
                    AddPart(head, "CageCrown", PrimitiveType.Cube, new Vector3(0f, 0.68f, 0f), new Vector3(0.54f, 0.10f, 0.54f), glowMat);
                    AddPart(torso, "ChainBelt", PrimitiveType.Cube, new Vector3(0f, 0.18f, 0f), new Vector3(0.98f, 0.20f, 0.62f), glowMat);
                    AddPart(torso, "ChainSash", PrimitiveType.Cube, new Vector3(0f, 0.52f, 0.28f), new Vector3(0.88f, 0.12f, 0.10f), steelMat);
                    AddPart(weaponRoot, "CleaverHilt", PrimitiveType.Cylinder, new Vector3(0f, -0.10f, 0f), new Vector3(0.10f, 0.34f, 0.10f), darkMat);
                    mainBladeObj = AddPart(weaponRoot, "JailerCleaver", PrimitiveType.Cube, new Vector3(0f, 1.22f, 0.08f), new Vector3(0.12f, 2.15f, 0.44f), glowMat);
                    trailTipPos = new Vector3(0f, 2.25f, 0.12f);
                    trailWidth = 0.36f;
                    break;

                case "ChainedOni":
                    // Stage 20 Boss: Horned Crimson Oni Warlord + Broken Golden Chains + Cracked Odachi + Phase 2 Flaming Aura
                    AddPart(torso, "OniPauldronL", PrimitiveType.Cube, new Vector3(-0.62f, 0.78f, 0f), new Vector3(0.42f, 0.38f, 0.58f), glowMat);
                    AddPart(torso, "OniPauldronR", PrimitiveType.Cube, new Vector3(0.62f, 0.78f, 0f), new Vector3(0.42f, 0.38f, 0.58f), glowMat);
                    AddPart(torso, "BrokenChainL", PrimitiveType.Cube, new Vector3(-0.68f, 0.38f, 0.12f), new Vector3(0.12f, 0.58f, 0.12f), trimMat);
                    AddPart(torso, "BrokenChainR", PrimitiveType.Cube, new Vector3(0.68f, 0.38f, 0.12f), new Vector3(0.12f, 0.58f, 0.12f), trimMat);
                    AddPart(head, "OniKabuto", PrimitiveType.Cylinder, new Vector3(0f, 0.38f, 0f), new Vector3(0.64f, 0.24f, 0.64f), armorMat);
                    var oniHornL = AddPart(head, "OniHornL", PrimitiveType.Cylinder, new Vector3(-0.28f, 0.70f, 0.12f), new Vector3(0.13f, 0.52f, 0.13f), glowMat);
                    oniHornL.transform.localRotation = Quaternion.Euler(24f, 0f, 26f);
                    var oniHornR = AddPart(head, "OniHornR", PrimitiveType.Cylinder, new Vector3(0.28f, 0.70f, 0.12f), new Vector3(0.13f, 0.52f, 0.13f), glowMat);
                    oniHornR.transform.localRotation = Quaternion.Euler(24f, 0f, -26f);
                    AddPart(weaponRoot, "OdachiHilt", PrimitiveType.Cylinder, new Vector3(0f, -0.18f, 0f), new Vector3(0.10f, 0.42f, 0.10f), darkMat);
                    AddPart(weaponRoot, "OdachiGuard", PrimitiveType.Cylinder, new Vector3(0f, 0.18f, 0f), new Vector3(0.36f, 0.04f, 0.36f), trimMat);
                    mainBladeObj = AddPart(weaponRoot, "CrackedOdachi", PrimitiveType.Cube, new Vector3(0f, 1.52f, 0f), new Vector3(0.12f, 2.68f, 0.22f), glowMat);
                    trailTipPos = new Vector3(0f, 2.82f, 0f);
                    trailWidth = 0.42f;

                    // Phase 2 Flaming Ground Aura + Back Ring
                    var p2Group = new GameObject("Phase2FlamingAura");
                    p2Group.transform.SetParent(root.transform, false);
                    AddPart(p2Group.transform, "P2FloorRing", PrimitiveType.Cylinder, new Vector3(0f, 0.05f, 0f), new Vector3(3.1f, 0.04f, 3.1f), cueMat);
                    AddPart(p2Group.transform, "P2BackHalo", PrimitiveType.Cylinder, new Vector3(0.35f, 2.15f, 0f), new Vector3(0.08f, 0.95f, 1.85f), cueMat);
                    p2Group.SetActive(false);
                    phaseCtrl.phase2VisualAura = p2Group;
                    break;

                default: // Swordsman (Kızıl Kılıççı)
                    AddPart(head, "KabutoDome", PrimitiveType.Cylinder, new Vector3(0f, 0.36f, 0f), new Vector3(0.58f, 0.18f, 0.58f), armorMat);
                    var crest = AddPart(head, "KabutoCrest", PrimitiveType.Cube, new Vector3(0f, 0.52f, 0.24f), new Vector3(0.48f, 0.16f, 0.06f), trimMat);
                    crest.transform.localRotation = Quaternion.Euler(-15f, 0f, 0f);
                    AddPart(weaponRoot, "SwordHilt", PrimitiveType.Cylinder, new Vector3(0f, -0.14f, 0f), new Vector3(0.08f, 0.22f, 0.08f), darkMat);
                    AddPart(weaponRoot, "SwordGuard", PrimitiveType.Cylinder, new Vector3(0f, 0.08f, 0f), new Vector3(0.24f, 0.03f, 0.24f), trimMat);
                    mainBladeObj = AddPart(weaponRoot, "CrimsonKatana", PrimitiveType.Cube, new Vector3(0f, 1.02f, 0f), new Vector3(0.07f, 1.85f, 0.12f), glowMat);
                    trailTipPos = new Vector3(0f, 1.92f, 0f);
                    break;
            }

            procAnim.weaponRenderer = mainBladeObj.GetComponent<MeshRenderer>();
            procAnim.weaponTrail = AttachWeaponTrail(weaponRoot, trailTipPos, trailWidth);

            // 3D Perilous Telegraph Visual Cues (hidden until perilous attack begins; NEVER used for Normal attacks)
            telegraph.groundSweepCue = AddPart(root.transform, "Cue_GroundSweep", PrimitiveType.Cube, new Vector3(-2.0f, 0.14f, 0f), new Vector3(3.4f, 0.10f, 3.0f), cueMat);
            telegraph.thrustBeamCue = AddPart(root.transform, "Cue_ThrustBeam", PrimitiveType.Cube, new Vector3(-2.5f, 1.35f, 0f), new Vector3(4.6f, 0.18f, 0.26f), cueMat);
            telegraph.heavyShockRingCue = AddPart(root.transform, "Cue_HeavyShockRing", PrimitiveType.Cylinder, new Vector3(-1.9f, 0.08f, 0f), new Vector3(3.6f, 0.07f, 3.6f), cueMat);
            telegraph.HideAll();

            root.transform.localScale = Vector3.one * scale;
            return SaveAndCleanup(root, $"{PrefabDir}/{prefabName}.prefab");
        }

        private static void BuildArticulatedLegs(Transform modelRoot, Material clothMat, Material greaveMat, out Transform leftLeg, out Transform rightLeg)
        {
            leftLeg = CreatePivot(modelRoot, "LeftLegPivot", new Vector3(-0.20f, 0.98f, 0f));
            AddPart(leftLeg, "ThighL", PrimitiveType.Cube, new Vector3(0f, -0.26f, 0f), new Vector3(0.26f, 0.50f, 0.28f), clothMat);
            AddPart(leftLeg, "GreaveL", PrimitiveType.Cube, new Vector3(0f, -0.70f, 0f), new Vector3(0.19f, 0.44f, 0.22f), greaveMat);
            AddPart(leftLeg, "BootL", PrimitiveType.Cube, new Vector3(0f, -0.92f, 0.06f), new Vector3(0.20f, 0.12f, 0.32f), clothMat);

            rightLeg = CreatePivot(modelRoot, "RightLegPivot", new Vector3(0.20f, 0.98f, 0f));
            AddPart(rightLeg, "ThighR", PrimitiveType.Cube, new Vector3(0f, -0.26f, 0f), new Vector3(0.26f, 0.50f, 0.28f), clothMat);
            AddPart(rightLeg, "GreaveR", PrimitiveType.Cube, new Vector3(0f, -0.70f, 0f), new Vector3(0.19f, 0.44f, 0.22f), greaveMat);
            AddPart(rightLeg, "BootR", PrimitiveType.Cube, new Vector3(0f, -0.92f, 0.06f), new Vector3(0.20f, 0.12f, 0.32f), clothMat);
        }

        private static TrailRenderer AttachWeaponTrail(Transform weaponRoot, Vector3 tipLocalPos, float startWidth)
        {
            var tip = new GameObject("BladeTip");
            tip.transform.SetParent(weaponRoot, false);
            tip.transform.localPosition = tipLocalPos;
            var trail = tip.AddComponent<TrailRenderer>();
            trail.time = 0.18f;
            trail.startWidth = startWidth;
            trail.endWidth = 0.01f;
            trail.sharedMaterial = GetOrCreateTrailMat();
            trail.emitting = false;
            return trail;
        }

        private static Transform CreatePivot(Transform parent, string name, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go.transform;
        }

        public static GameObject AddPart(Transform parent, string name, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            var col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null && mat != null) mr.sharedMaterial = mat;
            return go;
        }

        private static GameObject SaveAndCleanup(GameObject go, string prefabPath)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
            Object.DestroyImmediate(go);
            return prefab;
        }
    }
}
