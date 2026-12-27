using System.Text;
using UnityEngine;
using UnityEngine.UI;
using SevenEmbers.Core;

namespace SevenEmbers.Unity
{
    /// <summary>
    /// Renders the 20-stage branching Wrath expedition map with a visual 1..20 progress strip,
    /// clean Turkish node cards, current player status, and Rest Sanctuary modal.
    /// </summary>
    public class MapUI : MonoBehaviour
    {
        public Text headerText;
        public Text stageStripText;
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

            if (stageStripText != null)
                stageStripText.text = BuildProgressStrip(run.CurrentStageNumber);

            if (statusText != null)
                statusText.text = $"❤ Can: {Mathf.CeilToInt(run.PlayerHp)}/{Mathf.CeilToInt(run.PlayerMaxHp)}   |   🔥 Matara: {run.Flask.CurrentCharges}/{run.Flask.MaxCharges}   |   ✦ Yadigâr: {run.RunRelics.Count}";

            if (choicesContainer == null) return;
            for (int i = choicesContainer.childCount - 1; i >= 0; i--)
                Destroy(choicesContainer.GetChild(i).gameObject);

            for (int i = 0; i < row.Choices.Count; i++)
            {
                StageNode node = row.Choices[i];
                CreateNodeButton(node);
            }
        }

        private static string BuildProgressStrip(int currentStage)
        {
            var sb = new StringBuilder();
            for (int s = 1; s <= 20; s++)
            {
                if (s > 1) sb.Append(" - ");
                if (s < currentStage) sb.Append("✓");
                else if (s == currentStage) sb.Append($"[●{s}]");
                else if (s == 10) sb.Append("⚔10");
                else if (s == 20) sb.Append("☠20");
                else sb.Append(s.ToString());
            }
            return sb.ToString();
        }

        private void CreateNodeButton(StageNode node)
        {
            var go = new GameObject("NodeBtn_" + node.LaneIndex);
            go.transform.SetParent(choicesContainer, false);

            var img = go.AddComponent<Image>();
            img.color = GetNodeColor(node.NodeType);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(360f, 132f);

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => OnNodeClicked(node));

            var txtGo = new GameObject("Label");
            txtGo.transform.SetParent(go.transform, false);
            var txt = txtGo.AddComponent<Text>();
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.alignment = TextAnchor.MiddleCenter;
            txt.fontSize = 20;
            txt.color = Color.white;
            txt.text = $"{node.Title}\n\n{GetTurkishTypeLabel(node.NodeType)}";
            var trt = txtGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(12f, 8f);
            trt.offsetMax = new Vector2(-12f, -8f);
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

        private static string GetTurkishTypeLabel(StageNodeType type)
        {
            switch (type)
            {
                case StageNodeType.RestSanctuary: return "🔥 Sönük Ocak — Dinlen veya Yadigâr Yükselt";
                case StageNodeType.EliteTrial: return "⚡ Elit Sınav — Yüksek Ödül";
                case StageNodeType.MiniBoss: return "⚔ 10. AŞAMA MİNİ-BOSS — Demir Gardiyan";
                case StageNodeType.MainBoss: return "☠ 20. AŞAMA GÜNAH BOSS — Öfke (2 Faz)";
                default: return "⚔ Çatışma — Öfke Muhafızları";
            }
        }

        private static Color GetNodeColor(StageNodeType type)
        {
            switch (type)
            {
                case StageNodeType.RestSanctuary: return new Color(0.14f, 0.36f, 0.26f, 0.96f);
                case StageNodeType.EliteTrial: return new Color(0.48f, 0.24f, 0.12f, 0.96f);
                case StageNodeType.MiniBoss: return new Color(0.60f, 0.15f, 0.22f, 0.98f);
                case StageNodeType.MainBoss: return new Color(0.76f, 0.10f, 0.14f, 1.0f);
                default: return new Color(0.18f, 0.16f, 0.25f, 0.96f);
            }
        }
    }
}
