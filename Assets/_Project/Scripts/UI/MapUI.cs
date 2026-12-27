using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using SevenEmbers.Core;

namespace SevenEmbers.Unity
{
    /// <summary>
    /// Renders the 20-stage branching Wrath expedition map, current player status,
    /// and Rest Sanctuary (Heal vs. Upgrade Relic) choice panel.
    /// </summary>
    public class MapUI : MonoBehaviour
    {
        public Text headerText;
        public Text statusText;
        public Transform choicesContainer;
        public GameObject restModal;
        public Button restHealButton;
        public Button restUpgradeButton;
        public Button retreatToHubButton;

        private void Start()
        {
            if (restModal != null) restModal.SetActive(false);
            if (retreatToHubButton != null)
            {
                retreatToHubButton.onClick.RemoveAllListeners();
                retreatToHubButton.onClick.AddListener(() => GameSessionManager.Instance?.GoToSanctuary());
            }
            if (restHealButton != null)
            {
                restHealButton.onClick.RemoveAllListeners();
                restHealButton.onClick.AddListener(() =>
                {
                    GameSessionManager.Instance?.CompleteRestChoice(upgradeRelic: false);
                    if (restModal != null) restModal.SetActive(false);
                    RebuildCurrentStageView();
                });
            }
            if (restUpgradeButton != null)
            {
                restUpgradeButton.onClick.RemoveAllListeners();
                restUpgradeButton.onClick.AddListener(() =>
                {
                    GameSessionManager.Instance?.CompleteRestChoice(upgradeRelic: true);
                    if (restModal != null) restModal.SetActive(false);
                    RebuildCurrentStageView();
                });
            }

            RebuildCurrentStageView();
        }

        public void RebuildCurrentStageView()
        {
            var session = GameSessionManager.Instance;
            if (session == null || session.CurrentRun == null || session.CurrentMap == null) return;

            var run = session.CurrentRun;
            var map = session.CurrentMap;
            var row = map.GetStage(run.CurrentStageNumber);

            if (headerText != null)
                headerText.text = $"{map.ChapterTitle}  —  Aşama {run.CurrentStageNumber} / 20";
            if (statusText != null)
                statusText.text = $"Can: {Mathf.CeilToInt(run.PlayerHp)}/{Mathf.CeilToInt(run.PlayerMaxHp)}  |  Matara: {run.Flask.CurrentCharges}/{run.Flask.MaxCharges}  |  Yadigâr: {run.RunRelics.Count}";

            if (choicesContainer == null) return;
            for (int i = choicesContainer.childCount - 1; i >= 0; i--)
                Destroy(choicesContainer.GetChild(i).gameObject);

            for (int i = 0; i < row.Choices.Count; i++)
            {
                StageNode node = row.Choices[i];
                CreateNodeButton(node);
            }
        }

        private void CreateNodeButton(StageNode node)
        {
            var go = new GameObject("NodeBtn_" + node.LaneIndex);
            go.transform.SetParent(choicesContainer, false);

            var img = go.AddComponent<Image>();
            img.color = GetNodeColor(node.NodeType);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(360f, 110f);

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => OnNodeClicked(node));

            var txtGo = new GameObject("Label");
            txtGo.transform.SetParent(go.transform, false);
            var txt = txtGo.AddComponent<Text>();
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.alignment = TextAnchor.MiddleCenter;
            txt.fontSize = 22;
            txt.color = Color.white;
            txt.text = $"{node.Title}\n[{node.NodeType}]";
            var trt = txtGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
        }

        private void OnNodeClicked(StageNode node)
        {
            if (node.NodeType == StageNodeType.RestSanctuary)
            {
                if (restModal != null) restModal.SetActive(true);
                return;
            }
            GameSessionManager.Instance?.EnterStageNode(node);
        }

        private static Color GetNodeColor(StageNodeType type)
        {
            switch (type)
            {
                case StageNodeType.RestSanctuary: return new Color(0.16f, 0.36f, 0.28f, 0.95f);
                case StageNodeType.EliteTrial: return new Color(0.45f, 0.24f, 0.12f, 0.95f);
                case StageNodeType.MiniBoss: return new Color(0.58f, 0.16f, 0.22f, 0.98f);
                case StageNodeType.MainBoss: return new Color(0.75f, 0.10f, 0.14f, 1.0f);
                default: return new Color(0.18f, 0.16f, 0.24f, 0.95f);
            }
        }
    }
}
