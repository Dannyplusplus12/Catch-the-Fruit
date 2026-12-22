using System;
using UnityEngine;

namespace CatchTheFruit
{
    public enum DirectorState
    {
        FLOW = 0,
        MERCY = 1,
        CLIMAX_PB = 2,
        POST_REVIVE = 3
    }

    /// <summary>
    /// Central Dynamic Difficulty Adjustment (DDA) AI Director.
    /// Evaluates the live run state + PlayerProfileManager telemetry against DDAConfig
    /// and outputs smooth, clamped multipliers queried by FruitSpawner, EventManager, and GameManager.
    /// </summary>
    public class DifficultyDirector : MonoBehaviour
    {
        public static DifficultyDirector Instance { get; private set; }

        [Header("Data-Driven Config")]
        [SerializeField] private DDAConfig config;

        private DDAConfig _runtimeFallbackConfig;
        private bool _subscribedGame;
        private bool _subscribedEvents;

        // Post-Revive Hero Moment tracking
        private float _postReviveTimer;
        private bool _postReviveWaitingForSell;
        private float _postReviveSellGraceTimer;

        // Track PB baseline at run start so beating PB mid-run keeps climax ratio stable around the old PB
        private int _runStartPersonalBest;

        // Live smoothed outputs
        public DirectorState CurrentState { get; private set; } = DirectorState.FLOW;
        public float Tension { get; private set; }
        public float SpawnRateMultiplier { get; private set; } = 1f;
        public float EffectiveRampRateMultiplier { get; private set; } = 1f;
        public float GravityMultiplier { get; private set; } = 1f;
        public float BombChanceMultiplier { get; private set; } = 1f;
        public float HeartChanceMultiplier { get; private set; } = 1f;
        public float StarfruitChanceMultiplier { get; private set; } = 1f;
        public float EventLuckMultiplier { get; private set; } = 1f;

        // Target outputs (pre-smoothing, handy for debugging)
        private float _targetTension;
        private float _targetSpawnRateMult = 1f;
        private float _targetRampRateMult = 1f;
        private float _targetGravityMult = 1f;
        private float _targetBombMult = 1f;
        private float _targetHeartMult = 1f;
        private float _targetStarfruitMult = 1f;
        private float _targetEventLuckMult = 1f;

        public float PostReviveTimeRemaining => Mathf.Max(0f, _postReviveTimer);
        public string LastInterstitialDecision { get; private set; } = "NONE";

        public float SkillTierNormalized => PlayerProfileManager.Instance != null
            ? PlayerProfileManager.Instance.SkillScoreNormalized
            : 0f;

        public string SkillTierLabel => PlayerProfileManager.Instance != null
            ? PlayerProfileManager.Instance.SkillTierLabel
            : "NOVICE";

        public int FrustrationCount => PlayerProfileManager.Instance != null
            ? PlayerProfileManager.Instance.ConsecutiveShortOrFailedRuns
            : 0;

        public DDAConfig Config
        {
            get
            {
                if (config != null) return config;
                config = Resources.Load<DDAConfig>("DDAConfig");
                if (config != null) return config;

                if (_runtimeFallbackConfig == null)
                {
                    _runtimeFallbackConfig = ScriptableObject.CreateInstance<DDAConfig>();
                }
                return _runtimeFallbackConfig;
            }
        }

        public event Action<DirectorState> OnDirectorStateChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnEnable()
        {
            TrySubscribe();
        }

        private void Start()
        {
            TrySubscribe();
            EvaluateTargetsAndSnap();
        }

        private void OnDestroy()
        {
            Unsubscribe();
            if (_runtimeFallbackConfig != null)
            {
                Destroy(_runtimeFallbackConfig);
                _runtimeFallbackConfig = null;
            }
        }

        private void TrySubscribe()
        {
            if (!_subscribedGame && GameManager.Instance != null)
            {
                var gm = GameManager.Instance;
                gm.OnRunStarted += HandleRunStarted;
                gm.OnFruitBatchSold += HandleFruitBatchSold;
                gm.OnReviveAccepted += HandleReviveAccepted;
                gm.OnRunEnded += HandleRunEnded;
                _subscribedGame = true;
            }

            if (!_subscribedEvents && EventManager.Instance != null)
            {
                EventManager.Instance.OnEventStarted += HandleEventStarted;
                _subscribedEvents = true;
            }
        }

        private void Unsubscribe()
        {
            if (_subscribedGame && GameManager.Instance != null)
            {
                var gm = GameManager.Instance;
                gm.OnRunStarted -= HandleRunStarted;
                gm.OnFruitBatchSold -= HandleFruitBatchSold;
                gm.OnReviveAccepted -= HandleReviveAccepted;
                gm.OnRunEnded -= HandleRunEnded;
                _subscribedGame = false;
            }

            if (_subscribedEvents && EventManager.Instance != null)
            {
                EventManager.Instance.OnEventStarted -= HandleEventStarted;
                _subscribedEvents = false;
            }
        }

        private void HandleRunStarted(GameMode mode)
        {
            _postReviveTimer = 0f;
            _postReviveWaitingForSell = false;
            _postReviveSellGraceTimer = 0f;
            _runStartPersonalBest = GameManager.Instance != null ? GameManager.Instance.GetBestScore(mode) : 0;

            EvaluateTargetsAndSnap();
        }

        private void HandleReviveAccepted()
        {
            DDAConfig cfg = Config;
            _postReviveTimer = cfg.postReviveHeroDuration;
            _postReviveWaitingForSell = cfg.keepEventBoostUntilNextSell;
            _postReviveSellGraceTimer = cfg.postReviveHeroDuration + 5.0f;

            // Snap cleanly into POST_REVIVE immediately so the first drop after countdown is clean & rewarding
            EvaluateTargetsAndSnap();
        }

        private void HandleFruitBatchSold(int finalBatchScore, int countSold, float multiplier)
        {
            // Keep post-revive event luck active THROUGH EventManager.HandleDoubleTapSellCompleted
            // (which runs right after RegisterMarketBatchSold), then clear on next frame or event start.
            if (_postReviveWaitingForSell)
            {
                _postReviveSellGraceTimer = Mathf.Min(_postReviveSellGraceTimer, 0.15f);
            }
        }

        private void HandleEventStarted(EventType eventType)
        {
            // Once the post-revive hero event triggers, consume the next-sell boost flag
            if (_postReviveWaitingForSell && eventType != EventType.None)
            {
                _postReviveWaitingForSell = false;
                _postReviveSellGraceTimer = 0f;
            }
        }

        private void HandleRunEnded(int finalScore, float durationSeconds, bool usedRevive)
        {
            _postReviveTimer = 0f;
            _postReviveWaitingForSell = false;
            _postReviveSellGraceTimer = 0f;
        }

        private void Update()
        {
            DDAConfig cfg = Config;
            if (!cfg.enableDDA)
            {
                ResetToNeutral();
                return;
            }

            var gm = GameManager.Instance;
            bool isPlaying = gm != null && gm.CurrentState == GameState.Playing;

            if (isPlaying)
            {
                float dt = Time.deltaTime;
                if (_postReviveTimer > 0f)
                {
                    _postReviveTimer = Mathf.Max(0f, _postReviveTimer - dt);
                }
                if (_postReviveWaitingForSell)
                {
                    _postReviveSellGraceTimer = Mathf.Max(0f, _postReviveSellGraceTimer - dt);
                    if (_postReviveSellGraceTimer <= 0f)
                    {
                        _postReviveWaitingForSell = false;
                    }
                }
            }

            EvaluateTargets();

            float step = (isPlaying ? Time.deltaTime : Time.unscaledDeltaTime) * Mathf.Max(0.5f, cfg.multiplierSmoothSpeed);
            float t = 1f - Mathf.Exp(-step);

            Tension = Mathf.Clamp01(Mathf.Lerp(Tension, _targetTension, t));
            SpawnRateMultiplier = cfg.ClampSpawnRate(Mathf.Lerp(SpawnRateMultiplier, _targetSpawnRateMult, t));
            EffectiveRampRateMultiplier = Mathf.Clamp(Mathf.Lerp(EffectiveRampRateMultiplier, _targetRampRateMult, t), 0.70f, 1.50f);
            GravityMultiplier = cfg.ClampGravity(Mathf.Lerp(GravityMultiplier, _targetGravityMult, t));
            BombChanceMultiplier = cfg.ClampBomb(Mathf.Lerp(BombChanceMultiplier, _targetBombMult, t));
            HeartChanceMultiplier = cfg.ClampHeart(Mathf.Lerp(HeartChanceMultiplier, _targetHeartMult, t));
            StarfruitChanceMultiplier = cfg.ClampStarfruit(Mathf.Lerp(StarfruitChanceMultiplier, _targetStarfruitMult, t));
            EventLuckMultiplier = cfg.ClampEventLuck(Mathf.Lerp(EventLuckMultiplier, _targetEventLuckMult, t));
        }

        private void EvaluateTargetsAndSnap()
        {
            DDAConfig cfg = Config;
            if (!cfg.enableDDA)
            {
                ResetToNeutral();
                return;
            }

            EvaluateTargets();
            Tension = Mathf.Clamp01(_targetTension);
            SpawnRateMultiplier = cfg.ClampSpawnRate(_targetSpawnRateMult);
            EffectiveRampRateMultiplier = Mathf.Clamp(_targetRampRateMult, 0.70f, 1.50f);
            GravityMultiplier = cfg.ClampGravity(_targetGravityMult);
            BombChanceMultiplier = cfg.ClampBomb(_targetBombMult);
            HeartChanceMultiplier = cfg.ClampHeart(_targetHeartMult);
            StarfruitChanceMultiplier = cfg.ClampStarfruit(_targetStarfruitMult);
            EventLuckMultiplier = cfg.ClampEventLuck(_targetEventLuckMult);
        }

        private void ResetToNeutral()
        {
            SetDirectorState(DirectorState.FLOW);
            Tension = 0.5f;
            SpawnRateMultiplier = 1f;
            EffectiveRampRateMultiplier = 1f;
            GravityMultiplier = 1f;
            BombChanceMultiplier = 1f;
            HeartChanceMultiplier = 1f;
            StarfruitChanceMultiplier = 1f;
            EventLuckMultiplier = 1f;
        }

        private void EvaluateTargets()
        {
            DDAConfig cfg = Config;
            var gm = GameManager.Instance;
            var profile = PlayerProfileManager.Instance;

            float skill = profile != null ? profile.SkillScoreNormalized : 0f;
            int totalRuns = profile != null ? profile.TotalRunsPlayed : 0;
            int frustration = profile != null ? profile.ConsecutiveShortOrFailedRuns : 0;

            bool isPlaying = gm != null && gm.CurrentState == GameState.Playing;
            int currentScore = gm != null ? gm.Score : 0;
            int lives = gm != null ? gm.Lives : 3;
            int maxLives = gm != null ? gm.MaxLives : 3;
            int basketCount = gm != null ? gm.BasketFruitCount : 0;
            float elapsed = gm != null ? gm.ElapsedPlayTime : 0f;
            bool usesLives = gm == null || GameModeInfo.UsesLives(gm.CurrentMode);

            int referenceBest = Mathf.Max(_runStartPersonalBest, gm != null ? gm.HighScore : 0);
            float pbRatio = (referenceBest >= cfg.minBestScoreForPBClimax && referenceBest > 0)
                ? (float)currentScore / referenceBest
                : 0f;

            // --- Base Flow-State targets scaled smoothly by player's personal Skill Tier ---
            float flowSpawn = Mathf.Lerp(cfg.flowNoviceSpawnMult, cfg.flowMasterSpawnMult, skill);
            float flowGrav = Mathf.Lerp(cfg.flowNoviceGravityMult, cfg.flowMasterGravityMult, skill);
            float flowBomb = Mathf.Lerp(cfg.flowNoviceBombMult, cfg.flowMasterBombMult, skill);
            float flowRamp = cfg.EvaluateSkillRampMultiplier(skill);

            // Long-run pacing: gently increase excitement on extended runs so sessions stay punchy
            float fatigue01 = isPlaying && elapsed > cfg.longRunFatigueStartSeconds
                ? Mathf.Clamp01((elapsed - cfg.longRunFatigueStartSeconds) / Mathf.Max(5f, cfg.longRunFatigueRampSeconds))
                : 0f;
            float fatigueExtraTension = fatigue01 * cfg.longRunMaxExtraTension;
            flowSpawn += fatigue01 * 0.08f;
            flowGrav += fatigue01 * 0.04f;
            flowBomb += fatigue01 * 0.10f;

            float baseFlowTension = Mathf.Clamp01(0.32f + skill * 0.36f + fatigueExtraTension);

            // --- Evaluate 4 Director States in clear priority order ---
            bool isPostRevive = _postReviveTimer > 0f;
            bool isApproachingPB = isPlaying
                && usesLives
                && referenceBest >= cfg.minBestScoreForPBClimax
                && pbRatio >= cfg.pbApproachMinRatio
                && pbRatio <= cfg.pbApproachMaxRatio;
            bool isHighStack = isPlaying && usesLives && basketCount >= cfg.highBasketStackThreshold;
            bool isClimax = isApproachingPB || isHighStack;

            bool isRookie = totalRuns < cfg.rookieRunCount;
            bool isFrustrated = frustration >= cfg.frustrationTriggerCount;
            // Allow a rookie/recovering player to graduate into Climax if they are having a breakthrough run!
            bool isMercy = !isPostRevive && !isClimax && (isRookie || isFrustrated);

            DirectorState nextState;
            if (isPostRevive)
            {
                nextState = DirectorState.POST_REVIVE;

                // Smooth taper out during the final 2.5 seconds of the Hero Moment
                float heroBlend = Mathf.Clamp01(_postReviveTimer / Mathf.Min(2.5f, Mathf.Max(0.5f, cfg.postReviveHeroDuration)));
                _targetSpawnRateMult = Mathf.Lerp(flowSpawn, cfg.postReviveSpawnRateMult, heroBlend);
                _targetGravityMult = Mathf.Lerp(flowGrav, cfg.postReviveGravityMult, heroBlend);
                _targetBombMult = Mathf.Lerp(flowBomb, cfg.postReviveBombMult, heroBlend);
                _targetHeartMult = Mathf.Lerp(1.0f, cfg.postReviveHeartMult, heroBlend);
                _targetStarfruitMult = Mathf.Lerp(1.0f, cfg.postReviveStarfruitMult, heroBlend);
                _targetEventLuckMult = Mathf.Lerp(1.0f, cfg.postReviveEventLuckMult, heroBlend);
                _targetRampRateMult = Mathf.Lerp(flowRamp, 0.88f, heroBlend);
                _targetTension = Mathf.Lerp(baseFlowTension, 0.22f, heroBlend);
            }
            else if (isMercy)
            {
                nextState = DirectorState.MERCY;

                // Scale mercy intensity smoothly: full mercy on high frustration or Run 1, softer on Run 3
                float rookieFactor = isRookie
                    ? Mathf.Lerp(1.0f, 0.55f, (float)totalRuns / Mathf.Max(1f, cfg.rookieRunCount))
                    : 0f;
                float frustFactor = isFrustrated
                    ? Mathf.Lerp(0.65f, 1.0f, Mathf.Clamp01((float)(frustration - cfg.frustrationTriggerCount) / Mathf.Max(1f, cfg.maxFrustrationCount - cfg.frustrationTriggerCount)))
                    : 0f;
                float mercyWeight = Mathf.Clamp01(Mathf.Max(rookieFactor, frustFactor));

                _targetSpawnRateMult = Mathf.Lerp(flowSpawn, cfg.mercySpawnRateMult, mercyWeight);
                _targetGravityMult = Mathf.Lerp(flowGrav, cfg.mercyGravityMult, mercyWeight);
                _targetBombMult = Mathf.Lerp(flowBomb, cfg.mercyBombMult, mercyWeight);
                _targetHeartMult = Mathf.Lerp(1.0f, cfg.mercyHeartMult, mercyWeight);
                _targetStarfruitMult = Mathf.Lerp(1.0f, cfg.mercyStarfruitMult, mercyWeight);
                _targetEventLuckMult = Mathf.Lerp(1.0f, cfg.mercyEventLuckMult, mercyWeight);
                _targetRampRateMult = Mathf.Lerp(flowRamp, 0.80f, mercyWeight);
                _targetTension = Mathf.Lerp(baseFlowTension, 0.18f, mercyWeight);
            }
            else if (isClimax)
            {
                nextState = DirectorState.CLIMAX_PB;

                // Intensity peaks right near 95%-100% of PB or with a massive 6+ fruit basket stack
                float pbIntensity = isApproachingPB
                    ? Mathf.Clamp01(1f - Mathf.Abs(pbRatio - 0.96f) / 0.22f) * 0.5f + 0.5f
                    : 0f;
                float stackIntensity = isHighStack
                    ? Mathf.Clamp01((basketCount - cfg.highBasketStackThreshold + 1f) / 3f)
                    : 0f;
                float climaxWeight = Mathf.Clamp01(Mathf.Max(pbIntensity, stackIntensity));

                _targetSpawnRateMult = Mathf.Lerp(flowSpawn, Mathf.Max(flowSpawn, cfg.climaxSpawnRateMult), climaxWeight);
                _targetGravityMult = Mathf.Lerp(flowGrav, Mathf.Max(flowGrav, cfg.climaxGravityMult), climaxWeight);
                _targetBombMult = Mathf.Lerp(flowBomb, Mathf.Max(flowBomb, cfg.climaxBombMult), climaxWeight);
                _targetHeartMult = Mathf.Lerp(1.0f, cfg.climaxHeartMult, climaxWeight);
                _targetStarfruitMult = Mathf.Lerp(1.0f, 1.12f, climaxWeight);
                _targetEventLuckMult = Mathf.Lerp(1.0f, cfg.climaxEventLuckMult, climaxWeight);
                _targetRampRateMult = Mathf.Max(flowRamp, Mathf.Lerp(1.0f, 1.24f, climaxWeight));
                _targetTension = Mathf.Clamp01(Mathf.Lerp(0.74f, 0.98f, climaxWeight));
            }
            else
            {
                nextState = DirectorState.FLOW;

                _targetSpawnRateMult = flowSpawn;
                _targetGravityMult = flowGrav;
                _targetBombMult = flowBomb;
                _targetHeartMult = 1.0f;
                _targetStarfruitMult = 1.0f;
                _targetEventLuckMult = 1.0f;
                _targetRampRateMult = flowRamp;
                _targetTension = baseFlowTension;
            }

            // Keep post-revive Event luck active until the player's first post-revive cash-out
            if (_postReviveWaitingForSell && _postReviveSellGraceTimer > 0f)
            {
                _targetEventLuckMult = Mathf.Max(_targetEventLuckMult, cfg.postReviveEventLuckMult);
            }

            // Gentle low-HP Heart aid when down to 1 life (except during high-stakes PB climax where risk is the point)
            if (isPlaying && usesLives && lives == 1 && maxLives > 1 && nextState != DirectorState.CLIMAX_PB)
            {
                _targetHeartMult *= cfg.lastLifeHeartExtraMult;
            }

            SetDirectorState(nextState);
        }

        private void SetDirectorState(DirectorState next)
        {
            if (CurrentState == next) return;
            CurrentState = next;
            OnDirectorStateChanged?.Invoke(next);
        }

        /// <summary>
        /// Evaluates whether a Game Over interstitial ad should be shown right now,
        /// respecting rookie protection, cooldown timer, same-run rewarded revive, and rage-quit protection.
        /// </summary>
        public bool ShouldShowSmartInterstitial(out string reason)
        {
            DDAConfig cfg = Config;
            if (!cfg.enableSmartInterstitials)
            {
                reason = "Disabled";
                LastInterstitialDecision = reason;
                return false;
            }

            var profile = PlayerProfileManager.Instance;
            int totalRuns = profile != null ? profile.TotalRunsPlayed : 0;
            if (totalRuns <= cfg.minCompletedRunsBeforeInterstitial)
            {
                reason = $"Rookie({totalRuns}/{cfg.minCompletedRunsBeforeInterstitial})";
                LastInterstitialDecision = reason;
                return false;
            }

            bool usedReviveThisRun = GameManager.Instance != null && GameManager.Instance.HasUsedReviveThisRun;
            if (cfg.skipInterstitialAfterReviveInSameRun && usedReviveThisRun)
            {
                reason = "UsedRevive";
                LastInterstitialDecision = reason;
                return false;
            }

            float sinceLastAd = profile != null ? profile.TimeSinceLastAdSeconds : 9999f;
            if (sinceLastAd < cfg.interstitialCooldownSeconds)
            {
                reason = $"Cooldown({Mathf.RoundToInt(sinceLastAd)}s/{Mathf.RoundToInt(cfg.interstitialCooldownSeconds)}s)";
                LastInterstitialDecision = reason;
                return false;
            }

            int frustration = profile != null ? profile.ConsecutiveShortOrFailedRuns : 0;
            if (cfg.skipInterstitialOnHighFrustration && frustration >= cfg.frustrationTriggerCount)
            {
                reason = $"HighFrust({frustration})";
                LastInterstitialDecision = reason;
                return false;
            }

            reason = "SHOW";
            LastInterstitialDecision = reason;
            return true;
        }
    }
}
