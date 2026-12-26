using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Threading;
using UnityEngine;
using UnityEngine.Advertisements;

namespace CatchTheFruit
{
    /// <summary>
    /// Production Unity Ads SDK (com.unity.ads 4.x) manager handling initialization,
    /// automatic preloading with backoff retries, rewarded ads, smart DDA interstitials,
    /// and AudioListener / TimeScale safety.
    /// </summary>
    public class AdManager : MonoBehaviour,
        IUnityAdsInitializationListener,
        IUnityAdsLoadListener,
        IUnityAdsShowListener
    {
        public static AdManager Instance { get; private set; }

        private const string PrivacyConsentPrefKey = "CatchTheFruit_PrivacyConsent_v1";

        [Header("Centralized Config (Single Source of Truth)")]
        [Tooltip("Auto-loads Assets/Resources/MonetizationConfig.asset if left empty.")]
        [SerializeField] private MonetizationConfig config;

        [Header("Fallback Unity Dashboard IDs (Used only if MonetizationConfig is missing)")]
        [SerializeField] private string androidGameId = "1234567";
        [SerializeField] private string iOSGameId = "1234568";
        [Tooltip("Keep true during development so Unity Test Ads show immediately without risking policy violations.")]
        [SerializeField] private bool testMode = true;

        [Header("Fallback Ad Unit IDs")]
        [SerializeField] private string androidRewardedId = "Rewarded_Android";
        [SerializeField] private string iOSRewardedId = "Rewarded_iOS";
        [SerializeField] private string androidInterstitialId = "Interstitial_Android";
        [SerializeField] private string iOSInterstitialId = "Interstitial_iOS";

        [Header("Preload & Retry Settings")]
        [Tooltip("Initial retry delay (seconds) after an ad load or show failure. Uses capped exponential backoff.")]
        [SerializeField] private float reloadRetryDelaySeconds = 5f;
        [SerializeField] private float maxReloadRetryDelaySeconds = 30f;

        [Header("Fallback Interstitial Guardrails (Used if DifficultyDirector is absent)")]
        [SerializeField] private int fallbackMinRunsBeforeInterstitial = 2;
        [SerializeField] private float fallbackInterstitialCooldownSeconds = 90f;

#if UNITY_EDITOR
        [Header("Editor Offline Fallback")]
        [Tooltip("Optional Editor-only fallback used ONLY if Unity Ads fails to initialize (e.g., offline or placeholder Game IDs).")]
        [SerializeField] private bool useOfflineMockFallback = true;
        [SerializeField] private float editorMockAdDuration = 1.2f;
#endif

        private string _gameId;
        private string _rewardedAdUnitId;
        private string _interstitialAdUnitId;

        private bool isRewardedReady;
        private bool isInterstitialReady;
        private bool _isInitializing;
        private bool _isLoadingRewarded;
        private bool _isLoadingInterstitial;
        private bool _isShowingAd;
        private bool _activeAdIsRewarded;

        private float _previousTimeScale = 1f;
        private bool _didCapturePlaybackState;

        private int _rewardedRetryAttempts;
        private int _interstitialRetryAttempts;
        private int _initRetryAttempts;
        private const int MaxInitRetryAttempts = 2;

        private Coroutine _rewardedReloadRoutine;
        private Coroutine _interstitialReloadRoutine;
        private Coroutine _initRetryRoutine;
#if UNITY_EDITOR
        private Coroutine _editorFallbackRoutine;
#endif

        private Action _pendingRewardCallback;
        private Action _pendingClosedCallback;

        private int _mainThreadId;
        private readonly ConcurrentQueue<Action> _mainThreadQueue = new ConcurrentQueue<Action>();

        public bool IsShowingAd => _isShowingAd;
        public bool IsInitialized => Advertisement.isInitialized;

        /// <summary>
        /// Fires whenever an ad finishes playing. Parameter is true for Rewarded Ads, false for Interstitials.
        /// Consumed by PlayerProfileManager / DDA telemetry.
        /// </summary>
        public event Action<bool> OnAdCompleted;

        /// <summary>
        /// Fires whenever rewarded or interstitial readiness changes so UI buttons can refresh state.
        /// </summary>
        public event Action OnAdReadinessChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            _mainThreadId = Thread.CurrentThread.ManagedThreadId;

            ResolvePlatformAdIds();
            InitializeAds();
        }

        private void Update()
        {
            while (_mainThreadQueue.TryDequeue(out Action action))
            {
                try
                {
                    action?.Invoke();
                }
                catch (Exception ex)
                {
                    Debug.LogException(ex, this);
                }
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            if (_isShowingAd || _didCapturePlaybackState)
            {
                EndAdPlaybackState();
            }
        }

        private void ResolvePlatformAdIds()
        {
            if (config == null)
            {
                config = MonetizationConfig.LoadOrDefault();
            }

            bool useIOSIds =
#if UNITY_IOS
                true;
#else
                Application.platform == RuntimePlatform.IPhonePlayer;
#endif
            if (config != null)
            {
                testMode = config.useTestAds;
                _gameId = config.GetActiveGameId(useIOSIds);
                _rewardedAdUnitId = config.GetActiveRewardedId(useIOSIds);
                _interstitialAdUnitId = config.GetActiveInterstitialId(useIOSIds);
                reloadRetryDelaySeconds = Mathf.Max(1f, config.reloadRetryDelaySeconds);
                maxReloadRetryDelaySeconds = Mathf.Max(reloadRetryDelaySeconds, config.maxReloadRetryDelaySeconds);
                fallbackMinRunsBeforeInterstitial = Mathf.Max(0, config.fallbackMinRunsBeforeInterstitial);
                fallbackInterstitialCooldownSeconds = Mathf.Max(0f, config.fallbackInterstitialCooldownSeconds);
#if UNITY_EDITOR
                useOfflineMockFallback = config.useEditorOfflineAdFallback;
                editorMockAdDuration = Mathf.Max(0.25f, config.editorMockAdDuration);
#endif
            }
            else
            {
                _gameId = useIOSIds ? iOSGameId : androidGameId;
                _rewardedAdUnitId = useIOSIds ? iOSRewardedId : androidRewardedId;
                _interstitialAdUnitId = useIOSIds ? iOSInterstitialId : androidInterstitialId;
            }
        }

        /// <summary>
        /// Updates GDPR / CCPA privacy metadata for Unity Ads and persists the player's choice.
        /// Call from your privacy/settings dialog before or after initialization.
        /// </summary>
        public void SetPrivacyConsent(bool gdprConsent, bool ccpaOptIn)
        {
            PlayerPrefs.SetInt(PrivacyConsentPrefKey, gdprConsent ? 1 : 0);
            PlayerPrefs.Save();

            try
            {
                var gdprMeta = new MetaData("gdpr");
                gdprMeta.Set("consent", gdprConsent ? "true" : "false");
                Advertisement.SetMetaData(gdprMeta);

                var privacyMeta = new MetaData("privacy");
                privacyMeta.Set("consent", ccpaOptIn ? "true" : "false");
                Advertisement.SetMetaData(privacyMeta);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[AdManager] Failed to apply privacy metadata: {ex.Message}");
            }
        }

        private void ApplySavedPrivacyConsent()
        {
            if (config == null) return;
            if (PlayerPrefs.HasKey(PrivacyConsentPrefKey))
            {
                bool granted = PlayerPrefs.GetInt(PrivacyConsentPrefKey, 0) == 1;
                SetPrivacyConsent(granted, granted);
            }
            else if (config.requireExplicitPrivacyConsent)
            {
                SetPrivacyConsent(false, false);
            }
        }

        private void InitializeAds()
        {
            if (!Advertisement.isSupported)
            {
                Debug.LogWarning("[AdManager] Unity Ads is not supported on this platform.");
                return;
            }

            ApplySavedPrivacyConsent();

            if (Advertisement.isInitialized)
            {
                PreloadAllAds();
                return;
            }

            if (_isInitializing)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(_gameId))
            {
                Debug.LogWarning("[AdManager] Unity Ads Game ID is empty. Assign Android/iOS Game IDs in Assets/Resources/MonetizationConfig.asset.");
                return;
            }

            _isInitializing = true;
            Debug.Log($"[AdManager] Initializing Unity Ads (GameId={_gameId.Trim()}, testMode={testMode}).");

            try
            {
                Advertisement.Initialize(_gameId.Trim(), testMode, this);
            }
            catch (Exception ex)
            {
                _isInitializing = false;
                Debug.LogWarning($"[AdManager] Unity Ads Initialize threw an exception: {ex.Message}");
            }
        }

        private void PreloadAllAds()
        {
            LoadRewardedAd();
            LoadInterstitialAd();
        }

        private void LoadRewardedAd()
        {
            if (!Advertisement.isInitialized || _isLoadingRewarded || isRewardedReady)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(_rewardedAdUnitId))
            {
                Debug.LogWarning("[AdManager] Rewarded Ad Unit ID is empty.");
                return;
            }

            if (_rewardedReloadRoutine != null)
            {
                StopCoroutine(_rewardedReloadRoutine);
                _rewardedReloadRoutine = null;
            }

            _isLoadingRewarded = true;
            Advertisement.Load(_rewardedAdUnitId, this);
        }

        private void LoadInterstitialAd()
        {
            if (!Advertisement.isInitialized || _isLoadingInterstitial || isInterstitialReady)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(_interstitialAdUnitId))
            {
                Debug.LogWarning("[AdManager] Interstitial Ad Unit ID is empty.");
                return;
            }

            if (_interstitialReloadRoutine != null)
            {
                StopCoroutine(_interstitialReloadRoutine);
                _interstitialReloadRoutine = null;
            }

            _isLoadingInterstitial = true;
            Advertisement.Load(_interstitialAdUnitId, this);
        }

        /// <summary>
        /// Returns true when a Rewarded Ad is preloaded and ready to display.
        /// </summary>
        public bool IsRewardedAdReady()
        {
            if (_isShowingAd) return false;
            if (Advertisement.isInitialized && isRewardedReady) return true;
#if UNITY_EDITOR
            if (useOfflineMockFallback && !Advertisement.isInitialized) return true;
#endif
            return false;
        }

        /// <summary>
        /// Returns true when an Interstitial Ad is preloaded and ready to display.
        /// </summary>
        public bool IsInterstitialAdReady()
        {
            if (_isShowingAd) return false;
            if (Advertisement.isInitialized && isInterstitialReady) return true;
#if UNITY_EDITOR
            if (useOfflineMockFallback && !Advertisement.isInitialized) return true;
#endif
            return false;
        }

        /// <summary>
        /// Displays a rewarded ad. Fires onRewardEarned ONLY when the ad completes
        /// (UnityAdsShowCompletionState.COMPLETED), followed by onAdClosed.
        /// If skipped, failed, or unavailable offline, invokes onAdClosed without granting the reward.
        /// </summary>
        public void ShowRewardedAd(Action onRewardEarned, Action onAdClosed = null)
        {
            if (_isShowingAd)
            {
                onAdClosed?.Invoke();
                return;
            }

            if (Advertisement.isInitialized && isRewardedReady)
            {
                _activeAdIsRewarded = true;
                _pendingRewardCallback = onRewardEarned;
                _pendingClosedCallback = onAdClosed;
                isRewardedReady = false;
                OnAdReadinessChanged?.Invoke();

                BeginAdPlaybackState();

                try
                {
                    Advertisement.Show(_rewardedAdUnitId, this);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[AdManager] Advertisement.Show failed for rewarded ad: {ex.Message}");
                    EndAdPlaybackState();
                    Action closed = _pendingClosedCallback;
                    ClearPendingCallbacks();
                    ScheduleReload(isRewarded: true);
                    OnAdReadinessChanged?.Invoke();
                    closed?.Invoke();
                }
                return;
            }

#if UNITY_EDITOR
            if (useOfflineMockFallback && !Advertisement.isInitialized)
            {
                Debug.Log("[AdManager] Unity Ads unavailable in Editor; running offline mock fallback for rewarded ad.");
                StartEditorOfflineFallback(isRewarded: true, onRewardEarned, onAdClosed);
                return;
            }
#endif

            Debug.Log($"[AdManager] Rewarded ad not ready (initialized={Advertisement.isInitialized}, ready={isRewardedReady}). Failing gracefully.");
            TryRecoverAdPipeline(loadRewarded: true, loadInterstitial: false);
            onAdClosed?.Invoke();
        }

        /// <summary>
        /// Smart Game Over interstitial hook that respects rookie protection (never on first 2 runs),
        /// cooldown timer (>= 90s since last ad), same-run rewarded revive skip, and frustration protection.
        /// Returns true if an interstitial ad was displayed.
        /// </summary>
        public bool TryShowSmartInterstitial(Action onAdClosed = null)
        {
            if (SkinManager.Instance != null && SkinManager.Instance.HasRemovedForcedInterstitial)
            {
                Debug.Log("[AdManager] Smart Interstitial skipped: RemoveForcedInterstitial purchased.");
                onAdClosed?.Invoke();
                return false;
            }

            if (!IsInterstitialAdReady())
            {
                if (!_isShowingAd)
                {
                    TryRecoverAdPipeline(loadRewarded: false, loadInterstitial: true);
                }
                onAdClosed?.Invoke();
                return false;
            }

            bool shouldShow;
            string reason;

            if (DifficultyDirector.Instance != null)
            {
                shouldShow = DifficultyDirector.Instance.ShouldShowSmartInterstitial(out reason);
            }
            else
            {
                shouldShow = EvaluateFallbackInterstitialGate(out reason);
            }

            if (!shouldShow)
            {
                Debug.Log($"[AdManager] Smart Interstitial skipped: {reason}");
                onAdClosed?.Invoke();
                return false;
            }

            if (Advertisement.isInitialized && isInterstitialReady)
            {
                _activeAdIsRewarded = false;
                _pendingRewardCallback = null;
                _pendingClosedCallback = onAdClosed;
                isInterstitialReady = false;
                OnAdReadinessChanged?.Invoke();

                BeginAdPlaybackState();

                try
                {
                    Advertisement.Show(_interstitialAdUnitId, this);
                    return true;
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[AdManager] Advertisement.Show failed for interstitial ad: {ex.Message}");
                    EndAdPlaybackState();
                    Action closed = _pendingClosedCallback;
                    ClearPendingCallbacks();
                    ScheduleReload(isRewarded: false);
                    OnAdReadinessChanged?.Invoke();
                    closed?.Invoke();
                    return false;
                }
            }

#if UNITY_EDITOR
            if (useOfflineMockFallback && !Advertisement.isInitialized)
            {
                Debug.Log("[AdManager] Unity Ads unavailable in Editor; running offline mock fallback for interstitial ad.");
                StartEditorOfflineFallback(isRewarded: false, null, onAdClosed);
                return true;
            }
#endif

            onAdClosed?.Invoke();
            return false;
        }

        private bool EvaluateFallbackInterstitialGate(out string reason)
        {
            var profile = PlayerProfileManager.Instance;
            int totalRuns = profile != null ? profile.TotalRunsPlayed : 0;
            if (totalRuns <= fallbackMinRunsBeforeInterstitial)
            {
                reason = $"Rookie({totalRuns}/{fallbackMinRunsBeforeInterstitial})";
                return false;
            }

            if (GameManager.Instance != null && GameManager.Instance.HasUsedReviveThisRun)
            {
                reason = "UsedRevive";
                return false;
            }

            float sinceLastAd = profile != null ? profile.TimeSinceLastAdSeconds : 9999f;
            if (sinceLastAd < fallbackInterstitialCooldownSeconds)
            {
                reason = $"Cooldown({Mathf.RoundToInt(sinceLastAd)}s)";
                return false;
            }

            reason = "SHOW";
            return true;
        }

        // ------------------------------------------------------------------
        // IUnityAdsInitializationListener
        // ------------------------------------------------------------------
        public void OnInitializationComplete()
        {
            RunOnMainThread(() =>
            {
                _isInitializing = false;
                _initRetryAttempts = 0;
                if (_initRetryRoutine != null)
                {
                    StopCoroutine(_initRetryRoutine);
                    _initRetryRoutine = null;
                }

                Debug.Log($"[AdManager] Unity Ads initialization complete (testMode={testMode}). Preloading ads...");
                PreloadAllAds();
            });
        }

        public void OnInitializationFailed(UnityAdsInitializationError error, string message)
        {
            RunOnMainThread(() =>
            {
                _isInitializing = false;
                isRewardedReady = false;
                isInterstitialReady = false;
                OnAdReadinessChanged?.Invoke();

                Debug.LogWarning($"[AdManager] Unity Ads initialization failed ({error}): {message}");

                if (error != UnityAdsInitializationError.INVALID_ARGUMENT
                    && _initRetryAttempts < MaxInitRetryAttempts
                    && gameObject.activeInHierarchy)
                {
                    _initRetryAttempts++;
                    float delay = Mathf.Clamp(reloadRetryDelaySeconds * 3f * _initRetryAttempts, 10f, 45f);
                    if (_initRetryRoutine != null) StopCoroutine(_initRetryRoutine);
                    _initRetryRoutine = StartCoroutine(RetryInitRoutine(delay));
                }
            });
        }

        // ------------------------------------------------------------------
        // IUnityAdsLoadListener
        // ------------------------------------------------------------------
        public void OnUnityAdsAdLoaded(string placementId)
        {
            RunOnMainThread(() =>
            {
                if (placementId == _rewardedAdUnitId)
                {
                    _isLoadingRewarded = false;
                    isRewardedReady = true;
                    _rewardedRetryAttempts = 0;
                    Debug.Log($"[AdManager] Rewarded ad loaded: {placementId}");
                }
                else if (placementId == _interstitialAdUnitId)
                {
                    _isLoadingInterstitial = false;
                    isInterstitialReady = true;
                    _interstitialRetryAttempts = 0;
                    Debug.Log($"[AdManager] Interstitial ad loaded: {placementId}");
                }

                OnAdReadinessChanged?.Invoke();
            });
        }

        public void OnUnityAdsFailedToLoad(string placementId, UnityAdsLoadError error, string message)
        {
            RunOnMainThread(() =>
            {
                Debug.LogWarning($"[AdManager] Ad failed to load ({placementId}, {error}): {message}");

                if (placementId == _rewardedAdUnitId)
                {
                    _isLoadingRewarded = false;
                    isRewardedReady = false;
                    ScheduleReload(isRewarded: true);
                }
                else if (placementId == _interstitialAdUnitId)
                {
                    _isLoadingInterstitial = false;
                    isInterstitialReady = false;
                    ScheduleReload(isRewarded: false);
                }

                OnAdReadinessChanged?.Invoke();
            });
        }

        // ------------------------------------------------------------------
        // IUnityAdsShowListener
        // ------------------------------------------------------------------
        public void OnUnityAdsShowStart(string placementId)
        {
            RunOnMainThread(() =>
            {
                BeginAdPlaybackState();
                Debug.Log($"[AdManager] Ad started showing: {placementId}");
            });
        }

        public void OnUnityAdsShowClick(string placementId)
        {
            RunOnMainThread(() =>
            {
                Debug.Log($"[AdManager] Ad clicked: {placementId}");
            });
        }

        public void OnUnityAdsShowComplete(string placementId, UnityAdsShowCompletionState showCompletionState)
        {
            RunOnMainThread(() =>
            {
                bool isRewarded = IsRewardedPlacement(placementId);

                EndAdPlaybackState();

                Action rewardCallback = _pendingRewardCallback;
                Action closedCallback = _pendingClosedCallback;
                ClearPendingCallbacks();

                // Automatically preload the next ad immediately
                if (isRewarded)
                {
                    isRewardedReady = false;
                    LoadRewardedAd();
                }
                else
                {
                    isInterstitialReady = false;
                    LoadInterstitialAd();
                }

                OnAdReadinessChanged?.Invoke();

                if (isRewarded)
                {
                    if (showCompletionState == UnityAdsShowCompletionState.COMPLETED)
                    {
                        Debug.Log($"[AdManager] Rewarded ad completed ({placementId}); granting reward.");
                        OnAdCompleted?.Invoke(true);
                        rewardCallback?.Invoke();
                    }
                    else
                    {
                        Debug.Log($"[AdManager] Rewarded ad closed without completion ({placementId}, {showCompletionState}); no reward granted.");
                    }

                    closedCallback?.Invoke();
                }
                else
                {
                    Debug.Log($"[AdManager] Interstitial ad finished ({placementId}, {showCompletionState}).");
                    OnAdCompleted?.Invoke(false);
                    closedCallback?.Invoke();
                }
            });
        }

        public void OnUnityAdsShowFailure(string placementId, UnityAdsShowError error, string message)
        {
            RunOnMainThread(() =>
            {
                Debug.LogWarning($"[AdManager] Ad failed to show ({placementId}, {error}): {message}");

                bool isRewarded = IsRewardedPlacement(placementId);

                EndAdPlaybackState();

                Action closedCallback = _pendingClosedCallback;
                ClearPendingCallbacks();

                if (isRewarded)
                {
                    isRewardedReady = false;
                    ScheduleReload(isRewarded: true);
                }
                else
                {
                    isInterstitialReady = false;
                    ScheduleReload(isRewarded: false);
                }

                OnAdReadinessChanged?.Invoke();
                closedCallback?.Invoke();
            });
        }

        // ------------------------------------------------------------------
        // Playback State, Threading & Retry Helpers
        // ------------------------------------------------------------------
        private bool IsRewardedPlacement(string placementId)
        {
            if (!string.IsNullOrEmpty(placementId))
            {
                if (placementId == _rewardedAdUnitId) return true;
                if (placementId == _interstitialAdUnitId) return false;
            }
            return _activeAdIsRewarded;
        }

        private void BeginAdPlaybackState()
        {
            if (!_didCapturePlaybackState)
            {
                _previousTimeScale = Time.timeScale;
                _didCapturePlaybackState = true;
            }

            _isShowingAd = true;
            if (Time.timeScale != 0f)
            {
                Time.timeScale = 0f;
            }
            AudioListener.pause = true;
        }

        private void EndAdPlaybackState()
        {
            AudioListener.pause = false;
            if (_didCapturePlaybackState)
            {
                Time.timeScale = _previousTimeScale;
                _didCapturePlaybackState = false;
            }
            _isShowingAd = false;
        }

        private void ClearPendingCallbacks()
        {
            _pendingRewardCallback = null;
            _pendingClosedCallback = null;
        }

        private void TryRecoverAdPipeline(bool loadRewarded, bool loadInterstitial)
        {
            if (!Advertisement.isSupported) return;

            if (!Advertisement.isInitialized)
            {
                if (!_isInitializing)
                {
                    InitializeAds();
                }
                return;
            }

            if (loadRewarded && !isRewardedReady && !_isLoadingRewarded)
            {
                LoadRewardedAd();
            }

            if (loadInterstitial && !isInterstitialReady && !_isLoadingInterstitial)
            {
                LoadInterstitialAd();
            }
        }

        private void ScheduleReload(bool isRewarded)
        {
            if (!gameObject.activeInHierarchy || !Advertisement.isInitialized)
            {
                return;
            }

            float baseDelay = Mathf.Max(1f, reloadRetryDelaySeconds);
            float maxDelay = Mathf.Max(baseDelay, maxReloadRetryDelaySeconds);

            if (isRewarded)
            {
                _rewardedRetryAttempts++;
                float delay = Mathf.Min(maxDelay, baseDelay * Mathf.Pow(2f, _rewardedRetryAttempts - 1));
                if (_rewardedReloadRoutine != null) StopCoroutine(_rewardedReloadRoutine);
                _rewardedReloadRoutine = StartCoroutine(RetryLoadRoutine(isRewarded: true, delay));
            }
            else
            {
                _interstitialRetryAttempts++;
                float delay = Mathf.Min(maxDelay, baseDelay * Mathf.Pow(2f, _interstitialRetryAttempts - 1));
                if (_interstitialReloadRoutine != null) StopCoroutine(_interstitialReloadRoutine);
                _interstitialReloadRoutine = StartCoroutine(RetryLoadRoutine(isRewarded: false, delay));
            }
        }

        private IEnumerator RetryLoadRoutine(bool isRewarded, float delaySeconds)
        {
            yield return new WaitForSecondsRealtime(delaySeconds);

            if (isRewarded)
            {
                _rewardedReloadRoutine = null;
                LoadRewardedAd();
            }
            else
            {
                _interstitialReloadRoutine = null;
                LoadInterstitialAd();
            }
        }

        private IEnumerator RetryInitRoutine(float delaySeconds)
        {
            yield return new WaitForSecondsRealtime(delaySeconds);
            _initRetryRoutine = null;
            if (!Advertisement.isInitialized && !_isInitializing)
            {
                InitializeAds();
            }
        }

        private void RunOnMainThread(Action action)
        {
            if (action == null) return;

            if (Thread.CurrentThread.ManagedThreadId == _mainThreadId)
            {
                action();
            }
            else
            {
                _mainThreadQueue.Enqueue(action);
            }
        }

#if UNITY_EDITOR
        private void StartEditorOfflineFallback(bool isRewarded, Action onRewardEarned, Action onAdClosed)
        {
            if (_editorFallbackRoutine != null)
            {
                StopCoroutine(_editorFallbackRoutine);
            }
            _editorFallbackRoutine = StartCoroutine(RunEditorOfflineFallbackRoutine(isRewarded, onRewardEarned, onAdClosed));
        }

        private IEnumerator RunEditorOfflineFallbackRoutine(bool isRewarded, Action onRewardEarned, Action onAdClosed)
        {
            BeginAdPlaybackState();
            yield return new WaitForSecondsRealtime(Mathf.Max(0.25f, editorMockAdDuration));
            EndAdPlaybackState();
            _editorFallbackRoutine = null;

            OnAdCompleted?.Invoke(isRewarded);
            if (isRewarded)
            {
                onRewardEarned?.Invoke();
            }
            onAdClosed?.Invoke();
        }
#endif
    }
}
