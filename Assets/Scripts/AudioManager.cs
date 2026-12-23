using System;
using System.Collections;
using UnityEngine;

namespace CatchTheFruit
{
    [RequireComponent(typeof(AudioSource))]
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("BGM Clips")]
        [SerializeField] private AudioClip bgmUpgradeShopClip;
        [SerializeField] private AudioClip fallbackBgmBaseClip;
        [SerializeField] private AudioClip fallbackBgmEnergyClip;
        [SerializeField] private AudioClip fallbackBgmRushPercClip;
        [Tooltip("Optional legacy single-track override if no theme stems are assigned.")]
        [SerializeField] private AudioClip bgmLoopClip;

        [Header("SFX Clips — Gameplay")]
        [SerializeField] private AudioClip catchPopClip;
        [SerializeField] private AudioClip cashOutSmallClip;
        [SerializeField] private AudioClip cashOutMediumClip;
        [SerializeField] private AudioClip cashOutHeavyClip;
        [Tooltip("Legacy cash-out fallback clip.")]
        [SerializeField] private AudioClip cashOutClip;
        [SerializeField] private AudioClip bombFuseWarningClip;
        [SerializeField] private AudioClip bombBoomClip;
        [SerializeField] private AudioClip rushWarningClip;
        [SerializeField] private AudioClip comboChimeClip;
        [SerializeField] private AudioClip starfruitFanfareClip;
        [SerializeField] private AudioClip healChimeClip;
        [SerializeField] private AudioClip spillWhooshClip;
        [SerializeField] private AudioClip lifeLostClip;
        [SerializeField] private AudioClip emptyThudClip;
        [SerializeField] private AudioClip eventStartClip;
        [SerializeField] private AudioClip eventEndClip;
        [SerializeField] private AudioClip reviveSuccessClip;
        [SerializeField] private AudioClip countdownTickClip;
        [SerializeField] private AudioClip countdownGoClip;

        [Header("SFX Clips — UI & Shop")]
        [SerializeField] private AudioClip buttonClickClip;
        [SerializeField] private AudioClip uiStickerTapClip;
        [SerializeField] private AudioClip upgradeStampClip;
        [SerializeField] private AudioClip eventUnlockStampClip;

        [Header("Volume & Mix Settings")]
        [SerializeField, Range(0f, 1f)] private float masterVolume = 0.88f;
        [SerializeField, Range(0f, 1f)] private float bgmBaseVolume = 0.42f;
        [SerializeField, Range(0f, 1f)] private float bgmMenuVolumeScale = 0.66f;
        [SerializeField, Range(0f, 1f)] private float bgmShopVolumeScale = 0.74f;
        [SerializeField, Range(0f, 1f)] private float bgmPausedVolume = 0.14f;
        [SerializeField, Range(1.0f, 1.15f)] private float rushTargetPitch = 1.07f;

        private const string MutePrefKey = "CatchTheFruit_AudioMuted";
        private const int SampleRate = 44100;
        private const int SfxVoiceCount = 8;
        private const int DriftResyncThresholdSamples = 512;
        private const float BombWarningCooldown = 0.35f;

        // Polyphonic 2D SFX Pool
        private AudioSource[] _sfxVoices;
        private int _nextSfxVoiceIndex;

        // Dedicated 4-Channel BGM Rig
        private AudioSource _bgmBaseSource;
        private AudioSource _bgmEnergySource;
        private AudioSource _bgmRushPercSource;
        private AudioSource _bgmShopSource;

        private AudioLowPassFilter _bgmBaseLowPass;
        private AudioLowPassFilter _bgmEnergyLowPass;
        private AudioLowPassFilter _bgmRushLowPass;
        private AudioLowPassFilter _bgmShopLowPass;

        // Lightweight procedural fallbacks (used only if serialized clip slots are empty)
        private AudioClip _procCatchPop;
        private AudioClip _procComboChime;
        private AudioClip _procStarfruit;
        private AudioClip _procSpillWhoosh;
        private AudioClip _procLifeLost;
        private AudioClip _procBombFuseBeep;
        private AudioClip _procBombBoom;
        private AudioClip _procRushWarning;
        private AudioClip _procClick;
        private AudioClip _procStickerTap;
        private AudioClip _procCashOutSmall;
        private AudioClip _procCashOutMedium;
        private AudioClip _procCashOutHeavy;
        private AudioClip _procEmptyThud;
        private AudioClip _procHealChime;
        private AudioClip _procEventStart;
        private AudioClip _procEventEnd;
        private AudioClip _procUpgradeBuy;
        private AudioClip _procEventUnlock;
        private AudioClip _procReviveSuccess;
        private AudioClip _procCountdownTick;
        private AudioClip _procCountdownGo;
        private AudioClip _procBgmBase;
        private AudioClip _procBgmShop;

        // Adaptive Music State
        private bool _isMuted;
        private GameState _currentGameState = GameState.MainMenu;
        private bool _isShopOpen;
        private bool _isPreviewingThemeInShop;
        private bool _isHarvestRushActive;
        private bool _rushWarningPlayedThisRun;
        private ThemeDefinition _activeTheme;
        private bool _usingProceduralFallbackStems;

        // Smooth mix state
        private float _curBaseWeight = 0f;
        private float _curEnergyWeight = 0f;
        private float _curRushWeight = 0f;
        private float _curShopWeight = 0f;
        private float _curThemeCutoff = 18000f;
        private float _curShopCutoff = 3400f;
        private float _curThemePitch = 1f;
        private float _curMasterBgmScale = 1f;

        private float _bgmDuckFactor = 1f;
        private float _bgmDuckCutoff = 22000f;
        private float _themeSwapEnvelope = 1f;
        private float _lastBombWarningTime = -10f;

        private Coroutine _duckCoroutine;
        private Coroutine _themeSwapCoroutine;

        private bool _subscribedToGameManager;
        private bool _subscribedToThemeManager;

        public bool IsMuted => _isMuted;
        public bool IsShopOpen => _isShopOpen;
        public bool IsHarvestRushActive => _isHarvestRushActive;
        public string ActiveThemeId => _activeTheme != null ? _activeTheme.themeId : string.Empty;
        public float CurrentBaseWeight => _curBaseWeight;
        public float CurrentEnergyWeight => _curEnergyWeight;
        public float CurrentRushWeight => _curRushWeight;
        public float CurrentShopWeight => _curShopWeight;
        public float CurrentThemePitch => _curThemePitch;
        public event Action<bool> OnMuteChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _isMuted = PlayerPrefs.GetInt(MutePrefKey, 0) == 1;

            SetupSfxVoicePool();
            SetupDedicatedBgmRig();
            GenerateProceduralFallbacks();
            ApplyMuteState();
        }

        private void OnEnable()
        {
            TrySubscribeGameEvents();
            TrySubscribeThemeEvents();
        }

        private void Start()
        {
            TrySubscribeGameEvents();
            TrySubscribeThemeEvents();

            ThemeDefinition initialTheme = ThemeManager.Instance != null ? ThemeManager.Instance.CurrentTheme : null;
            ApplyThemeStems(initialTheme, preservePhase: false, crossfade: false);
            EnsureShopClipLoaded();

            if (GameManager.Instance != null)
            {
                _currentGameState = GameManager.Instance.CurrentState;
            }

            StartBgmRigIfNeeded();
            SnapMixToTargets();
            ApplyBgmAudioProperties();
        }

        private void OnDestroy()
        {
            if (_subscribedToGameManager && GameManager.Instance != null)
            {
                GameManager.Instance.OnGameStateChanged -= HandleGameStateChanged;
                GameManager.Instance.OnTimerChanged -= HandleTimerChanged;
                GameManager.Instance.OnRunStarted -= HandleRunStarted;
                _subscribedToGameManager = false;
            }

            if (_subscribedToThemeManager)
            {
                ThemeManager.OnThemeChanged -= HandleThemeChanged;
                _subscribedToThemeManager = false;
            }
        }

        private void Update()
        {
            TrySubscribeGameEvents();
            TrySubscribeThemeEvents();

            // Monitor 30S Harvest final 10s rush condition safely every frame
            UpdateHarvestRushFlag();

            // Keep theme stems sample-locked
            SyncStemSamplePositions();

            // Smoothly interpolate adaptive mix parameters using unscaledDeltaTime (works while Paused/Shop)
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            ComputeMixTargets(
                out float targetBase,
                out float targetEnergy,
                out float targetRush,
                out float targetShop,
                out float targetThemeCutoff,
                out float targetShopCutoff,
                out float targetPitch,
                out float targetMasterScale);

            float weightSpeed = 5.5f;
            float energySpeed = targetEnergy > _curEnergyWeight ? 3.2f : 5.0f;
            float rushSpeed = targetRush > _curRushWeight ? 2.8f : 4.5f;
            float pitchSpeed = targetPitch > _curThemePitch ? 1.4f : 4.0f;
            float cutoffSpeed = 6.0f;

            _curBaseWeight = Mathf.MoveTowards(_curBaseWeight, targetBase, dt * weightSpeed);
            _curEnergyWeight = Mathf.MoveTowards(_curEnergyWeight, targetEnergy, dt * energySpeed);
            _curRushWeight = Mathf.MoveTowards(_curRushWeight, targetRush, dt * rushSpeed);
            _curShopWeight = Mathf.MoveTowards(_curShopWeight, targetShop, dt * weightSpeed);
            _curThemePitch = Mathf.MoveTowards(_curThemePitch, targetPitch, dt * 0.14f * pitchSpeed);
            _curMasterBgmScale = Mathf.MoveTowards(_curMasterBgmScale, targetMasterScale, dt * weightSpeed);

            // Exponential log-ish smoothing feels natural for filter cutoffs
            float lpLerp = 1f - Mathf.Exp(-cutoffSpeed * dt);
            _curThemeCutoff = Mathf.Lerp(_curThemeCutoff, targetThemeCutoff, lpLerp);
            _curShopCutoff = Mathf.Lerp(_curShopCutoff, targetShopCutoff, lpLerp);

            ApplyBgmAudioProperties();
        }

        // ------------------------------------------------------------------
        // Subscriptions
        // ------------------------------------------------------------------
        private void TrySubscribeGameEvents()
        {
            if (_subscribedToGameManager || GameManager.Instance == null) return;
            GameManager.Instance.OnGameStateChanged += HandleGameStateChanged;
            GameManager.Instance.OnTimerChanged += HandleTimerChanged;
            GameManager.Instance.OnRunStarted += HandleRunStarted;
            _subscribedToGameManager = true;
        }

        private void TrySubscribeThemeEvents()
        {
            if (_subscribedToThemeManager) return;
            ThemeManager.OnThemeChanged += HandleThemeChanged;
            _subscribedToThemeManager = true;
        }

        private void HandleGameStateChanged(GameState state)
        {
            _currentGameState = state;

            if (state == GameState.Starting || state == GameState.Playing)
            {
                _isShopOpen = false;
                _isPreviewingThemeInShop = false;
                StartBgmRigIfNeeded();
            }
            else if (state == GameState.MainMenu || state == GameState.GameOver)
            {
                _isHarvestRushActive = false;
                StartBgmRigIfNeeded();
            }

            UpdateHarvestRushFlag();
        }

        private void HandleRunStarted(GameMode mode)
        {
            _isHarvestRushActive = false;
            _rushWarningPlayedThisRun = false;
            _isShopOpen = false;
            _isPreviewingThemeInShop = false;
            StartBgmRigIfNeeded();
        }

        private void HandleTimerChanged(float timeRemaining)
        {
            if (_currentGameState != GameState.Playing) return;
            var gm = GameManager.Instance;
            if (gm == null || gm.CurrentMode != GameMode.Timed30s) return;

            bool shouldRush = timeRemaining <= 10.0f && timeRemaining > 0.0f;
            if (shouldRush && !_isHarvestRushActive)
            {
                _isHarvestRushActive = true;
                if (!_rushWarningPlayedThisRun)
                {
                    _rushWarningPlayedThisRun = true;
                    PlayRushWarning();
                }
            }
            else if (!shouldRush && _isHarvestRushActive)
            {
                _isHarvestRushActive = false;
            }
        }

        private void HandleThemeChanged(ThemeDefinition theme)
        {
            if (theme == null) return;
            bool preservePhase = _bgmBaseSource != null && _bgmBaseSource.isPlaying;
            ApplyThemeStems(theme, preservePhase: preservePhase, crossfade: preservePhase);
        }

        private void UpdateHarvestRushFlag()
        {
            var gm = GameManager.Instance;
            if (gm == null)
            {
                _isHarvestRushActive = false;
                return;
            }

            bool shouldRush = gm.CurrentState == GameState.Playing
                && gm.CurrentMode == GameMode.Timed30s
                && gm.TimeRemaining <= 10.0f
                && gm.TimeRemaining > 0.0f;

            if (shouldRush && !_isHarvestRushActive)
            {
                _isHarvestRushActive = true;
                if (!_rushWarningPlayedThisRun)
                {
                    _rushWarningPlayedThisRun = true;
                    PlayRushWarning();
                }
            }
            else if (!shouldRush && _isHarvestRushActive)
            {
                _isHarvestRushActive = false;
            }
        }

        // ------------------------------------------------------------------
        // Audio Rig Setup
        // ------------------------------------------------------------------
        private void SetupSfxVoicePool()
        {
            _sfxVoices = new AudioSource[SfxVoiceCount];

            AudioSource rootSource = GetComponent<AudioSource>();
            rootSource.playOnAwake = false;
            rootSource.loop = false;
            rootSource.spatialBlend = 0f;
            rootSource.priority = 64;
            _sfxVoices[0] = rootSource;

            for (int i = 1; i < SfxVoiceCount; i++)
            {
                string childName = $"SFXVoice_{i}";
                Transform existing = transform.Find(childName);
                GameObject voiceGo = existing != null ? existing.gameObject : new GameObject(childName);
                voiceGo.transform.SetParent(transform, false);

                AudioSource src = voiceGo.GetComponent<AudioSource>();
                if (src == null) src = voiceGo.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.loop = false;
                src.spatialBlend = 0f;
                src.priority = 64;
                _sfxVoices[i] = src;
            }
        }

        private void SetupDedicatedBgmRig()
        {
            CreateBgmChannel("BGM_Base", out _bgmBaseSource, out _bgmBaseLowPass);
            CreateBgmChannel("BGM_Energy", out _bgmEnergySource, out _bgmEnergyLowPass);
            CreateBgmChannel("BGM_RushPerc", out _bgmRushPercSource, out _bgmRushLowPass);
            CreateBgmChannel("BGM_Shop", out _bgmShopSource, out _bgmShopLowPass);
        }

        private void CreateBgmChannel(string childName, out AudioSource source, out AudioLowPassFilter lowPass)
        {
            Transform existing = transform.Find(childName);
            GameObject go = existing != null ? existing.gameObject : new GameObject(childName);
            go.transform.SetParent(transform, false);

            source = go.GetComponent<AudioSource>();
            if (source == null) source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.priority = 128;
            source.volume = 0f;

            lowPass = go.GetComponent<AudioLowPassFilter>();
            if (lowPass == null) lowPass = go.AddComponent<AudioLowPassFilter>();
            lowPass.cutoffFrequency = 22000f;
            lowPass.lowpassResonanceQ = 1.0f;
        }

        // ------------------------------------------------------------------
        // BGM Stem Switching & Sample-Lock Sync
        // ------------------------------------------------------------------
        private void ResolveThemeClips(ThemeDefinition theme, out AudioClip baseClip, out AudioClip energyClip, out AudioClip rushClip)
        {
            baseClip = theme != null ? theme.bgmBaseStem : null;
            energyClip = theme != null ? theme.bgmEnergyStem : null;
            rushClip = theme != null ? theme.bgmRushPercStem : null;

            if (baseClip == null) baseClip = fallbackBgmBaseClip;
            if (energyClip == null) energyClip = fallbackBgmEnergyClip;
            if (rushClip == null) rushClip = fallbackBgmRushPercClip;

            // Optional legacy single-track override
            if (baseClip == null && bgmLoopClip != null)
            {
                baseClip = bgmLoopClip;
            }

            _usingProceduralFallbackStems = (baseClip == null);
            if (baseClip == null) baseClip = _procBgmBase;
            if (energyClip == null) energyClip = _usingProceduralFallbackStems ? null : energyClip;
            if (rushClip == null) rushClip = null;
        }

        private void EnsureShopClipLoaded()
        {
            if (_bgmShopSource == null) return;
            AudioClip targetShop = bgmUpgradeShopClip != null ? bgmUpgradeShopClip : _procBgmShop;
            if (_bgmShopSource.clip != targetShop)
            {
                _bgmShopSource.clip = targetShop;
            }
        }

        private void ApplyThemeStems(ThemeDefinition theme, bool preservePhase, bool crossfade)
        {
            _activeTheme = theme;
            ResolveThemeClips(theme, out AudioClip newBase, out AudioClip newEnergy, out AudioClip newRush);

            bool clipsAlreadyAssigned = _bgmBaseSource.clip == newBase
                && _bgmEnergySource.clip == newEnergy
                && _bgmRushPercSource.clip == newRush;

            if (clipsAlreadyAssigned && _bgmBaseSource.isPlaying)
                return;

            int refSamplePos = 0;
            bool wasPlaying = _bgmBaseSource != null && _bgmBaseSource.isPlaying;
            if (preservePhase && _bgmBaseSource != null && _bgmBaseSource.clip != null && _bgmBaseSource.clip.samples > 0)
            {
                refSamplePos = _bgmBaseSource.timeSamples;
            }

            _bgmBaseSource.Stop();
            _bgmEnergySource.Stop();
            _bgmRushPercSource.Stop();

            _bgmBaseSource.clip = newBase;
            _bgmEnergySource.clip = newEnergy;
            _bgmRushPercSource.clip = newRush;

            if (wasPlaying || preservePhase)
            {
                double startDsp = AudioSettings.dspTime + 0.04;
                ScheduleStem(_bgmBaseSource, refSamplePos, startDsp);
                ScheduleStem(_bgmEnergySource, refSamplePos, startDsp);
                ScheduleStem(_bgmRushPercSource, refSamplePos, startDsp);

                if (crossfade)
                {
                    if (_themeSwapCoroutine != null) StopCoroutine(_themeSwapCoroutine);
                    _themeSwapCoroutine = StartCoroutine(ThemeSwapCrossfadeRoutine());
                }
            }
        }

        private static void ScheduleStem(AudioSource src, int samplePos, double dspTime)
        {
            if (src == null || src.clip == null || src.clip.samples <= 0) return;
            int clamped = ((samplePos % src.clip.samples) + src.clip.samples) % src.clip.samples;
            src.timeSamples = clamped;
            src.PlayScheduled(dspTime);
        }

        private void StartBgmRigIfNeeded()
        {
            EnsureShopClipLoaded();

            if (_bgmBaseSource != null && _bgmBaseSource.clip == null)
            {
                ApplyThemeStems(ThemeManager.Instance != null ? ThemeManager.Instance.CurrentTheme : _activeTheme, preservePhase: false, crossfade: false);
            }

            if (_bgmBaseSource != null && _bgmBaseSource.clip != null && !_bgmBaseSource.isPlaying)
            {
                double startDsp = AudioSettings.dspTime + 0.05;
                ScheduleStem(_bgmBaseSource, 0, startDsp);
                ScheduleStem(_bgmEnergySource, 0, startDsp);
                ScheduleStem(_bgmRushPercSource, 0, startDsp);
            }

            if (_bgmShopSource != null && _bgmShopSource.clip != null && !_bgmShopSource.isPlaying)
            {
                _bgmShopSource.Play();
            }
        }

        private void SyncStemSamplePositions()
        {
            if (_bgmBaseSource == null || !_bgmBaseSource.isPlaying || _bgmBaseSource.clip == null) return;
            int baseSamples = _bgmBaseSource.timeSamples;

            AlignStemToBase(_bgmEnergySource, baseSamples);
            AlignStemToBase(_bgmRushPercSource, baseSamples);
        }

        private static void AlignStemToBase(AudioSource stem, int baseSamples)
        {
            if (stem == null || !stem.isPlaying || stem.clip == null || stem.clip.samples <= 0) return;
            int len = stem.clip.samples;
            int expected = baseSamples % len;
            int diff = Mathf.Abs(stem.timeSamples - expected);
            int wrapDiff = Mathf.Min(diff, len - diff);
            if (wrapDiff > DriftResyncThresholdSamples)
            {
                stem.timeSamples = expected;
            }
        }

        private IEnumerator ThemeSwapCrossfadeRoutine()
        {
            const float halfDur = 0.07f;
            float elapsed = 0f;
            while (elapsed < halfDur)
            {
                elapsed += Time.unscaledDeltaTime;
                _themeSwapEnvelope = Mathf.Lerp(1f, 0.25f, Mathf.Clamp01(elapsed / halfDur));
                yield return null;
            }

            elapsed = 0f;
            while (elapsed < halfDur)
            {
                elapsed += Time.unscaledDeltaTime;
                _themeSwapEnvelope = Mathf.Lerp(0.25f, 1f, Mathf.Clamp01(elapsed / halfDur));
                yield return null;
            }

            _themeSwapEnvelope = 1f;
            _themeSwapCoroutine = null;
        }

        // ------------------------------------------------------------------
        // Adaptive Mix Calculation
        // ------------------------------------------------------------------
        private void ComputeMixTargets(
            out float targetBase,
            out float targetEnergy,
            out float targetRush,
            out float targetShop,
            out float targetThemeCutoff,
            out float targetShopCutoff,
            out float targetPitch,
            out float targetMasterScale)
        {
            targetBase = 0f;
            targetEnergy = 0f;
            targetRush = 0f;
            targetShop = 0f;
            targetThemeCutoff = 22000f;
            targetShopCutoff = 3400f;
            targetPitch = 1f;
            targetMasterScale = 1f;

            bool isPlayOrStart = (_currentGameState == GameState.Playing || _currentGameState == GameState.Starting);

            if (_isShopOpen && !isPlayOrStart)
            {
                if (_isPreviewingThemeInShop)
                {
                    targetBase = 0.90f;
                    targetEnergy = 0.85f;
                    targetRush = 0f;
                    targetShop = 0f;
                    targetThemeCutoff = 8500f;
                }
                else
                {
                    targetBase = 0f;
                    targetEnergy = 0f;
                    targetRush = 0f;
                    targetShop = bgmShopVolumeScale;
                    targetShopCutoff = 3400f;
                }
                return;
            }

            switch (_currentGameState)
            {
                case GameState.MainMenu:
                    targetBase = bgmMenuVolumeScale;
                    targetEnergy = 0f;
                    targetRush = 0f;
                    targetShop = 0f;
                    targetThemeCutoff = 7500f;
                    break;

                case GameState.Starting:
                    targetBase = 0.90f;
                    targetEnergy = 1.0f;
                    targetRush = 0f;
                    targetShop = 0f;
                    targetThemeCutoff = 22000f;
                    break;

                case GameState.Playing:
                    targetBase = 0.90f;
                    targetEnergy = 1.0f;
                    targetRush = _isHarvestRushActive ? 0.95f : 0f;
                    targetShop = 0f;
                    targetThemeCutoff = 22000f;
                    targetPitch = _isHarvestRushActive ? rushTargetPitch : 1f;
                    break;

                case GameState.Paused:
                case GameState.RevivePrompt:
                case GameState.ReviveCountdown:
                    targetBase = 1.0f;
                    targetEnergy = 0.85f;
                    targetRush = 0f;
                    targetShop = 0f;
                    targetThemeCutoff = 1800f;
                    targetMasterScale = bgmBaseVolume > 0.001f ? (bgmPausedVolume / bgmBaseVolume) : 0.35f;
                    break;

                case GameState.Tallying:
                    targetBase = 1.0f;
                    targetEnergy = 0.65f;
                    targetRush = 0f;
                    targetShop = 0f;
                    targetThemeCutoff = 20000f;
                    break;

                case GameState.GameOver:
                default:
                    targetBase = 0.65f * bgmMenuVolumeScale;
                    targetEnergy = 0f;
                    targetRush = 0f;
                    targetShop = 0f;
                    targetThemeCutoff = 3800f;
                    break;
            }
        }

        private void SnapMixToTargets()
        {
            ComputeMixTargets(
                out _curBaseWeight,
                out _curEnergyWeight,
                out _curRushWeight,
                out _curShopWeight,
                out _curThemeCutoff,
                out _curShopCutoff,
                out _curThemePitch,
                out _curMasterBgmScale);
        }

        private void ApplyBgmAudioProperties()
        {
            float baseGain = bgmBaseVolume * masterVolume * _curMasterBgmScale * _bgmDuckFactor * _themeSwapEnvelope;
            float effectiveThemeCutoff = Mathf.Min(_curThemeCutoff, _bgmDuckCutoff);
            float effectiveShopCutoff = Mathf.Min(_curShopCutoff, _bgmDuckCutoff);

            if (_bgmBaseSource != null)
            {
                _bgmBaseSource.mute = _isMuted;
                _bgmBaseSource.volume = baseGain * _curBaseWeight;
                _bgmBaseSource.pitch = _curThemePitch;
            }
            if (_bgmEnergySource != null)
            {
                _bgmEnergySource.mute = _isMuted;
                _bgmEnergySource.volume = baseGain * _curEnergyWeight;
                _bgmEnergySource.pitch = _curThemePitch;
            }
            if (_bgmRushPercSource != null)
            {
                _bgmRushPercSource.mute = _isMuted;
                _bgmRushPercSource.volume = baseGain * _curRushWeight;
                _bgmRushPercSource.pitch = _curThemePitch;
            }
            if (_bgmShopSource != null)
            {
                _bgmShopSource.mute = _isMuted;
                _bgmShopSource.volume = bgmBaseVolume * masterVolume * _bgmDuckFactor * _curShopWeight;
                _bgmShopSource.pitch = 1f;
            }

            if (_bgmBaseLowPass != null) _bgmBaseLowPass.cutoffFrequency = effectiveThemeCutoff;
            if (_bgmEnergyLowPass != null) _bgmEnergyLowPass.cutoffFrequency = effectiveThemeCutoff;
            if (_bgmRushLowPass != null) _bgmRushLowPass.cutoffFrequency = effectiveThemeCutoff;
            if (_bgmShopLowPass != null) _bgmShopLowPass.cutoffFrequency = effectiveShopCutoff;
        }

        private void ApplyMuteState()
        {
            if (_sfxVoices != null)
            {
                for (int i = 0; i < _sfxVoices.Length; i++)
                {
                    if (_sfxVoices[i] != null) _sfxVoices[i].mute = _isMuted;
                }
            }
            ApplyBgmAudioProperties();
        }

        // ------------------------------------------------------------------
        // Public Shop & Mute API
        // ------------------------------------------------------------------
        public void ToggleMute()
        {
            SetMuted(!_isMuted);
        }

        public void SetMuted(bool muted)
        {
            _isMuted = muted;
            PlayerPrefs.SetInt(MutePrefKey, _isMuted ? 1 : 0);
            PlayerPrefs.Save();
            ApplyMuteState();
            OnMuteChanged?.Invoke(_isMuted);

            if (!_isMuted)
            {
                PlayButtonClick();
            }
        }

        public void SetShopOpen(bool isOpen)
        {
            _isShopOpen = isOpen;
            _isPreviewingThemeInShop = false;
            StartBgmRigIfNeeded();
        }

        public void PreviewThemeFromShop(ThemeDefinition theme)
        {
            if (theme != null)
            {
                ApplyThemeStems(theme, preservePhase: _bgmBaseSource != null && _bgmBaseSource.isPlaying, crossfade: true);
            }
            if (_isShopOpen)
            {
                _isPreviewingThemeInShop = true;
            }
            StartBgmRigIfNeeded();
        }

        // ------------------------------------------------------------------
        // Public SFX Triggers (Polyphonic — no pitch stomping!)
        // ------------------------------------------------------------------
        public void PlayCatchPop(float pitch = 1f)
        {
            PlayClip(catchPopClip != null ? catchPopClip : _procCatchPop, 0.76f, pitch);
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
            PlayClip(spillWhooshClip != null ? spillWhooshClip : _procSpillWhoosh, 0.72f, UnityEngine.Random.Range(0.92f, 1.08f));
        }

        public void PlayLifeLost()
        {
            PlayClip(lifeLostClip != null ? lifeLostClip : _procLifeLost, 0.80f, 1f);
        }

        public void PlayBombWarning()
        {
            float now = Time.unscaledTime;
            if (now - _lastBombWarningTime < BombWarningCooldown) return;
            _lastBombWarningTime = now;

            AudioClip clip = bombFuseWarningClip != null ? bombFuseWarningClip : _procBombFuseBeep;
            PlayClip(clip, 0.82f, UnityEngine.Random.Range(0.98f, 1.04f));
        }

        public void PlayBombBoom()
        {
            AudioClip clip = bombBoomClip != null ? bombBoomClip : _procBombBoom;
            if (clip == null) return;

            PlayClip(clip, 1.0f, UnityEngine.Random.Range(0.96f, 1.03f));
            TriggerBgmLowPassDuck(0.40f);
        }

        public void PlayRushWarning()
        {
            PlayClip(rushWarningClip != null ? rushWarningClip : _procRushWarning, 0.88f, 1f);
        }

        public void PlayButtonClick()
        {
            PlayClip(buttonClickClip != null ? buttonClickClip : _procClick, 0.62f, UnityEngine.Random.Range(0.98f, 1.04f));
        }

        public void PlayStickerTap()
        {
            PlayClip(uiStickerTapClip != null ? uiStickerTapClip : (buttonClickClip != null ? buttonClickClip : _procStickerTap), 0.72f, UnityEngine.Random.Range(0.96f, 1.06f));
        }

        public void PlayCashOut(float multiplier)
        {
            if (multiplier >= 3.0f)
            {
                AudioClip clip = cashOutHeavyClip != null ? cashOutHeavyClip : (cashOutClip != null ? cashOutClip : _procCashOutHeavy);
                float pitch = 1.0f + Mathf.Clamp((multiplier - 3f) * 0.04f, 0f, 0.16f);
                PlayClip(clip, 0.96f, pitch);
            }
            else if (multiplier >= 2.0f)
            {
                AudioClip clip = cashOutMediumClip != null ? cashOutMediumClip : (cashOutClip != null ? cashOutClip : _procCashOutMedium);
                float pitch = 1.0f + Mathf.Clamp((multiplier - 2f) * 0.06f, 0f, 0.10f);
                PlayClip(clip, 0.90f, pitch);
            }
            else
            {
                AudioClip clip = cashOutSmallClip != null ? cashOutSmallClip : (cashOutClip != null ? cashOutClip : _procCashOutSmall);
                float pitch = 0.98f + Mathf.Clamp((multiplier - 1f) * 0.08f, 0f, 0.10f);
                PlayClip(clip, 0.84f, pitch);
            }
        }

        public void PlayEmptyThud()
        {
            PlayClip(emptyThudClip != null ? emptyThudClip : _procEmptyThud, 0.58f, 0.92f);
        }

        public void PlayTallyTick(int index)
        {
            float pitch = Mathf.Clamp(Mathf.Pow(2f, Mathf.Min(index, 14) / 16f), 0.95f, 1.90f);
            PlayClip(catchPopClip != null ? catchPopClip : _procCatchPop, 0.78f, pitch);
        }

        public void PlayEventStart()
        {
            PlayClip(eventStartClip != null ? eventStartClip : _procEventStart, 0.92f, 1f);
        }

        public void PlayEventEnd()
        {
            PlayClip(eventEndClip != null ? eventEndClip : _procEventEnd, 0.76f, 1f);
        }

        public void PlayUpgradeBuy()
        {
            PlayClip(upgradeStampClip != null ? upgradeStampClip : _procUpgradeBuy, 0.90f, 1f);
        }

        public void PlayEventUnlock()
        {
            PlayClip(eventUnlockStampClip != null ? eventUnlockStampClip : _procEventUnlock, 0.94f, 1f);
        }

        public void PlayCoinChime()
        {
            PlayClip(comboChimeClip != null ? comboChimeClip : _procComboChime, 0.82f, 1.24f);
        }

        public void PlayReviveSuccess()
        {
            PlayClip(reviveSuccessClip != null ? reviveSuccessClip : _procReviveSuccess, 0.95f, 1f);
        }

        public void PlayCountdownBeep(bool isGo)
        {
            AudioClip clip = isGo
                ? (countdownGoClip != null ? countdownGoClip : _procCountdownGo)
                : (countdownTickClip != null ? countdownTickClip : _procCountdownTick);
            PlayClip(clip, isGo ? 0.90f : 0.74f, 1f);
        }

        private void PlayClip(AudioClip clip, float volumeScale, float pitch)
        {
            if (_isMuted || clip == null || _sfxVoices == null || _sfxVoices.Length == 0) return;

            AudioSource voice = AcquireSfxVoice();
            if (voice == null) return;

            voice.Stop();
            voice.clip = clip;
            voice.pitch = Mathf.Clamp(pitch, 0.5f, 2.2f);
            voice.volume = Mathf.Clamp01(volumeScale * masterVolume);
            voice.mute = _isMuted;
            voice.Play();
        }

        private AudioSource AcquireSfxVoice()
        {
            for (int i = 0; i < _sfxVoices.Length; i++)
            {
                int idx = (_nextSfxVoiceIndex + i) % _sfxVoices.Length;
                if (_sfxVoices[idx] != null && !_sfxVoices[idx].isPlaying)
                {
                    _nextSfxVoiceIndex = (idx + 1) % _sfxVoices.Length;
                    return _sfxVoices[idx];
                }
            }

            AudioSource fallback = _sfxVoices[_nextSfxVoiceIndex];
            _nextSfxVoiceIndex = (_nextSfxVoiceIndex + 1) % _sfxVoices.Length;
            return fallback;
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
            _bgmDuckFactor = 0.22f;
            _bgmDuckCutoff = 360f;
            ApplyBgmAudioProperties();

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
                _bgmDuckFactor = Mathf.Lerp(0.22f, 1.0f, eased);
                _bgmDuckCutoff = Mathf.Lerp(360f, 22000f, eased * eased);
                ApplyBgmAudioProperties();
                yield return null;
            }

            _bgmDuckFactor = 1f;
            _bgmDuckCutoff = 22000f;
            ApplyBgmAudioProperties();
            _duckCoroutine = null;
        }

        // ------------------------------------------------------------------
        // Lightweight Procedural Fallback Clips (only used if WAVs unassigned)
        // ------------------------------------------------------------------
        private void GenerateProceduralFallbacks()
        {
            _procCatchPop = CreateSweepPop("Proc_CatchPop", 0.11f, 340f, 880f);
            _procComboChime = CreateChordChime("Proc_ComboChime", 0.30f, new[] { 523.25f, 659.25f, 783.99f, 1046.5f });
            _procStarfruit = CreateArpeggio("Proc_Starfruit", 0.44f, new[] { 587.33f, 739.99f, 880f, 1174.66f, 1479.98f });
            _procHealChime = CreateArpeggio("Proc_HealChime", 0.48f, new[] { 523.25f, 659.25f, 783.99f, 1046.50f, 1318.51f });
            _procSpillWhoosh = CreateWhoosh("Proc_SpillWhoosh", 0.22f, 520f, 160f);
            _procLifeLost = CreateDoubleDrop("Proc_LifeLost", 0.28f, 290f, 175f);
            _procBombFuseBeep = CreateDoubleBeep("Proc_BombFuseBeep", 0.32f, 2850f, 3300f);
            _procBombBoom = CreateHeavyExplosion("Proc_BombBoom", 0.90f);
            _procRushWarning = CreateArpeggio("Proc_RushWarning", 0.34f, new[] { 698.46f, 880f, 1046.5f, 1396.91f });
            _procClick = CreateSweepPop("Proc_Click", 0.045f, 1200f, 2400f);
            _procStickerTap = CreateSweepPop("Proc_StickerTap", 0.09f, 480f, 1150f);
            _procCashOutSmall = CreateArpeggio("Proc_CashOutSmall", 0.34f, new[] { 698.46f, 1046.5f, 1396.91f });
            _procCashOutMedium = CreateArpeggio("Proc_CashOutMedium", 0.42f, new[] { 523.25f, 698.46f, 1046.5f, 1396.91f });
            _procCashOutHeavy = CreateArpeggio("Proc_CashOutHeavy", 0.54f, new[] { 349.23f, 523.25f, 698.46f, 1046.5f, 1396.91f, 1760f });
            _procEmptyThud = CreateSweepPop("Proc_EmptyThud", 0.10f, 160f, 95f);
            _procEventStart = CreateArpeggio("Proc_EventStart", 0.50f, new[] { 523.25f, 659.25f, 783.99f, 1046.50f, 1318.51f });
            _procEventEnd = CreateArpeggio("Proc_EventEnd", 0.30f, new[] { 1046.50f, 783.99f, 659.25f, 523.25f });
            _procUpgradeBuy = CreateArpeggio("Proc_UpgradeBuy", 0.30f, new[] { 220f, 698.46f, 1046.50f });
            _procEventUnlock = CreateArpeggio("Proc_EventUnlock", 0.48f, new[] { 220f, 523.25f, 698.46f, 880f, 1396.91f });
            _procReviveSuccess = CreateArpeggio("Proc_ReviveSuccess", 0.56f, new[] { 523.25f, 659.25f, 783.99f, 1046.50f, 1318.51f });
            _procCountdownTick = CreateSweepPop("Proc_CountdownTick", 0.10f, 540f, 680f);
            _procCountdownGo = CreateChordChime("Proc_CountdownGo", 0.32f, new[] { 523.25f, 659.25f, 783.99f, 1046.50f });

            _procBgmBase = CreateSimpleLoop("Proc_BgmBase", 128f, 4, new[] { 46, 48, 45, 50 });
            _procBgmShop = CreateSimpleLoop("Proc_BgmShop", 128f, 4, new[] { 41, 43, 45, 48 });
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
                float s = 0f;
                for (int f = 0; f < freqs.Length; f++) s += Mathf.Sin(2f * Mathf.PI * freqs[f] * sec);
                data[i] = (s / freqs.Length) * env * 0.75f;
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
            float phase = 0f, lp = 0f;
            var rng = new System.Random(1337);
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float env = Mathf.Sin(t * Mathf.PI) * (1f - t * 0.4f);
                phase += (2f * Mathf.PI * Mathf.Lerp(startHz, endHz, t)) / SampleRate;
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

        private static AudioClip CreateDoubleBeep(string name, float duration, float hzA, float hzB)
        {
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float sec = (float)i / SampleRate;
                float t = (float)i / count;
                float freq = t < 0.5f ? hzA : hzB;
                float lt = t < 0.5f ? t * 2f : (t - 0.5f) * 2f;
                float env = lt < 0.65f ? Mathf.Min(1f, lt * 16f) * Mathf.Exp(-lt * 3.2f) : 0f;
                data[i] = Mathf.Sin(2f * Mathf.PI * freq * sec) * env * 0.7f;
            }
            return BuildClip(name, data);
        }

        private static AudioClip CreateHeavyExplosion(string name, float duration)
        {
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            var rng = new System.Random(9001);
            float subPhase = 0f, brown = 0f, lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float sec = (float)i / SampleRate;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                float u = Mathf.Clamp01(sec / 0.25f);
                subPhase += (2f * Mathf.PI * Mathf.Lerp(130f, 28f, Mathf.Pow(u, 0.42f))) / SampleRate;
                float sub = (float)Math.Tanh(Mathf.Sin(subPhase) * Mathf.Exp(-u * 3.8f) * 2.4f) * 0.85f;
                brown = Mathf.Clamp(brown * 0.994f + white * 0.085f, -1f, 1f);
                lp = Mathf.Lerp(lp, brown, 0.03f);
                float tail = lp * Mathf.Exp(-sec * 4.2f) * 0.9f;
                data[i] = (float)Math.Tanh((sub + tail) * 1.1f) * 0.9f;
            }
            return BuildClip(name, data);
        }

        private static AudioClip CreateSimpleLoop(string name, float bpm, int bars, int[] roots)
        {
            float beatDur = 60f / bpm;
            float totalDur = bars * 4 * beatDur;
            int totalSamples = Mathf.RoundToInt(totalDur * SampleRate);
            float[] data = new float[totalSamples];

            for (int b = 0; b < bars * 4; b++)
            {
                int midi = roots[(b / 4) % roots.Length];
                float freq = 440f * Mathf.Pow(2f, (midi - 69) / 12f);
                int start = Mathf.RoundToInt(b * beatDur * SampleRate);
                int len = Mathf.RoundToInt(beatDur * 0.65f * SampleRate);
                for (int n = 0; n < len; n++)
                {
                    float sec = (float)n / SampleRate;
                    float env = Mathf.Clamp01(sec / 0.005f) * Mathf.Exp(-sec * 6f);
                    data[(start + n) % totalSamples] += Mathf.Sin(2f * Mathf.PI * freq * sec) * env * 0.25f;
                }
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
