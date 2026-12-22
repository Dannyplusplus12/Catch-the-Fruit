using UnityEngine;
using UnityEngine.UI;

namespace CatchTheFruit
{
    public enum ThemeColorRole
    {
        PrimaryBg = 0,
        InkSecondary = 1,
        SecondaryStrip = 2,
        Accent = 3,
        SecondaryAccent = 4,
        Shadow = 5,
        TextOnPrimary = 6,
        TextOnInk = 7,
        TextOnAccent = 8,
        DimBackdrop = 9
    }

    /// <summary>
    /// Automatically recolors a UI Graphic and/or UI Shadow/Outline whenever the active ThemeDefinition changes.
    /// </summary>
    public class ThemeElement : MonoBehaviour
    {
        public bool applyToGraphic = true;
        public ThemeColorRole graphicRole = ThemeColorRole.PrimaryBg;
        [Tooltip("Set >= 0 to override alpha from theme color.")]
        public float graphicAlphaOverride = -1f;

        public bool applyToShadow = false;
        public ThemeColorRole shadowRole = ThemeColorRole.Shadow;
        [Tooltip("Set >= 0 to override alpha from shadow color.")]
        public float shadowAlphaOverride = 1f;

        public bool applyToOutline = false;
        public ThemeColorRole outlineRole = ThemeColorRole.InkSecondary;

        private Graphic _graphic;
        private Shadow _shadow;
        private Outline _outline;

        private void Awake()
        {
            CacheComponents();
        }

        private void CacheComponents()
        {
            if (_graphic == null) _graphic = GetComponent<Graphic>();
            if (applyToShadow && _shadow == null)
            {
                var shadows = GetComponents<Shadow>();
                for (int i = 0; i < shadows.Length; i++)
                {
                    if (!(shadows[i] is Outline))
                    {
                        _shadow = shadows[i];
                        break;
                    }
                }
            }
            if (applyToOutline && _outline == null)
            {
                _outline = GetComponent<Outline>();
            }
        }

        private void OnEnable()
        {
            ThemeManager.OnThemeChanged += HandleThemeChanged;
            if (ThemeManager.Instance != null && ThemeManager.Instance.CurrentTheme != null)
            {
                Apply(ThemeManager.Instance.CurrentTheme);
            }
        }

        private void OnDisable()
        {
            ThemeManager.OnThemeChanged -= HandleThemeChanged;
        }

        private void HandleThemeChanged(ThemeDefinition theme)
        {
            Apply(theme);
        }

        public void Apply(ThemeDefinition theme)
        {
            if (theme == null) return;
            CacheComponents();

            if (applyToGraphic && _graphic != null)
            {
                Color c = theme.ResolveColor(graphicRole);
                if (graphicAlphaOverride >= 0f) c.a = graphicAlphaOverride;
                _graphic.color = c;
            }

            if (applyToShadow && _shadow != null)
            {
                Color sc = theme.ResolveColor(shadowRole);
                if (shadowAlphaOverride >= 0f) sc.a = shadowAlphaOverride;
                _shadow.effectColor = sc;
            }

            if (applyToOutline && _outline != null)
            {
                Color oc = theme.ResolveColor(outlineRole);
                oc.a = 1f;
                _outline.effectColor = oc;
            }
        }
    }
}
