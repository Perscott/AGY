using System.IO;
using UnityEditor;
using UnityEngine;
using SevenEmbers.Unity;

namespace SevenEmbers.Editor
{
    /// <summary>
    /// Builds stylized low-poly 3D lore-matched character prefabs for Chapter 1 (Wrath):
    /// Player (Ember Warrior), 4 unique Wrath enemies, Stage 10 Iron Jailer Mini-Boss,
    /// and Stage 20 2-Phase Chained Crimson Oni Boss.
    /// Every prefab keeps visuals under a "ModelRoot" child for 1-click Mixamo/Blender Humanoid swap.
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

        public static GameObject CreatePlayerPrefab()
        {
            EnsureFolders();
            var root = new GameObject("Player_EmberWarrior");
            var fighter = root.AddComponent<FighterController>();
            var model = new GameObject("ModelRoot");
            model.transform.SetParent(root.transform, false);
            fighter.modelRoot = model.transform;

            var robeMat = GetOrCreateMat("Mat_PlayerRobe", new Color(0.16f, 0.14f, 0.24f));
            var scarfMat = GetOrCreateMat("Mat_PlayerScarf", new Color(0.84f, 0.16f, 0.16f), true);
            var hatMat = GetOrCreateMat("Mat_PlayerHat", new Color(0.28f, 0.25f, 0.23f));
            var bladeMat = GetOrCreateMat("Mat_PlayerBlade", new Color(0.92f, 0.94f, 0.98f), true);

            AddPart(model.transform, "LowerRobe", PrimitiveType.Cube, new Vector3(0f, 0.55f, 0f), new Vector3(0.70f, 1.10f, 0.50f), robeMat);
            AddPart(model.transform, "Torso", PrimitiveType.Cube, new Vector3(0f, 1.42f, 0f), new Vector3(0.72f, 0.85f, 0.46f), robeMat);
            AddPart(model.transform, "EmberMantle", PrimitiveType.Cube, new Vector3(0f, 1.85f, 0f), new Vector3(0.90f, 0.24f, 0.60f), scarfMat);
            AddPart(model.transform, "Head", PrimitiveType.Sphere, new Vector3(0f, 2.15f, 0f), new Vector3(0.45f, 0.45f, 0.45f), robeMat);
            AddPart(model.transform, "RoninHat", PrimitiveType.Cylinder, new Vector3(0f, 2.42f, 0f), new Vector3(1.25f, 0.08f, 1.25f), hatMat);
            var blade = AddPart(model.transform, "Katana", PrimitiveType.Cube, new Vector3(0.65f, 1.55f, 0.25f), new Vector3(0.09f, 1.95f, 0.12f), bladeMat);
            blade.transform.localRotation = Quaternion.Euler(12f, 0f, -32f);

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
            brain.TelegraphVisuals = telegraph;

            var model = new GameObject("ModelRoot");
            model.transform.SetParent(root.transform, false);

            var armorMat = GetOrCreateMat("Mat_" + styleKey + "_Armor", armorColor);
            var glowMat = GetOrCreateMat("Mat_" + styleKey + "_Glow", glowColor, true);
            var darkMat = GetOrCreateMat("Mat_Obsidian", new Color(0.11f, 0.10f, 0.14f));
            var cueMat = GetOrCreateMat("Mat_PerilousCue", new Color(1f, 0.18f, 0.16f), true);

            // Base stylized silhouette
            AddPart(model.transform, "Legs", PrimitiveType.Cube, new Vector3(0f, 0.60f, 0f), new Vector3(0.90f, 1.20f, 0.70f), armorMat);
            AddPart(model.transform, "Torso", PrimitiveType.Cube, new Vector3(0f, 1.75f, 0f), new Vector3(1.15f, 1.20f, 0.80f), armorMat);
            AddPart(model.transform, "ChestCore", PrimitiveType.Cube, new Vector3(-0.55f, 1.78f, 0f), new Vector3(0.18f, 0.45f, 0.36f), glowMat);
            AddPart(model.transform, "Head", PrimitiveType.Cube, new Vector3(0f, 2.65f, 0f), new Vector3(0.58f, 0.58f, 0.58f), darkMat);
            AddPart(model.transform, "Eyes", PrimitiveType.Cube, new Vector3(-0.29f, 2.70f, 0f), new Vector3(0.08f, 0.10f, 0.36f), glowMat);

            // Archetype-specific weapon & lore silhouette
            switch (styleKey)
            {
                case "Spearman":
                    var spear = AddPart(model.transform, "EmberLance", PrimitiveType.Cylinder, new Vector3(-0.95f, 1.75f, 0.55f), new Vector3(0.10f, 2.15f, 0.10f), glowMat);
                    spear.transform.localRotation = Quaternion.Euler(0f, 0f, 78f);
                    break;
                case "Reaper":
                    AddPart(model.transform, "Hood", PrimitiveType.Cube, new Vector3(0.08f, 2.80f, 0f), new Vector3(0.75f, 0.45f, 0.72f), armorMat);
                    var shaft = AddPart(model.transform, "ScytheShaft", PrimitiveType.Cylinder, new Vector3(-0.75f, 1.55f, 0.55f), new Vector3(0.09f, 1.75f, 0.09f), darkMat);
                    shaft.transform.localRotation = Quaternion.Euler(20f, 0f, 25f);
                    AddPart(model.transform, "ScytheBlade", PrimitiveType.Cube, new Vector3(-1.35f, 0.75f, 0.65f), new Vector3(1.30f, 0.14f, 0.25f), glowMat);
                    break;
                case "Axeman":
                    AddPart(model.transform, "ShoulderL", PrimitiveType.Cube, new Vector3(0f, 2.25f, 0.72f), new Vector3(0.72f, 0.55f, 0.55f), glowMat);
                    AddPart(model.transform, "ShoulderR", PrimitiveType.Cube, new Vector3(0f, 2.25f, -0.72f), new Vector3(0.72f, 0.55f, 0.55f), glowMat);
                    AddPart(model.transform, "AxeHandle", PrimitiveType.Cylinder, new Vector3(-0.75f, 2.15f, 0.55f), new Vector3(0.12f, 1.45f, 0.12f), darkMat);
                    AddPart(model.transform, "AxeHead", PrimitiveType.Cube, new Vector3(-0.85f, 2.85f, 0.55f), new Vector3(0.95f, 0.72f, 0.22f), glowMat);
                    break;
                case "IronJailer":
                    AddPart(model.transform, "IronCageHelm", PrimitiveType.Cylinder, new Vector3(0f, 2.75f, 0f), new Vector3(0.75f, 0.45f, 0.75f), darkMat);
                    AddPart(model.transform, "ChainBelt", PrimitiveType.Cube, new Vector3(0f, 1.25f, 0f), new Vector3(1.32f, 0.24f, 0.95f), glowMat);
                    var cleaver = AddPart(model.transform, "JailerCleaver", PrimitiveType.Cube, new Vector3(-0.90f, 1.95f, 0.65f), new Vector3(0.32f, 2.65f, 0.18f), glowMat);
                    cleaver.transform.localRotation = Quaternion.Euler(0f, 0f, 24f);
                    break;
                case "ChainedOni":
                    // Horned Crimson Warlord + Broken Chains + Giant Cracked Odachi + Phase 2 Flaming Aura
                    AddPart(model.transform, "PauldronL", PrimitiveType.Cube, new Vector3(0f, 2.38f, 0.85f), new Vector3(0.85f, 0.62f, 0.68f), glowMat);
                    AddPart(model.transform, "PauldronR", PrimitiveType.Cube, new Vector3(0f, 2.38f, -0.85f), new Vector3(0.85f, 0.62f, 0.68f), glowMat);
                    var hornL = AddPart(model.transform, "HornL", PrimitiveType.Cylinder, new Vector3(-0.08f, 3.22f, 0.30f), new Vector3(0.16f, 0.58f, 0.16f), glowMat);
                    hornL.transform.localRotation = Quaternion.Euler(22f, 0f, 18f);
                    var hornR = AddPart(model.transform, "HornR", PrimitiveType.Cylinder, new Vector3(-0.08f, 3.22f, -0.30f), new Vector3(0.16f, 0.58f, 0.16f), glowMat);
                    hornR.transform.localRotation = Quaternion.Euler(-22f, 0f, 18f);
                    var odachi = AddPart(model.transform, "CrackedOdachi", PrimitiveType.Cube, new Vector3(-1.05f, 2.05f, 0.72f), new Vector3(0.24f, 3.25f, 0.16f), glowMat);
                    odachi.transform.localRotation = Quaternion.Euler(0f, 0f, 28f);
                    var p2Aura = AddPart(model.transform, "Phase2FlamingAura", PrimitiveType.Cylinder, new Vector3(0f, 0.08f, 0f), new Vector3(3.4f, 0.05f, 3.4f), cueMat);
                    p2Aura.SetActive(false);
                    phaseCtrl.phase2VisualAura = p2Aura;
                    break;
                default: // Swordsman
                    var sword = AddPart(model.transform, "CrimsonBlade", PrimitiveType.Cube, new Vector3(-0.82f, 1.75f, 0.50f), new Vector3(0.14f, 2.15f, 0.12f), glowMat);
                    sword.transform.localRotation = Quaternion.Euler(0f, 0f, 32f);
                    break;
            }

            // 3D Perilous Telegraph Visual Cues (hidden until perilous attack begins; NEVER used for Normal attacks)
            telegraph.groundSweepCue = AddPart(root.transform, "Cue_GroundSweep", PrimitiveType.Cube, new Vector3(-1.6f, 0.12f, 0f), new Vector3(2.8f, 0.08f, 2.6f), cueMat);
            telegraph.thrustBeamCue = AddPart(root.transform, "Cue_ThrustBeam", PrimitiveType.Cube, new Vector3(-2.1f, 1.45f, 0f), new Vector3(3.8f, 0.14f, 0.22f), cueMat);
            telegraph.heavyShockRingCue = AddPart(root.transform, "Cue_HeavyShockRing", PrimitiveType.Cylinder, new Vector3(-1.6f, 0.06f, 0f), new Vector3(3.1f, 0.05f, 3.1f), cueMat);
            telegraph.HideAll();

            root.transform.localScale = Vector3.one * scale;
            return SaveAndCleanup(root, $"{PrefabDir}/{prefabName}.prefab");
        }

        private static GameObject AddPart(Transform parent, string name, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat)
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

        private static Material GetOrCreateMat(string matName, Color color, bool emissive = false)
        {
            string path = $"{MatDir}/{matName}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(shader);
            mat.color = color;
            if (emissive)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", color * 1.35f);
            }
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static GameObject SaveAndCleanup(GameObject go, string prefabPath)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
            Object.DestroyImmediate(go);
            return prefab;
        }
    }
}
