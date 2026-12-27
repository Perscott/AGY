using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using SevenEmbers.Core;

namespace SevenEmbers.Unity
{
    /// <summary>
    /// Persistent DontDestroyOnLoad session manager coordinating Hub_Sanctuary, Map_Expedition,
    /// and Arena_Combat for Chapter 1: Wrath (and future Sin chapters), plus Quick Duel practice mode.
    /// </summary>
    public class GameSessionManager : MonoBehaviour
    {
        public static GameSessionManager Instance { get; private set; }

        [Header("Bölüm Verisi (Faz 1: Öfke)")]
        public SinChapterData wrathChapterData;
        public string hubSceneName = "Hub_Sanctuary";
        public string mapSceneName = "Map_Expedition";
        public string combatSceneName = "Arena_Combat";

        public PersistentSaveData SaveData { get; private set; }
        public RunState CurrentRun { get; private set; }
        public ExpeditionMap CurrentMap { get; private set; }
        public StageNode ActiveStageNode { get; private set; }
        public bool IsQuickDuelMode { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.AutoRotation;
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;

            SaveData = UnitySaveManager.Load();
            if (GetComponent<HitstopController>() == null) gameObject.AddComponent<HitstopController>();
            if (GetComponent<ProceduralSfxGenerator>() == null) gameObject.AddComponent<ProceduralSfxGenerator>();
        }

        private void Start()
        {
            if (SceneManager.GetActiveScene().name == "Bootstrap")
            {
                GoToSanctuary();
            }
        }

        public void GoToSanctuary()
        {
            IsQuickDuelMode = false;
            SceneManager.LoadScene(hubSceneName);
        }

        public void StartWrathExpedition(int? seed = null)
        {
            IsQuickDuelMode = false;
            int chosenSeed = seed ?? UnityEngine.Random.Range(1, 999999);
            CurrentRun = new RunState(SinId.Wrath, 100f);
            CurrentMap = ExpeditionMapGenerator.GenerateWrathChapterMap(chosenSeed);
            ActiveStageNode = null;
            SceneManager.LoadScene(mapSceneName);
        }

        /// <summary>
        /// Launches a direct practice duel against Stage 1 (Kızıl Kılıççı), Stage 10 (Demir Gardiyan Mini-Boss),
        /// or Stage 20 (Öfke: Zincir Kıran Kızıl Oni Boss) straight from the Main Menu.
        /// </summary>
        public void StartQuickDuel(int stageNumber)
        {
            IsQuickDuelMode = true;
            int clamped = Mathf.Clamp(stageNumber, 1, 20);
            CurrentRun = new RunState(SinId.Wrath, 100f);
            CurrentMap = ExpeditionMapGenerator.GenerateWrathChapterMap(42);
            var row = CurrentMap.GetStage(clamped);
            ActiveStageNode = row.Choices[0];
            SceneManager.LoadScene(combatSceneName);
        }

        public void EnterStageNode(StageNode node)
        {
            if (node == null) return;
            ActiveStageNode = node;
            if (node.NodeType == StageNodeType.RestSanctuary)
            {
                return;
            }
            SceneManager.LoadScene(combatSceneName);
        }

        public void CompleteRestChoice(bool upgradeRelic)
        {
            if (CurrentRun == null) return;
            var mods = CurrentRun.BuildModifierPipeline(SaveData);
            CurrentRun.RestAtSanctuary(upgradeRelic, mods);
            CurrentRun.AdvanceStage();
        }

        public void OnCombatStageCleared(float remainingPlayerHp, RelicSpec pickedRelic)
        {
            if (IsQuickDuelMode)
            {
                GoToSanctuary();
                return;
            }
            if (CurrentRun == null) return;
            CurrentRun.SetPlayerHp(remainingPlayerHp);
            if (pickedRelic != null) CurrentRun.AddOrUpgradeRelic(pickedRelic);

            if (ActiveStageNode != null && ActiveStageNode.NodeType == StageNodeType.MiniBoss)
            {
                CurrentRun.OnMiniBossDefeated(CurrentRun.BuildModifierPipeline(SaveData));
            }

            if (ActiveStageNode != null && ActiveStageNode.NodeType == StageNodeType.MainBoss)
            {
                // Permanently unlock Wrath Sin Power (Passive + Dual-Hold Active Sin Art)
                SaveData.UnlockSinVictory(CurrentRun.ActiveSin);
                UnitySaveManager.Save(SaveData);
                GoToSanctuary();
                return;
            }

            CurrentRun.AdvanceStage();
            SceneManager.LoadScene(mapSceneName);
        }

        public void OnPlayerDefeatedInRun()
        {
            if (IsQuickDuelMode)
            {
                GoToSanctuary();
                return;
            }
            // Chapter death resets active chapter to Stage 1 & clears temporary Relics,
            // while NEVER modifying permanent Sin powers in SaveData.
            CurrentRun?.OnPlayerDeath();
            UnitySaveManager.Save(SaveData);
            GoToSanctuary();
        }

        public SinPowerData GetEquippedSinPowerData()
        {
            if (SaveData == null || !SaveData.HasAnySinArt || wrathChapterData == null) return null;
            SinId? eq = SaveData.GetEquippedSinArt();
            if (eq.HasValue && eq.Value == wrathChapterData.sinId)
                return wrathChapterData.rewardSinPower;
            return null;
        }
    }
}
