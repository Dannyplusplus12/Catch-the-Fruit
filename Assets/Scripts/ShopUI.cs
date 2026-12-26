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
            [Header("Optional Lock / Trial Indicators")]
            public GameObject lockIndicator;
            public GameObject trialBadge;
        }

        public enum ShopSectionTab
        {
            Upgrades = 0,
            Packs = 1,
            Gacha = 2
        }

        [Serializable]
        public class SingleSkinItemBinding
        {
            public SkinItemDefinition item;
            public GameObject root;
            public Image icon;
            public TMP_Text nameText;
            public TMP_Text priceText;
            public Button buyButton;
            public Image buyButtonBg;
            public TMP_Text statusText;
            public Button previewButton;
        }

        [Serializable]
        public class ThemePackCardBinding
        {
            public ThemePackDefinition pack;
            public GameObject root;
            public TMP_Text titleText;
            public TMP_Text badgeText;
            [Tooltip("Anchor total price shown with strikethrough (e.g. $4.46).")]
            public TMP_Text anchorTotalText;
            public TMP_Text bundlePriceText;
            public Button buyBundleButton;
            public TMP_Text buyBundleLabel;
            public Button tryAdButton;
            public TMP_Text tryAdLabel;
            public Button toggleItemsButton;
            public GameObject singleItemsContainer;
            public SingleSkinItemBinding[] singleItemBindings;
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
        [SerializeField] private GameObject themeSwitcherRow;
        [SerializeField] private ThemeButtonBinding[] themeButtons;

        [Header("Shop Backdrop Cleanliness")]
        [SerializeField] private GameObject mainMenuPanelToHide;
        [Range(0.75f, 0.98f)] [SerializeField] private float shopBackdropOpacity = 0.90f;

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

        [Header("Shop Section Tabs (Optional — Keeps Existing Shop Intact If Unassigned)")]
        [SerializeField] private Button upgradesTabButton;
        [SerializeField] private Button packsTabButton;
        [SerializeField] private Button gachaTabButton;
        [SerializeField] private Image upgradesTabBg;
        [SerializeField] private Image packsTabBg;
        [SerializeField] private Image gachaTabBg;
        [SerializeField] private GameObject upgradesSectionRoot;
        [SerializeField] private GameObject packsSectionRoot;
        [SerializeField] private GameObject gachaSectionRoot;
        [SerializeField] private TMP_Text shopToastText;

        [Header("Purchase Confirmation Popup")]
        [SerializeField] private GameObject confirmModalPanel;
        [SerializeField] private Image confirmPreviewIcon;
        [SerializeField] private TMP_Text confirmTitleText;
        [SerializeField] private TMP_Text confirmSubtitleText;
        [SerializeField] private TMP_Text confirmPriceText;
        [SerializeField] private Button confirmBuyButton;
        [SerializeField] private Button confirmCancelButton;

        [Header("Insufficient Coins Popup (Gacha)")]
        [SerializeField] private GameObject noCoinsModalPanel;
        [SerializeField] private TMP_Text noCoinsTitleText;
        [SerializeField] private Button noCoinsWatchAdButton;
        [SerializeField] private Button noCoinsOpenShopButton;
        [SerializeField] private Button noCoinsCloseButton;

        [Header("Skin Preview Popup")]
        [SerializeField] private SkinPreviewController skinPreviewController;

        [Header("Starter Pack Banner (Auto-hides After Purchase)")]
        [SerializeField] private GameObject starterPackBannerRoot;
        [SerializeField] private ThemePackDefinition starterPackOverride;
        [SerializeField] private TMP_Text starterPackTitleText;
        [SerializeField] private TMP_Text starterPackPriceText;
        [SerializeField] private TMP_Text starterPackBadgeText;
        [SerializeField] private Button starterPackBuyButton;

        [Header("Theme Packs Section")]
        [SerializeField] private ThemePackCardBinding[] themePackCards;

        [Header("Coin Gacha Section (Coin-Only, Published Rates + 10-Pull Pity)")]
        [SerializeField] private GachaRevealAnimator gachaRevealAnimator;
        [SerializeField] private Button gachaPullButton;
        [SerializeField] private TMP_Text gachaPullCostText;
        [SerializeField] private TMP_Text gachaPityText;
        [SerializeField] private Image[] gachaPityTicks;
        [SerializeField] private Button gachaRatesInfoButton;
        [SerializeField] private GameObject gachaRatesPanel;
        [SerializeField] private Button gachaRatesCloseButton;
        [SerializeField] private TMP_Text gachaRatesText;
        [SerializeField] private GameObject gachaResultPanel;
        [SerializeField] private Image gachaResultIcon;
        [SerializeField] private TMP_Text gachaResultTitleText;
        [SerializeField] private TMP_Text gachaResultDetailText;
        [SerializeField] private Button gachaResultEquipButton;
        [SerializeField] private Button gachaResultOkButton;

        private bool _subscribed;
        private bool _subscribedAds;
        private bool _subscribedSkins;
        private bool _subscribedGacha;
        private ShopSectionTab _currentTab = ShopSectionTab.Upgrades;
        private int _displayedCoins;
        private float _coinPunchTimer;
        private Coroutine _toastRoutine;
        private Action _pendingConfirmAction;
        private SkinItemDefinition _lastPulledNewItem;
        private bool _isGachaPulling;

        private bool _hidMainMenuForShop;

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
            if (shopToastText != null) shopToastText.gameObject.SetActive(false);
            if (confirmModalPanel != null) confirmModalPanel.SetActive(false);
            if (noCoinsModalPanel != null) noCoinsModalPanel.SetActive(false);
            if (gachaRatesPanel != null) gachaRatesPanel.SetActive(false);
            if (gachaResultPanel != null) gachaResultPanel.SetActive(false);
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
                AdManager.Instance.OnAdReadinessChanged -= RefreshSkinSection;
                _subscribedAds = false;
            }
            if (_subscribedSkins && SkinManager.Instance != null)
            {
                SkinManager.Instance.OnSkinsChanged -= HandleSkinsChanged;
                SkinManager.Instance.OnEquippedSkinChanged -= HandleSkinsChanged;
                _subscribedSkins = false;
            }
            if (_subscribedGacha && GachaManager.Instance != null)
            {
                GachaManager.Instance.OnPityChanged -= HandleGachaPityChanged;
                _subscribedGacha = false;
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
                IAPManager.Instance.OnThemePackPurchased -= HandleThemePackPurchased;
                IAPManager.Instance.OnSingleSkinPurchased -= HandleSingleSkinPurchased;
                IAPManager.Instance.OnPackTrialStarted -= HandlePackTrialStarted;
                IAPManager.Instance.OnPricesUpdated -= RefreshAll;
                IAPManager.Instance.OnPurchaseStatusMessage -= ShowToast;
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
            WireSkinAndGachaButtons();
        }

        private void WireSkinAndGachaButtons()
        {
            if (upgradesTabButton != null)
            {
                upgradesTabButton.onClick.RemoveAllListeners();
                upgradesTabButton.onClick.AddListener(() => SelectShopTab(ShopSectionTab.Upgrades));
            }
            if (packsTabButton != null)
            {
                packsTabButton.onClick.RemoveAllListeners();
                packsTabButton.onClick.AddListener(() => SelectShopTab(ShopSectionTab.Packs));
            }
            if (gachaTabButton != null)
            {
                gachaTabButton.onClick.RemoveAllListeners();
                gachaTabButton.onClick.AddListener(() => SelectShopTab(ShopSectionTab.Gacha));
            }

            if (starterPackBuyButton != null)
            {
                starterPackBuyButton.onClick.RemoveAllListeners();
                starterPackBuyButton.onClick.AddListener(OnStarterPackBuyClicked);
            }

            if (themePackCards != null)
            {
                for (int i = 0; i < themePackCards.Length; i++)
                {
                    int packIdx = i;
                    var binding = themePackCards[packIdx];
                    if (binding == null) continue;

                    if (binding.buyBundleButton != null)
                    {
                        binding.buyBundleButton.onClick.RemoveAllListeners();
                        binding.buyBundleButton.onClick.AddListener(() => OnThemePackBuyClicked(binding.pack));
                    }

                    if (binding.tryAdButton != null)
                    {
                        binding.tryAdButton.onClick.RemoveAllListeners();
                        binding.tryAdButton.onClick.AddListener(() => OnThemePackTrialClicked(binding.pack));
                    }

                    if (binding.toggleItemsButton != null && binding.singleItemsContainer != null)
                    {
                        binding.toggleItemsButton.onClick.RemoveAllListeners();
                        binding.toggleItemsButton.onClick.AddListener(() =>
                        {
                            AudioManager.Instance?.PlayButtonClick();
                            binding.singleItemsContainer.SetActive(!binding.singleItemsContainer.activeSelf);
                        });
                    }

                    if (binding.singleItemBindings != null)
                    {
                        for (int j = 0; j < binding.singleItemBindings.Length; j++)
                        {
                            var sb = binding.singleItemBindings[j];
                            if (sb == null) continue;
                            SkinItemDefinition capturedItem = sb.item;
                            if (sb.buyButton != null)
                            {
                                sb.buyButton.onClick.RemoveAllListeners();
                                sb.buyButton.onClick.AddListener(() => OnSingleSkinActionClicked(capturedItem));
                            }
                            if (sb.previewButton != null)
                            {
                                sb.previewButton.onClick.RemoveAllListeners();
                                sb.previewButton.onClick.AddListener(() =>
                                {
                                    if (skinPreviewController != null)
                                        skinPreviewController.Show(capturedItem, RequestSingleSkinPurchaseConfirmation);
                                });
                            }
                        }
                    }
                }
            }

            if (confirmBuyButton != null)
            {
                confirmBuyButton.onClick.RemoveAllListeners();
                confirmBuyButton.onClick.AddListener(() =>
                {
                    Action act = _pendingConfirmAction;
                    _pendingConfirmAction = null;
                    if (confirmModalPanel != null) confirmModalPanel.SetActive(false);
                    act?.Invoke();
                });
            }
            if (confirmCancelButton != null)
            {
                confirmCancelButton.onClick.RemoveAllListeners();
                confirmCancelButton.onClick.AddListener(() =>
                {
                    _pendingConfirmAction = null;
                    AudioManager.Instance?.PlayButtonClick();
                    if (confirmModalPanel != null) confirmModalPanel.SetActive(false);
                });
            }

            if (noCoinsWatchAdButton != null)
            {
                noCoinsWatchAdButton.onClick.RemoveAllListeners();
                noCoinsWatchAdButton.onClick.AddListener(() =>
                {
                    if (noCoinsModalPanel != null) noCoinsModalPanel.SetActive(false);
                    OnFreeAdCoinsClicked();
                });
            }
            if (noCoinsOpenShopButton != null)
            {
                noCoinsOpenShopButton.onClick.RemoveAllListeners();
                noCoinsOpenShopButton.onClick.AddListener(() =>
                {
                    if (noCoinsModalPanel != null) noCoinsModalPanel.SetActive(false);
                    OpenCoinPacks();
                });
            }
            if (noCoinsCloseButton != null)
            {
                noCoinsCloseButton.onClick.RemoveAllListeners();
                noCoinsCloseButton.onClick.AddListener(() =>
                {
                    AudioManager.Instance?.PlayButtonClick();
                    if (noCoinsModalPanel != null) noCoinsModalPanel.SetActive(false);
                });
            }

            if (gachaPullButton != null)
            {
                gachaPullButton.onClick.RemoveAllListeners();
                gachaPullButton.onClick.AddListener(OnGachaPullClicked);
            }

            if (gachaRatesInfoButton != null)
            {
                gachaRatesInfoButton.onClick.RemoveAllListeners();
                gachaRatesInfoButton.onClick.AddListener(ToggleGachaRatesPanel);
            }
            if (gachaRatesCloseButton != null)
            {
                gachaRatesCloseButton.onClick.RemoveAllListeners();
                gachaRatesCloseButton.onClick.AddListener(() =>
                {
                    AudioManager.Instance?.PlayButtonClick();
                    if (gachaRatesPanel != null) gachaRatesPanel.SetActive(false);
                });
            }
            if (gachaResultEquipButton != null)
            {
                gachaResultEquipButton.onClick.RemoveAllListeners();
                gachaResultEquipButton.onClick.AddListener(() =>
                {
                    if (_lastPulledNewItem != null && SkinManager.Instance != null)
                    {
                        SkinManager.Instance.EquipItem(_lastPulledNewItem);
                        AudioManager.Instance?.PlayEventUnlock();
                        ShowToast($"EQUIPPED {_lastPulledNewItem.displayName}!");
                    }
                    if (gachaResultPanel != null) gachaResultPanel.SetActive(false);
                    RefreshAll();
                });
            }
            if (gachaResultOkButton != null)
            {
                gachaResultOkButton.onClick.RemoveAllListeners();
                gachaResultOkButton.onClick.AddListener(() =>
                {
                    AudioManager.Instance?.PlayButtonClick();
                    if (gachaResultPanel != null) gachaResultPanel.SetActive(false);
                    RefreshAll();
                });
            }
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
                tb.button.onClick.AddListener(() => OnThemeButtonClicked(targetIndex));
            }
        }

        private void OnThemeButtonClicked(int targetIndex)
        {
            var skinMgr = SkinManager.Instance;
            if (skinMgr != null && !skinMgr.IsThemeUsable(targetIndex))
            {
                AudioManager.Instance?.PlayEmptyThud();
                ThemePackDefinition pack = skinMgr.FindPackContainingTheme(targetIndex);
                string hint = pack != null ? $"LOCKED - {pack.displayName}" : "LOCKED - SEE PACKS";
                ShowToast(hint);
                if (packsSectionRoot != null)
                {
                    SelectShopTab(ShopSectionTab.Packs);
                }
                return;
            }

            bool isTrialOnly = skinMgr != null && !skinMgr.IsThemeOwned(targetIndex) && skinMgr.IsThemeOnTrial(targetIndex);
            ThemeManager.Instance?.ApplyTheme(targetIndex, save: !isTrialOnly);
            AudioManager.Instance?.PlayStickerTap();
            AudioManager.Instance?.PreviewThemeFromShop(ThemeManager.Instance?.CurrentTheme);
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
                AdManager.Instance.OnAdReadinessChanged += RefreshSkinSection;
                _subscribedAds = true;
            }

            if (!_subscribedSkins && SkinManager.Instance != null)
            {
                SkinManager.Instance.OnSkinsChanged += HandleSkinsChanged;
                SkinManager.Instance.OnEquippedSkinChanged += HandleSkinsChanged;
                _subscribedSkins = true;
            }

            if (!_subscribedGacha && GachaManager.Instance != null)
            {
                GachaManager.Instance.OnPityChanged += HandleGachaPityChanged;
                _subscribedGacha = true;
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
                IAPManager.Instance.OnThemePackPurchased += HandleThemePackPurchased;
                IAPManager.Instance.OnSingleSkinPurchased += HandleSingleSkinPurchased;
                IAPManager.Instance.OnPackTrialStarted += HandlePackTrialStarted;
                IAPManager.Instance.OnPricesUpdated += RefreshAll;
                IAPManager.Instance.OnPurchaseStatusMessage += ShowToast;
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
            OpenShopTab(ShopSectionTab.Upgrades);
        }

        public void OpenShopTab(ShopSectionTab tab)
        {
            _currentTab = tab;
            ApplyRealBasketSprites();
            EnforceCleanShopBackdrop();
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
            SetMainMenuVisibleForShop(false);
            // Keep the single persistent coin sticker above the shop overlay
            if (coinHudRoot != null)
            {
                coinHudRoot.SetActive(true);
                coinHudRoot.transform.SetAsLastSibling();
            }
            if (upgradesSectionRoot != null) upgradesSectionRoot.SetActive(_currentTab == ShopSectionTab.Upgrades);
            if (packsSectionRoot != null) packsSectionRoot.SetActive(_currentTab == ShopSectionTab.Packs);
            if (gachaSectionRoot != null) gachaSectionRoot.SetActive(_currentTab == ShopSectionTab.Gacha);
            RefreshTabHighlights();
            RefreshAll();
        }

        private void EnforceCleanShopBackdrop()
        {
            // Hide Theme Switcher row inside Shop (skin switching lives in Main Menu -> SKINS)
            GameObject switcher = themeSwitcherRow;
            if (switcher == null && shopModalPanel != null)
            {
                Transform tf = shopModalPanel.transform.Find("ShopSafeContent/ThemeSwitcherRow");
                if (tf != null) switcher = tf.gameObject;
                themeSwitcherRow = switcher;
            }
            if (switcher != null && switcher.activeSelf)
            {
                switcher.SetActive(false);
            }

            // Ensure dim backdrop is solid enough (~90% opacity) even after theme changes
            if (shopModalPanel != null)
            {
                var bg = shopModalPanel.GetComponent<Image>();
                if (bg != null)
                {
                    Color c = bg.color;
                    c.a = Mathf.Max(c.a, shopBackdropOpacity);
                    bg.color = c;
                }
                var te = shopModalPanel.GetComponent<ThemeElement>();
                if (te != null)
                {
                    te.graphicAlphaOverride = shopBackdropOpacity;
                }
            }
        }

        private void SetMainMenuVisibleForShop(bool visible)
        {
            if (mainMenuPanelToHide == null && transform.root != null)
            {
                Transform tf = transform.root.Find("MainMenuPanel");
                if (tf != null) mainMenuPanelToHide = tf.gameObject;
            }
            if (mainMenuPanelToHide == null) return;

            if (!visible)
            {
                if (mainMenuPanelToHide.activeSelf)
                {
                    mainMenuPanelToHide.SetActive(false);
                    _hidMainMenuForShop = true;
                }
            }
            else if (_hidMainMenuForShop)
            {
                _hidMainMenuForShop = false;
                bool inMenu = GameManager.Instance == null || GameManager.Instance.CurrentState == GameState.MainMenu;
                if (inMenu)
                {
                    mainMenuPanelToHide.SetActive(true);
                }
            }
        }

        public void CloseUpgradeShop()
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayButtonClick();
                AudioManager.Instance.SetShopOpen(false);
            }
            if (shopModalPanel != null) shopModalPanel.SetActive(false);
            SetMainMenuVisibleForShop(true);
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
            RefreshCoinPackLabels();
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
            if (confirmModalPanel != null) confirmModalPanel.SetActive(false);
            if (noCoinsModalPanel != null) noCoinsModalPanel.SetActive(false);
            if (gachaRatesPanel != null) gachaRatesPanel.SetActive(false);
            if (gachaResultPanel != null) gachaResultPanel.SetActive(false);
            if (skinPreviewController != null) skinPreviewController.Close();
            if (AudioManager.Instance != null) AudioManager.Instance.SetShopOpen(false);
            SetMainMenuVisibleForShop(true);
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
            ShowToast($"+{coinsGranted:N0} COINS");
        }

        private void HandleSkinsChanged()
        {
            RefreshThemeButtons();
            RefreshSkinSection();
        }

        private void HandleThemePackPurchased(ThemePackDefinition pack)
        {
            if (pack != null)
            {
                string msg = pack.isStarterPack
                    ? $"{pack.displayName} + {pack.EffectiveBonusCoins:N0} COINS!"
                    : $"{pack.displayName} UNLOCKED!";
                ShowToast(msg);
            }
            RefreshAll();
        }

        private void HandleSingleSkinPurchased(SkinItemDefinition item)
        {
            if (item != null)
            {
                ShowToast($"{item.displayName} UNLOCKED!");
            }
            RefreshAll();
        }

        private void HandlePackTrialStarted(ThemePackDefinition pack)
        {
            if (pack != null)
            {
                ShowToast($"TRIAL 1 RUN: {pack.displayName}");
            }
            RefreshAll();
        }

        private void HandleGachaPityChanged(int pullsSinceRarePlus, int threshold)
        {
            RefreshGachaSection();
        }

        private void ShowToast(string message)
        {
            TMP_Text target = (coinPacksModalPanel != null && coinPacksModalPanel.activeInHierarchy && iapToastText != null)
                ? iapToastText
                : (shopToastText != null ? shopToastText : iapToastText);
            if (target == null || !gameObject.activeInHierarchy) return;
            if (_toastRoutine != null) StopCoroutine(_toastRoutine);
            _toastRoutine = StartCoroutine(ShowToastRoutine(target, message));
        }

        private IEnumerator ShowToastRoutine(TMP_Text target, string message)
        {
            target.gameObject.SetActive(true);
            target.text = message;
            target.rectTransform.localScale = Vector3.one * 0.7f;

            float t = 0f;
            while (t < 0.22f)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / 0.22f);
                target.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.7f, 1.12f, u);
                yield return null;
            }
            target.rectTransform.localScale = Vector3.one;

            yield return new WaitForSecondsRealtime(1.6f);
            target.gameObject.SetActive(false);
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
            if (!IAPManager.Instance.CanWatchFreeCoinAd)
            {
                RefreshFreeAdCoinsButton();
                ShowToast("DAILY LIMIT REACHED");
                return;
            }
            if (AdManager.Instance == null || !AdManager.Instance.IsRewardedAdReady())
            {
                RefreshFreeAdCoinsButton();
                ShowToast("AD LOADING...");
                return;
            }
            IAPManager.Instance.WatchAdForFreeCoins((earned, _) => RefreshFreeAdCoinsButton());
        }

        private void RefreshCoinPackLabels()
        {
            if (IAPManager.Instance == null || IAPManager.Instance.CoinPacks == null) return;
            CoinPackOffer[] packs = IAPManager.Instance.CoinPacks;
            Button[] packButtons = { pack500Button, pack2000Button, pack5000Button };

            for (int i = 0; i < packButtons.Length && i < packs.Length; i++)
            {
                Button btn = packButtons[i];
                if (btn == null) continue;

                CoinPackOffer offer = packs[i];
                Transform titleTf = btn.transform.Find("PackTitle");
                if (titleTf != null)
                {
                    TMP_Text titleLabel = titleTf.GetComponent<TMP_Text>();
                    if (titleLabel != null) titleLabel.text = offer.coinAmount.ToString("N0");
                }

                Transform priceTf = btn.transform.Find("PriceText");
                if (priceTf != null)
                {
                    TMP_Text priceLabel = priceTf.GetComponent<TMP_Text>();
                    if (priceLabel != null)
                    {
                        priceLabel.text = IAPManager.Instance.GetLocalizedPrice(offer.productId, offer.priceLabel);
                    }
                }
            }
        }

        private void RefreshFreeAdCoinsButton()
        {
            if (freeAdCoinsButton == null) return;
            bool adReady = AdManager.Instance != null && AdManager.Instance.IsRewardedAdReady();
            bool canWatch = IAPManager.Instance == null || IAPManager.Instance.CanWatchFreeCoinAd;
            freeAdCoinsButton.interactable = adReady && canWatch;

            Transform labelTf = freeAdCoinsButton.transform.Find("Label");
            TMP_Text label = labelTf != null ? labelTf.GetComponent<TMP_Text>() : freeAdCoinsButton.GetComponentInChildren<TMP_Text>(true);
            if (label != null && IAPManager.Instance != null)
            {
                if (!canWatch)
                {
                    label.text = "DAILY LIMIT";
                }
                else
                {
                    label.text = $"FREE +{IAPManager.Instance.FreeAdCoinAmount} ({IAPManager.Instance.RemainingDailyFreeAdCoins}/{IAPManager.Instance.MaxDailyFreeAdCoins})";
                }
            }
        }

        public void RefreshAll()
        {
            SyncDebugVisibility();
            RefreshCoinLabels();
            RefreshCoinPackLabels();
            RefreshThemeButtons();
            RefreshUpgradeCards();
            RefreshFreeAdCoinsButton();
            RefreshSkinSection();
            RefreshGachaSection();
        }

        public void SelectShopTab(ShopSectionTab tab)
        {
            _currentTab = tab;
            if (upgradesSectionRoot != null) upgradesSectionRoot.SetActive(tab == ShopSectionTab.Upgrades);
            if (packsSectionRoot != null) packsSectionRoot.SetActive(tab == ShopSectionTab.Packs);
            if (gachaSectionRoot != null) gachaSectionRoot.SetActive(tab == ShopSectionTab.Gacha);
            RefreshTabHighlights();
            AudioManager.Instance?.PlayButtonClick();
            RefreshSkinSection();
            RefreshGachaSection();
        }

        private void RefreshTabHighlights()
        {
            var theme = ThemeManager.Instance != null ? ThemeManager.Instance.CurrentTheme : null;
            Color inkCol = theme != null ? theme.inkAndSecondaryColor : new Color(0.094f, 0.133f, 0.180f, 1f);
            Color activeCol = theme != null ? theme.accentColor : new Color(1f, 0.23f, 0.31f, 1f);
            Color idleCol = theme != null ? theme.primaryBgColor : new Color(1f, 0.957f, 0.863f, 1f);
            Color activeText = ThemeManager.EnsureReadableTextColor(activeCol, theme != null ? theme.textOnAccentColor : Color.white, ThemeManager.DefaultDarkText, Color.white);
            Color idleText = ThemeManager.EnsureReadableTextColor(idleCol, theme != null ? theme.textOnPrimaryColor : inkCol, ThemeManager.DefaultDarkText, Color.white);

            SetTabVisual(upgradesTabButton, upgradesTabBg, _currentTab == ShopSectionTab.Upgrades, activeCol, idleCol, activeText, idleText);
            SetTabVisual(packsTabButton, packsTabBg, _currentTab == ShopSectionTab.Packs, activeCol, idleCol, activeText, idleText);
            SetTabVisual(gachaTabButton, gachaTabBg, _currentTab == ShopSectionTab.Gacha, activeCol, idleCol, activeText, idleText);
        }

        private static void SetTabVisual(Button btn, Image bg, bool isActive, Color activeBg, Color idleBg, Color activeText, Color idleText)
        {
            if (bg != null) bg.color = isActive ? activeBg : idleBg;
            if (btn != null)
            {
                TMP_Text label = btn.GetComponentInChildren<TMP_Text>(true);
                if (label != null) label.color = isActive ? activeText : idleText;
            }
        }

        private void OnStarterPackBuyClicked()
        {
            ThemePackDefinition starter = starterPackOverride != null
                ? starterPackOverride
                : (SkinManager.Instance != null ? SkinManager.Instance.GetStarterPack() : null);
            OnThemePackBuyClicked(starter);
        }

        private void OnThemePackBuyClicked(ThemePackDefinition pack)
        {
            if (pack == null || IAPManager.Instance == null) return;
            if (SkinManager.Instance != null && (SkinManager.Instance.IsPackPurchased(pack.packId) || SkinManager.Instance.AreAllItemsInPackOwned(pack)))
            {
                int themeIdx = pack.GetPrimaryThemeIndex();
                if (themeIdx >= 0 && ThemeManager.Instance != null)
                {
                    ThemeManager.Instance.ApplyTheme(themeIdx, save: true);
                    AudioManager.Instance?.PlayEventUnlock();
                    ShowToast($"EQUIPPED {pack.displayName}!");
                }
                return;
            }

            if (confirmModalPanel != null)
            {
                Sprite thumb = (pack.items != null && pack.items.Length > 0 && pack.items[0] != null)
                    ? pack.items[0].previewIcon
                    : null;
                string sub = pack.isStarterPack
                    ? $"+{pack.EffectiveBonusCoins:N0} COINS • NO ADS"
                    : $"{(pack.items != null ? pack.items.Length : 0)} ITEMS BUNDLE";
                string localizedPackPrice = IAPManager.Instance.GetLocalizedPrice(pack.productId, pack.priceLabel);
                ShowPurchaseConfirmation(pack.displayName, sub, localizedPackPrice, thumb, () =>
                {
                    IAPManager.Instance.PurchaseThemePack(pack);
                });
            }
            else
            {
                IAPManager.Instance.PurchaseThemePack(pack);
            }
        }

        private void OnSingleSkinActionClicked(SkinItemDefinition item)
        {
            if (item == null) return;
            var skinMgr = SkinManager.Instance;
            if (skinMgr != null && skinMgr.IsItemOwned(item.itemId))
            {
                skinMgr.EquipItem(item);
                AudioManager.Instance?.PlayEventUnlock();
                ShowToast($"EQUIPPED {item.displayName}!");
                RefreshSkinSection();
                RefreshThemeButtons();
                return;
            }
            RequestSingleSkinPurchaseConfirmation(item);
        }

        private void RequestSingleSkinPurchaseConfirmation(SkinItemDefinition item)
        {
            if (item == null || IAPManager.Instance == null) return;
            if (confirmModalPanel != null)
            {
                string localizedItemPrice = IAPManager.Instance.GetLocalizedPrice(item.GetEffectiveProductId(), item.GetEffectiveSinglePriceLabel());
                ShowPurchaseConfirmation(item.displayName, item.itemType.ToString().ToUpperInvariant(),
                    localizedItemPrice, item.previewIcon, () =>
                    {
                        IAPManager.Instance.PurchaseSingleSkinItem(item);
                    });
            }
            else
            {
                IAPManager.Instance.PurchaseSingleSkinItem(item);
            }
        }

        private void ShowPurchaseConfirmation(string title, string subtitle, string price, Sprite preview, Action onConfirm)
        {
            _pendingConfirmAction = onConfirm;
            if (confirmTitleText != null) confirmTitleText.text = title;
            if (confirmSubtitleText != null) confirmSubtitleText.text = subtitle;
            if (confirmPriceText != null) confirmPriceText.text = price;
            if (confirmPreviewIcon != null)
            {
                confirmPreviewIcon.sprite = preview;
                confirmPreviewIcon.preserveAspect = true;
                confirmPreviewIcon.enabled = preview != null;
            }
            if (confirmModalPanel != null)
            {
                confirmModalPanel.SetActive(true);
                confirmModalPanel.transform.SetAsLastSibling();
            }
            AudioManager.Instance?.PlayStickerTap();
        }

        private void OnThemePackTrialClicked(ThemePackDefinition pack)
        {
            if (pack == null || IAPManager.Instance == null) return;
            if (AdManager.Instance == null || !AdManager.Instance.IsRewardedAdReady())
            {
                ShowToast("AD LOADING...");
                return;
            }
            IAPManager.Instance.WatchAdForPackTrial(pack, started =>
            {
                RefreshSkinSection();
                RefreshThemeButtons();
            });
        }

        private void OnGachaPullClicked()
        {
            if (_isGachaPulling) return;
            var gacha = GachaManager.Instance;
            if (gacha == null) return;

            if (!gacha.CanAffordPull())
            {
                AudioManager.Instance?.PlayEmptyThud();
                int currentCoins = EconomyManager.Instance != null ? EconomyManager.Instance.Coins : 0;
                int missing = Mathf.Max(0, gacha.PullCost - currentCoins);
                if (noCoinsModalPanel != null)
                {
                    if (noCoinsTitleText != null) noCoinsTitleText.text = $"NEED {missing:N0} MORE";
                    noCoinsModalPanel.SetActive(true);
                    noCoinsModalPanel.transform.SetAsLastSibling();
                }
                else
                {
                    ShowToast($"NEED {gacha.PullCost:N0} COINS");
                    OpenCoinPacks();
                }
                return;
            }

            if (!gacha.TryPull(out GachaResult result, out string failReason))
            {
                AudioManager.Instance?.PlayEmptyThud();
                return;
            }

            _lastPulledNewItem = (!result.isDuplicate && !result.isJackpot) ? result.item : null;

            if (gachaRevealAnimator != null && gameObject.activeInHierarchy)
            {
                _isGachaPulling = true;
                if (gachaPullButton != null) gachaPullButton.interactable = false;
                gachaRevealAnimator.PlayRevealSequence(
                    result,
                    onShowResultContent: () => PopulateGachaResultContent(result),
                    onSequenceFinished: () =>
                    {
                        _isGachaPulling = false;
                        RefreshAll();
                    }
                );
            }
            else
            {
                PopulateGachaResultContent(result);
                if (gachaResultPanel != null) gachaResultPanel.SetActive(true);
                RefreshAll();
            }
        }

        private void ToggleGachaRatesPanel()
        {
            if (gachaRatesPanel == null) return;
            AudioManager.Instance?.PlayButtonClick();
            bool next = !gachaRatesPanel.activeSelf;
            gachaRatesPanel.SetActive(next);
            if (next)
            {
                gachaRatesPanel.transform.SetAsLastSibling();
                UpdateGachaRatesLabel();
            }
        }

        private void UpdateGachaRatesLabel()
        {
            if (gachaRatesText == null || GachaManager.Instance == null) return;
            var g = GachaManager.Instance;
            gachaRatesText.text =
                $"COMMON  {Mathf.RoundToInt(g.CommonRate * 100f)}%   (DUP +{g.CommonDuplicateRefund})\n" +
                $"RARE    {Mathf.RoundToInt(g.RareRate * 100f)}%   (DUP +{g.RareDuplicateRefund})\n" +
                $"EPIC    {Mathf.RoundToInt(g.EpicRate * 100f)}%   (DUP +{g.EpicDuplicateRefund})\n" +
                $"JACKPOT {Mathf.RoundToInt(g.JackpotRate * 100f)}%   (+{g.JackpotCoinReward:N0} COINS)\n" +
                $"PITY: RARE+ AT {g.PityThreshold}/{g.PityThreshold}";
        }

        private void PopulateGachaResultContent(GachaResult result)
        {
            if (gachaResultIcon != null)
            {
                gachaResultIcon.sprite = result.item != null ? result.item.previewIcon : null;
                gachaResultIcon.preserveAspect = true;
                gachaResultIcon.enabled = gachaResultIcon.sprite != null;
            }

            bool showEquip = !result.isJackpot && !result.isDuplicate && result.item != null;
            if (gachaResultEquipButton != null) gachaResultEquipButton.gameObject.SetActive(showEquip);

            if (result.isJackpot)
            {
                if (gachaResultTitleText != null) gachaResultTitleText.text = "JACKPOT!";
                if (gachaResultDetailText != null) gachaResultDetailText.text = $"+{result.jackpotCoins:N0} COINS";
                ShowToast($"JACKPOT +{result.jackpotCoins:N0}!");
                return;
            }

            string itemName = result.item != null ? result.item.displayName : result.rarity.ToString().ToUpperInvariant();
            string rarityTag = result.rarity.ToString().ToUpperInvariant();
            if (gachaResultTitleText != null)
            {
                gachaResultTitleText.text = result.pityTriggered
                    ? $"[PITY] {rarityTag}"
                    : rarityTag;
            }

            if (gachaResultDetailText != null)
            {
                gachaResultDetailText.text = result.isDuplicate
                    ? $"{itemName}\nDUPLICATE +{result.coinsRefunded:N0} COINS"
                    : $"{itemName}\nNEW!";
            }

            ShowToast(result.isDuplicate
                ? $"DUP +{result.coinsRefunded:N0} COINS"
                : $"UNLOCKED {itemName}!");
        }

        private void RefreshSkinSection()
        {
            var skinMgr = SkinManager.Instance;
            bool adReady = AdManager.Instance != null && AdManager.Instance.IsRewardedAdReady();

            // 1. Starter Pack Banner (auto-hide after purchased)
            ThemePackDefinition starter = starterPackOverride != null
                ? starterPackOverride
                : (skinMgr != null ? skinMgr.GetStarterPack() : null);

            if (starterPackBannerRoot != null)
            {
                bool showStarter = starter != null && (skinMgr == null || !skinMgr.HasPurchasedStarterPack);
                starterPackBannerRoot.SetActive(showStarter);
                if (showStarter)
                {
                    if (starterPackTitleText != null) starterPackTitleText.text = starter.displayName;
                    if (starterPackPriceText != null)
                    {
                        string starterPrice = IAPManager.Instance != null
                            ? IAPManager.Instance.GetLocalizedPrice(starter.productId, starter.priceLabel)
                            : starter.priceLabel;
                        starterPackPriceText.text = starterPrice;
                    }
                    if (starterPackBadgeText != null) starterPackBadgeText.text = starter.GetDisplayBadge();
                    if (starterPackBuyButton != null) starterPackBuyButton.interactable = true;
                }
            }

            // 2. Theme Pack Cards (Daily Rotation: only show up to 2 featured packs per day)
            if (themePackCards == null) return;
            var dailyFeatured = skinMgr != null ? skinMgr.GetDailyFeaturedPacks() : null;
            int shownCount = 0;

            for (int i = 0; i < themePackCards.Length; i++)
            {
                var binding = themePackCards[i];
                if (binding == null) continue;
                ThemePackDefinition pack = binding.pack;

                bool showCard = false;
                if (pack != null)
                {
                    if (dailyFeatured != null)
                        showCard = dailyFeatured.Contains(pack);
                    else if (shownCount < 2)
                        showCard = true;
                }

                if (binding.root != null) binding.root.SetActive(showCard);
                if (!showCard) continue;
                shownCount++;

                bool allOwned = skinMgr != null && (skinMgr.IsPackPurchased(pack.packId) || skinMgr.AreAllItemsInPackOwned(pack));
                bool onTrial = skinMgr != null && skinMgr.IsPackOnTrial(pack);

                if (binding.titleText != null) binding.titleText.text = pack.displayName;
                if (binding.badgeText != null) binding.badgeText.text = allOwned ? "OWNED" : pack.GetDisplayBadge();

                // Strikethrough anchor total (e.g. <s>$4.46</s>) next to bundle price ($2.49)
                if (binding.anchorTotalText != null)
                {
                    string anchorLbl = pack.GetAnchorTotalLabel();
                    binding.anchorTotalText.gameObject.SetActive(!allOwned && !string.IsNullOrEmpty(anchorLbl));
                    binding.anchorTotalText.text = !string.IsNullOrEmpty(anchorLbl) ? $"<s>{anchorLbl}</s>" : string.Empty;
                }

                if (binding.bundlePriceText != null)
                {
                    binding.bundlePriceText.text = allOwned ? "OWNED" : pack.priceLabel;
                }

                if (binding.buyBundleButton != null) binding.buyBundleButton.interactable = true;
                if (binding.buyBundleLabel != null) binding.buyBundleLabel.text = allOwned ? "EQUIP" : pack.priceLabel;

                if (binding.tryAdButton != null)
                {
                    bool canOfferTrial = !allOwned && pack.allowAdTrial;
                    binding.tryAdButton.gameObject.SetActive(canOfferTrial);
                    binding.tryAdButton.interactable = canOfferTrial && !onTrial && adReady;
                }
                if (binding.tryAdLabel != null)
                {
                    binding.tryAdLabel.text = onTrial ? "TRIAL ACTIVE" : "TRY 1 RUN";
                }

                if (binding.singleItemBindings != null)
                {
                    for (int j = 0; j < binding.singleItemBindings.Length; j++)
                    {
                        var sb = binding.singleItemBindings[j];
                        if (sb == null) continue;
                        if (sb.root != null) sb.root.SetActive(sb.item != null);
                        if (sb.item == null) continue;

                        bool itemOwned = skinMgr != null && skinMgr.IsItemOwned(sb.item.itemId);
                        bool itemEquipped = itemOwned && skinMgr.GetEquippedItemId(sb.item.itemType) == sb.item.itemId;
                        if (sb.icon != null)
                        {
                            sb.icon.sprite = sb.item.previewIcon;
                            sb.icon.enabled = sb.item.previewIcon != null;
                        }
                        if (sb.nameText != null) sb.nameText.text = sb.item.displayName;
                        if (sb.priceText != null) sb.priceText.text = sb.item.GetEffectiveSinglePriceLabel();
                        if (sb.buyButton != null) sb.buyButton.interactable = !itemEquipped;
                        if (sb.buyButtonBg != null)
                        {
                            if (itemEquipped) sb.buyButtonBg.color = MaxedGold;
                            else if (itemOwned) sb.buyButtonBg.color = AffordableGreen;
                            else sb.buyButtonBg.color = new Color(0.00f, 0.72f, 0.92f, 1f);
                        }
                        if (sb.statusText != null)
                        {
                            if (itemEquipped) sb.statusText.text = "EQUIPPED";
                            else if (itemOwned) sb.statusText.text = "EQUIP";
                            else sb.statusText.text = sb.item.GetEffectiveSinglePriceLabel();
                            if (sb.buyButtonBg != null)
                                sb.statusText.color = ThemeManager.GetReadableTextColor(sb.buyButtonBg.color, ThemeManager.DefaultDarkText, Color.white);
                        }
                    }
                }
            }
        }

        private void RefreshGachaSection()
        {
            var gacha = GachaManager.Instance;
            if (gacha == null) return;

            if (gachaPullCostText != null) gachaPullCostText.text = $"{gacha.PullCost:N0}";
            if (gachaPityText != null) gachaPityText.text = $"PITY {gacha.PullsSinceRarePlus}/{gacha.PityThreshold}";
            if (gachaPullButton != null) gachaPullButton.interactable = !_isGachaPulling;

            if (gachaPityTicks != null)
            {
                var theme = ThemeManager.Instance != null ? ThemeManager.Instance.CurrentTheme : null;
                Color inkCol = theme != null ? theme.inkAndSecondaryColor : new Color(0.094f, 0.133f, 0.180f, 1f);
                Color emptyCol = new Color(inkCol.r, inkCol.g, inkCol.b, 0.25f);
                Color filledCol = gacha.PullsSinceRarePlus >= gacha.PityThreshold - 1
                    ? new Color(1.00f, 0.30f, 0.65f, 1f)
                    : new Color(1.00f, 0.80f, 0.12f, 1f);
                for (int i = 0; i < gachaPityTicks.Length; i++)
                {
                    if (gachaPityTicks[i] == null) continue;
                    gachaPityTicks[i].color = (i < gacha.PullsSinceRarePlus) ? filledCol : emptyCol;
                }
            }

            if (gachaRatesPanel != null && gachaRatesPanel.activeSelf) UpdateGachaRatesLabel();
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

            var skinMgr = SkinManager.Instance;

            for (int i = 0; i < themeButtons.Length; i++)
            {
                var tb = themeButtons[i];
                if (tb == null) continue;
                bool isActive = tb.themeIndex == activeIdx;
                bool isOwned = skinMgr == null || skinMgr.IsThemeOwned(tb.themeIndex);
                bool isTrial = !isOwned && skinMgr != null && skinMgr.IsThemeOnTrial(tb.themeIndex);
                bool isLocked = !isOwned && !isTrial;

                if (tb.lockIndicator != null) tb.lockIndicator.SetActive(isLocked);
                if (tb.trialBadge != null) tb.trialBadge.SetActive(isTrial);

                if (tb.background != null)
                {
                    if (isActive)
                        tb.background.color = accentCol;
                    else if (isLocked)
                        tb.background.color = Color.Lerp(primaryCol, Color.gray, 0.42f);
                    else
                        tb.background.color = primaryCol;
                }
                if (tb.label != null)
                {
                    tb.label.enableAutoSizing = true;
                    tb.label.fontSizeMin = 18f;
                    tb.label.fontSizeMax = 28f;
                    Color chipBg = tb.background != null ? tb.background.color : (isActive ? accentCol : primaryCol);
                    Color preferredChipText = isActive ? textOnAccent : textOnPrimary;
                    Color resolvedChipText = ThemeManager.EnsureReadableTextColor(chipBg, preferredChipText, ThemeManager.DefaultDarkText, Color.white);
                    tb.label.color = isLocked
                        ? new Color(resolvedChipText.r, resolvedChipText.g, resolvedChipText.b, 0.72f)
                        : resolvedChipText;
                    if (tm != null && tm.Themes != null && tb.themeIndex >= 0 && tb.themeIndex < tm.Themes.Length && tm.Themes[tb.themeIndex] != null)
                    {
                        string baseLbl = tm.Themes[tb.themeIndex].shortTabLabel;
                        if (isTrial)
                            tb.label.text = $"{baseLbl} [TRIAL]";
                        else if (isLocked && tb.lockIndicator == null)
                            tb.label.text = $"{baseLbl} [LOCK]";
                        else
                            tb.label.text = baseLbl;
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
                Color stripBg = locked ? stripLockedBg : stripUnlockedBg;
                if (card.cardBackground != null)
                {
                    card.cardBackground.color = stripBg;
                }
                Color readableOnStrip = ThemeManager.EnsureReadableTextColor(stripBg, textOnPrimary, ThemeManager.DefaultDarkText, Color.white);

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
                    card.titleText.color = locked ? new Color(readableOnStrip.r, readableOnStrip.g, readableOnStrip.b, 0.78f) : readableOnStrip;
                }

                // Level & Duration compact readout
                if (card.levelText != null)
                {
                    card.levelText.text = locked ? "LOCKED" : $"LV {lv}/{maxLv}";
                    card.levelText.color = locked
                        ? new Color(readableOnStrip.r, readableOnStrip.g, readableOnStrip.b, 0.78f)
                        : ThemeManager.EnsureReadableTextColor(stripBg, card.accentColor, ThemeManager.DefaultDarkText, Color.white);
                }

                if (card.durationInfoText != null && em != null)
                {
                    if (locked)
                    {
                        float d1 = em.GetEventDurationForLevel(evType, 1);
                        card.durationInfoText.text = $"{d1:0.0}s";
                        card.durationInfoText.color = new Color(readableOnStrip.r, readableOnStrip.g, readableOnStrip.b, 0.80f);
                    }
                    else if (maxed)
                    {
                        float dMax = em.GetEventDurationForLevel(evType, maxLv);
                        card.durationInfoText.text = $"{dMax:0.0}s MAX";
                        card.durationInfoText.color = readableOnStrip;
                    }
                    else
                    {
                        float dCur = em.GetEventDurationForLevel(evType, lv);
                        float dNext = em.GetEventDurationForLevel(evType, lv + 1);
                        card.durationInfoText.text = $"{dCur:0.0}s > {dNext:0.0}s";
                        card.durationInfoText.color = readableOnStrip;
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

                Color buyBg = maxed ? MaxedGold : (locked ? (canAfford ? UnlockAmber : UnaffordableSlate) : (canAfford ? AffordableGreen : UnaffordableSlate));
                Color readableOnBuy = ThemeManager.GetReadableTextColor(buyBg, ThemeManager.DefaultDarkText, Color.white);

                if (card.buyButtonBg != null)
                {
                    card.buyButtonBg.color = buyBg;
                }

                // Action Button (UNLOCK + price / price / MAX)
                if (card.actionLabelText != null)
                {
                    card.actionLabelText.gameObject.SetActive(!maxed);
                    if (!maxed)
                    {
                        card.actionLabelText.text = locked ? "UNLOCK" : "UP";
                        card.actionLabelText.color = readableOnBuy;
                    }
                }

                if (card.priceRowObject != null)
                {
                    card.priceRowObject.SetActive(!maxed);
                }

                if (card.costText != null && !maxed)
                {
                    card.costText.text = cost.ToString("N0");
                    card.costText.color = readableOnBuy;
                }

                if (card.maxLabelText != null)
                {
                    card.maxLabelText.gameObject.SetActive(maxed);
                    card.maxLabelText.text = "MAX";
                    card.maxLabelText.color = readableOnBuy;
                }

                if (card.buyButton != null)
                {
                    card.buyButton.interactable = !maxed;
                }

                if (card.buyButtonShadow != null)
                {
                    card.buyButtonShadow.effectColor = theme != null ? theme.shadowColor : inkCol;
                }
            }
        }
    }
}
