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
        Playing,
        Paused,
        Tallying,
        GameOver
    }

    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Core Rules")]
        [SerializeField] private int maxLives = 3;

        [Header("Timed 30s Mode")]
        [SerializeField] private float timedModeDuration = 30.0f;
        [SerializeField] private float tallyStaggerDelay = 0.08f;

        [Header("Scene References")]
        [SerializeField] private BasketController basketController;
        [SerializeField] private FruitSpawner fruitSpawner;
        [SerializeField] private ObjectPooler objectPooler;
        [SerializeField] private JuiceVFXManager vfxManager;
        [SerializeField] private CameraShake cameraShake;

        public GameState CurrentState { get; private set; } = GameState.MainMenu;
        public GameMode CurrentMode { get; private set; } = GameMode.DoubleTapSell;

        public int Score { get; private set; }
        public int HighScore => GetBestScore(CurrentMode);
        public int Lives { get; private set; }
        public int MaxLives => maxLives;
        public bool IsNewBest { get; private set; }
        public float ElapsedPlayTime { get; private set; }
        public float TimeRemaining { get; private set; }
        public int BasketFruitCount { get; private set; }

        // (newScore, deltaAdded, dopamineTierIndex)
        public event Action<int, int, int> OnScoreChanged;
        public event Action<int> OnHighScoreChanged;
        public event Action<int, int> OnLivesChanged;
        public event Action<float> OnTimerChanged;
        public event Action<int> OnBasketCountChanged;
        public event Action<GameMode> OnModeChanged;
        public event Action<GameState> OnGameStateChanged;
        public event Action OnBombHit;

        private Coroutine _tallyCoroutine;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            Application.targetFrameRate = 60;
            Lives = maxLives;
            TimeRemaining = timedModeDuration;
            CurrentMode = GameMode.DoubleTapSell;
        }

        private void Start()
        {
            SetState(GameState.MainMenu);
            OnModeChanged?.Invoke(CurrentMode);
            OnHighScoreChanged?.Invoke(HighScore);
            OnScoreChanged?.Invoke(Score, 0, 0);
            OnLivesChanged?.Invoke(Lives, maxLives);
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
            OnModeChanged?.Invoke(CurrentMode);
            OnHighScoreChanged?.Invoke(HighScore);
        }

        public void StartGame(GameMode mode)
        {
            SelectMode(mode);
            StartGame();
        }

        public void StartGame()
        {
            StopTallyIfRunning();

            Time.timeScale = 1f;
            Score = 0;
            Lives = maxLives;
            IsNewBest = false;
            ElapsedPlayTime = 0f;
            TimeRemaining = timedModeDuration;
            BasketFruitCount = 0;

            if (objectPooler != null) objectPooler.ReturnAllActive();
            if (basketController != null) basketController.ResetBasket();
            if (fruitSpawner != null) fruitSpawner.ResetSpawner();

            OnModeChanged?.Invoke(CurrentMode);
            SetState(GameState.Playing);

            OnScoreChanged?.Invoke(0, 0, 0);
            OnHighScoreChanged?.Invoke(HighScore);
            OnLivesChanged?.Invoke(Lives, maxLives);
            OnTimerChanged?.Invoke(TimeRemaining);
            OnBasketCountChanged?.Invoke(0);

            if (AudioManager.Instance != null) AudioManager.Instance.PlayButtonClick();
        }

        public void ReturnToMenu()
        {
            StopTallyIfRunning();

            Time.timeScale = 1f;
            if (objectPooler != null) objectPooler.ReturnAllActive();
            if (basketController != null) basketController.ResetBasket();
            if (fruitSpawner != null) fruitSpawner.ResetSpawner();

            BasketFruitCount = 0;
            OnBasketCountChanged?.Invoke(0);
            SetState(GameState.MainMenu);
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
            if (CurrentState != GameState.Playing || finalBatchScore <= 0) return;

            AddScore(finalBatchScore, tierIndex);
            NotifyBasketCountChanged(0);
        }

        public void RegisterMarketFruitLost(FruitItem fruit, bool wasSpilled)
        {
            if (CurrentState != GameState.Playing) return;

            DeductLife();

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
        // Bomb Handling (Mode-Aware)
        // ------------------------------------------------------------------
        public void RegisterBombCaught(Vector3 bombPos)
        {
            if (CurrentState != GameState.Playing) return;

            if (GameModeInfo.UsesLives(CurrentMode))
            {
                DeductLife();
            }

            if (vfxManager != null)
            {
                vfxManager.SpawnBombExplosion(bombPos);
                vfxManager.SpawnFloatingText(bombPos + Vector3.up * 0.4f, "BOOM!", new Color(1f, 0.22f, 0.12f, 1f), 1.4f);
                vfxManager.TriggerRedFlash();
            }

            if (cameraShake != null)
            {
                cameraShake.Shake(0.32f, 0.40f);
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

                int pts = f.IsGoldenStarfruit ? f.BasePoints * 2 : f.BasePoints;
                DopamineTierStyle style = GameModeInfo.GetDopamineStyle(pts, f.IsGoldenStarfruit ? 2.0f : 1.0f);
                AddScore(pts, style.TierIndex);

                Vector3 pos = f.transform.position;
                if (vfxManager != null)
                {
                    vfxManager.SpawnJuiceSplash(pos, f.JuiceColor, 10);
                    if (f.IsGoldenStarfruit) vfxManager.SpawnCoinSparkle(pos, 12);
                    vfxManager.SpawnFloatingText(pos + Vector3.up * 0.25f, $"+{pts}", style.PrimaryColor, style.PopupScale, style.UseShimmer, style.ShimmerColor);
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

        private void DeductLife()
        {
            Lives = Mathf.Max(0, Lives - 1);
            OnLivesChanged?.Invoke(Lives, maxLives);

            if (Lives <= 0)
            {
                TriggerGameOver();
            }
        }

        private void TriggerGameOver()
        {
            Time.timeScale = 1f;
            SetState(GameState.GameOver);
        }

        private void SetState(GameState newState)
        {
            CurrentState = newState;
            OnGameStateChanged?.Invoke(newState);
        }
    }
}
