using System;
using UnityEngine;

namespace CatchTheFruit
{
    public enum SkinSlot
    {
        All = 0,
        Bg = 1,
        Basket = 2,
        Fruit = 3
    }

    /// <summary>
    /// Manages active ThemeDefinition / skin slots independently (BG, Basket, Fruit)
    /// plus the UI palette preset (from the most recent ALL or BG selection), persists
    /// all 4 IDs to PlayerPrefs, and updates world + UI layers immediately.
    /// </summary>
    public class ThemeManager : MonoBehaviour
    {
        public const string ActiveThemePrefKey = "CatchTheFruit_ActiveThemeId";
        public const string ActiveBgThemePrefKey = "ActiveBgThemeId";
        public const string ActiveBasketThemePrefKey = "ActiveBasketThemeId";
        public const string ActiveFruitThemePrefKey = "ActiveFruitThemeId";
        public const string ActivePresetThemePrefKey = "ActivePresetThemeId";

        public static readonly Color DefaultDarkText = new Color(0.094f, 0.133f, 0.180f, 1f);
        public static readonly Color DefaultLightText = Color.white;

        public static Color GetReadableTextColor(Color bg, Color darkFallback, Color lightFallback)
        {
            float lum = 0.2126f * bg.r + 0.7152f * bg.g + 0.0722f * bg.b;
            return lum > 0.50f ? darkFallback : lightFallback;
        }

        public static Color GetReadableTextColor(Color bg)
        {
            return GetReadableTextColor(bg, DefaultDarkText, DefaultLightText);
        }

        public static float GetLuminance(Color c)
        {
            return 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
        }

        public static Color EnsureReadableTextColor(Color bg, Color preferred, Color darkFallback, Color lightFallback)
        {
            Color fallback = GetReadableTextColor(bg, darkFallback, lightFallback);
            float bgLum = GetLuminance(bg);
            float prefLum = GetLuminance(preferred);
            bool bgIsLight = bgLum > 0.50f;
            bool prefIsLight = prefLum > 0.50f;
            // Keep theme's stylish color only when it sits on the opposite side of 0.50 with clear separation
            if (bgIsLight != prefIsLight && Mathf.Abs(bgLum - prefLum) >= 0.30f)
            {
                return preferred;
            }
            return fallback;
        }

        public static ThemeManager Instance { get; private set; }
        public static event Action<ThemeDefinition> OnThemeChanged;
        public static event Action OnSkinMixChanged;

        [Header("Available Themes (ScriptableObjects)")]
        [SerializeField] private ThemeDefinition[] themes;
        [SerializeField] private int defaultThemeIndex = 0;

        [Header("Scene References")]
        [SerializeField] private SpriteRenderer baseBgRenderer;
        [SerializeField] private GameObject bgCenterSunburst;
        [SerializeField] private EventTransitionController eventTransitionController;
        [SerializeField] private BasketJuice basketJuice;
        [SerializeField] private SpriteRenderer basketFrontRenderer;
        [SerializeField] private SpriteRenderer basketBackRenderer;
        [SerializeField] private GameObject cloudsRoot;
        [SerializeField] private Camera mainCamera;

        private int _bgIndex;
        private int _basketIndex;
        private int _fruitIndex;
        private int _presetIndex;

        private SpriteRenderer[] _cloudRenderers;
        private float[] _cloudBaseAlphas;

        public ThemeDefinition[] Themes => themes;

        public int BgIndex => _bgIndex;
        public int BasketIndex => _basketIndex;
        public int FruitIndex => _fruitIndex;
        public int PresetIndex => _presetIndex;

        /// <summary>Backward-compatible alias for the UI palette preset index.</summary>
        public int CurrentIndex => _presetIndex;

        public ThemeDefinition BgTheme => GetThemeAt(_bgIndex);
        public ThemeDefinition BasketTheme => GetThemeAt(_basketIndex);
        public ThemeDefinition FruitTheme => GetThemeAt(_fruitIndex);
        public ThemeDefinition PresetTheme => GetThemeAt(_presetIndex);

        /// <summary>Backward-compatible alias for the active UI palette theme.</summary>
        public ThemeDefinition CurrentTheme => PresetTheme;

        public string ActiveBgThemeId => BgTheme != null ? BgTheme.themeId : string.Empty;
        public string ActiveBasketThemeId => BasketTheme != null ? BasketTheme.themeId : string.Empty;
        public string ActiveFruitThemeId => FruitTheme != null ? FruitTheme.themeId : string.Empty;
        public string ActivePresetThemeId => PresetTheme != null ? PresetTheme.themeId : string.Empty;

        public bool IsMixed => _bgIndex != _basketIndex || _bgIndex != _fruitIndex;

        private ThemeDefinition GetThemeAt(int idx)
        {
            return (themes != null && idx >= 0 && idx < themes.Length) ? themes[idx] : null;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (mainCamera == null) mainCamera = Camera.main;
            EnsureThemesLoaded();
            CacheClouds();
            LoadSavedSlotIndices();
        }

        private void EnsureThemesLoaded()
        {
            var merged = new System.Collections.Generic.List<ThemeDefinition>();
            if (themes != null)
            {
                for (int i = 0; i < themes.Length; i++)
                {
                    if (themes[i] != null && !merged.Contains(themes[i]))
                    {
                        merged.Add(themes[i]);
                    }
                }
            }

            var loaded = Resources.LoadAll<ThemeDefinition>("Themes");
            if (loaded != null)
            {
                for (int i = 0; i < loaded.Length; i++)
                {
                    if (loaded[i] != null && !merged.Contains(loaded[i]))
                    {
                        merged.Add(loaded[i]);
                    }
                }
            }

            if (merged.Count > 0)
            {
                string[] order =
                {
                    "sunburst_market",
                    "neon_arcade",
                    "manga_zine",
                    "matcha_bakery",
                    "pixel_arcade",
                    "clay_studio",
                    "starlight_jelly",
                    "blocky_craft",
                    "ribbon_kawaii",
                    "pocket_berry",
                    "classic_arcade",
                    "stained_glass",
                    "tiki_cove",
                    "paper_origami",
                    "candy_glass",
                    "sushi_pop"
                };
                merged.Sort((a, b) =>
                {
                    string idA = a != null ? (a.themeId ?? string.Empty) : string.Empty;
                    string idB = b != null ? (b.themeId ?? string.Empty) : string.Empty;
                    int ia = System.Array.IndexOf(order, idA);
                    int ib = System.Array.IndexOf(order, idB);
                    if (ia < 0) ia = 100;
                    if (ib < 0) ib = 100;
                    int cmp = ia.CompareTo(ib);
                    return cmp != 0 ? cmp : string.Compare(idA, idB, StringComparison.OrdinalIgnoreCase);
                });
                themes = merged.ToArray();
            }
        }

        private void Start()
        {
            ApplyMix(_bgIndex, _basketIndex, _fruitIndex, _presetIndex, save: false);
        }

        private void CacheClouds()
        {
            if (cloudsRoot == null) return;
            _cloudRenderers = cloudsRoot.GetComponentsInChildren<SpriteRenderer>(true);
            _cloudBaseAlphas = new float[_cloudRenderers.Length];
            for (int i = 0; i < _cloudRenderers.Length; i++)
            {
                _cloudBaseAlphas[i] = _cloudRenderers[i] != null ? _cloudRenderers[i].color.a : 1f;
            }
        }

        public int FindThemeIndexById(string themeId)
        {
            if (themes == null || string.IsNullOrEmpty(themeId)) return -1;
            for (int i = 0; i < themes.Length; i++)
            {
                if (themes[i] != null && string.Equals(themes[i].themeId, themeId, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }
            return -1;
        }

        private void LoadSavedSlotIndices()
        {
            if (themes == null || themes.Length == 0)
            {
                _bgIndex = _basketIndex = _fruitIndex = _presetIndex = 0;
                return;
            }

            int fallback = Mathf.Clamp(defaultThemeIndex, 0, themes.Length - 1);
            int legacyIdx = FindThemeIndexById(PlayerPrefs.GetString(ActiveThemePrefKey, string.Empty));
            if (legacyIdx >= 0) fallback = legacyIdx;

            int bgIdx = FindThemeIndexById(PlayerPrefs.GetString(ActiveBgThemePrefKey, string.Empty));
            int basketIdx = FindThemeIndexById(PlayerPrefs.GetString(ActiveBasketThemePrefKey, string.Empty));
            int fruitIdx = FindThemeIndexById(PlayerPrefs.GetString(ActiveFruitThemePrefKey, string.Empty));
            int presetIdx = FindThemeIndexById(PlayerPrefs.GetString(ActivePresetThemePrefKey, string.Empty));

            _bgIndex = bgIdx >= 0 ? bgIdx : fallback;
            _basketIndex = basketIdx >= 0 ? basketIdx : fallback;
            _fruitIndex = fruitIdx >= 0 ? fruitIdx : fallback;
            _presetIndex = presetIdx >= 0 ? presetIdx : _bgIndex;
        }

        private void SaveCurrentSlots()
        {
            PlayerPrefs.SetString(ActiveBgThemePrefKey, ActiveBgThemeId);
            PlayerPrefs.SetString(ActiveBasketThemePrefKey, ActiveBasketThemeId);
            PlayerPrefs.SetString(ActiveFruitThemePrefKey, ActiveFruitThemeId);
            PlayerPrefs.SetString(ActivePresetThemePrefKey, ActivePresetThemeId);
            // Keep legacy key synced to preset for backwards compatibility
            PlayerPrefs.SetString(ActiveThemePrefKey, ActivePresetThemeId);
            PlayerPrefs.Save();
        }

        public int GetSlotIndex(SkinSlot slot)
        {
            switch (slot)
            {
                case SkinSlot.Bg: return _bgIndex;
                case SkinSlot.Basket: return _basketIndex;
                case SkinSlot.Fruit: return _fruitIndex;
                default: return _presetIndex;
            }
        }

        public void ApplyThemeById(string themeId)
        {
            int idx = FindThemeIndexById(themeId);
            if (idx >= 0) ApplyTheme(idx, save: true);
        }

        public void ApplyBgThemeById(string themeId, bool save = true)
        {
            int idx = FindThemeIndexById(themeId);
            if (idx >= 0) ApplyBgTheme(idx, save);
        }

        public void ApplyBasketThemeById(string themeId, bool save = true)
        {
            int idx = FindThemeIndexById(themeId);
            if (idx >= 0) ApplyBasketTheme(idx, save);
        }

        public void ApplyFruitThemeById(string themeId, bool save = true)
        {
            int idx = FindThemeIndexById(themeId);
            if (idx >= 0) ApplyFruitTheme(idx, save);
        }

        public void CycleTheme()
        {
            if (themes == null || themes.Length == 0) return;
            int next = (_presetIndex + 1) % themes.Length;
            ApplyTheme(next, save: true);
        }

        /// <summary>1-tap ALL sync: sets BG, Basket, Fruit, and UI Preset to the same theme.</summary>
        public void ApplyTheme(int index, bool save = true)
        {
            ApplyMix(index, index, index, index, save);
        }

        /// <summary>Applies only the Background slot (plus camera clear color, clouds, and UI palette preset).</summary>
        public void ApplyBgTheme(int index, bool save = true)
        {
            ApplyMix(index, _basketIndex, _fruitIndex, index, save);
        }

        /// <summary>Applies only the Basket slot (front sprite, back sprite, tint, spinFrames).</summary>
        public void ApplyBasketTheme(int index, bool save = true)
        {
            ApplyMix(_bgIndex, index, _fruitIndex, _presetIndex, save);
        }

        /// <summary>Applies only the Fruit slot (8 falling fruit sprites + menu showcase fruits).</summary>
        public void ApplyFruitTheme(int index, bool save = true)
        {
            ApplyMix(_bgIndex, _basketIndex, index, _presetIndex, save);
        }

        /// <summary>Applies a specific slot choice cleanly.</summary>
        public void ApplySlot(SkinSlot slot, int index, bool save = true)
        {
            switch (slot)
            {
                case SkinSlot.Bg: ApplyBgTheme(index, save); break;
                case SkinSlot.Basket: ApplyBasketTheme(index, save); break;
                case SkinSlot.Fruit: ApplyFruitTheme(index, save); break;
                default: ApplyTheme(index, save); break;
            }
        }

        public void ApplyMix(int bgIndex, int basketIndex, int fruitIndex, int presetIndex, bool save = true)
        {
            if (themes == null || themes.Length == 0) return;

            int max = themes.Length - 1;
            int prevPreset = _presetIndex;

            _bgIndex = Mathf.Clamp(bgIndex, 0, max);
            _basketIndex = Mathf.Clamp(basketIndex, 0, max);
            _fruitIndex = Mathf.Clamp(fruitIndex, 0, max);
            _presetIndex = Mathf.Clamp(presetIndex, 0, max);

            ThemeDefinition bgTheme = GetThemeAt(_bgIndex);
            ThemeDefinition basketTheme = GetThemeAt(_basketIndex);
            ThemeDefinition fruitTheme = GetThemeAt(_fruitIndex);
            ThemeDefinition presetTheme = GetThemeAt(_presetIndex);

            if (bgTheme == null || basketTheme == null || fruitTheme == null || presetTheme == null)
                return;

            if (save)
            {
                SaveCurrentSlots();
            }

            ApplyWorldVisuals(bgTheme, basketTheme, fruitTheme);

            // Push UI palette preset to all ThemeElements (including inactive panels)
            // Pass 1: surfaces/borders/shadows; Pass 2: text/icons so parent Graphic colors are fresh for auto-contrast
            var allElements = FindObjectsByType<ThemeElement>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < allElements.Length; i++)
            {
                if (allElements[i] != null && !allElements[i].IsTextOrIconRole)
                {
                    allElements[i].Apply(presetTheme);
                }
            }
            for (int i = 0; i < allElements.Length; i++)
            {
                if (allElements[i] != null && allElements[i].IsTextOrIconRole)
                {
                    allElements[i].Apply(presetTheme);
                }
            }

            if (prevPreset != _presetIndex || !save || true)
            {
                OnThemeChanged?.Invoke(presetTheme);
            }
            OnSkinMixChanged?.Invoke();
        }

        private void ApplyWorldVisuals(ThemeDefinition bgTheme, ThemeDefinition basketTheme, ThemeDefinition fruitTheme)
        {
            // 1. Background slot
            if (mainCamera == null) mainCamera = Camera.main;
            if (mainCamera != null && bgTheme != null)
            {
                mainCamera.backgroundColor = bgTheme.cameraClearColor;
            }

            if (cloudsRoot != null && bgTheme != null)
            {
                cloudsRoot.SetActive(bgTheme.showClouds);
                if (bgTheme.showClouds && _cloudRenderers != null)
                {
                    for (int i = 0; i < _cloudRenderers.Length; i++)
                    {
                        if (_cloudRenderers[i] == null) continue;
                        Color c = bgTheme.cloudTint;
                        c.a = _cloudBaseAlphas[i];
                        _cloudRenderers[i].color = c;
                    }
                }
            }

            if (bgCenterSunburst != null && bgTheme != null)
            {
                bool isSunburst = string.Equals(bgTheme.themeId, "sunburst_market", StringComparison.OrdinalIgnoreCase);
                bgCenterSunburst.SetActive(isSunburst);
            }

            // 2. BG + Basket sprites (preserving eventTransitionController BasketBack_* logic)
            bool eventActive = EventManager.Instance != null && EventManager.Instance.IsEventActive;

            if (eventTransitionController != null)
            {
                eventTransitionController.SetNormalThemeSprites(
                    bgTheme != null ? bgTheme.backgroundSprite : null,
                    basketTheme != null ? basketTheme.basketSprite : null,
                    basketTheme != null ? basketTheme.basketBackTint : Color.white,
                    basketTheme != null ? basketTheme.basketBackSprite : null);
            }
            else if (!eventActive)
            {
                if (baseBgRenderer != null && bgTheme != null && bgTheme.backgroundSprite != null)
                {
                    baseBgRenderer.sprite = bgTheme.backgroundSprite;
                }
                if (basketFrontRenderer != null && basketTheme != null && basketTheme.basketSprite != null)
                {
                    basketFrontRenderer.sprite = basketTheme.basketSprite;
                }
                if (basketBackRenderer != null && basketTheme != null)
                {
                    if (basketTheme.basketBackSprite != null) basketBackRenderer.sprite = basketTheme.basketBackSprite;
                    basketBackRenderer.color = basketTheme.basketBackTint;
                }
            }

            // 3. Basket + Menu Fruit Showcase
            if (basketJuice != null)
            {
                if (basketTheme != null)
                {
                    basketJuice.ApplyThemeBasket(basketTheme.basketSprite, basketTheme.spinFrames, basketTheme.basketBackTint);
                }
                basketJuice.ApplyThemeMenuFruits(fruitTheme);
            }

            // 4. Active falling fruits
            for (int i = 0; i < FruitItem.ActiveFruits.Count; i++)
            {
                FruitItem fi = FruitItem.ActiveFruits[i];
                if (fi != null) fi.ApplyThemeSprite(fruitTheme);
            }
        }
    }
}
