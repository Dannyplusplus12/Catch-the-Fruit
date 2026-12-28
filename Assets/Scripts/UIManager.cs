using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CatchTheFruit
{
    public class UIManager : MonoBehaviour
    {
        [Serializable]
        public class ModeCardBinding
        {
            public GameMode mode;
            public UnityEngine.UI.Button button;
            public RectTransform cardRect;
            public UnityEngine.UI.Image backgroundImage;
            public UnityEngine.UI.Image frameImage;
            public TMPro.TextMeshProUGUI titleText;
            public TMPro.TextMeshProUGUI subText;
            public GameObject badgeRoot;
            public TMPro.TextMeshProUGUI badgeText;
        }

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

        [Header("Hardcore HUD Settings")]
        [SerializeField] private float normalHeartSize = 64f;
        [SerializeField] private float hardcoreSingleHeartSize = 86f;

        [Header("Daily Order HUD & Claim Popup")]
        [SerializeField] private RectTransform dailyOrderHudRoot;
        [SerializeField] private UnityEngine.UI.Image dailyOrderHudBg;
        [SerializeField] private TMPro.TextMeshProUGUI dailyOrderHudText;
        [SerializeField] private RectTransform dailyOrderHudFillRect;
        [SerializeField] private GameObject dailyRewardPopupPanel;
        [SerializeField] private TMPro.TextMeshProUGUI dailyPopupMissionText;
        [SerializeField] private TMPro.TextMeshProUGUI dailyPopupCoinsText;
        [SerializeField] private UnityEngine.UI.Button dailyClaimButton;
        [SerializeField] private UnityEngine.UI.Button dailyClaim2xAdButton;
        [SerializeField] private TMPro.TextMeshProUGUI dailyClaim2xLabel;
        [SerializeField] private UnityEngine.UI.Button dailyPopupCloseButton;

        [Header("Craving Target HUD")]
        [SerializeField] private RectTransform cravingHudRoot;
        [SerializeField] private UnityEngine.UI.Image cravingHudBg;
        [SerializeField] private UnityEngine.UI.Image cravingHudGlowFrame;
        [SerializeField] private UnityEngine.UI.Image cravingTargetIcon;
        [SerializeField] private TMPro.TextMeshProUGUI cravingHeaderText;
        [SerializeField] private TMPro.TextMeshProUGUI cravingFruitNameText;
        [SerializeField] private RectTransform cravingTimerFillRect;
        [SerializeField] private UnityEngine.UI.Image cravingTimerFillImage;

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
        [SerializeField] private TMPro.TextMeshProUGUI playButtonModeTagText;
        [SerializeField] private GameObject playButton2xBadge;
        [SerializeField] private UnityEngine.UI.Button timed30sModeButton;
        [SerializeField] private TMPro.TextMeshProUGUI timed30sBestText;
        [SerializeField] private RectTransform modeSelectorDeckRect;
        [SerializeField] private ModeCardBinding[] modeCards;
        [SerializeField] private TMPro.TextMeshProUGUI selectedModeInfoText;
        [SerializeField] private UnityEngine.UI.Button menuClaimDailyButton;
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
        [SerializeField] private GameObject gameOverHardcore2xBadge;
        [SerializeField] private UnityEngine.UI.Button playAgainButton;
        [SerializeField] private UnityEngine.UI.Button gameOverShopButton;
        [SerializeField] private UnityEngine.UI.Button gameOverMenuButton;

        [Header("Casual 5-Item Main Menu (Replaces 3x2 Grid)")]
        [SerializeField] private GameObject casualMainListRoot;
        [SerializeField] private GameObject casualOtherModesRoot;
        [SerializeField] private UnityEngine.UI.Button quickPlayButton;
        [SerializeField] private TMPro.TextMeshProUGUI quickPlayBestText;
        [SerializeField] private UnityEngine.UI.Button dailyOrderMenuButton;
        [SerializeField] private TMPro.TextMeshProUGUI dailyOrderMenuSubText;
        [SerializeField] private GameObject dailyOrderMenuBadge;
        [SerializeField] private TMPro.TextMeshProUGUI dailyOrderMenuBadgeText;
        [SerializeField] private UnityEngine.UI.Button anotherModeButton;
        [SerializeField] private UnityEngine.UI.Button backFromModesButton;
        [SerializeField] private UnityEngine.UI.Button upgradeMenuButton;
        [SerializeField] private UnityEngine.UI.Button changeSkinMenuButton;
        [SerializeField] private TMPro.TextMeshProUGUI changeSkinMenuSubText;
        [SerializeField] private SkinPickerUI skinPickerUI;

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
        private Vector2 _modeDeckBasePos;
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
        private CanvasGroup _modeDeckCG;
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
        private float _dailyHudPunchTimer;
        private float _cravingSwitchPunchTimer;
        private int _lastLives = 3;
        private int _lastMaxLives = 3;
        private float _heartShakeTimer;
        private int _healedHeartPulseIndex = -1;
        private float _healedHeartPulseTimer;
        private bool _timerUrgent;
        private bool _subscribed;
        private bool _audioSubscribed;
        private bool _dailySubscribed;
        private bool _cravingSubscribed;
        private bool _adsSubscribed;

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

            if (dailyRewardPopupPanel != null)
            {
                dailyRewardPopupPanel.SetActive(false);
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

            if (modeSelectorDeckRect != null)
            {
                _modeDeckBasePos = modeSelectorDeckRect.anchoredPosition;
                _modeDeckCG = GetOrAddCanvasGroup(modeSelectorDeckRect.gameObject);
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

        public void RefreshLayoutBasePositions()
        {
            if (titleLogoRect != null) _titleBaseAnchoredPos = titleLogoRect.anchoredPosition;
            if (_playBtnRect != null)
            {
                _playBtnBasePos = _playBtnRect.anchoredPosition;
                _playBtnBaseTilt = NormalizeAngle(_playBtnRect.localEulerAngles.z);
            }
            if (_timedBtnRect != null)
            {
                _timedBtnBasePos = _timedBtnRect.anchoredPosition;
                _timedBtnBaseTilt = NormalizeAngle(_timedBtnRect.localEulerAngles.z);
            }
            if (_shopBtnRect != null)
            {
                _shopBtnBasePos = _shopBtnRect.anchoredPosition;
                _shopBtnBaseTilt = NormalizeAngle(_shopBtnRect.localEulerAngles.z);
            }
            if (modeSelectorDeckRect != null) _modeDeckBasePos = modeSelectorDeckRect.anchoredPosition;
            if (menuHintRect != null) _hintBasePos = menuHintRect.anchoredPosition;
            if (_topBarRect != null) _topBarBasePos = _topBarRect.anchoredPosition;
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
            TrySubscribeModeSystems();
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
            RefreshModeCardsVisuals();
            RefreshCravingHudVisuals();
            ApplyMenuAutoContrast(theme);
        }

        private void ApplyMenuAutoContrast(ThemeDefinition theme)
        {
            ApplyAutoContrastToButton(quickPlayButton);
            ApplyAutoContrastToButton(anotherModeButton);
            ApplyAutoContrastToButton(upgradeMenuButton);
            ApplyAutoContrastToButton(changeSkinMenuButton);
            ApplyAutoContrastToButton(dailyOrderMenuButton);
            ApplyAutoContrastToButton(backFromModesButton);
            ApplyAutoContrastToButton(doubleTapSellModeButton);
            ApplyAutoContrastToButton(timed30sModeButton);
            ApplyAutoContrastToButton(mainMenuShopButton);
            ApplyAutoContrastToButton(quickThemeCycleButton);

            // Sub-tags & badges inside Main Menu buttons
            if (quickPlayButton != null)
            {
                var bestTag = quickPlayButton.transform.Find("BestScoreTag");
                if (bestTag != null) ApplyAutoContrastToSurface(bestTag.gameObject);
            }
            if (dailyOrderMenuBadge != null)
            {
                ApplyAutoContrastToSurface(dailyOrderMenuBadge);
            }
            if (casualOtherModesRoot != null && theme != null)
            {
                var header = casualOtherModesRoot.transform.Find("OtherModesHeader")?.GetComponent<TMP_Text>();
                if (header != null)
                {
                    header.color = ThemeManager.GetReadableTextColor(theme.cameraClearColor, ThemeManager.DefaultDarkText, Color.white);
                }
            }
            if (changeSkinMenuSubText != null && changeSkinMenuButton != null)
            {
                var bg = changeSkinMenuButton.GetComponent<UnityEngine.UI.Image>();
                if (bg != null)
                {
                    changeSkinMenuSubText.color = ThemeManager.GetReadableTextColor(bg.color, ThemeManager.DefaultDarkText, Color.white);
                }
            }
            if (dailyOrderMenuSubText != null && dailyOrderMenuButton != null)
            {
                var bg = dailyOrderMenuButton.GetComponent<UnityEngine.UI.Image>();
                if (bg != null)
                {
                    dailyOrderMenuSubText.color = ThemeManager.GetReadableTextColor(bg.color, ThemeManager.DefaultDarkText, Color.white);
                }
            }
            UpdateModeStatusBadge();
            RefreshDailyOrderHud();
        }

        private static void ApplyAutoContrastToButton(UnityEngine.UI.Button btn)
        {
            if (btn == null) return;
            ApplyAutoContrastToSurface(btn.gameObject);
        }

        private static void ApplyAutoContrastToSurface(GameObject root)
        {
            if (root == null) return;
            var bgImg = root.GetComponent<UnityEngine.UI.Image>();
            if (bgImg == null || bgImg.color.a < 0.25f) return;

            Color bg = bgImg.color;
            Color readable = ThemeManager.GetReadableTextColor(bg, ThemeManager.DefaultDarkText, Color.white);

            foreach (Transform child in root.transform)
            {
                if (child == null) continue;
                string n = child.name;
                if (n == "InkFrame" || n == "BestScoreTag" || n == "BestTag" || n == "DailyBadge" || n == "ModeBadge" || n == "PlayModeSubTag" || n == "Play2xCoinsBadge")
                    continue;

                var tmp = child.GetComponent<TMP_Text>();
                if (tmp != null)
                {
                    tmp.color = ThemeManager.EnsureReadableTextColor(bg, tmp.color, ThemeManager.DefaultDarkText, Color.white);
                    continue;
                }

                var img = child.GetComponent<UnityEngine.UI.Image>();
                if (img != null && img.sprite != null)
                {
                    img.color = readable;
                }
            }
        }

        private void RefreshThemeChipLabel()
        {
            var tm = ThemeManager.Instance;
            if (tm == null || tm.CurrentTheme == null) return;
            if (quickThemeLabel != null)
            {
                quickThemeLabel.text = tm.CurrentTheme.shortTabLabel;
            }
            if (changeSkinMenuSubText != null)
            {
                changeSkinMenuSubText.text = tm.IsMixed
                    ? "MIX"
                    : tm.CurrentTheme.shortTabLabel;
            }
        }

        private void Start()
        {
            TrySubscribe();
            TrySubscribeAudio();
            TrySubscribeModeSystems();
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

            if (DailyOrderManager.Instance != null && _dailySubscribed)
            {
                DailyOrderManager.Instance.OnDailyOrderStateChanged -= HandleDailyOrderStateChanged;
                DailyOrderManager.Instance.OnDailyOrderCompletedJustNow -= HandleDailyOrderCompletedJustNow;
            }

            if (CravingModeController.Instance != null && _cravingSubscribed)
            {
                CravingModeController.Instance.OnTargetFruitChanged -= HandleCravingTargetChanged;
            }

            if (AdManager.Instance != null && _adsSubscribed)
            {
                AdManager.Instance.OnAdReadinessChanged -= RefreshDailyPopupAdButton;
            }
        }

        private void WireButtons()
        {
            bool hasModeDeck = modeCards != null && modeCards.Length > 0;

            if (doubleTapSellModeButton != null)
            {
                doubleTapSellModeButton.onClick.AddListener(() =>
                {
                    if (GameManager.Instance == null) return;
                    if (hasModeDeck)
                        GameManager.Instance.StartGame(GameManager.Instance.CurrentMode);
                    else
                        GameManager.Instance.StartGame(GameMode.DoubleTapSell);
                });
            }

            if (timed30sModeButton != null && !hasModeDeck)
            {
                timed30sModeButton.onClick.AddListener(() => GameManager.Instance?.StartGame(GameMode.Timed30s));
            }

            if (hasModeDeck)
            {
                for (int i = 0; i < modeCards.Length; i++)
                {
                    ModeCardBinding card = modeCards[i];
                    if (card == null || card.button == null) continue;
                    GameMode targetMode = card.mode;
                    card.button.onClick.RemoveAllListeners();
                    card.button.onClick.AddListener(() => OnModeCardClicked(targetMode));
                }
            }

            if (menuClaimDailyButton != null)
            {
                menuClaimDailyButton.onClick.AddListener(OpenDailyRewardPopup);
            }

            if (dailyClaimButton != null)
            {
                dailyClaimButton.onClick.AddListener(() => ExecuteDailyClaim(false));
            }

            if (dailyClaim2xAdButton != null)
            {
                dailyClaim2xAdButton.onClick.AddListener(OnDailyClaim2xAdClicked);
            }

            if (dailyPopupCloseButton != null)
            {
                dailyPopupCloseButton.onClick.AddListener(CloseDailyRewardPopup);
            }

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
                    if (skinPickerUI != null)
                    {
                        skinPickerUI.Open();
                    }
                    else
                    {
                        ThemeManager.Instance?.CycleTheme();
                        AudioManager.Instance?.PlayStickerTap();
                    }
                });

            // Casual 5-Item Main Menu buttons
            if (quickPlayButton != null)
            {
                quickPlayButton.onClick.RemoveAllListeners();
                quickPlayButton.onClick.AddListener(() => GameManager.Instance?.StartGame(GameMode.DoubleTapSell));
            }
            if (dailyOrderMenuButton != null)
            {
                dailyOrderMenuButton.onClick.RemoveAllListeners();
                dailyOrderMenuButton.onClick.AddListener(() =>
                {
                    var dom = DailyOrderManager.Instance;
                    if (dom != null && dom.CanClaimReward)
                        OpenDailyRewardPopup();
                    else
                        GameManager.Instance?.StartGame(GameMode.DailyOrder);
                });
            }
            if (anotherModeButton != null)
            {
                anotherModeButton.onClick.RemoveAllListeners();
                anotherModeButton.onClick.AddListener(() =>
                {
                    AudioManager.Instance?.PlayStickerTap();
                    SetOtherModesMenuOpen(true);
                });
            }
            if (backFromModesButton != null)
            {
                backFromModesButton.onClick.RemoveAllListeners();
                backFromModesButton.onClick.AddListener(() =>
                {
                    AudioManager.Instance?.PlayButtonClick();
                    SetOtherModesMenuOpen(false);
                });
            }
            if (upgradeMenuButton != null)
            {
                upgradeMenuButton.onClick.RemoveAllListeners();
                upgradeMenuButton.onClick.AddListener(() => shopUI?.OpenShopTab(ShopUI.ShopSectionTab.Upgrades));
            }
            if (changeSkinMenuButton != null)
            {
                changeSkinMenuButton.onClick.RemoveAllListeners();
                changeSkinMenuButton.onClick.AddListener(() =>
                {
                    if (skinPickerUI != null)
                        skinPickerUI.Open();
                    else
                        shopUI?.OpenShopTab(ShopUI.ShopSectionTab.Packs);
                });
            }
            if (gameOverShopButton != null)
                gameOverShopButton.onClick.AddListener(() => shopUI?.OpenUpgradeShop());
            if (reviveWatchAdButton != null)
                reviveWatchAdButton.onClick.AddListener(() => GameManager.Instance?.AcceptReviveAd());
            if (reviveSkipButton != null)
                reviveSkipButton.onClick.AddListener(() => GameManager.Instance?.DeclineRevive());
        }

        public void SetOtherModesMenuOpen(bool open)
        {
            if (casualMainListRoot != null) casualMainListRoot.SetActive(!open);
            if (casualOtherModesRoot != null) casualOtherModesRoot.SetActive(open);
        }

        private void OnModeCardClicked(GameMode targetMode)
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            // In the casual "OTHER MODES" sub-menu, a single tap launches immediately!
            if (casualOtherModesRoot != null && casualOtherModesRoot.activeInHierarchy)
            {
                gm.StartGame(targetMode);
                return;
            }

            if (gm.CurrentMode == targetMode)
            {
                // Second tap on the already-selected mode card launches immediately!
                if (targetMode == GameMode.DailyOrder
                    && DailyOrderManager.Instance != null
                    && DailyOrderManager.Instance.CanClaimReward)
                {
                    OpenDailyRewardPopup();
                    return;
                }
                gm.StartGame(targetMode);
            }
            else
            {
                AudioManager.Instance?.PlayStickerTap();
                gm.SelectMode(targetMode);
            }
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

        private void TrySubscribeModeSystems()
        {
            if (!_dailySubscribed && DailyOrderManager.Instance != null)
            {
                DailyOrderManager.Instance.OnDailyOrderStateChanged += HandleDailyOrderStateChanged;
                DailyOrderManager.Instance.OnDailyOrderCompletedJustNow += HandleDailyOrderCompletedJustNow;
                _dailySubscribed = true;
            }

            if (!_cravingSubscribed && CravingModeController.Instance != null)
            {
                CravingModeController.Instance.OnTargetFruitChanged += HandleCravingTargetChanged;
                _cravingSubscribed = true;
            }

            if (!_adsSubscribed && AdManager.Instance != null)
            {
                AdManager.Instance.OnAdReadinessChanged += RefreshDailyPopupAdButton;
                _adsSubscribed = true;
            }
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
            RefreshModeCardsVisuals();
            RefreshDailyOrderHud();
            RefreshCravingHudVisuals();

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
            ApplyMenuAutoContrast(ThemeManager.Instance != null ? ThemeManager.Instance.CurrentTheme : null);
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

            if (modeSelectorDeckRect != null)
            {
                modeSelectorDeckRect.anchoredPosition = _modeDeckBasePos;
                modeSelectorDeckRect.localScale = Vector3.one;
            }
            if (_modeDeckCG != null) _modeDeckCG.alpha = 1f;

            if (menuHintRect != null)
            {
                menuHintRect.anchoredPosition = _hintBasePos;
                menuHintRect.localScale = Vector3.one;
            }
            if (_hintCG != null) _hintCG.alpha = 1f;

            // Always return to the primary 5-item list and close drawers when showing Main Menu
            if (casualMainListRoot != null || casualOtherModesRoot != null)
            {
                SetOtherModesMenuOpen(false);
            }
            if (skinPickerUI != null && skinPickerUI.IsOpen)
            {
                skinPickerUI.CloseWithoutSavingPreview();
            }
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
            Vector2 deckStart = modeSelectorDeckRect != null ? modeSelectorDeckRect.anchoredPosition : _modeDeckBasePos;
            Vector2 hintStart = menuHintRect != null ? menuHintRect.anchoredPosition : _hintBasePos;
            bool shopInsideDeck = _shopBtnRect != null && modeSelectorDeckRect != null && _shopBtnRect.IsChildOf(modeSelectorDeckRect);
            bool timedInsideDeck = _timedBtnRect != null && modeSelectorDeckRect != null && _timedBtnRect.IsChildOf(modeSelectorDeckRect);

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

                if (modeSelectorDeckRect != null)
                {
                    modeSelectorDeckRect.anchoredPosition = deckStart + new Vector2(-520f * easeOut, 30f * easeOut);
                    modeSelectorDeckRect.localScale = Vector3.one * Mathf.Lerp(1f, 0.88f, easeOut);
                }
                if (_modeDeckCG != null) _modeDeckCG.alpha = fade;

                if (_playBtnRect != null)
                {
                    _playBtnRect.anchoredPosition = playStart + new Vector2(-560f * easeOut, 40f * easeOut);
                    _playBtnRect.localRotation = Quaternion.Euler(0f, 0f, -12f * easeOut);
                    _playBtnRect.localScale = Vector3.Lerp(playStartScale, Vector3.one * 0.80f, easeOut);
                }
                if (_playBtnCG != null) _playBtnCG.alpha = fade;

                if (_timedBtnRect != null && !timedInsideDeck)
                {
                    _timedBtnRect.anchoredPosition = timedStart + new Vector2(-420f * easeOut, -300f * easeIn);
                    _timedBtnRect.localRotation = Quaternion.Euler(0f, 0f, _timedBtnBaseTilt - 10f * easeOut);
                    _timedBtnRect.localScale = Vector3.one * Mathf.Lerp(1f, 0.85f, easeOut);
                }
                if (_timedBtnCG != null && !timedInsideDeck) _timedBtnCG.alpha = fade;

                if (_shopBtnRect != null && !shopInsideDeck)
                {
                    _shopBtnRect.anchoredPosition = shopStart + new Vector2(420f * easeOut, -300f * easeIn);
                    _shopBtnRect.localRotation = Quaternion.Euler(0f, 0f, _shopBtnBaseTilt + 10f * easeOut);
                    _shopBtnRect.localScale = Vector3.one * Mathf.Lerp(1f, 0.85f, easeOut);
                }
                if (_shopBtnCG != null && !shopInsideDeck) _shopBtnCG.alpha = fade;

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
                    Color finalCol = isMuted ? offCol : onCol;
                    bg.color = finalCol;
                    if (muteIconImage != null)
                    {
                        muteIconImage.color = ThemeManager.GetReadableTextColor(finalCol, ThemeManager.DefaultDarkText, Color.white);
                    }
                }
            }
        }

        private void Update()
        {
            TrySubscribeModeSystems();

            float t = Time.unscaledTime;
            float udt = Time.unscaledDeltaTime;

            // Main Menu idle animations & quick keyboard shortcuts
            bool isMainMenuIdle = mainMenuPanel != null && mainMenuPanel.activeSelf && !_isMenuExiting
                && (GameManager.Instance == null || GameManager.Instance.CurrentState == GameState.MainMenu);

            if (isMainMenuIdle)
            {
                if (titleLogoRect != null)
                {
                    float bobY = Mathf.Sin(t * 2.5f) * 8f;
                    float tilt = Mathf.Sin(t * 1.65f) * 1.8f;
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

                // Gentle pulse on active mode card & Daily Order attention badge
                AnimateModeCardsIdle(t);

                // Keep basket locked beside PLAY button if viewport aspect changes in Editor/mobile
                if (_lastMenuScreenSize.x != Screen.width || _lastMenuScreenSize.y != Screen.height)
                {
                    _lastMenuScreenSize = new Vector2Int(Screen.width, Screen.height);
                    GameManager.Instance?.PositionBasketForMenuShowcase();
                }

                var kb = Keyboard.current;
                if (kb != null && GameManager.Instance != null)
                {
                    if (kb.enterKey.wasPressedThisFrame)
                        GameManager.Instance.StartGame(GameManager.Instance.CurrentMode);
                    else if (kb.digit1Key.wasPressedThisFrame)
                        OnModeCardClicked(GameMode.DoubleTapSell);
                    else if (kb.digit2Key.wasPressedThisFrame)
                        OnModeCardClicked(GameMode.Timed30s);
                    else if (kb.digit3Key.wasPressedThisFrame)
                        OnModeCardClicked(GameMode.Hardcore);
                    else if (kb.digit4Key.wasPressedThisFrame)
                        OnModeCardClicked(GameMode.DailyOrder);
                    else if (kb.digit5Key.wasPressedThisFrame)
                        OnModeCardClicked(GameMode.Craving);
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
                    float heat = (gm != null && GameModeInfo.UsesDoubleTapSell(gm.CurrentMode))
                        ? Mathf.Clamp01(gm.BasketFruitCount / 5f)
                        : 0.2f;
                    float pulse = 1f + Mathf.Sin(t * Mathf.Lerp(4.5f, 9.5f, heat)) * Mathf.Lerp(0.025f, 0.065f, heat);
                    comboBadgeRoot.transform.localScale = Vector3.one * pulse;
                }
            }

            // Live HUD updates for DailyOrder & Craving (auto-shifts below ActiveEventPill when an event is running)
            UpdateModeSpecificGameplayHuds(t, udt);

            // New Best badge pulse
            if (newBestBadge != null && newBestBadge.activeSelf)
            {
                float s = 1f + Mathf.Sin(t * 5.5f) * 0.08f;
                newBestBadge.transform.localScale = Vector3.one * s;
            }

            // Heart loss wobble, Hardcore 1-HP heartbeat & Heart heal celebratory pop
            UpdateHeartsAnimation(t, udt);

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

        private void AnimateModeCardsIdle(float t)
        {
            if (modeCards == null) return;
            GameMode selected = GameManager.Instance != null ? GameManager.Instance.CurrentMode : GameMode.DoubleTapSell;

            for (int i = 0; i < modeCards.Length; i++)
            {
                ModeCardBinding card = modeCards[i];
                if (card == null || card.cardRect == null) continue;

                bool isSelected = card.mode == selected;
                float targetScale = isSelected ? (1.055f + Mathf.Sin(t * 4.2f) * 0.02f) : 0.985f;
                card.cardRect.localScale = Vector3.Lerp(card.cardRect.localScale, Vector3.one * targetScale, Time.unscaledDeltaTime * 14f);

                if (card.badgeRoot != null && card.badgeRoot.activeSelf)
                {
                    float badgePulse = 1f + Mathf.Sin(t * 6.5f + i) * 0.075f;
                    card.badgeRoot.transform.localScale = Vector3.one * badgePulse;
                }
            }
        }

        private void UpdateModeSpecificGameplayHuds(float t, float udt)
        {
            var gm = GameManager.Instance;
            bool isGameplayHudVisible = gm != null
                && (gm.CurrentState == GameState.Playing
                    || gm.CurrentState == GameState.Paused
                    || gm.CurrentState == GameState.RevivePrompt
                    || gm.CurrentState == GameState.ReviveCountdown);

            bool eventPillShowing = EventManager.Instance != null && EventManager.Instance.IsEventActive;
            float baseHudY = eventPillShowing ? -328f : -252f;

            // 1. DAILY ORDER HUD Pill
            if (dailyOrderHudRoot != null)
            {
                bool showDailyHud = isGameplayHudVisible && gm.CurrentMode == GameMode.DailyOrder;
                if (dailyOrderHudRoot.gameObject.activeSelf != showDailyHud)
                {
                    dailyOrderHudRoot.gameObject.SetActive(showDailyHud);
                    if (showDailyHud) RefreshDailyOrderHud();
                }

                if (showDailyHud)
                {
                    Vector2 curPos = dailyOrderHudRoot.anchoredPosition;
                    curPos.y = Mathf.Lerp(curPos.y, baseHudY, udt * 14f);
                    dailyOrderHudRoot.anchoredPosition = curPos;

                    if (_dailyHudPunchTimer > 0f)
                    {
                        _dailyHudPunchTimer = Mathf.Max(0f, _dailyHudPunchTimer - udt * 3.8f);
                        float s = 1f + Mathf.Sin(_dailyHudPunchTimer * Mathf.PI) * 0.22f;
                        dailyOrderHudRoot.localScale = Vector3.one * s;
                    }
                    else
                    {
                        dailyOrderHudRoot.localScale = Vector3.one;
                    }
                }
            }

            // 2. CRAVING Target Fruit HUD Card
            if (cravingHudRoot != null)
            {
                bool showCravingHud = isGameplayHudVisible && gm.CurrentMode == GameMode.Craving;
                if (cravingHudRoot.gameObject.activeSelf != showCravingHud)
                {
                    cravingHudRoot.gameObject.SetActive(showCravingHud);
                    if (showCravingHud) RefreshCravingHudVisuals();
                }

                if (showCravingHud && CravingModeController.Instance != null)
                {
                    var craving = CravingModeController.Instance;
                    Vector2 curPos = cravingHudRoot.anchoredPosition;
                    curPos.y = Mathf.Lerp(curPos.y, baseHudY, udt * 14f);
                    cravingHudRoot.anchoredPosition = curPos;

                    if (cravingTimerFillRect != null)
                    {
                        cravingTimerFillRect.anchorMax = new Vector2(craving.NormalizedCycleRemaining, 1f);
                    }

                    Color fruitAccent = CravingModeController.GetFruitAccentColor(craving.CurrentTargetFruit);
                    bool warning = craving.IsWarningBlinking;

                    if (warning)
                    {
                        // Gentle warning blink in the final 2.0s before target switches
                        float blink = 0.36f + 0.64f * (0.5f + 0.5f * Mathf.Sin(t * 18f));
                        if (cravingTargetIcon != null)
                        {
                            Color ic = Color.white;
                            ic.a = blink;
                            cravingTargetIcon.color = ic;
                            float iconWiggle = 1.06f + Mathf.Sin(t * 20f) * 0.08f;
                            cravingTargetIcon.rectTransform.localScale = Vector3.one * iconWiggle;
                        }
                        if (cravingHudGlowFrame != null)
                        {
                            Color fc = Color.Lerp(fruitAccent, Color.white, 0.5f + 0.5f * Mathf.Sin(t * 18f));
                            cravingHudGlowFrame.color = fc;
                        }
                        if (cravingHeaderText != null)
                        {
                            cravingHeaderText.text = "SWITCHING SOON!";
                            cravingHeaderText.color = new Color(1.00f, 0.88f, 0.22f, 1f);
                        }
                    }
                    else
                    {
                        if (cravingTargetIcon != null)
                        {
                            cravingTargetIcon.color = Color.white;
                            float idleBob = 1.0f + Mathf.Sin(t * 5.2f) * 0.05f;
                            cravingTargetIcon.rectTransform.localScale = Vector3.one * idleBob;
                        }
                        if (cravingHudGlowFrame != null)
                        {
                            cravingHudGlowFrame.color = Color.Lerp(fruitAccent, Color.white, 0.22f);
                        }
                        if (cravingHeaderText != null)
                        {
                            cravingHeaderText.text = craving.IsInGracePeriod ? "NEW TARGET!" : "ONLY CATCH";
                            cravingHeaderText.color = new Color(1.00f, 0.94f, 0.68f, 1f);
                        }
                    }

                    if (cravingTimerFillImage != null)
                    {
                        cravingTimerFillImage.color = warning
                            ? new Color(1.00f, 0.42f, 0.16f, 1f)
                            : Color.Lerp(fruitAccent, Color.white, 0.25f);
                    }

                    if (_cravingSwitchPunchTimer > 0f)
                    {
                        _cravingSwitchPunchTimer = Mathf.Max(0f, _cravingSwitchPunchTimer - udt * 3.5f);
                        float s = 1f + Mathf.Sin(_cravingSwitchPunchTimer * Mathf.PI) * 0.34f;
                        cravingHudRoot.localScale = Vector3.one * s;
                    }
                    else
                    {
                        cravingHudRoot.localScale = Vector3.one;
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

        private void UpdateHeartsAnimation(float t, float udt)
        {
            if (heartImages == null) return;

            var gm = GameManager.Instance;
            bool isHardcoreSingleHeart = gm != null
                && gm.CurrentMode == GameMode.Hardcore
                && _lastMaxLives == 1
                && gm.CurrentState == GameState.Playing
                && _lastLives > 0;

            if (_heartShakeTimer > 0f)
            {
                _heartShakeTimer = Mathf.Max(0f, _heartShakeTimer - udt * 5f);
                float wobble = 1f + Mathf.Sin(_heartShakeTimer * Mathf.PI * 2f) * 0.14f;
                for (int i = 0; i < heartImages.Length; i++)
                {
                    if (heartImages[i] != null && heartImages[i].gameObject.activeSelf)
                        heartImages[i].rectTransform.localScale = Vector3.one * wobble;
                }
            }
            else if (_healedHeartPulseTimer > 0f)
            {
                _healedHeartPulseTimer = Mathf.Max(0f, _healedHeartPulseTimer - udt * 2.8f);
                float pop = 1f + Mathf.Sin(_healedHeartPulseTimer * Mathf.PI) * 0.48f;
                for (int i = 0; i < heartImages.Length; i++)
                {
                    if (heartImages[i] == null || !heartImages[i].gameObject.activeSelf) continue;
                    heartImages[i].rectTransform.localScale = (i == _healedHeartPulseIndex)
                        ? Vector3.one * pop
                        : Vector3.one;
                }
            }
            else if (isHardcoreSingleHeart && heartImages.Length > 0 && heartImages[0] != null)
            {
                // Distinct lub-dub life-or-death heartbeat pulse for Hardcore's 1 giant heart!
                float phase = (t * 1.45f) % 1f;
                float beat1 = Mathf.Exp(-Mathf.Pow((phase - 0.12f) / 0.055f, 2f)) * 0.20f;
                float beat2 = Mathf.Exp(-Mathf.Pow((phase - 0.28f) / 0.065f, 2f)) * 0.12f;
                heartImages[0].rectTransform.localScale = Vector3.one * (1f + beat1 + beat2);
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
            float spreadAngle = Mathf.Lerp(-1.35f, 1.35f, total > 1 ? (float)index / (total - 1) : 0.5f) + UnityEngine.Random.Range(-0.25f, 0.25f);
            float scatterRadius = UnityEngine.Random.Range(110f, 220f);
            Vector2 midControl = Vector2.Lerp(startLocal, targetLocal, 0.38f)
                + new Vector2(Mathf.Sin(spreadAngle) * scatterRadius, Mathf.Cos(spreadAngle) * 120f + 90f);

            float duration = UnityEngine.Random.Range(0.36f, 0.50f);
            float elapsed = 0f;
            float spinSpeed = UnityEngine.Random.Range(-420f, 420f);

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
            Vector2 control = Vector2.Lerp(startLocal, targetLocal, 0.5f) + new Vector2(UnityEngine.Random.Range(-140f, 140f), 190f);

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
        // Mode Cards, Daily Order & Craving Handlers
        // ------------------------------------------------------------------
        private void HandleDailyOrderStateChanged()
        {
            _dailyHudPunchTimer = 1f;
            RefreshDailyOrderHud();
            RefreshMenuBestScores();
            RefreshModeCardsVisuals();
        }

        private void HandleDailyOrderCompletedJustNow(DailyOrderSpec spec)
        {
            _dailyHudPunchTimer = 1f;
            RefreshDailyOrderHud();
            RefreshModeCardsVisuals();
        }

        private void HandleCravingTargetChanged(FruitType newTarget, bool isInitial)
        {
            _cravingSwitchPunchTimer = isInitial ? 0.5f : 1.0f;
            RefreshCravingHudVisuals();
        }

        private void RefreshDailyOrderHud()
        {
            var dom = DailyOrderManager.Instance;
            if (dom == null) return;

            if (dailyOrderHudBg != null)
            {
                dailyOrderHudBg.color = dom.IsCompleted
                    ? new Color(0.08f, 0.56f, 0.30f, 0.98f)
                    : new Color(0.08f, 0.11f, 0.18f, 0.96f);
            }
            if (dailyOrderHudText != null)
            {
                dailyOrderHudText.text = dom.GetHudPillText();
                Color bg = dailyOrderHudBg != null ? dailyOrderHudBg.color : new Color(0.08f, 0.11f, 0.18f, 0.96f);
                Color preferred = dom.IsCompleted ? new Color(1.00f, 0.96f, 0.52f, 1f) : Color.white;
                dailyOrderHudText.color = ThemeManager.EnsureReadableTextColor(bg, preferred, ThemeManager.DefaultDarkText, Color.white);
            }
        }

        private void RefreshCravingHudVisuals()
        {
            var craving = CravingModeController.Instance;
            if (craving == null) return;

            FruitType target = craving.CurrentTargetFruit;
            Color accent = CravingModeController.GetFruitAccentColor(target);

            if (cravingTargetIcon != null)
            {
                Sprite sp = craving.GetFruitSprite(target);
                if (sp != null) cravingTargetIcon.sprite = sp;
            }

            if (cravingFruitNameText != null)
            {
                cravingFruitNameText.text = CravingModeController.GetFruitShortName(target);
                cravingFruitNameText.color = Color.Lerp(accent, Color.white, 0.28f);
            }

            if (cravingHudGlowFrame != null)
            {
                cravingHudGlowFrame.color = Color.Lerp(accent, Color.white, 0.20f);
            }

            if (cravingHudBg != null)
            {
                Color deepSurface = new Color(0.07f, 0.08f, 0.14f, 0.96f);
                cravingHudBg.color = Color.Lerp(deepSurface, accent, 0.16f);
            }
        }

        public void OpenDailyRewardPopup()
        {
            var dom = DailyOrderManager.Instance;
            if (dom == null || !dom.CanClaimReward || dailyRewardPopupPanel == null) return;

            if (dailyPopupMissionText != null)
            {
                dailyPopupMissionText.text = dom.GetShortGoalLabel(dom.TargetValue);
            }

            if (dailyPopupCoinsText != null)
            {
                dailyPopupCoinsText.text = $"+{dom.RewardCoins:N0} COINS";
            }

            RefreshDailyPopupAdButton();
            dailyRewardPopupPanel.SetActive(true);
            dailyRewardPopupPanel.transform.SetAsLastSibling();
        }

        public void CloseDailyRewardPopup()
        {
            if (dailyRewardPopupPanel != null)
            {
                dailyRewardPopupPanel.SetActive(false);
            }
        }

        private void RefreshDailyPopupAdButton()
        {
            if (dailyClaim2xAdButton == null) return;
            var dom = DailyOrderManager.Instance;
            bool adReady = AdManager.Instance != null && AdManager.Instance.IsRewardedAdReady();
            dailyClaim2xAdButton.interactable = adReady;

            if (dailyClaim2xLabel != null && dom != null)
            {
                dailyClaim2xLabel.text = $"2X (+{dom.RewardCoins * 2:N0})";
            }
        }

        private void ExecuteDailyClaim(bool doubled)
        {
            var dom = DailyOrderManager.Instance;
            if (dom == null || !dom.CanClaimReward)
            {
                CloseDailyRewardPopup();
                return;
            }

            int awarded = dom.ClaimDailyReward(doubled);
            CloseDailyRewardPopup();
            RefreshMenuBestScores();
            RefreshModeCardsVisuals();

            if (awarded > 0 && hudFxLayer != null && gameObject.activeInHierarchy)
            {
                StartCoroutine(SpawnFlyingCoinsRoutine(Vector3.zero, doubled ? 16 : 10, doubled ? 3 : 2));
            }
        }

        private void OnDailyClaim2xAdClicked()
        {
            var dom = DailyOrderManager.Instance;
            if (dom == null || !dom.CanClaimReward)
            {
                CloseDailyRewardPopup();
                return;
            }

            if (AdManager.Instance == null || !AdManager.Instance.IsRewardedAdReady())
            {
                RefreshDailyPopupAdButton();
                return;
            }

            AdManager.Instance.ShowRewardedAd(
                onRewardEarned: () => ExecuteDailyClaim(true),
                onAdClosed: RefreshDailyPopupAdButton
            );
        }

        private void RefreshMenuBestScores()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            GameMode selected = gm.CurrentMode;
            var dom = DailyOrderManager.Instance;

            if (doubleTapSellBestText != null)
            {
                if (modeCards != null && modeCards.Length > 0)
                {
                    if (selected == GameMode.DailyOrder && dom != null)
                    {
                        if (dom.IsClaimed)
                            doubleTapSellBestText.text = "DONE ✓";
                        else if (dom.IsCompleted)
                            doubleTapSellBestText.text = $"CLAIM +{dom.RewardCoins}";
                        else
                            doubleTapSellBestText.text = $"+{dom.RewardCoins} COINS";
                    }
                    else
                    {
                        doubleTapSellBestText.text = $"BEST {gm.GetBestScore(selected)}";
                    }
                }
                else
                {
                    doubleTapSellBestText.text = $"BEST {gm.GetBestScore(GameMode.DoubleTapSell)}";
                }
            }

            if (playButtonModeTagText != null)
            {
                playButtonModeTagText.text = GameModeInfo.GetDisplayName(selected);
            }

            if (playButton2xBadge != null)
            {
                playButton2xBadge.SetActive(selected == GameMode.Hardcore);
            }

            if (quickPlayBestText != null)
            {
                quickPlayBestText.text = $"BEST {gm.GetBestScore(GameMode.DoubleTapSell)}";
            }

            if (dailyOrderMenuSubText != null && dom != null)
            {
                if (dom.IsClaimed)
                    dailyOrderMenuSubText.text = "CLAIMED";
                else if (dom.IsCompleted)
                    dailyOrderMenuSubText.text = $"CLAIM +{dom.RewardCoins}!";
                else
                    dailyOrderMenuSubText.text = $"{dom.DisplayedProgress}/{dom.TargetValue} • +{dom.RewardCoins}";
            }

            if (dailyOrderMenuBadge != null)
            {
                bool showAlert = dom != null && dom.HasAttentionBadge;
                dailyOrderMenuBadge.SetActive(showAlert);
                if (dailyOrderMenuBadgeText != null && dom != null)
                {
                    dailyOrderMenuBadgeText.text = dom.CanClaimReward ? "CLAIM!" : "!";
                }
            }

            if (timed30sBestText != null)
            {
                timed30sBestText.text = $"BEST {gm.GetBestScore(GameMode.Timed30s)}";
            }

            RefreshModeCardsVisuals();
        }

        private void RefreshModeCardsVisuals()
        {
            var gm = GameManager.Instance;
            GameMode selected = gm != null ? gm.CurrentMode : GameMode.DoubleTapSell;
            var dom = DailyOrderManager.Instance;
            var theme = ThemeManager.Instance != null ? ThemeManager.Instance.CurrentTheme : null;

            Color primaryBg = theme != null ? theme.primaryBgColor : new Color(1.00f, 0.957f, 0.863f, 1f);
            Color inkCol = theme != null ? theme.inkAndSecondaryColor : new Color(0.094f, 0.133f, 0.180f, 1f);
            Color accentCol = theme != null ? theme.accentColor : new Color(1.00f, 0.231f, 0.306f, 1f);
            Color popYellow = theme != null ? theme.secondaryAccentColor : new Color(1.00f, 0.843f, 0.125f, 1f);
            Color textOnPrimary = theme != null ? theme.textOnPrimaryColor : inkCol;
            Color textOnAccent = theme != null ? theme.textOnAccentColor : Color.white;

            if (modeCards != null)
            {
                for (int i = 0; i < modeCards.Length; i++)
                {
                    ModeCardBinding card = modeCards[i];
                    if (card == null) continue;

                    bool isSelected = (card.mode == selected);
                    Color cardBg = isSelected ? accentCol : primaryBg;
                    if (card.backgroundImage != null)
                    {
                        card.backgroundImage.color = cardBg;
                    }
                    if (card.frameImage != null)
                    {
                        card.frameImage.color = isSelected ? popYellow : inkCol;
                    }
                    Color readableOnCard = ThemeManager.EnsureReadableTextColor(
                        cardBg,
                        isSelected ? textOnAccent : textOnPrimary,
                        ThemeManager.DefaultDarkText,
                        Color.white);
                    if (card.titleText != null)
                    {
                        card.titleText.text = GameModeInfo.GetShortCardTitle(card.mode);
                        card.titleText.color = readableOnCard;
                    }

                    if (card.subText != null && gm != null)
                    {
                        if (card.mode == GameMode.DailyOrder && dom != null)
                        {
                            if (dom.IsClaimed)
                                card.subText.text = "CLAIMED ✓";
                            else if (dom.IsCompleted)
                                card.subText.text = $"CLAIM +{dom.RewardCoins}!";
                            else
                                card.subText.text = $"{dom.DisplayedProgress}/{dom.TargetValue} • +{dom.RewardCoins}";
                        }
                        else
                        {
                            card.subText.text = $"BEST {gm.GetBestScore(card.mode)}";
                        }

                        Color subCol = readableOnCard;
                        subCol.a = isSelected ? 0.95f : 0.85f;
                        card.subText.color = subCol;
                    }

                    if (card.badgeRoot != null)
                    {
                        if (card.mode == GameMode.Hardcore)
                        {
                            card.badgeRoot.SetActive(true);
                            if (card.badgeText != null)
                            {
                                card.badgeText.text = "2x COINS";
                                var bImg = card.badgeRoot.GetComponent<UnityEngine.UI.Image>();
                                if (bImg != null) card.badgeText.color = ThemeManager.GetReadableTextColor(bImg.color, ThemeManager.DefaultDarkText, Color.white);
                            }
                        }
                        else if (card.mode == GameMode.DailyOrder)
                        {
                            bool showAlert = dom != null && dom.HasAttentionBadge;
                            card.badgeRoot.SetActive(showAlert);
                            if (card.badgeText != null && dom != null)
                            {
                                card.badgeText.text = dom.CanClaimReward ? "CLAIM!" : "!";
                                var bImg = card.badgeRoot.GetComponent<UnityEngine.UI.Image>();
                                if (bImg != null) card.badgeText.color = ThemeManager.GetReadableTextColor(bImg.color, ThemeManager.DefaultDarkText, Color.white);
                            }
                        }
                        else
                        {
                            card.badgeRoot.SetActive(false);
                        }
                    }
                }
            }

            if (selectedModeInfoText != null)
            {
                if (selected == GameMode.DailyOrder && dom != null)
                {
                    selectedModeInfoText.text = dom.GetMenuSummaryText();
                }
                else
                {
                    selectedModeInfoText.text = $"{GameModeInfo.GetDisplayName(selected)}  —  {GameModeInfo.GetSubtitle(selected)}";
                }
            }

            if (menuClaimDailyButton != null)
            {
                bool showQuickClaim = dom != null && dom.CanClaimReward;
                menuClaimDailyButton.gameObject.SetActive(showQuickClaim);
            }
        }

        private void HandleModeChanged(GameMode mode)
        {
            bool usesLives = GameModeInfo.UsesLives(mode);
            if (heartsContainer != null) heartsContainer.SetActive(usesLives);
            if (timerContainer != null) timerContainer.SetActive(mode == GameMode.Timed30s);
            if (pauseModeTitleText != null) pauseModeTitleText.text = GameModeInfo.GetDisplayName(mode);

            RefreshMenuBestScores();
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
                Color tallyBg = new Color(1.00f, 0.72f, 0.12f, 0.98f);
                if (comboBadgeImage != null) comboBadgeImage.color = tallyBg;
                comboText.color = ThemeManager.GetReadableTextColor(tallyBg, ThemeManager.DefaultDarkText, Color.white);
                return;
            }

            if (gm.CurrentMode == GameMode.Timed30s)
            {
                comboText.text = $"IN BASKET: {gm.BasketFruitCount}";
                Color timedBg = new Color(0.96f, 0.52f, 0.12f, 0.96f);
                if (comboBadgeImage != null) comboBadgeImage.color = timedBg;
                comboText.color = ThemeManager.GetReadableTextColor(timedBg, ThemeManager.DefaultDarkText, Color.white);
            }
            else // All Double-Tap Sell modes: DoubleTapSell, Hardcore, DailyOrder, Craving
            {
                if (gm.BasketFruitCount > 0)
                {
                    float mult = BasketSellController.CalculateBatchMultiplier(gm.BasketFruitCount);
                    comboText.text = $"STACK {gm.BasketFruitCount}  •  {mult:0.0}x SELL!";
                }
                else if (gm.CurrentMode == GameMode.Hardcore)
                {
                    comboText.text = "1 HP HARDCORE  •  2x COINS!";
                }
                else
                {
                    comboText.text = "STACK & 2x TAP ANYWHERE!";
                }

                Color heatBg = GameModeInfo.GetStackHeatColor(gm.BasketFruitCount);
                if (comboBadgeImage != null)
                    comboBadgeImage.color = heatBg;
                comboText.color = ThemeManager.GetReadableTextColor(heatBg, ThemeManager.DefaultDarkText, Color.white);
            }
        }

        private void HandleLivesChanged(int lives, int maxLives)
        {
            if (heartImages == null) return;

            if (lives < _lastLives && maxLives == _lastMaxLives)
            {
                _heartShakeTimer = 1f;
            }
            _lastLives = lives;
            _lastMaxLives = Mathf.Max(1, maxLives);

            bool singleBigHeart = (_lastMaxLives == 1);
            float size = singleBigHeart ? hardcoreSingleHeartSize : normalHeartSize;

            for (int i = 0; i < heartImages.Length; i++)
            {
                if (heartImages[i] == null) continue;

                bool slotVisible = i < _lastMaxLives;
                if (heartImages[i].gameObject.activeSelf != slotVisible)
                {
                    heartImages[i].gameObject.SetActive(slotVisible);
                }
                if (!slotVisible) continue;

                heartImages[i].rectTransform.sizeDelta = new Vector2(size, size);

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

        private IEnumerator AnimateGameOverCoinsRoutine(int targetCoins, bool isHardcore2x)
        {
            if (gameOverCoinsEarnedText == null) yield break;

            string suffix = isHardcore2x ? " COINS (2X!)" : " COINS";
            if (targetCoins <= 0)
            {
                gameOverCoinsEarnedText.text = "+0" + suffix;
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
                gameOverCoinsEarnedText.text = $"+{current:N0}{suffix}";
                float s = 1f + Mathf.Sin(u * Mathf.PI) * 0.18f;
                gameOverCoinsEarnedText.rectTransform.localScale = Vector3.one * s;
                yield return null;
            }

            gameOverCoinsEarnedText.text = $"+{targetCoins:N0}{suffix}";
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

            if (!IsGameplayHudState(state))
            {
                if (dailyOrderHudRoot != null) dailyOrderHudRoot.gameObject.SetActive(false);
                if (cravingHudRoot != null) cravingHudRoot.gameObject.SetActive(false);
            }

            if (state == GameState.Starting || state == GameState.Playing)
            {
                CloseDailyRewardPopup();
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
                    bool isHardcore = gm.CurrentMode == GameMode.Hardcore;
                    if (gameOverModeBadgeText != null)
                        gameOverModeBadgeText.text = GameModeInfo.GetDisplayName(gm.CurrentMode);
                    if (finalScoreText != null)
                        finalScoreText.text = gm.Score.ToString();
                    if (gameOverBestScoreText != null)
                        gameOverBestScoreText.text = $"BEST: {gm.HighScore}";
                    if (newBestBadge != null)
                        newBestBadge.SetActive(gm.IsNewBest && gm.Score > 0);
                    if (gameOverHardcore2xBadge != null)
                        gameOverHardcore2xBadge.SetActive(isHardcore);

                    if (gameOverCoinsRow != null)
                        gameOverCoinsRow.SetActive(true);

                    if (_coinsTallyCoroutine != null) StopCoroutine(_coinsTallyCoroutine);
                    if (gameObject.activeInHierarchy)
                        _coinsTallyCoroutine = StartCoroutine(AnimateGameOverCoinsRoutine(gm.LastRunCoinsEarned, isHardcore));
                    else if (gameOverCoinsEarnedText != null)
                        gameOverCoinsEarnedText.text = $"+{gm.LastRunCoinsEarned:N0}" + (isHardcore ? " COINS (2X!)" : " COINS");

                    // Automatically open celebratory Daily Order Claim Popup if completed and unclaimed!
                    if (gm.CurrentMode == GameMode.DailyOrder
                        && DailyOrderManager.Instance != null
                        && DailyOrderManager.Instance.CanClaimReward)
                    {
                        OpenDailyRewardPopup();
                    }
                }
            }

            UpdateModeStatusBadge();
        }

        private static bool IsGameplayHudState(GameState state)
        {
            return state == GameState.Playing
                || state == GameState.Paused
                || state == GameState.RevivePrompt
                || state == GameState.ReviveCountdown;
        }
    }
}
