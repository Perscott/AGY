using UnityEngine;
using SevenEmbers.Core;

namespace SevenEmbers.Unity
{
    [CreateAssetMenu(fileName = "SinPower_New", menuName = "Seven Embers/Kalıcı Günah Gücü (SinPowerData)")]
    public class SinPowerData : ScriptableObject
    {
        public SinId sinId = SinId.Wrath;
        public string powerName = "Öfke Mührü";
        [TextArea(2, 4)]
        public string loreText = "Zincirlerini kıran kor, savuşturulan her darbede rakibin duruşunu yakar.";

        [Header("Kalıcı Pasif Etki (Üst üste birikir)")]
        public float passiveValue = 8f;

        [Header("Aktif Günah Yeteneği (Sol + Sağ Basılı Tutma)")]
        public string activeArtName = "Kızıl Patlama";
        [TextArea(2, 3)]
        public string activeArtDescription = "Yakın menzilde alevli şok darbesiyle ağır duruş hasarı vurur.";
        public AttackMoveData activeArtMove;
        public float activeArtDamage = 75f;
        public float activeArtPostureDamage = 48f;
        public Color themeColor = new Color(0.94f, 0.27f, 0.22f, 1f);

        public SinPowerSpec ToSpec()
        {
            return new SinPowerSpec(
                sinId,
                powerName,
                loreText,
                passiveValue,
                activeArtName,
                activeArtDamage,
                activeArtPostureDamage);
        }
    }
}
