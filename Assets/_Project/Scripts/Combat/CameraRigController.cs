using UnityEngine;

namespace SevenEmbers.Unity
{
    /// <summary>
    /// Locked 3/4 Landscape arena camera inspired by Ronin: The Last Samurai,
    /// with spring-damped trauma shake and subtle zoom punch on Perfect Deflect & Deathblow.
    /// </summary>
    public class CameraRigController : MonoBehaviour
    {
        public Vector3 basePosition = new Vector3(-0.4f, 4.6f, -9.2f);
        public Vector3 lookTarget = new Vector3(0.3f, 1.45f, 0f);
        public float baseFov = 42f;

        private Camera _cam;
        private float _trauma;
        private float _zoomPunch;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            if (_cam != null) _cam.fieldOfView = baseFov;
            transform.position = basePosition;
            transform.LookAt(lookTarget);
        }

        public void AddImpactFeedback(float shakeAmount, float zoomAmount)
        {
            _trauma = Mathf.Clamp01(_trauma + shakeAmount);
            _zoomPunch = Mathf.Clamp(_zoomPunch + zoomAmount, 0f, 8f);
        }

        private void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            _trauma = Mathf.Max(0f, _trauma - dt * 2.8f);
            _zoomPunch = Mathf.Max(0f, _zoomPunch - dt * 16f);

            float shake = _trauma * _trauma * 0.45f;
            Vector3 offset = new Vector3(
                (Mathf.PerlinNoise(Time.unscaledTime * 28f, 0f) - 0.5f) * shake,
                (Mathf.PerlinNoise(0f, Time.unscaledTime * 28f) - 0.5f) * shake,
                0f);

            transform.position = basePosition + offset;
            transform.LookAt(lookTarget);
            if (_cam != null) _cam.fieldOfView = baseFov - _zoomPunch;
        }
    }
}
