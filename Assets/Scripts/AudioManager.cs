using System;
using System.Collections;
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
        [SerializeField] private AudioClip healChimeClip;
        [SerializeField] private AudioClip bgmLoopClip;

        [Header("Volume Settings")]
        [SerializeField, Range(0f, 1f)] private float masterVolume = 0.85f;
        [SerializeField, Range(0f, 1f)] private float bgmBaseVolume = 0.28f;
        [SerializeField, Range(0f, 1f)] private float bgmPausedVolume = 0.10f;

        private const string MutePrefKey = "CatchTheFruit_AudioMuted";
        private const int SampleRate = 44100;

        private AudioSource _sfxSource;
        private AudioSource _bgmSource;
        private AudioLowPassFilter _bgmLowPass;

        private AudioClip _procCatchPop;
        private AudioClip _procComboChime;
        private AudioClip _procStarfruit;
        private AudioClip _procSpillWhoosh;
        private AudioClip _procLifeLost;
        private AudioClip _procBombBoom;
        private AudioClip _procClick;
        private AudioClip _procCashOut;
        private AudioClip _procEmptyThud;
        private AudioClip _procHealChime;
        private AudioClip _procEventStart;
        private AudioClip _procEventEnd;
        private AudioClip _procUpgradeBuy;
        private AudioClip _procReviveSuccess;
        private AudioClip _procCountdownTick;
        private AudioClip _procCountdownGo;
        private AudioClip _procBgmLoop;

        private bool _isMuted;
        private bool _isPaused;
        private float _bgmDuckFactor = 1f;
        private float _bgmDuckCutoff = 22000f;
        private Coroutine _duckCoroutine;
        private bool _subscribedToGameManager;

        public bool IsMuted => _isMuted;
        public event Action<bool> OnMuteChanged;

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

            _isMuted = PlayerPrefs.GetInt(MutePrefKey, 0) == 1;

            SetupDedicatedBgmPlayer();
            GenerateProceduralClips();
            ApplyMuteAndVolumeState();
        }

        private void OnEnable()
        {
            TrySubscribeGameState();
        }

        private void Start()
        {
            TrySubscribeGameState();
            if (GameManager.Instance != null)
            {
                HandleGameStateChanged(GameManager.Instance.CurrentState);
            }
        }

        private void OnDestroy()
        {
            if (_subscribedToGameManager && GameManager.Instance != null)
            {
                GameManager.Instance.OnGameStateChanged -= HandleGameStateChanged;
            }
        }

        private void TrySubscribeGameState()
        {
            if (_subscribedToGameManager || GameManager.Instance == null) return;
            GameManager.Instance.OnGameStateChanged += HandleGameStateChanged;
            _subscribedToGameManager = true;
        }

        private void SetupDedicatedBgmPlayer()
        {
            // Dedicated child GameObject so the AudioLowPassFilter ducks ONLY BGM and never muffles SFX
            Transform existing = transform.Find("BGMPlayer");
            GameObject bgmGo = existing != null ? existing.gameObject : new GameObject("BGMPlayer");
            bgmGo.transform.SetParent(transform, false);

            _bgmSource = bgmGo.GetComponent<AudioSource>();
            if (_bgmSource == null) _bgmSource = bgmGo.AddComponent<AudioSource>();
            _bgmSource.playOnAwake = false;
            _bgmSource.loop = true;
            _bgmSource.spatialBlend = 0f;
            _bgmSource.priority = 128;

            _bgmLowPass = bgmGo.GetComponent<AudioLowPassFilter>();
            if (_bgmLowPass == null) _bgmLowPass = bgmGo.AddComponent<AudioLowPassFilter>();
            _bgmLowPass.cutoffFrequency = 22000f;
            _bgmLowPass.lowpassResonanceQ = 1.0f;
        }

        private void HandleGameStateChanged(GameState state)
        {
            if (state == GameState.Playing)
            {
                _isPaused = false;
                StartBgmIfNeeded();
                ApplyMuteAndVolumeState();
            }
            else if (state == GameState.Paused || state == GameState.RevivePrompt || state == GameState.ReviveCountdown)
            {
                _isPaused = true;
                ApplyMuteAndVolumeState();
            }
            else if (state == GameState.Tallying)
            {
                _isPaused = false;
                ApplyMuteAndVolumeState();
            }
            else // MainMenu or GameOver
            {
                _isPaused = false;
                if (_bgmSource != null && _bgmSource.isPlaying)
                {
                    _bgmSource.Stop();
                }
            }
        }

        private void StartBgmIfNeeded()
        {
            if (_bgmSource == null) return;
            AudioClip targetClip = bgmLoopClip != null ? bgmLoopClip : _procBgmLoop;
            if (targetClip == null) return;

            if (_bgmSource.clip != targetClip)
            {
                _bgmSource.clip = targetClip;
            }
            if (!_bgmSource.isPlaying)
            {
                _bgmSource.Play();
            }
        }

        public void ToggleMute()
        {
            SetMuted(!_isMuted);
        }

        public void SetMuted(bool muted)
        {
            _isMuted = muted;
            PlayerPrefs.SetInt(MutePrefKey, _isMuted ? 1 : 0);
            PlayerPrefs.Save();
            ApplyMuteAndVolumeState();
            OnMuteChanged?.Invoke(_isMuted);

            if (!_isMuted)
            {
                PlayButtonClick();
            }
        }

        private void ApplyMuteAndVolumeState()
        {
            if (_sfxSource != null)
            {
                _sfxSource.mute = _isMuted;
            }

            if (_bgmSource != null)
            {
                _bgmSource.mute = _isMuted;
                float targetBase = _isPaused ? bgmPausedVolume : bgmBaseVolume;
                _bgmSource.volume = targetBase * _bgmDuckFactor;
            }

            if (_bgmLowPass != null)
            {
                float pauseCutoff = _isPaused ? 2200f : 22000f;
                _bgmLowPass.cutoffFrequency = Mathf.Min(pauseCutoff, _bgmDuckCutoff);
            }
        }

        // ------------------------------------------------------------------
        // Public SFX Triggers
        // ------------------------------------------------------------------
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

        public void PlayHealChime()
        {
            PlayClip(healChimeClip != null ? healChimeClip : _procHealChime, 0.92f, 1f);
        }

        public void PlaySpillWhoosh()
        {
            PlayClip(spillWhooshClip != null ? spillWhooshClip : _procSpillWhoosh, 0.70f, UnityEngine.Random.Range(0.92f, 1.08f));
        }

        public void PlayLifeLost()
        {
            PlayClip(lifeLostClip != null ? lifeLostClip : _procLifeLost, 0.78f, 1f);
        }

        public void PlayBombBoom()
        {
            if (_isMuted || _sfxSource == null) return;
            AudioClip clip = bombBoomClip != null ? bombBoomClip : _procBombBoom;
            if (clip == null) return;

            // Play at full impact volume (1.0f) and briefly low-pass duck the BGM for 0.4s
            _sfxSource.pitch = UnityEngine.Random.Range(0.96f, 1.03f);
            _sfxSource.PlayOneShot(clip, 1.0f);
            TriggerBgmLowPassDuck(0.40f);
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

        public void PlayEventStart()
        {
            PlayClip(_procEventStart, 0.92f, 1f);
        }

        public void PlayEventEnd()
        {
            PlayClip(_procEventEnd, 0.76f, 1f);
        }

        public void PlayUpgradeBuy()
        {
            PlayClip(_procUpgradeBuy, 0.88f, 1f);
        }

        public void PlayEventUnlock()
        {
            PlayClip(_procEventStart != null ? _procEventStart : _procUpgradeBuy, 0.92f, 1.08f);
        }

        public void PlayCoinChime()
        {
            PlayClip(comboChimeClip != null ? comboChimeClip : _procComboChime, 0.82f, 1.24f);
        }

        public void PlayReviveSuccess()
        {
            PlayClip(_procReviveSuccess, 0.95f, 1f);
        }

        public void PlayCountdownBeep(bool isGo)
        {
            PlayClip(isGo ? _procCountdownGo : _procCountdownTick, isGo ? 0.90f : 0.74f, 1f);
        }

        private void PlayClip(AudioClip clip, float volumeScale, float pitch)
        {
            if (_isMuted || clip == null || _sfxSource == null) return;
            _sfxSource.pitch = Mathf.Clamp(pitch, 0.5f, 2.2f);
            _sfxSource.PlayOneShot(clip, volumeScale * masterVolume);
        }

        private void TriggerBgmLowPassDuck(float duration)
        {
            if (_duckCoroutine != null)
            {
                StopCoroutine(_duckCoroutine);
            }
            _duckCoroutine = StartCoroutine(BgmDuckRoutine(duration));
        }

        private IEnumerator BgmDuckRoutine(float duration)
        {
            // Immediate hard duck so explosion cuts through the mix cleanly
            _bgmDuckFactor = 0.25f;
            _bgmDuckCutoff = 360f;
            ApplyMuteAndVolumeState();

            float holdTime = duration * 0.45f;
            float releaseTime = Mathf.Max(0.05f, duration - holdTime);

            float elapsed = 0f;
            while (elapsed < holdTime)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            elapsed = 0f;
            while (elapsed < releaseTime)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / releaseTime);
                float eased = t * t * (3f - 2f * t);
                _bgmDuckFactor = Mathf.Lerp(0.25f, 1.0f, eased);
                _bgmDuckCutoff = Mathf.Lerp(360f, 22000f, eased * eased);
                ApplyMuteAndVolumeState();
                yield return null;
            }

            _bgmDuckFactor = 1f;
            _bgmDuckCutoff = 22000f;
            ApplyMuteAndVolumeState();
            _duckCoroutine = null;
        }

        // ------------------------------------------------------------------
        // Procedural DSP Generators
        // ------------------------------------------------------------------
        private void GenerateProceduralClips()
        {
            _procCatchPop = CreateSweepPop("Proc_CatchPop", 0.12f, 340f, 820f);
            _procComboChime = CreateChordChime("Proc_ComboChime", 0.34f, new[] { 523.25f, 659.25f, 783.99f, 1046.5f });
            _procStarfruit = CreateArpeggio("Proc_Starfruit", 0.48f, new[] { 587.33f, 739.99f, 880f, 1174.66f, 1479.98f });
            _procHealChime = CreateArpeggio("Proc_HealChime", 0.52f, new[] { 523.25f, 659.25f, 783.99f, 1046.50f, 1318.51f, 1567.98f });
            _procSpillWhoosh = CreateWhoosh("Proc_SpillWhoosh", 0.24f, 520f, 160f);
            _procLifeLost = CreateDoubleDrop("Proc_LifeLost", 0.30f, 290f, 175f);
            _procBombBoom = CreateHeavyExplosion("Proc_BombBoom", 1.10f);
            _procClick = CreateSweepPop("Proc_Click", 0.06f, 620f, 920f);
            _procCashOut = CreateArpeggio("Proc_CashOut", 0.36f, new[] { 659.25f, 880f, 1046.5f, 1318.51f });
            _procEmptyThud = CreateSweepPop("Proc_EmptyThud", 0.10f, 160f, 95f);
            _procEventStart = CreateArpeggio("Proc_EventStart", 0.56f, new[] { 523.25f, 659.25f, 783.99f, 1046.50f, 1318.51f, 1567.98f, 2093.00f });
            _procEventEnd = CreateArpeggio("Proc_EventEnd", 0.34f, new[] { 1046.50f, 783.99f, 659.25f, 523.25f });
            _procUpgradeBuy = CreateArpeggio("Proc_UpgradeBuy", 0.36f, new[] { 587.33f, 880.00f, 1174.66f, 1760.00f });
            _procReviveSuccess = CreateArpeggio("Proc_ReviveSuccess", 0.62f, new[] { 523.25f, 659.25f, 783.99f, 1046.50f, 1318.51f, 1567.98f });
            _procCountdownTick = CreateSweepPop("Proc_CountdownTick", 0.11f, 540f, 680f);
            _procCountdownGo = CreateChordChime("Proc_CountdownGo", 0.34f, new[] { 523.25f, 659.25f, 783.99f, 1046.50f });
            _procBgmLoop = CreateUpbeatArcadeBgm("Proc_ArcadeBGM_124BPM");
        }

        private static float SoftTanh(float x)
        {
            return (float)Math.Tanh(x);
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

        /// <summary>
        /// Heavy 3-band procedural bomb explosion (1.1s):
        /// 1. Sub-Bass Punch (0-250ms): 130Hz -> 28Hz sine sweep + Tanh saturation
        /// 2. Mid Crunch Crack (0-180ms): Resonant band-pass noise burst (400Hz-800Hz)
        /// 3. Low Rumble Tail (100-1100ms): Low-pass filtered brown noise decaying with Exp(-t * 4.5f)
        /// </summary>
        private static AudioClip CreateHeavyExplosion(string name, float duration)
        {
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            var rng = new System.Random(9001);

            float subPhase = 0f;

            // Pink noise filter states (Paul Kellet's approximation) for crunchy mid burst
            float p0 = 0f, p1 = 0f, p2 = 0f;
            // 2-pole State Variable Filter (Bandpass 400-800Hz)
            float svfLow = 0f, svfBand = 0f;

            // Brown noise integrator + 1-pole low-pass for heavy sub-rumble tail
            float brown = 0f;
            float rumbleLp = 0f;

            float peak = 0.001f;

            for (int i = 0; i < count; i++)
            {
                float sec = (float)i / SampleRate;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);

                // --- Band 1: Sub-Bass Punch (0ms - 250ms) ---
                float subBand = 0f;
                if (sec <= 0.28f)
                {
                    float u = Mathf.Clamp01(sec / 0.25f);
                    float freq = Mathf.Lerp(130f, 28f, Mathf.Pow(u, 0.42f));
                    subPhase += (2f * Mathf.PI * freq) / SampleRate;
                    float attack = Mathf.Clamp01(sec / 0.003f);
                    float decay = Mathf.Exp(-u * 3.8f) * (1f - Mathf.SmoothStep(0.82f, 1.0f, u));
                    float rawSub = Mathf.Sin(subPhase) * attack * decay;
                    // Soft-clip saturation via Tanh for deep chest-thump harmonics
                    subBand = SoftTanh(rawSub * 2.4f) * 0.92f;
                }

                // --- Band 2: Mid Crunch Crack (0ms - 180ms) ---
                p0 = 0.99765f * p0 + white * 0.0990460f;
                p1 = 0.96300f * p1 + white * 0.2965164f;
                p2 = 0.57000f * p2 + white * 1.0526913f;
                float pink = (p0 + p1 + p2 + white * 0.1848f) * 0.22f;

                float midBand = 0f;
                if (sec <= 0.22f)
                {
                    float u = Mathf.Clamp01(sec / 0.18f);
                    // Resonant bandpass sweeping 780Hz down to 410Hz
                    float bpFreq = Mathf.Lerp(780f, 410f, u);
                    float f = 2f * Mathf.Sin(Mathf.PI * bpFreq / SampleRate);
                    float q = 0.58f; // crisp resonant punch
                    float high = pink - svfLow - q * svfBand;
                    svfBand += f * high;
                    svfLow += f * svfBand;

                    float attack = Mathf.Clamp01(sec / 0.0015f);
                    float env = attack * Mathf.Exp(-u * 4.4f);
                    // Blend resonant mid crack with brief initial transient snap
                    float snap = sec < 0.022f ? white * (1f - sec / 0.022f) * 0.35f : 0f;
                    midBand = SoftTanh((svfBand * 2.2f + snap) * env * 1.55f) * 0.85f;
                }

                // --- Band 3: Low Rumble Tail (100ms - 1100ms) ---
                brown = Mathf.Clamp(brown * 0.994f + white * 0.085f, -1f, 1f);
                // Smooth low-pass around ~170Hz
                rumbleLp = Mathf.Lerp(rumbleLp, brown, 0.024f);

                float rumbleBand = 0f;
                if (sec >= 0.05f)
                {
                    float fadeIn = Mathf.Clamp01((sec - 0.05f) / 0.06f);
                    float tTail = Mathf.Max(0f, sec - 0.10f);
                    float tailEnv = fadeIn * Mathf.Exp(-tTail * 4.5f);
                    // Gentle tail end-ramp so clip ends at exact zero with no click
                    float endFade = 1f - Mathf.Clamp01((sec - (duration - 0.06f)) / 0.06f);
                    rumbleBand = SoftTanh(rumbleLp * 3.2f) * tailEnv * endFade * 0.82f;
                }

                float mixed = SoftTanh((subBand + midBand + rumbleBand) * 1.15f);
                data[i] = mixed;
                float absVal = Mathf.Abs(mixed);
                if (absVal > peak) peak = absVal;
            }

            // Normalize to hit hard at ~0.96 peak
            float norm = 0.96f / peak;
            for (int i = 0; i < count; i++)
            {
                data[i] *= norm;
            }

            return BuildClip(name, data);
        }

        /// <summary>
        /// Generates a clean, catchy 8-bar procedural arcade loop (124 BPM, C Major Pentatonic / Lydian):
        /// - Bouncy triangle bassline on root/fifth
        /// - Bright marimba/bell chord arpeggios (sine + 2nd harmonic with snappy decay)
        /// - Light rhythmic hi-hat/shaker pulse on off-beats
        /// </summary>
        private static AudioClip CreateUpbeatArcadeBgm(string name)
        {
            const float bpm = 124f;
            const int bars = 8;
            const int beatsPerBar = 4;
            const int totalBeats = bars * beatsPerBar; // 32 beats
            const int stepsPerBeat = 4;                // 16th-note grid
            const int totalSteps = totalBeats * stepsPerBeat; // 128 sixteenth steps

            float beatDuration = 60f / bpm;
            float stepDuration = beatDuration / stepsPerBeat;
            float totalDuration = totalBeats * beatDuration;
            int totalSamples = Mathf.RoundToInt(totalDuration * SampleRate);

            float[] data = new float[totalSamples];

            // 8-bar sunny orchard progression (MIDI note numbers):
            // Bar 0: C major   Bar 1: G major   Bar 2: A minor7  Bar 3: F Lydian (with B/F# sparkle!)
            // Bar 4: C major   Bar 5: E minor7  Bar 6: F Lydian  Bar 7: G7 turnaround
            int[] bassRoot = { 48, 43, 45, 41, 48, 40, 41, 43 }; // C3, G2, A2, F2, C3, E2, F2, G2
            int[] bassFifth = { 55, 50, 52, 48, 55, 47, 48, 50 };

            // 4-note bright marimba arpeggio voicing per bar (C Major Pentatonic + Lydian sparkle)
            int[][] arpChords =
            {
                new[] { 60, 64, 67, 72 }, // C4 E4 G4 C5
                new[] { 62, 67, 71, 74 }, // D4 G4 B4 D5
                new[] { 60, 64, 69, 72 }, // C4 E4 A4 C5
                new[] { 60, 65, 69, 71 }, // C4 F4 A4 B4 (Lydian bright lift!)
                new[] { 64, 67, 72, 76 }, // E4 G4 C5 E5
                new[] { 62, 67, 71, 74 }, // D4 G4 B4 D5
                new[] { 65, 69, 72, 78 }, // F4 A4 C5 F#5 (Lydian sparkle!)
                new[] { 62, 67, 71, 76 }  // D4 G4 B4 E5 -> resolves cleanly back to C!
            };

            // Catchy melodic accent pattern on 16th steps (offset index into chord or -1 for rest)
            int[] arpPattern = { 0, 1, 2, 1, 3, 2, 1, 2, 0, 2, 3, 2, 1, 3, 2, 1 };

            // Sunny lead bell motif layered softly on select upbeat steps per bar (MIDI note or 0 for rest)
            int[][] leadBars =
            {
                new[] { 76, 0, 74, 0, 72, 0, 74, 0, 76, 0, 79, 0, 79, 0, 0, 0 },
                new[] { 74, 0, 71, 0, 74, 0, 79, 0, 76, 0, 74, 0, 0,  0, 71, 0 },
                new[] { 72, 0, 76, 0, 79, 0, 76, 0, 74, 0, 72, 0, 69, 0, 0, 0 },
                new[] { 71, 0, 72, 0, 76, 0, 79, 0, 81, 0, 79, 0, 76, 0, 74, 0 },
                new[] { 76, 0, 79, 0, 84, 0, 79, 0, 76, 0, 74, 0, 72, 0, 0, 0 },
                new[] { 74, 0, 76, 0, 79, 0, 76, 0, 74, 0, 71, 0, 0,  0, 0, 0 },
                new[] { 72, 0, 74, 0, 78, 0, 79, 0, 81, 0, 79, 0, 76, 0, 0, 0 },
                new[] { 79, 0, 76, 0, 74, 0, 71, 0, 74, 0, 76, 0, 74, 0, 0, 0 }
            };

            // Bass bouncy pattern per 16 steps: 1 = root, 2 = fifth, 3 = octave root, 0 = rest
            int[] bassPattern = { 1, 0, 0, 1, 0, 0, 2, 0, 1, 0, 2, 0, 3, 0, 2, 0 };

            var rng = new System.Random(2026);
            float prevNoise = 0f;

            // Render step-by-step with overlapping natural release tails (wraps seamlessly across loop boundary!)
            for (int step = 0; step < totalSteps; step++)
            {
                int bar = step / 16;
                int localStep = step % 16;
                int startSample = Mathf.RoundToInt(step * stepDuration * SampleRate);

                // 1. Bouncy Bassline Triangle Wave
                int bType = bassPattern[localStep];
                if (bType != 0)
                {
                    int midi = bType == 1 ? bassRoot[bar] : (bType == 2 ? bassFifth[bar] : bassRoot[bar] + 12);
                    float freq = MidiToHz(midi);
                    float noteLen = stepDuration * 1.85f;
                    int lenSamples = Mathf.RoundToInt(noteLen * SampleRate);
                    float phase = 0f;

                    for (int n = 0; n < lenSamples; n++)
                    {
                        float sec = (float)n / SampleRate;
                        float attack = Mathf.Clamp01(sec / 0.006f);
                        float decay = Mathf.Exp(-sec * 8.2f);
                        float env = attack * decay;

                        phase += freq / SampleRate;
                        float frac = phase - Mathf.Floor(phase);
                        // Warm triangle wave + tiny sine fundamental reinforcement
                        float tri = 4f * Mathf.Abs(frac - 0.5f) - 1f;
                        float sine = Mathf.Sin(phase * 2f * Mathf.PI);
                        float sample = (tri * 0.72f + sine * 0.28f) * env * 0.34f;

                        int idx = (startSample + n) % totalSamples;
                        data[idx] += sample;
                    }
                }

                // 2. Bright Marimba / Bell Chord Arpeggio (sine + 2nd harmonic + snappy woody decay)
                int arpIdx = arpPattern[localStep];
                if (arpIdx >= 0)
                {
                    int midi = arpChords[bar][arpIdx];
                    float freq = MidiToHz(midi);
                    float noteLen = stepDuration * 2.2f;
                    int lenSamples = Mathf.RoundToInt(noteLen * SampleRate);
                    float accent = (localStep % 4 == 0) ? 1.0f : 0.76f;

                    for (int n = 0; n < lenSamples; n++)
                    {
                        float sec = (float)n / SampleRate;
                        float attack = Mathf.Clamp01(sec / 0.003f);
                        float decayFund = Mathf.Exp(-sec * 11.5f);
                        float decayHarm = Mathf.Exp(-sec * 22.0f);
                        float w = 2f * Mathf.PI * freq * sec;
                        float sample = (Mathf.Sin(w) * decayFund * 0.72f +
                                        Mathf.Sin(w * 2f) * decayHarm * 0.28f) * attack * accent * 0.20f;

                        int idx = (startSample + n) % totalSamples;
                        data[idx] += sample;
                    }
                }

                // 2b. Catchy Bell Lead Melody on top
                int leadMidi = leadBars[bar][localStep];
                if (leadMidi > 0)
                {
                    float freq = MidiToHz(leadMidi);
                    float noteLen = stepDuration * 2.6f;
                    int lenSamples = Mathf.RoundToInt(noteLen * SampleRate);

                    for (int n = 0; n < lenSamples; n++)
                    {
                        float sec = (float)n / SampleRate;
                        float attack = Mathf.Clamp01(sec / 0.004f);
                        float decay = Mathf.Exp(-sec * 7.8f);
                        float decay2 = Mathf.Exp(-sec * 16.5f);
                        float w = 2f * Mathf.PI * freq * sec;
                        float sample = (Mathf.Sin(w) * decay * 0.68f +
                                        Mathf.Sin(w * 2f) * decay2 * 0.24f +
                                        Mathf.Sin(w * 3f) * decay2 * 0.08f) * attack * 0.21f;

                        int idx = (startSample + n) % totalSamples;
                        data[idx] += sample;
                    }
                }

                // 3. Light Rhythmic Hi-Hat / Shaker Pulse on Off-Beats (+ subtle 16th ghost groove)
                bool isOffBeat = (localStep % 4 == 2);
                bool isGhostShaker = (localStep % 2 == 1);
                if (isOffBeat || isGhostShaker)
                {
                    float hatDur = isOffBeat ? 0.052f : 0.026f;
                    float hatGain = isOffBeat ? 0.13f : 0.045f;
                    int lenSamples = Mathf.RoundToInt(hatDur * SampleRate);

                    for (int n = 0; n < lenSamples; n++)
                    {
                        float sec = (float)n / SampleRate;
                        float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                        // Simple 1st-order high-pass filter for crisp airy hi-hat/shaker
                        float hp = white - prevNoise * 0.85f;
                        prevNoise = white;

                        float env = Mathf.Clamp01(sec / 0.0015f) * Mathf.Exp(-sec * (isOffBeat ? 62f : 110f));
                        int idx = (startSample + n) % totalSamples;
                        data[idx] += hp * env * hatGain;
                    }
                }
            }

            // Gentle soft-limit & normalize to clean headroom (~0.82 peak)
            float peak = 0.001f;
            for (int i = 0; i < totalSamples; i++)
            {
                float s = SoftTanh(data[i] * 1.05f);
                data[i] = s;
                float a = Mathf.Abs(s);
                if (a > peak) peak = a;
            }

            float norm = 0.82f / peak;
            for (int i = 0; i < totalSamples; i++)
            {
                data[i] *= norm;
            }

            return BuildClip(name, data);
        }

        private static float MidiToHz(int midiNote)
        {
            return 440f * Mathf.Pow(2f, (midiNote - 69) / 12f);
        }

        private static AudioClip BuildClip(string name, float[] samples)
        {
            AudioClip clip = AudioClip.Create(name, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
