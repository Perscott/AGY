using UnityEngine;
using SevenEmbers.Core;

namespace SevenEmbers.Unity
{
    [CreateAssetMenu(fileName = "Relic_New", menuName = "Seven Embers/Sefer İçi Yadigâr (RelicData)")]
    public class RelicData : ScriptableObject
    {
        public string relicId;
        public string displayName;
        [TextArea(2, 3)]
        public string description;
        public RelicModifierType modifierType;
        [Tooltip("Seviye 1, Seviye 2 ve Seviye 3 değerleri")]
        public float[] tierValues = new float[3] { 0.15f, 0.25f, 0.35f };
        public Color badgeColor = new Color(0.95f, 0.58f, 0.20f, 1f);

        public RelicSpec ToSpec()
        {
            float[] values = (tierValues != null && tierValues.Length >= 3)
                ? tierValues
                : new float[] { 0.15f, 0.25f, 0.35f };
            return new RelicSpec(relicId, displayName, description, modifierType, values);
        }
    }
}
