using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CatchTheFruit
{
    public enum GameState
    {
        MainMenu,
        Starting,
        Playing,
        Paused,
        Tallying,
        RevivePrompt,
        ReviveCountdown,
        GameOver
    }

    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Core Rules")]
        [SerializeField] private int maxLives = 3;

        [Header("Hardcore Mode")]
        [SerializeField] private int hardcoreMaxLives = 1;
        [SerializeField] private float hardcoreCoinMultiplier = 2.0f;

        [Header("Revive Rules")]
        [SerializeField] private int reviveLivesRestored = 2;
        [SerializeField] private float reviveInvulnerabilityDuration = 2.0f;
        [SerializeField] private float reviveCountdownStepSeconds = 0.65f;

        [Header("Timed 30s Mode")]
        [SerializeField] private float timedModeDuration = 30.0f;
        [SerializeField] private float tallyStaggerDelay = 0.08f;

        [Header("Scene References")]
        [SerializeField] private BasketController basketController;
        [SerializeField] private FruitSpawner fruitSpawner;
        [SerializeField] private ObjectPooler objectPooler;
        [SerializeField] private JuiceVFXManager vfxManager;
        [SerializeField] private CameraShake cameraShake;
        [SerializeField] private UIManager uiManager;

        [Header("Menu-to-Game Transition")]
        [SerializeField] private float startTransitionDuration = 0.56f;

        public GameState CurrentState { get; private set; } = GameState.MainMenu;
        public GameMode CurrentMode { get; private set; } = GameMode.DoubleTapSell;

        public int Score { get; private set; }
        public int HighScore => GetBestScore(CurrentMode);
        public int Lives { get; private set; }
        public int EffectiveMaxLives => CurrentMode == GameMode.Hardcore ? Mathf.Max(1, hardcoreMaxLives) : maxLives;
        public int MaxLives => EffectiveMaxLives;
        public float CurrentCoinMultiplier => CurrentMode == GameMode.Hardcore ? Mathf.Max(1f, hardcoreCoinMultiplier) : 1f;
        public bool IsNewBest { get; private set; }
        public float ElapsedPlayTime { get; private set; }
        public float TimeRemaining { get; private set; }
        public int BasketFruitCount { get; private set; }
        public bool HasUsedReviveThisRun { get; private set; }
        public bool IsReviveInvulnerable { get; private set; }
        public int LastRunCoinsEarned { get; private set; }

        // (newScore, deltaAdded, dopamineTierIndex)
        public event Action<int, int, int> OnScoreChanged;
        // (worldOrigin, deltaAdded, dopamineTierIndex) — drives flying coins to Score HUD
        public event Action<Vector3, int, int> OnScorePayoutEffect;
        // (worldOrigin, restoredHeartIndex) — drives Heart-fly-to-HUD healing animation
        public event Action<Vector3, int> OnHeartHealEffect;
        public event Action<int> OnHighScoreChanged;
        public event Action<int, int> OnLivesChanged;
        public event Action<float> OnTimerChanged;
        public event Action<int> OnBasketCountChanged;
        public event Action<GameMode> OnModeChanged;
        public event Action<GameState> OnGameStateChanged;
        public event Action<string> OnReviveCountdownTick;
        public event Action<int> OnRunCoinsAwarded;
        public event Action OnBombHit;

        // DDA & Telemetry Run Lifecycle Events
        public event Action<GameMode> OnRunStarted;
        public event Action<int, int, float> OnFruitBatchSold;
        public event Action<bool> OnLifeLost;
        public event Action OnReviveOffered;
        public event Action OnReviveAccepted;
        public event Action OnReviveDeclined;
        public event Action<int, float, bool> OnRunEnded;

        private Coroutine _tallyCoroutine;
        private Coroutine _reviveCoroutine;
        private Coroutine _invulnerabilityCoroutine;
        private Coroutine _startTransitionCoroutine;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (uiManager == null)
            {
                uiManager = FindFirstObjectByType<UIManager>();
            }

            if (DailyOrderManager.Instance == null && GetComponent<DailyOrderManager>() == null)
            {
                gameObject.AddComponent<DailyOrderManager>();
            }

            if (CravingModeController.Instance == null && GetComponent<CravingModeController>() == null)
            {
                gameObject.AddComponent<CravingModeController>();
            }

            Application.targetFrameRate = 60;
            CurrentMode = GameMode.DoubleTapSell;
            Lives = EffectiveMaxLives;
            TimeRemaining = timedModeDuration;
        }

        private void Start()
        {
            SetState(GameState.MainMenu);
            PositionBasketForMenuShowcase();
            OnModeChanged?.Invoke(CurrentMode);
            OnHighScoreChanged?.Invoke(HighScore);
            OnScoreChanged?.Invoke(Score, 0, 0);
            OnLivesChanged?.Invoke(Lives, EffectiveMaxLives);
            OnTimerChanged?.Invoke(TimeRemaining);
            OnBasketCountChanged?.Invoke(BasketFruitCount);
        }

        private void Update()
        {
            if (CurrentState == GameState.Playing)
            {
                ElapsedPlayTime += Time.deltaTime;

                if (CurrentMode == GameMode.Timed30s)
                {
                    TimeRemaining = Mathf.Max(0f, TimeRemaining - Time.deltaTime);
                    OnTimerChanged?.Invoke(TimeRemaining);

                    if (TimeRemaining <= 0f)
                    {
                        BeginTimed30sTally();
                    }
                }
            }

            // Desktop convenience: Escape/P pauses/resumes during play
            var kb = Keyboard.current;
            if (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame))
            {
                if (CurrentState == GameState.Playing || CurrentState == GameState.Paused)
                {
                    TogglePause();
                }
            }
        }

        public int GetBestScore(GameMode mode)
        {
            return PlayerPrefs.GetInt(GameModeInfo.GetBestScoreKey(mode), 0);
        }

        public void SelectMode(GameMode mode)
        {
            CurrentMode = mode;
            if (CurrentState == GameState.MainMenu)
            {
                Lives = EffectiveMaxLives;
                OnLivesChanged?.Invoke(Lives, EffectiveMaxLives);
            }
            OnModeChanged?.Invoke(CurrentMode);
            OnHighScoreChanged?.Invoke(HighScore);
        }

        public void StartGame(GameMode mode)
        {
            if (CurrentState == GameState.Starting) return;
            SelectMode(mode);
            StartGame();
        }

        public void StartGame()
        {
            if (CurrentState == GameState.Starting) return;

            if (CurrentState == GameState.MainMenu && basketController != null)
            {
                StopStartTransitionIfRunning();
                _startTransitionCoroutine = StartCoroutine(StartFromMenuTransitionRoutine());
                return;
            }

            StartGameImmediate(false);
        }

        private void StartGameImmediate(bool playHudEnterAnim)
        {
            StopStartTransitionIfRunning();
            StopTallyIfRunning();
            StopReviveCoroutines();

            Time.timeScale = 1f;
            Score = 0;
            Lives = EffectiveMaxLives;
            IsNewBest = false;
            ElapsedPlayTime = 0f;
            TimeRemaining = timedModeDuration;
            BasketFruitCount = 0;
            HasUsedReviveThisRun = false;
            IsReviveInvulnerable = false;
            LastRunCoinsEarned = 0;

            if (EventManager.Instance != null) EventManager.Instance.ResetEventsImmediate();
            if (objectPooler != null) objectPooler.ReturnAllActive();
            if (basketController != null) basketController.ResetBasket();
            if (fruitSpawner != null) fruitSpawner.ResetSpawner();

            OnModeChanged?.Invoke(CurrentMode);
            if (playHudEnterAnim && uiManager != null)
            {
                uiManager.BeginHudEnterTransition(0.28f);
            }
            SetState(GameState.Playing);
            OnRunStarted?.Invoke(CurrentMode);

            OnScoreChanged?.Invoke(0, 0, 0);
            OnHighScoreChanged?.Invoke(HighScore);
            OnLivesChanged?.Invoke(Lives, EffectiveMaxLives);
            OnTimerChanged?.Invoke(TimeRemaining);
            OnBasketCountChanged?.Invoke(0);

            if (!playHudEnterAnim && AudioManager.Instance != null) AudioManager.Instance.PlayButtonClick();
        }

        private IEnumerator StartFromMenuTransitionRoutine()
        {
            StopTallyIfRunning();
            StopReviveCoroutines();

            if (uiManager == null) uiManager = FindFirstObjectByType<UIManager>();
            if (AudioManager.Instance != null) AudioManager.Instance.PlayButtonClick();

            Time.timeScale = 1f;
            Score = 0;
            Lives = EffectiveMaxLives;
            IsNewBest = false;
            ElapsedPlayTime = 0f;
            TimeRemaining = timedModeDuration;
            BasketFruitCount = 0;
            HasUsedReviveThisRun = false;
            IsReviveInvulnerable = false;
            LastRunCoinsEarned = 0;

            if (EventManager.Instance != null) EventManager.Instance.ResetEventsImmediate();
            if (objectPooler != null) objectPooler.ReturnAllActive();
            if (fruitSpawner != null) fruitSpawner.ResetSpawner();

            SetState(GameState.Starting);

            // Capture 2D basket showcase transform before transitioning
            Vector2 startPos = basketController != null
                ? (Vector2)basketController.transform.position
                : new Vector2(1.30f, 0f);
            Vector2 targetPos = basketController != null
                ? basketController.GameplayStartPosition
                : new Vector2(0f, -3.3f);
            BasketJuice juice = basketController != null ? basketController.Juice : null;

            float startTiltZ = juice != null ? Mathf.DeltaAngle(0f, juice.CurrentVisualAngleZ) : 20f;
            float startScale = juice != null ? juice.MenuShowcaseScale : 0.94f;
            float startAlpha = juice != null ? juice.MenuShowcaseFrontAlpha : 1.0f;
            float targetAlpha = juice != null ? juice.BaseFrontAlpha : 0.70f;

            if (basketController != null)
            {
                // Stops cylindrical weave animation & restores default Basket.png sprite
                basketController.BeginStartTransition();
                basketController.SetTransitionPosition(startPos);
            }
            if (juice != null)
            {
                juice.SetTransitionVisualState(startTiltZ, startScale, startAlpha);
            }

            float duration = Mathf.Max(0.25f, startTransitionDuration);
            if (uiManager != null)
            {
                uiManager.BeginMenuExitTransition(duration);
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / duration);

                // Smooth ease-out with subtle elastic landing for position
                float posEase = EaseOutBackSoft(u);
                // Smooth cubic ease-out to straighten Z angle cleanly from ~20° to 0°
                float rotEase = 1f - Mathf.Pow(1f - u, 3f);
                // Smooth ease-in-out for scale and opacity
                float smoothEase = u * u * (3f - 2f * u);

                Vector2 curPos = Vector2.LerpUnclamped(startPos, targetPos, posEase);
                float arcX = Mathf.Sin(u * Mathf.PI) * 0.28f * (startPos.x >= 0f ? 1f : -1f);
                curPos.x += arcX * (1f - u * 0.45f);

                if (basketController != null)
                {
                    basketController.SetTransitionPosition(curPos);
                }
                if (juice != null)
                {
                    float curAngle = Mathf.Lerp(startTiltZ, 0f, rotEase);
                    float curScale = Mathf.Lerp(startScale, 1f, smoothEase);
                    float curAlpha = Mathf.Lerp(startAlpha, targetAlpha, smoothEase);
                    juice.SetTransitionVisualState(curAngle, curScale, curAlpha);
                }

                yield return null;
            }

            if (basketController != null)
            {
                basketController.CompleteStartTransition();
            }

            // Little sparkle pop when the basket lands and morphs into gameplay!
            if (vfxManager != null)
            {
                vfxManager.SpawnCoinSparkle(new Vector3(targetPos.x, targetPos.y + 0.25f, 0f), 14);
            }

            _startTransitionCoroutine = null;

            OnModeChanged?.Invoke(CurrentMode);
            if (uiManager != null)
            {
                uiManager.BeginHudEnterTransition(0.28f);
            }

            SetState(GameState.Playing);
            OnRunStarted?.Invoke(CurrentMode);

            OnScoreChanged?.Invoke(0, 0, 0);
            OnHighScoreChanged?.Invoke(HighScore);
            OnLivesChanged?.Invoke(Lives, EffectiveMaxLives);
            OnTimerChanged?.Invoke(TimeRemaining);
            OnBasketCountChanged?.Invoke(0);
        }

        private static float EaseOutBackSoft(float t)
        {
            const float c1 = 1.05f;
            const float c3 = c1 + 1f;
            float p = t - 1f;
            return 1f + c3 * p * p * p + c1 * p * p;
        }

        private void StopStartTransitionIfRunning()
        {
            if (_startTransitionCoroutine != null)
            {
                StopCoroutine(_startTransitionCoroutine);
                _startTransitionCoroutine = null;
            }
        }

        public void PositionBasketForMenuShowcase()
        {
            if (uiManager == null) uiManager = FindFirstObjectByType<UIManager>();

            Vector3 showcasePos = uiManager != null
                ? uiManager.GetMenuBasketWorldPosition()
                : new Vector3(1.30f, 0f, 0f);

            if (basketController != null)
            {
                basketController.EnterMenuShowcase(showcasePos);
            }
        }

        public void ReturnToMenu()
        {
            StopStartTransitionIfRunning();
            StopTallyIfRunning();
            StopReviveCoroutines();

            Time.timeScale = 1f;
            IsReviveInvulnerable = false;
            if (EventManager.Instance != null) EventManager.Instance.ResetEventsImmediate();
            if (objectPooler != null) objectPooler.ReturnAllActive();
            if (fruitSpawner != null) fruitSpawner.ResetSpawner();

            BasketFruitCount = 0;
            OnBasketCountChanged?.Invoke(0);
            SetState(GameState.MainMenu);
            PositionBasketForMenuShowcase();
            if (AudioManager.Instance != null) AudioManager.Instance.PlayButtonClick();
        }

        public void TogglePause()
        {
            if (CurrentState == GameState.Playing)
                SetPaused(true);
            else if (CurrentState == GameState.Paused)
                SetPaused(false);
        }

        public void SetPaused(bool paused)
        {
            if (CurrentState != GameState.Playing && CurrentState != GameState.Paused) return;

            Time.timeScale = paused ? 0f : 1f;
            SetState(paused ? GameState.Paused : GameState.Playing);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayButtonClick();
        }

        public void NotifyBasketCountChanged(int count)
        {
            BasketFruitCount = Mathf.Max(0, count);
            OnBasketCountChanged?.Invoke(BasketFruitCount);
        }

        // ------------------------------------------------------------------
        // Mode 1 (Default): DoubleTapSell
        // ------------------------------------------------------------------
        public void RegisterMarketBatchSold(int finalBatchScore, int countSold, float multiplier, int tierIndex)
        {
            Vector3 origin = basketController != null
                ? basketController.transform.position + Vector3.up * 0.45f
                : Vector3.zero;
            RegisterMarketBatchSold(finalBatchScore, countSold, multiplier, tierIndex, origin);
        }

        public void RegisterMarketBatchSold(int finalBatchScore, int countSold, float multiplier, int tierIndex, Vector3 worldOrigin)
        {
            if (CurrentState != GameState.Playing || finalBatchScore <= 0) return;

            AddScore(finalBatchScore, tierIndex);
            OnScorePayoutEffect?.Invoke(worldOrigin, finalBatchScore, tierIndex);
            NotifyBasketCountChanged(0);
            OnFruitBatchSold?.Invoke(finalBatchScore, countSold, multiplier);
        }

        /// <summary>
        /// Processes a Heart pickup sold via Double-Tap Sell.
        /// Returns true if it restored +1 Life; false if player was already at full HP (+150 FULL HP BONUS!).
        /// </summary>
        public bool RegisterHeartPickupSold(Vector3 heartWorldPos)
        {
            if (CurrentState != GameState.Playing) return false;

            int effMax = EffectiveMaxLives;
            if (GameModeInfo.UsesLives(CurrentMode) && Lives < effMax)
            {
                Lives = Mathf.Min(effMax, Lives + 1);
                int restoredHeartIndex = Mathf.Clamp(Lives - 1, 0, effMax - 1);
                OnLivesChanged?.Invoke(Lives, effMax);
                OnHeartHealEffect?.Invoke(heartWorldPos, restoredHeartIndex);

                if (vfxManager != null)
                {
                    vfxManager.SpawnHealBurst(heartWorldPos, 24);
                }

                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlayHealChime();
                }

                return true;
            }
            else
            {
                const int fullHpBonus = 150;
                AddScore(fullHpBonus, 2);
                OnScorePayoutEffect?.Invoke(heartWorldPos, fullHpBonus, 2);

                if (vfxManager != null)
                {
                    vfxManager.SpawnHealBurst(heartWorldPos, 16);
                    vfxManager.SpawnCoinSparkle(heartWorldPos, 18);
                }

                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlayStarfruitFanfare();
                }

                return false;
            }
        }

        public void RegisterMarketFruitLost(FruitItem fruit, bool wasSpilled)
        {
            if (CurrentState != GameState.Playing) return;
            if (fruit != null && fruit.IsFeastFruit) return;
            if (EventManager.Instance != null && EventManager.Instance.IsFeastNoPenaltyActive) return;

            DeductLife(wasSpilled);

            if (vfxManager != null && fruit != null)
            {
                Vector3 popupPos = new Vector3(
                    Mathf.Clamp(fruit.transform.position.x, -2.0f, 2.0f),
                    -4.15f,
                    0f
                );
                string msg = wasSpilled ? "SPILLED!" : "MISSED!";
                Color col = wasSpilled ? new Color(1f, 0.42f, 0.20f, 1f) : new Color(1f, 0.26f, 0.30f, 1f);
                vfxManager.SpawnFloatingText(popupPos, msg, col, 1.0f);
            }

            if (AudioManager.Instance != null)
            {
                if (wasSpilled) AudioManager.Instance.PlaySpillWhoosh();
                AudioManager.Instance.PlayLifeLost();
            }

            if (cameraShake != null)
            {
                cameraShake.Shake(0.12f, 0.18f);
            }
        }

        // ------------------------------------------------------------------
        // Bomb Handling (Fair Chaos Only — ZERO Direct HP Loss)
        // ------------------------------------------------------------------
        public void RegisterBombCaught(Vector3 bombPos)
        {
            RegisterBombCaught(bombPos, false);
        }

        public void RegisterBombCaught(Vector3 bombPos, bool isWrongCravingFruit)
        {
            if (CurrentState != GameState.Playing) return;

            if (vfxManager != null)
            {
                vfxManager.SpawnBombExplosion(bombPos);
                vfxManager.TriggerBombShockwave(bombPos);
                string callout = isWrongCravingFruit ? "WRONG!\nBOOM!" : "BOOM!";
                vfxManager.SpawnFloatingText(bombPos + Vector3.up * 0.45f, callout, new Color(1f, 0.42f, 0.10f, 1f), 1.48f, true, new Color(1f, 0.90f, 0.22f, 1f));
                vfxManager.TriggerFieryFlash();
            }

            if (cameraShake != null)
            {
                cameraShake.Shake(0.36f, 0.44f);
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayBombBoom();
            }

            OnBombHit?.Invoke();
        }

        // ------------------------------------------------------------------
        // Mode 2: Timed30s ("30s Harvest") End-of-Round Basket Tally
        // ------------------------------------------------------------------
        public void BeginTimed30sTally()
        {
            if (CurrentState != GameState.Playing) return;

            TimeRemaining = 0f;
            OnTimerChanged?.Invoke(0f);

            SetState(GameState.Tallying);

            StopTallyIfRunning();
            _tallyCoroutine = StartCoroutine(RunTimed30sTallyRoutine());
        }

        private IEnumerator RunTimed30sTallyRoutine()
        {
            List<FruitItem> remainingFruits = basketController != null && basketController.ScoringZone != null
                ? basketController.ScoringZone.GetAllFruitsInside(null)
                : new List<FruitItem>();

            remainingFruits.Sort((a, b) => b.transform.position.y.CompareTo(a.transform.position.y));

            for (int i = 0; i < remainingFruits.Count; i++)
            {
                if (remainingFruits[i] != null)
                    remainingFruits[i].FreezeForTally();
            }

            if (vfxManager != null)
            {
                Vector3 bannerPos = basketController != null
                    ? basketController.transform.position + Vector3.up * 1.45f
                    : new Vector3(0f, -2.0f, 0f);
                vfxManager.SpawnFloatingText(bannerPos, "TIME'S UP!", new Color(1f, 0.90f, 0.22f, 1f), 1.4f, true, Color.white);
            }

            yield return new WaitForSeconds(0.45f);

            var basketJuice = basketController != null ? basketController.GetComponent<BasketJuice>() : null;

            for (int i = 0; i < remainingFruits.Count; i++)
            {
                FruitItem f = remainingFruits[i];
                if (f == null || !f.gameObject.activeInHierarchy || f.HasBeenHandled) continue;

                int pts = f.IsHeartPickup ? 150 : (f.IsGoldenStarfruit ? f.BasePoints * 2 : f.BasePoints);
                DopamineTierStyle style = GameModeInfo.GetDopamineStyle(pts, f.IsGoldenStarfruit ? 2.0f : 1.0f);
                AddScore(pts, style.TierIndex);

                Vector3 pos = f.transform.position;
                if (vfxManager != null)
                {
                    if (f.IsHeartPickup)
                        vfxManager.SpawnHealBurst(pos, 18);
                    else
                        vfxManager.SpawnJuiceSplash(pos, f.JuiceColor, 10);
                    if (f.IsGoldenStarfruit || f.IsHeartPickup) vfxManager.SpawnCoinSparkle(pos, 12);
                    string label = f.IsHeartPickup ? "+150\nFULL HP!" : $"+{pts}";
                    vfxManager.SpawnFloatingText(pos + Vector3.up * 0.25f, label, style.PrimaryColor, style.PopupScale, style.UseShimmer, style.ShimmerColor);
                }

                if (basketJuice != null)
                {
                    basketJuice.TriggerCatchImpulse(f.Mass * 0.8f);
                }

                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlayTallyTick(i);
                }

                if (cameraShake != null)
                {
                    cameraShake.Shake(0.05f, 0.08f);
                }

                f.RecycleSilent();
                NotifyBasketCountChanged(Mathf.Max(0, remainingFruits.Count - (i + 1)));

                yield return new WaitForSeconds(tallyStaggerDelay);
            }

            if (basketController != null && basketController.ScoringZone != null)
            {
                basketController.ScoringZone.ClearTrackedFruits();
            }

            if (remainingFruits.Count > 0 && AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayStarfruitFanfare();
            }

            yield return new WaitForSeconds(0.55f);

            _tallyCoroutine = null;
            TriggerGameOver();
        }

        private void StopTallyIfRunning()
        {
            if (_tallyCoroutine != null)
            {
                StopCoroutine(_tallyCoroutine);
                _tallyCoroutine = null;
            }
        }

        // ------------------------------------------------------------------
        // Shared Helpers
        // ------------------------------------------------------------------
        private void AddScore(int delta, int tierIndex)
        {
            Score += delta;
            OnScoreChanged?.Invoke(Score, delta, tierIndex);

            string bestKey = GameModeInfo.GetBestScoreKey(CurrentMode);
            int currentBest = PlayerPrefs.GetInt(bestKey, 0);
            if (Score > currentBest)
            {
                IsNewBest = true;
                PlayerPrefs.SetInt(bestKey, Score);
                PlayerPrefs.Save();
                OnHighScoreChanged?.Invoke(Score);
            }
        }

        private void DeductLife(bool wasSpilled = false)
        {
            if (IsReviveInvulnerable) return;

            Lives = Mathf.Max(0, Lives - 1);
            OnLivesChanged?.Invoke(Lives, EffectiveMaxLives);
            OnLifeLost?.Invoke(wasSpilled);

            if (Lives <= 0)
            {
                bool canOfferRevive = !HasUsedReviveThisRun
                    && GameModeInfo.UsesLives(CurrentMode)
                    && AdManager.Instance != null
                    && AdManager.Instance.IsRewardedAdReady();

                if (canOfferRevive)
                {
                    Time.timeScale = 0f;
                    SetState(GameState.RevivePrompt);
                    OnReviveOffered?.Invoke();
                }
                else
                {
                    TriggerGameOver();
                }
            }
        }

        public void AcceptReviveAd()
        {
            if (CurrentState != GameState.RevivePrompt) return;

            if (AdManager.Instance == null || !AdManager.Instance.IsRewardedAdReady())
            {
                DeclineRevive();
                return;
            }

            bool rewardEarned = false;
            AdManager.Instance.ShowRewardedAd(
                onRewardEarned: () =>
                {
                    rewardEarned = true;
                    ExecuteReviveReward();
                },
                onAdClosed: () =>
                {
                    if (!rewardEarned && CurrentState == GameState.RevivePrompt)
                    {
                        DeclineRevive();
                    }
                }
            );
        }

        public void DeclineRevive()
        {
            if (CurrentState != GameState.RevivePrompt) return;
            OnReviveDeclined?.Invoke();
            TriggerGameOver();
        }

        private void ExecuteReviveReward()
        {
            HasUsedReviveThisRun = true;
            int effMax = EffectiveMaxLives;
            Lives = Mathf.Clamp(reviveLivesRestored, 1, effMax);
            OnLivesChanged?.Invoke(Lives, effMax);
            OnReviveAccepted?.Invoke();

            if (EventManager.Instance != null)
            {
                EventManager.Instance.ResetEventsImmediate();
            }

            ClearActiveBombsWithSafePop();

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayReviveSuccess();
            }

            StopReviveCoroutines();
            _reviveCoroutine = StartCoroutine(ReviveCountdownRoutine());
        }

        private void ClearActiveBombsWithSafePop()
        {
            bool isCraving = CurrentMode == GameMode.Craving && CravingModeController.Instance != null;
            var snapshot = new List<FruitItem>(FruitItem.ActiveFruits);
            for (int i = 0; i < snapshot.Count; i++)
            {
                FruitItem item = snapshot[i];
                if (item == null || item.HasBeenHandled) continue;

                bool isCravingWrong = isCraving && CravingModeController.Instance.ShouldExplodeOnBasketEnter(item);
                if (!item.IsHazard && !isCravingWrong) continue;

                Vector3 pos = item.transform.position;
                if (vfxManager != null)
                {
                    vfxManager.SpawnJuiceSplash(pos, new Color(0.24f, 0.94f, 1.00f, 1f), 16);
                    vfxManager.SpawnCoinSparkle(pos, 10);
                    vfxManager.SpawnFloatingText(pos, "SAFE!", new Color(0.32f, 0.96f, 1.00f, 1f), 1.05f);
                }
                item.RecycleSilent();
            }
        }

        private IEnumerator ReviveCountdownRoutine()
        {
            Time.timeScale = 0f;
            SetState(GameState.ReviveCountdown);

            string[] steps = { "3", "2", "1", "GO!" };
            for (int i = 0; i < steps.Length; i++)
            {
                bool isGo = (i == steps.Length - 1);
                OnReviveCountdownTick?.Invoke(steps[i]);
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlayCountdownBeep(isGo);
                }
                yield return new WaitForSecondsRealtime(isGo ? 0.42f : reviveCountdownStepSeconds);
            }

            OnReviveCountdownTick?.Invoke(string.Empty);
            Time.timeScale = 1f;
            SetState(GameState.Playing);

            _reviveCoroutine = null;
            _invulnerabilityCoroutine = StartCoroutine(ReviveInvulnerabilityRoutine());
        }

        private IEnumerator ReviveInvulnerabilityRoutine()
        {
            IsReviveInvulnerable = true;
            var basketJuice = basketController != null ? basketController.GetComponent<BasketJuice>() : null;
            if (basketJuice != null) basketJuice.SetInvulnerabilityBlink(true);

            float elapsed = 0f;
            while (elapsed < reviveInvulnerabilityDuration)
            {
                if (CurrentState == GameState.Playing)
                {
                    elapsed += Time.deltaTime;
                }
                yield return null;
            }

            IsReviveInvulnerable = false;
            if (basketJuice != null) basketJuice.SetInvulnerabilityBlink(false);
            _invulnerabilityCoroutine = null;
        }

        private void StopReviveCoroutines()
        {
            if (_reviveCoroutine != null)
            {
                StopCoroutine(_reviveCoroutine);
                _reviveCoroutine = null;
            }
            if (_invulnerabilityCoroutine != null)
            {
                StopCoroutine(_invulnerabilityCoroutine);
                _invulnerabilityCoroutine = null;
            }
            IsReviveInvulnerable = false;
            if (basketController != null)
            {
                var bj = basketController.GetComponent<BasketJuice>();
                if (bj != null) bj.SetInvulnerabilityBlink(false);
            }
        }

        private void TriggerGameOver()
        {
            StopReviveCoroutines();
            Time.timeScale = 1f;

            if (EventManager.Instance != null)
            {
                EventManager.Instance.ResetEventsImmediate();
            }

            LastRunCoinsEarned = EconomyManager.Instance != null
                ? EconomyManager.Instance.AwardRunCoins(Score, CurrentCoinMultiplier)
                : 0;
            OnRunCoinsAwarded?.Invoke(LastRunCoinsEarned);

            // Commit run telemetry BEFORE evaluating Game Over smart interstitial pacing
            OnRunEnded?.Invoke(Score, ElapsedPlayTime, HasUsedReviveThisRun);

            SetState(GameState.GameOver);

            if (AdManager.Instance != null)
            {
                AdManager.Instance.TryShowSmartInterstitial();
            }
        }

        private void SetState(GameState newState)
        {
            CurrentState = newState;
            OnGameStateChanged?.Invoke(newState);
        }
    }
}
