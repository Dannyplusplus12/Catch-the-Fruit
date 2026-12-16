using System.IO;
using UnityEditor;
using UnityEngine;

namespace CatchTheFruit.Editor
{
    public static class FruitAssetGenerator
    {
        private const string SpritesFolder = "Assets/Sprites";
        private static readonly Color OutlineColor = new Color(0.16f, 0.10f, 0.08f, 1f);

        [MenuItem("Catch The Fruit/1. Generate Procedural Sprites")]
        public static void GenerateAllSprites()
        {
            EnsureFolder(SpritesFolder);

            GenerateBasket();
            GenerateBasketBack();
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
            GenerateRoundedRect();
            GenerateUIButtonGlossy();
            GenerateUIPanelCard();
            GenerateUIHudPill();
            GenerateUITitleRibbon();

            AssetDatabase.Refresh();

            ConfigureSpriteImport($"{SpritesFolder}/Basket.png", 100f);
            ConfigureSpriteImport($"{SpritesFolder}/BasketBack.png", 100f);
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
            ConfigureSpriteImport($"{SpritesFolder}/RoundedRect.png", 100f, new Vector4(32f, 32f, 32f, 32f));
            ConfigureSpriteImport($"{SpritesFolder}/UI_ButtonGlossy.png", 100f, new Vector4(46f, 46f, 46f, 46f));
            ConfigureSpriteImport($"{SpritesFolder}/UI_PanelCard.png", 100f, new Vector4(52f, 52f, 52f, 52f));
            ConfigureSpriteImport($"{SpritesFolder}/UI_HudPill.png", 100f, new Vector4(44f, 44f, 44f, 44f));
            ConfigureSpriteImport($"{SpritesFolder}/UI_TitleRibbon.png", 100f, new Vector4(60f, 52f, 60f, 52f));

            AssetDatabase.SaveAssets();
            Debug.Log("[FruitAssetGenerator] Generated all procedural 2D sprites in Assets/Sprites/.");
        }

        private static void EnsureFolder(string assetPath)
        {
            string fullPath = Path.Combine(Application.dataPath, assetPath.Substring("Assets/".Length));
            if (!Directory.Exists(fullPath))
                Directory.CreateDirectory(fullPath);
        }

        private static void SaveTexture(Texture2D tex, string fileName)
        {
            string fullPath = Path.Combine(Application.dataPath, "Sprites", fileName);
            byte[] pngData = tex.EncodeToPNG();
            File.WriteAllBytes(fullPath, pngData);
            Object.DestroyImmediate(tex);
        }

        private static void ConfigureSpriteImport(string assetPath, float ppu, Vector4? border = null)
        {
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = ppu;
            importer.filterMode = FilterMode.Bilinear;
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
    }
}
