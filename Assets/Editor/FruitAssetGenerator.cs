using System.IO;
using UnityEditor;
using UnityEngine;

namespace CatchTheFruit.Editor
{
    public static class FruitAssetGenerator
    {
        private const string SpritesFolder = "Assets/Sprites";
        private const string EventsSpritesFolder = "Assets/Sprites/Events";
        private const string UISpritesFolder = "Assets/Sprites/UI";
        private const string BasketSpinFolder = "Assets/Sprites/BasketSpin";
        private const int BasketSpinFrameCount = 12;
        private static readonly Color OutlineColor = new Color(0.16f, 0.10f, 0.08f, 1f);

        [MenuItem("Catch The Fruit/1. Generate Procedural Sprites")]
        public static void GenerateAllSprites()
        {
            EnsureFolder(SpritesFolder);
            EnsureFolder(EventsSpritesFolder);
            EnsureFolder(UISpritesFolder);
            EnsureFolder(BasketSpinFolder);

            GenerateBasket();
            GenerateApple();
            GenerateBanana();
            GenerateOrange();
            GenerateWatermelon();
            GenerateStrawberry();
            GenerateGoldenStarfruit();
            GenerateBomb();
            GenerateSoftCircle();
            GenerateCloud();
            GenerateBgGradient();
            GenerateHeartFull();
            GenerateHeartEmpty();
            GenerateHeartPickup();
            GenerateRoundedRect();
            GenerateUIButtonGlossy();
            GenerateUIPanelCard();
            GenerateUIHudPill();
            GenerateUITitleRibbon();
            GenerateUIScorePlaque();
            GenerateUIStarburst();
            GenerateUICoinIcon();
            GenerateUISoundIcons();

            // Event Baskets (Mini/Frenzy/Magnet/Gold/Feast) & BasketBack are locked 2D straight-on sprites; do not overwrite!
            GenerateBgMagnet();
            GenerateBgFrenzy();
            GenerateBgMini();
            GenerateEventShockwaveRing();
            GenerateMetaCoinIcon();
            GenerateAdPlayIcon();
            GenerateRadialRing();
            GenerateLockIcon();

            // Neo-Pop Sticker Bomb sharp geometric UI primitives
            GenerateNeoPopUISprites();

            AssetDatabase.Refresh();

            ConfigureSpriteImport($"{SpritesFolder}/Basket.png", 100f);
            ConfigureSpriteImport($"{SpritesFolder}/BasketBack.png", 200f);
            ConfigureSpriteImport($"{SpritesFolder}/Apple.png", 100f);
            ConfigureSpriteImport($"{SpritesFolder}/Banana.png", 100f);
            ConfigureSpriteImport($"{SpritesFolder}/Orange.png", 100f);
            ConfigureSpriteImport($"{SpritesFolder}/Watermelon.png", 100f);
            ConfigureSpriteImport($"{SpritesFolder}/Strawberry.png", 100f);
            ConfigureSpriteImport($"{SpritesFolder}/GoldenStarfruit.png", 100f);
            ConfigureSpriteImport($"{SpritesFolder}/Bomb.png", 100f);
            ConfigureSpriteImport($"{SpritesFolder}/SoftCircle.png", 100f);
            ConfigureSpriteImport($"{SpritesFolder}/Cloud.png", 100f);
            ConfigureSpriteImport($"{SpritesFolder}/BgGradient.png", 100f);
            ConfigureSpriteImport($"{SpritesFolder}/HeartFull.png", 100f);
            ConfigureSpriteImport($"{SpritesFolder}/HeartEmpty.png", 100f);
            ConfigureSpriteImport($"{SpritesFolder}/HeartPickup.png", 100f);
            ConfigureSpriteImport($"{SpritesFolder}/RoundedRect.png", 100f, new Vector4(32f, 32f, 32f, 32f));
            ConfigureSpriteImport($"{SpritesFolder}/UI_ButtonGlossy.png", 100f, new Vector4(46f, 46f, 46f, 46f));
            ConfigureSpriteImport($"{SpritesFolder}/UI_PanelCard.png", 100f, new Vector4(52f, 52f, 52f, 52f));
            ConfigureSpriteImport($"{SpritesFolder}/UI_HudPill.png", 100f, new Vector4(44f, 44f, 44f, 44f));
            ConfigureSpriteImport($"{SpritesFolder}/UI_TitleRibbon.png", 100f, new Vector4(60f, 52f, 60f, 52f));
            ConfigureSpriteImport($"{SpritesFolder}/UI_ScorePlaque.png", 100f, new Vector4(54f, 46f, 54f, 46f));
            ConfigureSpriteImport($"{SpritesFolder}/UI_Starburst.png", 100f);
            ConfigureSpriteImport($"{SpritesFolder}/UI_CoinIcon.png", 100f);
            ConfigureSpriteImport($"{SpritesFolder}/UI_SoundOn.png", 100f);
            ConfigureSpriteImport($"{SpritesFolder}/UI_SoundOff.png", 100f);

            // Configure Event & Meta UI imports (baskets locked to PPU 200 to match 512x280 -> 2.56x1.40 world units)
            ConfigureSpriteImport($"{EventsSpritesFolder}/Basket_Magnet.png", 200f);
            ConfigureSpriteImport($"{EventsSpritesFolder}/Basket_Frenzy.png", 200f);
            ConfigureSpriteImport($"{EventsSpritesFolder}/Basket_Mini.png", 200f);
            ConfigureSpriteImport($"{EventsSpritesFolder}/Bg_Magnet.png", 100f);
            ConfigureSpriteImport($"{EventsSpritesFolder}/Bg_Frenzy.png", 100f);
            ConfigureSpriteImport($"{EventsSpritesFolder}/Bg_Mini.png", 100f);
            ConfigureSpriteImport($"{EventsSpritesFolder}/EventShockwaveRing.png", 100f);
            ConfigureSpriteImport($"{UISpritesFolder}/CoinIcon.png", 100f);
            ConfigureSpriteImport($"{UISpritesFolder}/AdPlayIcon.png", 100f);
            ConfigureSpriteImport($"{UISpritesFolder}/RadialRing.png", 100f);
            ConfigureSpriteImport($"{UISpritesFolder}/LockIcon.png", 100f);

            // Configure handcrafted Main Menu sprites & 12-frame 2.5D basket spin sprites
            for (int i = 0; i < BasketSpinFrameCount; i++)
            {
                ConfigureSpriteImport($"{BasketSpinFolder}/Basket_Spin_{i:D2}.png", 100f);
            }
            ConfigureSpriteImport($"{UISpritesFolder}/UI_PlayWatermelonBadge.png", 100f);
            ConfigureSpriteImport($"{UISpritesFolder}/UI_HarvestOrangeBadge.png", 100f);
            ConfigureSpriteImport($"{UISpritesFolder}/UI_ShopWoodSign.png", 100f);
            ConfigureSpriteImport($"{UISpritesFolder}/UI_WoodBestRibbon.png", 100f);
            ConfigureSpriteImport($"{UISpritesFolder}/UI_NeoSticker.png", 100f);
            ConfigureSpriteImport($"{UISpritesFolder}/UI_NeoFrame.png", 100f, new Vector4(16f, 16f, 16f, 16f));
            ConfigureSpriteImport($"{UISpritesFolder}/UI_SlantedTick.png", 100f);
            ConfigureSpriteImport($"{UISpritesFolder}/UI_DiagonalTab.png", 100f);
            ConfigureSpriteImport($"{UISpritesFolder}/UI_GachaCrate.png", 100f);
            ConfigureSpriteImport($"{UISpritesFolder}/UI_GachaLid.png", 100f);

            ConfigureImportedArtSprites();

            AssetDatabase.SaveAssets();
            Debug.Log("[FruitAssetGenerator] Generated all procedural 2D sprites (Core, Events, Neo-Pop UI) & configured imported art.");
        }

        public static void ConfigureImportedArtSprites()
        {
            string[] themeBgs =
            {
                "Assets/Sprites/Themes/Bg_SunburstMarket.png",
                "Assets/Sprites/Themes/Bg_NeonArcade.png",
                "Assets/Sprites/Themes/Bg_MangaZine.png",
                "Assets/Sprites/Themes/Bg_MatchaBakery.png",
                "Assets/Sprites/Themes/Bg_ClayStudio.png",
                "Assets/Sprites/Themes/Bg_StarlightJelly.png",
                "Assets/Sprites/Themes/Bg_RibbonKawaii.png"
            };
            foreach (string path in themeBgs)
            {
                if (File.Exists(Path.Combine(Application.dataPath, path.Substring("Assets/".Length))))
                {
                    ConfigureSpriteImport(path, 187.5f, null, FilterMode.Bilinear);
                }
            }

            string[] pointThemeBgs =
            {
                "Assets/Sprites/Themes/Bg_PixelArcade.png",
                "Assets/Sprites/Themes/Bg_BlockyCraft.png"
            };
            foreach (string path in pointThemeBgs)
            {
                if (File.Exists(Path.Combine(Application.dataPath, path.Substring("Assets/".Length))))
                {
                    ConfigureSpriteImport(path, 187.5f, null, FilterMode.Point);
                }
            }

            string[] baskets =
            {
                "Assets/Sprites/Themes/Basket_SunburstMarket.png",
                "Assets/Sprites/Themes/Basket_NeonArcade.png",
                "Assets/Sprites/Themes/Basket_MangaZine.png",
                "Assets/Sprites/Themes/Basket_MatchaBakery.png",
                "Assets/Sprites/Themes/Basket_ClayStudio.png",
                "Assets/Sprites/Themes/Basket_StarlightJelly.png",
                "Assets/Sprites/Themes/Basket_RibbonKawaii.png",
                "Assets/Sprites/Events/Basket_Gold.png",
                "Assets/Sprites/Events/Basket_Feast.png"
            };
            foreach (string path in baskets)
            {
                if (File.Exists(Path.Combine(Application.dataPath, path.Substring("Assets/".Length))))
                {
                    ConfigureSpriteImport(path, 200f, null, FilterMode.Bilinear);
                }
            }

            string[] pointBaskets =
            {
                "Assets/Sprites/Themes/Basket_PixelArcade.png",
                "Assets/Sprites/Themes/Basket_BlockyCraft.png",
                "Assets/Sprites/Themes/BasketBack_BlockyCraft.png"
            };
            foreach (string path in pointBaskets)
            {
                if (File.Exists(Path.Combine(Application.dataPath, path.Substring("Assets/".Length))))
                {
                    ConfigureSpriteImport(path, 200f, null, FilterMode.Point);
                }
            }

            string[] bilinearFruitPacks = { "MatchaBakery", "ClayStudio", "StarlightJelly", "RibbonKawaii" };
            string[] pointFruitPacks = { "PixelArcade", "BlockyCraft" };
            string[] fruitItems = { "Apple", "Banana", "Orange", "Watermelon", "Strawberry", "GoldenStarfruit", "Bomb", "HeartPickup" };
            foreach (string item in fruitItems)
            {
                foreach (string pack in bilinearFruitPacks)
                {
                    string packItemPath = $"Assets/Sprites/Themes/Fruits_{pack}/{item}.png";
                    if (File.Exists(Path.Combine(Application.dataPath, packItemPath.Substring("Assets/".Length))))
                    {
                        ConfigureSpriteImport(packItemPath, 100f, null, FilterMode.Bilinear);
                    }
                }

                foreach (string pack in pointFruitPacks)
                {
                    string packItemPath = $"Assets/Sprites/Themes/Fruits_{pack}/{item}.png";
                    if (File.Exists(Path.Combine(Application.dataPath, packItemPath.Substring("Assets/".Length))))
                    {
                        ConfigureSpriteImport(packItemPath, 100f, null, FilterMode.Point);
                    }
                }
            }
        }

        private static void EnsureFolder(string assetPath)
        {
            string fullPath = Path.Combine(Application.dataPath, assetPath.Substring("Assets/".Length));
            if (!Directory.Exists(fullPath))
                Directory.CreateDirectory(fullPath);
        }

        private static void SaveTexture(Texture2D tex, string relativeFileName)
        {
            string fullPath = Path.Combine(Application.dataPath, "Sprites", relativeFileName);
            string dir = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);
            byte[] pngData = tex.EncodeToPNG();
            File.WriteAllBytes(fullPath, pngData);
            Object.DestroyImmediate(tex);
        }

        private static void ConfigureSpriteImport(string assetPath, float ppu, Vector4? border = null, FilterMode filterMode = FilterMode.Bilinear)
        {
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = ppu;
            importer.filterMode = filterMode;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.wrapMode = TextureWrapMode.Clamp;

            if (border.HasValue)
            {
                importer.spriteBorder = border.Value;
            }

            importer.SaveAndReimport();
        }

        // ------------------------------------------------------------------
        // Math / SDF helpers
        // ------------------------------------------------------------------
        private static float Smoothstep(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        private static float SdCircle(Vector2 p, Vector2 c, float r)
        {
            return (p - c).magnitude - r;
        }

        private static float SdEllipse(Vector2 p, Vector2 c, float rx, float ry)
        {
            Vector2 d = p - c;
            float nx = d.x / rx;
            float ny = d.y / ry;
            float k0 = Mathf.Sqrt(nx * nx + ny * ny);
            if (k0 < 1e-5f) return -Mathf.Min(rx, ry);
            float k1 = Mathf.Sqrt((nx / rx) * (nx / rx) + (ny / ry) * (ny / ry));
            return k0 * (k0 - 1f) / k1;
        }

        private static float SdCapsule(Vector2 p, Vector2 a, Vector2 b, float r)
        {
            Vector2 pa = p - a;
            Vector2 ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
            return (pa - ba * h).magnitude - r;
        }

        private static float SdRoundedBox(Vector2 p, Vector2 c, Vector2 halfSize, float radius)
        {
            Vector2 q = new Vector2(Mathf.Abs(p.x - c.x), Mathf.Abs(p.y - c.y)) - halfSize + new Vector2(radius, radius);
            return Mathf.Min(Mathf.Max(q.x, q.y), 0f) + new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude - radius;
        }

        private static float SdTrapezoid(Vector2 p, float r1, float r2, float he)
        {
            Vector2 k1 = new Vector2(r2, he);
            Vector2 k2 = new Vector2(r2 - r1, 2f * he);
            p.x = Mathf.Abs(p.x);
            Vector2 ca = new Vector2(p.x - Mathf.Min(p.x, (p.y < 0f) ? r1 : r2), Mathf.Abs(p.y) - he);
            Vector2 cb = p - k1 + k2 * Mathf.Clamp01(Vector2.Dot(k1 - p, k2) / Vector2.Dot(k2, k2));
            float s = (cb.x < 0f && ca.y < 0f) ? -1f : 1f;
            return s * Mathf.Sqrt(Mathf.Min(Vector2.Dot(ca, ca), Vector2.Dot(cb, cb)));
        }

        private static float SmoothMin(float a, float b, float k)
        {
            float h = Mathf.Clamp01(0.5f + 0.5f * (b - a) / k);
            return Mathf.Lerp(b, a, h) - k * h * (1f - h);
        }

        private static Vector2 Rotate(Vector2 p, float angleRad)
        {
            float c = Mathf.Cos(angleRad);
            float s = Mathf.Sin(angleRad);
            return new Vector2(p.x * c - p.y * s, p.x * s + p.y * c);
        }

        private static Color BlendOver(Color dst, Color src)
        {
            float outA = src.a + dst.a * (1f - src.a);
            if (outA < 1e-5f) return Color.clear;
            Color res = (src * src.a + dst * dst.a * (1f - src.a)) / outA;
            res.a = outA;
            return res;
        }

        private static Color DrawOutlinedShape(Color dst, float sd, float outlineWidth, Color fill, Color outline, float aa = 1.5f)
        {
            float fillMask = 1f - Smoothstep(-aa, aa, sd);
            float outMask = 1f - Smoothstep(-aa, aa, sd - outlineWidth);

            Color c = dst;
            if (outMask > 0.001f)
            {
                Color oc = outline;
                oc.a *= outMask;
                c = BlendOver(c, oc);
            }
            if (fillMask > 0.001f)
            {
                Color fc = fill;
                fc.a *= fillMask;
                c = BlendOver(c, fc);
            }
            return c;
        }

        private static Color DrawFill(Color dst, float sd, Color fill, float aa = 1.5f)
        {
            float mask = 1f - Smoothstep(-aa, aa, sd);
            if (mask <= 0.001f) return dst;
            Color fc = fill;
            fc.a *= mask;
            return BlendOver(dst, fc);
        }

        // ------------------------------------------------------------------
        // 1. Basket (256x140)
        // ------------------------------------------------------------------
        private static void GenerateBasket()
        {
            const int w = 256, h = 140;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color[w * h];

            Color woodLight = new Color(0.95f, 0.70f, 0.30f, 1f);
            Color woodMid = new Color(0.84f, 0.54f, 0.20f, 1f);
            Color woodDark = new Color(0.64f, 0.36f, 0.12f, 1f);
            Color rimLight = new Color(1.00f, 0.82f, 0.42f, 1f);
            Color rimMid = new Color(0.90f, 0.62f, 0.24f, 1f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x - w * 0.5f, y - h * 0.5f);
                    Color col = Color.clear;

                    // Main woven body trapezoid (wide top, flat bottom) — front wall rendered in front of fruits
                    Vector2 bodyP = new Vector2(p.x, p.y + 8f);
                    float sdBody = SdTrapezoid(bodyP, 78f, 108f, 46f) - 8f;

                    // Compute woven pattern color
                    float nx = Mathf.Clamp(p.x / 110f, -1f, 1f);
                    float ny = Mathf.Clamp((p.y + 54f) / 100f, 0f, 1f);
                    Color baseWood = Color.Lerp(woodDark, woodMid, ny * 0.8f + 0.2f);
                    baseWood = Color.Lerp(baseWood, woodLight, Mathf.Max(0f, 1f - Mathf.Abs(nx + 0.25f) * 1.4f) * 0.45f);

                    // Horizontal & vertical weave bands
                    float row = Mathf.Floor((p.y + 60f) / 16f);
                    float colIdx = Mathf.Floor((p.x + 128f + (row % 2f) * 14f) / 28f);
                    float cellX = Mathf.Repeat(p.x + 128f + (row % 2f) * 14f, 28f) / 28f;
                    float cellY = Mathf.Repeat(p.y + 60f, 16f) / 16f;
                    float weaveShade = Mathf.Sin(cellX * Mathf.PI) * 0.14f + Mathf.Sin(cellY * Mathf.PI) * 0.12f - 0.12f;
                    if (((int)row + (int)colIdx) % 2 == 0) weaveShade += 0.06f;

                    Color wovenCol = new Color(
                        Mathf.Clamp01(baseWood.r + weaveShade),
                        Mathf.Clamp01(baseWood.g + weaveShade * 0.85f),
                        Mathf.Clamp01(baseWood.b + weaveShade * 0.5f),
                        1f
                    );

                    // Subtle horizontal groove lines
                    float groove = 1f - Smoothstep(0f, 2.2f, Mathf.Abs(cellY - 0.05f) * 16f);
                    wovenCol = Color.Lerp(wovenCol, woodDark * 0.82f, groove * 0.5f);

                    // Bottom wood shadow
                    if (p.y < -36f)
                        wovenCol = Color.Lerp(wovenCol, woodDark * 0.85f, Smoothstep(-36f, -54f, p.y));

                    col = DrawOutlinedShape(col, sdBody, 5.5f, wovenCol, OutlineColor);

                    // Rolled thick rim across top of basket
                    float sdRim = SdRoundedBox(p, new Vector2(0f, 38f), new Vector2(116f, 13f), 12f);
                    float rimGrad = Mathf.Clamp01((p.y - 26f) / 24f);
                    Color rimCol = Color.Lerp(rimMid, rimLight, rimGrad);
                    // Diagonal weave stripes on rim
                    float diag = Mathf.Sin((p.x * 0.18f + p.y * 0.12f)) * 0.5f + 0.5f;
                    rimCol = Color.Lerp(rimCol, woodDark, diag * 0.15f);
                    // Bright glossy highlight strip on rim
                    float rimSpec = 1f - Smoothstep(0f, 3.5f, SdCapsule(p, new Vector2(-88f, 44f), new Vector2(58f, 44f), 2.5f));
                    rimCol = Color.Lerp(rimCol, new Color(1f, 0.97f, 0.82f, 1f), rimSpec * 0.65f);

                    col = DrawOutlinedShape(col, sdRim, 5.5f, rimCol, OutlineColor);

                    pixels[y * w + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            SaveTexture(tex, "Basket.png");
        }

        // ------------------------------------------------------------------
        // 1b. BasketBack (256x140) — dark inner cavity behind caught fruits
        // ------------------------------------------------------------------
        private static void GenerateBasketBack()
        {
            const int w = 256, h = 140;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color[w * h];

            Color darkInteriorTop = new Color(0.36f, 0.19f, 0.09f, 1f);
            Color darkInteriorBottom = new Color(0.22f, 0.11f, 0.05f, 1f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x - w * 0.5f, y - h * 0.5f);
                    Color col = Color.clear;

                    // Upper back rim ellipse + inner body shadow behind fruits
                    float sdInnerRim = SdEllipse(p, new Vector2(0f, 44f), 110f, 19f);
                    Vector2 bodyP = new Vector2(p.x, p.y + 8f);
                    float sdInnerBody = SdTrapezoid(bodyP, 76f, 106f, 44f) - 6f;
                    float sdCombined = Mathf.Min(sdInnerRim, sdInnerBody);

                    float grad = Mathf.Clamp01((p.y + 52f) / 110f);
                    Color innerCol = Color.Lerp(darkInteriorBottom, darkInteriorTop, grad);
                    col = DrawOutlinedShape(col, sdCombined, 5f, innerCol, OutlineColor);

                    pixels[y * w + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            SaveTexture(tex, "BasketBack.png");
        }

        // ------------------------------------------------------------------
        // 2. Apple (256x256)
        // ------------------------------------------------------------------
        private static void GenerateApple()
        {
            const int s = 256;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var pixels = new Color[s * s];

            Color redBright = new Color(1.00f, 0.24f, 0.22f, 1f);
            Color redMid = new Color(0.88f, 0.10f, 0.14f, 1f);
            Color redDeep = new Color(0.58f, 0.04f, 0.10f, 1f);
            Color stemCol = new Color(0.45f, 0.25f, 0.12f, 1f);
            Color leafLight = new Color(0.42f, 0.88f, 0.26f, 1f);
            Color leafDark = new Color(0.18f, 0.62f, 0.16f, 1f);

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x - s * 0.5f, y - s * 0.5f);
                    Color col = Color.clear;

                    // Apple twin-lobe body with indented top and bottom
                    float leftLobe = SdEllipse(p, new Vector2(-28f, -10f), 62f, 76f);
                    float rightLobe = SdEllipse(p, new Vector2(28f, -10f), 62f, 76f);
                    float body = SmoothMin(leftLobe, rightLobe, 22f);
                    // Subtle taper toward bottom
                    body += Mathf.Max(0f, -p.y - 20f) * 0.08f;

                    float lightFactor = Mathf.Clamp01(1f - (p - new Vector2(-34f, 24f)).magnitude / 145f);
                    Color appleCol = Color.Lerp(redDeep, redMid, Smoothstep(0.1f, 0.6f, lightFactor));
                    appleCol = Color.Lerp(appleCol, redBright, Smoothstep(0.45f, 0.95f, lightFactor));

                    // Glossy highlight arc on top-left cheek
                    Vector2 hp = Rotate(p - new Vector2(-42f, 22f), -0.45f);
                    float spec = SdEllipse(hp, Vector2.zero, 13f, 28f);
                    float specDot = SdCircle(p, new Vector2(-56f, -16f), 7f);
                    appleCol = DrawFill(appleCol, spec, new Color(1f, 0.95f, 0.95f, 0.78f), 2.5f);
                    appleCol = DrawFill(appleCol, specDot, new Color(1f, 0.95f, 0.95f, 0.65f), 2f);

                    col = DrawOutlinedShape(col, body, 8f, appleCol, OutlineColor);

                    // Top dimple crease
                    float dimple = SdCapsule(p, new Vector2(-16f, 52f), new Vector2(16f, 52f), 2.2f);
                    col = DrawFill(col, dimple, new Color(0.42f, 0.04f, 0.08f, 0.65f), 1.5f);

                    // Curved stem
                    float stem = SdCapsule(p, new Vector2(0f, 54f), new Vector2(10f, 92f), 6.5f);
                    col = DrawOutlinedShape(col, stem, 6f, stemCol, OutlineColor);

                    // Leaf on right of stem
                    Vector2 lp = Rotate(p - new Vector2(36f, 78f), 0.45f);
                    float leaf = SdEllipse(lp, Vector2.zero, 30f, 15f);
                    Color lCol = lp.y > 0f ? leafLight : leafDark;
                    col = DrawOutlinedShape(col, leaf, 6f, lCol, OutlineColor);

                    pixels[y * s + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            SaveTexture(tex, "Apple.png");
        }

        // ------------------------------------------------------------------
        // 3. Banana (256x256)
        // ------------------------------------------------------------------
        private static void GenerateBanana()
        {
            const int s = 256;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var pixels = new Color[s * s];

            Color yellowBright = new Color(1.00f, 0.93f, 0.24f, 1f);
            Color yellowMid = new Color(1.00f, 0.80f, 0.12f, 1f);
            Color yellowShadow = new Color(0.86f, 0.60f, 0.06f, 1f);
            Color brownTip = new Color(0.42f, 0.24f, 0.10f, 1f);

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x - s * 0.5f, y - s * 0.5f);
                    // Rotate slightly so banana sits diagonally in a classic dynamic arc
                    Vector2 rp = Rotate(p, -0.35f);

                    // Crescent: intersection / difference of two circles
                    float outer = SdCircle(rp, new Vector2(-18f, 30f), 108f);
                    float inner = SdCircle(rp, new Vector2(-38f, 68f), 86f);
                    float banana = Mathf.Max(outer, -inner);
                    // Trim bottom/top ends smoothly
                    float capA = SdCircle(rp, new Vector2(-78f, -44f), 26f);
                    float capB = SdCircle(rp, new Vector2(72f, 54f), 22f);
                    banana = SmoothMin(banana, Mathf.Max(outer, -inner + 4f), 4f);
                    // Soft round the crescent tips by intersecting with a bounding ellipse
                    float bounds = SdEllipse(rp, new Vector2(0f, -6f), 96f, 78f);
                    banana = Mathf.Max(banana, bounds);

                    // Smooth inner ridge shading
                    float ridge = Mathf.Clamp01((-inner) / 48f);
                    Color bCol = Color.Lerp(yellowBright, yellowMid, Smoothstep(0.1f, 0.6f, ridge));
                    bCol = Color.Lerp(bCol, yellowShadow, Smoothstep(0.55f, 1.0f, ridge));

                    // Glossy stripe along middle curve
                    float gloss = Mathf.Abs(SdCircle(rp, new Vector2(-28f, 52f), 92f));
                    float glossMask = (1f - Smoothstep(2f, 7f, gloss)) * (1f - Smoothstep(65f, 82f, Mathf.Abs(rp.x)));
                    bCol = Color.Lerp(bCol, new Color(1f, 0.99f, 0.80f, 1f), glossMask * 0.65f);

                    // Brown tips at both ends
                    float tipLeft = SdCircle(rp, new Vector2(-84f, -26f), 16f);
                    float tipRight = SdCircle(rp, new Vector2(78f, 44f), 17f);
                    bCol = DrawFill(bCol, tipLeft, brownTip, 2f);
                    bCol = DrawFill(bCol, tipRight, brownTip, 2f);

                    Color col = DrawOutlinedShape(Color.clear, banana, 8f, bCol, OutlineColor);

                    // Top stem stub
                    float stem = SdCapsule(rp, new Vector2(74f, 46f), new Vector2(92f, 64f), 7f);
                    col = DrawOutlinedShape(col, stem, 6f, brownTip, OutlineColor);

                    pixels[y * s + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            SaveTexture(tex, "Banana.png");
        }

        // ------------------------------------------------------------------
        // 4. Orange (256x256)
        // ------------------------------------------------------------------
        private static void GenerateOrange()
        {
            const int s = 256;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var pixels = new Color[s * s];

            Color orangeLight = new Color(1.00f, 0.68f, 0.14f, 1f);
            Color orangeMid = new Color(1.00f, 0.50f, 0.06f, 1f);
            Color orangeDark = new Color(0.84f, 0.32f, 0.02f, 1f);
            Color dimpleCol = new Color(0.76f, 0.28f, 0.02f, 0.45f);
            Color leafLight = new Color(0.38f, 0.85f, 0.25f, 1f);
            Color leafDark = new Color(0.18f, 0.58f, 0.16f, 1f);

            Vector2[] dimples =
            {
                new Vector2(36f, -28f), new Vector2(52f, -8f), new Vector2(22f, -48f),
                new Vector2(46f, -42f), new Vector2(14f, -24f), new Vector2(60f, -26f),
                new Vector2(-42f, -46f), new Vector2(-24f, -58f), new Vector2(0f, -60f)
            };

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x - s * 0.5f, y - s * 0.5f);
                    Color col = Color.clear;

                    float body = SdCircle(p, new Vector2(0f, -10f), 84f);

                    float lightFactor = Mathf.Clamp01(1f - (p - new Vector2(-30f, 24f)).magnitude / 145f);
                    Color oCol = Color.Lerp(orangeDark, orangeMid, Smoothstep(0.12f, 0.55f, lightFactor));
                    oCol = Color.Lerp(oCol, orangeLight, Smoothstep(0.45f, 0.95f, lightFactor));

                    // Subtle citrus pores/dimples
                    foreach (var d in dimples)
                    {
                        float dd = SdCircle(p, d, 3.6f);
                        oCol = DrawFill(oCol, dd, dimpleCol, 1.5f);
                    }

                    // Glossy curved highlight
                    Vector2 hp = Rotate(p - new Vector2(-38f, 22f), -0.55f);
                    float spec = SdEllipse(hp, Vector2.zero, 12f, 26f);
                    oCol = DrawFill(oCol, spec, new Color(1f, 0.97f, 0.88f, 0.72f), 2.5f);

                    col = DrawOutlinedShape(col, body, 8f, oCol, OutlineColor);

                    // Green stem & leaf on top
                    float stem = SdCapsule(p, new Vector2(0f, 68f), new Vector2(-4f, 94f), 5.5f);
                    col = DrawOutlinedShape(col, stem, 5.5f, leafDark, OutlineColor);

                    Vector2 lp = Rotate(p - new Vector2(26f, 84f), 0.32f);
                    float leaf = SdEllipse(lp, Vector2.zero, 28f, 13f);
                    col = DrawOutlinedShape(col, leaf, 5.5f, lp.y > 0 ? leafLight : leafDark, OutlineColor);

                    // Small green star calyx at stem base
                    float calyx = SdEllipse(p, new Vector2(0f, 70f), 14f, 7f);
                    col = DrawOutlinedShape(col, calyx, 4.5f, leafDark, OutlineColor);

                    pixels[y * s + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            SaveTexture(tex, "Orange.png");
        }

        // ------------------------------------------------------------------
        // 5. Watermelon (256x256)
        // ------------------------------------------------------------------
        private static void GenerateWatermelon()
        {
            const int s = 256;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var pixels = new Color[s * s];

            Color greenBright = new Color(0.32f, 0.84f, 0.36f, 1f);
            Color greenMid = new Color(0.16f, 0.66f, 0.24f, 1f);
            Color greenDeep = new Color(0.08f, 0.44f, 0.16f, 1f);
            Color stripeCol = new Color(0.05f, 0.30f, 0.12f, 1f);

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x - s * 0.5f, y - s * 0.5f);
                    Color col = Color.clear;

                    float body = SdCircle(p, new Vector2(0f, -4f), 98f);

                    float lightFactor = Mathf.Clamp01(1f - (p - new Vector2(-36f, 34f)).magnitude / 170f);
                    Color wCol = Color.Lerp(greenDeep, greenMid, Smoothstep(0.1f, 0.55f, lightFactor));
                    wCol = Color.Lerp(wCol, greenBright, Smoothstep(0.45f, 0.95f, lightFactor));

                    // Curved spherical wavy stripes
                    Vector2 sp = p - new Vector2(0f, -4f);
                    float yNorm = Mathf.Clamp(sp.y / 98f, -0.98f, 0.98f);
                    float latScale = Mathf.Sqrt(Mathf.Max(0.08f, 1f - yNorm * yNorm));
                    float lon = sp.x / (98f * latScale);
                    float wave = Mathf.Sin(sp.y * 0.18f) * 0.07f;
                    float stripePattern = Mathf.Sin((lon + wave) * Mathf.PI * 4.5f);
                    float stripeMask = Smoothstep(0.25f, 0.48f, stripePattern);
                    wCol = Color.Lerp(wCol, stripeCol, stripeMask * 0.82f);

                    // Soft specular shine
                    Vector2 hp = Rotate(p - new Vector2(-42f, 34f), -0.55f);
                    float spec = SdEllipse(hp, Vector2.zero, 14f, 32f);
                    wCol = DrawFill(wCol, spec, new Color(0.86f, 1f, 0.88f, 0.55f), 3f);

                    col = DrawOutlinedShape(col, body, 8.5f, wCol, OutlineColor);

                    // Cute curly stem nub
                    float stem = SdCapsule(p, new Vector2(0f, 92f), new Vector2(10f, 108f), 6f);
                    col = DrawOutlinedShape(col, stem, 5f, new Color(0.42f, 0.28f, 0.14f, 1f), OutlineColor);

                    pixels[y * s + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            SaveTexture(tex, "Watermelon.png");
        }

        // ------------------------------------------------------------------
        // 6. Strawberry (256x256)
        // ------------------------------------------------------------------
        private static void GenerateStrawberry()
        {
            const int s = 256;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var pixels = new Color[s * s];

            Color berryBright = new Color(1.00f, 0.22f, 0.48f, 1f);
            Color berryMid = new Color(0.92f, 0.10f, 0.34f, 1f);
            Color berryDark = new Color(0.66f, 0.04f, 0.22f, 1f);
            Color seedCol = new Color(1.00f, 0.90f, 0.34f, 1f);
            Color crownLight = new Color(0.36f, 0.88f, 0.28f, 1f);
            Color crownDark = new Color(0.16f, 0.62f, 0.16f, 1f);

            Vector2[] seeds =
            {
                new Vector2(-36f, 22f), new Vector2(0f, 26f), new Vector2(36f, 22f),
                new Vector2(-46f, -6f), new Vector2(-16f, -2f), new Vector2(16f, -2f), new Vector2(46f, -6f),
                new Vector2(-30f, -34f), new Vector2(0f, -32f), new Vector2(30f, -34f),
                new Vector2(-14f, -60f), new Vector2(14f, -60f)
            };

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x - s * 0.5f, y - s * 0.5f);
                    Color col = Color.clear;

                    // Plump heart / tapered strawberry silhouette (wide rounded top, gently tapered tip)
                    Vector2 hpBerry = new Vector2(p.x, p.y + 18f);
                    float yNorm = Mathf.Clamp((hpBerry.y + 88f) / 160f, 0f, 1f);
                    float halfW = Mathf.Lerp(20f, 78f, Mathf.Pow(yNorm, 0.52f));
                    // Rounded upper berry curve + smooth tapered bottom cone
                    float dx = Mathf.Abs(hpBerry.x) / Mathf.Max(1f, halfW);
                    float dy = (hpBerry.y - 8f) / 76f;
                    float body = (Mathf.Sqrt(dx * dx + dy * dy) - 1f) * Mathf.Min(halfW, 74f);
                    // Smooth plump shoulders at top
                    float shoulderL = SdCircle(p, new Vector2(-28f, 18f), 50f);
                    float shoulderR = SdCircle(p, new Vector2(28f, 18f), 50f);
                    float midFill = SdCircle(p, new Vector2(0f, -18f), 56f);
                    float tip = SdCircle(p, new Vector2(0f, -54f), 32f);
                    body = SmoothMin(SmoothMin(shoulderL, shoulderR, 18f), SmoothMin(midFill, tip, 22f), 20f);

                    float lightFactor = Mathf.Clamp01(1f - (p - new Vector2(-28f, 20f)).magnitude / 135f);
                    Color sCol = Color.Lerp(berryDark, berryMid, Smoothstep(0.12f, 0.58f, lightFactor));
                    sCol = Color.Lerp(sCol, berryBright, Smoothstep(0.45f, 0.95f, lightFactor));

                    // Seeds
                    foreach (var sdPos in seeds)
                    {
                        float sdSeed = SdEllipse(p, sdPos, 4.2f, 6.8f);
                        sCol = DrawOutlinedShape(sCol, sdSeed, 1.8f, seedCol, new Color(0.50f, 0.04f, 0.14f, 0.7f), 1.2f);
                    }

                    // Gloss highlight
                    Vector2 hp = Rotate(p - new Vector2(-36f, 24f), -0.4f);
                    float spec = SdEllipse(hp, Vector2.zero, 9f, 20f);
                    sCol = DrawFill(sCol, spec, new Color(1f, 0.92f, 0.96f, 0.65f), 2f);

                    col = DrawOutlinedShape(col, body, 8f, sCol, OutlineColor);

                    // Leafy crown (5 leaves fanning out from top center)
                    float crown = 999f;
                    float[] angles = { -1.1f, -0.55f, 0f, 0.55f, 1.1f };
                    for (int i = 0; i < angles.Length; i++)
                    {
                        Vector2 lp = Rotate(p - new Vector2(0f, 66f), angles[i]);
                        float l = SdEllipse(lp, new Vector2(0f, 16f), 12f, 28f);
                        crown = Mathf.Min(crown, l);
                    }
                    float crownCap = SdEllipse(p, new Vector2(0f, 66f), 32f, 14f);
                    crown = SmoothMin(crown, crownCap, 6f);
                    Color cCol = p.y > 68f ? crownLight : crownDark;
                    col = DrawOutlinedShape(col, crown, 6.5f, cCol, OutlineColor);

                    pixels[y * s + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            SaveTexture(tex, "Strawberry.png");
        }

        // ------------------------------------------------------------------
        // 7. Golden Starfruit (256x256)
        // ------------------------------------------------------------------
        private static void GenerateGoldenStarfruit()
        {
            const int s = 256;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var pixels = new Color[s * s];

            Color goldWhite = new Color(1.00f, 0.99f, 0.78f, 1f);
            Color goldBright = new Color(1.00f, 0.88f, 0.16f, 1f);
            Color goldRich = new Color(0.98f, 0.64f, 0.04f, 1f);
            Color goldOutline = new Color(0.45f, 0.22f, 0.02f, 1f);

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x - s * 0.5f, y - s * 0.5f);
                    Color col = Color.clear;

                    // Soft outer golden aura glow
                    float r = p.magnitude;
                    float aura = 1f - Smoothstep(42f, 120f, r);
                    col = BlendOver(col, new Color(1f, 0.92f, 0.35f, aura * 0.42f));

                    // Rounded 5-pointed star SDF via polar modulation
                    float angle = Mathf.Atan2(p.y, p.x) - Mathf.PI * 0.5f;
                    float starWave = Mathf.Cos(angle * 5f);
                    float targetRadius = Mathf.Lerp(46f, 94f, starWave * 0.5f + 0.5f);
                    // Slight sharpening for crisp star tips while staying friendly & rounded
                    float sdStar = (r - targetRadius) * 0.82f;

                    float radialT = Mathf.Clamp01(r / 92f);
                    Color stCol = Color.Lerp(goldWhite, goldBright, Smoothstep(0.05f, 0.45f, radialT));
                    stCol = Color.Lerp(stCol, goldRich, Smoothstep(0.55f, 1.0f, radialT));

                    // Facet sheen lines pointing to each star tip
                    float facet = Mathf.Abs(Mathf.Sin(angle * 2.5f));
                    stCol = Color.Lerp(stCol, goldWhite, (1f - Smoothstep(0f, 0.18f, facet)) * (1f - radialT) * 0.45f);

                    col = DrawOutlinedShape(col, sdStar, 7.5f, stCol, goldOutline);

                    // Cute center sparkle highlight
                    float sparkle = SdCircle(p, new Vector2(-12f, 14f), 11f);
                    col = DrawFill(col, sparkle, new Color(1f, 1f, 0.94f, 0.85f), 2.5f);

                    pixels[y * s + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            SaveTexture(tex, "GoldenStarfruit.png");
        }

        // ------------------------------------------------------------------
        // 8. Bomb (256x256)
        // ------------------------------------------------------------------
        private static void GenerateBomb()
        {
            const int s = 256;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var pixels = new Color[s * s];

            Color charcoalLight = new Color(0.32f, 0.35f, 0.40f, 1f);
            Color charcoalMid = new Color(0.16f, 0.18f, 0.22f, 1f);
            Color charcoalDark = new Color(0.08f, 0.09f, 0.12f, 1f);
            Color warnRed = new Color(0.95f, 0.16f, 0.14f, 1f);
            Color warnYellow = new Color(1.00f, 0.82f, 0.12f, 1f);
            Color fuseRope = new Color(0.76f, 0.58f, 0.34f, 1f);

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x - s * 0.5f, y - s * 0.5f);
                    Color col = Color.clear;

                    // Fuse rope curving up-right
                    float fuseA = SdCapsule(p, new Vector2(0f, 68f), new Vector2(22f, 92f), 5.5f);
                    float fuseB = SdCapsule(p, new Vector2(22f, 92f), new Vector2(52f, 94f), 5f);
                    float fuse = SmoothMin(fuseA, fuseB, 6f);
                    col = DrawOutlinedShape(col, fuse, 4.5f, fuseRope, OutlineColor);

                    // Top iron fuse collar
                    float cap = SdRoundedBox(p, new Vector2(0f, 56f), new Vector2(22f, 14f), 6f);
                    col = DrawOutlinedShape(col, cap, 6.5f, charcoalLight, OutlineColor);

                    // Main charcoal sphere
                    float body = SdCircle(p, new Vector2(0f, -18f), 78f);

                    float lightFactor = Mathf.Clamp01(1f - (p - new Vector2(-28f, 12f)).magnitude / 135f);
                    Color bCol = Color.Lerp(charcoalDark, charcoalMid, Smoothstep(0.1f, 0.55f, lightFactor));
                    bCol = Color.Lerp(bCol, charcoalLight, Smoothstep(0.55f, 0.95f, lightFactor));

                    // Red warning band wrapping horizontally across center of bomb
                    float bandY = Mathf.Abs(p.y + 18f);
                    float bandMask = 1f - Smoothstep(11f, 14f, bandY);
                    Color bandColor = warnRed;
                    // Subtle hazard yellow chevrons inside red band
                    float chevron = Mathf.Repeat(p.x + bandY * 0.7f + 200f, 28f);
                    if (chevron < 9f)
                        bandColor = Color.Lerp(warnRed, warnYellow, 0.85f);
                    bCol = Color.Lerp(bCol, bandColor, bandMask);

                    // Metallic glossy shine
                    Vector2 hp = Rotate(p - new Vector2(-32f, 14f), -0.55f);
                    float spec = SdEllipse(hp, Vector2.zero, 10f, 24f);
                    bCol = DrawFill(bCol, spec, new Color(0.85f, 0.90f, 1f, 0.65f), 2.5f);

                    col = DrawOutlinedShape(col, body, 8f, bCol, OutlineColor);

                    // Sizzling bright orange/yellow/white fuse spark at (56, 94)
                    Vector2 sp = p - new Vector2(58f, 94f);
                    float sr = sp.magnitude;
                    float sAngle = Mathf.Atan2(sp.y, sp.x);
                    float rays = Mathf.Cos(sAngle * 6f) * 0.5f + 0.5f;
                    float outerSparkR = Mathf.Lerp(12f, 32f, rays);
                    float innerSparkR = Mathf.Lerp(7f, 18f, rays);

                    // Soft glow around spark
                    float sparkGlow = 1f - Smoothstep(8f, 44f, sr);
                    col = BlendOver(col, new Color(1f, 0.55f, 0.1f, sparkGlow * 0.55f));

                    col = DrawFill(col, sr - outerSparkR, new Color(1f, 0.42f, 0.05f, 1f), 2f);
                    col = DrawFill(col, sr - innerSparkR, new Color(1f, 0.90f, 0.20f, 1f), 2f);
                    col = DrawFill(col, sr - 7.5f, Color.white, 1.8f);

                    pixels[y * s + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            SaveTexture(tex, "Bomb.png");
        }

        // ------------------------------------------------------------------
        // 9. SoftCircle (64x64)
        // ------------------------------------------------------------------
        private static void GenerateSoftCircle()
        {
            const int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var pixels = new Color[s * s];
            float half = s * 0.5f;

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - half, y + 0.5f - half);
                    float dist = p.magnitude / (half - 2f);
                    float a = Mathf.Pow(Mathf.Clamp01(1f - dist), 1.6f);
                    pixels[y * s + x] = new Color(1f, 1f, 1f, a);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            SaveTexture(tex, "SoftCircle.png");
        }

        // ------------------------------------------------------------------
        // 10. Cloud (256x128)
        // ------------------------------------------------------------------
        private static void GenerateCloud()
        {
            const int w = 256, h = 128;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color[w * h];

            Color cloudTop = new Color(1f, 1f, 1f, 0.96f);
            Color cloudBot = new Color(0.86f, 0.95f, 1f, 0.94f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x - w * 0.5f, y - h * 0.5f);

                    float c1 = SdCircle(p, new Vector2(-62f, -10f), 34f);
                    float c2 = SdCircle(p, new Vector2(-24f, 10f), 44f);
                    float c3 = SdCircle(p, new Vector2(26f, 6f), 42f);
                    float c4 = SdCircle(p, new Vector2(66f, -12f), 32f);
                    float baseBox = SdRoundedBox(p, new Vector2(0f, -20f), new Vector2(78f, 22f), 18f);

                    float sd = Mathf.Min(Mathf.Min(c1, c2), Mathf.Min(c3, c4));
                    sd = SmoothMin(sd, baseBox, 8f);

                    float grad = Mathf.Clamp01((p.y + 42f) / 86f);
                    Color cCol = Color.Lerp(cloudBot, cloudTop, Smoothstep(0.1f, 0.75f, grad));
                    pixels[y * w + x] = DrawFill(Color.clear, sd, cCol, 2.5f);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            SaveTexture(tex, "Cloud.png");
        }

        // ------------------------------------------------------------------
        // 11. BgGradient (512x1024)
        // ------------------------------------------------------------------
        private static void GenerateBgGradient()
        {
            const int w = 512, h = 1024;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color[w * h];

            Color skyTop = new Color(0.32f, 0.75f, 1.00f, 1f);
            Color skyMid = new Color(0.64f, 0.91f, 1.00f, 1f);
            Color horizonCream = new Color(1.00f, 0.96f, 0.84f, 1f);
            Color farHill = new Color(0.64f, 0.89f, 0.52f, 1f);
            Color midHill = new Color(0.49f, 0.83f, 0.39f, 1f);
            Color nearMeadow = new Color(0.38f, 0.76f, 0.31f, 1f);

            for (int y = 0; y < h; y++)
            {
                float v = (float)y / (h - 1);
                Color skyCol;
                if (v > 0.45f)
                    skyCol = Color.Lerp(skyMid, skyTop, (v - 0.45f) / 0.55f);
                else
                    skyCol = Color.Lerp(horizonCream, skyMid, v / 0.45f);

                for (int x = 0; x < w; x++)
                {
                    float u = (float)x / (w - 1);
                    Color col = skyCol;

                    // Soft pastel sun glow top-right
                    Vector2 sunPos = new Vector2(0.80f, 0.86f);
                    float sunDist = new Vector2((u - sunPos.x) * 0.55f, v - sunPos.y).magnitude;
                    float sunGlow = 1f - Smoothstep(0.02f, 0.24f, sunDist);
                    col = Color.Lerp(col, new Color(1f, 0.98f, 0.80f, 1f), sunGlow * 0.55f);

                    // Rolling orchard hills at bottom 24% of screen
                    float hFar = 0.22f + Mathf.Sin(u * Mathf.PI * 1.6f + 0.4f) * 0.032f;
                    float hMid = 0.15f + Mathf.Sin(u * Mathf.PI * 2.1f + 2.2f) * 0.028f;
                    float hNear = 0.085f + Mathf.Sin(u * Mathf.PI * 1.4f + 4.3f) * 0.018f;

                    float maskFar = 1f - Smoothstep(hFar - 0.004f, hFar + 0.004f, v);
                    col = Color.Lerp(col, farHill, maskFar);

                    float maskMid = 1f - Smoothstep(hMid - 0.004f, hMid + 0.004f, v);
                    col = Color.Lerp(col, midHill, maskMid);

                    float maskNear = 1f - Smoothstep(hNear - 0.004f, hNear + 0.004f, v);
                    col = Color.Lerp(col, nearMeadow, maskNear);

                    pixels[y * w + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            SaveTexture(tex, "BgGradient.png");
        }

        // ------------------------------------------------------------------
        // Bonus UI Sprites (HeartFull, HeartEmpty, RoundedRect)
        // ------------------------------------------------------------------
        private static float SdHeart(Vector2 p, float scale)
        {
            p /= scale;
            p.y += 0.35f;
            p.x = Mathf.Abs(p.x);
            if (p.y + p.x > 1f)
                return ((p - new Vector2(0.25f, 0.75f)).magnitude - Mathf.Sqrt(2f) / 4f) * scale;
            float d1 = (p - new Vector2(0f, 1f)).sqrMagnitude;
            float t = 0.5f * Mathf.Max(p.x + p.y, 0f);
            float d2 = (p - new Vector2(t, t)).sqrMagnitude;
            return Mathf.Sqrt(Mathf.Min(d1, d2)) * Mathf.Sign(p.x - p.y) * scale;
        }

        private static void GenerateHeartFull()
        {
            const int s = 128;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var pixels = new Color[s * s];

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x - s * 0.5f, y - s * 0.5f + 10f);
                    float sd = SdHeart(p, 66f);
                    float grad = Mathf.Clamp01((p.y + 36f) / 72f);
                    Color hCol = Color.Lerp(new Color(0.80f, 0.08f, 0.18f, 1f), new Color(1.00f, 0.25f, 0.36f, 1f), grad);
                    float spec = SdCircle(p, new Vector2(-16f, 18f), 7.5f);
                    hCol = DrawFill(hCol, spec, new Color(1f, 0.92f, 0.94f, 0.75f), 2f);
                    pixels[y * s + x] = DrawOutlinedShape(Color.clear, sd, 5.5f, hCol, OutlineColor);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            SaveTexture(tex, "HeartFull.png");
        }

        private static void GenerateHeartEmpty()
        {
            const int s = 128;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var pixels = new Color[s * s];

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x - s * 0.5f, y - s * 0.5f + 10f);
                    float sd = SdHeart(p, 66f);
                    Color fill = new Color(0.20f, 0.16f, 0.18f, 0.35f);
                    Color outline = new Color(0.16f, 0.10f, 0.08f, 0.65f);
                    pixels[y * s + x] = DrawOutlinedShape(Color.clear, sd, 5.5f, fill, outline);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            SaveTexture(tex, "HeartEmpty.png");
        }

        private static void GenerateRoundedRect()
        {
            const int s = 128;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var pixels = new Color[s * s];

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x - s * 0.5f, y - s * 0.5f);
                    float sd = SdRoundedBox(p, Vector2.zero, new Vector2(56f, 56f), 24f);
                    pixels[y * s + x] = DrawOutlinedShape(Color.clear, sd, 4f, Color.white, new Color(1f, 1f, 1f, 0.95f), 1.5f);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            SaveTexture(tex, "RoundedRect.png");
        }

        // ------------------------------------------------------------------
        // Stylized Arcade UI Textures (9-slice glossy buttons, cards, pills, ribbon)
        // Neutral white-to-light-gray luminance so Unity Image.color tints them cleanly!
        // ------------------------------------------------------------------
        private static void GenerateUIButtonGlossy()
        {
            const int w = 256, h = 144;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color[w * h];

            Color shadowCol = new Color(0.10f, 0.06f, 0.04f, 0.42f);
            Color darkBevel = new Color(0.70f, 0.70f, 0.74f, 1f);
            Color midFill = new Color(0.94f, 0.94f, 0.96f, 1f);
            Color topFill = new Color(1.00f, 1.00f, 1.00f, 1f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x - w * 0.5f, y - h * 0.5f);
                    Color col = Color.clear;

                    // 1. Soft drop shadow underneath
                    float sdShadow = SdRoundedBox(p, new Vector2(0f, -12f), new Vector2(114f, 52f), 28f);
                    float shadowMask = 1f - Smoothstep(-2f, 9f, sdShadow);
                    if (shadowMask > 0.001f)
                        col = BlendOver(col, new Color(shadowCol.r, shadowCol.g, shadowCol.b, shadowCol.a * shadowMask));

                    // 2. Main button silhouette with thick dark cartoon outline + 3D bottom lip
                    float sdOuter = SdRoundedBox(p, new Vector2(0f, 2f), new Vector2(114f, 56f), 28f);
                    float sdFace = SdRoundedBox(p, new Vector2(0f, 9f), new Vector2(109f, 47f), 24f);

                    // Bottom 3D bevel body
                    col = DrawOutlinedShape(col, sdOuter, 6.5f, darkBevel, OutlineColor, 1.4f);

                    // Main raised glossy face
                    float ny = Mathf.Clamp01((p.y + 38f) / 94f);
                    Color faceCol = Color.Lerp(midFill, topFill, Smoothstep(0.15f, 0.90f, ny));

                    // Crisp glossy upper highlight band
                    float sdGloss = SdRoundedBox(p, new Vector2(0f, 34f), new Vector2(96f, 15f), 14f);
                    float glossMask = (1f - Smoothstep(-1.5f, 2.0f, sdGloss)) * (1f - Smoothstep(-1.5f, 1.5f, sdFace + 2f));
                    faceCol = Color.Lerp(faceCol, Color.white, glossMask * 0.55f);

                    // Subtle top rim bright hairline
                    float rimLine = 1f - Smoothstep(0f, 2.5f, Mathf.Abs(sdFace + 2.5f));
                    if (p.y > 12f)
                        faceCol = Color.Lerp(faceCol, Color.white, rimLine * 0.45f);

                    col = DrawFill(col, sdFace, faceCol, 1.5f);

                    pixels[y * w + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            SaveTexture(tex, "UI_ButtonGlossy.png");
        }

        private static void GenerateUIPanelCard()
        {
            const int s = 256;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var pixels = new Color[s * s];

            Color shadowCol = new Color(0.08f, 0.05f, 0.04f, 0.45f);
            Color bevelBottom = new Color(0.78f, 0.76f, 0.74f, 1f);
            Color innerRim = new Color(0.90f, 0.89f, 0.88f, 1f);
            Color faceLight = new Color(1.00f, 1.00f, 1.00f, 1f);

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x - s * 0.5f, y - s * 0.5f);
                    Color col = Color.clear;

                    // Drop shadow
                    float sdShadow = SdRoundedBox(p, new Vector2(0f, -12f), new Vector2(110f, 108f), 34f);
                    float shadowMask = 1f - Smoothstep(-2f, 11f, sdShadow);
                    if (shadowMask > 0.001f)
                        col = BlendOver(col, new Color(shadowCol.r, shadowCol.g, shadowCol.b, shadowCol.a * shadowMask));

                    // Chunky card outer shell with thick outline & 3D bottom lip
                    float sdOuter = SdRoundedBox(p, new Vector2(0f, 3f), new Vector2(110f, 110f), 34f);
                    col = DrawOutlinedShape(col, sdOuter, 7f, bevelBottom, OutlineColor, 1.5f);

                    // Raised inner face
                    float sdFace = SdRoundedBox(p, new Vector2(0f, 10f), new Vector2(104f, 101f), 28f);
                    float ny = Mathf.Clamp01((p.y + 92f) / 202f);
                    Color cardCol = Color.Lerp(innerRim, faceLight, Smoothstep(0.08f, 0.85f, ny));

                    // Soft inner glossy top sheen
                    float sdTopSheen = SdRoundedBox(p, new Vector2(0f, 88f), new Vector2(88f, 14f), 12f);
                    float sheenMask = (1f - Smoothstep(-2f, 3f, sdTopSheen)) * (1f - Smoothstep(-1.5f, 1.5f, sdFace + 4f));
                    cardCol = Color.Lerp(cardCol, Color.white, sheenMask * 0.50f);

                    col = DrawFill(col, sdFace, cardCol, 1.5f);

                    // Crisp inner inset trim border
                    float sdInset = Mathf.Abs(SdRoundedBox(p, new Vector2(0f, 10f), new Vector2(96f, 93f), 22f));
                    float insetMask = 1f - Smoothstep(0f, 2.2f, sdInset);
                    col = BlendOver(col, new Color(1f, 1f, 1f, insetMask * 0.32f));

                    pixels[y * s + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            SaveTexture(tex, "UI_PanelCard.png");
        }

        private static void GenerateUIHudPill()
        {
            const int w = 256, h = 128;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color[w * h];

            Color shadowCol = new Color(0.08f, 0.05f, 0.04f, 0.36f);
            Color bevelBot = new Color(0.74f, 0.74f, 0.78f, 1f);
            Color faceMid = new Color(0.93f, 0.93f, 0.96f, 1f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x - w * 0.5f, y - h * 0.5f);
                    Color col = Color.clear;

                    float sdShadow = SdRoundedBox(p, new Vector2(0f, -9f), new Vector2(114f, 46f), 32f);
                    float shadowMask = 1f - Smoothstep(-2f, 8f, sdShadow);
                    if (shadowMask > 0.001f)
                        col = BlendOver(col, new Color(shadowCol.r, shadowCol.g, shadowCol.b, shadowCol.a * shadowMask));

                    float sdOuter = SdRoundedBox(p, new Vector2(0f, 2f), new Vector2(114f, 48f), 32f);
                    col = DrawOutlinedShape(col, sdOuter, 5.5f, bevelBot, OutlineColor, 1.4f);

                    float sdFace = SdRoundedBox(p, new Vector2(0f, 7f), new Vector2(109f, 41f), 27f);
                    float ny = Mathf.Clamp01((p.y + 34f) / 82f);
                    Color fCol = Color.Lerp(faceMid, Color.white, Smoothstep(0.2f, 0.9f, ny));

                    float sdGloss = SdRoundedBox(p, new Vector2(0f, 30f), new Vector2(92f, 11f), 10f);
                    float gMask = (1f - Smoothstep(-1.5f, 2f, sdGloss)) * (1f - Smoothstep(-1.5f, 1.5f, sdFace + 2f));
                    fCol = Color.Lerp(fCol, Color.white, gMask * 0.45f);

                    col = DrawFill(col, sdFace, fCol, 1.4f);
                    pixels[y * w + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            SaveTexture(tex, "UI_HudPill.png");
        }

        private static void GenerateUITitleRibbon()
        {
            const int w = 512, h = 220;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color[w * h];

            Color shadowCol = new Color(0.12f, 0.06f, 0.04f, 0.45f);
            Color goldDark = new Color(0.88f, 0.56f, 0.10f, 1f);
            Color goldBright = new Color(1.00f, 0.84f, 0.24f, 1f);
            Color creamTop = new Color(1.00f, 0.99f, 0.90f, 1f);
            Color creamBot = new Color(1.00f, 0.93f, 0.74f, 1f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x - w * 0.5f, y - h * 0.5f);
                    Color col = Color.clear;

                    // Drop shadow
                    float sdShadow = SdRoundedBox(p, new Vector2(0f, -14f), new Vector2(236f, 88f), 42f);
                    float shadowMask = 1f - Smoothstep(-2f, 12f, sdShadow);
                    if (shadowMask > 0.001f)
                        col = BlendOver(col, new Color(shadowCol.r, shadowCol.g, shadowCol.b, shadowCol.a * shadowMask));

                    // Outer golden 3D plaque with thick espresso outline
                    float sdOuter = SdRoundedBox(p, new Vector2(0f, 4f), new Vector2(236f, 92f), 42f);
                    float nyOuter = Mathf.Clamp01((p.y + 88f) / 184f);
                    Color goldCol = Color.Lerp(goldDark, goldBright, Smoothstep(0.10f, 0.82f, nyOuter));
                    col = DrawOutlinedShape(col, sdOuter, 8f, goldCol, OutlineColor, 1.6f);

                    // Inner warm cream recessed banner
                    float sdInner = SdRoundedBox(p, new Vector2(0f, 9f), new Vector2(218f, 75f), 32f);
                    float nyInner = Mathf.Clamp01((p.y + 66f) / 150f);
                    Color creamCol = Color.Lerp(creamBot, creamTop, Smoothstep(0.12f, 0.85f, nyInner));

                    // Glossy arc across top of cream panel
                    float sdShine = SdRoundedBox(p, new Vector2(0f, 62f), new Vector2(188f, 16f), 14f);
                    float shineMask = (1f - Smoothstep(-2f, 3f, sdShine)) * (1f - Smoothstep(-1.5f, 1.5f, sdInner + 2f));
                    creamCol = Color.Lerp(creamCol, Color.white, shineMask * 0.65f);

                    col = DrawOutlinedShape(col, sdInner, 4.5f, creamCol, new Color(0.68f, 0.38f, 0.06f, 1f), 1.4f);

                    pixels[y * w + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            SaveTexture(tex, "UI_TitleRibbon.png");
        }

        // ------------------------------------------------------------------
        // 12. HeartPickup (256x256) — Glossy ruby-red heart with thick outline,
        // white specular shine, and subtle golden rim + soft warm aura
        // ------------------------------------------------------------------
        private static void GenerateHeartPickup()
        {
            const int s = 256;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var pixels = new Color[s * s];

            Color rubyHighlight = new Color(1.00f, 0.32f, 0.44f, 1f);
            Color rubyMid = new Color(0.90f, 0.08f, 0.24f, 1f);
            Color rubyDeep = new Color(0.56f, 0.02f, 0.14f, 1f);
            Color goldRimBright = new Color(1.00f, 0.90f, 0.34f, 1f);
            Color goldRimDeep = new Color(0.94f, 0.64f, 0.08f, 1f);
            Color heartOutline = new Color(0.18f, 0.06f, 0.08f, 1f);

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x - s * 0.5f, y - s * 0.5f + 22f);
                    Color col = Color.clear;

                    float sd = SdHeart(p, 134f);

                    // Soft warm pink-gold pickup aura behind heart
                    float auraMask = 1f - Smoothstep(-6f, 38f, sd);
                    col = BlendOver(col, new Color(1.00f, 0.52f, 0.68f, auraMask * 0.34f));

                    // Outer dark cartoon outline + golden rim band
                    float sdGoldOuter = sd - 5.5f;
                    float nyGold = Mathf.Clamp01((p.y + 72f) / 148f);
                    Color goldCol = Color.Lerp(goldRimDeep, goldRimBright, Smoothstep(0.10f, 0.88f, nyGold));
                    col = DrawOutlinedShape(col, sdGoldOuter, 8.5f, goldCol, heartOutline, 1.6f);

                    // Main ruby-red glossy heart body inside the golden rim
                    float lightFactor = Mathf.Clamp01(1f - (p - new Vector2(-36f, 34f)).magnitude / 156f);
                    Color hCol = Color.Lerp(rubyDeep, rubyMid, Smoothstep(0.10f, 0.55f, lightFactor));
                    hCol = Color.Lerp(hCol, rubyHighlight, Smoothstep(0.42f, 0.96f, lightFactor));

                    // Subtle inner bottom rim bounce light
                    float innerEdge = 1f - Smoothstep(-14f, -2f, sd);
                    if (p.y < -15f)
                        hCol = Color.Lerp(hCol, new Color(1f, 0.42f, 0.55f, 1f), innerEdge * 0.28f);

                    // Crisp white glossy specular arc on left lobe + lower sparkle dot
                    Vector2 hp = Rotate(p - new Vector2(-42f, 30f), -0.52f);
                    float specMain = SdEllipse(hp, Vector2.zero, 12f, 26f);
                    float specDot = SdCircle(p, new Vector2(-52f, -6f), 7.5f);
                    float specRight = SdCircle(p, new Vector2(36f, 36f), 8.5f);
                    hCol = DrawFill(hCol, specMain, new Color(1f, 0.98f, 0.99f, 0.88f), 2.2f);
                    hCol = DrawFill(hCol, specDot, new Color(1f, 0.96f, 0.98f, 0.72f), 2.0f);
                    hCol = DrawFill(hCol, specRight, new Color(1f, 0.92f, 0.95f, 0.45f), 2.4f);

                    col = DrawFill(col, sd + 2.5f, hCol, 1.6f);

                    pixels[y * s + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            SaveTexture(tex, "HeartPickup.png");
        }

        // ------------------------------------------------------------------
        // 13. UI_ScorePlaque (384x192) — Glossy golden-amber arcade plaque
        // with thick dark border, warm gold bevel, and specular shine
        // ------------------------------------------------------------------
        private static void GenerateUIScorePlaque()
        {
            const int w = 384, h = 192;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color[w * h];

            Color shadowCol = new Color(0.10f, 0.05f, 0.02f, 0.46f);
            Color borderOutline = new Color(0.16f, 0.08f, 0.04f, 1f);
            Color goldBevelBot = new Color(0.76f, 0.42f, 0.04f, 1f);
            Color goldBevelTop = new Color(1.00f, 0.88f, 0.28f, 1f);
            Color amberBot = new Color(0.84f, 0.46f, 0.05f, 1f);
            Color amberMid = new Color(0.98f, 0.68f, 0.10f, 1f);
            Color amberTop = new Color(1.00f, 0.88f, 0.26f, 1f);
            Color innerTrim = new Color(0.48f, 0.22f, 0.03f, 1f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x - w * 0.5f, y - h * 0.5f);
                    Color col = Color.clear;

                    // Drop shadow
                    float sdShadow = SdRoundedBox(p, new Vector2(0f, -12f), new Vector2(172f, 74f), 34f);
                    float shadowMask = 1f - Smoothstep(-2f, 10f, sdShadow);
                    if (shadowMask > 0.001f)
                        col = BlendOver(col, new Color(shadowCol.r, shadowCol.g, shadowCol.b, shadowCol.a * shadowMask));

                    // Thick outer dark border + chunky golden rim bevel
                    float sdOuter = SdRoundedBox(p, new Vector2(0f, 4f), new Vector2(172f, 76f), 34f);
                    float nyOuter = Mathf.Clamp01((p.y + 72f) / 152f);
                    Color rimCol = Color.Lerp(goldBevelBot, goldBevelTop, Smoothstep(0.08f, 0.88f, nyOuter));
                    col = DrawOutlinedShape(col, sdOuter, 8.5f, rimCol, borderOutline, 1.5f);

                    // Glossy amber inner plaque face
                    float sdFace = SdRoundedBox(p, new Vector2(0f, 9f), new Vector2(159f, 62f), 26f);
                    float nyFace = Mathf.Clamp01((p.y + 53f) / 124f);
                    Color faceCol = nyFace < 0.55f
                        ? Color.Lerp(amberBot, amberMid, nyFace / 0.55f)
                        : Color.Lerp(amberMid, amberTop, (nyFace - 0.55f) / 0.45f);

                    // Crisp glossy upper highlight sweep
                    float sdGloss = SdRoundedBox(p, new Vector2(0f, 47f), new Vector2(142f, 17f), 14f);
                    float glossMask = (1f - Smoothstep(-1.5f, 2.5f, sdGloss)) * (1f - Smoothstep(-1.5f, 1.5f, sdFace + 2f));
                    faceCol = Color.Lerp(faceCol, new Color(1f, 0.99f, 0.86f, 1f), glossMask * 0.62f);

                    col = DrawOutlinedShape(col, sdFace, 4.0f, faceCol, innerTrim, 1.4f);

                    // Bottom bright gold edge reflection
                    float rimLine = 1f - Smoothstep(0f, 2.2f, Mathf.Abs(sdFace + 2.5f));
                    if (p.y > 18f)
                        col = BlendOver(col, new Color(1f, 1f, 0.90f, rimLine * 0.55f));

                    pixels[y * w + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            SaveTexture(tex, "UI_ScorePlaque.png");
        }

        // ------------------------------------------------------------------
        // 14. UI_Starburst (256x256) — Radial 12-ray starburst glow for Score HUD
        // ------------------------------------------------------------------
        private static void GenerateUIStarburst()
        {
            const int s = 256;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var pixels = new Color[s * s];

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x - s * 0.5f, y - s * 0.5f);
                    float r = p.magnitude / (s * 0.5f);
                    float angle = Mathf.Atan2(p.y, p.x);

                    float rays = Mathf.Pow(Mathf.Cos(angle * 12f) * 0.5f + 0.5f, 2.2f);
                    float radialFade = Mathf.Pow(Mathf.Clamp01(1f - r), 1.45f);
                    float coreGlow = Mathf.Pow(Mathf.Clamp01(1f - r * 1.45f), 2.0f);

                    float alpha = Mathf.Clamp01(coreGlow * 0.85f + rays * radialFade * 0.92f);
                    Color c = Color.Lerp(new Color(1.00f, 0.86f, 0.18f, 1f), Color.white, Mathf.Clamp01(coreGlow * 0.9f + rays * 0.25f));
                    c.a = alpha;
                    pixels[y * s + x] = c;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            SaveTexture(tex, "UI_Starburst.png");
        }

        // ------------------------------------------------------------------
        // 15. UI_CoinIcon (128x128) — Glossy golden star-coin UI particle
        // ------------------------------------------------------------------
        private static void GenerateUICoinIcon()
        {
            const int s = 128;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var pixels = new Color[s * s];

            Color coinDark = new Color(0.86f, 0.52f, 0.04f, 1f);
            Color coinBright = new Color(1.00f, 0.88f, 0.20f, 1f);
            Color coinRim = new Color(1.00f, 0.96f, 0.62f, 1f);

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x - s * 0.5f, y - s * 0.5f);
                    Color col = Color.clear;

                    float outer = SdCircle(p, Vector2.zero, 46f);
                    float light = Mathf.Clamp01(1f - (p - new Vector2(-14f, 16f)).magnitude / 82f);
                    Color cCol = Color.Lerp(coinDark, coinBright, Smoothstep(0.1f, 0.85f, light));
                    col = DrawOutlinedShape(col, outer, 6f, cCol, OutlineColor, 1.5f);

                    // Inner embossed rim
                    float inner = SdCircle(p, Vector2.zero, 34f);
                    Color innerCol = Color.Lerp(coinBright, coinDark, Smoothstep(0.15f, 0.9f, 1f - light));
                    col = DrawOutlinedShape(col, inner, 3f, innerCol, coinRim, 1.4f);

                    // Center bright 4-point star emblem
                    float r = p.magnitude;
                    float a = Mathf.Atan2(p.y, p.x);
                    float starR = Mathf.Lerp(9f, 24f, Mathf.Pow(Mathf.Abs(Mathf.Cos(a * 2f)), 3f));
                    col = DrawFill(col, r - starR, new Color(1f, 0.99f, 0.84f, 0.95f), 1.6f);

                    pixels[y * s + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            SaveTexture(tex, "UI_CoinIcon.png");
        }

        // ------------------------------------------------------------------
        // 16. UI_SoundOn & UI_SoundOff (128x128) — Crisp chunky speaker icons
        // ------------------------------------------------------------------
        private static void GenerateUISoundIcons()
        {
            GenerateSoundIconTexture("UI_SoundOn.png", false);
            GenerateSoundIconTexture("UI_SoundOff.png", true);
        }

        private static void GenerateSoundIconTexture(string fileName, bool muted)
        {
            const int s = 128;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var pixels = new Color[s * s];

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x - s * 0.5f, y - s * 0.5f);
                    Color col = Color.clear;

                    // Speaker body box + cone trapezoid
                    float box = SdRoundedBox(p, new Vector2(-32f, 0f), new Vector2(14f, 18f), 5f);
                    Vector2 coneP = new Vector2(p.y, -(p.x + 8f));
                    float cone = SdTrapezoid(coneP, 16f, 36f, 18f) - 2f;
                    float speaker = SmoothMin(box, cone, 3f);

                    col = DrawOutlinedShape(col, speaker, 4.5f, Color.white, OutlineColor, 1.4f);

                    if (!muted)
                    {
                        // Two curved sound wave arcs to the right of speaker
                        if (p.x > 6f)
                        {
                            float angle = Mathf.Abs(Mathf.Atan2(p.y, p.x - 4f));
                            if (angle < 0.82f)
                            {
                                float dist = (p - new Vector2(4f, 0f)).magnitude;
                                float arc1 = Mathf.Abs(dist - 22f) - 4.2f;
                                float arc2 = Mathf.Abs(dist - 38f) - 4.2f;
                                float arcs = Mathf.Min(arc1, arc2);
                                col = DrawOutlinedShape(col, arcs, 3.5f, Color.white, OutlineColor, 1.3f);
                            }
                        }
                    }
                    else
                    {
                        // Chunky bold X slash in red-coral next to speaker
                        float x1 = SdCapsule(p, new Vector2(16f, -20f), new Vector2(46f, 20f), 5.5f);
                        float x2 = SdCapsule(p, new Vector2(16f, 20f), new Vector2(46f, -20f), 5.5f);
                        float cross = Mathf.Min(x1, x2);
                        col = DrawOutlinedShape(col, cross, 4.0f, new Color(1.00f, 0.30f, 0.28f, 1f), OutlineColor, 1.4f);
                    }

                    pixels[y * s + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            SaveTexture(tex, fileName);
        }

        // ------------------------------------------------------------------
        // 17. Event Basket: Basket_Magnet (256x140)
        // Sleek neon-cyan & royal-purple sci-fi magnetized basket with glowing horseshoe coils on rim
        // ------------------------------------------------------------------
        private static void GenerateBasketMagnet()
        {
            const int w = 256, h = 140;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color[w * h];

            Color deepViolet = new Color(0.22f, 0.08f, 0.46f, 1f);
            Color midPurple = new Color(0.42f, 0.16f, 0.78f, 1f);
            Color brightPurple = new Color(0.62f, 0.30f, 0.96f, 1f);
            Color neonCyan = new Color(0.14f, 0.94f, 1.00f, 1f);
            Color electricBlue = new Color(0.12f, 0.54f, 0.98f, 1f);
            Color coilRed = new Color(1.00f, 0.24f, 0.42f, 1f);
            Color darkOutline = new Color(0.08f, 0.04f, 0.18f, 1f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x - w * 0.5f, y - h * 0.5f);
                    Color col = Color.clear;

                    // Subtle electric cyan outer energy aura around rim
                    float auraDist = SdRoundedBox(p, new Vector2(0f, 38f), new Vector2(118f, 15f), 14f);
                    float aura = 1f - Smoothstep(0f, 16f, auraDist);
                    col = BlendOver(col, new Color(0.14f, 0.95f, 1f, aura * 0.28f));

                    // Main trapezoid sci-fi hull (exact proportions of Basket.png)
                    Vector2 bodyP = new Vector2(p.x, p.y + 8f);
                    float sdBody = SdTrapezoid(bodyP, 78f, 108f, 46f) - 8f;

                    float nx = Mathf.Clamp(p.x / 110f, -1f, 1f);
                    float ny = Mathf.Clamp((p.y + 54f) / 100f, 0f, 1f);
                    Color hull = Color.Lerp(deepViolet, midPurple, ny * 0.85f + 0.15f);
                    hull = Color.Lerp(hull, brightPurple, Mathf.Max(0f, 1f - Mathf.Abs(nx + 0.22f) * 1.45f) * 0.45f);

                    // Sci-fi hexagonal / ribbed tech channels
                    float ribX = Mathf.Abs(Mathf.Repeat(p.x + 128f, 26f) - 13f);
                    float ribLine = 1f - Smoothstep(0f, 2.2f, ribX);
                    hull = Color.Lerp(hull, deepViolet * 0.72f, ribLine * 0.42f);

                    // Horizontal glowing neon-cyan energy conduit across center of hull
                    float conduit = SdRoundedBox(p, new Vector2(0f, -6f), new Vector2(92f, 7f), 6f);
                    float conduitGlow = 1f - Smoothstep(-2f, 14f, conduit);
                    hull = Color.Lerp(hull, neonCyan, conduitGlow * 0.35f);
                    hull = DrawFill(hull, conduit, Color.Lerp(electricBlue, neonCyan, 0.75f), 1.5f);
                    float conduitCore = SdCapsule(p, new Vector2(-78f, -6f), new Vector2(78f, -6f), 2.2f);
                    hull = DrawFill(hull, conduitCore, new Color(0.86f, 1f, 1f, 0.92f), 1.5f);

                    // Center horseshoe magnet emblem on front hull
                    Vector2 mp = p - new Vector2(0f, -14f);
                    float archDist = Mathf.Abs((mp - new Vector2(0f, 6f)).magnitude - 18f) - 4.8f;
                    float arch = Mathf.Max(archDist, -(mp.y - 6f));
                    float legL = SdCapsule(mp, new Vector2(-18f, 6f), new Vector2(-18f, -14f), 4.8f);
                    float legR = SdCapsule(mp, new Vector2(18f, 6f), new Vector2(18f, -14f), 4.8f);
                    float uMag = Mathf.Min(arch, Mathf.Min(legL, legR));
                    Color uCol = mp.y < -6f ? new Color(0.92f, 0.98f, 1f, 1f) : (mp.x < 0f ? coilRed : neonCyan);
                    hull = DrawOutlinedShape(hull, uMag, 2.8f, uCol, darkOutline, 1.2f);

                    col = DrawOutlinedShape(col, sdBody, 5.5f, hull, darkOutline);

                    // Top magnetic rail rim
                    float sdRim = SdRoundedBox(p, new Vector2(0f, 38f), new Vector2(116f, 13f), 12f);
                    float rimGrad = Mathf.Clamp01((p.y - 26f) / 24f);
                    Color rimCol = Color.Lerp(electricBlue, neonCyan, rimGrad);
                    float rimSpec = 1f - Smoothstep(0f, 3.2f, SdCapsule(p, new Vector2(-72f, 44f), new Vector2(72f, 44f), 2.4f));
                    rimCol = Color.Lerp(rimCol, Color.white, rimSpec * 0.72f);
                    col = DrawOutlinedShape(col, sdRim, 5.5f, rimCol, darkOutline);

                    // Left & Right glowing horseshoe magnet coils mounted on rim ends
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vector2 cp = new Vector2((p.x - side * 96f) * side, p.y - 44f);
                        float coilOuter = SdRoundedBox(cp, Vector2.zero, new Vector2(15f, 16f), 7f);
                        Color coilCol = side < 0 ? coilRed : neonCyan;
                        Color coilFill = Color.Lerp(coilCol, Color.white, Mathf.Clamp01((cp.y + 12f) / 28f) * 0.35f);
                        // Metallic silver pole tip facing inward
                        if (cp.x < -5f) coilFill = new Color(0.90f, 0.96f, 1f, 1f);
                        col = DrawOutlinedShape(col, coilOuter, 4.0f, coilFill, darkOutline, 1.3f);

                        // Glowing energy band on coil
                        float band = SdCapsule(cp, new Vector2(4f, -9f), new Vector2(4f, 9f), 2.6f);
                        col = DrawFill(col, band, new Color(0.85f, 1f, 1f, 0.95f), 1.4f);
                    }

                    pixels[y * w + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            SaveTexture(tex, "Events/Basket_Magnet.png");
        }

        // ------------------------------------------------------------------
        // 18. Event Basket: Basket_Frenzy (256x140)
        // Fiery golden-orange & crimson turbo basket with lightning/flame accents
        // ------------------------------------------------------------------
        private static void GenerateBasketFrenzy()
        {
            const int w = 256, h = 140;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color[w * h];

            Color crimsonDeep = new Color(0.68f, 0.06f, 0.12f, 1f);
            Color crimsonBright = new Color(0.96f, 0.18f, 0.14f, 1f);
            Color flameOrange = new Color(1.00f, 0.52f, 0.06f, 1f);
            Color turboGold = new Color(1.00f, 0.88f, 0.18f, 1f);
            Color creamGlow = new Color(1.00f, 0.98f, 0.78f, 1f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x - w * 0.5f, y - h * 0.5f);
                    Color col = Color.clear;

                    // Main trapezoid turbo body
                    Vector2 bodyP = new Vector2(p.x, p.y + 8f);
                    float sdBody = SdTrapezoid(bodyP, 78f, 108f, 46f) - 8f;

                    float ny = Mathf.Clamp((p.y + 54f) / 100f, 0f, 1f);
                    Color hull = Color.Lerp(crimsonDeep, crimsonBright, Smoothstep(0.05f, 0.7f, ny));
                    hull = Color.Lerp(hull, flameOrange, Smoothstep(0.55f, 1.0f, ny) * 0.65f);

                    // Blazing flame wave rising along bottom half of basket
                    float flameWave = -24f + Mathf.Sin(p.x * 0.11f) * 12f + Mathf.Cos(p.x * 0.23f) * 6f;
                    float flameMask = 1f - Smoothstep(flameWave - 4f, flameWave + 4f, p.y);
                    Color flameCol = Color.Lerp(turboGold, flameOrange, Mathf.Clamp01((p.y + 52f) / 36f));
                    hull = Color.Lerp(hull, flameCol, flameMask * 0.85f);

                    // Racing diagonal turbo chevrons on sides
                    float chevron = Mathf.Repeat(Mathf.Abs(p.x) * 0.8f - p.y * 0.9f + 200f, 34f);
                    if (Mathf.Abs(p.x) > 36f && chevron < 10f)
                        hull = Color.Lerp(hull, turboGold, 0.55f);

                    // Bold lightning bolt crest in center
                    float boltA = SdCapsule(p, new Vector2(8f, 16f), new Vector2(-12f, -4f), 6.5f);
                    float boltB = SdCapsule(p, new Vector2(-12f, -4f), new Vector2(10f, -6f), 5.5f);
                    float boltC = SdCapsule(p, new Vector2(10f, -6f), new Vector2(-8f, -34f), 6.0f);
                    float bolt = SmoothMin(SmoothMin(boltA, boltB, 2.5f), boltC, 2.5f);
                    Color boltCol = Color.Lerp(turboGold, creamGlow, Mathf.Clamp01((p.y + 30f) / 48f));
                    hull = DrawOutlinedShape(hull, bolt, 3.5f, boltCol, OutlineColor, 1.3f);

                    col = DrawOutlinedShape(col, sdBody, 5.5f, hull, OutlineColor);

                    // Turbo golden-fire rim
                    float sdRim = SdRoundedBox(p, new Vector2(0f, 38f), new Vector2(116f, 13f), 12f);
                    float rimGrad = Mathf.Clamp01((p.y - 26f) / 24f);
                    Color rimCol = Color.Lerp(flameOrange, turboGold, rimGrad);
                    // Racing hazard stripes on rim ends
                    if (Mathf.Abs(p.x) > 76f)
                    {
                        float stripe = Mathf.Repeat(p.x * 0.7f + p.y * 0.7f + 200f, 16f);
                        if (stripe < 7f) rimCol = crimsonBright;
                    }
                    float rimSpec = 1f - Smoothstep(0f, 3.2f, SdCapsule(p, new Vector2(-80f, 44f), new Vector2(80f, 44f), 2.5f));
                    rimCol = Color.Lerp(rimCol, creamGlow, rimSpec * 0.72f);

                    col = DrawOutlinedShape(col, sdRim, 5.5f, rimCol, OutlineColor);

                    pixels[y * w + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            SaveTexture(tex, "Events/Basket_Frenzy.png");
        }

        // ------------------------------------------------------------------
        // 19. Event Basket: Basket_Mini (256x140)
        // Vibrant emerald & lime shrink-ray / tech-crate basket with playful dotted rim
        // ------------------------------------------------------------------
        private static void GenerateBasketMini()
        {
            const int w = 256, h = 140;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color[w * h];

            Color emeraldDeep = new Color(0.06f, 0.46f, 0.30f, 1f);
            Color emeraldMid = new Color(0.12f, 0.72f, 0.44f, 1f);
            Color limeBright = new Color(0.56f, 0.96f, 0.24f, 1f);
            Color mintGlow = new Color(0.76f, 1.00f, 0.78f, 1f);
            Color crateOutline = new Color(0.06f, 0.20f, 0.14f, 1f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x - w * 0.5f, y - h * 0.5f);
                    Color col = Color.clear;

                    // Main trapezoid shrink-crate hull
                    Vector2 bodyP = new Vector2(p.x, p.y + 8f);
                    float sdBody = SdTrapezoid(bodyP, 78f, 108f, 46f) - 8f;

                    float ny = Mathf.Clamp((p.y + 54f) / 100f, 0f, 1f);
                    Color hull = Color.Lerp(emeraldDeep, emeraldMid, ny * 0.85f + 0.15f);
                    hull = Color.Lerp(hull, limeBright, Smoothstep(0.60f, 1.0f, ny) * 0.40f);

                    // Tech-crate recessed grid pattern
                    float gx = Mathf.Abs(Mathf.Repeat(p.x + 128f, 24f) - 12f);
                    float gy = Mathf.Abs(Mathf.Repeat(p.y + 64f, 24f) - 12f);
                    float gridLine = Mathf.Max(1f - Smoothstep(0f, 1.8f, gx), 1f - Smoothstep(0f, 1.8f, gy));
                    hull = Color.Lerp(hull, emeraldDeep * 0.8f, gridLine * 0.32f);

                    // Playful shrink-arrows pointing inward toward center orb
                    float orb = SdCircle(p, new Vector2(0f, -10f), 14f);
                    hull = DrawOutlinedShape(hull, orb, 3.0f, limeBright, crateOutline, 1.3f);
                    float innerDot = SdCircle(p, new Vector2(-3f, -6f), 4.5f);
                    hull = DrawFill(hull, innerDot, mintGlow, 1.4f);

                    // Left & Right inward chevrons (> <)
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float sx = side * 44f;
                        float tipX = side * 26f;
                        float c1 = SdCapsule(p, new Vector2(sx, 2f), new Vector2(tipX, -10f), 4.2f);
                        float c2 = SdCapsule(p, new Vector2(sx, -22f), new Vector2(tipX, -10f), 4.2f);
                        float chev = Mathf.Min(c1, c2);
                        hull = DrawOutlinedShape(hull, chev, 2.8f, mintGlow, crateOutline, 1.2f);
                    }

                    col = DrawOutlinedShape(col, sdBody, 5.5f, hull, crateOutline);

                    // Playful dotted lime-emerald rim
                    float sdRim = SdRoundedBox(p, new Vector2(0f, 38f), new Vector2(116f, 13f), 12f);
                    float rimGrad = Mathf.Clamp01((p.y - 26f) / 24f);
                    Color rimCol = Color.Lerp(emeraldMid, limeBright, rimGrad);

                    // Row of crisp glowing polka-dots along the rim
                    for (int i = -4; i <= 4; i++)
                    {
                        float dotX = i * 24f;
                        float dot = SdCircle(p, new Vector2(dotX, 38f), 6.0f);
                        rimCol = DrawOutlinedShape(rimCol, dot, 2.0f, mintGlow, emeraldDeep, 1.2f);
                    }

                    float rimSpec = 1f - Smoothstep(0f, 2.8f, SdCapsule(p, new Vector2(-88f, 46f), new Vector2(88f, 46f), 2.0f));
                    rimCol = Color.Lerp(rimCol, Color.white, rimSpec * 0.55f);

                    col = DrawOutlinedShape(col, sdRim, 5.5f, rimCol, crateOutline);

                    pixels[y * w + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            SaveTexture(tex, "Events/Basket_Mini.png");
        }

        // ------------------------------------------------------------------
        // 20. Event Background: Bg_Magnet (512x1024)
        // Deep cosmic violet-to-electric-cyan twilight sky
        // ------------------------------------------------------------------
        private static void GenerateBgMagnet()
        {
            const int w = 512, h = 1024;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color[w * h];

            Color deepSpace = new Color(0.10f, 0.05f, 0.28f, 1f);
            Color cosmicViolet = new Color(0.28f, 0.12f, 0.56f, 1f);
            Color electricCyan = new Color(0.10f, 0.72f, 0.94f, 1f);
            Color farHill = new Color(0.20f, 0.14f, 0.44f, 1f);
            Color midHill = new Color(0.14f, 0.10f, 0.34f, 1f);
            Color nearHill = new Color(0.08f, 0.16f, 0.32f, 1f);

            var rng = new System.Random(4201);
            var stars = new Vector3[65];
            for (int i = 0; i < stars.Length; i++)
            {
                stars[i] = new Vector3((float)rng.NextDouble(), 0.25f + (float)rng.NextDouble() * 0.73f, 0.004f + (float)rng.NextDouble() * 0.008f);
            }

            for (int y = 0; y < h; y++)
            {
                float v = (float)y / (h - 1);
                Color skyCol = v > 0.46f
                    ? Color.Lerp(cosmicViolet, deepSpace, (v - 0.46f) / 0.54f)
                    : Color.Lerp(electricCyan, cosmicViolet, v / 0.46f);

                for (int x = 0; x < w; x++)
                {
                    float u = (float)x / (w - 1);
                    Color col = skyCol;

                    // Subtle magnetic aurora wave bands
                    float auroraY = 0.62f + Mathf.Sin(u * Mathf.PI * 2.4f + 0.5f) * 0.06f;
                    float aurora = Mathf.Exp(-Mathf.Pow((v - auroraY) * 8.5f, 2f));
                    col = Color.Lerp(col, new Color(0.16f, 0.94f, 1.00f, 1f), aurora * 0.28f);

                    float aurora2Y = 0.76f + Mathf.Cos(u * Mathf.PI * 1.8f) * 0.05f;
                    float aurora2 = Mathf.Exp(-Mathf.Pow((v - aurora2Y) * 9.5f, 2f));
                    col = Color.Lerp(col, new Color(0.76f, 0.32f, 1.00f, 1f), aurora2 * 0.26f);

                    // Faint cosmic magnetic field rings centered upper-mid
                    Vector2 cDiff = new Vector2((u - 0.5f) * 0.55f, v - 0.58f);
                    float cDist = cDiff.magnitude;
                    float ring1 = 1f - Smoothstep(0f, 0.008f, Mathf.Abs(cDist - 0.18f));
                    float ring2 = 1f - Smoothstep(0f, 0.007f, Mathf.Abs(cDist - 0.30f));
                    col = Color.Lerp(col, new Color(0.35f, 0.96f, 1f, 1f), (ring1 + ring2 * 0.65f) * 0.16f);

                    // Twinkling stars
                    for (int i = 0; i < stars.Length; i++)
                    {
                        float d = new Vector2((u - stars[i].x) * 0.5f, v - stars[i].y).magnitude;
                        if (d < stars[i].z * 2.2f)
                        {
                            float sMask = 1f - Smoothstep(0f, stars[i].z, d);
                            col = Color.Lerp(col, new Color(0.85f, 0.98f, 1f, 1f), sMask * 0.85f);
                        }
                    }

                    // Rolling twilight hills at bottom
                    float hFar = 0.22f + Mathf.Sin(u * Mathf.PI * 1.6f + 0.4f) * 0.032f;
                    float hMid = 0.15f + Mathf.Sin(u * Mathf.PI * 2.1f + 2.2f) * 0.028f;
                    float hNear = 0.085f + Mathf.Sin(u * Mathf.PI * 1.4f + 4.3f) * 0.018f;

                    col = Color.Lerp(col, farHill, 1f - Smoothstep(hFar - 0.004f, hFar + 0.004f, v));
                    col = Color.Lerp(col, midHill, 1f - Smoothstep(hMid - 0.004f, hMid + 0.004f, v));
                    col = Color.Lerp(col, nearHill, 1f - Smoothstep(hNear - 0.004f, hNear + 0.004f, v));

                    pixels[y * w + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            SaveTexture(tex, "Events/Bg_Magnet.png");
        }

        // ------------------------------------------------------------------
        // 21. Event Background: Bg_Frenzy (512x1024)
        // High-energy sunset orange-to-magenta fiery sky
        // ------------------------------------------------------------------
        private static void GenerateBgFrenzy()
        {
            const int w = 512, h = 1024;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color[w * h];

            Color deepMagenta = new Color(0.56f, 0.06f, 0.40f, 1f);
            Color hotCoral = new Color(0.98f, 0.24f, 0.28f, 1f);
            Color sunsetOrange = new Color(1.00f, 0.64f, 0.14f, 1f);
            Color goldHorizon = new Color(1.00f, 0.90f, 0.36f, 1f);
            Color farHill = new Color(0.76f, 0.18f, 0.32f, 1f);
            Color midHill = new Color(0.56f, 0.10f, 0.26f, 1f);
            Color nearHill = new Color(0.38f, 0.06f, 0.20f, 1f);

            for (int y = 0; y < h; y++)
            {
                float v = (float)y / (h - 1);
                Color skyCol;
                if (v > 0.62f)
                    skyCol = Color.Lerp(hotCoral, deepMagenta, (v - 0.62f) / 0.38f);
                else if (v > 0.26f)
                    skyCol = Color.Lerp(sunsetOrange, hotCoral, (v - 0.26f) / 0.36f);
                else
                    skyCol = Color.Lerp(goldHorizon, sunsetOrange, v / 0.26f);

                for (int x = 0; x < w; x++)
                {
                    float u = (float)x / (w - 1);
                    Color col = skyCol;

                    // High-energy sunburst rays radiating from center-horizon
                    Vector2 sunCenter = new Vector2(0.50f, 0.32f);
                    Vector2 d = new Vector2((u - sunCenter.x) * 0.55f, v - sunCenter.y);
                    float dist = d.magnitude;
                    float angle = Mathf.Atan2(d.y, d.x);
                    float rays = Mathf.Pow(Mathf.Cos(angle * 10f) * 0.5f + 0.5f, 3.0f);
                    float rayFade = Mathf.Clamp01(1f - dist * 1.1f);
                    col = Color.Lerp(col, new Color(1f, 0.94f, 0.45f, 1f), rays * rayFade * 0.22f);

                    // Blazing solar core glow
                    float sunGlow = 1f - Smoothstep(0.04f, 0.26f, dist);
                    col = Color.Lerp(col, new Color(1f, 0.96f, 0.72f, 1f), sunGlow * 0.45f);

                    // Warm sunset hills
                    float hFar = 0.22f + Mathf.Sin(u * Mathf.PI * 1.6f + 0.4f) * 0.032f;
                    float hMid = 0.15f + Mathf.Sin(u * Mathf.PI * 2.1f + 2.2f) * 0.028f;
                    float hNear = 0.085f + Mathf.Sin(u * Mathf.PI * 1.4f + 4.3f) * 0.018f;

                    col = Color.Lerp(col, farHill, 1f - Smoothstep(hFar - 0.004f, hFar + 0.004f, v));
                    col = Color.Lerp(col, midHill, 1f - Smoothstep(hMid - 0.004f, hMid + 0.004f, v));
                    col = Color.Lerp(col, nearHill, 1f - Smoothstep(hNear - 0.004f, hNear + 0.004f, v));

                    pixels[y * w + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            SaveTexture(tex, "Events/Bg_Frenzy.png");
        }

        // ------------------------------------------------------------------
        // 22. Event Background: Bg_Mini (512x1024)
        // Bright mint-teal-to-sunny-lime pastel wonderland sky
        // ------------------------------------------------------------------
        private static void GenerateBgMini()
        {
            const int w = 512, h = 1024;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color[w * h];

            Color mintTealTop = new Color(0.10f, 0.78f, 0.74f, 1f);
            Color mintMid = new Color(0.46f, 0.94f, 0.78f, 1f);
            Color sunnyLime = new Color(0.88f, 0.99f, 0.62f, 1f);
            Color farHill = new Color(0.32f, 0.84f, 0.56f, 1f);
            Color midHill = new Color(0.20f, 0.74f, 0.44f, 1f);
            Color nearHill = new Color(0.12f, 0.62f, 0.36f, 1f);

            var rng = new System.Random(7788);
            var bubbles = new Vector3[28];
            for (int i = 0; i < bubbles.Length; i++)
            {
                bubbles[i] = new Vector3(
                    (float)rng.NextDouble(),
                    0.24f + (float)rng.NextDouble() * 0.72f,
                    0.025f + (float)rng.NextDouble() * 0.045f
                );
            }

            for (int y = 0; y < h; y++)
            {
                float v = (float)y / (h - 1);
                Color skyCol = v > 0.48f
                    ? Color.Lerp(mintMid, mintTealTop, (v - 0.48f) / 0.52f)
                    : Color.Lerp(sunnyLime, mintMid, v / 0.48f);

                for (int x = 0; x < w; x++)
                {
                    float u = (float)x / (w - 1);
                    Color col = skyCol;

                    // Playful pastel bokeh bubbles floating in wonderland sky
                    for (int i = 0; i < bubbles.Length; i++)
                    {
                        float d = new Vector2((u - bubbles[i].x) * 0.52f, v - bubbles[i].y).magnitude;
                        float r = bubbles[i].z;
                        if (d < r + 0.01f)
                        {
                            float fill = 1f - Smoothstep(r - 0.004f, r + 0.004f, d);
                            float rim = 1f - Smoothstep(0f, 0.005f, Mathf.Abs(d - r * 0.90f));
                            col = Color.Lerp(col, new Color(0.95f, 1f, 0.92f, 1f), fill * 0.14f + rim * 0.20f);
                        }
                    }

                    // Lush pastel emerald hills
                    float hFar = 0.22f + Mathf.Sin(u * Mathf.PI * 1.6f + 0.4f) * 0.032f;
                    float hMid = 0.15f + Mathf.Sin(u * Mathf.PI * 2.1f + 2.2f) * 0.028f;
                    float hNear = 0.085f + Mathf.Sin(u * Mathf.PI * 1.4f + 4.3f) * 0.018f;

                    col = Color.Lerp(col, farHill, 1f - Smoothstep(hFar - 0.004f, hFar + 0.004f, v));
                    col = Color.Lerp(col, midHill, 1f - Smoothstep(hMid - 0.004f, hMid + 0.004f, v));
                    col = Color.Lerp(col, nearHill, 1f - Smoothstep(hNear - 0.004f, hNear + 0.004f, v));

                    pixels[y * w + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            SaveTexture(tex, "Events/Bg_Mini.png");
        }

        // ------------------------------------------------------------------
        // 23. EventShockwaveRing (256x256) — Glowing white shockwave ring for juicy transitions
        // ------------------------------------------------------------------
        private static void GenerateEventShockwaveRing()
        {
            const int s = 256;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var pixels = new Color[s * s];

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x - s * 0.5f, y - s * 0.5f);
                    float r = p.magnitude / (s * 0.5f);
                    float core = Mathf.Exp(-Mathf.Pow((r - 0.76f) / 0.075f, 2f));
                    float bloom = Mathf.Exp(-Mathf.Pow((r - 0.76f) / 0.18f, 2f)) * 0.45f;
                    float alpha = Mathf.Clamp01(core + bloom) * (1f - Smoothstep(0.95f, 1.0f, r));
                    pixels[y * s + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            SaveTexture(tex, "Events/EventShockwaveRing.png");
        }

        // ------------------------------------------------------------------
        // 24. UI/CoinIcon (128x128) — Glossy golden coin with star/fruit emblem & thick outline
        // ------------------------------------------------------------------
        private static void GenerateMetaCoinIcon()
        {
            const int s = 128;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var pixels = new Color[s * s];

            Color goldDeep = new Color(0.84f, 0.46f, 0.03f, 1f);
            Color goldMid = new Color(1.00f, 0.78f, 0.12f, 1f);
            Color goldBright = new Color(1.00f, 0.94f, 0.38f, 1f);
            Color bevelRim = new Color(1.00f, 0.98f, 0.74f, 1f);

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x - s * 0.5f, y - s * 0.5f);
                    Color col = Color.clear;

                    // Outer chunky golden disc
                    float sdOuter = SdCircle(p, Vector2.zero, 49f);
                    float light = Mathf.Clamp01(1f - (p - new Vector2(-16f, 18f)).magnitude / 92f);
                    Color coinFill = Color.Lerp(goldDeep, goldMid, Smoothstep(0.08f, 0.55f, light));
                    coinFill = Color.Lerp(coinFill, goldBright, Smoothstep(0.45f, 0.95f, light));
                    col = DrawOutlinedShape(col, sdOuter, 6.5f, coinFill, OutlineColor, 1.5f);

                    // Inner recessed medallion
                    float sdInner = SdCircle(p, Vector2.zero, 37f);
                    Color innerFill = Color.Lerp(goldMid, goldDeep, Smoothstep(0.10f, 0.90f, 1f - light));
                    col = DrawOutlinedShape(col, sdInner, 3.2f, innerFill, bevelRim, 1.4f);

                    // Crisp 5-point star-fruit emblem in center
                    float r = p.magnitude;
                    float a = Mathf.Atan2(p.y, p.x) - Mathf.PI * 0.5f;
                    float starR = Mathf.Lerp(11f, 25f, Mathf.Cos(a * 5f) * 0.5f + 0.5f);
                    float sdStar = (r - starR) * 0.85f;
                    col = DrawOutlinedShape(col, sdStar, 2.6f, new Color(1f, 0.98f, 0.78f, 1f), new Color(0.62f, 0.30f, 0.02f, 1f), 1.3f);

                    // Glossy specular shine sweep top-left
                    Vector2 hp = Rotate(p - new Vector2(-18f, 20f), -0.65f);
                    float spec = SdEllipse(hp, Vector2.zero, 6.5f, 16f);
                    col = DrawFill(col, spec, new Color(1f, 1f, 1f, 0.65f), 1.8f);

                    pixels[y * s + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            SaveTexture(tex, "UI/CoinIcon.png");
        }

        // ------------------------------------------------------------------
        // 25. UI/AdPlayIcon (128x128) — Clean arcade video-play badge
        // ------------------------------------------------------------------
        private static void GenerateAdPlayIcon()
        {
            const int s = 128;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var pixels = new Color[s * s];

            Color badgeDark = new Color(0.10f, 0.56f, 0.92f, 1f);
            Color badgeBright = new Color(0.24f, 0.88f, 1.00f, 1f);
            Color filmTop = new Color(0.18f, 0.22f, 0.34f, 1f);

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x - s * 0.5f, y - s * 0.5f);
                    Color col = Color.clear;

                    // Chunky rounded video screen frame
                    float sdFrame = SdRoundedBox(p, Vector2.zero, new Vector2(52f, 40f), 14f);
                    float ny = Mathf.Clamp01((p.y + 40f) / 80f);
                    Color frameCol = Color.Lerp(badgeDark, badgeBright, Smoothstep(0.1f, 0.9f, ny));

                    // Top filmstrip header bar
                    if (p.y > 22f)
                    {
                        frameCol = filmTop;
                        // White clapper diagonal notches
                        float stripe = Mathf.Repeat(p.x + p.y * 0.8f + 120f, 24f);
                        if (stripe < 9f) frameCol = new Color(0.96f, 0.98f, 1f, 1f);
                    }

                    // Glossy highlight strip
                    float sdGloss = SdRoundedBox(p, new Vector2(0f, 12f), new Vector2(42f, 7f), 6f);
                    frameCol = DrawFill(frameCol, sdGloss, new Color(1f, 1f, 1f, 0.35f), 1.6f);

                    col = DrawOutlinedShape(col, sdFrame, 6.0f, frameCol, OutlineColor, 1.5f);

                    // Bold right-pointing Play Triangle centered in lower screen area
                    Vector2 tp = p - new Vector2(3f, -8f);
                    // Equilateral-ish play triangle using 3 half-plane intersections
                    float eLeft = -16f - tp.x;
                    float eTop = (tp.y - 19f) * 0.86f + (tp.x + 16f) * 0.51f;
                    float eBot = (-tp.y - 19f) * 0.86f + (tp.x + 16f) * 0.51f;
                    float sdTri = Mathf.Max(eLeft, Mathf.Max(eTop, eBot)) - 2.2f;
                    col = DrawOutlinedShape(col, sdTri, 4.2f, Color.white, OutlineColor, 1.3f);

                    pixels[y * s + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            SaveTexture(tex, "UI/AdPlayIcon.png");
        }

        // ------------------------------------------------------------------
        // 26. UI/RadialRing (256x256) — Crisp neutral white ring for radial countdown
        // ------------------------------------------------------------------
        private static void GenerateRadialRing()
        {
            const int s = 256;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var pixels = new Color[s * s];

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x - s * 0.5f, y - s * 0.5f);
                    float r = p.magnitude;
                    float sdRing = Mathf.Abs(r - 102f) - 14f;
                    pixels[y * s + x] = DrawFill(Color.clear, sdRing, Color.white, 2.0f);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            SaveTexture(tex, "UI/RadialRing.png");
        }

        // ------------------------------------------------------------------
        // 27. UI/LockIcon (128x128) — Crisp chunky arcade padlock icon
        // ------------------------------------------------------------------
        private static void GenerateLockIcon()
        {
            const int s = 128;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var pixels = new Color[s * s];

            Color shackleLight = new Color(0.92f, 0.95f, 1.00f, 1f);
            Color shackleMid = new Color(0.74f, 0.78f, 0.86f, 1f);
            Color bodyLight = new Color(1.00f, 0.96f, 0.80f, 1f);
            Color bodyMid = new Color(0.96f, 0.78f, 0.24f, 1f);
            Color bodyDark = new Color(0.76f, 0.52f, 0.10f, 1f);
            Color keyHole = new Color(0.18f, 0.14f, 0.18f, 1f);

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x - s * 0.5f, y - s * 0.5f);
                    Color col = Color.clear;

                    // Upper shackle arch (rounded U-ring)
                    Vector2 sp = p - new Vector2(0f, 18f);
                    float archRing = Mathf.Abs(SdCircle(sp, new Vector2(0f, 6f), 25f)) - 7.5f;
                    float legL = SdCapsule(sp, new Vector2(-25f, 6f), new Vector2(-25f, -14f), 7.5f);
                    float legR = SdCapsule(sp, new Vector2(25f, 6f), new Vector2(25f, -14f), 7.5f);
                    float sdShackle = sp.y >= 6f ? archRing : Mathf.Min(legL, legR);

                    Color sCol = Color.Lerp(shackleMid, shackleLight, Smoothstep(-14f, 34f, sp.y));
                    col = DrawOutlinedShape(col, sdShackle, 5.2f, sCol, OutlineColor, 1.4f);

                    // Chunky padlock body
                    float sdBody = SdRoundedBox(p, new Vector2(0f, -18f), new Vector2(36f, 28f), 11f);
                    float ny = Mathf.Clamp01((p.y + 46f) / 56f);
                    Color bCol = Color.Lerp(bodyDark, bodyMid, Smoothstep(0.05f, 0.65f, ny));
                    bCol = Color.Lerp(bCol, bodyLight, Smoothstep(0.65f, 1.0f, ny) * 0.55f);

                    // Top sheen strip
                    float sdSheen = SdRoundedBox(p, new Vector2(0f, -1f), new Vector2(26f, 4.5f), 4f);
                    bCol = DrawFill(bCol, sdSheen, new Color(1f, 1f, 0.96f, 0.45f), 1.4f);

                    col = DrawOutlinedShape(col, sdBody, 5.5f, bCol, OutlineColor, 1.4f);

                    // Keyhole circle + slot
                    float holeTop = SdCircle(p, new Vector2(0f, -13f), 7.2f);
                    float holeSlot = SdCapsule(p, new Vector2(0f, -15f), new Vector2(0f, -29f), 4.0f);
                    float sdKey = Mathf.Min(holeTop, holeSlot);
                    col = DrawFill(col, sdKey, keyHole, 1.3f);

                    pixels[y * s + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            SaveTexture(tex, "UI/LockIcon.png");
        }

        // ------------------------------------------------------------------
        // 28. BasketSpin/Basket_Spin_00..11 (256x140)
        // Seamless 12-frame 2.5D cylindrical weave animation matching Basket.png
        // ------------------------------------------------------------------
        private static void GenerateBasketSpinFrames()
        {
            const int w = 256, h = 140;

            Color woodLight = new Color(0.95f, 0.70f, 0.30f, 1f);
            Color woodMid = new Color(0.84f, 0.54f, 0.20f, 1f);
            Color woodDark = new Color(0.64f, 0.36f, 0.12f, 1f);
            Color rimLight = new Color(1.00f, 0.82f, 0.42f, 1f);
            Color rimMid = new Color(0.90f, 0.62f, 0.24f, 1f);

            const float colsHalf = 7.0f; // 7 slats visible across front curved hemisphere
            const float rimHalfBands = 8.0f;

            for (int frame = 0; frame < BasketSpinFrameCount; frame++)
            {
                float phase = frame / (float)BasketSpinFrameCount; // [0, 1)
                // Shifting by exactly 2 columns preserves both row stagger and (row + col) checkerboard parity
                float weaveShift = phase * 2.0f;

                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                var pixels = new Color[w * h];

                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        Vector2 p = new Vector2(x - w * 0.5f, y - h * 0.5f);
                        Color col = Color.clear;

                        // Identical trapezoid silhouette & cartoon outline as GenerateBasket()
                        Vector2 bodyP = new Vector2(p.x, p.y + 8f);
                        float sdBody = SdTrapezoid(bodyP, 78f, 108f, 46f) - 8f;

                        // Cylindrical projection across curved front wall
                        float tY = Mathf.Clamp01((bodyP.y + 54f) / 108f);
                        float halfWAtY = Mathf.Lerp(86f, 116f, tY);
                        float nxCyl = Mathf.Clamp(p.x / Mathf.Max(1f, halfWAtY), -0.999f, 0.999f);
                        float theta = Mathf.Asin(nxCyl); // -PI/2 .. +PI/2
                        float cosTheta = Mathf.Cos(theta);

                        // Fixed cartoon studio lighting (brighter upper-left, rounded shadow on sides)
                        float ny = Mathf.Clamp((p.y + 54f) / 100f, 0f, 1f);
                        float cylLight = Mathf.Lerp(0.68f, 1.0f, cosTheta);
                        Color baseWood = Color.Lerp(woodDark, woodMid, (ny * 0.78f + 0.22f) * cylLight);
                        baseWood = Color.Lerp(baseWood, woodLight, Mathf.Max(0f, 1f - Mathf.Abs(nxCyl + 0.25f) * 1.35f) * 0.45f * cosTheta);

                        // Subtle downward curve across center to accentuate 2.5D cylinder curvature
                        float yCurved = p.y + 60f + cosTheta * 5.2f;
                        float row = Mathf.Floor(yCurved / 16f);
                        float rowStagger = (Mathf.Repeat(row, 2f) >= 1f) ? 0.5f : 0f;

                        float uRaw = (theta / Mathf.PI + 0.5f) * colsHalf + weaveShift + rowStagger;
                        float colIdx = Mathf.Floor(uRaw);
                        float cellX = Mathf.Repeat(uRaw, 1f);
                        float cellY = Mathf.Repeat(yCurved, 16f) / 16f;

                        // Over-under woven slat bevel shading
                        float weaveShade = Mathf.Sin(cellX * Mathf.PI) * 0.14f + Mathf.Sin(cellY * Mathf.PI) * 0.12f - 0.12f;
                        int parity = (Mathf.FloorToInt(row) + Mathf.FloorToInt(colIdx)) & 1;
                        if (parity == 0) weaveShade += 0.06f;

                        Color wovenCol = new Color(
                            Mathf.Clamp01(baseWood.r + weaveShade),
                            Mathf.Clamp01(baseWood.g + weaveShade * 0.85f),
                            Mathf.Clamp01(baseWood.b + weaveShade * 0.5f),
                            1f
                        );

                        // Crisp horizontal & subtle vertical slat groove lines
                        float grooveH = 1f - Smoothstep(0f, 2.2f, Mathf.Abs(cellY - 0.05f) * 16f);
                        float grooveV = (1f - Smoothstep(0f, 0.10f, Mathf.Min(cellX, 1f - cellX))) * (0.45f + 0.55f * cosTheta);
                        wovenCol = Color.Lerp(wovenCol, woodDark * 0.80f, Mathf.Max(grooveH * 0.52f, grooveV * 0.38f));

                        // Bottom wood shadow
                        if (p.y < -36f)
                            wovenCol = Color.Lerp(wovenCol, woodDark * 0.85f, Smoothstep(-36f, -54f, p.y));

                        // Subtle cylindrical rim-edge AO
                        wovenCol = Color.Lerp(wovenCol, woodDark * 0.72f, (1f - cosTheta) * 0.42f);

                        col = DrawOutlinedShape(col, sdBody, 5.5f, wovenCol, OutlineColor);

                        // Rolled thick rim across top of basket with synchronized cylindrical diagonal braid
                        float sdRim = SdRoundedBox(p, new Vector2(0f, 38f), new Vector2(116f, 13f), 12f);
                        float rimGrad = Mathf.Clamp01((p.y - 26f) / 24f);
                        float nxRim = Mathf.Clamp(p.x / 116f, -0.999f, 0.999f);
                        float thetaRim = Mathf.Asin(nxRim);
                        float cosRim = Mathf.Cos(thetaRim);

                        Color rimCol = Color.Lerp(rimMid, rimLight, rimGrad);
                        rimCol = Color.Lerp(rimCol, woodDark * 0.88f, (1f - cosRim) * 0.28f);

                        float rimPhase = (thetaRim / Mathf.PI + 0.5f) * rimHalfBands + weaveShift + (p.y - 38f) * 0.042f;
                        float diag = Mathf.Sin(rimPhase * Mathf.PI * 2f) * 0.5f + 0.5f;
                        rimCol = Color.Lerp(rimCol, woodDark, diag * 0.22f);

                        // Fixed glossy specular highlight strip on rim (light source stays still while basket spins)
                        float rimSpec = 1f - Smoothstep(0f, 3.5f, SdCapsule(p, new Vector2(-88f, 44f), new Vector2(58f, 44f), 2.5f));
                        rimCol = Color.Lerp(rimCol, new Color(1f, 0.97f, 0.82f, 1f), rimSpec * 0.65f);

                        col = DrawOutlinedShape(col, sdRim, 5.5f, rimCol, OutlineColor);

                        pixels[y * w + x] = col;
                    }
                }

                tex.SetPixels(pixels);
                tex.Apply();
                SaveTexture(tex, $"BasketSpin/Basket_Spin_{frame:D2}.png");
            }
        }

        // ------------------------------------------------------------------
        // 29. UI/UI_PlayWatermelonBadge (512x512) — Juicy Fruit Ninja-style circular PLAY medal
        // ------------------------------------------------------------------
        private static void GeneratePlayWatermelonBadge()
        {
            const int s = 512;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var pixels = new Color[s * s];

            Color rindDark = new Color(0.10f, 0.52f, 0.18f, 1f);
            Color rindLight = new Color(0.28f, 0.82f, 0.30f, 1f);
            Color pithColor = new Color(0.95f, 0.98f, 0.86f, 1f);
            Color fleshBright = new Color(1.00f, 0.30f, 0.36f, 1f);
            Color fleshMid = new Color(0.92f, 0.15f, 0.24f, 1f);
            Color fleshDeep = new Color(0.68f, 0.08f, 0.16f, 1f);
            Color seedColor = new Color(0.16f, 0.08f, 0.06f, 1f);
            Color dropShadow = new Color(0.10f, 0.04f, 0.02f, 0.42f);

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x - s * 0.5f, y - s * 0.5f);
                    Color col = Color.clear;

                    // Soft grounded drop shadow offset bottom-right
                    float sdShadow = SdCircle(p, new Vector2(6f, -14f), 224f);
                    float shadowMask = 1f - Smoothstep(-14f, 14f, sdShadow);
                    if (shadowMask > 0.001f)
                    {
                        Color sc = dropShadow;
                        sc.a *= shadowMask;
                        col = BlendOver(col, sc);
                    }

                    float r = p.magnitude;
                    float angle = Mathf.Atan2(p.y, p.x);

                    // Outer dark-outlined green rind
                    float sdOuter = r - 220f;
                    float stripeWave = Mathf.Sin(angle * 10f + Mathf.Sin(r * 0.05f) * 0.4f) * 0.5f + 0.5f;
                    Color rindCol = Color.Lerp(rindDark, rindLight, Smoothstep(0.25f, 0.82f, stripeWave));
                    // Rim top-left light lift
                    float topLight = Mathf.Clamp01((-p.x * 0.45f + p.y * 0.85f) / 230f + 0.5f);
                    rindCol = Color.Lerp(rindCol, new Color(0.56f, 0.96f, 0.44f, 1f), Smoothstep(0.65f, 1f, topLight) * 0.42f);
                    col = DrawOutlinedShape(col, sdOuter, 12f, rindCol, OutlineColor, 2.0f);

                    // Creamy white pith ring
                    float sdPith = r - 194f;
                    Color pithCol = Color.Lerp(new Color(0.86f, 0.94f, 0.74f, 1f), pithColor, topLight);
                    col = DrawFill(col, sdPith, pithCol, 2.0f);

                    // Juicy crimson watermelon flesh center
                    float sdFlesh = r - 178f;
                    float radial = Mathf.Clamp01(r / 178f);
                    Vector2 lp = p - new Vector2(-46f, 52f);
                    float cheekGlow = Mathf.Clamp01(1f - lp.magnitude / 230f);
                    Color fleshCol = Color.Lerp(fleshMid, fleshDeep, Smoothstep(0.55f, 1.0f, radial) * 0.72f);
                    fleshCol = Color.Lerp(fleshCol, fleshBright, cheekGlow * 0.85f);

                    // Subtle sugary juicy grain sparkles
                    float grain = Mathf.Sin(p.x * 0.14f) * Mathf.Cos(p.y * 0.14f);
                    fleshCol = Color.Lerp(fleshCol, new Color(1f, 0.56f, 0.58f, 1f), Mathf.Clamp01(grain) * 0.08f);
                    col = DrawFill(col, sdFlesh, fleshCol, 2.0f);

                    // Teardrop dark seeds arranged in a neat ring around the center (leaving middle clear for PLAY text!)
                    const int seedCount = 10;
                    for (int i = 0; i < seedCount; i++)
                    {
                        float a = (i / (float)seedCount) * Mathf.PI * 2f + 0.18f;
                        // Slight natural gap near direct top/bottom
                        Vector2 seedCenter = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 136f;
                        Vector2 sp = Rotate(p - seedCenter, -a);
                        float sdSeed = SdEllipse(sp, Vector2.zero, 12.5f, 6.2f) - Mathf.Clamp01(-sp.x / 12f) * 2.2f;
                        col = DrawFill(col, sdSeed, seedColor, 1.3f);
                        float sdSeedSpec = SdEllipse(sp - new Vector2(-2f, 2f), Vector2.zero, 4.0f, 1.8f);
                        col = DrawFill(col, sdSeedSpec, new Color(1f, 1f, 1f, 0.40f), 1.0f);
                    }

                    // Glossy curved arcade top-left specular highlight
                    float specArc = Mathf.Abs(r - 156f) - 10f;
                    float arcAngle = Smoothstep(1.35f, 1.65f, angle) * (1f - Smoothstep(2.45f, 2.75f, angle));
                    float specMask = (1f - Smoothstep(-2f, 2f, specArc)) * arcAngle;
                    if (specMask > 0.001f)
                    {
                        col = BlendOver(col, new Color(1f, 0.96f, 0.94f, specMask * 0.52f));
                    }

                    // Inner crisp specular dot
                    float sdDot = SdCircle(p, new Vector2(-118f, 102f), 9.5f);
                    col = DrawFill(col, sdDot, new Color(1f, 1f, 1f, 0.55f), 1.8f);

                    pixels[y * s + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            SaveTexture(tex, "UI/UI_PlayWatermelonBadge.png");
        }

        // ------------------------------------------------------------------
        // 30. UI/UI_HarvestOrangeBadge (384x384) — Juicy orange slice medal for 30S HARVEST
        // ------------------------------------------------------------------
        private static void GenerateHarvestOrangeBadge()
        {
            const int s = 384;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var pixels = new Color[s * s];

            Color peelBright = new Color(1.00f, 0.64f, 0.08f, 1f);
            Color peelDark = new Color(0.86f, 0.36f, 0.04f, 1f);
            Color pithColor = new Color(1.00f, 0.95f, 0.80f, 1f);
            Color wedgeBright = new Color(1.00f, 0.72f, 0.14f, 1f);
            Color wedgeDeep = new Color(0.96f, 0.42f, 0.06f, 1f);
            Color leafLight = new Color(0.46f, 0.90f, 0.24f, 1f);
            Color leafDark = new Color(0.18f, 0.62f, 0.16f, 1f);
            Color dropShadow = new Color(0.10f, 0.04f, 0.02f, 0.38f);

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x - s * 0.5f, y - s * 0.5f);
                    Color col = Color.clear;

                    // Drop shadow
                    float sdShadow = SdCircle(p, new Vector2(5f, -10f), 156f);
                    float shadowMask = 1f - Smoothstep(-12f, 12f, sdShadow);
                    if (shadowMask > 0.001f)
                    {
                        Color sc = dropShadow;
                        sc.a *= shadowMask;
                        col = BlendOver(col, sc);
                    }

                    // Cute orchard leaf peeking out top-left
                    Vector2 lp = Rotate(p - new Vector2(-106f, 124f), 0.72f);
                    float sdLeaf = SdEllipse(lp, Vector2.zero, 44f, 21f);
                    Color lCol = lp.y > 0f ? leafLight : leafDark;
                    col = DrawOutlinedShape(col, sdLeaf, 8f, lCol, OutlineColor, 1.8f);

                    // Main orange peel outer circle
                    float r = p.magnitude;
                    float ny = Mathf.Clamp01((p.y + 152f) / 304f);
                    Color peelCol = Color.Lerp(peelDark, peelBright, ny * 0.85f + 0.15f);
                    col = DrawOutlinedShape(col, r - 152f, 10f, peelCol, OutlineColor, 1.8f);

                    // White citrus pith ring
                    col = DrawFill(col, r - 134f, pithColor, 1.8f);

                    // 8 Juicy citrus wedges separated by cream pith spokes
                    float angle = Mathf.Atan2(p.y, p.x);
                    const int wedges = 8;
                    float sector = (Mathf.PI * 2f) / wedges;
                    float localA = Mathf.Repeat(angle + Mathf.PI, sector) - sector * 0.5f;
                    float spokeDist = Mathf.Abs(Mathf.Sin(localA)) * r;

                    float sdWedge = Mathf.Max(r - 122f, 7.5f - spokeDist);
                    float radialT = Mathf.Clamp01(r / 122f);
                    Color wCol = Color.Lerp(wedgeBright, wedgeDeep, radialT * 0.65f);
                    // Slight warm glow near top-left
                    float glow = Mathf.Clamp01(1f - (p - new Vector2(-34f, 40f)).magnitude / 180f);
                    wCol = Color.Lerp(wCol, new Color(1f, 0.92f, 0.42f, 1f), glow * 0.45f);
                    col = DrawFill(col, sdWedge, wCol, 1.6f);

                    // Center pith hub
                    col = DrawFill(col, r - 15f, pithColor, 1.5f);

                    // Glossy highlight arc top-left
                    float specArc = Mathf.Abs(r - 110f) - 7f;
                    float arcAngle = Smoothstep(1.35f, 1.7f, angle) * (1f - Smoothstep(2.5f, 2.8f, angle));
                    float specMask = (1f - Smoothstep(-2f, 2f, specArc)) * arcAngle;
                    if (specMask > 0.001f)
                    {
                        col = BlendOver(col, new Color(1f, 1f, 0.94f, specMask * 0.48f));
                    }

                    pixels[y * s + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            SaveTexture(tex, "UI/UI_HarvestOrangeBadge.png");
        }

        // ------------------------------------------------------------------
        // 31. UI/UI_ShopWoodSign (512x256) — Hand-carved wooden market signboard with brass nails
        // ------------------------------------------------------------------
        private static void GenerateShopWoodSign()
        {
            const int w = 512, h = 256;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color[w * h];

            Color woodTop = new Color(0.84f, 0.56f, 0.26f, 1f);
            Color woodMid = new Color(0.68f, 0.40f, 0.16f, 1f);
            Color woodDark = new Color(0.42f, 0.22f, 0.08f, 1f);
            Color brassLight = new Color(1.00f, 0.90f, 0.42f, 1f);
            Color brassDark = new Color(0.76f, 0.48f, 0.10f, 1f);
            Color dropShadow = new Color(0.08f, 0.04f, 0.02f, 0.42f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x - w * 0.5f, y - h * 0.5f);
                    Color col = Color.clear;

                    // Hand-carved plank distortion (slight organic curve & chiseled sides)
                    float edgeWave = Mathf.Sin(p.x * 0.022f) * 3.5f + Mathf.Cos(p.y * 0.055f) * 2.5f;
                    float notchX = Mathf.Abs(p.y) < 16f ? (1f - Mathf.Abs(p.y) / 16f) * 14f : 0f;
                    Vector2 wp = new Vector2(p.x, p.y + edgeWave * 0.45f);
                    float sdPlank = SdRoundedBox(wp, Vector2.zero, new Vector2(226f - notchX * 0.4f, 94f), 26f);

                    // Soft drop shadow
                    float sdShadow = SdRoundedBox(wp, new Vector2(5f, -12f), new Vector2(226f, 94f), 26f);
                    float shMask = 1f - Smoothstep(-12f, 12f, sdShadow);
                    if (shMask > 0.001f)
                    {
                        Color sc = dropShadow;
                        sc.a *= shMask;
                        col = BlendOver(col, sc);
                    }

                    // Warm horizontal wood grain + plank split groove
                    float ny = Mathf.Clamp01((wp.y + 94f) / 188f);
                    Color baseWood = Color.Lerp(woodDark, woodMid, Smoothstep(0.05f, 0.48f, ny));
                    baseWood = Color.Lerp(baseWood, woodTop, Smoothstep(0.55f, 0.98f, ny));

                    float grain = Mathf.Sin(wp.y * 0.28f + Mathf.Sin(wp.x * 0.03f) * 1.8f) * 0.5f + 0.5f;
                    baseWood = Color.Lerp(baseWood, woodDark, grain * 0.14f);

                    // Top inner bevel highlight
                    float topBevel = 1f - Smoothstep(0f, 12f, Mathf.Abs(wp.y - 76f));
                    baseWood = Color.Lerp(baseWood, new Color(1.00f, 0.84f, 0.52f, 1f), topBevel * 0.42f);

                    // Center horizontal plank seam
                    float seam = 1f - Smoothstep(0f, 3.2f, Mathf.Abs(wp.y - 2f));
                    baseWood = Color.Lerp(baseWood, woodDark * 0.65f, seam * 0.55f);

                    // Subtle recessed dark-wood frame border
                    float sdInner = SdRoundedBox(wp, Vector2.zero, new Vector2(204f, 74f), 18f);
                    float frameLine = 1f - Smoothstep(0f, 3.5f, Mathf.Abs(sdInner));
                    baseWood = Color.Lerp(baseWood, woodDark * 0.72f, frameLine * 0.65f);

                    col = DrawOutlinedShape(col, sdPlank, 11f, baseWood, OutlineColor, 2.0f);

                    // 4 hammered brass rivets in corners
                    Vector2[] nails =
                    {
                        new Vector2(-190f, 62f),
                        new Vector2(190f, 62f),
                        new Vector2(-190f, -62f),
                        new Vector2(190f, -62f)
                    };
                    for (int i = 0; i < nails.Length; i++)
                    {
                        float sdNail = SdCircle(wp, nails[i], 10.5f);
                        float nLit = Mathf.Clamp01(((wp.y - nails[i].y) - (wp.x - nails[i].x) * 0.5f) / 14f + 0.5f);
                        Color nCol = Color.Lerp(brassDark, brassLight, nLit);
                        col = DrawOutlinedShape(col, sdNail, 3.2f, nCol, OutlineColor, 1.2f);
                    }

                    pixels[y * w + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            SaveTexture(tex, "UI/UI_ShopWoodSign.png");
        }

        // ------------------------------------------------------------------
        // 32. UI/UI_WoodBestRibbon (320x112) — Swallowtail golden arcade pennant ribbon for BEST X
        // ------------------------------------------------------------------
        private static void GenerateWoodBestRibbon()
        {
            const int w = 320, h = 112;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color[w * h];

            Color goldLight = new Color(1.00f, 0.92f, 0.34f, 1f);
            Color goldMid = new Color(1.00f, 0.68f, 0.10f, 1f);
            Color goldDark = new Color(0.82f, 0.42f, 0.04f, 1f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x - w * 0.5f, y - h * 0.5f);
                    // Swallowtail ribbon body: rounded rect with triangular notches cut from left & right ends
                    float sdBody = SdRoundedBox(p, Vector2.zero, new Vector2(142f, 38f), 10f);
                    float notchRight = -(p.x - 122f) + Mathf.Abs(p.y) * 0.72f;
                    float notchLeft = (p.x + 122f) + Mathf.Abs(p.y) * 0.72f;
                    float sdRibbon = Mathf.Max(sdBody, -Mathf.Min(notchRight, notchLeft) + 20f);

                    float ny = Mathf.Clamp01((p.y + 38f) / 76f);
                    Color colFill = Color.Lerp(goldDark, goldMid, Smoothstep(0.05f, 0.55f, ny));
                    colFill = Color.Lerp(colFill, goldLight, Smoothstep(0.55f, 1.0f, ny));

                    // Glossy highlight strip near top
                    float spec = 1f - Smoothstep(0f, 8f, Mathf.Abs(p.y - 20f));
                    colFill = Color.Lerp(colFill, new Color(1f, 0.99f, 0.85f, 1f), spec * 0.45f);

                    // Drop shadow
                    Color col = Color.clear;
                    float sdShadow = sdRibbon + 0f;
                    float shMask = 1f - Smoothstep(-6f, 6f, SdRoundedBox(p, new Vector2(2f, -6f), new Vector2(138f, 36f), 10f));
                    if (shMask > 0.001f)
                    {
                        col = BlendOver(col, new Color(0.10f, 0.04f, 0.02f, shMask * 0.34f));
                    }

                    col = DrawOutlinedShape(col, sdRibbon, 7.5f, colFill, OutlineColor, 1.8f);
                    pixels[y * w + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            SaveTexture(tex, "UI/UI_WoodBestRibbon.png");
        }

        // ------------------------------------------------------------------
        // 33. UI/UI_LeafCluster (192x192) — Two soft curved orchard leaves with tapered tips & veins
        // ------------------------------------------------------------------
        private static float SdLeaf(Vector2 p, float halfLen, float maxHalfWidth, float bendAmount)
        {
            // Gentle natural arch along leaf spine
            float t = Mathf.Clamp(p.x / halfLen, -1f, 1f);
            float archY = bendAmount * (1f - t * t);
            float qx = p.x;
            float qy = p.y - archY;

            // Tapered pointed leaf envelope (wider near stem-mid, gracefully pointed at tip & base)
            float u = Mathf.Clamp01((qx + halfLen) / (2f * halfLen));
            float profile = Mathf.Pow(Mathf.Sin(u * Mathf.PI), 0.78f) * Mathf.Lerp(0.88f, 1.06f, 1f - u);
            float allowedHalfW = Mathf.Max(0.001f, maxHalfWidth * profile);

            if (Mathf.Abs(qx) > halfLen)
            {
                float dx = Mathf.Abs(qx) - halfLen;
                return Mathf.Sqrt(dx * dx + qy * qy);
            }
            return Mathf.Abs(qy) - allowedHalfW;
        }

        private static void GenerateLeafCluster()
        {
            const int s = 192;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var pixels = new Color[s * s];

            Color lightG = new Color(0.54f, 0.95f, 0.28f, 1f);
            Color midG = new Color(0.24f, 0.78f, 0.18f, 1f);
            Color darkG = new Color(0.12f, 0.50f, 0.12f, 1f);
            Color veinG = new Color(0.80f, 1.00f, 0.52f, 0.85f);
            Color stemG = new Color(0.20f, 0.54f, 0.14f, 1f);

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Vector2 p = new Vector2(x - s * 0.5f, y - s * 0.5f);
                    Color col = Color.clear;

                    // Small curved stem uniting both leaves
                    float sdStem = SdCapsule(p, new Vector2(-46f, -34f), new Vector2(-12f, -10f), 4.5f);
                    col = DrawOutlinedShape(col, sdStem, 5.5f, stemG, OutlineColor, 1.5f);

                    // Back smaller curved leaf
                    Vector2 lp2 = Rotate(p - new Vector2(-22f, -18f), -0.58f);
                    float sdL2 = SdLeaf(lp2, 50f, 24f, 6.5f);
                    float t2 = Mathf.Clamp01((lp2.x + 50f) / 100f);
                    Color l2Col = lp2.y > 6.5f * (1f - Mathf.Pow(t2 * 2f - 1f, 2f)) ? midG : darkG;
                    col = DrawOutlinedShape(col, sdL2, 6.5f, l2Col, OutlineColor, 1.6f);

                    float veinY2 = lp2.y - 6.5f * (1f - Mathf.Pow(Mathf.Clamp(lp2.x / 50f, -1f, 1f), 2f));
                    float sdVein2 = Mathf.Max(Mathf.Abs(veinY2) - 2.0f, Mathf.Abs(lp2.x) - 38f);
                    col = DrawFill(col, sdVein2, new Color(veinG.r, veinG.g, veinG.b, 0.55f), 1.2f);

                    // Front vibrant curved leaf
                    Vector2 lp1 = Rotate(p - new Vector2(18f, 16f), 0.50f);
                    float sdL1 = SdLeaf(lp1, 64f, 31f, 8.5f);
                    float u1 = Mathf.Clamp(lp1.x / 64f, -1f, 1f);
                    float spine1 = 8.5f * (1f - u1 * u1);
                    float grad1 = Smoothstep(-14f, 18f, lp1.y - spine1);
                    Color l1Col = Color.Lerp(midG, lightG, grad1 * 0.85f);
                    l1Col = Color.Lerp(l1Col, new Color(0.70f, 1.00f, 0.44f, 1f), Smoothstep(0.1f, 0.8f, grad1) * 0.30f);
                    col = DrawOutlinedShape(col, sdL1, 7.0f, l1Col, OutlineColor, 1.6f);

                    // Curved central midrib vein + delicate angled side veins
                    float sdMidrib = Mathf.Max(Mathf.Abs(lp1.y - spine1) - 2.4f, Mathf.Abs(lp1.x + 2f) - 48f);
                    col = DrawFill(col, sdMidrib, veinG, 1.2f);

                    float sideVeins = 999f;
                    float[] vx = { -26f, -6f, 14f, 32f };
                    for (int i = 0; i < vx.Length; i++)
                    {
                        float vu = Mathf.Clamp(vx[i] / 64f, -1f, 1f);
                        Vector2 root = new Vector2(vx[i], 8.5f * (1f - vu * vu));
                        sideVeins = Mathf.Min(sideVeins, SdCapsule(lp1, root, root + new Vector2(11f, 11f), 1.6f));
                        sideVeins = Mathf.Min(sideVeins, SdCapsule(lp1, root, root + new Vector2(10f, -10f), 1.4f));
                    }
                    sideVeins = Mathf.Max(sideVeins, sdL1 + 6f);
                    col = DrawFill(col, sideVeins, new Color(veinG.r, veinG.g, veinG.b, 0.58f), 1.1f);

                    pixels[y * s + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            SaveTexture(tex, "UI/UI_LeafCluster.png");
        }

        // ------------------------------------------------------------------
        // Neo-Pop Sticker Bomb Sharp Geometric UI Primitives
        // ------------------------------------------------------------------
        private static void GenerateNeoPopUISprites()
        {
            // 1. UI_NeoSticker (64x64 crisp solid white square — sharp 90° edges, zero gloss/rounding)
            {
                const int s = 64;
                var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
                var pixels = new Color[s * s];
                for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
                tex.SetPixels(pixels);
                tex.Apply();
                SaveTexture(tex, "UI/UI_NeoSticker.png");
            }

            // 2. UI_NeoFrame (128x128 sharp 9-slice ink border — 8px solid border, transparent interior)
            {
                const int s = 128;
                const int b = 8;
                var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
                var pixels = new Color[s * s];
                for (int y = 0; y < s; y++)
                {
                    for (int x = 0; x < s; x++)
                    {
                        bool isBorder = (x < b || x >= s - b || y < b || y >= s - b);
                        pixels[y * s + x] = isBorder ? Color.white : Color.clear;
                    }
                }
                tex.SetPixels(pixels);
                tex.Apply();
                SaveTexture(tex, "UI/UI_NeoFrame.png");
            }

            // 3. UI_SlantedTick (64x64 crisp parallelogram slanted ~18°)
            {
                const int w = 64, h = 64;
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                var pixels = new Color[w * h];
                for (int y = 0; y < h; y++)
                {
                    float ny = y / (float)(h - 1);
                    float leftX = Mathf.Lerp(4f, 18f, ny);
                    float rightX = Mathf.Lerp(46f, 60f, ny);
                    for (int x = 0; x < w; x++)
                    {
                        float aaL = Smoothstep(leftX - 1f, leftX + 1f, x);
                        float aaR = 1f - Smoothstep(rightX - 1f, rightX + 1f, x);
                        float aaB = Smoothstep(4f, 6f, y);
                        float aaT = 1f - Smoothstep(h - 6f, h - 4f, y);
                        float a = aaL * aaR * aaB * aaT;
                        pixels[y * w + x] = new Color(1f, 1f, 1f, a);
                    }
                }
                tex.SetPixels(pixels);
                tex.Apply();
                SaveTexture(tex, "UI/UI_SlantedTick.png");
            }

            // 4. UI_DiagonalTab (256x128 sharp left-anchored tab with diagonal cut on the right edge)
            {
                const int w = 256, h = 128;
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                var pixels = new Color[w * h];
                for (int y = 0; y < h; y++)
                {
                    float ny = y / (float)(h - 1);
                    float rightEdge = Mathf.Lerp(w - 38f, w - 4f, ny);
                    for (int x = 0; x < w; x++)
                    {
                        float a = 1f - Smoothstep(rightEdge - 1.2f, rightEdge + 1.2f, x);
                        pixels[y * w + x] = new Color(1f, 1f, 1f, a);
                    }
                }
                tex.SetPixels(pixels);
                tex.Apply();
                SaveTexture(tex, "UI/UI_DiagonalTab.png");
            }

            // 5. UI_GachaCrate (256x200 chunky wooden/sticker mystery crate with question/star emblem & bold ink outline)
            {
                const int w = 256, h = 200;
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                var pixels = new Color[w * h];
                Color ink = new Color(0.094f, 0.133f, 0.180f, 1f);
                Color bodyGold = new Color(1.00f, 0.78f, 0.18f, 1f);
                Color bodyShade = new Color(0.88f, 0.56f, 0.10f, 1f);
                Color slatDark = new Color(0.68f, 0.36f, 0.08f, 1f);
                Color strapCyan = new Color(1.00f, 0.24f, 0.42f, 1f);
                Color starCream = new Color(1.00f, 0.96f, 0.86f, 1f);

                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        Vector2 p = new Vector2(x - w * 0.5f, y - h * 0.5f);
                        Color col = Color.clear;

                        // Tapered trapezoid crate body
                        float sdBox = SdTrapezoid(p + new Vector2(0f, 4f), 92f, 108f, 76f) - 6f;
                        float ny = Mathf.Clamp01((p.y + 84f) / 164f);
                        Color wood = Color.Lerp(bodyShade, bodyGold, ny);

                        // Horizontal wood plank grooves
                        float plankBand = Mathf.Abs(Mathf.Repeat(p.y + 80f, 42f) - 21f);
                        if (plankBand > 18.5f) wood = Color.Lerp(wood, slatDark, 0.55f);

                        col = DrawOutlinedShape(col, sdBox, 9f, wood, ink, 1.5f);

                        // Side vertical ribbon straps
                        if (sdBox < 0f)
                        {
                            float leftStrap = Mathf.Abs(p.x + 56f) - 16f;
                            float rightStrap = Mathf.Abs(p.x - 56f) - 16f;
                            col = DrawFill(col, Mathf.Min(leftStrap, rightStrap), strapCyan, 1.2f);
                            // Crisp ink edge lines for straps
                            float strapEdgeL = Mathf.Abs(Mathf.Abs(p.x + 56f) - 16f) - 3.2f;
                            float strapEdgeR = Mathf.Abs(Mathf.Abs(p.x - 56f) - 16f) - 3.2f;
                            col = DrawFill(col, Mathf.Min(strapEdgeL, strapEdgeR), ink, 1.0f);

                            // Top-right hard highlight stripe
                            float gloss = SdRoundedBox(p - new Vector2(-28f, 48f), Vector2.zero, new Vector2(46f, 8f), 4f);
                            col = DrawFill(col, gloss, new Color(1f, 1f, 1f, 0.35f), 1.5f);
                        }

                        // Center diamond sticker seal
                        Vector2 dp = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y + 2f));
                        float sdDiamond = (dp.x + dp.y) * 0.707f - 34f;
                        col = DrawOutlinedShape(col, sdDiamond, 7f, starCream, ink, 1.4f);

                        // Bold inner star dot (4-point sparkle)
                        Vector2 sp = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y + 2f));
                        float sdSpark = SmoothMin(
                            SdEllipse(sp, Vector2.zero, 22f, 7f),
                            SdEllipse(sp, Vector2.zero, 7f, 22f),
                            4f
                        );
                        col = DrawFill(col, sdSpark, strapCyan, 1.2f);

                        pixels[y * w + x] = col;
                    }
                }
                tex.SetPixels(pixels);
                tex.Apply();
                SaveTexture(tex, "UI/UI_GachaCrate.png");
            }

            // 6. UI_GachaLid (280x88 chunky mystery crate lid with bow ribbon)
            {
                const int w = 280, h = 88;
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                var pixels = new Color[w * h];
                Color ink = new Color(0.094f, 0.133f, 0.180f, 1f);
                Color lidTop = new Color(1.00f, 0.86f, 0.28f, 1f);
                Color lidBot = new Color(0.92f, 0.62f, 0.12f, 1f);
                Color ribbon = new Color(1.00f, 0.24f, 0.42f, 1f);

                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        Vector2 p = new Vector2(x - w * 0.5f, y - h * 0.5f);
                        Color col = Color.clear;

                        // Bow loops on top
                        float loopL = SdEllipse(Rotate(p - new Vector2(-24f, 22f), 0.35f), Vector2.zero, 24f, 14f);
                        float loopR = SdEllipse(Rotate(p - new Vector2(24f, 22f), -0.35f), Vector2.zero, 24f, 14f);
                        col = DrawOutlinedShape(col, Mathf.Min(loopL, loopR), 7f, ribbon, ink, 1.4f);

                        // Lid slab
                        float sdLid = SdRoundedBox(p + new Vector2(0f, 12f), Vector2.zero, new Vector2(120f, 22f), 4f);
                        float ny = Mathf.Clamp01((p.y + 34f) / 44f);
                        col = DrawOutlinedShape(col, sdLid, 8f, Color.Lerp(lidBot, lidTop, ny), ink, 1.5f);

                        if (sdLid < 0f)
                        {
                            float leftStrap = Mathf.Abs(p.x + 56f) - 16f;
                            float rightStrap = Mathf.Abs(p.x - 56f) - 16f;
                            col = DrawFill(col, Mathf.Min(leftStrap, rightStrap), ribbon, 1.2f);
                            float strapEdgeL = Mathf.Abs(Mathf.Abs(p.x + 56f) - 16f) - 3.2f;
                            float strapEdgeR = Mathf.Abs(Mathf.Abs(p.x - 56f) - 16f) - 3.2f;
                            col = DrawFill(col, Mathf.Min(strapEdgeL, strapEdgeR), ink, 1.0f);
                        }

                        // Center knot
                        float knot = SdCircle(p, new Vector2(0f, 16f), 11f);
                        col = DrawOutlinedShape(col, knot, 6f, ribbon, ink, 1.3f);

                        pixels[y * w + x] = col;
                    }
                }
                tex.SetPixels(pixels);
                tex.Apply();
                SaveTexture(tex, "UI/UI_GachaLid.png");
            }
        }
    }
}
