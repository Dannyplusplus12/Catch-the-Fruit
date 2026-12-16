using UnityEngine;

namespace CatchTheFruit
{
    [RequireComponent(typeof(AudioSource))]
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Optional Custom Clip Overrides")]
        [SerializeField] private AudioClip catchPopClip;
        [SerializeField] private AudioClip comboChimeClip;
        [SerializeField] private AudioClip starfruitFanfareClip;
        [SerializeField] private AudioClip spillWhooshClip;
        [SerializeField] private AudioClip lifeLostClip;
        [SerializeField] private AudioClip bombBoomClip;
        [SerializeField] private AudioClip buttonClickClip;
        [SerializeField] private AudioClip cashOutClip;
        [SerializeField] private AudioClip emptyThudClip;

        [Header("Volume Settings")]
        [SerializeField, Range(0f, 1f)] private float masterVolume = 0.8f;

        private AudioSource _sfxSource;
        private AudioClip _procCatchPop;
        private AudioClip _procComboChime;
        private AudioClip _procStarfruit;
        private AudioClip _procSpillWhoosh;
        private AudioClip _procLifeLost;
        private AudioClip _procBombBoom;
        private AudioClip _procClick;
        private AudioClip _procCashOut;
        private AudioClip _procEmptyThud;

        private const int SampleRate = 44100;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _sfxSource = GetComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;

            GenerateProceduralClips();
        }

        public void PlayCatchPop(float pitch = 1f)
        {
            PlayClip(catchPopClip != null ? catchPopClip : _procCatchPop, 0.72f, pitch);
        }

        public void PlayComboChime(int comboMultiplier)
        {
            float pitch = 0.95f + Mathf.Clamp(comboMultiplier - 1, 0, 5) * 0.12f;
            PlayClip(comboChimeClip != null ? comboChimeClip : _procComboChime, 0.80f, pitch);
        }

        public void PlayStarfruitFanfare()
        {
            PlayClip(starfruitFanfareClip != null ? starfruitFanfareClip : _procStarfruit, 0.88f, 1f);
        }

        public void PlaySpillWhoosh()
        {
            PlayClip(spillWhooshClip != null ? spillWhooshClip : _procSpillWhoosh, 0.70f, Random.Range(0.92f, 1.08f));
        }

        public void PlayLifeLost()
        {
            PlayClip(lifeLostClip != null ? lifeLostClip : _procLifeLost, 0.78f, 1f);
        }

        public void PlayBombBoom()
        {
            PlayClip(bombBoomClip != null ? bombBoomClip : _procBombBoom, 0.95f, Random.Range(0.94f, 1.04f));
        }

        public void PlayButtonClick()
        {
            PlayClip(buttonClickClip != null ? buttonClickClip : _procClick, 0.55f, 1.05f);
        }

        public void PlayCashOut(float multiplier)
        {
            float pitch = Mathf.Clamp(0.95f + (multiplier - 1f) * 0.14f, 0.95f, 1.55f);
            PlayClip(cashOutClip != null ? cashOutClip : _procCashOut, 0.86f, pitch);
        }

        public void PlayEmptyThud()
        {
            PlayClip(emptyThudClip != null ? emptyThudClip : _procEmptyThud, 0.55f, 0.92f);
        }

        public void PlayTallyTick(int index)
        {
            float pitch = Mathf.Clamp(0.92f + index * 0.065f, 0.92f, 2.0f);
            PlayClip(catchPopClip != null ? catchPopClip : _procCatchPop, 0.78f, pitch);
        }

        private void PlayClip(AudioClip clip, float volumeScale, float pitch)
        {
            if (clip == null || _sfxSource == null) return;
            _sfxSource.pitch = Mathf.Clamp(pitch, 0.5f, 2.2f);
            _sfxSource.PlayOneShot(clip, volumeScale * masterVolume);
        }

        private void GenerateProceduralClips()
        {
            _procCatchPop = CreateSweepPop("Proc_CatchPop", 0.12f, 340f, 820f);
            _procComboChime = CreateChordChime("Proc_ComboChime", 0.34f, new[] { 523.25f, 659.25f, 783.99f, 1046.5f });
            _procStarfruit = CreateArpeggio("Proc_Starfruit", 0.48f, new[] { 587.33f, 739.99f, 880f, 1174.66f, 1479.98f });
            _procSpillWhoosh = CreateWhoosh("Proc_SpillWhoosh", 0.24f, 520f, 160f);
            _procLifeLost = CreateDoubleDrop("Proc_LifeLost", 0.30f, 290f, 175f);
            _procBombBoom = CreateExplosion("Proc_BombBoom", 0.52f);
            _procClick = CreateSweepPop("Proc_Click", 0.06f, 620f, 920f);
            _procCashOut = CreateArpeggio("Proc_CashOut", 0.36f, new[] { 659.25f, 880f, 1046.5f, 1318.51f });
            _procEmptyThud = CreateSweepPop("Proc_EmptyThud", 0.10f, 160f, 95f);
        }

        private static AudioClip CreateSweepPop(string name, float duration, float startHz, float endHz)
        {
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            float phase = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float env = Mathf.Sin(t * Mathf.PI) * Mathf.Pow(1f - t, 0.7f);
                float freq = Mathf.Lerp(startHz, endHz, Mathf.Pow(t, 0.5f));
                phase += (2f * Mathf.PI * freq) / SampleRate;
                data[i] = (Mathf.Sin(phase) * 0.75f + Mathf.Sin(phase * 2f) * 0.25f) * env * 0.7f;
            }

            return BuildClip(name, data);
        }

        private static AudioClip CreateChordChime(string name, float duration, float[] freqs)
        {
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];

            for (int i = 0; i < count; i++)
            {
                float sec = (float)i / SampleRate;
                float t = (float)i / count;
                float env = Mathf.Min(1f, t * 25f) * Mathf.Exp(-t * 5.2f);
                float sample = 0f;
                for (int f = 0; f < freqs.Length; f++)
                {
                    sample += Mathf.Sin(2f * Mathf.PI * freqs[f] * sec);
                }
                data[i] = (sample / freqs.Length) * env * 0.75f;
            }

            return BuildClip(name, data);
        }

        private static AudioClip CreateArpeggio(string name, float duration, float[] notes)
        {
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            float noteDur = duration / notes.Length;

            for (int i = 0; i < count; i++)
            {
                float sec = (float)i / SampleRate;
                int idx = Mathf.Min(notes.Length - 1, Mathf.FloorToInt(sec / noteDur));
                float localT = (sec - idx * noteDur) / noteDur;
                float env = Mathf.Min(1f, localT * 18f) * Mathf.Exp(-localT * 3.5f);
                float freq = notes[idx];
                data[i] = (Mathf.Sin(2f * Mathf.PI * freq * sec) * 0.7f +
                           Mathf.Sin(2f * Mathf.PI * freq * 2f * sec) * 0.3f) * env * 0.75f;
            }

            return BuildClip(name, data);
        }

        private static AudioClip CreateWhoosh(string name, float duration, float startHz, float endHz)
        {
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            float phase = 0f;
            float lp = 0f;
            var rng = new System.Random(1337);

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float env = Mathf.Sin(t * Mathf.PI) * (1f - t * 0.4f);
                float freq = Mathf.Lerp(startHz, endHz, t);
                phase += (2f * Mathf.PI * freq) / SampleRate;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, noise, 0.12f);
                data[i] = (Mathf.Sin(phase) * 0.45f + lp * 0.55f) * env * 0.65f;
            }

            return BuildClip(name, data);
        }

        private static AudioClip CreateDoubleDrop(string name, float duration, float firstHz, float secondHz)
        {
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];

            for (int i = 0; i < count; i++)
            {
                float sec = (float)i / SampleRate;
                float t = (float)i / count;
                float freq = t < 0.45f ? firstHz : secondHz;
                float localT = t < 0.45f ? t / 0.45f : (t - 0.45f) / 0.55f;
                float env = Mathf.Min(1f, localT * 20f) * Mathf.Exp(-localT * 4.2f);
                data[i] = (Mathf.Sin(2f * Mathf.PI * freq * sec) * 0.75f +
                           Mathf.Sin(2f * Mathf.PI * freq * 0.5f * sec) * 0.25f) * env * 0.7f;
            }

            return BuildClip(name, data);
        }

        private static AudioClip CreateExplosion(string name, float duration)
        {
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            float phase = 0f;
            float lp = 0f;
            var rng = new System.Random(9001);

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float subEnv = Mathf.Exp(-t * 6.5f);
                float noiseEnv = Mathf.Exp(-t * 4.8f);
                float subFreq = Mathf.Lerp(135f, 34f, Mathf.Pow(t, 0.4f));
                phase += (2f * Mathf.PI * subFreq) / SampleRate;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, noise, Mathf.Lerp(0.35f, 0.04f, t));
                float sample = Mathf.Sin(phase) * subEnv * 0.85f + lp * noiseEnv * 0.75f;
                data[i] = Mathf.Clamp(sample, -0.95f, 0.95f);
            }

            return BuildClip(name, data);
        }

        private static AudioClip BuildClip(string name, float[] samples)
        {
            AudioClip clip = AudioClip.Create(name, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
