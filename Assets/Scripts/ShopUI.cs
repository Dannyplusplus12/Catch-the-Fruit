using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatchTheFruit
{
    /// <summary>
    /// Neo-Pop Sticker Bomb Upgrade Shop & Theme Switcher.
    /// Each skill strip directly renders the exact real event basket sprite used in gameplay
    /// (NO fake composite previews, NO flavor descriptions, NO rounded-rect soup, NO duplicate coin counter).
    /// </summary>
    public class ShopUI : MonoBehaviour
    {
        [Serializable]
        public class UpgradeCardBinding
        {
            public UpgradeType upgradeType;
            public RectTransform cardRoot;
            public Image cardBackground;
            public Image skillBasketImage;
            public TMP_Text titleText;
            public TMP_Text levelText;
            public TMP_Text durationInfoText;
            public RectTransform[] tickSegments;
            public Image[] tickFills;
            public Button buyButton;
            public Image buyButtonBg;
            public Shadow buyButtonShadow;
            public TMP_Text actionLabelText;
            public GameObject priceRowObject;
            public TMP_Text costText;
            public TMP_Text maxLabelText;
            public Color accentColor = Color.white;
        }

        [Serializable]
        public class ThemeButtonBinding
        {
            public int themeIndex;
            public Button button;
            public Image background;
            public TMP_Text label;
            public Image borderFrame;
        }

        [Header("Single Persistent Coin Sticker (MainMenu / Shop / GameOver)")]
        [SerializeField] private GameObject coinHudRoot;
        [SerializeField] private RectTransform coinPillRect;
        [SerializeField] private TMP_Text coinCountText;
        [SerializeField] private Button openTopUpButton;

        [Header("Upgrade Shop Overlay (Diagonal Full-Width Strips)")]
        [SerializeField] private GameObject shopModalPanel;
        [SerializeField] private Button closeShopButton;
        [SerializeField] private UpgradeCardBinding[] upgradeCards;

        [Header("Multi-Theme Switcher Bar")]
        [SerializeField] private ThemeButtonBinding[] themeButtons;

        [Header("Real Gameplay Event Basket Sprites")]
        [SerializeField] private Sprite miniBasketSprite;
        [SerializeField] private Sprite megaBasketSprite;
        [SerializeField] private Sprite magnetBasketSprite;
        [SerializeField] private Sprite goldBasketSprite;
        [SerializeField] private Sprite feastBasketSprite;

        [Header("Debug Controls")]
        [SerializeField] private bool showDebugButtons = true;
        [SerializeField] private Button debugAddCoinsButton;
        [SerializeField] private int debugAddCoinsAmount = 1000;

        [Header("Coin Packs / IAP Mock Popup")]
        [SerializeField] private GameObject coinPacksModalPanel;
        [SerializeField] private Button closeCoinPacksButton;
        [SerializeField] private Button pack500Button;
        [SerializeField] private Button pack2000Button;
        [SerializeField] private Button pack5000Button;
        [SerializeField] private Button freeAdCoinsButton;
        [SerializeField] private TMP_Text iapToastText;

        private bool _subscribed;
        private bool _subscribedAds;
        private int _displayedCoins;
        private float _coinPunchTimer;
        private Coroutine _toastRoutine;

        private static readonly Color AffordableGreen = new Color(0.11f, 0.78f, 0.38f, 1f);
        private static readonly Color UnlockAmber = new Color(1.00f, 0.62f, 0.08f, 1f);
        private static readonly Color UnaffordableSlate = new Color(0.36f, 0.39f, 0.45f, 1f);
        private static readonly Color MaxedGold = new Color(1.00f, 0.80f, 0.12f, 1f);

        private void Awake()
        {
            WireBaseButtons();
            SyncDebugVisibility();
            if (shopModalPanel != null) shopModalPanel.SetActive(false);
            if (coinPacksModalPanel != null) coinPacksModalPanel.SetActive(false);
            if (iapToastText != null) iapToastText.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            TrySubscribe();
            ThemeManager.OnThemeChanged += HandleThemeChanged;
            SyncDebugVisibility();
        }

        private void OnDisable()
        {
            ThemeManager.OnThemeChanged -= HandleThemeChanged;
        }

        private void Start()
        {
            ApplyRealBasketSprites();
            EnsureThemeButtonsSynced();
            TrySubscribe();
            RefreshAll();
        }

        private void OnValidate()
        {
            SyncDebugVisibility();
        }

        private void OnDestroy()
        {
            if (_subscribedAds && AdManager.Instance != null)
            {
                AdManager.Instance.OnAdReadinessChanged -= RefreshFreeAdCoinsButton;
                _subscribedAds = false;
            }
            if (!_subscribed) return;
            if (EconomyManager.Instance != null)
            {
                EconomyManager.Instance.OnCoinsChanged -= HandleCoinsChanged;
                EconomyManager.Instance.OnUpgradesChanged -= HandleUpgradesChanged;
            }
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameStateChanged -= HandleGameStateChanged;
            }
            if (IAPManager.Instance != null)
            {
                IAPManager.Instance.OnCoinsGrantedCelebration -= HandleCoinsGranted;
            }
        }

        private void WireBaseButtons()
        {
            if (openTopUpButton != null) openTopUpButton.onClick.AddListener(OpenCoinPacks);
            if (closeShopButton != null) closeShopButton.onClick.AddListener(CloseUpgradeShop);
            if (closeCoinPacksButton != null) closeCoinPacksButton.onClick.AddListener(CloseCoinPacks);
            if (debugAddCoinsButton != null) debugAddCoinsButton.onClick.AddListener(OnDebugAddCoinsClicked);

            if (pack500Button != null) pack500Button.onClick.AddListener(() => OnCoinPackClicked(0));
            if (pack2000Button != null) pack2000Button.onClick.AddListener(() => OnCoinPackClicked(1));
            if (pack5000Button != null) pack5000Button.onClick.AddListener(() => OnCoinPackClicked(2));
            if (freeAdCoinsButton != null) freeAdCoinsButton.onClick.AddListener(OnFreeAdCoinsClicked);

            WireCardButtons();
            WireThemeButtons();
        }

        private void WireCardButtons()
        {
            if (upgradeCards == null) return;
            for (int i = 0; i < upgradeCards.Length; i++)
            {
                int idx = i;
                var card = upgradeCards[idx];
                if (card != null && card.buyButton != null)
                {
                    card.buyButton.onClick.RemoveAllListeners();
                    card.buyButton.onClick.AddListener(() => OnUpgradeBuyClicked(idx));
                }
            }
        }

        private void WireThemeButtons()
        {
            if (themeButtons == null) return;
            for (int i = 0; i < themeButtons.Length; i++)
            {
                var tb = themeButtons[i];
                if (tb == null || tb.button == null) continue;
                int targetIndex = tb.themeIndex;
                tb.button.onClick.RemoveAllListeners();
                tb.button.onClick.AddListener(() =>
                {
                    ThemeManager.Instance?.ApplyTheme(targetIndex, save: true);
                    AudioManager.Instance?.PlayStickerTap();
                    AudioManager.Instance?.PreviewThemeFromShop(ThemeManager.Instance?.CurrentTheme);
                });
            }
        }

        private void SyncDebugVisibility()
        {
            if (debugAddCoinsButton != null)
            {
                debugAddCoinsButton.gameObject.SetActive(showDebugButtons);
            }
        }

        private void TrySubscribe()
        {
            if (!_subscribedAds && AdManager.Instance != null)
            {
                AdManager.Instance.OnAdReadinessChanged += RefreshFreeAdCoinsButton;
                _subscribedAds = true;
            }

            if (_subscribed) return;
            if (EconomyManager.Instance == null) return;

            EconomyManager.Instance.OnCoinsChanged += HandleCoinsChanged;
            EconomyManager.Instance.OnUpgradesChanged += HandleUpgradesChanged;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameStateChanged += HandleGameStateChanged;
            }
            if (IAPManager.Instance != null)
            {
                IAPManager.Instance.OnCoinsGrantedCelebration += HandleCoinsGranted;
            }

            _subscribed = true;
            _displayedCoins = EconomyManager.Instance.Coins;
        }

        private void ApplyRealBasketSprites()
        {
            if (upgradeCards == null) return;
            for (int i = 0; i < upgradeCards.Length; i++)
            {
                var card = upgradeCards[i];
                if (card == null || card.skillBasketImage == null) continue;
                Sprite realSprite = GetRealEventBasketSprite(card.upgradeType);
                if (realSprite != null)
                {
                    card.skillBasketImage.sprite = realSprite;
                    card.skillBasketImage.preserveAspect = true;
                }
            }
        }

        private Sprite GetRealEventBasketSprite(UpgradeType type)
        {
            switch (type)
            {
                case UpgradeType.MiniSwarm: return miniBasketSprite;
                case UpgradeType.MegaFrenzy: return megaBasketSprite;
                case UpgradeType.MagnetVortex: return magnetBasketSprite;
                case UpgradeType.Gold: return goldBasketSprite;
                case UpgradeType.Feast: return feastBasketSprite;
                default: return null;
            }
        }

        // ------------------------------------------------------------------
        // Modal Lifecycle & Animations
        // ------------------------------------------------------------------
        private void Update()
        {
            if (_coinPunchTimer > 0f)
            {
                _coinPunchTimer = Mathf.Max(0f, _coinPunchTimer - Time.unscaledDeltaTime * 4.5f);
                float s = 1f + Mathf.Sin(_coinPunchTimer * Mathf.PI) * 0.20f;
                if (coinPillRect != null) coinPillRect.localScale = Vector3.one * s;
            }
            else
            {
                if (coinPillRect != null && coinPillRect.localScale != Vector3.one)
                    coinPillRect.localScale = Vector3.one;
            }
        }

        private void EnsureThemeButtonsSynced()
        {
            var tm = ThemeManager.Instance;
            if (tm == null || tm.Themes == null || tm.Themes.Length == 0) return;
            if (themeButtons == null || themeButtons.Length == 0) return;

            int desiredCount = tm.Themes.Length;
            if (themeButtons.Length >= desiredCount) return;

            ThemeButtonBinding template = themeButtons[0];
            if (template == null || template.button == null) return;
            Transform parent = template.button.transform.parent;
            if (parent == null) return;

            var list = new System.Collections.Generic.List<ThemeButtonBinding>(themeButtons);
            bool hasLayout = parent.GetComponent<HorizontalOrVerticalLayoutGroup>() != null;

            for (int i = list.Count; i < desiredCount; i++)
            {
                string lbl = tm.Themes[i] != null ? tm.Themes[i].shortTabLabel : $"THEME_{i}";
                GameObject clone = Instantiate(template.button.gameObject, parent);
                clone.name = $"ThemeBtn_{lbl}";
                var btn = clone.GetComponent<Button>();
                var bg = clone.GetComponent<Image>();
                var tmp = clone.GetComponentInChildren<TMP_Text>(true);
                var frame = clone.transform.Find("InkFrame")?.GetComponent<Image>();
                if (tmp != null) tmp.text = lbl;

                list.Add(new ThemeButtonBinding
                {
                    themeIndex = i,
                    button = btn,
                    background = bg,
                    label = tmp,
                    borderFrame = frame
                });
            }

            if (!hasLayout)
            {
                float containerWidth = 960f;
                if (parent is RectTransform prt && prt.rect.width > 100f) containerWidth = prt.rect.width;
                float gap = 12f;
                float chipW = Mathf.Clamp((containerWidth - gap * (desiredCount - 1)) / desiredCount, 110f, 286f);
                float totalW = chipW * desiredCount + gap * (desiredCount - 1);
                float startX = -totalW * 0.5f + chipW * 0.5f;

                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i]?.button == null) continue;
                    var rt = list[i].button.GetComponent<RectTransform>();
                    if (rt == null) continue;
                    rt.sizeDelta = new Vector2(chipW, rt.sizeDelta.y);
                    rt.anchoredPosition = new Vector2(startX + i * (chipW + gap), rt.anchoredPosition.y);
                }
            }

            themeButtons = list.ToArray();
            WireThemeButtons();
        }

        public void OpenUpgradeShop()
        {
            ApplyRealBasketSprites();
            EnsureThemeButtonsSynced();
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayStickerTap();
                AudioManager.Instance.SetShopOpen(true);
            }
            if (shopModalPanel != null)
            {
                shopModalPanel.SetActive(true);
                shopModalPanel.transform.SetAsLastSibling();
            }
            // Keep the single persistent coin sticker above the shop overlay
            if (coinHudRoot != null)
            {
                coinHudRoot.SetActive(true);
                coinHudRoot.transform.SetAsLastSibling();
            }
            RefreshAll();
        }

        public void CloseUpgradeShop()
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayButtonClick();
                AudioManager.Instance.SetShopOpen(false);
            }
            if (shopModalPanel != null) shopModalPanel.SetActive(false);
        }

        public void OpenCoinPacks()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayButtonClick();
            if (coinPacksModalPanel != null)
            {
                coinPacksModalPanel.SetActive(true);
                coinPacksModalPanel.transform.SetAsLastSibling();
            }
            if (coinHudRoot != null)
            {
                coinHudRoot.transform.SetAsLastSibling();
            }
            RefreshCoinLabels();
            RefreshFreeAdCoinsButton();
        }

        public void CloseCoinPacks()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayButtonClick();
            if (coinPacksModalPanel != null) coinPacksModalPanel.SetActive(false);
        }

        public void CloseAllModals()
        {
            if (shopModalPanel != null) shopModalPanel.SetActive(false);
            if (coinPacksModalPanel != null) coinPacksModalPanel.SetActive(false);
            if (AudioManager.Instance != null) AudioManager.Instance.SetShopOpen(false);
        }

        private void HandleGameStateChanged(GameState state)
        {
            bool showCoinHud = (state == GameState.MainMenu || state == GameState.GameOver);
            if (coinHudRoot != null)
            {
                coinHudRoot.SetActive(showCoinHud);
            }

            if (state == GameState.Starting || state == GameState.Playing || state == GameState.RevivePrompt || state == GameState.ReviveCountdown)
            {
                CloseAllModals();
            }
            else
            {
                RefreshAll();
            }
        }

        private void HandleThemeChanged(ThemeDefinition theme)
        {
            RefreshThemeButtons();
            RefreshUpgradeCards();
        }

        private void HandleCoinsChanged(int newTotal, int delta)
        {
            _displayedCoins = newTotal;
            if (delta > 0)
            {
                _coinPunchTimer = 1f;
            }
            RefreshAll();
        }

        private void HandleUpgradesChanged()
        {
            RefreshAll();
        }

        private void HandleCoinsGranted(string productId, int coinsGranted)
        {
            if (iapToastText == null || !gameObject.activeInHierarchy) return;
            if (_toastRoutine != null) StopCoroutine(_toastRoutine);
            _toastRoutine = StartCoroutine(ShowToastRoutine($"+{coinsGranted:N0} COINS"));
        }

        private IEnumerator ShowToastRoutine(string message)
        {
            iapToastText.gameObject.SetActive(true);
            iapToastText.text = message;
            iapToastText.rectTransform.localScale = Vector3.one * 0.7f;

            float t = 0f;
            while (t < 0.22f)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / 0.22f);
                iapToastText.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.7f, 1.12f, u);
                yield return null;
            }
            iapToastText.rectTransform.localScale = Vector3.one;

            yield return new WaitForSecondsRealtime(1.6f);
            iapToastText.gameObject.SetActive(false);
            _toastRoutine = null;
        }

        private void OnDebugAddCoinsClicked()
        {
            if (EconomyManager.Instance == null) return;

            EconomyManager.Instance.AddCoins(debugAddCoinsAmount);
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayCoinChime();
            }

            if (debugAddCoinsButton != null && gameObject.activeInHierarchy)
            {
                StartCoroutine(PunchRectRoutine(debugAddCoinsButton.GetComponent<RectTransform>(), 0.14f, 0.18f));
            }

            RefreshAll();
        }

        private void OnUpgradeBuyClicked(int cardIndex)
        {
            if (upgradeCards == null || cardIndex < 0 || cardIndex >= upgradeCards.Length) return;
            var eco = EconomyManager.Instance;
            if (eco == null) return;

            UpgradeCardBinding card = upgradeCards[cardIndex];
            if (card == null) return;

            if (eco.TryPurchaseUpgrade(card.upgradeType, out bool wasUnlock))
            {
                int newLevel = eco.GetUpgradeLevel(card.upgradeType);
                int newlyFilledIdx = newLevel - 1;

                RefreshAll();

                if (gameObject.activeInHierarchy)
                {
                    if (card.cardRoot != null)
                    {
                        StartCoroutine(PunchRectRoutine(card.cardRoot, wasUnlock ? 0.06f : 0.04f, wasUnlock ? 0.24f : 0.18f));
                    }
                    StartCoroutine(PopTickRoutine(card, newlyFilledIdx, wasUnlock));
                }
            }
            else
            {
                if (AudioManager.Instance != null) AudioManager.Instance.PlayEmptyThud();
                if (!eco.IsUpgradeMaxed(card.upgradeType))
                {
                    OpenCoinPacks();
                }
            }
        }

        private IEnumerator PunchRectRoutine(RectTransform rt, float amplitude, float duration)
        {
            if (rt == null) yield break;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                float s = 1f + Mathf.Sin(u * Mathf.PI) * amplitude;
                rt.localScale = Vector3.one * s;
                yield return null;
            }
            rt.localScale = Vector3.one;
        }

        private IEnumerator PopTickRoutine(UpgradeCardBinding card, int tickIndex, bool isUnlock)
        {
            if (card == null || card.tickSegments == null || tickIndex < 0 || tickIndex >= card.tickSegments.Length)
                yield break;

            RectTransform tickRt = card.tickSegments[tickIndex];
            Image tickFill = (card.tickFills != null && tickIndex < card.tickFills.Length)
                ? card.tickFills[tickIndex]
                : null;

            if (tickRt == null) yield break;

            Color targetFill = card.accentColor;
            float duration = isUnlock ? 0.30f : 0.22f;
            float peakScale = isUnlock ? 1.48f : 1.36f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                float scale = u < 0.4f
                    ? Mathf.Lerp(1f, peakScale, u / 0.4f)
                    : Mathf.Lerp(peakScale, 1f, (u - 0.4f) / 0.6f);
                tickRt.localScale = Vector3.one * scale;
                if (tickFill != null)
                {
                    tickFill.color = Color.Lerp(Color.white, targetFill, u);
                }
                yield return null;
            }

            tickRt.localScale = Vector3.one;
            if (tickFill != null) tickFill.color = targetFill;
        }

        private void OnCoinPackClicked(int packIndex)
        {
            if (IAPManager.Instance == null) return;
            IAPManager.Instance.PurchaseCoinPack(packIndex);
        }

        private void OnFreeAdCoinsClicked()
        {
            if (IAPManager.Instance == null) return;
            if (AdManager.Instance == null || !AdManager.Instance.IsRewardedAdReady())
            {
                RefreshFreeAdCoinsButton();
                if (iapToastText != null && gameObject.activeInHierarchy)
                {
                    if (_toastRoutine != null) StopCoroutine(_toastRoutine);
                    _toastRoutine = StartCoroutine(ShowToastRoutine("AD LOADING..."));
                }
                return;
            }
            IAPManager.Instance.WatchAdForFreeCoins((earned, _) => RefreshFreeAdCoinsButton());
        }

        private void RefreshFreeAdCoinsButton()
        {
            if (freeAdCoinsButton == null) return;
            freeAdCoinsButton.interactable = AdManager.Instance != null && AdManager.Instance.IsRewardedAdReady();
        }

        public void RefreshAll()
        {
            SyncDebugVisibility();
            RefreshCoinLabels();
            RefreshThemeButtons();
            RefreshUpgradeCards();
            RefreshFreeAdCoinsButton();
        }

        private void RefreshCoinLabels()
        {
            int coins = EconomyManager.Instance != null ? EconomyManager.Instance.Coins : _displayedCoins;
            if (coinCountText != null) coinCountText.text = coins.ToString("N0");
        }

        private void RefreshThemeButtons()
        {
            if (themeButtons == null) return;
            var tm = ThemeManager.Instance;
            int activeIdx = tm != null ? tm.CurrentIndex : 0;
            ThemeDefinition activeTheme = tm != null ? tm.CurrentTheme : null;

            Color inkCol = activeTheme != null ? activeTheme.inkAndSecondaryColor : new Color(0.094f, 0.133f, 0.180f, 1f);
            Color primaryCol = activeTheme != null ? activeTheme.primaryBgColor : new Color(1f, 0.957f, 0.863f, 1f);
            Color accentCol = activeTheme != null ? activeTheme.accentColor : new Color(1f, 0.23f, 0.31f, 1f);
            Color textOnPrimary = activeTheme != null ? activeTheme.textOnPrimaryColor : inkCol;
            Color textOnAccent = activeTheme != null ? activeTheme.textOnAccentColor : Color.white;

            for (int i = 0; i < themeButtons.Length; i++)
            {
                var tb = themeButtons[i];
                if (tb == null) continue;
                bool isActive = tb.themeIndex == activeIdx;

                if (tb.background != null)
                    tb.background.color = isActive ? accentCol : primaryCol;
                if (tb.label != null)
                {
                    tb.label.enableAutoSizing = true;
                    tb.label.fontSizeMin = 18f;
                    tb.label.fontSizeMax = 28f;
                    tb.label.color = isActive ? textOnAccent : textOnPrimary;
                    if (tm != null && tm.Themes != null && tb.themeIndex >= 0 && tb.themeIndex < tm.Themes.Length && tm.Themes[tb.themeIndex] != null)
                    {
                        tb.label.text = tm.Themes[tb.themeIndex].shortTabLabel;
                    }
                }
                if (tb.borderFrame != null)
                    tb.borderFrame.color = inkCol;
            }

            // Keep the active theme chip scrolled cleanly into view inside the horizontal ScrollRect
            if (themeButtons.Length > 1 && themeButtons[0] != null && themeButtons[0].button != null)
            {
                var scroll = themeButtons[0].button.GetComponentInParent<ScrollRect>();
                if (scroll != null && scroll.content != null && scroll.viewport != null)
                {
                    LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
                    if (scroll.content.rect.width > scroll.viewport.rect.width + 1f)
                    {
                        int clampedIdx = Mathf.Clamp(activeIdx, 0, themeButtons.Length - 1);
                        scroll.horizontalNormalizedPosition = Mathf.Clamp01((float)clampedIdx / (themeButtons.Length - 1));
                    }
                }
            }
        }

        private void RefreshUpgradeCards()
        {
            var eco = EconomyManager.Instance;
            if (eco == null || upgradeCards == null) return;

            int maxLv = eco.MaxUpgradeLevel;
            var em = EventManager.Instance;
            var theme = ThemeManager.Instance != null ? ThemeManager.Instance.CurrentTheme : null;

            Color stripUnlockedBg = theme != null ? theme.primaryBgColor : new Color(1f, 0.957f, 0.863f, 1f);
            Color stripLockedBg = Color.Lerp(stripUnlockedBg, new Color(0.45f, 0.48f, 0.54f, 1f), 0.38f);
            Color inkCol = theme != null ? theme.inkAndSecondaryColor : new Color(0.094f, 0.133f, 0.180f, 1f);
            Color textOnPrimary = theme != null ? theme.textOnPrimaryColor : inkCol;
            Color emptyTickCol = new Color(inkCol.r, inkCol.g, inkCol.b, 0.22f);

            for (int i = 0; i < upgradeCards.Length; i++)
            {
                UpgradeCardBinding card = upgradeCards[i];
                if (card == null) continue;

                int lv = eco.GetUpgradeLevel(card.upgradeType);
                bool locked = (lv <= 0);
                bool maxed = eco.IsUpgradeMaxed(card.upgradeType);
                bool canAfford = eco.CanAffordUpgrade(card.upgradeType);
                int cost = eco.GetUpgradeCost(card.upgradeType);
                EventType evType = EconomyManager.UpgradeToEventType(card.upgradeType);

                // Strip surface & basket image (real gameplay sprite, slightly dimmed when locked)
                if (card.cardBackground != null)
                {
                    card.cardBackground.color = locked ? stripLockedBg : stripUnlockedBg;
                }

                if (card.skillBasketImage != null)
                {
                    Sprite realSp = GetRealEventBasketSprite(card.upgradeType);
                    if (realSp != null) card.skillBasketImage.sprite = realSp;
                    card.skillBasketImage.color = locked ? new Color(0.68f, 0.70f, 0.76f, 0.90f) : Color.white;
                }

                // Bold ink Title (high contrast on light/dark strip surface)
                if (card.titleText != null)
                {
                    card.titleText.text = EconomyManager.GetSkillShortName(card.upgradeType);
                    card.titleText.color = locked ? Color.Lerp(textOnPrimary, Color.gray, 0.45f) : textOnPrimary;
                }

                // Level & Duration compact readout
                if (card.levelText != null)
                {
                    card.levelText.text = locked ? "LOCKED" : $"LV {lv}/{maxLv}";
                    card.levelText.color = locked ? new Color(textOnPrimary.r, textOnPrimary.g, textOnPrimary.b, 0.72f) : card.accentColor;
                }

                if (card.durationInfoText != null && em != null)
                {
                    if (locked)
                    {
                        float d1 = em.GetEventDurationForLevel(evType, 1);
                        card.durationInfoText.text = $"{d1:0.0}s";
                        card.durationInfoText.color = new Color(textOnPrimary.r, textOnPrimary.g, textOnPrimary.b, 0.70f);
                    }
                    else if (maxed)
                    {
                        float dMax = em.GetEventDurationForLevel(evType, maxLv);
                        card.durationInfoText.text = $"{dMax:0.0}s MAX";
                        card.durationInfoText.color = textOnPrimary;
                    }
                    else
                    {
                        float dCur = em.GetEventDurationForLevel(evType, lv);
                        float dNext = em.GetEventDurationForLevel(evType, lv + 1);
                        card.durationInfoText.text = $"{dCur:0.0}s > {dNext:0.0}s";
                        card.durationInfoText.color = textOnPrimary;
                    }
                }

                // 5 Slanted Ticks
                if (card.tickFills != null)
                {
                    for (int p = 0; p < card.tickFills.Length; p++)
                    {
                        if (card.tickFills[p] == null) continue;
                        bool filled = !locked && p < lv;
                        card.tickFills[p].color = filled ? card.accentColor : emptyTickCol;
                    }
                }

                // Action Button (UNLOCK + price / price / MAX)
                if (card.actionLabelText != null)
                {
                    card.actionLabelText.gameObject.SetActive(!maxed);
                    if (!maxed)
                    {
                        card.actionLabelText.text = locked ? "UNLOCK" : "UP";
                        card.actionLabelText.color = Color.white;
                    }
                }

                if (card.priceRowObject != null)
                {
                    card.priceRowObject.SetActive(!maxed);
                }

                if (card.costText != null && !maxed)
                {
                    card.costText.text = cost.ToString("N0");
                    card.costText.color = Color.white;
                }

                if (card.maxLabelText != null)
                {
                    card.maxLabelText.gameObject.SetActive(maxed);
                    card.maxLabelText.text = "MAX";
                    card.maxLabelText.color = inkCol;
                }

                if (card.buyButton != null)
                {
                    card.buyButton.interactable = !maxed;
                }

                if (card.buyButtonBg != null)
                {
                    if (maxed)
                        card.buyButtonBg.color = MaxedGold;
                    else if (locked)
                        card.buyButtonBg.color = canAfford ? UnlockAmber : UnaffordableSlate;
                    else
                        card.buyButtonBg.color = canAfford ? AffordableGreen : UnaffordableSlate;
                }

                if (card.buyButtonShadow != null)
                {
                    card.buyButtonShadow.effectColor = theme != null ? theme.shadowColor : inkCol;
                }
            }
        }
    }
}
