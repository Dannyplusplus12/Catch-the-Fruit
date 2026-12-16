using UnityEngine;
using UnityEngine.InputSystem;

namespace CatchTheFruit
{
    public class UIManager : MonoBehaviour
    {
        [Header("Panels")]
        [SerializeField] private GameObject topBarPanel;
        [SerializeField] private GameObject mainMenuPanel;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject gameOverPanel;

        [Header("Top HUD Elements")]
        [SerializeField] private TMPro.TextMeshProUGUI scoreText;
        [SerializeField] private TMPro.TextMeshProUGUI highScoreText;
        [SerializeField] private GameObject heartsContainer;
        [SerializeField] private UnityEngine.UI.Image[] heartImages;
        [SerializeField] private Sprite heartFullSprite;
        [SerializeField] private Sprite heartEmptySprite;
        [SerializeField] private GameObject timerContainer;
        [SerializeField] private TMPro.TextMeshProUGUI timerText;
        [SerializeField] private GameObject comboBadgeRoot;
        [SerializeField] private UnityEngine.UI.Image comboBadgeImage;
        [SerializeField] private TMPro.TextMeshProUGUI comboText;
        [SerializeField] private UnityEngine.UI.Button pauseButton;

        [Header("Main Menu Mode Selector (2 Modes)")]
        [SerializeField] private RectTransform titleLogoRect;
        [SerializeField] private UnityEngine.UI.Button doubleTapSellModeButton;
        [SerializeField] private TMPro.TextMeshProUGUI doubleTapSellBestText;
        [SerializeField] private UnityEngine.UI.Button timed30sModeButton;
        [SerializeField] private TMPro.TextMeshProUGUI timed30sBestText;

        [Header("Pause Panel Elements")]
        [SerializeField] private TMPro.TextMeshProUGUI pauseModeTitleText;
        [SerializeField] private UnityEngine.UI.Button resumeButton;
        [SerializeField] private UnityEngine.UI.Button pauseRestartButton;
        [SerializeField] private UnityEngine.UI.Button pauseMenuButton;

        [Header("Game Over Elements")]
        [SerializeField] private TMPro.TextMeshProUGUI gameOverModeBadgeText;
        [SerializeField] private TMPro.TextMeshProUGUI finalScoreText;
        [SerializeField] private TMPro.TextMeshProUGUI gameOverBestScoreText;
        [SerializeField] private GameObject newBestBadge;
        [SerializeField] private UnityEngine.UI.Button playAgainButton;
        [SerializeField] private UnityEngine.UI.Button gameOverMenuButton;

        private Vector2 _titleBaseAnchoredPos;
        private float _displayedScore;
        private int _targetScore;
        private float _scorePunchTimer;
        private float _scorePunchPeak = 0.25f;
        private Color _scoreFlashColor = Color.white;
        private float _scoreFlashTimer;

        private float _comboPunchTimer;
        private int _lastLives = 3;
        private float _heartShakeTimer;
        private bool _timerUrgent;
        private bool _subscribed;

        private static readonly Color TimerNormalColor = Color.white;
        private static readonly Color TimerUrgentColor = new Color(1.00f, 0.24f, 0.22f, 1f);

        private void Awake()
        {
            if (titleLogoRect != null)
            {
                _titleBaseAnchoredPos = titleLogoRect.anchoredPosition;
            }

            WireButtons();
        }

        private void OnEnable()
        {
            TrySubscribe();
        }

        private void Start()
        {
            TrySubscribe();
            SyncInitialState();
        }

        private void OnDestroy()
        {
            var gm = GameManager.Instance;
            if (gm != null && _subscribed)
            {
                gm.OnScoreChanged -= HandleScoreChanged;
                gm.OnHighScoreChanged -= HandleHighScoreChanged;
                gm.OnLivesChanged -= HandleLivesChanged;
                gm.OnTimerChanged -= HandleTimerChanged;
                gm.OnBasketCountChanged -= HandleBasketCountChanged;
                gm.OnModeChanged -= HandleModeChanged;
                gm.OnGameStateChanged -= HandleGameStateChanged;
            }
        }

        private void WireButtons()
        {
            if (doubleTapSellModeButton != null)
                doubleTapSellModeButton.onClick.AddListener(() => GameManager.Instance?.StartGame(GameMode.DoubleTapSell));
            if (timed30sModeButton != null)
                timed30sModeButton.onClick.AddListener(() => GameManager.Instance?.StartGame(GameMode.Timed30s));

            if (pauseButton != null)
                pauseButton.onClick.AddListener(() => GameManager.Instance?.TogglePause());
            if (resumeButton != null)
                resumeButton.onClick.AddListener(() => GameManager.Instance?.SetPaused(false));
            if (pauseRestartButton != null)
                pauseRestartButton.onClick.AddListener(() => GameManager.Instance?.StartGame());
            if (pauseMenuButton != null)
                pauseMenuButton.onClick.AddListener(() => GameManager.Instance?.ReturnToMenu());
            if (playAgainButton != null)
                playAgainButton.onClick.AddListener(() => GameManager.Instance?.StartGame());
            if (gameOverMenuButton != null)
                gameOverMenuButton.onClick.AddListener(() => GameManager.Instance?.ReturnToMenu());
        }

        private void TrySubscribe()
        {
            if (_subscribed) return;
            var gm = GameManager.Instance;
            if (gm == null) return;

            gm.OnScoreChanged += HandleScoreChanged;
            gm.OnHighScoreChanged += HandleHighScoreChanged;
            gm.OnLivesChanged += HandleLivesChanged;
            gm.OnTimerChanged += HandleTimerChanged;
            gm.OnBasketCountChanged += HandleBasketCountChanged;
            gm.OnModeChanged += HandleModeChanged;
            gm.OnGameStateChanged += HandleGameStateChanged;
            _subscribed = true;
        }

        private void SyncInitialState()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            HandleModeChanged(gm.CurrentMode);
            _displayedScore = gm.Score;
            _targetScore = gm.Score;
            if (scoreText != null) scoreText.text = gm.Score.ToString();

            HandleHighScoreChanged(gm.HighScore);
            HandleLivesChanged(gm.Lives, gm.MaxLives);
            HandleTimerChanged(gm.TimeRemaining);
            HandleBasketCountChanged(gm.BasketFruitCount);
            HandleGameStateChanged(gm.CurrentState);
            RefreshMenuBestScores();
        }

        private void Update()
        {
            float t = Time.unscaledTime;
            float udt = Time.unscaledDeltaTime;

            // Main Menu idle title bobbing & quick keyboard shortcuts
            if (mainMenuPanel != null && mainMenuPanel.activeSelf)
            {
                if (titleLogoRect != null)
                {
                    float bobY = Mathf.Sin(t * 2.6f) * 12f;
                    float tilt = Mathf.Sin(t * 1.7f) * 2.2f;
                    titleLogoRect.anchoredPosition = _titleBaseAnchoredPos + new Vector2(0f, bobY);
                    titleLogoRect.localRotation = Quaternion.Euler(0f, 0f, tilt);
                }

                var kb = Keyboard.current;
                if (kb != null)
                {
                    if (kb.digit1Key.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)
                        GameManager.Instance?.StartGame(GameMode.DoubleTapSell);
                    else if (kb.digit2Key.wasPressedThisFrame)
                        GameManager.Instance?.StartGame(GameMode.Timed30s);
                }
            }

            // Smooth dopamine HUD score counter roll-up + tiered punch & color flash
            if (scoreText != null)
            {
                if (!Mathf.Approximately(_displayedScore, _targetScore))
                {
                    float rollSpeed = Mathf.Max(60f, Mathf.Abs(_targetScore - _displayedScore) * 7.5f);
                    _displayedScore = Mathf.MoveTowards(_displayedScore, _targetScore, rollSpeed * udt);
                    scoreText.text = Mathf.RoundToInt(_displayedScore).ToString();
                }

                if (_scorePunchTimer > 0f)
                {
                    _scorePunchTimer = Mathf.Max(0f, _scorePunchTimer - udt * 4.2f);
                    float s = 1f + Mathf.Sin(_scorePunchTimer * Mathf.PI) * _scorePunchPeak;
                    scoreText.rectTransform.localScale = Vector3.one * s;
                }
                else
                {
                    scoreText.rectTransform.localScale = Vector3.one;
                }

                if (_scoreFlashTimer > 0f)
                {
                    _scoreFlashTimer = Mathf.Max(0f, _scoreFlashTimer - udt * 2.4f);
                    scoreText.color = Color.Lerp(Color.white, _scoreFlashColor, _scoreFlashTimer);
                }
                else if (scoreText.color != Color.white)
                {
                    scoreText.color = Color.white;
                }
            }

            // Urgent timer pulse under 5.0s in Timed30s
            if (timerContainer != null && timerContainer.activeSelf && timerText != null)
            {
                if (_timerUrgent)
                {
                    float pulse = 1f + Mathf.Sin(t * 14f) * 0.12f;
                    timerText.rectTransform.localScale = Vector3.one * pulse;
                }
                else
                {
                    timerText.rectTransform.localScale = Vector3.one;
                }
            }

            // Status / Stack Heat badge pop & pulse
            if (comboBadgeRoot != null && comboBadgeRoot.activeSelf)
            {
                if (_comboPunchTimer > 0f)
                {
                    _comboPunchTimer = Mathf.Max(0f, _comboPunchTimer - udt * 4.5f);
                    float s = 1f + Mathf.Sin(_comboPunchTimer * Mathf.PI) * 0.24f;
                    comboBadgeRoot.transform.localScale = Vector3.one * s;
                }
                else
                {
                    var gm = GameManager.Instance;
                    float heat = (gm != null && gm.CurrentMode == GameMode.DoubleTapSell)
                        ? Mathf.Clamp01(gm.BasketFruitCount / 5f)
                        : 0.2f;
                    float pulse = 1f + Mathf.Sin(t * Mathf.Lerp(4.5f, 9.5f, heat)) * Mathf.Lerp(0.025f, 0.065f, heat);
                    comboBadgeRoot.transform.localScale = Vector3.one * pulse;
                }
            }

            // New Best badge pulse
            if (newBestBadge != null && newBestBadge.activeSelf)
            {
                float s = 1f + Mathf.Sin(t * 5.5f) * 0.08f;
                newBestBadge.transform.localScale = Vector3.one * s;
            }

            // Heart loss pop feedback
            if (_heartShakeTimer > 0f && heartImages != null)
            {
                _heartShakeTimer = Mathf.Max(0f, _heartShakeTimer - udt * 5f);
                float wobble = 1f + Mathf.Sin(_heartShakeTimer * Mathf.PI * 2f) * 0.14f;
                for (int i = 0; i < heartImages.Length; i++)
                {
                    if (heartImages[i] != null)
                        heartImages[i].rectTransform.localScale = Vector3.one * wobble;
                }
            }
        }

        private void RefreshMenuBestScores()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            if (doubleTapSellBestText != null)
                doubleTapSellBestText.text = $"BEST {gm.GetBestScore(GameMode.DoubleTapSell)}";
            if (timed30sBestText != null)
                timed30sBestText.text = $"BEST {gm.GetBestScore(GameMode.Timed30s)}";
        }

        private void HandleModeChanged(GameMode mode)
        {
            bool usesLives = GameModeInfo.UsesLives(mode);
            if (heartsContainer != null) heartsContainer.SetActive(usesLives);
            if (timerContainer != null) timerContainer.SetActive(mode == GameMode.Timed30s);
            if (pauseModeTitleText != null) pauseModeTitleText.text = GameModeInfo.GetDisplayName(mode);

            UpdateModeStatusBadge();
        }

        private void HandleScoreChanged(int newScore, int delta, int tierIndex)
        {
            _targetScore = newScore;

            if (newScore == 0)
            {
                _displayedScore = 0f;
                if (scoreText != null)
                {
                    scoreText.text = "0";
                    scoreText.color = Color.white;
                }
                return;
            }

            if (delta > 0)
            {
                DopamineTierStyle style = GameModeInfo.GetDopamineStyle(delta, 1f + tierIndex * 0.6f);
                _scorePunchPeak = Mathf.Max(0.18f, style.HudPunchScale - 1f);
                _scorePunchTimer = 1f;
                _scoreFlashColor = style.TierIndex >= 3 ? style.ShimmerColor : style.PrimaryColor;
                _scoreFlashTimer = 1f;
            }
        }

        private void HandleHighScoreChanged(int highScore)
        {
            if (highScoreText != null)
                highScoreText.text = $"BEST {highScore}";
            RefreshMenuBestScores();
        }

        private void HandleBasketCountChanged(int count)
        {
            _comboPunchTimer = 1f;
            UpdateModeStatusBadge();
        }

        private void HandleTimerChanged(float timeRemaining)
        {
            if (timerText == null) return;

            float clamped = Mathf.Max(0f, timeRemaining);
            int secs = Mathf.FloorToInt(clamped);
            int tenths = Mathf.Clamp(Mathf.FloorToInt((clamped - secs) * 10f), 0, 9);
            timerText.text = $"00:{secs:00}.{tenths}";

            _timerUrgent = clamped > 0f && clamped < 5.0f;
            timerText.color = _timerUrgent ? TimerUrgentColor : TimerNormalColor;
        }

        private void UpdateModeStatusBadge()
        {
            if (comboBadgeRoot == null || comboText == null) return;
            var gm = GameManager.Instance;
            if (gm == null) return;

            comboBadgeRoot.SetActive(true);

            if (gm.CurrentState == GameState.Tallying)
            {
                comboText.text = $"TALLYING ({gm.BasketFruitCount})";
                if (comboBadgeImage != null) comboBadgeImage.color = new Color(1.00f, 0.72f, 0.12f, 0.98f);
                return;
            }

            if (gm.CurrentMode == GameMode.Timed30s)
            {
                comboText.text = $"IN BASKET: {gm.BasketFruitCount}";
                if (comboBadgeImage != null) comboBadgeImage.color = new Color(0.96f, 0.52f, 0.12f, 0.96f);
            }
            else // DoubleTapSell
            {
                if (gm.BasketFruitCount > 0)
                {
                    float mult = BasketSellController.CalculateBatchMultiplier(gm.BasketFruitCount);
                    comboText.text = $"STACK {gm.BasketFruitCount}  •  {mult:0.0}x SELL!";
                }
                else
                {
                    comboText.text = "STACK & 2x TAP ANYWHERE!";
                }

                if (comboBadgeImage != null)
                    comboBadgeImage.color = GameModeInfo.GetStackHeatColor(gm.BasketFruitCount);
            }
        }

        private void HandleLivesChanged(int lives, int maxLives)
        {
            if (heartImages == null) return;

            if (lives < _lastLives)
            {
                _heartShakeTimer = 1f;
            }
            _lastLives = lives;

            for (int i = 0; i < heartImages.Length; i++)
            {
                if (heartImages[i] == null) continue;
                bool active = i < lives;
                if (heartFullSprite != null && heartEmptySprite != null)
                {
                    heartImages[i].sprite = active ? heartFullSprite : heartEmptySprite;
                    heartImages[i].color = Color.white;
                }
                else
                {
                    heartImages[i].color = active ? new Color(1f, 0.2f, 0.3f, 1f) : new Color(0.25f, 0.2f, 0.2f, 0.4f);
                }
            }
        }

        private void HandleGameStateChanged(GameState state)
        {
            if (mainMenuPanel != null) mainMenuPanel.SetActive(state == GameState.MainMenu);
            if (topBarPanel != null) topBarPanel.SetActive(state == GameState.Playing || state == GameState.Paused || state == GameState.Tallying);
            if (pausePanel != null) pausePanel.SetActive(state == GameState.Paused);
            if (gameOverPanel != null) gameOverPanel.SetActive(state == GameState.GameOver);

            if (pauseButton != null)
                pauseButton.interactable = (state == GameState.Playing || state == GameState.Paused);

            if (state == GameState.MainMenu)
            {
                RefreshMenuBestScores();
            }

            if (state == GameState.GameOver)
            {
                var gm = GameManager.Instance;
                if (gm != null)
                {
                    if (gameOverModeBadgeText != null)
                        gameOverModeBadgeText.text = GameModeInfo.GetDisplayName(gm.CurrentMode);
                    if (finalScoreText != null)
                        finalScoreText.text = gm.Score.ToString();
                    if (gameOverBestScoreText != null)
                        gameOverBestScoreText.text = $"BEST: {gm.HighScore}";
                    if (newBestBadge != null)
                        newBestBadge.SetActive(gm.IsNewBest && gm.Score > 0);
                }
            }

            UpdateModeStatusBadge();
        }
    }
}
