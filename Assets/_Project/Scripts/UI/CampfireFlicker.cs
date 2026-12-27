using UnityEngine;

namespace SevenEmbers.Unity
{
    /// <summary>
    /// Animates the 3D İlk Ocak (First Campfire) flame core, warm flickering light,
    /// and rising ember particles in Hub_Sanctuary.
    /// </summary>
    public class CampfireFlicker : MonoBehaviour
    {
        public Light fireLight;
        public Transform flameCore;
        public float baseIntensity = 3.2f;

        private Vector3 _baseScale = Vector3.one;

        private void Start()
        {
            if (flameCore != null) _baseScale = flameCore.localScale;
            CombatVfxFactory.CreateAmbientEmbers(transform.position + new Vector3(0f, 0.35f, 0f), 1.4f);
        }

        private void Update()
        {
            float t = Time.time;
            float n = Mathf.Sin(t * 7.5f) * 0.14f + Mathf.Sin(t * 13.2f) * 0.08f;
            if (fireLight != null)
            {
                fireLight.intensity = baseIntensity + n * 2.2f;
            }
            if (flameCore != null)
            {
                flameCore.localScale = new Vector3(
                    _baseScale.x * (1f + n * 0.4f),
                    _baseScale.y * (1f + n * 0.9f),
                    _baseScale.z * (1f + n * 0.4f));
            }
        }
    }
}
