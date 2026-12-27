using UnityEngine;
using UnityEngine.UI;
using SevenEmbers.Core;

namespace SevenEmbers.Unity
{
    /// <summary>
    /// Minimalist Landscape Combat HUD: Boss HP + Posture + Sekiro Phase Orbs,
    /// Player HP + Posture, Safe-Zone Flask & Menu buttons, Sin Art gauge (hidden until unlocked),
    /// and crisp directional Perilous / Deflect callouts (never a normal deflect timing ring).
    /// </summary>
    public class CombatHUD : MonoBehaviour
    {
        [Header("Boss / Hedef Arayüzü")]
        public Text bossNameText;
        public Slider bossHpSlider;
        public Slider bossPostureSlider;
        public Image[] phaseOrbImages;

        [Header("Üst Bilgi ve Menü")]
        public Text stageInfoText;
        public Button menuButton;

        [Header("Oyuncu Arayüzü")]
        public Slider playerHpSlider;
        public Text playerHpText;
        public Slider playerPostureSlider;

        [Header("Ocak Matarası (Güvenli Bölge)")]
        public Button flaskButton;
        public Text flaskCountText;

        [Header("Günah Yeteneği (İlk Günah Öldürülünce Açılır)")]
        public GameObject sinArtPanel;
        public Slider sinArtSlider;
        public Text sinArtLabel;

        [Header("Orta Bildirim")]
        public Text calloutTitle;
        public Text calloutSub;

        private FighterController _player;
        private CombatInputRouter _router;
        private float _calloutTimer;

        public void Bind(FighterController player, EnemyBrain initialTarget, RunState run, PersistentSaveData save, CombatInputRouter router)
        {
            _player = player;
            _router = router;

            if (flaskButton != null)
            {
                flaskButton.onClick.RemoveAllListeners();
                flaskButton.onClick.AddListener(() => _router?.TriggerFlaskFromUiButton());
            }

            if (menuButton != null)
            {
                menuButton.onClick.RemoveAllListeners();
                menuButton.onClick.AddListener(() => GameSessionManager.Instance?.GoToSanctuary());
            }

            if (stageInfoText != null)
            {
                var session = GameSessionManager.Instance;
                if (session != null && session.IsQuickDuelMode)
                    stageInfoText.text = "HIZLI DÜELLO";
                else if (run != null)
                    stageInfoText.text = $"BÖLÜM I: ÖFKE — AŞAMA {run.CurrentStageNumber}/20";
            }

            bool unlocked = save != null && save.HasAnySinArt;
            if (sinArtPanel != null) sinArtPanel.SetActive(unlocked);

            Refresh(initialTarget);
        }

        public void Refresh(EnemyBrain target)
        {
            if (_player != null)
            {
                if (playerHpSlider != null) playerHpSlider.value = _player.MaxHp > 0f ? _player.CurrentHp / _player.MaxHp : 0f;
                if (playerHpText != null) playerHpText.text = $"CAN: {Mathf.CeilToInt(_player.CurrentHp)} / {Mathf.CeilToInt(_player.MaxHp)}";
                if (playerPostureSlider != null && _player.Posture != null) playerPostureSlider.value = _player.Posture.Ratio;
                if (flaskCountText != null && _player.Flask != null) flaskCountText.text = $"🔥 Matara ({_player.Flask.CurrentCharges})";

                if (sinArtPanel != null && _player.SinArtGauge != null)
                {
                    sinArtPanel.SetActive(_player.SinArtGauge.IsUnlocked);
                    if (sinArtSlider != null) sinArtSlider.value = _player.SinArtGauge.CurrentValue;
                    if (sinArtLabel != null)
                        sinArtLabel.text = _player.SinArtGauge.IsReady ? "⚡ SOL+SAĞ BASILI TUT!" : $"Günah Yeteneği %{Mathf.FloorToInt(_player.SinArtGauge.CurrentValue * 100f)}";
                }
            }

            if (target != null && target.PhaseController != null && target.PhaseController.PhaseState != null)
            {
                var ps = target.PhaseController.PhaseState;
                if (bossNameText != null && target.Profile != null)
                {
                    if (ps.IsStaggered)
                    {
                        bossNameText.text = $"⚡ {target.Profile.displayName} — İNFAZ AÇIK (SAĞA DOKUN!) ⚡";
                        bossNameText.color = new Color(1f, 0.88f, 0.25f);
                    }
                    else
                    {
                        bossNameText.text = target.Profile.displayName;
                        bossNameText.color = new Color(1f, 0.90f, 0.72f);
                    }
                }
                if (bossHpSlider != null) bossHpSlider.value = ps.HpRatio;
                if (bossPostureSlider != null && ps.Posture != null) bossPostureSlider.value = ps.Posture.Ratio;

                if (phaseOrbImages != null)
                {
                    for (int i = 0; i < phaseOrbImages.Length; i++)
                    {
                        if (phaseOrbImages[i] == null) continue;
                        bool exists = i < ps.TotalPhases;
                        phaseOrbImages[i].gameObject.SetActive(exists);
                        if (exists)
                        {
                            phaseOrbImages[i].color = i < ps.RemainingPhaseOrbs
                                ? new Color(0.95f, 0.25f, 0.18f, 1f)
                                : new Color(0.25f, 0.25f, 0.28f, 0.5f);
                        }
                    }
                }
            }

            if (_calloutTimer > 0f)
            {
                _calloutTimer -= Time.unscaledDeltaTime;
                if (_calloutTimer <= 0f)
                {
                    if (calloutTitle != null) calloutTitle.text = string.Empty;
                    if (calloutSub != null) calloutSub.text = string.Empty;
                }
            }
        }

        public void ShowCallout(string title, string sub, Color color, float duration = 1.0f)
        {
            if (calloutTitle != null)
            {
                calloutTitle.text = title;
                calloutTitle.color = color;
            }
            if (calloutSub != null) calloutSub.text = sub ?? string.Empty;
            _calloutTimer = duration;
        }
    }
}
