using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CatchTheFruit
{
    /// <summary>
    /// Switches Catch the Fruit smoothly between Portrait (original handcrafted layout)
    /// and Landscape (2-column menu, compact HUD, auto-fitted modals, full-bleed background).
    /// Caches exact Portrait RectTransform values on first bind so Portrait stays 100% unchanged.
    /// </summary>
    [ExecuteAlways]
    public class ResponsiveLayoutController : MonoBehaviour
    {
        public static ResponsiveLayoutController Instance { get; private set; }

        [Header("Core References")]
        [SerializeField] private Canvas targetCanvas;
        [SerializeField] private CanvasScaler canvasScaler;
        [SerializeField] private Camera targetCamera;
        [SerializeField] private UIManager uiManager;

        [Header("Environment References")]
        [SerializeField] private SpriteRenderer backgroundRenderer;
        [SerializeField] private SpriteRenderer backgroundOverlayRenderer;
        [SerializeField] private Transform bgCenterSunburst;
        [SerializeField] private EventTransitionController eventTransitionController;
        [SerializeField] private CloudParallax cloudParallax;

        [Header("Canvas Scaler Settings")]
        [SerializeField] private Vector2 portraitReferenceResolution = new Vector2(1080f, 1920f);
        [SerializeField] [Range(0f, 1f)] private float portraitMatch = 0.5f;
        [SerializeField] private Vector2 landscapeReferenceResolution = new Vector2(1920f, 1080f);
        [SerializeField] [Range(0f, 1f)] private float landscapeMatch = 1.0f;

        [Header("Landscape Tuning")]
        [SerializeField] private float landscapeModalMaxHeight = 880f;
        [SerializeField] private float backgroundOverscan = 1.05f;
        [SerializeField] private bool applyInEditMode = true;

        private struct RectSnapshot
        {
            public RectTransform rect;
            public Vector2 anchorMin;
            public Vector2 anchorMax;
            public Vector2 pivot;
            public Vector2 anchoredPosition;
            public Vector2 sizeDelta;
            public Vector3 localScale;
        }

        private readonly List<RectSnapshot> _snapshots = new List<RectSnapshot>();
        private readonly Dictionary<RectTransform, RectSnapshot> _snapshotMap = new Dictionary<RectTransform, RectSnapshot>();

        private Vector3 _bgPortraitScale = Vector3.one;
        private Vector3 _bgOverlayPortraitScale = Vector3.one;
        private Vector3 _sunburstPortraitScale = Vector3.one;
        private bool _envCached;
        private bool _uiCached;

        private bool _isLandscape;
        private int _lastWidth = -1;
        private int _lastHeight = -1;
        private float _lastOrthoSize = -1f;
        private Sprite _lastBgSprite;

        public bool IsLandscape => _isLandscape;

        private void Awake()
        {
            if (Application.isPlaying)
            {
                Instance = this;
                Screen.autorotateToPortrait = true;
                Screen.autorotateToPortraitUpsideDown = true;
                Screen.autorotateToLandscapeLeft = true;
                Screen.autorotateToLandscapeRight = true;
                Screen.orientation = ScreenOrientation.AutoRotation;
            }
            AutoResolveReferences();
            CacheInitialStates();
            ApplyLayout(true);
        }

        private void OnEnable()
        {
            AutoResolveReferences();
            CacheInitialStates();
            ApplyLayout(true);
        }

        private void GetViewportSize(out int w, out int h)
        {
            if (targetCamera != null && targetCamera.pixelWidth > 0 && targetCamera.pixelHeight > 0)
            {
                w = targetCamera.pixelWidth;
                h = targetCamera.pixelHeight;
                return;
            }
            w = Screen.width;
            h = Screen.height;
        }

        private void Update()
        {
            if (!Application.isPlaying && !applyInEditMode) return;

            GetViewportSize(out int w, out int h);
            float ortho = targetCamera != null ? targetCamera.orthographicSize : 5f;
            Sprite curBg = backgroundRenderer != null ? backgroundRenderer.sprite : null;

            if (w != _lastWidth || h != _lastHeight || !Mathf.Approximately(ortho, _lastOrthoSize) || curBg != _lastBgSprite)
            {
                ApplyLayout(false);
            }
        }

        public void AutoResolveReferences()
        {
            if (targetCanvas == null) targetCanvas = GetComponent<Canvas>();
            if (targetCanvas == null) targetCanvas = Object.FindFirstObjectByType<Canvas>();
            if (canvasScaler == null && targetCanvas != null) canvasScaler = targetCanvas.GetComponent<CanvasScaler>();
            if (targetCamera == null) targetCamera = Camera.main;
            if (uiManager == null && targetCanvas != null) uiManager = targetCanvas.GetComponent<UIManager>();

            if (backgroundRenderer == null)
            {
                var go = GameObject.Find("/Environment/Background");
                if (go != null) backgroundRenderer = go.GetComponent<SpriteRenderer>();
            }
            if (backgroundOverlayRenderer == null)
            {
                var go = GameObject.Find("/Environment/BackgroundOverlay");
                if (go != null) backgroundOverlayRenderer = go.GetComponent<SpriteRenderer>();
            }
            if (bgCenterSunburst == null)
            {
                var go = GameObject.Find("/Environment/BgCenterSunburst");
                if (go != null) bgCenterSunburst = go.transform;
            }
            if (eventTransitionController == null)
            {
                eventTransitionController = Object.FindFirstObjectByType<EventTransitionController>();
            }
            if (cloudParallax == null)
            {
                cloudParallax = Object.FindFirstObjectByType<CloudParallax>();
            }
        }

        private void CacheInitialStates()
        {
            if (!_envCached)
            {
                if (backgroundRenderer != null) _bgPortraitScale = backgroundRenderer.transform.localScale;
                if (backgroundOverlayRenderer != null) _bgOverlayPortraitScale = backgroundOverlayRenderer.transform.localScale;
                if (bgCenterSunburst != null) _sunburstPortraitScale = bgCenterSunburst.localScale;
                _envCached = backgroundRenderer != null || backgroundOverlayRenderer != null;
            }

            if (_uiCached || targetCanvas == null) return;

            Transform root = targetCanvas.transform;
            string[] paths =
            {
                // Main Menu
                "MainMenuPanel/MenuSafeContent/TitleLogo",
                "MainMenuPanel/MenuSafeContent/BasketMenuAnchor",
                "MainMenuPanel/ModeSelectorDeck",
                "MainMenuPanel/ModeSelectorDeck/CasualMainActionList/Btn_QuickPlay",
                "MainMenuPanel/ModeSelectorDeck/CasualMainActionList/Btn_AnotherMode",
                "MainMenuPanel/ModeSelectorDeck/CasualMainActionList/Btn_Upgrade",
                "MainMenuPanel/ModeSelectorDeck/CasualMainActionList/Btn_ChangeSkin",
                "MainMenuPanel/SkinPickerDrawer",

                // HUD
                "HUD_SafeArea/TopBarPanel",
                "HUD_SafeArea/ActiveEventPill",
                "HUD_SafeArea/DailyOrderHudPill",
                "HUD_SafeArea/CravingTargetHud",
                "HUD_SafeArea/EventBanner",

                // Shop
                "UpgradeShopPanel/ShopSafeContent/ShopTabBar",
                "UpgradeShopPanel/ShopSafeContent/ThemeSwitcherRow",
                "UpgradeShopPanel/ShopSafeContent/DiagonalStripsContainer",
                "UpgradeShopPanel/ShopSafeContent/PacksSectionRoot",
                "UpgradeShopPanel/ShopSafeContent/GachaSectionRoot",

                // Modals
                "PausePanel/PauseCard",
                "GameOverPanel/GameOverCard",
                "RevivePromptPanel/ReviveCard",
                "CoinPacksPanel/CoinPacksCard",
                "GachaResultOverlay/GachaResultCard",
                "GachaRatesPanel/RatesCard",
                "PurchaseConfirmPanel/ConfirmCard",
                "NoCoinsPanel/NoCoinsCard",
                "SkinPreviewPanel/PreviewCard",
                "DailyRewardPopupPanel/DailyRewardCard",
            };

            for (int i = 0; i < paths.Length; i++)
            {
                Transform t = root.Find(paths[i]);
                if (t is RectTransform rt)
                {
                    CaptureSnapshot(rt);
                }
            }

            _uiCached = _snapshots.Count > 0;
        }

        private void CaptureSnapshot(RectTransform rt)
        {
            if (rt == null || _snapshotMap.ContainsKey(rt)) return;
            var snap = new RectSnapshot
            {
                rect = rt,
                anchorMin = rt.anchorMin,
                anchorMax = rt.anchorMax,
                pivot = rt.pivot,
                anchoredPosition = rt.anchoredPosition,
                sizeDelta = rt.sizeDelta,
                localScale = rt.localScale
            };
            _snapshots.Add(snap);
            _snapshotMap[rt] = snap;
        }

        private void RestoreAllPortraitSnapshots()
        {
            for (int i = 0; i < _snapshots.Count; i++)
            {
                RectSnapshot s = _snapshots[i];
                if (s.rect == null) continue;
                s.rect.anchorMin = s.anchorMin;
                s.rect.anchorMax = s.anchorMax;
                s.rect.pivot = s.pivot;
                s.rect.anchoredPosition = s.anchoredPosition;
                s.rect.sizeDelta = s.sizeDelta;
                s.rect.localScale = s.localScale;
            }
        }

        public void ApplyLayout(bool force)
        {
            GetViewportSize(out int w, out int h);
            if (w <= 0 || h <= 0) return;

            if (!_uiCached || !_envCached) CacheInitialStates();

            bool landscape = w >= h;
            float ortho = targetCamera != null ? targetCamera.orthographicSize : 5f;
            Sprite curBg = backgroundRenderer != null ? backgroundRenderer.sprite : null;

            bool orientationChanged = landscape != _isLandscape;
            bool sizeChanged = w != _lastWidth || h != _lastHeight;
            if (!force && !orientationChanged && !sizeChanged && Mathf.Approximately(ortho, _lastOrthoSize) && curBg == _lastBgSprite)
                return;

            _isLandscape = landscape;
            _lastWidth = w;
            _lastHeight = h;
            _lastOrthoSize = ortho;
            _lastBgSprite = curBg;

            // 1. CanvasScaler
            if (canvasScaler != null)
            {
                canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                canvasScaler.referenceResolution = landscape ? landscapeReferenceResolution : portraitReferenceResolution;
                canvasScaler.matchWidthOrHeight = landscape ? landscapeMatch : portraitMatch;
            }

            // 2. Environment & Background cover scaling
            UpdateEnvironmentScale(landscape, w, h, ortho);

            // 3. UI layout (Portrait restores exact handcrafted snapshots; Landscape applies 2-column & compact layout)
            if (landscape)
            {
                ApplyLandscapeUI();
            }
            else
            {
                RestoreAllPortraitSnapshots();
            }

            // 4. Notify UIManager & Basket showcase
            if (targetCanvas != null)
            {
                Canvas.ForceUpdateCanvases();
            }

            if (uiManager != null && Application.isPlaying)
            {
                uiManager.RefreshLayoutBasePositions();
            }

            if (Application.isPlaying && GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.MainMenu)
            {
                GameManager.Instance.PositionBasketForMenuShowcase();
            }
        }

        private void UpdateEnvironmentScale(bool landscape, int screenW, int screenH, float orthoSize)
        {
            float aspect = screenH > 0 ? (float)screenW / screenH : 1f;
            float worldHeight = orthoSize * 2f;
            float worldWidth = worldHeight * aspect;
            float visibleHalfWidth = worldWidth * 0.5f;

            if (backgroundRenderer != null && backgroundRenderer.sprite != null)
            {
                Vector3 coverScale = CalculateCoverScale(backgroundRenderer.sprite, worldWidth, worldHeight, backgroundOverscan);
                backgroundRenderer.transform.localScale = landscape
                    ? coverScale
                    : new Vector3(Mathf.Max(_bgPortraitScale.x, coverScale.x), Mathf.Max(_bgPortraitScale.y, coverScale.y), 1f);
            }

            if (backgroundOverlayRenderer != null && backgroundOverlayRenderer.sprite != null)
            {
                Vector3 coverScale = CalculateCoverScale(backgroundOverlayRenderer.sprite, worldWidth, worldHeight, backgroundOverscan);
                Vector3 targetScale = landscape
                    ? coverScale
                    : new Vector3(Mathf.Max(_bgOverlayPortraitScale.x, coverScale.x), Mathf.Max(_bgOverlayPortraitScale.y, coverScale.y), 1f);

                if (eventTransitionController != null)
                {
                    eventTransitionController.SetOverlayBaseScale(targetScale);
                }
                else
                {
                    backgroundOverlayRenderer.transform.localScale = targetScale;
                }
            }

            if (bgCenterSunburst != null)
            {
                float diagScale = landscape ? Mathf.Max(1.0f, aspect / 0.5625f * 0.72f) : 1.0f;
                bgCenterSunburst.localScale = _sunburstPortraitScale * diagScale;
            }

            if (cloudParallax != null)
            {
                float targetWrap = Mathf.Max(4.2f, visibleHalfWidth + 1.8f);
                cloudParallax.SetWrapBoundaryX(targetWrap);
            }
        }

        private static Vector3 CalculateCoverScale(Sprite sprite, float targetWidth, float targetHeight, float overscan)
        {
            Vector2 spriteSize = sprite.bounds.size;
            if (spriteSize.x <= 0.001f || spriteSize.y <= 0.001f) return Vector3.one;

            float scaleX = (targetWidth / spriteSize.x) * overscan;
            float scaleY = (targetHeight / spriteSize.y) * overscan;
            // Fill both axes proportionally to viewport so vertical horizon/hills stay framed in landscape.
            return new Vector3(scaleX, scaleY, 1f);
        }

        private RectTransform FindUI(string path)
        {
            if (targetCanvas == null) return null;
            Transform t = targetCanvas.transform.Find(path);
            return t as RectTransform;
        }

        private void ApplyLandscapeUI()
        {
            // Restore clean baseline first so repeated calls never drift
            RestoreAllPortraitSnapshots();

            // --- Main Menu: Balanced 2-Column Mobile Landscape Layout ---
            // Keep columns comfortably centered even on ultra-wide 20:9 / 21:9 mobile screens
            GetViewportSize(out int vw, out int vh);
            float aspect = vh > 0 ? (float)vw / vh : 1.778f;
            float ultraWideInset = Mathf.Clamp((aspect - 1.78f) * 0.08f, 0f, 0.05f);
            float leftColX = 0.28f + ultraWideInset;
            float rightColX = 0.71f - ultraWideInset;

            var title = FindUI("MainMenuPanel/MenuSafeContent/TitleLogo");
            if (title != null)
            {
                title.anchorMin = title.anchorMax = new Vector2(leftColX, 0.70f);
                title.pivot = new Vector2(0.5f, 0.5f);
                title.anchoredPosition = Vector2.zero;
                title.localScale = Vector3.one * 0.80f;
            }

            var basketAnchor = FindUI("MainMenuPanel/MenuSafeContent/BasketMenuAnchor");
            if (basketAnchor != null)
            {
                basketAnchor.anchorMin = basketAnchor.anchorMax = new Vector2(leftColX, 0.28f);
                basketAnchor.pivot = new Vector2(0.5f, 0.5f);
                basketAnchor.anchoredPosition = Vector2.zero;
            }

            var modeDeck = FindUI("MainMenuPanel/ModeSelectorDeck");
            if (modeDeck != null)
            {
                modeDeck.anchorMin = modeDeck.anchorMax = new Vector2(rightColX, 0.49f);
                modeDeck.pivot = new Vector2(0.5f, 0.5f);
                modeDeck.anchoredPosition = Vector2.zero;
                modeDeck.localScale = Vector3.one * 0.96f;
            }

            // Center main action buttons inside right-column ModeSelectorDeck
            SetAnchoredX("MainMenuPanel/ModeSelectorDeck/CasualMainActionList/Btn_QuickPlay", 0f);
            SetAnchoredX("MainMenuPanel/ModeSelectorDeck/CasualMainActionList/Btn_AnotherMode", 0f);
            SetAnchoredX("MainMenuPanel/ModeSelectorDeck/CasualMainActionList/Btn_Upgrade", -113f);
            SetAnchoredX("MainMenuPanel/ModeSelectorDeck/CasualMainActionList/Btn_ChangeSkin", 113f);

            var skinDrawer = FindUI("MainMenuPanel/SkinPickerDrawer");
            if (skinDrawer != null)
            {
                skinDrawer.anchorMin = new Vector2(0.08f, 0.00f);
                skinDrawer.anchorMax = new Vector2(0.92f, 0.44f);
                skinDrawer.offsetMin = new Vector2(0f, 10f);
                skinDrawer.offsetMax = new Vector2(0f, -6f);
            }

            // --- In-Game HUD: Compact Top Bar ---
            var topBar = FindUI("HUD_SafeArea/TopBarPanel");
            if (topBar != null)
            {
                topBar.sizeDelta = new Vector2(-48f, 178f);
            }

            SetAnchoredY("HUD_SafeArea/ActiveEventPill", -192f);
            SetAnchoredY("HUD_SafeArea/DailyOrderHudPill", -188f);
            SetAnchoredY("HUD_SafeArea/CravingTargetHud", -186f);

            var eventBanner = FindUI("HUD_SafeArea/EventBanner");
            if (eventBanner != null)
            {
                eventBanner.anchorMin = eventBanner.anchorMax = new Vector2(0.5f, 0.62f);
                eventBanner.localScale = Vector3.one * 0.88f;
            }

            // --- Upgrade Shop ---
            var shopTabs = FindUI("UpgradeShopPanel/ShopSafeContent/ShopTabBar");
            if (shopTabs != null)
            {
                shopTabs.anchoredPosition = new Vector2(0f, -132f);
                shopTabs.sizeDelta = new Vector2(1120f, 72f);
            }

            SetAnchoredY("UpgradeShopPanel/ShopSafeContent/ThemeSwitcherRow", -212f);

            var strips = FindUI("UpgradeShopPanel/ShopSafeContent/DiagonalStripsContainer");
            if (strips != null)
            {
                strips.anchoredPosition = new Vector2(0f, -108f);
                strips.localScale = Vector3.one * 0.64f;
            }

            var packsRoot = FindUI("UpgradeShopPanel/ShopSafeContent/PacksSectionRoot");
            if (packsRoot != null)
            {
                packsRoot.anchoredPosition = new Vector2(0f, -108f);
                packsRoot.sizeDelta = new Vector2(-120f, -238f);
            }

            var gachaRoot = FindUI("UpgradeShopPanel/ShopSafeContent/GachaSectionRoot");
            if (gachaRoot != null)
            {
                gachaRoot.anchoredPosition = new Vector2(0f, -102f);
                gachaRoot.sizeDelta = new Vector2(-120f, -222f);
            }

            // --- Modal Cards: Auto-fit uniformly inside safe Landscape height ---
            string[] modalPaths =
            {
                "PausePanel/PauseCard",
                "GameOverPanel/GameOverCard",
                "RevivePromptPanel/ReviveCard",
                "CoinPacksPanel/CoinPacksCard",
                "GachaResultOverlay/GachaResultCard",
                "GachaRatesPanel/RatesCard",
                "PurchaseConfirmPanel/ConfirmCard",
                "NoCoinsPanel/NoCoinsCard",
                "SkinPreviewPanel/PreviewCard",
                "DailyRewardPopupPanel/DailyRewardCard",
            };

            for (int i = 0; i < modalPaths.Length; i++)
            {
                var card = FindUI(modalPaths[i]);
                if (card == null) continue;
                float h = card.sizeDelta.y;
                if (h > landscapeModalMaxHeight && h > 1f)
                {
                    float scale = Mathf.Clamp(landscapeModalMaxHeight / h, 0.55f, 1.0f);
                    card.localScale = Vector3.one * scale;
                }
            }
        }

        private void SetAnchoredX(string path, float x)
        {
            var rt = FindUI(path);
            if (rt == null) return;
            Vector2 p = rt.anchoredPosition;
            p.x = x;
            rt.anchoredPosition = p;
        }

        private void SetAnchoredY(string path, float y)
        {
            var rt = FindUI(path);
            if (rt == null) return;
            Vector2 p = rt.anchoredPosition;
            p.y = y;
            rt.anchoredPosition = p;
        }
    }
}
