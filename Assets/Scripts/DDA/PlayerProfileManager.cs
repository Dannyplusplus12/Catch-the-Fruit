using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace CatchTheFruit
{
    [Serializable]
    public struct RunTelemetryRecord
    {
        public int score;
        public float durationSeconds;
        public float averageSellCombo;
        public int sellCount;
        public int eventsTriggered;
        public int livesLost;
        public bool usedRevive;
        public int mode;
        public long timestampUnix;
    }

    [Serializable]
    public class PlayerProfileData
    {
        // Skill & Performance
        public List<RunTelemetryRecord> recentRuns = new List<RunTelemetryRecord>();
        public int bestScoreDoubleTap;
        public int bestScoreTimed30s;
        public int bestScoreHardcore;
        public int bestScoreCraving;
        public int consecutiveShortOrFailedRuns;

        // Monetization & Ad Propensity
        public int totalRunsPlayed;
        public int totalRevivesOffered;
        public int totalRevivesAccepted;
        public int totalRewardedAdsWatched;
        public int totalInterstitialAdsWatched;
        public long lastAdUnixSeconds;

        // Progression State Snapshot (synced with EconomyManager)
        public int lastKnownCoins;
        public int miniSwarmLevel = 1;
        public int megaFrenzyLevel;
        public int magnetVortexLevel;
        public int goldLevel;
        public int feastLevel;
    }

    /// <summary>
    /// Silently tracks cross-session player telemetry, skill metrics, frustration streaks,
    /// monetization/ad propensity, and progression state in a persistent local JSON profile.
    /// </summary>
    public class PlayerProfileManager : MonoBehaviour
    {
        public static PlayerProfileManager Instance { get; private set; }

        private const string ProfileFileName = "catch_the_fruit_player_profile.json";
        private const string FallbackPrefsKey = "CatchTheFruit_PlayerProfile_v1";

        [Header("Optional Config Override")]
        [SerializeField] private DDAConfig config;

        private PlayerProfileData _data = new PlayerProfileData();
        private string _profileFilePath;
        private bool _subscribedGame;
        private bool _subscribedEvents;
        private bool _subscribedAds;
        private bool _subscribedEconomy;

        // Live per-run accumulators
        private bool _runInProgress;
        private int _runSellCount;
        private int _runSellFruitsTotal;
        private int _runEventsTriggered;
        private int _runLivesLost;
        private bool _runUsedRevive;

        // Live session timers
        private float _sessionLengthSeconds;
        private float _lastAdSessionTime = -1f;

        public PlayerProfileData Data => _data;
        public string ProfileFilePath => _profileFilePath;

        // --- Skill & Performance Metrics ---
        public int TotalRunsPlayed => _data.totalRunsPlayed;
        public int ConsecutiveShortOrFailedRuns => _data.consecutiveShortOrFailedRuns;

        public float RollingAverageScore { get; private set; }
        public float RollingAverageDuration { get; private set; }
        public float RollingAverageSellCombo { get; private set; }
        public float SkillScoreNormalized { get; private set; }
        public string SkillTierLabel { get; private set; } = "NOVICE";

        public int BestScore
        {
            get
            {
                var gm = GameManager.Instance;
                if (gm != null) return gm.HighScore;
                return Mathf.Max(_data.bestScoreDoubleTap, _data.bestScoreTimed30s);
            }
        }

        // --- Monetization & Ad Propensity Metrics ---
        public int TotalRevivesOffered => _data.totalRevivesOffered;
        public int TotalRevivesAccepted => _data.totalRevivesAccepted;
        public float ReviveAcceptanceRate => _data.totalRevivesOffered > 0
            ? (float)_data.totalRevivesAccepted / _data.totalRevivesOffered
            : 0f;
        public int TotalRewardedAdsWatched => _data.totalRewardedAdsWatched;
        public int TotalInterstitialAdsWatched => _data.totalInterstitialAdsWatched;
        public int TotalAdsWatched => _data.totalRewardedAdsWatched + _data.totalInterstitialAdsWatched;
        public float SessionLengthSeconds => _sessionLengthSeconds;

        public float TimeSinceLastAdSeconds
        {
            get
            {
                if (_lastAdSessionTime >= 0f)
                {
                    return Mathf.Max(0f, _sessionLengthSeconds - _lastAdSessionTime);
                }

                if (_data.lastAdUnixSeconds > 0)
                {
                    long nowUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                    long diff = nowUnix - _data.lastAdUnixSeconds;
                    return Mathf.Max(0f, diff);
                }

                // No ad ever watched yet
                return 9999f;
            }
        }

        // --- Live Progression State (from EconomyManager) ---
        public int CurrentCoins => EconomyManager.Instance != null ? EconomyManager.Instance.Coins : _data.lastKnownCoins;
        public int MiniSwarmLevel => EconomyManager.Instance != null ? EconomyManager.Instance.MiniSwarmLevel : _data.miniSwarmLevel;
        public int MegaFrenzyLevel => EconomyManager.Instance != null ? EconomyManager.Instance.MegaFrenzyLevel : _data.megaFrenzyLevel;
        public int MagnetVortexLevel => EconomyManager.Instance != null ? EconomyManager.Instance.MagnetVortexLevel : _data.magnetVortexLevel;
        public int GoldLevel => EconomyManager.Instance != null ? EconomyManager.Instance.GoldLevel : _data.goldLevel;
        public int FeastLevel => EconomyManager.Instance != null ? EconomyManager.Instance.FeastLevel : _data.feastLevel;

        public int UnlockedEventsCount
        {
            get
            {
                int count = 0;
                if (MiniSwarmLevel >= 1) count++;
                if (MegaFrenzyLevel >= 1) count++;
                if (MagnetVortexLevel >= 1) count++;
                if (GoldLevel >= 1) count++;
                if (FeastLevel >= 1) count++;
                return count;
            }
        }

        public int TotalUpgradeLevels => MiniSwarmLevel + MegaFrenzyLevel + MagnetVortexLevel + GoldLevel + FeastLevel;

        // --- Current Run Live Metrics ---
        public int CurrentRunSellCount => _runSellCount;
        public float CurrentRunAverageCombo => _runSellCount > 0 ? (float)_runSellFruitsTotal / _runSellCount : 0f;
        public int CurrentRunEventsTriggered => _runEventsTriggered;
        public int CurrentRunLivesLost => _runLivesLost;
        public bool CurrentRunUsedRevive => _runUsedRevive;

        public event Action OnProfileUpdated;

        private DDAConfig ActiveConfig
        {
            get
            {
                if (config != null) return config;
                if (DifficultyDirector.Instance != null && DifficultyDirector.Instance.Config != null)
                    return DifficultyDirector.Instance.Config;
                return null;
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _profileFilePath = Path.Combine(Application.persistentDataPath, ProfileFileName);
            LoadProfile();
            RecomputeDerivedMetrics();
        }

        private void OnEnable()
        {
            TrySubscribeAll();
        }

        private void Start()
        {
            TrySubscribeAll();
            SyncBestScoresAndProgression();
            RecomputeDerivedMetrics();
        }

        private void Update()
        {
            _sessionLengthSeconds += Time.unscaledDeltaTime;
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                SaveProfile();
            }
        }

        private void OnApplicationQuit()
        {
            SaveProfile();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                SaveProfile();
            }
            UnsubscribeAll();
        }

        private void TrySubscribeAll()
        {
            if (!_subscribedGame && GameManager.Instance != null)
            {
                var gm = GameManager.Instance;
                gm.OnRunStarted += HandleRunStarted;
                gm.OnFruitBatchSold += HandleFruitBatchSold;
                gm.OnLifeLost += HandleLifeLost;
                gm.OnReviveOffered += HandleReviveOffered;
                gm.OnReviveAccepted += HandleReviveAccepted;
                gm.OnRunEnded += HandleRunEnded;
                _subscribedGame = true;
            }

            if (!_subscribedEvents && EventManager.Instance != null)
            {
                EventManager.Instance.OnEventStarted += HandleEventStarted;
                _subscribedEvents = true;
            }

            if (!_subscribedAds && AdManager.Instance != null)
            {
                AdManager.Instance.OnAdCompleted += HandleAdCompleted;
                _subscribedAds = true;
            }

            if (!_subscribedEconomy && EconomyManager.Instance != null)
            {
                EconomyManager.Instance.OnCoinsChanged += HandleEconomyChanged;
                EconomyManager.Instance.OnUpgradesChanged += HandleUpgradesChanged;
                _subscribedEconomy = true;
            }
        }

        private void UnsubscribeAll()
        {
            if (_subscribedGame && GameManager.Instance != null)
            {
                var gm = GameManager.Instance;
                gm.OnRunStarted -= HandleRunStarted;
                gm.OnFruitBatchSold -= HandleFruitBatchSold;
                gm.OnLifeLost -= HandleLifeLost;
                gm.OnReviveOffered -= HandleReviveOffered;
                gm.OnReviveAccepted -= HandleReviveAccepted;
                gm.OnRunEnded -= HandleRunEnded;
                _subscribedGame = false;
            }

            if (_subscribedEvents && EventManager.Instance != null)
            {
                EventManager.Instance.OnEventStarted -= HandleEventStarted;
                _subscribedEvents = false;
            }

            if (_subscribedAds && AdManager.Instance != null)
            {
                AdManager.Instance.OnAdCompleted -= HandleAdCompleted;
                _subscribedAds = false;
            }

            if (_subscribedEconomy && EconomyManager.Instance != null)
            {
                EconomyManager.Instance.OnCoinsChanged -= HandleEconomyChanged;
                EconomyManager.Instance.OnUpgradesChanged -= HandleUpgradesChanged;
                _subscribedEconomy = false;
            }
        }

        // ------------------------------------------------------------------
        // Lifecycle Telemetry Handlers
        // ------------------------------------------------------------------
        private void HandleRunStarted(GameMode mode)
        {
            _runInProgress = true;
            _runSellCount = 0;
            _runSellFruitsTotal = 0;
            _runEventsTriggered = 0;
            _runLivesLost = 0;
            _runUsedRevive = false;
            SyncBestScoresAndProgression();
            OnProfileUpdated?.Invoke();
        }

        private void HandleFruitBatchSold(int finalBatchScore, int countSold, float multiplier)
        {
            if (!_runInProgress || countSold <= 0) return;
            _runSellCount++;
            _runSellFruitsTotal += countSold;
        }

        private void HandleEventStarted(EventType eventType)
        {
            if (!_runInProgress || eventType == EventType.None) return;
            _runEventsTriggered++;
        }

        private void HandleLifeLost(bool wasSpilled)
        {
            if (!_runInProgress) return;
            _runLivesLost++;
        }

        private void HandleReviveOffered()
        {
            _data.totalRevivesOffered++;
            SaveProfile();
            OnProfileUpdated?.Invoke();
        }

        private void HandleReviveAccepted()
        {
            _runUsedRevive = true;
            _data.totalRevivesAccepted++;
            SaveProfile();
            OnProfileUpdated?.Invoke();
        }

        private void HandleAdCompleted(bool isRewarded)
        {
            if (isRewarded)
                _data.totalRewardedAdsWatched++;
            else
                _data.totalInterstitialAdsWatched++;

            _lastAdSessionTime = _sessionLengthSeconds;
            _data.lastAdUnixSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            SaveProfile();
            OnProfileUpdated?.Invoke();
        }

        private void HandleEconomyChanged(int newTotal, int delta)
        {
            SyncBestScoresAndProgression();
        }

        private void HandleUpgradesChanged()
        {
            SyncBestScoresAndProgression();
            SaveProfile();
            OnProfileUpdated?.Invoke();
        }

        private void HandleRunEnded(int finalScore, float durationSeconds, bool usedRevive)
        {
            if (!_runInProgress) return;
            _runInProgress = false;

            var gm = GameManager.Instance;
            GameMode mode = gm != null ? gm.CurrentMode : GameMode.DoubleTapSell;

            // Evaluate frustration BEFORE appending this run so we compare against prior rolling average
            EvaluateFrustrationUpdate(finalScore, durationSeconds, mode);

            _data.totalRunsPlayed++;

            var record = new RunTelemetryRecord
            {
                score = Mathf.Max(0, finalScore),
                durationSeconds = Mathf.Max(0f, durationSeconds),
                averageSellCombo = CurrentRunAverageCombo,
                sellCount = _runSellCount,
                eventsTriggered = _runEventsTriggered,
                livesLost = _runLivesLost,
                usedRevive = usedRevive || _runUsedRevive,
                mode = (int)mode,
                timestampUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
            };

            if (_data.recentRuns == null)
            {
                _data.recentRuns = new List<RunTelemetryRecord>();
            }
            _data.recentRuns.Add(record);

            int window = ActiveConfig != null ? Mathf.Clamp(ActiveConfig.rollingWindowSize, 5, 10) : 8;
            while (_data.recentRuns.Count > window)
            {
                _data.recentRuns.RemoveAt(0);
            }

            SyncBestScoresAndProgression();
            RecomputeDerivedMetrics();
            SaveProfile();
            OnProfileUpdated?.Invoke();
        }

        private void EvaluateFrustrationUpdate(int finalScore, float durationSeconds, GameMode mode)
        {
            DDAConfig cfg = ActiveConfig;
            float shortDur = cfg != null ? cfg.shortRunDurationThreshold : 18f;
            float lowRatio = cfg != null ? cfg.lowScoreRatioThreshold : 0.45f;
            int minFloor = cfg != null ? cfg.beginnerMinScoreThreshold : 120;
            int maxFrust = cfg != null ? cfg.maxFrustrationCount : 5;

            bool isShortRun = GameModeInfo.UsesLives(mode) && durationSeconds < shortDur;
            float referenceScore = RollingAverageScore > 1f ? RollingAverageScore : minFloor;
            bool isLowScore = finalScore < Mathf.Max(minFloor * 0.65f, referenceScore * lowRatio);

            if (isShortRun || isLowScore)
            {
                _data.consecutiveShortOrFailedRuns = Mathf.Min(maxFrust, _data.consecutiveShortOrFailedRuns + 1);
            }
            else if (finalScore >= referenceScore * 0.85f || durationSeconds >= shortDur * 1.5f)
            {
                // Clean, satisfying run resets frustration streak
                _data.consecutiveShortOrFailedRuns = 0;
            }
            else
            {
                // Neutral run gently decays frustration by 1
                _data.consecutiveShortOrFailedRuns = Mathf.Max(0, _data.consecutiveShortOrFailedRuns - 1);
            }
        }

        private void SyncBestScoresAndProgression()
        {
            if (GameManager.Instance != null)
            {
                _data.bestScoreDoubleTap = Mathf.Max(_data.bestScoreDoubleTap, GameManager.Instance.GetBestScore(GameMode.DoubleTapSell));
                _data.bestScoreTimed30s = Mathf.Max(_data.bestScoreTimed30s, GameManager.Instance.GetBestScore(GameMode.Timed30s));
                _data.bestScoreHardcore = Mathf.Max(_data.bestScoreHardcore, GameManager.Instance.GetBestScore(GameMode.Hardcore));
                _data.bestScoreCraving = Mathf.Max(_data.bestScoreCraving, GameManager.Instance.GetBestScore(GameMode.Craving));
            }

            if (EconomyManager.Instance != null)
            {
                _data.lastKnownCoins = EconomyManager.Instance.Coins;
                _data.miniSwarmLevel = EconomyManager.Instance.MiniSwarmLevel;
                _data.megaFrenzyLevel = EconomyManager.Instance.MegaFrenzyLevel;
                _data.magnetVortexLevel = EconomyManager.Instance.MagnetVortexLevel;
                _data.goldLevel = EconomyManager.Instance.GoldLevel;
                _data.feastLevel = EconomyManager.Instance.FeastLevel;
            }
        }

        public void RecomputeDerivedMetrics()
        {
            if (_data.recentRuns == null || _data.recentRuns.Count == 0)
            {
                RollingAverageScore = 0f;
                RollingAverageDuration = 0f;
                RollingAverageSellCombo = 0f;
                SkillScoreNormalized = 0f;
                SkillTierLabel = "NOVICE";
                return;
            }

            float scoreSum = 0f;
            float durSum = 0f;
            float comboSum = 0f;
            int comboSamples = 0;
            int count = _data.recentRuns.Count;

            for (int i = 0; i < count; i++)
            {
                RunTelemetryRecord r = _data.recentRuns[i];
                scoreSum += r.score;
                durSum += r.durationSeconds;
                if (r.sellCount > 0 && r.averageSellCombo > 0f)
                {
                    comboSum += r.averageSellCombo;
                    comboSamples++;
                }
            }

            RollingAverageScore = scoreSum / count;
            RollingAverageDuration = durSum / count;
            RollingAverageSellCombo = comboSamples > 0 ? comboSum / comboSamples : 0f;

            DDAConfig cfg = ActiveConfig;
            float scoreCap = cfg != null ? Mathf.Max(100f, cfg.skillScoreCap) : 1800f;
            float durCap = cfg != null ? Mathf.Max(15f, cfg.skillDurationCap) : 95f;
            float comboCap = cfg != null ? Mathf.Max(1.5f, cfg.skillComboCap) : 4.5f;

            float scoreNorm = Mathf.Clamp01(RollingAverageScore / scoreCap);
            float durNorm = Mathf.Clamp01(RollingAverageDuration / durCap);
            float comboNorm = Mathf.Clamp01(RollingAverageSellCombo / comboCap);
            // Slight progression weighting so heavily upgraded players still feel engaging flow
            float progNorm = Mathf.Clamp01((TotalUpgradeLevels - 1f) / 14f);

            float rawSkill = scoreNorm * 0.50f + durNorm * 0.25f + comboNorm * 0.15f + progNorm * 0.10f;

            // Ramp confidence smoothly over first 4 runs so 1 lucky run doesn't skyrocket skill tier
            float confidence = Mathf.Clamp01(_data.totalRunsPlayed / 4f);
            SkillScoreNormalized = Mathf.Clamp01(rawSkill * Mathf.Lerp(0.35f, 1.0f, confidence));

            if (SkillScoreNormalized < 0.20f) SkillTierLabel = "NOVICE";
            else if (SkillScoreNormalized < 0.42f) SkillTierLabel = "CASUAL";
            else if (SkillScoreNormalized < 0.66f) SkillTierLabel = "SKILLED";
            else if (SkillScoreNormalized < 0.86f) SkillTierLabel = "PRO";
            else SkillTierLabel = "MASTER";
        }

        // ------------------------------------------------------------------
        // Persistent Local JSON Storage
        // ------------------------------------------------------------------
        public void LoadProfile()
        {
            string json = null;

            try
            {
                if (!string.IsNullOrEmpty(_profileFilePath) && File.Exists(_profileFilePath))
                {
                    json = File.ReadAllText(_profileFilePath);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[PlayerProfileManager] Could not read profile file, checking PlayerPrefs fallback: {ex.Message}");
            }

            if (string.IsNullOrEmpty(json) && PlayerPrefs.HasKey(FallbackPrefsKey))
            {
                json = PlayerPrefs.GetString(FallbackPrefsKey, string.Empty);
            }

            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    var loaded = JsonUtility.FromJson<PlayerProfileData>(json);
                    if (loaded != null)
                    {
                        _data = loaded;
                        if (_data.recentRuns == null) _data.recentRuns = new List<RunTelemetryRecord>();
                        return;
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[PlayerProfileManager] Corrupt JSON profile detected, resetting safely: {ex.Message}");
                }
            }

            _data = new PlayerProfileData();
        }

        public void SaveProfile()
        {
            if (_data == null) _data = new PlayerProfileData();
            SyncBestScoresAndProgression();

            string json = JsonUtility.ToJson(_data, true);

            try
            {
                string dir = Path.GetDirectoryName(_profileFilePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                File.WriteAllText(_profileFilePath, json);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[PlayerProfileManager] File write failed, using PlayerPrefs fallback: {ex.Message}");
            }

            PlayerPrefs.SetString(FallbackPrefsKey, json);
            PlayerPrefs.Save();
        }

        public void ResetProfileForDebug()
        {
            _data = new PlayerProfileData();
            _lastAdSessionTime = -1f;
            SyncBestScoresAndProgression();
            RecomputeDerivedMetrics();
            SaveProfile();
            OnProfileUpdated?.Invoke();
        }
    }
}
