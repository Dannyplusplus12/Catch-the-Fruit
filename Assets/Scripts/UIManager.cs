using System.Collections;
using System.Collections.Generic;
using TMPro;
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
        [SerializeField] private RectTransform scoreCardRect;
        [SerializeField] private UnityEngine.UI.Image scoreStarburstImage;
        [SerializeField] private TMPro.TextMeshProUGUI scoreText;
        [SerializeField] private TMPro.TextMeshProUGUI highScoreText;
        [SerializeField] private GameObject heartsContainer;
        [SerializeField] private UnityEngine.UI.Image[] heartImages;
        [SerializeField] private Sprite heartFullSprite;
        [SerializeField] private Sprite heartEmptySprite;
        [SerializeField] private Sprite heartPickupSprite;
        [SerializeField] private GameObject timerContainer;
        [SerializeField] private TMPro.TextMeshProUGUI timerText;
        [SerializeField] private GameObject comboBadgeRoot;
        [SerializeField] private UnityEngine.UI.Image comboBadgeImage;
        [SerializeField] private TMPro.TextMeshProUGUI comboText;
        [SerializeField] private UnityEngine.UI.Button pauseButton;
        [SerializeField] private UnityEngine.UI.Button muteButton;
        [SerializeField] private UnityEngine.UI.Image muteIconImage;
        [SerializeField] private Sprite soundOnSprite;
        [SerializeField] private Sprite soundOffSprite;

        [Header("Dopamine Score & HUD Particle FX")]
        [SerializeField] private RectTransform hudFxLayer;
        [SerializeField] private Sprite coinParticleSprite;
        [SerializeField] private float scoreRollDuration = 0.35f;

        [Header("Main Menu Mode Selector & Showcase")]
        [SerializeField] private CanvasGroup mainMenuCanvasGroup;
        [SerializeField] private RectTransform menuSunburstRect;
        [SerializeField] private RectTransform titleLogoRect;
        [SerializeField] private RectTransform basketMenuAnchorRect;
        [SerializeField] private UnityEngine.UI.Button doubleTapSellModeButton;
        [SerializeField] private TMPro.TextMeshProUGUI doubleTapSellBestText;
        [SerializeField] private UnityEngine.UI.Button timed30sModeButton;
        [SerializeField] private TMPro.TextMeshProUGUI timed30sBestText;
        [SerializeField] private RectTransform menuHintRect;
        [SerializeField] private CanvasGroup topBarCanvasGroup;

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
        [SerializeField] private GameObject gameOverCoinsRow;
        [SerializeField] private TMPro.TextMeshProUGUI gameOverCoinsEarnedText;
        [SerializeField] private UnityEngine.UI.Button playAgainButton;
        [SerializeField] private UnityEngine.UI.Button gameOverShopButton;
        [SerializeField] private UnityEngine.UI.Button gameOverMenuButton;

        [Header("Meta Shop & Revive Elements")]
        [SerializeField] private ShopUI shopUI;
        [SerializeField] private UnityEngine.UI.Button mainMenuShopButton;
        [SerializeField] private UnityEngine.UI.Button quickThemeCycleButton;
        [SerializeField] private TMPro.TextMeshProUGUI quickThemeLabel;
        [SerializeField] private GameObject revivePromptPanel;
        [SerializeField] private UnityEngine.UI.Image reviveRadialRingImage;
        [SerializeField] private TMPro.TextMeshProUGUI reviveTimerText;
        [SerializeField] private UnityEngine.UI.Button reviveWatchAdButton;
        [SerializeField] private UnityEngine.UI.Button reviveSkipButton;
        [SerializeField] private float revivePromptDuration = 5.0f;
        [SerializeField] private GameObject reviveCountdownPanel;
        [SerializeField] private TMPro.TextMeshProUGUI reviveCountdownText;

        private Canvas _rootCanvas;
        private Vector2 _titleBaseAnchoredPos;
        private Vector2 _playBtnBasePos;
        private Vector2 _timedBtnBasePos;
        private Vector2 _shopBtnBasePos;
        private Vector2 _hintBasePos;
        private Vector2 _topBarBasePos;
        private float _playBtnBaseTilt = -6f;
        private float _timedBtnBaseTilt = -3f;
        private float _shopBtnBaseTilt = 3f;
        private RectTransform _playBtnRect;
        private RectTransform _timedBtnRect;
        private RectTransform _shopBtnRect;
        private RectTransform _topBarRect;
        private CanvasGroup _titleCG;
        private CanvasGroup _sunburstCG;
        private CanvasGroup _playBtnCG;
        private CanvasGroup _timedBtnCG;
        private CanvasGroup _shopBtnCG;
        private CanvasGroup _hintCG;
        private bool _isMenuExiting;
        private Coroutine _menuExitCoroutine;
        private Coroutine _hudEnterCoroutine;
        private Vector2Int _lastMenuScreenSize;

        private float _revivePromptRemaining;
        private bool _revivePromptActive;
        private Coroutine _coinsTallyCoroutine;
        private Coroutine _countdownPopCoroutine;

        // Rolling counter over 0.35s using Mathf.Lerp
        private float _displayedScore;
        private float _rollStartScore;
        private int _targetScore;
        private float _scoreRollElapsed;
        private bool _isRollingScore;

        // Dopamine score punch, ±8° tilt, vertex gradient flash, radial starburst
        private float _scorePunchTimer;
        private float _scorePunchPeak = 0.45f;
        private float _scoreTiltSign = 1f;
        private float _scoreFlashTimer;
        private int _scoreFlashTier;
        private float _starburstTimer;
        private float _starburstPeakScale = 1.35f;
        private Color _starburstColor = new Color(1.00f, 0.88f, 0.22f, 1f);

        private float _comboPunchTimer;
        private int _lastLives = 3;
        private float _heartShakeTimer;
        private int _healedHeartPulseIndex = -1;
        private float _healedHeartPulseTimer;
        private bool _timerUrgent;
        private bool _subscribed;
        private bool _audioSubscribed;

        // Lightweight pooled UI particle images for flying coins/stars & hearts
        private readonly Queue<UnityEngine.UI.Image> _fxImagePool = new Queue<UnityEngine.UI.Image>();

        private static readonly Color TimerNormalColor = Color.white;
        private static readonly Color TimerUrgentColor = new Color(1.00f, 0.24f, 0.22f, 1f);

        // Default chunky golden-cream score vertex gradient
        private static readonly VertexGradient ScoreDefaultGradient = new VertexGradient(
            new Color(1.00f, 1.00f, 0.94f, 1f),
            new Color(1.00f, 1.00f, 0.94f, 1f),
            new Color(1.00f, 0.86f, 0.30f, 1f),
            new Color(1.00f, 0.86f, 0.30f, 1f)
        );

        private static readonly VertexGradient ScoreGoldFlashGradient = new VertexGradient(
            Color.white,
            Color.white,
            new Color(1.00f, 0.82f, 0.10f, 1f),
            new Color(1.00f, 0.72f, 0.08f, 1f)
        );

        private static readonly VertexGradient ScoreJackpotMagentaGradient = new VertexGradient(
            Color.white,
            new Color(1.00f, 0.94f, 0.30f, 1f),
            new Color(1.00f, 0.24f, 0.78f, 1f),
            new Color(0.22f, 0.96f, 1.00f, 1f)
        );

        private static readonly VertexGradient ScoreJackpotCyanGradient = new VertexGradient(
            new Color(0.32f, 1.00f, 1.00f, 1f),
            Color.white,
            new Color(1.00f, 0.88f, 0.16f, 1f),
            new Color(1.00f, 0.26f, 0.74f, 1f)
        );

        private void Awake()
        {
            _rootCanvas = GetComponent<Canvas>();
            CacheMenuAndHudTransforms();

            if (scoreText != null)
            {
                scoreText.color = Color.white;
                scoreText.enableVertexGradient = true;
                scoreText.colorGradient = ScoreDefaultGradient;
            }

            if (scoreStarburstImage != null)
            {
                Color c = scoreStarburstImage.color;
                c.a = 0f;
                scoreStarburstImage.color = c;
            }

            WireButtons();
        }

        private void CacheMenuAndHudTransforms()
        {
            if (mainMenuCanvasGroup == null && mainMenuPanel != null)
                mainMenuCanvasGroup = mainMenuPanel.GetComponent<CanvasGroup>();

            if (titleLogoRect != null)
            {
                _titleBaseAnchoredPos = titleLogoRect.anchoredPosition;
                _titleCG = GetOrAddCanvasGroup(titleLogoRect.gameObject);
            }

            if (menuSunburstRect != null)
            {
                _sunburstCG = GetOrAddCanvasGroup(menuSunburstRect.gameObject);
            }

            if (doubleTapSellModeButton != null)
            {
                _playBtnRect = doubleTapSellModeButton.GetComponent<RectTransform>();
                _playBtnBasePos = _playBtnRect.anchoredPosition;
                _playBtnBaseTilt = NormalizeAngle(_playBtnRect.localEulerAngles.z);
                _playBtnCG = GetOrAddCanvasGroup(_playBtnRect.gameObject);
            }

            if (timed30sModeButton != null)
            {
                _timedBtnRect = timed30sModeButton.GetComponent<RectTransform>();
                _timedBtnBasePos = _timedBtnRect.anchoredPosition;
                _timedBtnBaseTilt = NormalizeAngle(_timedBtnRect.localEulerAngles.z);
                _timedBtnCG = GetOrAddCanvasGroup(_timedBtnRect.gameObject);
            }

            if (mainMenuShopButton != null)
            {
                _shopBtnRect = mainMenuShopButton.GetComponent<RectTransform>();
                _shopBtnBasePos = _shopBtnRect.anchoredPosition;
                _shopBtnBaseTilt = NormalizeAngle(_shopBtnRect.localEulerAngles.z);
                _shopBtnCG = GetOrAddCanvasGroup(_shopBtnRect.gameObject);
            }

            if (menuHintRect != null)
            {
                _hintBasePos = menuHintRect.anchoredPosition;
                _hintCG = GetOrAddCanvasGroup(menuHintRect.gameObject);
            }

            if (topBarPanel != null)
            {
                _topBarRect = topBarPanel.GetComponent<RectTransform>();
                _topBarBasePos = _topBarRect.anchoredPosition;
                if (topBarCanvasGroup == null)
                    topBarCanvasGroup = GetOrAddCanvasGroup(topBarPanel);
            }
        }

        private static CanvasGroup GetOrAddCanvasGroup(GameObject go)
        {
            var cg = go.GetComponent<CanvasGroup>();
            if (cg == null) cg = go.AddComponent<CanvasGroup>();
            return cg;
        }

        private static float NormalizeAngle(float z)
        {
            return Mathf.DeltaAngle(0f, z);
        }

        private void OnEnable()
        {
            TrySubscribe();
            TrySubscribeAudio();
            ThemeManager.OnThemeChanged += HandleThemeChanged;
            RefreshThemeChipLabel();
        }

        private void OnDisable()
        {
            ThemeManager.OnThemeChanged -= HandleThemeChanged;
        }

        private void HandleThemeChanged(ThemeDefinition theme)
        {
            RefreshThemeChipLabel();
        }

        private void RefreshThemeChipLabel()
        {
            if (quickThemeLabel == null) return;
            var tm = ThemeManager.Instance;
            if (tm != null && tm.CurrentTheme != null)
            {
                quickThemeLabel.text = tm.CurrentTheme.shortTabLabel;
            }
        }

        private void Start()
        {
            TrySubscribe();
            TrySubscribeAudio();
            SyncInitialState();
        }

        private void OnDestroy()
        {
            var gm = GameManager.Instance;
            if (gm != null && _subscribed)
            {
                gm.OnScoreChanged -= HandleScoreChanged;
                gm.OnScorePayoutEffect -= HandleScorePayoutEffect;
                gm.OnHeartHealEffect -= HandleHeartHealEffect;
                gm.OnHighScoreChanged -= HandleHighScoreChanged;
                gm.OnLivesChanged -= HandleLivesChanged;
                gm.OnTimerChanged -= HandleTimerChanged;
                gm.OnBasketCountChanged -= HandleBasketCountChanged;
                gm.OnModeChanged -= HandleModeChanged;
                gm.OnGameStateChanged -= HandleGameStateChanged;
                gm.OnReviveCountdownTick -= HandleReviveCountdownTick;
            }

            if (AudioManager.Instance != null && _audioSubscribed)
            {
                AudioManager.Instance.OnMuteChanged -= HandleMuteChanged;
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
            if (muteButton != null)
                muteButton.onClick.AddListener(() => AudioManager.Instance?.ToggleMute());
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

            if (mainMenuShopButton != null)
                mainMenuShopButton.onClick.AddListener(() => shopUI?.OpenUpgradeShop());
            if (quickThemeCycleButton != null)
                quickThemeCycleButton.onClick.AddListener(() =>
                {
                    ThemeManager.Instance?.CycleTheme();
                    AudioManager.Instance?.PlayStickerTap();
                });
            if (gameOverShopButton != null)
                gameOverShopButton.onClick.AddListener(() => shopUI?.OpenUpgradeShop());
            if (reviveWatchAdButton != null)
                reviveWatchAdButton.onClick.AddListener(() => GameManager.Instance?.AcceptReviveAd());
            if (reviveSkipButton != null)
                reviveSkipButton.onClick.AddListener(() => GameManager.Instance?.DeclineRevive());
        }

        private void TrySubscribe()
        {
            if (_subscribed) return;
            var gm = GameManager.Instance;
            if (gm == null) return;

            gm.OnScoreChanged += HandleScoreChanged;
            gm.OnScorePayoutEffect += HandleScorePayoutEffect;
            gm.OnHeartHealEffect += HandleHeartHealEffect;
            gm.OnHighScoreChanged += HandleHighScoreChanged;
            gm.OnLivesChanged += HandleLivesChanged;
            gm.OnTimerChanged += HandleTimerChanged;
            gm.OnBasketCountChanged += HandleBasketCountChanged;
            gm.OnModeChanged += HandleModeChanged;
            gm.OnGameStateChanged += HandleGameStateChanged;
            gm.OnReviveCountdownTick += HandleReviveCountdownTick;
            _subscribed = true;
        }

        private void TrySubscribeAudio()
        {
            if (_audioSubscribed || AudioManager.Instance == null) return;
            AudioManager.Instance.OnMuteChanged += HandleMuteChanged;
            _audioSubscribed = true;
            HandleMuteChanged(AudioManager.Instance.IsMuted);
        }

        private void SyncInitialState()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            HandleModeChanged(gm.CurrentMode);
            _displayedScore = gm.Score;
            _rollStartScore = gm.Score;
            _targetScore = gm.Score;
            _isRollingScore = false;
            if (scoreText != null) scoreText.text = gm.Score.ToString();

            HandleHighScoreChanged(gm.HighScore);
            HandleLivesChanged(gm.Lives, gm.MaxLives);
            HandleTimerChanged(gm.TimeRemaining);
            HandleBasketCountChanged(gm.BasketFruitCount);
            HandleGameStateChanged(gm.CurrentState);
            RefreshMenuBestScores();

            if (AudioManager.Instance != null)
            {
                HandleMuteChanged(AudioManager.Instance.IsMuted);
            }

            if (gm.CurrentState == GameState.MainMenu)
            {
                Canvas.ForceUpdateCanvases();
                gm.PositionBasketForMenuShowcase();
                _lastMenuScreenSize = new Vector2Int(Screen.width, Screen.height);
            }
        }

        public Vector3 GetMenuBasketWorldPosition()
        {
            Camera cam = Camera.main;
            if (cam == null) return new Vector3(1.35f, 0f, 0f);

            if (basketMenuAnchorRect == null)
                return new Vector3(1.35f, 0f, 0f);

            Canvas.ForceUpdateCanvases();
            Camera uiCam = (_rootCanvas != null && _rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
                ? _rootCanvas.worldCamera
                : null;

            Vector2 screenPos = RectTransformUtility.WorldToScreenPoint(uiCam, basketMenuAnchorRect.position);
            Vector3 world = cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -cam.transform.position.z));
            world.z = 0f;
            return world;
        }

        public void ResetMenuVisualsImmediate()
        {
            if (_menuExitCoroutine != null)
            {
                StopCoroutine(_menuExitCoroutine);
                _menuExitCoroutine = null;
            }
            _isMenuExiting = false;

            if (mainMenuCanvasGroup != null)
            {
                mainMenuCanvasGroup.alpha = 1f;
                mainMenuCanvasGroup.interactable = true;
                mainMenuCanvasGroup.blocksRaycasts = true;
            }

            if (titleLogoRect != null)
            {
                titleLogoRect.anchoredPosition = _titleBaseAnchoredPos;
                titleLogoRect.localRotation = Quaternion.identity;
                titleLogoRect.localScale = Vector3.one;
            }
            if (_titleCG != null) _titleCG.alpha = 1f;
            if (menuSunburstRect != null) menuSunburstRect.localScale = Vector3.one;
            if (_sunburstCG != null) _sunburstCG.alpha = 1f;

            if (_playBtnRect != null)
            {
                _playBtnRect.anchoredPosition = _playBtnBasePos;
                _playBtnRect.localRotation = Quaternion.Euler(0f, 0f, _playBtnBaseTilt);
                _playBtnRect.localScale = Vector3.one;
            }
            if (_playBtnCG != null) _playBtnCG.alpha = 1f;

            if (_timedBtnRect != null)
            {
                _timedBtnRect.anchoredPosition = _timedBtnBasePos;
                _timedBtnRect.localRotation = Quaternion.Euler(0f, 0f, _timedBtnBaseTilt);
                _timedBtnRect.localScale = Vector3.one;
            }
            if (_timedBtnCG != null) _timedBtnCG.alpha = 1f;

            if (_shopBtnRect != null)
            {
                _shopBtnRect.anchoredPosition = _shopBtnBasePos;
                _shopBtnRect.localRotation = Quaternion.Euler(0f, 0f, _shopBtnBaseTilt);
                _shopBtnRect.localScale = Vector3.one;
            }
            if (_shopBtnCG != null) _shopBtnCG.alpha = 1f;

            if (menuHintRect != null)
            {
                menuHintRect.anchoredPosition = _hintBasePos;
                menuHintRect.localScale = Vector3.one;
            }
            if (_hintCG != null) _hintCG.alpha = 1f;
        }

        public void BeginMenuExitTransition(float duration)
        {
            if (_menuExitCoroutine != null) StopCoroutine(_menuExitCoroutine);
            _isMenuExiting = true;

            if (mainMenuCanvasGroup != null)
            {
                mainMenuCanvasGroup.interactable = false;
                mainMenuCanvasGroup.blocksRaycasts = false;
            }

            if (mainMenuPanel != null && mainMenuPanel.activeInHierarchy)
            {
                _menuExitCoroutine = StartCoroutine(MenuExitRoutine(Mathf.Max(0.20f, duration)));
            }
            else
            {
                _isMenuExiting = false;
                if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
            }
        }

        private IEnumerator MenuExitRoutine(float duration)
        {
            Vector2 titleStart = titleLogoRect != null ? titleLogoRect.anchoredPosition : _titleBaseAnchoredPos;
            float titleStartRot = titleLogoRect != null ? NormalizeAngle(titleLogoRect.localEulerAngles.z) : 0f;
            Vector2 playStart = _playBtnRect != null ? _playBtnRect.anchoredPosition : _playBtnBasePos;
            Vector3 playStartScale = _playBtnRect != null ? _playBtnRect.localScale : Vector3.one;
            Vector2 timedStart = _timedBtnRect != null ? _timedBtnRect.anchoredPosition : _timedBtnBasePos;
            Vector2 shopStart = _shopBtnRect != null ? _shopBtnRect.anchoredPosition : _shopBtnBasePos;
            Vector2 hintStart = menuHintRect != null ? menuHintRect.anchoredPosition : _hintBasePos;

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                float easeOut = 1f - Mathf.Pow(1f - u, 3f);
                float easeIn = u * u;
                float fade = 1f - Mathf.Clamp01(u * 1.18f);

                if (titleLogoRect != null)
                {
                    titleLogoRect.anchoredPosition = titleStart + new Vector2(0f, 360f * easeOut);
                    titleLogoRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(titleStartRot, -6f, easeOut));
                    titleLogoRect.localScale = Vector3.one * Mathf.Lerp(1f, 0.90f, easeOut);
                }
                if (_titleCG != null) _titleCG.alpha = fade;
                if (menuSunburstRect != null)
                {
                    menuSunburstRect.localScale = Vector3.one * Mathf.Lerp(1f, 1.35f, easeOut);
                }
                if (_sunburstCG != null) _sunburstCG.alpha = 1f - Mathf.Clamp01(u * 1.4f);

                if (_playBtnRect != null)
                {
                    _playBtnRect.anchoredPosition = playStart + new Vector2(-560f * easeOut, 40f * easeOut);
                    _playBtnRect.localRotation = Quaternion.Euler(0f, 0f, -12f * easeOut);
                    _playBtnRect.localScale = Vector3.Lerp(playStartScale, Vector3.one * 0.80f, easeOut);
                }
                if (_playBtnCG != null) _playBtnCG.alpha = fade;

                if (_timedBtnRect != null)
                {
                    _timedBtnRect.anchoredPosition = timedStart + new Vector2(-420f * easeOut, -300f * easeIn);
                    _timedBtnRect.localRotation = Quaternion.Euler(0f, 0f, _timedBtnBaseTilt - 10f * easeOut);
                    _timedBtnRect.localScale = Vector3.one * Mathf.Lerp(1f, 0.85f, easeOut);
                }
                if (_timedBtnCG != null) _timedBtnCG.alpha = fade;

                if (_shopBtnRect != null)
                {
                    _shopBtnRect.anchoredPosition = shopStart + new Vector2(420f * easeOut, -300f * easeIn);
                    _shopBtnRect.localRotation = Quaternion.Euler(0f, 0f, _shopBtnBaseTilt + 10f * easeOut);
                    _shopBtnRect.localScale = Vector3.one * Mathf.Lerp(1f, 0.85f, easeOut);
                }
                if (_shopBtnCG != null) _shopBtnCG.alpha = fade;

                if (menuHintRect != null)
                {
                    menuHintRect.anchoredPosition = hintStart + new Vector2(0f, -140f * easeOut);
                }
                if (_hintCG != null) _hintCG.alpha = fade;

                yield return null;
            }

            _isMenuExiting = false;
            _menuExitCoroutine = null;
            if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        }

        public void BeginHudEnterTransition(float duration)
        {
            if (topBarPanel == null) return;
            if (_hudEnterCoroutine != null) StopCoroutine(_hudEnterCoroutine);
            topBarPanel.SetActive(true);

            if (gameObject.activeInHierarchy)
            {
                _hudEnterCoroutine = StartCoroutine(HudEnterRoutine(Mathf.Max(0.15f, duration)));
            }
            else
            {
                if (_topBarRect != null) _topBarRect.anchoredPosition = _topBarBasePos;
                if (topBarCanvasGroup != null) topBarCanvasGroup.alpha = 1f;
            }
        }

        private IEnumerator HudEnterRoutine(float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - Mathf.Pow(1f - u, 3f);

                if (_topBarRect != null)
                {
                    _topBarRect.anchoredPosition = _topBarBasePos + new Vector2(0f, 150f * (1f - eased));
                }
                if (topBarCanvasGroup != null)
                {
                    topBarCanvasGroup.alpha = eased;
                }
                yield return null;
            }

            if (_topBarRect != null) _topBarRect.anchoredPosition = _topBarBasePos;
            if (topBarCanvasGroup != null) topBarCanvasGroup.alpha = 1f;
            _hudEnterCoroutine = null;
        }

        private void HandleMuteChanged(bool isMuted)
        {
            if (muteIconImage != null)
            {
                Sprite target = isMuted ? soundOffSprite : soundOnSprite;
                if (target != null) muteIconImage.sprite = target;
            }

            if (muteButton != null)
            {
                var bg = muteButton.GetComponent<UnityEngine.UI.Image>();
                if (bg != null)
                {
                    var theme = ThemeManager.Instance != null ? ThemeManager.Instance.CurrentTheme : null;
                    Color onCol = theme != null ? theme.secondaryStripColor : new Color(0.18f, 0.66f, 1f, 1f);
                    Color offCol = new Color(0.46f, 0.48f, 0.54f, 1f);
                    bg.color = isMuted ? offCol : onCol;
                }
            }
        }

        private void Update()
        {
            float t = Time.unscaledTime;
            float udt = Time.unscaledDeltaTime;

            // Main Menu idle animations & quick keyboard shortcuts
            bool isMainMenuIdle = mainMenuPanel != null && mainMenuPanel.activeSelf && !_isMenuExiting
                && (GameManager.Instance == null || GameManager.Instance.CurrentState == GameState.MainMenu);

            if (isMainMenuIdle)
            {
                if (titleLogoRect != null)
                {
                    float bobY = Mathf.Sin(t * 2.5f) * 10f;
                    float tilt = Mathf.Sin(t * 1.65f) * 2.0f;
                    titleLogoRect.anchoredPosition = _titleBaseAnchoredPos + new Vector2(0f, bobY);
                    titleLogoRect.localRotation = Quaternion.Euler(0f, 0f, tilt);
                }

                if (menuSunburstRect != null)
                {
                    menuSunburstRect.Rotate(0f, 0f, -8f * udt);
                }

                if (_playBtnRect != null)
                {
                    float pulse = 1f + Mathf.Sin(t * 3.4f) * 0.030f;
                    _playBtnRect.localScale = Vector3.one * pulse;
                    _playBtnRect.localRotation = Quaternion.Euler(0f, 0f, _playBtnBaseTilt + Mathf.Sin(t * 1.8f) * 0.8f);
                }

                if (_timedBtnRect != null)
                {
                    float sway = _timedBtnBaseTilt + Mathf.Sin(t * 2.0f + 0.6f) * 1.0f;
                    _timedBtnRect.localRotation = Quaternion.Euler(0f, 0f, sway);
                }

                if (_shopBtnRect != null)
                {
                    float sway = _shopBtnBaseTilt + Mathf.Sin(t * 1.9f + 2.2f) * 1.0f;
                    _shopBtnRect.localRotation = Quaternion.Euler(0f, 0f, sway);
                }

                // Keep basket locked beside PLAY button if viewport aspect changes in Editor/mobile
                if (_lastMenuScreenSize.x != Screen.width || _lastMenuScreenSize.y != Screen.height)
                {
                    _lastMenuScreenSize = new Vector2Int(Screen.width, Screen.height);
                    GameManager.Instance?.PositionBasketForMenuShowcase();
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

            UpdateScoreHudAnimation(t, udt);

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

            // Heart loss wobble & Heart heal celebratory pop
            UpdateHeartsAnimation(udt);

            // Second Chance? 5-second radial countdown ring (pauses automatically while ad is playing)
            if (_revivePromptActive)
            {
                bool adPlaying = AdManager.Instance != null && AdManager.Instance.IsShowingAd;
                if (!adPlaying)
                {
                    _revivePromptRemaining = Mathf.Max(0f, _revivePromptRemaining - udt);
                    float ratio = Mathf.Clamp01(_revivePromptRemaining / Mathf.Max(0.1f, revivePromptDuration));
                    if (reviveRadialRingImage != null)
                    {
                        reviveRadialRingImage.fillAmount = ratio;
                    }
                    if (reviveTimerText != null)
                    {
                        reviveTimerText.text = Mathf.CeilToInt(_revivePromptRemaining).ToString();
                    }
                    if (reviveWatchAdButton != null)
                    {
                        reviveWatchAdButton.interactable = AdManager.Instance != null && AdManager.Instance.IsRewardedAdReady();
                        float btnPulse = 1f + Mathf.Sin(t * 7.5f) * 0.045f;
                        reviveWatchAdButton.transform.localScale = Vector3.one * btnPulse;
                    }

                    if (_revivePromptRemaining <= 0f)
                    {
                        _revivePromptActive = false;
                        GameManager.Instance?.DeclineRevive();
                    }
                }
            }
        }

        private void UpdateScoreHudAnimation(float t, float udt)
        {
            if (scoreText == null) return;

            // 1. Smoothly roll displayed score up over 0.35s using Mathf.Lerp
            if (_isRollingScore)
            {
                _scoreRollElapsed += udt;
                float norm = Mathf.Clamp01(_scoreRollElapsed / Mathf.Max(0.05f, scoreRollDuration));
                float eased = 1f - Mathf.Pow(1f - norm, 2.4f);
                _displayedScore = Mathf.Lerp(_rollStartScore, _targetScore, eased);
                scoreText.text = Mathf.RoundToInt(_displayedScore).ToString();

                if (norm >= 1f)
                {
                    _displayedScore = _targetScore;
                    scoreText.text = _targetScore.ToString();
                    _isRollingScore = false;
                }
            }

            // 2. Punch-scale (1.45x -> 1.0x) and lively ±8° tilt
            if (_scorePunchTimer > 0f)
            {
                _scorePunchTimer = Mathf.Max(0f, _scorePunchTimer - udt * 3.8f);
                float env = Mathf.Sin(_scorePunchTimer * Mathf.PI);
                float s = 1f + env * _scorePunchPeak;
                scoreText.rectTransform.localScale = Vector3.one * s;

                float tilt = env * 8.0f * _scoreTiltSign;
                scoreText.rectTransform.localRotation = Quaternion.Euler(0f, 0f, tilt);

                if (scoreCardRect != null)
                {
                    scoreCardRect.localScale = Vector3.one * (1f + env * (_scorePunchPeak * 0.22f));
                }
            }
            else
            {
                scoreText.rectTransform.localScale = Vector3.one;
                scoreText.rectTransform.localRotation = Quaternion.identity;
                if (scoreCardRect != null)
                {
                    scoreCardRect.localScale = Vector3.one;
                }
            }

            // 3. Vertex Gradient Flash (White -> Gold -> Magenta/Cyan for Jackpots)
            if (_scoreFlashTimer > 0f)
            {
                _scoreFlashTimer = Mathf.Max(0f, _scoreFlashTimer - udt * 1.9f);
                if (_scoreFlashTier >= 3)
                {
                    float cycle = Mathf.PingPong(t * 14f, 1f);
                    VertexGradient activeJackpot = LerpGradient(ScoreJackpotMagentaGradient, ScoreJackpotCyanGradient, cycle);
                    scoreText.colorGradient = LerpGradient(ScoreDefaultGradient, activeJackpot, _scoreFlashTimer);
                }
                else
                {
                    scoreText.colorGradient = LerpGradient(ScoreDefaultGradient, ScoreGoldFlashGradient, _scoreFlashTimer);
                }
            }
            else
            {
                scoreText.colorGradient = ScoreDefaultGradient;
            }

            // 4. Radial Starburst Glow behind Score Plaque
            if (scoreStarburstImage != null)
            {
                if (_starburstTimer > 0f)
                {
                    _starburstTimer = Mathf.Max(0f, _starburstTimer - udt * 1.65f);
                    float burstEnv = Mathf.Sin(_starburstTimer * Mathf.PI);
                    float scale = Mathf.Lerp(0.75f, _starburstPeakScale, Mathf.Pow(burstEnv, 0.7f));
                    scoreStarburstImage.rectTransform.localScale = Vector3.one * scale;
                    scoreStarburstImage.rectTransform.Rotate(0f, 0f, -95f * udt);

                    Color c = _starburstColor;
                    c.a = Mathf.Clamp01(burstEnv * 0.92f);
                    scoreStarburstImage.color = c;
                }
                else if (scoreStarburstImage.color.a > 0.001f)
                {
                    Color c = scoreStarburstImage.color;
                    c.a = 0f;
                    scoreStarburstImage.color = c;
                }
            }
        }

        private void UpdateHeartsAnimation(float udt)
        {
            if (heartImages == null) return;

            if (_heartShakeTimer > 0f)
            {
                _heartShakeTimer = Mathf.Max(0f, _heartShakeTimer - udt * 5f);
                float wobble = 1f + Mathf.Sin(_heartShakeTimer * Mathf.PI * 2f) * 0.14f;
                for (int i = 0; i < heartImages.Length; i++)
                {
                    if (heartImages[i] != null)
                        heartImages[i].rectTransform.localScale = Vector3.one * wobble;
                }
            }
            else if (_healedHeartPulseTimer > 0f)
            {
                _healedHeartPulseTimer = Mathf.Max(0f, _healedHeartPulseTimer - udt * 2.8f);
                float pop = 1f + Mathf.Sin(_healedHeartPulseTimer * Mathf.PI) * 0.48f;
                for (int i = 0; i < heartImages.Length; i++)
                {
                    if (heartImages[i] == null) continue;
                    heartImages[i].rectTransform.localScale = (i == _healedHeartPulseIndex)
                        ? Vector3.one * pop
                        : Vector3.one;
                }
            }
            else
            {
                for (int i = 0; i < heartImages.Length; i++)
                {
                    if (heartImages[i] != null && heartImages[i].rectTransform.localScale != Vector3.one)
                        heartImages[i].rectTransform.localScale = Vector3.one;
                }
            }
        }

        private static VertexGradient LerpGradient(VertexGradient a, VertexGradient b, float t)
        {
            return new VertexGradient(
                Color.Lerp(a.topLeft, b.topLeft, t),
                Color.Lerp(a.topRight, b.topRight, t),
                Color.Lerp(a.bottomLeft, b.bottomLeft, t),
                Color.Lerp(a.bottomRight, b.bottomRight, t)
            );
        }

        private void TriggerScoreArrivalReaction(int tierIndex)
        {
            _scoreTiltSign = -_scoreTiltSign;
            _scorePunchPeak = tierIndex >= 3 ? 0.50f : (tierIndex >= 2 ? 0.46f : 0.45f);
            _scorePunchTimer = 1f;
            _scoreFlashTier = Mathf.Max(_scoreFlashTier, tierIndex);
            _scoreFlashTimer = 1f;

            _starburstTimer = 1f;
            _starburstPeakScale = tierIndex >= 3 ? 1.55f : (tierIndex >= 2 ? 1.38f : 1.22f);
            _starburstColor = tierIndex >= 3
                ? new Color(1.00f, 0.36f, 0.84f, 1f)
                : new Color(1.00f, 0.88f, 0.20f, 1f);
        }

        // ------------------------------------------------------------------
        // Flying UI Particle Coroutines (DOTween-style curved trajectories)
        // ------------------------------------------------------------------
        private void HandleScorePayoutEffect(Vector3 worldOrigin, int delta, int tierIndex)
        {
            if (hudFxLayer == null || scoreCardRect == null || !gameObject.activeInHierarchy)
            {
                TriggerScoreArrivalReaction(tierIndex);
                return;
            }

            int coinCount = tierIndex >= 3 ? 14 : (tierIndex >= 2 ? 10 : (delta >= 40 ? 7 : 5));
            StartCoroutine(SpawnFlyingCoinsRoutine(worldOrigin, coinCount, tierIndex));
        }

        private void HandleHeartHealEffect(Vector3 worldOrigin, int restoredHeartIndex)
        {
            if (hudFxLayer == null || heartImages == null || restoredHeartIndex < 0 || restoredHeartIndex >= heartImages.Length)
            {
                _healedHeartPulseIndex = restoredHeartIndex;
                _healedHeartPulseTimer = 1f;
                return;
            }

            RectTransform targetHeart = heartImages[restoredHeartIndex] != null
                ? heartImages[restoredHeartIndex].rectTransform
                : null;

            if (targetHeart == null || !gameObject.activeInHierarchy)
            {
                _healedHeartPulseIndex = restoredHeartIndex;
                _healedHeartPulseTimer = 1f;
                return;
            }

            StartCoroutine(FlyHeartToHudRoutine(worldOrigin, targetHeart, restoredHeartIndex));
        }

        private IEnumerator SpawnFlyingCoinsRoutine(Vector3 worldOrigin, int count, int tierIndex)
        {
            Vector2 startLocal = WorldToFxLocalPos(worldOrigin);
            Vector2 targetLocal = RectToFxLocalPos(scoreCardRect);

            for (int i = 0; i < count; i++)
            {
                bool isFirst = (i == 0);
                bool isLast = (i == count - 1);
                StartCoroutine(FlySingleCoinRoutine(startLocal, targetLocal, i, count, tierIndex, isFirst || isLast || (i % 3 == 0)));
                yield return new WaitForSecondsRealtime(0.024f);
            }
        }

        private IEnumerator FlySingleCoinRoutine(
            Vector2 startLocal,
            Vector2 targetLocal,
            int index,
            int total,
            int tierIndex,
            bool triggerPunchOnArrive)
        {
            UnityEngine.UI.Image img = RentFxImage();
            img.sprite = coinParticleSprite;
            img.color = tierIndex >= 3 && (index % 2 == 1)
                ? new Color(1.00f, 0.56f, 0.92f, 1f)
                : Color.white;

            RectTransform rt = img.rectTransform;
            float baseSize = tierIndex >= 3 ? 52f : 44f;
            rt.sizeDelta = new Vector2(baseSize, baseSize);
            rt.anchoredPosition = startLocal;
            rt.localScale = Vector3.one * 0.4f;

            // Curved Bezier control point for juicy outward fan -> homing arc into Score plaque
            float spreadAngle = Mathf.Lerp(-1.35f, 1.35f, total > 1 ? (float)index / (total - 1) : 0.5f) + Random.Range(-0.25f, 0.25f);
            float scatterRadius = Random.Range(110f, 220f);
            Vector2 midControl = Vector2.Lerp(startLocal, targetLocal, 0.38f)
                + new Vector2(Mathf.Sin(spreadAngle) * scatterRadius, Mathf.Cos(spreadAngle) * 120f + 90f);

            float duration = Random.Range(0.36f, 0.50f);
            float elapsed = 0f;
            float spinSpeed = Random.Range(-420f, 420f);

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                // Smooth ease-in-out curve for snappy arrival acceleration
                float eased = u < 0.5f
                    ? 2f * u * u
                    : 1f - Mathf.Pow(-2f * u + 2f, 2f) * 0.5f;

                Vector2 a = Vector2.Lerp(startLocal, midControl, eased);
                Vector2 b = Vector2.Lerp(midControl, targetLocal, eased);
                rt.anchoredPosition = Vector2.Lerp(a, b, eased);

                float scale = u < 0.25f
                    ? Mathf.Lerp(0.4f, 1.25f, u / 0.25f)
                    : Mathf.Lerp(1.25f, 0.72f, (u - 0.25f) / 0.75f);
                rt.localScale = Vector3.one * scale;
                rt.Rotate(0f, 0f, spinSpeed * Time.unscaledDeltaTime);

                yield return null;
            }

            ReturnFxImage(img);

            if (triggerPunchOnArrive)
            {
                TriggerScoreArrivalReaction(tierIndex);
            }
        }

        private IEnumerator FlyHeartToHudRoutine(Vector3 worldOrigin, RectTransform targetHeartRt, int heartIndex)
        {
            UnityEngine.UI.Image img = RentFxImage();
            img.sprite = heartPickupSprite != null ? heartPickupSprite : heartFullSprite;
            img.color = Color.white;

            RectTransform rt = img.rectTransform;
            rt.sizeDelta = new Vector2(96f, 96f);

            Vector2 startLocal = WorldToFxLocalPos(worldOrigin);
            Vector2 targetLocal = RectToFxLocalPos(targetHeartRt);
            Vector2 control = Vector2.Lerp(startLocal, targetLocal, 0.5f) + new Vector2(Random.Range(-140f, 140f), 190f);

            rt.anchoredPosition = startLocal;
            rt.localScale = Vector3.one * 0.55f;

            const float duration = 0.52f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - Mathf.Pow(1f - u, 2.5f);

                Vector2 a = Vector2.Lerp(startLocal, control, eased);
                Vector2 b = Vector2.Lerp(control, targetLocal, eased);
                rt.anchoredPosition = Vector2.Lerp(a, b, eased);

                float pulse = u < 0.35f
                    ? Mathf.Lerp(0.6f, 1.35f, u / 0.35f)
                    : Mathf.Lerp(1.35f, 0.85f, (u - 0.35f) / 0.65f);
                rt.localScale = Vector3.one * pulse;
                rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(u * Mathf.PI * 2f) * 14f);

                yield return null;
            }

            ReturnFxImage(img);

            _healedHeartPulseIndex = heartIndex;
            _healedHeartPulseTimer = 1f;
        }

        private UnityEngine.UI.Image RentFxImage()
        {
            while (_fxImagePool.Count > 0)
            {
                var pooled = _fxImagePool.Dequeue();
                if (pooled != null)
                {
                    pooled.gameObject.SetActive(true);
                    pooled.rectTransform.localRotation = Quaternion.identity;
                    return pooled;
                }
            }

            GameObject go = new GameObject("HudFxParticle", typeof(RectTransform));
            go.transform.SetParent(hudFxLayer, false);
            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.raycastTarget = false;
            img.preserveAspect = true;
            return img;
        }

        private void ReturnFxImage(UnityEngine.UI.Image img)
        {
            if (img == null) return;
            img.gameObject.SetActive(false);
            _fxImagePool.Enqueue(img);
        }

        private Vector2 WorldToFxLocalPos(Vector3 worldPos)
        {
            Camera cam = Camera.main;
            Vector2 screenPoint = cam != null
                ? (Vector2)cam.WorldToScreenPoint(worldPos)
                : new Vector2(Screen.width * 0.5f, Screen.height * 0.25f);

            Camera uiCam = (_rootCanvas != null && _rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
                ? _rootCanvas.worldCamera
                : null;

            RectTransformUtility.ScreenPointToLocalPointInRectangle(hudFxLayer, screenPoint, uiCam, out Vector2 localPt);
            return localPt;
        }

        private Vector2 RectToFxLocalPos(RectTransform targetRect)
        {
            Camera uiCam = (_rootCanvas != null && _rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
                ? _rootCanvas.worldCamera
                : null;

            Vector2 screenPt = RectTransformUtility.WorldToScreenPoint(uiCam, targetRect.position);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(hudFxLayer, screenPt, uiCam, out Vector2 localPt);
            return localPt;
        }

        // ------------------------------------------------------------------
        // Event Handlers
        // ------------------------------------------------------------------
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
                _rollStartScore = 0f;
                _isRollingScore = false;
                _scoreFlashTimer = 0f;
                _scorePunchTimer = 0f;
                _starburstTimer = 0f;
                if (scoreText != null)
                {
                    scoreText.text = "0";
                    scoreText.colorGradient = ScoreDefaultGradient;
                }
                return;
            }

            if (delta > 0)
            {
                _rollStartScore = _displayedScore;
                _scoreRollElapsed = 0f;
                _isRollingScore = true;

                // Immediate gentle punch + flash (stronger burst fires as flying coins arrive!)
                _scoreTiltSign = -_scoreTiltSign;
                _scorePunchPeak = Mathf.Max(0.24f, tierIndex >= 3 ? 0.45f : 0.30f);
                _scorePunchTimer = 0.85f;
                _scoreFlashTier = tierIndex;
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

        private void HandleReviveCountdownTick(string label)
        {
            if (reviveCountdownText == null) return;
            reviveCountdownText.text = label;
            if (!string.IsNullOrEmpty(label) && gameObject.activeInHierarchy)
            {
                if (_countdownPopCoroutine != null) StopCoroutine(_countdownPopCoroutine);
                _countdownPopCoroutine = StartCoroutine(PopReviveCountdownTextRoutine());
            }
        }

        private IEnumerator PopReviveCountdownTextRoutine()
        {
            if (reviveCountdownText == null) yield break;
            RectTransform rt = reviveCountdownText.rectTransform;
            const float dur = 0.26f;
            float elapsed = 0f;
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / dur);
                float s = Mathf.Lerp(1.65f, 1.0f, 1f - Mathf.Pow(1f - u, 3f));
                rt.localScale = Vector3.one * s;
                yield return null;
            }
            rt.localScale = Vector3.one;
            _countdownPopCoroutine = null;
        }

        private IEnumerator AnimateGameOverCoinsRoutine(int targetCoins)
        {
            if (gameOverCoinsEarnedText == null) yield break;

            if (targetCoins <= 0)
            {
                gameOverCoinsEarnedText.text = "+0 COINS";
                _coinsTallyCoroutine = null;
                yield break;
            }

            const float dur = 0.65f;
            float elapsed = 0f;
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / dur);
                float eased = 1f - Mathf.Pow(1f - u, 2.5f);
                int current = Mathf.RoundToInt(Mathf.Lerp(0, targetCoins, eased));
                gameOverCoinsEarnedText.text = $"+{current:N0} COINS";
                float s = 1f + Mathf.Sin(u * Mathf.PI) * 0.18f;
                gameOverCoinsEarnedText.rectTransform.localScale = Vector3.one * s;
                yield return null;
            }

            gameOverCoinsEarnedText.text = $"+{targetCoins:N0} COINS";
            gameOverCoinsEarnedText.rectTransform.localScale = Vector3.one;
            _coinsTallyCoroutine = null;
        }

        private void HandleGameStateChanged(GameState state)
        {
            if (mainMenuPanel != null)
            {
                if (state == GameState.MainMenu)
                {
                    mainMenuPanel.SetActive(true);
                    ResetMenuVisualsImmediate();
                    RefreshMenuBestScores();
                    _lastMenuScreenSize = new Vector2Int(Screen.width, Screen.height);
                }
                else if (state != GameState.Starting)
                {
                    if (_menuExitCoroutine != null)
                    {
                        StopCoroutine(_menuExitCoroutine);
                        _menuExitCoroutine = null;
                    }
                    _isMenuExiting = false;
                    mainMenuPanel.SetActive(false);
                }
            }

            if (topBarPanel != null)
            {
                bool showTopBar = state == GameState.Playing
                    || state == GameState.Paused
                    || state == GameState.Tallying
                    || state == GameState.RevivePrompt
                    || state == GameState.ReviveCountdown;

                topBarPanel.SetActive(showTopBar);
                if (!showTopBar)
                {
                    if (_hudEnterCoroutine != null)
                    {
                        StopCoroutine(_hudEnterCoroutine);
                        _hudEnterCoroutine = null;
                    }
                    if (_topBarRect != null) _topBarRect.anchoredPosition = _topBarBasePos;
                    if (topBarCanvasGroup != null) topBarCanvasGroup.alpha = 1f;
                }
            }

            if (pausePanel != null) pausePanel.SetActive(state == GameState.Paused);
            if (revivePromptPanel != null) revivePromptPanel.SetActive(state == GameState.RevivePrompt);
            if (reviveCountdownPanel != null) reviveCountdownPanel.SetActive(state == GameState.ReviveCountdown);
            if (gameOverPanel != null) gameOverPanel.SetActive(state == GameState.GameOver);

            if (pauseButton != null)
                pauseButton.interactable = (state == GameState.Playing || state == GameState.Paused);

            _revivePromptActive = (state == GameState.RevivePrompt);
            if (_revivePromptActive)
            {
                _revivePromptRemaining = revivePromptDuration;
                if (reviveRadialRingImage != null) reviveRadialRingImage.fillAmount = 1f;
                if (reviveTimerText != null) reviveTimerText.text = Mathf.CeilToInt(revivePromptDuration).ToString();
                if (reviveWatchAdButton != null) reviveWatchAdButton.transform.localScale = Vector3.one;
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

                    if (gameOverCoinsRow != null)
                        gameOverCoinsRow.SetActive(true);

                    if (_coinsTallyCoroutine != null) StopCoroutine(_coinsTallyCoroutine);
                    if (gameObject.activeInHierarchy)
                        _coinsTallyCoroutine = StartCoroutine(AnimateGameOverCoinsRoutine(gm.LastRunCoinsEarned));
                    else if (gameOverCoinsEarnedText != null)
                        gameOverCoinsEarnedText.text = $"+{gm.LastRunCoinsEarned:N0} COINS";
                }
            }

            UpdateModeStatusBadge();
        }
    }
}
