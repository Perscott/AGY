using UnityEngine;
using SevenEmbers.Core;

namespace SevenEmbers.Unity
{
    [CreateAssetMenu(fileName = "Move_New", menuName = "Seven Embers/Saldırı Hareketi (AttackMoveData)")]
    public class AttackMoveData : ScriptableObject
    {
        [Header("Kimlik")]
        [Tooltip("Benzersiz hareket kimliği")]
        public string moveId;
        [Tooltip("Oyunda/Inspector'da görünen ad")]
        public string displayName;
        [Tooltip("Animator trigger adı (Humanoid/Mixamo klip tetikleyicisi)")]
        public string animationTrigger = "Attack";

        [Header("Saldırı Türü ve Okuma Kuralı")]
        [Tooltip("Normal = Deflect, Sweep_Jump = Yukarı Zıpla, Thrust_Sidestep = Yana Kaç, Heavy_Backstep = Geri Kaç")]
        public AttackCategory attackCategory = AttackCategory.Normal;

        [Header("Hasar ve Duruş")]
        public float damage = 18f;
        public float postureDamage = 22f;

        [Header("Zamanlama (Animasyon Event + Normalize Yedek)")]
        [Tooltip("Saldırı hazırlık ve vuruş toplam süresi (sn)")]
        public float windupDuration = 0.65f;
        [Tooltip("Kusursuz deflect/kaçınma penceresi süresi (sn)")]
        public float deflectWindowDuration = 0.18f;
        [Range(0.1f, 0.95f)]
        [Tooltip("Normalize zamanda (0-1) tehlike işareti başlangıcı")]
        public float telegraphStartNorm = 0.18f;
        [Range(0.2f, 0.95f)]
        [Tooltip("Normalize zamanda (0-1) deflect penceresi açılışı (Animation Event yedeği)")]
        public float deflectWindowStartNorm = 0.62f;
        [Range(0.3f, 0.98f)]
        [Tooltip("Normalize zamanda (0-1) darbe anı (Animation Event yedeği)")]
        public float impactTimeNorm = 0.85f;
        [Tooltip("Saldırı sonrası toparlanma süresi (sn)")]
        public float recoveryDuration = 0.45f;

        [Header("His ve Efekt")]
        public float hitstopDuration = 0.055f;
        public GameObject telegraphVfxPrefab;
        public AudioClip sfxClip;

        public AttackSpec ToSpec()
        {
            return new AttackSpec(
                moveId,
                displayName,
                attackCategory,
                damage,
                postureDamage,
                windupDuration,
                deflectWindowDuration,
                deflectWindowStartNorm,
                impactTimeNorm);
        }
    }
}
