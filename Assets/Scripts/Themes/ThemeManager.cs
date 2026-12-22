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
            bool needsLoad = (themes == null || themes.Length == 0);
            if (!needsLoad)
            {
                for (int i = 0; i < themes.Length; i++)
                {
                    if (themes[i] == null) { needsLoad = true; break; }
                }
            }
            if (!needsLoad) return;

            var loaded = Resources.LoadAll<ThemeDefinition>("Themes");
            if (loaded != null && loaded.Length > 0)
            {
                // Keep deterministic order: Sunburst (0), Neon (1), Manga (2)
                string[] order = { "sunburst_market", "neon_arcade", "manga_zine" };
                System.Array.Sort(loaded, (a, b) =>
                {
                    int ia = a != null ? System.Array.IndexOf(order, a.themeId) : 99;
                    int ib = b != null ? System.Array.IndexOf(order, b.themeId) : 99;
                    if (ia < 0) ia = 50;
                    if (ib < 0) ib = 50;
                    return ia.CompareTo(ib);
                });
                themes = loaded;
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
            }
        }
    }
}
