using System;
using UnityEngine;

namespace CatchTheFruit
{
    /// <summary>
    /// Manages active ThemeDefinition / skin palette, persists selection, and updates world + UI layers cleanly.
    /// </summary>
    public class ThemeManager : MonoBehaviour
    {
        public const string ActiveThemePrefKey = "CatchTheFruit_ActiveThemeId";

        public static ThemeManager Instance { get; private set; }
        public static event Action<ThemeDefinition> OnThemeChanged;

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

        private int _currentIndex;
        private SpriteRenderer[] _cloudRenderers;
        private float[] _cloudBaseAlphas;

        public ThemeDefinition[] Themes => themes;
        public int CurrentIndex => _currentIndex;
        public ThemeDefinition CurrentTheme => (themes != null && _currentIndex >= 0 && _currentIndex < themes.Length)
            ? themes[_currentIndex]
            : null;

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
            LoadSavedThemeIndex();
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
            ApplyTheme(_currentIndex, save: false);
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

        private void LoadSavedThemeIndex()
        {
            if (themes == null || themes.Length == 0)
            {
                _currentIndex = 0;
                return;
            }

            string savedId = PlayerPrefs.GetString(ActiveThemePrefKey, string.Empty);
            if (!string.IsNullOrEmpty(savedId))
            {
                for (int i = 0; i < themes.Length; i++)
                {
                    if (themes[i] != null && string.Equals(themes[i].themeId, savedId, StringComparison.OrdinalIgnoreCase))
                    {
                        _currentIndex = i;
                        return;
                    }
                }
            }

            _currentIndex = Mathf.Clamp(defaultThemeIndex, 0, themes.Length - 1);
        }

        public void ApplyThemeById(string themeId)
        {
            if (themes == null || string.IsNullOrEmpty(themeId)) return;
            for (int i = 0; i < themes.Length; i++)
            {
                if (themes[i] != null && string.Equals(themes[i].themeId, themeId, StringComparison.OrdinalIgnoreCase))
                {
                    ApplyTheme(i, save: true);
                    return;
                }
            }
        }

        public void CycleTheme()
        {
            if (themes == null || themes.Length == 0) return;
            int next = (_currentIndex + 1) % themes.Length;
            ApplyTheme(next, save: true);
        }

        public void ApplyTheme(int index, bool save = true)
        {
            if (themes == null || themes.Length == 0) return;
            index = Mathf.Clamp(index, 0, themes.Length - 1);
            ThemeDefinition theme = themes[index];
            if (theme == null) return;

            _currentIndex = index;
            if (save)
            {
                PlayerPrefs.SetString(ActiveThemePrefKey, theme.themeId);
                PlayerPrefs.Save();
            }

            ApplyWorldVisuals(theme);

            // Push to all ThemeElements (including inactive panels so opening Shop/Pause/GameOver is always synced)
            var allElements = FindObjectsByType<ThemeElement>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < allElements.Length; i++)
            {
                if (allElements[i] != null)
                {
                    allElements[i].Apply(theme);
                }
            }

            OnThemeChanged?.Invoke(theme);
        }

        private void ApplyWorldVisuals(ThemeDefinition theme)
        {
            if (mainCamera == null) mainCamera = Camera.main;
            if (mainCamera != null)
            {
                mainCamera.backgroundColor = theme.cameraClearColor;
            }

            if (cloudsRoot != null)
            {
                cloudsRoot.SetActive(theme.showClouds);
                if (theme.showClouds && _cloudRenderers != null)
                {
                    for (int i = 0; i < _cloudRenderers.Length; i++)
                    {
                        if (_cloudRenderers[i] == null) continue;
                        Color c = theme.cloudTint;
                        c.a = _cloudBaseAlphas[i];
                        _cloudRenderers[i].color = c;
                    }
                }
            }

            if (bgCenterSunburst != null)
            {
                bool isSunburst = string.Equals(theme.themeId, "sunburst_market", StringComparison.OrdinalIgnoreCase);
                bgCenterSunburst.SetActive(isSunburst);
            }

            bool eventActive = EventManager.Instance != null && EventManager.Instance.IsEventActive;

            if (eventTransitionController != null)
            {
                eventTransitionController.SetNormalThemeSprites(theme.backgroundSprite, theme.basketSprite, theme.basketBackTint);
                if (!eventActive && basketBackRenderer != null && theme.basketBackSprite != null)
                {
                    basketBackRenderer.sprite = theme.basketBackSprite;
                }
            }
            else if (!eventActive)
            {
                if (baseBgRenderer != null && theme.backgroundSprite != null)
                {
                    baseBgRenderer.sprite = theme.backgroundSprite;
                }
                if (basketFrontRenderer != null && theme.basketSprite != null)
                {
                    basketFrontRenderer.sprite = theme.basketSprite;
                }
                if (basketBackRenderer != null)
                {
                    if (theme.basketBackSprite != null) basketBackRenderer.sprite = theme.basketBackSprite;
                    basketBackRenderer.color = theme.basketBackTint;
                }
            }

            if (basketJuice != null)
            {
                basketJuice.ApplyThemeBasket(theme.basketSprite, theme.spinFrames, theme.basketBackTint);
                basketJuice.ApplyThemeMenuFruits(theme);
            }

            // Refresh all currently active fruits so skin swaps apply immediately in Play Mode
            for (int i = 0; i < FruitItem.ActiveFruits.Count; i++)
            {
                FruitItem fi = FruitItem.ActiveFruits[i];
                if (fi != null) fi.ApplyThemeSprite(theme);
            }
        }
    }
}
