using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatchTheFruit
{
    /// <summary>
    /// Compact bottom-docked Neo-Pop Skin Picker with Mix-&-Match tabs (ALL / BG / BASKET / FRUIT).
    /// Leaves the upper ~58-62% of the screen completely open for Live Stage Preview.
    /// Zero redundant "IN USE" / "EQUIPPED" text labels — uses bold accent border + corner Check icon sprite.
    /// Bottom action button only appears when previewing an unequipped or unowned skin.
    /// </summary>
    public class SkinPickerUI : MonoBehaviour
    {
        [Header("Root & References")]
        [SerializeField] private GameObject drawerRoot;
        [SerializeField] private RectTransform cardContainer;
        [SerializeField] private ScrollRect scrollRect;
        [SerializeField] private ShopUI shopUI;

        [Header("Header Tabs & Close")]
        [SerializeField] private Button tabAllButton;
        [SerializeField] private Button tabBgButton;
        [SerializeField] private Button tabBasketButton;
        [SerializeField] private Button tabFruitButton;
        [SerializeField] private Button closeButton;

        [Header("Optional Preview Name (Compact)")]
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text previewNameText;
        [SerializeField] private TMP_Text previewStatusBadgeText;
        [SerializeField] private Image previewStatusBadgeBg;

        [Header("Bottom Action Bar (Hidden when already equipped)")]
        [SerializeField] private GameObject actionBarRoot;
        [SerializeField] private Button primaryActionButton;
        [SerializeField] private Image primaryActionBg;
        [SerializeField] private TMP_Text primaryActionLabel;
        [SerializeField] private Button secondaryShopButton;
        [SerializeField] private TMP_Text secondaryShopLabel;

        [Header("Styling Assets & UI Icons")]
        [SerializeField] private Sprite stickerFillSprite;
        [SerializeField] private Sprite stickerFrameSprite;
        [SerializeField] private Sprite checkIconSprite;
        [SerializeField] private Sprite lockIconSprite;
        [SerializeField] private TMP_FontAsset headingFont;
        [SerializeField] private TMP_FontAsset bodyFont;
        [SerializeField] private Material headingMaterial;
        [SerializeField] private Material bodyMaterial;

        [Header("Optional Hide While Open")]
        [SerializeField] private GameObject hideWhileOpenA;
        [SerializeField] private GameObject hideWhileOpenB;

        private class CardView
        {
            public int themeIndex;
            public ThemeDefinition theme;
            public Button button;
            public Image bg;
            public Image frame;
            public RectTransform previewRoot;
            public TMP_Text nameText;
            public GameObject checkBadge;
            public Image checkBadgeBg;
            public GameObject lockBadge;
            public GameObject trialTag;
        }

        private readonly List<CardView> _cards = new List<CardView>();
        private SkinSlot _activeTab = SkinSlot.All;
        private int _previewIndex;

        private int _savedBgBeforeOpen;
        private int _savedBasketBeforeOpen;
        private int _savedFruitBeforeOpen;
        private int _savedPresetBeforeOpen;
        private bool _isOpen;
        private BasketController _cachedBasket;
        private Vector3 _basketPosBeforeOpen;
        private bool _hasSavedBasketPos;

        public bool IsOpen => _isOpen;
        public SkinSlot ActiveTab => _activeTab;

        public event Action<bool> OnDrawerVisibilityChanged;

        private static readonly Color ColEquip = new Color(0.11f, 0.78f, 0.38f, 1f);
        private static readonly Color ColTrial = new Color(0.00f, 0.72f, 0.92f, 1f);
        private static readonly Color ColShopAmber = new Color(1.00f, 0.56f, 0.08f, 1f);
        private static readonly Color ColInk = new Color(0.094f, 0.133f, 0.180f, 1f);
        private static readonly Color ColCream = new Color(1.00f, 0.957f, 0.863f, 1f);

        private void Awake()
        {
            WireTabButton(tabAllButton, SkinSlot.All);
            WireTabButton(tabBgButton, SkinSlot.Bg);
            WireTabButton(tabBasketButton, SkinSlot.Basket);
            WireTabButton(tabFruitButton, SkinSlot.Fruit);

            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(CloseWithoutSavingPreview);
            }
            if (primaryActionButton != null)
            {
                primaryActionButton.onClick.RemoveAllListeners();
                primaryActionButton.onClick.AddListener(OnPrimaryActionClicked);
            }
            if (secondaryShopButton != null)
            {
                secondaryShopButton.onClick.RemoveAllListeners();
                secondaryShopButton.onClick.AddListener(OnOpenShopClicked);
            }
            if (drawerRoot != null)
            {
                drawerRoot.SetActive(false);
            }
        }

        private void OnEnable()
        {
            if (SkinManager.Instance != null)
            {
                SkinManager.Instance.OnSkinsChanged += HandleSkinsChanged;
            }
        }

        private void OnDisable()
        {
            if (SkinManager.Instance != null)
            {
                SkinManager.Instance.OnSkinsChanged -= HandleSkinsChanged;
            }
        }

        private void HandleSkinsChanged()
        {
            if (!_isOpen) return;
            RefreshTabVisuals();
            RefreshAllCards();
            RefreshActionBar();
        }

        private void WireTabButton(Button btn, SkinSlot slot)
        {
            if (btn == null) return;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => SwitchTab(slot, playSound: true));
        }

        public void Open()
        {
            OpenTab(SkinSlot.All);
        }

        public void OpenTab(SkinSlot tab)
        {
            var tm = ThemeManager.Instance;
            if (tm == null || tm.Themes == null || tm.Themes.Length == 0) return;

            _savedBgBeforeOpen = tm.BgIndex;
            _savedBasketBeforeOpen = tm.BasketIndex;
            _savedFruitBeforeOpen = tm.FruitIndex;
            _savedPresetBeforeOpen = tm.PresetIndex;
            _activeTab = tab;
            _previewIndex = GetSavedIndexForSlot(tab);
            _isOpen = true;

            if (hideWhileOpenA != null) hideWhileOpenA.SetActive(false);
            if (hideWhileOpenB != null) hideWhileOpenB.SetActive(false);

            // Hide legacy redundant status badge if still wired
            if (previewStatusBadgeBg != null) previewStatusBadgeBg.gameObject.SetActive(false);
            if (titleText != null) titleText.gameObject.SetActive(false);

            if (drawerRoot != null)
            {
                drawerRoot.SetActive(true);
                drawerRoot.transform.SetAsLastSibling();
            }

            LiftBasketForLivePreview(true);

            RebuildCardsForActiveTab();
            RefreshTabVisuals();
            RefreshAllCards();
            RefreshActionBar();
            ScrollToCard(_previewIndex);

            AudioManager.Instance?.PlayStickerTap();
            OnDrawerVisibilityChanged?.Invoke(true);
        }

        public void SwitchTab(SkinSlot tab, bool playSound = true)
        {
            var tm = ThemeManager.Instance;
            if (tm == null || tm.Themes == null || tm.Themes.Length == 0) return;

            // When switching tabs, restore unsaved preview from previous tab so live stage reflects actual equipped mix
            tm.ApplyMix(_savedBgBeforeOpen, _savedBasketBeforeOpen, _savedFruitBeforeOpen, _savedPresetBeforeOpen, save: false);

            _activeTab = tab;
            _previewIndex = GetSavedIndexForSlot(tab);

            RebuildCardsForActiveTab();
            RefreshTabVisuals();
            RefreshAllCards();
            RefreshActionBar();
            ScrollToCard(_previewIndex);

            if (playSound) AudioManager.Instance?.PlayStickerTap();
        }

        public void CloseWithoutSavingPreview()
        {
            CloseInternal(revertUnsaved: true);
            AudioManager.Instance?.PlayButtonClick();
        }

        public void CloseAndKeepEquipped()
        {
            CloseInternal(revertUnsaved: false);
        }

        private void CloseInternal(bool revertUnsaved)
        {
            if (!_isOpen) return;
            _isOpen = false;

            var tm = ThemeManager.Instance;
            if (revertUnsaved && tm != null)
            {
                tm.ApplyMix(_savedBgBeforeOpen, _savedBasketBeforeOpen, _savedFruitBeforeOpen, _savedPresetBeforeOpen, save: false);
            }

            if (drawerRoot != null) drawerRoot.SetActive(false);
            if (hideWhileOpenA != null) hideWhileOpenA.SetActive(true);
            if (hideWhileOpenB != null) hideWhileOpenB.SetActive(true);

            LiftBasketForLivePreview(false);

            OnDrawerVisibilityChanged?.Invoke(false);
        }

        private void LiftBasketForLivePreview(bool liftUp)
        {
            if (_cachedBasket == null)
                _cachedBasket = FindAnyObjectByType<BasketController>(FindObjectsInactive.Include);
            if (_cachedBasket == null) return;

            if (liftUp)
            {
                if (!_hasSavedBasketPos)
                {
                    _basketPosBeforeOpen = _cachedBasket.transform.position;
                    _hasSavedBasketPos = true;
                }
                Camera cam = Camera.main;
                if (cam != null)
                {
                    float z = Mathf.Abs(cam.transform.position.z - _cachedBasket.transform.position.z);
                    Vector3 stagePos = cam.ViewportToWorldPoint(new Vector3(0.50f, 0.54f, z));
                    stagePos.z = _basketPosBeforeOpen.z;
                    _cachedBasket.transform.position = stagePos;
                }
            }
            else if (_hasSavedBasketPos)
            {
                _cachedBasket.transform.position = _basketPosBeforeOpen;
                _hasSavedBasketPos = false;
            }
        }

        private int GetSavedIndexForSlot(SkinSlot slot)
        {
            switch (slot)
            {
                case SkinSlot.Bg: return _savedBgBeforeOpen;
                case SkinSlot.Basket: return _savedBasketBeforeOpen;
                case SkinSlot.Fruit: return _savedFruitBeforeOpen;
                default: return _savedPresetBeforeOpen;
            }
        }

        private bool IsCardEquippedForActiveTab(int themeIndex)
        {
            switch (_activeTab)
            {
                case SkinSlot.All:
                    return themeIndex == _savedBgBeforeOpen
                        && themeIndex == _savedBasketBeforeOpen
                        && themeIndex == _savedFruitBeforeOpen;
                case SkinSlot.Bg:
                    return themeIndex == _savedBgBeforeOpen;
                case SkinSlot.Basket:
                    return themeIndex == _savedBasketBeforeOpen;
                case SkinSlot.Fruit:
                    return themeIndex == _savedFruitBeforeOpen;
                default:
                    return false;
            }
        }

        private void RebuildCardsForActiveTab()
        {
            if (cardContainer == null) return;
            var tm = ThemeManager.Instance;
            if (tm == null || tm.Themes == null) return;

            for (int i = cardContainer.childCount - 1; i >= 0; i--)
            {
                Destroy(cardContainer.GetChild(i).gameObject);
            }
            _cards.Clear();

            for (int i = 0; i < tm.Themes.Length; i++)
            {
                ThemeDefinition theme = tm.Themes[i];
                if (theme == null) continue;
                CreateThemeCard(i, theme);
            }
        }

        private void CreateThemeCard(int index, ThemeDefinition theme)
        {
            const float cardW = 196f;
            const float cardH = 248f;

            GameObject cardGo = new GameObject($"SkinCard_{_activeTab}_{theme.themeId}",
                typeof(RectTransform), typeof(Image), typeof(Shadow), typeof(Button));
            cardGo.transform.SetParent(cardContainer, false);

            var rt = cardGo.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(cardW, cardH);

            var le = cardGo.AddComponent<LayoutElement>();
            le.preferredWidth = cardW;
            le.preferredHeight = cardH;
            le.minWidth = cardW;
            le.minHeight = cardH;

            var bg = cardGo.GetComponent<Image>();
            bg.sprite = stickerFillSprite;
            bg.type = stickerFillSprite != null ? Image.Type.Sliced : Image.Type.Simple;
            bg.color = theme.primaryBgColor;
            bg.raycastTarget = true;

            var shadow = cardGo.GetComponent<Shadow>();
            shadow.effectColor = ColInk;
            shadow.effectDistance = new Vector2(5f, -5f);

            // Preview area (top 72%)
            GameObject previewGo = new GameObject("Preview", typeof(RectTransform));
            previewGo.transform.SetParent(cardGo.transform, false);
            var pRt = previewGo.GetComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0.08f, 0.25f);
            pRt.anchorMax = new Vector2(0.92f, 0.92f);
            pRt.offsetMin = Vector2.zero;
            pRt.offsetMax = Vector2.zero;

            BuildSlotPreview(previewGo.transform, theme, _activeTab);

            // Theme Short Name at bottom (auto-contrast!)
            Color readableCardName = ThemeManager.EnsureReadableTextColor(
                theme.primaryBgColor, theme.textOnPrimaryColor, ThemeManager.DefaultDarkText, Color.white);
            var nameTmp = CreateText("Name", cardGo.transform, headingFont, headingMaterial,
                theme.shortTabLabel, 24f, readableCardName, TextAlignmentOptions.Center);
            nameTmp.enableAutoSizing = true;
            nameTmp.fontSizeMin = 15f;
            nameTmp.fontSizeMax = 24f;
            nameTmp.rectTransform.anchorMin = new Vector2(0.06f, 0.04f);
            nameTmp.rectTransform.anchorMax = new Vector2(0.94f, 0.23f);
            nameTmp.rectTransform.offsetMin = Vector2.zero;
            nameTmp.rectTransform.offsetMax = Vector2.zero;

            // Crisp outer frame (recolored to theme Accent when equipped/previewing)
            GameObject frameGo = new GameObject("Frame", typeof(RectTransform), typeof(Image));
            frameGo.transform.SetParent(cardGo.transform, false);
            var fRt = frameGo.GetComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero;
            fRt.anchorMax = Vector2.one;
            fRt.offsetMin = Vector2.zero;
            fRt.offsetMax = Vector2.zero;
            var frame = frameGo.GetComponent<Image>();
            frame.sprite = stickerFrameSprite;
            frame.type = stickerFrameSprite != null ? Image.Type.Sliced : Image.Type.Simple;
            frame.color = ColInk;
            frame.raycastTarget = false;

            // Corner Check Badge (only shown on EQUIPPED card — zero repeated "EQUIPPED" text!)
            GameObject checkGo = new GameObject("CheckBadge", typeof(RectTransform), typeof(Image), typeof(Shadow));
            checkGo.transform.SetParent(cardGo.transform, false);
            var ckRt = checkGo.GetComponent<RectTransform>();
            ckRt.anchorMin = new Vector2(1f, 1f);
            ckRt.anchorMax = new Vector2(1f, 1f);
            ckRt.pivot = new Vector2(0.5f, 0.5f);
            ckRt.anchoredPosition = new Vector2(-12f, -12f);
            ckRt.sizeDelta = new Vector2(44f, 44f);
            var ckBg = checkGo.GetComponent<Image>();
            ckBg.sprite = stickerFillSprite;
            ckBg.type = stickerFillSprite != null ? Image.Type.Sliced : Image.Type.Simple;
            ckBg.color = ColEquip;
            ckBg.raycastTarget = false;
            var ckShadow = checkGo.GetComponent<Shadow>();
            ckShadow.effectColor = ColInk;
            ckShadow.effectDistance = new Vector2(3f, -3f);

            var ckIcon = CreateImage("CheckIcon", checkGo.transform, Color.white);
            ckIcon.sprite = checkIconSprite;
            ckIcon.preserveAspect = true;
            ckIcon.rectTransform.anchorMin = new Vector2(0.16f, 0.16f);
            ckIcon.rectTransform.anchorMax = new Vector2(0.84f, 0.84f);
            ckIcon.rectTransform.offsetMin = Vector2.zero;
            ckIcon.rectTransform.offsetMax = Vector2.zero;
            checkGo.SetActive(false);

            // Corner Lock Badge (only shown on unowned locked cards)
            GameObject lockGo = new GameObject("LockBadge", typeof(RectTransform), typeof(Image));
            lockGo.transform.SetParent(cardGo.transform, false);
            var lkRt = lockGo.GetComponent<RectTransform>();
            lkRt.anchorMin = new Vector2(1f, 1f);
            lkRt.anchorMax = new Vector2(1f, 1f);
            lkRt.pivot = new Vector2(0.5f, 0.5f);
            lkRt.anchoredPosition = new Vector2(-14f, -14f);
            lkRt.sizeDelta = new Vector2(40f, 40f);
            var lkBg = lockGo.GetComponent<Image>();
            lkBg.sprite = stickerFillSprite;
            lkBg.type = stickerFillSprite != null ? Image.Type.Sliced : Image.Type.Simple;
            lkBg.color = ColInk;
            lkBg.raycastTarget = false;

            var lkIcon = CreateImage("LockIcon", lockGo.transform, ColCream);
            lkIcon.sprite = lockIconSprite;
            lkIcon.preserveAspect = true;
            lkIcon.rectTransform.anchorMin = new Vector2(0.18f, 0.18f);
            lkIcon.rectTransform.anchorMax = new Vector2(0.82f, 0.82f);
            lkIcon.rectTransform.offsetMin = Vector2.zero;
            lkIcon.rectTransform.offsetMax = Vector2.zero;
            lockGo.SetActive(false);

            // Tiny Trial tag (only if active trial)
            GameObject trialGo = new GameObject("TrialTag", typeof(RectTransform), typeof(Image));
            trialGo.transform.SetParent(cardGo.transform, false);
            var trRt = trialGo.GetComponent<RectTransform>();
            trRt.anchorMin = new Vector2(0f, 1f);
            trRt.anchorMax = new Vector2(0f, 1f);
            trRt.pivot = new Vector2(0f, 1f);
            trRt.anchoredPosition = new Vector2(8f, -8f);
            trRt.sizeDelta = new Vector2(74f, 26f);
            var trBg = trialGo.GetComponent<Image>();
            trBg.color = ColTrial;
            trBg.raycastTarget = false;
            var trTxt = CreateText("Txt", trialGo.transform, bodyFont, bodyMaterial, "TRIAL", 15f, Color.white, TextAlignmentOptions.Center);
            trTxt.rectTransform.anchorMin = Vector2.zero;
            trTxt.rectTransform.anchorMax = Vector2.one;
            trTxt.rectTransform.offsetMin = Vector2.zero;
            trTxt.rectTransform.offsetMax = Vector2.zero;
            trialGo.SetActive(false);

            int capturedIdx = index;
            var btn = cardGo.GetComponent<Button>();
            btn.targetGraphic = bg;
            btn.onClick.AddListener(() => SelectPreview(capturedIdx, playSound: true));

            _cards.Add(new CardView
            {
                themeIndex = index,
                theme = theme,
                button = btn,
                bg = bg,
                frame = frame,
                previewRoot = pRt,
                nameText = nameTmp,
                checkBadge = checkGo,
                checkBadgeBg = ckBg,
                lockBadge = lockGo,
                trialTag = trialGo
            });
        }

        private static void BuildSlotPreview(Transform parent, ThemeDefinition theme, SkinSlot slot)
        {
            switch (slot)
            {
                case SkinSlot.All:
                {
                    // Combo thumbnail: cropped BG + basket floating in front + accent stripe
                    var bgMask = new GameObject("BgMask", typeof(RectTransform), typeof(RectMask2D), typeof(Image));
                    bgMask.transform.SetParent(parent, false);
                    var bmRt = bgMask.GetComponent<RectTransform>();
                    bmRt.anchorMin = Vector2.zero;
                    bmRt.anchorMax = Vector2.one;
                    bmRt.offsetMin = Vector2.zero;
                    bmRt.offsetMax = Vector2.zero;
                    var bmImg = bgMask.GetComponent<Image>();
                    bmImg.color = theme.cameraClearColor;
                    bmImg.raycastTarget = false;

                    if (theme.backgroundSprite != null)
                    {
                        var bgImg = CreateImage("BgSprite", bgMask.transform, Color.white);
                        bgImg.sprite = theme.backgroundSprite;
                        bgImg.preserveAspect = false;
                        bgImg.rectTransform.anchorMin = Vector2.zero;
                        bgImg.rectTransform.anchorMax = Vector2.one;
                        bgImg.rectTransform.offsetMin = Vector2.zero;
                        bgImg.rectTransform.offsetMax = Vector2.zero;
                    }

                    var stripe = CreateImage("AccentStrip", bgMask.transform, theme.accentColor);
                    stripe.rectTransform.anchorMin = new Vector2(0f, 0f);
                    stripe.rectTransform.anchorMax = new Vector2(1f, 0.14f);
                    stripe.rectTransform.offsetMin = Vector2.zero;
                    stripe.rectTransform.offsetMax = Vector2.zero;

                    if (theme.basketSprite != null)
                    {
                        var basket = CreateImage("Basket", parent, Color.white);
                        basket.sprite = theme.basketSprite;
                        basket.preserveAspect = true;
                        basket.rectTransform.anchorMin = new Vector2(0.08f, 0.08f);
                        basket.rectTransform.anchorMax = new Vector2(0.92f, 0.88f);
                        basket.rectTransform.offsetMin = Vector2.zero;
                        basket.rectTransform.offsetMax = Vector2.zero;
                    }
                    break;
                }

                case SkinSlot.Bg:
                {
                    // Clean 1080x1920 vertical crop BG preview
                    var bgMask = new GameObject("BgCropMask", typeof(RectTransform), typeof(RectMask2D), typeof(Image));
                    bgMask.transform.SetParent(parent, false);
                    var bmRt = bgMask.GetComponent<RectTransform>();
                    bmRt.anchorMin = new Vector2(0.14f, 0.0f);
                    bmRt.anchorMax = new Vector2(0.86f, 1.0f);
                    bmRt.offsetMin = Vector2.zero;
                    bmRt.offsetMax = Vector2.zero;
                    var bmImg = bgMask.GetComponent<Image>();
                    bmImg.color = theme.cameraClearColor;
                    bmImg.raycastTarget = false;

                    if (theme.backgroundSprite != null)
                    {
                        var bgImg = CreateImage("BgSprite", bgMask.transform, Color.white);
                        bgImg.sprite = theme.backgroundSprite;
                        bgImg.preserveAspect = true;
                        bgImg.rectTransform.anchorMin = Vector2.zero;
                        bgImg.rectTransform.anchorMax = Vector2.one;
                        bgImg.rectTransform.offsetMin = Vector2.zero;
                        bgImg.rectTransform.offsetMax = Vector2.zero;
                        var arf = bgImg.gameObject.AddComponent<AspectRatioFitter>();
                        arf.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                        float r = theme.backgroundSprite.rect.width / Mathf.Max(1f, theme.backgroundSprite.rect.height);
                        arf.aspectRatio = r;
                    }
                    break;
                }

                case SkinSlot.Basket:
                {
                    // Real basket sprite with clean alpha
                    var basket = CreateImage("BasketSprite", parent, Color.white);
                    basket.sprite = theme.basketSprite;
                    basket.preserveAspect = true;
                    basket.rectTransform.anchorMin = new Vector2(0.04f, 0.06f);
                    basket.rectTransform.anchorMax = new Vector2(0.96f, 0.94f);
                    basket.rectTransform.offsetMin = Vector2.zero;
                    basket.rectTransform.offsetMax = Vector2.zero;
                    break;
                }

                case SkinSlot.Fruit:
                {
                    // Cluster of 3 signature fruits: Apple, Watermelon, Bomb
                    Sprite watermelon = theme.GetFruitSprite(FruitType.Watermelon);
                    Sprite apple = theme.GetFruitSprite(FruitType.Apple);
                    Sprite bomb = theme.GetFruitSprite(FruitType.Bomb);

                    if (watermelon != null)
                    {
                        var wm = CreateImage("Watermelon", parent, Color.white);
                        wm.sprite = watermelon;
                        wm.preserveAspect = true;
                        wm.rectTransform.anchorMin = new Vector2(0.18f, 0.34f);
                        wm.rectTransform.anchorMax = new Vector2(0.82f, 0.96f);
                        wm.rectTransform.offsetMin = Vector2.zero;
                        wm.rectTransform.offsetMax = Vector2.zero;
                    }
                    if (apple != null)
                    {
                        var ap = CreateImage("Apple", parent, Color.white);
                        ap.sprite = apple;
                        ap.preserveAspect = true;
                        ap.rectTransform.anchorMin = new Vector2(0.02f, 0.04f);
                        ap.rectTransform.anchorMax = new Vector2(0.54f, 0.56f);
                        ap.rectTransform.offsetMin = Vector2.zero;
                        ap.rectTransform.offsetMax = Vector2.zero;
                    }
                    if (bomb != null)
                    {
                        var bm = CreateImage("Bomb", parent, Color.white);
                        bm.sprite = bomb;
                        bm.preserveAspect = true;
                        bm.rectTransform.anchorMin = new Vector2(0.46f, 0.04f);
                        bm.rectTransform.anchorMax = new Vector2(0.98f, 0.56f);
                        bm.rectTransform.offsetMin = Vector2.zero;
                        bm.rectTransform.offsetMax = Vector2.zero;
                    }
                    break;
                }
            }
        }

        private void SelectPreview(int index, bool playSound)
        {
            var tm = ThemeManager.Instance;
            if (tm == null || tm.Themes == null || index < 0 || index >= tm.Themes.Length) return;

            _previewIndex = index;

            // Live preview ONLY the selected slot (or all 3 on ALL tab!)
            switch (_activeTab)
            {
                case SkinSlot.All:
                    tm.ApplyTheme(index, save: false);
                    break;
                case SkinSlot.Bg:
                    tm.ApplyMix(index, _savedBasketBeforeOpen, _savedFruitBeforeOpen, index, save: false);
                    break;
                case SkinSlot.Basket:
                    tm.ApplyMix(_savedBgBeforeOpen, index, _savedFruitBeforeOpen, _savedPresetBeforeOpen, save: false);
                    break;
                case SkinSlot.Fruit:
                    tm.ApplyMix(_savedBgBeforeOpen, _savedBasketBeforeOpen, index, _savedPresetBeforeOpen, save: false);
                    break;
            }

            if (playSound) AudioManager.Instance?.PlayStickerTap();

            RefreshTabVisuals();
            RefreshAllCards();
            RefreshActionBar();
        }

        private void RefreshTabVisuals()
        {
            var tm = ThemeManager.Instance;
            ThemeDefinition preset = tm != null ? tm.PresetTheme : null;
            Color accent = preset != null ? preset.accentColor : new Color(1.00f, 0.23f, 0.31f, 1f);
            Color onAccent = preset != null ? preset.textOnAccentColor : Color.white;
            Color primary = preset != null ? preset.primaryBgColor : ColCream;
            Color ink = preset != null ? preset.inkAndSecondaryColor : ColInk;

            StyleTabButton(tabAllButton, _activeTab == SkinSlot.All, accent, onAccent, primary, ink);
            StyleTabButton(tabBgButton, _activeTab == SkinSlot.Bg, accent, onAccent, primary, ink);
            StyleTabButton(tabBasketButton, _activeTab == SkinSlot.Basket, accent, onAccent, primary, ink);
            StyleTabButton(tabFruitButton, _activeTab == SkinSlot.Fruit, accent, onAccent, primary, ink);
        }

        private static void StyleTabButton(Button btn, bool active, Color accent, Color onAccent, Color primary, Color ink)
        {
            if (btn == null) return;
            Color bg = active ? accent : primary;
            var img = btn.GetComponent<Image>();
            if (img != null) img.color = bg;
            var tmp = btn.GetComponentInChildren<TMP_Text>();
            if (tmp != null)
            {
                Color preferred = active ? onAccent : ink;
                tmp.color = ThemeManager.EnsureReadableTextColor(bg, preferred, ThemeManager.DefaultDarkText, Color.white);
            }
            btn.transform.localScale = Vector3.one * (active ? 1.04f : 0.96f);
        }

        private void RefreshAllCards()
        {
            var skinMgr = SkinManager.Instance;
            var tm = ThemeManager.Instance;
            Color accent = (tm != null && tm.PresetTheme != null)
                ? tm.PresetTheme.accentColor
                : new Color(1.00f, 0.23f, 0.31f, 1f);
            Color ink = (tm != null && tm.PresetTheme != null)
                ? tm.PresetTheme.inkAndSecondaryColor
                : ColInk;

            for (int i = 0; i < _cards.Count; i++)
            {
                CardView c = _cards[i];
                bool isPreview = c.themeIndex == _previewIndex;
                bool isEquipped = IsCardEquippedForActiveTab(c.themeIndex);
                bool owned = skinMgr == null || skinMgr.IsThemeOwned(c.themeIndex);
                bool onTrial = skinMgr != null && skinMgr.IsThemeOnTrial(c.themeIndex);

                if (c.frame != null)
                {
                    if (isEquipped || isPreview)
                        c.frame.color = accent;
                    else
                        c.frame.color = ink;
                }
                if (c.bg != null)
                {
                    c.bg.rectTransform.localScale = Vector3.one * (isPreview ? 1.05f : 0.96f);
                }

                if (c.checkBadge != null)
                {
                    c.checkBadge.SetActive(isEquipped);
                    if (c.checkBadgeBg != null)
                    {
                        c.checkBadgeBg.color = accent;
                        var ckIcon = c.checkBadge.transform.Find("CheckIcon")?.GetComponent<Image>();
                        if (ckIcon != null)
                        {
                            ckIcon.color = ThemeManager.GetReadableTextColor(accent, ThemeManager.DefaultDarkText, Color.white);
                        }
                    }
                }
                if (c.lockBadge != null)
                {
                    c.lockBadge.SetActive(!owned && !onTrial && !isEquipped);
                }
                if (c.trialTag != null)
                {
                    c.trialTag.SetActive(onTrial && !isEquipped);
                }
            }
        }

        private void RefreshActionBar()
        {
            var tm = ThemeManager.Instance;
            if (tm == null || tm.Themes == null || _previewIndex < 0 || _previewIndex >= tm.Themes.Length) return;

            ThemeDefinition theme = tm.Themes[_previewIndex];
            var skinMgr = SkinManager.Instance;
            bool owned = skinMgr == null || skinMgr.IsThemeOwned(_previewIndex);
            bool onTrial = skinMgr != null && skinMgr.IsThemeOnTrial(_previewIndex);
            bool isEquipped = IsCardEquippedForActiveTab(_previewIndex);
            ThemePackDefinition pack = skinMgr != null ? skinMgr.FindPackContainingTheme(_previewIndex) : null;
            bool canTryAd = !owned && !onTrial && pack != null && pack.allowAdTrial
                && AdManager.Instance != null && AdManager.Instance.IsRewardedAdReady();

            if (closeButton != null)
            {
                var closeBg = closeButton.GetComponent<Image>();
                var closeIcon = closeButton.transform.Find("Icon")?.GetComponent<Image>();
                if (closeBg != null && closeIcon != null)
                {
                    closeIcon.color = ThemeManager.GetReadableTextColor(closeBg.color, ThemeManager.DefaultDarkText, Color.white);
                }
            }
            if (previewNameText != null)
            {
                previewNameText.text = theme != null ? theme.shortTabLabel : string.Empty;
            }

            // ONLY show action button when NOT already equipped! Zero redundant "IN USE" labels!
            bool showActionBar = !isEquipped;
            if (actionBarRoot != null) actionBarRoot.SetActive(showActionBar);

            if (primaryActionButton != null)
            {
                primaryActionButton.gameObject.SetActive(showActionBar);
            }

            if (!showActionBar)
            {
                if (secondaryShopButton != null) secondaryShopButton.gameObject.SetActive(false);
                return;
            }

            if (primaryActionButton != null && primaryActionBg != null && primaryActionLabel != null)
            {
                primaryActionButton.interactable = true;
                if (owned || onTrial)
                {
                    primaryActionBg.color = ColEquip;
                    primaryActionLabel.text = "EQUIP";
                    primaryActionLabel.color = ThemeManager.GetReadableTextColor(ColEquip, ThemeManager.DefaultDarkText, Color.white);
                }
                else if (canTryAd)
                {
                    primaryActionBg.color = ColTrial;
                    primaryActionLabel.text = "TRY 1 RUN (AD)";
                    primaryActionLabel.color = ThemeManager.GetReadableTextColor(ColTrial, ThemeManager.DefaultDarkText, Color.white);
                }
                else
                {
                    primaryActionBg.color = ColShopAmber;
                    primaryActionLabel.text = (pack != null && !string.IsNullOrWhiteSpace(pack.priceLabel))
                        ? $"BUY • {pack.priceLabel}"
                        : "GET IN SHOP";
                    primaryActionLabel.color = ThemeManager.GetReadableTextColor(ColShopAmber, ThemeManager.DefaultDarkText, Color.white);
                }
            }

            if (secondaryShopButton != null)
            {
                bool showShopBtn = !owned && canTryAd;
                secondaryShopButton.gameObject.SetActive(showShopBtn);
                if (secondaryShopLabel != null) secondaryShopLabel.text = "SHOP";
            }
        }

        private void OnPrimaryActionClicked()
        {
            var tm = ThemeManager.Instance;
            var skinMgr = SkinManager.Instance;
            if (tm == null) return;

            bool owned = skinMgr == null || skinMgr.IsThemeOwned(_previewIndex);
            bool onTrial = skinMgr != null && skinMgr.IsThemeOnTrial(_previewIndex);

            if (owned || onTrial)
            {
                switch (_activeTab)
                {
                    case SkinSlot.All:
                        tm.ApplyTheme(_previewIndex, save: owned);
                        _savedBgBeforeOpen = _savedBasketBeforeOpen = _savedFruitBeforeOpen = _savedPresetBeforeOpen = _previewIndex;
                        break;
                    case SkinSlot.Bg:
                        tm.ApplyMix(_previewIndex, _savedBasketBeforeOpen, _savedFruitBeforeOpen, _previewIndex, save: owned);
                        _savedBgBeforeOpen = _previewIndex;
                        _savedPresetBeforeOpen = _previewIndex;
                        break;
                    case SkinSlot.Basket:
                        tm.ApplyMix(_savedBgBeforeOpen, _previewIndex, _savedFruitBeforeOpen, _savedPresetBeforeOpen, save: owned);
                        _savedBasketBeforeOpen = _previewIndex;
                        break;
                    case SkinSlot.Fruit:
                        tm.ApplyMix(_savedBgBeforeOpen, _savedBasketBeforeOpen, _previewIndex, _savedPresetBeforeOpen, save: owned);
                        _savedFruitBeforeOpen = _previewIndex;
                        break;
                }

                AudioManager.Instance?.PlayEventUnlock();
                RefreshTabVisuals();
                RefreshAllCards();
                RefreshActionBar();
                return;
            }

            ThemePackDefinition pack = skinMgr != null ? skinMgr.FindPackContainingTheme(_previewIndex) : null;
            bool canTryAd = pack != null && pack.allowAdTrial
                && AdManager.Instance != null && AdManager.Instance.IsRewardedAdReady();

            if (canTryAd)
            {
                AdManager.Instance.ShowRewardedAd(
                    onRewardEarned: () =>
                    {
                        skinMgr.StartPackTrial(pack);
                        _savedBgBeforeOpen = _savedBasketBeforeOpen = _savedFruitBeforeOpen = _savedPresetBeforeOpen = _previewIndex;
                        AudioManager.Instance?.PlayEventUnlock();
                        RefreshAllCards();
                        RefreshActionBar();
                    },
                    onAdClosed: null);
            }
            else
            {
                OnOpenShopClicked();
            }
        }

        private void OnOpenShopClicked()
        {
            CloseWithoutSavingPreview();
            if (shopUI != null)
            {
                shopUI.OpenShopTab(ShopUI.ShopSectionTab.Packs);
            }
        }

        private void ScrollToCard(int index)
        {
            if (scrollRect == null || _cards.Count <= 1) return;
            float t = Mathf.Clamp01((float)index / (_cards.Count - 1));
            scrollRect.horizontalNormalizedPosition = t;
        }

        private static Image CreateImage(string name, Transform parent, Color col)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = col;
            img.raycastTarget = false;
            return img;
        }

        private static TMP_Text CreateText(string name, Transform parent, TMP_FontAsset font, Material mat,
            string content, float size, Color col, TextAlignmentOptions align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            if (mat != null) tmp.fontSharedMaterial = mat;
            tmp.text = content;
            tmp.fontSize = size;
            tmp.color = col;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            return tmp;
        }
    }
}
