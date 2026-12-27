using System.Collections;
using UnityEngine;

namespace SevenEmbers.Unity
{
    public class HitstopController : MonoBehaviour
    {
        public static HitstopController Instance { get; private set; }
        private Coroutine _activeRoutine;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public void Trigger(float durationSeconds, float timeScale = 0.04f)
        {
            if (durationSeconds <= 0f) return;
            if (_activeRoutine != null) StopCoroutine(_activeRoutine);
            _activeRoutine = StartCoroutine(DoHitstop(durationSeconds, timeScale));
        }

        private IEnumerator DoHitstop(float duration, float scale)
        {
            Time.timeScale = Mathf.Clamp(scale, 0.01f, 0.25f);
            yield return new WaitForSecondsRealtime(duration);
            Time.timeScale = 1f;
            _activeRoutine = null;
        }

        private void OnDisable()
        {
            Time.timeScale = 1f;
        }
    }
}
