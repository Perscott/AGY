using UnityEngine;
using UnityEngine.UI;
using SevenEmbers.Core;

namespace SevenEmbers.Unity
{
    /// <summary>
    /// Hub_Sanctuary UI: Wrath Gate entry button + summary of permanent unlocked Sin Passives
    /// and equipped Dual-Hold Active Sin Art (locked until Wrath is defeated).
    /// </summary>
    public class SanctuaryUI : MonoBehaviour
    {
        public Text titleText;
        public Text permanentPowersText;
        public Button enterWrathButton;

        private void Start()
        {
            RefreshView();
            if (enterWrathButton != null)
            {
                enterWrathButton.onClick.RemoveAllListeners();
                enterWrathButton.onClick.AddListener(() => GameSessionManager.Instance?.StartWrathExpedition());
            }
        }

        public void RefreshView()
        {
            var session = GameSessionManager.Instance;
            if (session == null) return;
            var save = session.SaveData;

            if (titleText != null)
                titleText.text = "SEVEN EMBERS — İLK OCAK";

            if (permanentPowersText != null)
            {
                if (save == null || !save.HasAnySinArt)
                {
                    permanentPowersText.text = "Kalıcı Günah Mühürleri: Henüz yok.\n1. Günah Öfke'yi (20. Aşama) yenerek ilk kalıcı mührünü ve Sol+Sağ Günah Yeteneğini aç!";
                }
                else
                {
                    string artName = session.GetEquippedSinPowerData() != null
                        ? session.GetEquippedSinPowerData().activeArtName
                        : save.GetEquippedSinArt().ToString();
                    permanentPowersText.text = $"Aktif Kalıcı Pasifler: {save.UnlockedSinPassives.Count} Günah Mührü (Öfke Mührü aktif)\nDonatılmış Sol+Sağ Yetenek: {artName}";
                }
            }
        }
    }
}
