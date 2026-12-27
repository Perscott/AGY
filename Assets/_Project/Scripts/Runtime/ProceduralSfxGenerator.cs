using UnityEngine;

namespace SevenEmbers.Unity
{
    /// <summary>
    /// Generates procedural AudioClips at runtime so Deflect clang, Block thud, Swipe whoosh,
    /// Perilous warning, Stagger chime, Deathblow, Flask sip, and Phase shift work out of the box
    /// with zero external audio assets required.
    /// </summary>
    public class ProceduralSfxGenerator : MonoBehaviour
    {
        private static ProceduralSfxGenerator _instance;
        private AudioSource _source;

        private AudioClip _deflectClang;
        private AudioClip _blockThud;
        private AudioClip _swipeWhoosh;
        private AudioClip _slashLight;
        private AudioClip _slashHeavy;
        private AudioClip _perilousWarn;
        private AudioClip _staggerChime;
        private AudioClip _deathblow;
        private AudioClip _playerHit;
        private AudioClip _flaskHeal;
        private AudioClip _phaseRoar;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            BuildAllClips();
        }

        private void BuildAllClips()
        {
            _deflectClang = CreateBellClang(0.32f, new[] { 1180f, 1790f, 2640f, 3920f }, 0.45f);
            _blockThud = CreateSweepTone(0.14f, 300f, 90f, 0.4f);
            _swipeWhoosh = CreateSweepTone(0.12f, 360f, 120f, 0.25f);
            _slashLight = CreateSweepTone(0.14f, 920f, 240f, 0.28f);
            _slashHeavy = CreateSweepTone(0.35f, 420f, 55f, 0.55f);
            _perilousWarn = CreateBellClang(0.28f, new[] { 520f, 740f }, 0.35f);
            _staggerChime = CreateBellClang(0.45f, new[] { 220f, 440f, 660f }, 0.42f);
            _deathblow = CreateSweepTone(0.42f, 260f, 42f, 0.65f);
            _playerHit = CreateSweepTone(0.22f, 160f, 42f, 0.45f);
            _flaskHeal = CreateBellClang(0.38f, new[] { 540f, 810f, 1080f }, 0.30f);
            _phaseRoar = CreateSweepTone(0.55f, 190f, 38f, 0.60f);
        }

        public static void PlayDeflectClang() => Play(_instance?._deflectClang, 1.0f);
        public static void PlayBlockThud() => Play(_instance?._blockThud, 0.85f);
        public static void PlaySwipe() => Play(_instance?._swipeWhoosh, 0.7f);
        public static void PlaySlash(bool heavy) => Play(heavy ? _instance?._slashHeavy : _instance?._slashLight, heavy ? 1.0f : 0.75f);
        public static void PlayPerilousWarning() => Play(_instance?._perilousWarn, 0.9f);
        public static void PlayStaggerChime() => Play(_instance?._staggerChime, 0.95f);
        public static void PlayDeathblow() => Play(_instance?._deathblow, 1.0f);
        public static void PlayPlayerHit() => Play(_instance?._playerHit, 0.95f);
        public static void PlayFlaskHeal() => Play(_instance?._flaskHeal, 0.8f);
        public static void PlayPhaseShiftRoar() => Play(_instance?._phaseRoar, 1.0f);

        private static void Play(AudioClip clip, float volume)
        {
            if (_instance != null && _instance._source != null && clip != null)
            {
                _instance._source.PlayOneShot(clip, volume);
            }
        }

        private static AudioClip CreateBellClang(float duration, float[] freqs, float amp)
        {
            const int sr = 22050;
            int samples = Mathf.Max(1, Mathf.FloorToInt(sr * duration));
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sr;
                float env = Mathf.Exp(-t * (6.5f / duration));
                float s = 0f;
                for (int f = 0; f < freqs.Length; f++)
                {
                    s += Mathf.Sin(2f * Mathf.PI * freqs[f] * t) / (f + 1);
                }
                data[i] = Mathf.Clamp(s * env * amp, -1f, 1f);
            }
            var clip = AudioClip.Create("SfxBell", samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateSweepTone(float duration, float startHz, float endHz, float amp)
        {
            const int sr = 22050;
            int samples = Mathf.Max(1, Mathf.FloorToInt(sr * duration));
            float[] data = new float[samples];
            float phase = 0f;
            for (int i = 0; i < samples; i++)
            {
                float u = (float)i / samples;
                float hz = Mathf.Lerp(startHz, endHz, u);
                phase += 2f * Mathf.PI * hz / sr;
                float env = (1f - u) * (1f - u);
                data[i] = Mathf.Clamp(Mathf.Sin(phase) * env * amp, -1f, 1f);
            }
            var clip = AudioClip.Create("SfxSweep", samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
