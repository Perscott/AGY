using UnityEngine;
using UnityEngine.UI;
using SevenEmbers.Core;

namespace SevenEmbers.Unity
{
    /// <summary>
    /// Hub_Sanctuary UI layered over the live 3D Campfire scene:
    /// - Chapter 1: Wrath 20-Stage Expedition button
    /// - Quick Duel Practice buttons (Stage 1 Swordsman, Stage 10 Mini-Boss, Stage 20 Wrath Boss)
    /// - 7 Sins Gate progression bar & permanent Sin Seals summary
    /// - Toggleable Turkish Controls & Combat Discipline Guide modal
    /// </summary>
    public class SanctuaryUI : MonoBehaviour
    {
        public Text titleText;
        public Text subtitleText;
        public Text permanentPowersText;
        public Text sinGatesStripText;

        public Button enterWrathButton;
        public Button quickDuelStage1Button;
        public Button quickDuelMiniBossButton;
        public Button quickDuelBossButton;
        public Button controlsGuideButton;

        public GameObject controlsModal;
        public Button closeControlsButton;

        private void Start()
        {
            RefreshView();

            if (enterWrathButton != null)
            {
                enterWrathButton.onClick.RemoveAllListeners();
                enterWrathButton.onClick.AddListener(() => GameSessionManager.Instance?.StartWrathExpedition());
            }
            if (quickDuelStage1Button != null)
            {
                quickDuelStage1Button.onClick.RemoveAllListeners();
                quickDuelStage1Button.onClick.AddListener(() => GameSessionManager.Instance?.StartQuickDuel(1));
            }
            if (quickDuelMiniBossButton != null)
            {
                quickDuelMiniBossButton.onClick.RemoveAllListeners();
                quickDuelMiniBossButton.onClick.AddListener(() => GameSessionManager.Instance?.StartQuickDuel(10));
            }
            if (quickDuelBossButton != null)
            {
                quickDuelBossButton.onClick.RemoveAllListeners();
                quickDuelBossButton.onClick.AddListener(() => GameSessionManager.Instance?.StartQuickDuel(20));
            }
            if (controlsGuideButton != null)
            {
                controlsGuideButton.onClick.RemoveAllListeners();
                controlsGuideButton.onClick.AddListener(() =>
                {
                    if (controlsModal != null) controlsModal.SetActive(true);
                });
            }
            if (closeControlsButton != null)
            {
                closeControlsButton.onClick.RemoveAllListeners();
                closeControlsButton.onClick.AddListener(() =>
                {
                    if (controlsModal != null) controlsModal.SetActive(false);
                });
            }
            if (controlsModal != null) controlsModal.SetActive(false);
        }

        public void RefreshView()
        {
            var session = GameSessionManager.Instance;
            if (session == null) return;
            var save = session.SaveData;

            if (titleText != null)
                titleText.text = "SEVEN EMBERS — YEDİ OCAK";

            if (subtitleText != null)
                subtitleText.text = "Karanlık yutar. Sadece çelik ve zamanlama hayatta tutar.";

            if (sinGatesStripText != null)
            {
                string wrathBadge = save != null && save.UnlockedSinPassives.Contains(SinId.Wrath) ? "[✓ I. ÖFKE]" : "[▶ I. ÖFKE — AKTİF]";
                sinGatesStripText.text = $"{wrathBadge}   ·   🔒 II. Açgözlülük   ·   🔒 III. Tembellik   ·   🔒 IV. Oburluk   ·   🔒 V. Kıskançlık   ·   🔒 VI. Şehvet   ·   🔒 VII. Kibir";
            }

            if (permanentPowersText != null)
            {
                if (save == null || !save.HasAnySinArt)
                {
                    permanentPowersText.text = "KALICI GÜNAH MÜHÜRLERİ: Henüz mühür kırılmadı.\n20. Aşamada Öfke: Kızıl Oni'yi yen → Kalıcı Öfke Mührü + Sol+Sağ Günah Yeteneği açılır!";
                }
                else
                {
                    string artName = session.GetEquippedSinPowerData() != null
                        ? session.GetEquippedSinPowerData().activeArtName
                        : save.GetEquippedSinArt().ToString();
                    permanentPowersText.text = $"AKTİF KALICI PASİFLER: {save.UnlockedSinPassives.Count} Günah Mührü (Öfke Mührü +%15 Duruş Hasarı)\nDONATILMIŞ SOL+SAĞ YETENEK: {artName} (Ölümde asla sıfırlanmaz)";
                }
            }
        }
    }
}
