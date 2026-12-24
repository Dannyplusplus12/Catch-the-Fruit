using UnityEngine;

namespace CatchTheFruit
{
    [CreateAssetMenu(fileName = "NewTheme", menuName = "Catch The Fruit/Theme Definition")]
    public class ThemeDefinition : ScriptableObject
    {
        [Header("Identity")]
        public string themeId = "sunburst_market";
        public string displayName = "SUNBURST MARKET";
        public string shortTabLabel = "SUNBURST";

        [Header("60 / 30 / 10 Palette")]
        [Tooltip("60% base background / bright sticker card surface.")]
        public Color primaryBgColor = new Color(1.00f, 0.957f, 0.863f, 1f); // #FFF4DC
        [Tooltip("30% ink borders, headers, high-contrast dark surfaces.")]
        public Color inkAndSecondaryColor = new Color(0.094f, 0.133f, 0.180f, 1f); // #18222E
        [Tooltip("30% secondary graphic strip / tab / accent fill.")]
        public Color secondaryStripColor = new Color(0.180f, 0.659f, 1.00f, 1f); // #2EA8FF
        [Tooltip("10% primary CTA / focal accent.")]
        public Color accentColor = new Color(1.00f, 0.231f, 0.306f, 1f); // #FF3B4E
        [Tooltip("Secondary pop tag / highlight (e.g. BEST tag, active tick).")]
        public Color secondaryAccentColor = new Color(1.00f, 0.843f, 0.125f, 1f); // #FFD720

        [Header("Shadows & Typography Contrast")]
        public Color shadowColor = new Color(0.094f, 0.133f, 0.180f, 1f); // #18222E
        public Color textOnPrimaryColor = new Color(0.094f, 0.133f, 0.180f, 1f);
        public Color textOnInkColor = new Color(1.00f, 0.957f, 0.863f, 1f);
        public Color textOnAccentColor = Color.white;
        public Color dimBackdropColor = new Color(0.094f, 0.133f, 0.180f, 0.66f);

        [Header("World / Gameplay Atmosphere")]
        public Color cameraClearColor = new Color(1.00f, 0.957f, 0.863f, 1f);
        public Color cloudTint = Color.white;
        public bool showClouds = true;

        [Header("Sprites")]
        public Sprite backgroundSprite;
        public Sprite basketSprite;
        public Sprite basketBackSprite;
        public Color basketBackTint = Color.white;
        [Tooltip("Optional spin frames. Leave empty to display the crisp theme basketSprite directly.")]
        public Sprite[] spinFrames;
        public Color eventBasketTint = Color.white;

        [Header("Fruit Skin Overrides (Optional — fallback to default if null)")]
        public Sprite appleSprite;
        public Sprite bananaSprite;
        public Sprite orangeSprite;
        public Sprite watermelonSprite;
        public Sprite strawberrySprite;
        public Sprite goldenStarfruitSprite;
        public Sprite bombSprite;
        public Sprite heartPickupSprite;

        [Header("Audio (Theme BGM Stems — 128 BPM Seamless Loops)")]
        [Tooltip("Chill / Main Menu + Gameplay groove foundation (60s, 32 bars @ 128 BPM).")]
        public AudioClip bgmBaseStem;
        [Tooltip("Full gameplay energy layer: motif lead, claps/snare, hi-hat/tambourine/stabs (60s, sample-locked to Base).")]
        public AudioClip bgmEnergyStem;
        [Tooltip("30S Harvest final 10s double-time percussion & hype layer (60s, sample-locked to Base).")]
        public AudioClip bgmRushPercStem;

        public Color ResolveColor(ThemeColorRole role)
        {
            switch (role)
            {
                case ThemeColorRole.PrimaryBg: return primaryBgColor;
                case ThemeColorRole.InkSecondary: return inkAndSecondaryColor;
                case ThemeColorRole.SecondaryStrip: return secondaryStripColor;
                case ThemeColorRole.Accent: return accentColor;
                case ThemeColorRole.SecondaryAccent: return secondaryAccentColor;
                case ThemeColorRole.Shadow: return shadowColor;
                case ThemeColorRole.TextOnPrimary: return textOnPrimaryColor;
                case ThemeColorRole.TextOnInk: return textOnInkColor;
                case ThemeColorRole.TextOnAccent: return textOnAccentColor;
                case ThemeColorRole.DimBackdrop: return dimBackdropColor;
                default: return primaryBgColor;
            }
        }

        public Sprite GetFruitSprite(FruitType type)
        {
            switch (type)
            {
                case FruitType.Apple: return appleSprite;
                case FruitType.Banana: return bananaSprite;
                case FruitType.Orange: return orangeSprite;
                case FruitType.Watermelon: return watermelonSprite;
                case FruitType.Strawberry: return strawberrySprite;
                case FruitType.GoldenStarfruit: return goldenStarfruitSprite;
                case FruitType.Bomb: return bombSprite;
                case FruitType.Heart: return heartPickupSprite;
                default: return null;
            }
        }
    }
}
