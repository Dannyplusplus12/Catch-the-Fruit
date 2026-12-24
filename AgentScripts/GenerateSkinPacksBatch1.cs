using System;
using System.IO;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

public static class SkinPacksBatch1
{
    public static string GenerateAll()
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        string themesRoot = Path.Combine(Application.dataPath, "Sprites", "Themes");
        string clayFruitsDir = Path.Combine(themesRoot, "Fruits_ClayStudio");
        string jellyFruitsDir = Path.Combine(themesRoot, "Fruits_StarlightJelly");

        Directory.CreateDirectory(themesRoot);
        Directory.CreateDirectory(clayFruitsDir);
        Directory.CreateDirectory(jellyFruitsDir);

        // 1. CLAY STUDIO
        SavePng(RenderClayBg(1080, 1920), Path.Combine(themesRoot, "Bg_ClayStudio.png"));
        SavePng(RenderClayBasket(512, 280), Path.Combine(themesRoot, "Basket_ClayStudio.png"));
        SavePng(RenderClayApple(256), Path.Combine(clayFruitsDir, "Apple.png"));
        SavePng(RenderClayBanana(256), Path.Combine(clayFruitsDir, "Banana.png"));
        SavePng(RenderClayOrange(256), Path.Combine(clayFruitsDir, "Orange.png"));
        SavePng(RenderClayWatermelon(256), Path.Combine(clayFruitsDir, "Watermelon.png"));
        SavePng(RenderClayStrawberry(256), Path.Combine(clayFruitsDir, "Strawberry.png"));
        SavePng(RenderClayStarfruit(256), Path.Combine(clayFruitsDir, "GoldenStarfruit.png"));
        SavePng(RenderClayBomb(256), Path.Combine(clayFruitsDir, "Bomb.png"));
        SavePng(RenderClayHeart(256), Path.Combine(clayFruitsDir, "HeartPickup.png"));

        // 2. STARLIGHT JELLY
        SavePng(RenderJellyBg(1080, 1920), Path.Combine(themesRoot, "Bg_StarlightJelly.png"));
        SavePng(RenderJellyBasket(512, 280), Path.Combine(themesRoot, "Basket_StarlightJelly.png"));
        SavePng(RenderJellyApple(256), Path.Combine(jellyFruitsDir, "Apple.png"));
        SavePng(RenderJellyBanana(256), Path.Combine(jellyFruitsDir, "Banana.png"));
        SavePng(RenderJellyOrange(256), Path.Combine(jellyFruitsDir, "Orange.png"));
        SavePng(RenderJellyWatermelon(256), Path.Combine(jellyFruitsDir, "Watermelon.png"));
        SavePng(RenderJellyStrawberry(256), Path.Combine(jellyFruitsDir, "Strawberry.png"));
        SavePng(RenderJellyStarfruit(256), Path.Combine(jellyFruitsDir, "GoldenStarfruit.png"));
        SavePng(RenderJellyBomb(256), Path.Combine(jellyFruitsDir, "Bomb.png"));
        SavePng(RenderJellyHeart(256), Path.Combine(jellyFruitsDir, "HeartPickup.png"));

        sw.Stop();
        return $"Generated 20 PNGs (ClayStudio + StarlightJelly) in {sw.Elapsed.TotalSeconds:F2}s";
    }

    private static void SavePng((int w, int h, Color32[] px) img, string fullPath)
    {
        var tex = new Texture2D(img.w, img.h, TextureFormat.RGBA32, false);
        tex.SetPixels32(img.px);
        tex.Apply(false, false);
        byte[] bytes = tex.EncodeToPNG();
        UnityEngine.Object.DestroyImmediate(tex);
        File.WriteAllBytes(fullPath, bytes);
    }

    // =========================================================================
    // Math, Noise & SDF Primitives
    // =========================================================================
    private static Color Hex(string hex, float alpha = 1f)
    {
        if (ColorUtility.TryParseHtmlString(hex, out Color c))
        {
            c.a = alpha;
            return c;
        }
        return new Color(1f, 0f, 1f, alpha);
    }

    private static float Smoothstep(float e0, float e1, float x)
    {
        float t = Mathf.Clamp01((x - e0) / (e1 - e0));
        return t * t * (3f - 2f * t);
    }

    private static float SdCircle(Vector2 p, Vector2 c, float r) => (p - c).magnitude - r;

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
        Vector2 pa = p - a, ba = b - a;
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

    private static float SdStar4(Vector2 p, Vector2 c, float radius, float pinch = 0.35f)
    {
        Vector2 d = p - c;
        float ax = Mathf.Abs(d.x), ay = Mathf.Abs(d.y);
        float m = Mathf.Pow(Mathf.Pow(ax, pinch) + Mathf.Pow(ay, pinch), 1f / pinch);
        return (m - radius) * 0.55f;
    }

    private static float SmoothMin(float a, float b, float k)
    {
        float h = Mathf.Clamp01(0.5f + 0.5f * (b - a) / k);
        return Mathf.Lerp(b, a, h) - k * h * (1f - h);
    }

    private static Vector2 Rotate(Vector2 p, float angleRad)
    {
        float c = Mathf.Cos(angleRad), s = Mathf.Sin(angleRad);
        return new Vector2(p.x * c - p.y * s, p.x * s + p.y * c);
    }

    private static float Hash21(Vector2 p)
    {
        p = new Vector2(Vector2.Dot(p, new Vector2(127.1f, 311.7f)), Vector2.Dot(p, new Vector2(269.5f, 183.3f)));
        return Mathf.Repeat(Mathf.Sin(p.x + p.y) * 43758.5453f, 1f);
    }

    private static float ValueNoise(Vector2 p)
    {
        Vector2 i = new Vector2(Mathf.Floor(p.x), Mathf.Floor(p.y));
        Vector2 f = p - i;
        Vector2 u = new Vector2(f.x * f.x * (3f - 2f * f.x), f.y * f.y * (3f - 2f * f.y));
        float a = Hash21(i);
        float b = Hash21(i + new Vector2(1f, 0f));
        float c = Hash21(i + new Vector2(0f, 1f));
        float d = Hash21(i + new Vector2(1f, 1f));
        return Mathf.Lerp(Mathf.Lerp(a, b, u.x), Mathf.Lerp(c, d, u.x), u.y);
    }

    private static float Fbm(Vector2 p)
    {
        float v = 0f, amp = 0.5f;
        for (int i = 0; i < 3; i++)
        {
            v += amp * ValueNoise(p);
            p = p * 2.03f + new Vector2(17.1f, 31.7f);
            amp *= 0.5f;
        }
        return v;
    }

    private static Color BlendOver(Color dst, Color src)
    {
        float outA = src.a + dst.a * (1f - src.a);
        if (outA < 1e-5f) return Color.clear;
        Color res = (src * src.a + dst * dst.a * (1f - src.a)) / outA;
        res.a = outA;
        return res;
    }

    private static Color DrawOutlined(Color dst, float sd, float outlineWidth, Color fill, Color outline, float aa = 1.1f)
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

    private static Color DrawFill(Color dst, float sd, Color fill, float aa = 1.1f)
    {
        float mask = 1f - Smoothstep(-aa, aa, sd);
        if (mask <= 0.001f) return dst;
        Color fc = fill;
        fc.a *= mask;
        return BlendOver(dst, fc);
    }

    private static (int w, int h, Color32[] px) RenderSupersampled(int w, int h, int ss, Func<Vector2, Color> shader)
    {
        var px = new Color32[w * h];
        float invSs = 1f / ss;
        float invSamples = 1f / (ss * ss);

        Parallel.For(0, h, y =>
        {
            int row = y * w;
            for (int x = 0; x < w; x++)
            {
                Color acc = Color.clear;
                for (int sy = 0; sy < ss; sy++)
                {
                    float py = y + (sy + 0.5f) * invSs - h * 0.5f;
                    for (int sx = 0; sx < ss; sx++)
                    {
                        float pxCoord = x + (sx + 0.5f) * invSs - w * 0.5f;
                        Color c = shader(new Vector2(pxCoord, py));
                        // Premultiplied accumulation prevents dark fringe on alpha borders
                        acc.r += c.r * c.a;
                        acc.g += c.g * c.a;
                        acc.b += c.b * c.a;
                        acc.a += c.a;
                    }
                }
                acc *= invSamples;
                if (acc.a > 1e-4f)
                {
                    acc.r = Mathf.Clamp01(acc.r / acc.a);
                    acc.g = Mathf.Clamp01(acc.g / acc.a);
                    acc.b = Mathf.Clamp01(acc.b / acc.a);
                    acc.a = Mathf.Clamp01(acc.a);
                }
                else
                {
                    acc = Color.clear;
                }
                px[row + x] = acc;
            }
        });

        return (w, h, px);
    }

    // =========================================================================
    // CLAY STUDIO HELPERS (Matte polymer clay shading + thumbprint micro-ridges)
    // =========================================================================
    private static readonly Color ClayOutline = Hex("#232C30");

    private static float ClayWobble(Vector2 p, float scale = 0.045f, float amp = 1.15f)
    {
        return (Fbm(p * scale) - 0.5f) * 2f * amp;
    }

    private static Color ShadeMatteClay(Vector2 p, Vector2 lightCenter, float radius, Color lightCol, Color midCol, Color shadowCol, float sdInside, Vector2 whorlOrigin)
    {
        // Broad soft matte wrapped diffuse lighting
        float dLight = Mathf.Clamp01(1f - (p - lightCenter).magnitude / (radius * 1.65f));
        Color c = Color.Lerp(shadowCol, midCol, Smoothstep(0.06f, 0.55f, dLight));
        c = Color.Lerp(c, lightCol, Smoothstep(0.42f, 0.96f, dLight));

        // Subtle beveled clay edge darkening / ambient occlusion near boundary
        float edgeAo = Smoothstep(0f, -18f, sdInside);
        c = Color.Lerp(shadowCol * 0.90f, c, 0.65f + 0.35f * edgeAo);
        c.a = 1f;

        // Tactile concentric fingerprint / thumb-press whorl ridges (subtle matte modulation)
        Vector2 wp = Rotate(p - whorlOrigin, 0.4f);
        wp.x *= 0.78f;
        float warp = Fbm(p * 0.035f) * 6.5f;
        float whorl = Mathf.Sin((wp.magnitude + warp) * 0.92f);
        float clayGrain = (ValueNoise(p * 0.32f) - 0.5f) * 0.025f;
        float ridgeDelta = whorl * 0.024f + clayGrain;

        // Broad velvety matte clay blush (NOT glossy plastic!)
        Vector2 hp = Rotate(p - lightCenter * 0.92f, -0.48f);
        float matteBlush = 1f - Smoothstep(0f, radius * 0.44f, new Vector2(hp.x * 1.35f, hp.y * 0.78f).magnitude);
        Color velvetSpec = Color.Lerp(lightCol, new Color(1f, 0.97f, 0.93f, 1f), 0.38f);
        c = Color.Lerp(c, velvetSpec, matteBlush * 0.28f);

        // Warm bottom-right bounce rim from clay table
        float bounce = Smoothstep(radius * 0.25f, radius * 0.92f, Vector2.Dot(p, new Vector2(0.65f, -0.76f)));
        c = Color.Lerp(c, Color.Lerp(midCol, Hex("#E8C8B0"), 0.25f), bounce * (1f - edgeAo * 0.5f) * 0.16f);

        c.r = Mathf.Clamp01(c.r + ridgeDelta);
        c.g = Mathf.Clamp01(c.g + ridgeDelta * 0.95f);
        c.b = Mathf.Clamp01(c.b + ridgeDelta * 0.90f);
        c.a = 1f;
        return c;
    }

    // 1. Bg_ClayStudio (1080x1920) — Soothing low-contrast #3C4B52 felt studio + #232C30 sculptor worktable
    private static (int w, int h, Color32[] px) RenderClayBg(int w, int h)
    {
        Color feltTop = Hex("#415159");
        Color feltBase = Hex("#3C4B52");
        Color feltLower = Hex("#35434A");
        Color nicheShade = Hex("#334148");
        Color tableTop = Hex("#2B363B");
        Color tableEdge = Hex("#334046");
        Color tableFront = Hex("#232C30");
        Color tableDeep = Hex("#1C2428");

        return RenderSupersampled(w, h, 2, p =>
        {
            float u = (p.x + w * 0.5f) / w;
            float v = (p.y + h * 0.5f) / h;

            // Smooth diffused studio backdrop gradient (60% #3C4B52)
            Color col = v > 0.5f
                ? Color.Lerp(feltBase, feltTop, Smoothstep(0.5f, 1.0f, v))
                : Color.Lerp(feltLower, feltBase, Smoothstep(0.14f, 0.5f, v));

            // Soft overhead diffused studio lamp pool (center-top, zero harsh edge, zero corner vignette)
            float lampDist = new Vector2((u - 0.5f) * 1.05f, (v - 0.66f) * 0.85f).magnitude;
            col = Color.Lerp(col, Hex("#465760"), (1f - Smoothstep(0.05f, 0.58f, lampDist)) * 0.35f);

            // Calm rounded clay-studio wall arch niche in background (ultra-low contrast ~4%)
            Vector2 archP = new Vector2(p.x, p.y - 80f);
            float archBox = SdRoundedBox(archP, new Vector2(0f, -120f), new Vector2(310f, 440f), 310f);
            float archMask = 1f - Smoothstep(-3f, 3f, archBox);
            col = Color.Lerp(col, nicheShade, archMask * 0.42f);
            // Soft inner bevel highlight along arch curve
            float archRim = 1f - Smoothstep(0f, 6f, Mathf.Abs(archBox + 4f));
            col = Color.Lerp(col, Hex("#45565E"), archRim * 0.22f);

            // Ultra-faint craft cutting-mat grid rulings in mid-zone (fades out cleanly away from all borders!)
            float centerFade = (1f - Smoothstep(0.24f, 0.44f, Mathf.Abs(u - 0.5f))) *
                               Smoothstep(0.18f, 0.30f, v) * (1f - Smoothstep(0.74f, 0.88f, v));
            if (centerFade > 0.001f)
            {
                float gx = Mathf.Abs(Mathf.Repeat(p.x + 540f, 120f) - 60f);
                float gy = Mathf.Abs(Mathf.Repeat(p.y + 960f, 120f) - 60f);
                float gridLine = Mathf.Max(1f - Smoothstep(0.5f, 2.0f, gx), 1f - Smoothstep(0.5f, 2.0f, gy));
                col = Color.Lerp(col, Hex("#485961"), gridLine * centerFade * 0.16f);
            }

            // Soft felt micro-fiber texture (tiny +-0.8% soothing tactile grain)
            float feltNoise = (ValueNoise(p * 0.18f) - 0.5f) * 0.014f;
            col.r += feltNoise;
            col.g += feltNoise;
            col.b += feltNoise;

            // Quiet low-contrast clay coils & sculptor wooden rib resting on far edges of table horizon (y ~ -675)
            float tableY = -680f;
            // Left muted clay coil stack
            float coil1 = SdRoundedBox(p, new Vector2(-370f, tableY + 18f), new Vector2(68f, 16f), 15f);
            float coil2 = SdRoundedBox(p, new Vector2(-362f, tableY + 44f), new Vector2(50f, 14f), 13f);
            col = DrawFill(col, coil1, Hex("#323F45"), 2.5f);
            col = DrawFill(col, coil2, Hex("#4A4447"), 2.5f);

            // Right small clay pot silhouette on studio table
            float pot = SdTrapezoid(p - new Vector2(380f, tableY + 34f), 34f, 44f, 32f) - 6f;
            col = DrawFill(col, pot, Hex("#323F45"), 2.5f);

            // Grounded 30% #232C30 sculptor worktable at bottom ~14.5% of screen
            if (p.y < tableY + 26f)
            {
                // Angled matte tabletop plane (-680 to -722)
                float topMask = 1f - Smoothstep(tableY - 1.5f, tableY + 1.5f, p.y);
                col = Color.Lerp(col, tableTop, topMask);

                // Soft rounded table lip bevel (-716 to -728)
                float lipDist = Mathf.Abs(p.y - (tableY - 38f));
                col = Color.Lerp(col, tableEdge, (1f - Smoothstep(0f, 7f, lipDist)) * topMask * 0.75f);

                // Deep #232C30 front apron below lip
                float frontMask = 1f - Smoothstep(tableY - 43f, tableY - 40f, p.y);
                Color apron = Color.Lerp(tableDeep, tableFront, Smoothstep(-960f, tableY - 42f, p.y));
                // Subtle vertical clay-table panel seams
                float seam = 1f - Smoothstep(0f, 2.5f, Mathf.Abs(Mathf.Repeat(p.x + 540f, 216f) - 108f));
                apron = Color.Lerp(apron, tableDeep, seam * 0.35f);
                col = Color.Lerp(col, apron, frontMask);
            }

            col.a = 1f;
            return col;
        });
    }

    // 2. Basket_ClayStudio (512x280) — 2D straight-on flat view, hand-sculpted terracotta & bisque clay lattice
    private static (int w, int h, Color32[] px) RenderClayBasket(int w, int h)
    {
        Color clayTerraLight = Hex("#F28466");
        Color clayTerraMid = Hex("#D9684A");
        Color clayTerraDark = Hex("#A84931");
        Color clayBisqueLight = Hex("#F2DFCE");
        Color clayBisqueMid = Hex("#DEC3AC");
        Color clayBisqueDark = Hex("#B89980");
        Color clayCoralPop = Hex("#FF6B4A");
        Color claySlateBand = Hex("#3C4B52");

        return RenderSupersampled(w, h, 3, p =>
        {
            Color col = Color.clear;
            float wob = ClayWobble(p, 0.05f, 0.9f);

            // Exact 2x BasketBack silhouette match (NO back oval, NO lid!)
            Vector2 bodyP = new Vector2(p.x, p.y + 16f);
            float sdOuterBody = SdTrapezoid(bodyP, 156f, 216f, 92f) - 14f + wob * 0.45f;
            float sdInnerWindow = SdTrapezoid(new Vector2(p.x, p.y + 15f), 126f, 182f, 66f) - 8f;

            if (sdOuterBody < 12f)
            {
                // Soft translucent frosted-clay vellum inside open lattice apertures so fruits inside show cleanly
                if (sdInnerWindow < 2f)
                {
                    // Frosted warm clay window backing (alpha ~ 0.20)
                    Color windowFrost = new Color(0.95f, 0.88f, 0.82f, 0.20f);
                    col = DrawFill(col, sdInnerWindow, windowFrost, 1.5f);

                    // Hand-rolled diagonal terracotta & bisque clay coils weaving across window (alpha ~ 0.74)
                    Vector2 rp1 = Rotate(p, 0.68f);
                    Vector2 rp2 = Rotate(p, -0.68f);
                    float pitch = 42f;
                    float strandHalf = 7.8f;
                    float d1 = Mathf.Abs(Mathf.Repeat(rp1.x + 400f, pitch) - pitch * 0.5f) - strandHalf;
                    float d2 = Mathf.Abs(Mathf.Repeat(rp2.x + 400f, pitch) - pitch * 0.5f) - strandHalf;

                    // Round clay coil shading for strand 1 & strand 2
                    float c1Center = Mathf.Repeat(rp1.x + 400f, pitch) - pitch * 0.5f;
                    float c2Center = Mathf.Repeat(rp2.x + 400f, pitch) - pitch * 0.5f;
                    float cyl1 = Mathf.Sqrt(Mathf.Clamp01(1f - (c1Center / strandHalf) * (c1Center / strandHalf)));
                    float cyl2 = Mathf.Sqrt(Mathf.Clamp01(1f - (c2Center / strandHalf) * (c2Center / strandHalf)));

                    float wh = Mathf.Sin((p.x + p.y) * 0.45f + Fbm(p * 0.05f) * 4f) * 0.03f;
                    Color s1Col = Color.Lerp(clayBisqueDark, clayBisqueLight, cyl1);
                    s1Col.r = Mathf.Clamp01(s1Col.r + wh); s1Col.g = Mathf.Clamp01(s1Col.g + wh); s1Col.b = Mathf.Clamp01(s1Col.b + wh);
                    s1Col.a = 0.74f;

                    Color s2Col = Color.Lerp(clayBisqueDark * 0.92f, clayBisqueMid, cyl2);
                    s2Col.a = 0.72f;

                    Color slatOutline = new Color(ClayOutline.r, ClayOutline.g, ClayOutline.b, 0.76f);
                    float clipD2 = Mathf.Max(d2, sdInnerWindow);
                    float clipD1 = Mathf.Max(d1, sdInnerWindow);
                    col = DrawOutlined(col, clipD2, 3.0f, s2Col, slatOutline, 1.0f);
                    col = DrawOutlined(col, clipD1, 3.0f, s1Col, slatOutline, 1.0f);

                    // Horizontal sculpted slate-teal clay accent strip near lower third (alpha ~ 0.76)
                    float sdBand = Mathf.Max(Mathf.Abs(p.y + 54f) - 12f, sdInnerWindow);
                    Color bandFill = Color.Lerp(Hex("#2E3A40"), claySlateBand, Smoothstep(-66f, -42f, p.y));
                    bandFill.a = 0.76f;
                    col = DrawOutlined(col, sdBand, 3.2f, bandFill, slatOutline, 1.0f);
                }

                // Solid sculpted terracotta clay outer frame pillars & bottom base
                float sdFrameRing = Mathf.Max(sdOuterBody, -sdInnerWindow);
                Color frameClay = ShadeMatteClay(p, new Vector2(-120f, 70f), 240f, clayTerraLight, clayTerraMid, clayTerraDark, sdFrameRing, new Vector2(-140f, -20f));
                col = DrawOutlined(col, sdFrameRing, 9.5f, frameClay, ClayOutline, 1.1f);
            }

            // Soft scalloped bisque clay trim tucked right under the top rim
            if (p.y > 20f && p.y < 64f && Mathf.Abs(p.x) < 216f)
            {
                float cellX = Mathf.Repeat(p.x + 216f, 36f) - 18f;
                float sdScallop = SdCircle(new Vector2(cellX, p.y - 48f), Vector2.zero, 16.5f);
                sdScallop = Mathf.Max(sdScallop, sdOuterBody + 4f);
                Color scCol = Color.Lerp(clayBisqueMid, clayBisqueLight, Smoothstep(32f, 52f, p.y));
                col = DrawOutlined(col, sdScallop, 5.5f, scCol, ClayOutline, 1.0f);
            }

            // Top straight horizontal hand-rolled clay rim (NO oval back loop!)
            float sdRim = SdRoundedBox(p, new Vector2(0f, 76f), new Vector2(232f, 25f), 22f) + wob * 0.35f;
            if (sdRim < 12f)
            {
                float rimT = Mathf.Clamp01((p.y - 51f) / 50f);
                Color rimCol = Color.Lerp(clayTerraDark, clayTerraMid, Smoothstep(0f, 0.55f, rimT));
                rimCol = Color.Lerp(rimCol, clayCoralPop, Smoothstep(0.45f, 0.92f, rimT));

                // Diagonal twisted clay rope segments along the rim
                float ropeWave = Mathf.Sin((p.x * 0.13f + p.y * 0.22f)) * 0.5f + 0.5f;
                rimCol = Color.Lerp(rimCol, clayBisqueMid, Smoothstep(0.62f, 0.88f, ropeWave) * 0.38f);
                float groove = 1f - Smoothstep(0f, 0.14f, Mathf.Abs(ropeWave - 0.5f));
                rimCol = Color.Lerp(rimCol, clayTerraDark, groove * 0.25f);

                // Soft matte clay highlight ridge across upper rim
                float matteRidge = 1f - Smoothstep(0f, 7f, SdCapsule(p, new Vector2(-192f, 87f), new Vector2(182f, 87f), 3.5f));
                rimCol = Color.Lerp(rimCol, Hex("#FFC2B0"), matteRidge * 0.42f);

                // Thumbprint micro-texture on rim
                float wh = Mathf.Sin((p.x * 0.55f + Fbm(p * 0.06f) * 5f)) * 0.02f;
                rimCol.r = Mathf.Clamp01(rimCol.r + wh);
                rimCol.g = Mathf.Clamp01(rimCol.g + wh);
                rimCol.b = Mathf.Clamp01(rimCol.b + wh);

                col = DrawOutlined(col, sdRim, 9.5f, rimCol, ClayOutline, 1.1f);
            }

            // Cute pressed bisque-clay studio badge with coral heart stamp centered on rim
            float sdBadge = SdRoundedBox(p, new Vector2(0f, 74f), new Vector2(32f, 19f), 12f);
            if (sdBadge < 10f)
            {
                Color badgeCol = ShadeMatteClay(p, new Vector2(-10f, 84f), 36f, clayBisqueLight, clayBisqueMid, clayBisqueDark, sdBadge, Vector2.zero);
                col = DrawOutlined(col, sdBadge, 6.5f, badgeCol, ClayOutline, 1.0f);
                float sdMiniHeart = SdHeart(p - new Vector2(0f, 70f), 15f);
                col = DrawFill(col, sdMiniHeart, clayCoralPop, 0.9f);
            }

            return col;
        });
    }

    // 3. Clay Apple (256x256)
    private static (int w, int h, Color32[] px) RenderClayApple(int s)
    {
        return RenderSupersampled(s, s, 3, p =>
        {
            Color col = Color.clear;
            float wob = ClayWobble(p, 0.055f, 1.1f);

            float leftLobe = SdEllipse(p, new Vector2(-28f, -10f), 62f, 76f);
            float rightLobe = SdEllipse(p, new Vector2(28f, -10f), 62f, 76f);
            float body = SmoothMin(leftLobe, rightLobe, 22f) + Mathf.Max(0f, -p.y - 20f) * 0.08f + wob;

            if (body < 12f)
            {
                Color appleCol = ShadeMatteClay(p, new Vector2(-34f, 26f), 92f,
                    Hex("#FF5C4D"), Hex("#DE3532"), Hex("#991D22"), body, new Vector2(-22f, 6f));

                // Subtle sculpted clay cheek seam & top dimple hollow
                float topHollow = 1f - Smoothstep(0f, 14f, SdEllipse(p, new Vector2(0f, 52f), 24f, 9f));
                appleCol = Color.Lerp(appleCol, Hex("#7A151B"), topHollow * 0.55f);

                // Tiny hand-pressed cream clay dot accents on upper shoulder
                col = DrawOutlined(col, body, 8.2f, appleCol, ClayOutline);

                float dimpleCrease = SdCapsule(p, new Vector2(-15f, 51f), new Vector2(15f, 51f), 2.4f);
                col = DrawFill(col, dimpleCrease, Hex("#6B1218", 0.72f), 1.2f);
            }

            // Rolled brown clay stem coil
            float stem = SdCapsule(p, new Vector2(0f, 53f), new Vector2(10f, 92f), 7.0f) + wob * 0.3f;
            if (stem < 10f)
            {
                Color stemCol = ShadeMatteClay(p, new Vector2(-4f, 84f), 28f, Hex("#9C6849"), Hex("#784B32"), Hex("#52301E"), stem, Vector2.zero);
                col = DrawOutlined(col, stem, 6.2f, stemCol, ClayOutline);
            }

            // Pinched sage-green clay leaf with pressed toothpick center vein
            Vector2 lp = Rotate(p - new Vector2(36f, 78f), 0.42f);
            float leaf = SdEllipse(lp, Vector2.zero, 30f, 15.5f) + wob * 0.35f;
            if (leaf < 10f)
            {
                Color leafCol = ShadeMatteClay(p, new Vector2(24f, 88f), 34f, Hex("#8CD96C"), Hex("#5EB04A"), Hex("#3B7A31"), leaf, new Vector2(36f, 78f));
                float vein = SdCapsule(lp, new Vector2(-20f, 0f), new Vector2(20f, 0f), 1.6f);
                leafCol = DrawFill(leafCol, vein, Hex("#2E6126", 0.75f), 1.0f);
                col = DrawOutlined(col, leaf, 6.2f, leafCol, ClayOutline);
            }

            return col;
        });
    }

    // 4. Clay Banana (256x256)
    private static (int w, int h, Color32[] px) RenderClayBanana(int s)
    {
        return RenderSupersampled(s, s, 3, p =>
        {
            float wob = ClayWobble(p, 0.055f, 1.0f);
            Vector2 rp = Rotate(p, -0.35f);

            float outer = SdCircle(rp, new Vector2(-18f, 30f), 108f);
            float inner = SdCircle(rp, new Vector2(-38f, 68f), 86f);
            float banana = Mathf.Max(outer, -inner);
            banana = SmoothMin(banana, Mathf.Max(outer, -inner + 4f), 4f);
            float bounds = SdEllipse(rp, new Vector2(0f, -6f), 96f, 78f);
            banana = Mathf.Max(banana, bounds) + wob * 0.7f;

            Color col = Color.clear;
            if (banana < 12f)
            {
                Color bCol = ShadeMatteClay(p, new Vector2(-24f, 22f), 105f,
                    Hex("#FFE85E"), Hex("#F2C229"), Hex("#C48D12"), banana, new Vector2(6f, -12f));

                // Sculpted clay longitudinal facet ridge along the crescent
                float ridgeDist = Mathf.Abs(SdCircle(rp, new Vector2(-28f, 51f), 93f));
                float ridgeFacet = 1f - Smoothstep(0f, 9f, ridgeDist);
                bCol = Color.Lerp(bCol, Hex("#FFF294"), ridgeFacet * 0.34f);
                float crease = 1f - Smoothstep(0f, 2.2f, ridgeDist - 5f);
                bCol = Color.Lerp(bCol, Hex("#B8800E"), crease * 0.22f);

                // Pinched cocoa-brown clay tips
                float tipLeft = SdCircle(rp, new Vector2(-84f, -26f), 16.5f);
                float tipRight = SdCircle(rp, new Vector2(78f, 44f), 17.5f);
                Color cocoa = ShadeMatteClay(p, new Vector2(-50f, 10f), 90f, Hex("#7D5338"), Hex("#5E3B24"), Hex("#402615"), banana, Vector2.zero);
                bCol = DrawFill(bCol, tipLeft, cocoa, 1.5f);
                bCol = DrawFill(bCol, tipRight, cocoa, 1.5f);

                col = DrawOutlined(col, banana, 8.2f, bCol, ClayOutline);
            }

            float stem = SdCapsule(rp, new Vector2(74f, 46f), new Vector2(92f, 64f), 7.2f) + wob * 0.3f;
            if (stem < 10f)
            {
                Color stemCol = ShadeMatteClay(p, new Vector2(56f, 80f), 30f, Hex("#85593D"), Hex("#613D26"), Hex("#422716"), stem, Vector2.zero);
                col = DrawOutlined(col, stem, 6.2f, stemCol, ClayOutline);
            }

            return col;
        });
    }

    // 5. Clay Orange (256x256)
    private static (int w, int h, Color32[] px) RenderClayOrange(int s)
    {
        Vector2[] pores =
        {
            new Vector2(34f, -26f), new Vector2(50f, -8f), new Vector2(20f, -46f),
            new Vector2(44f, -40f), new Vector2(12f, -24f), new Vector2(58f, -26f),
            new Vector2(-40f, -44f), new Vector2(-22f, -56f), new Vector2(2f, -58f),
            new Vector2(28f, 6f), new Vector2(-52f, -22f)
        };

        return RenderSupersampled(s, s, 3, p =>
        {
            Color col = Color.clear;
            float wob = ClayWobble(p, 0.055f, 1.05f);
            float body = SdCircle(p, new Vector2(0f, -10f), 84f) + wob;

            if (body < 12f)
            {
                Color oCol = ShadeMatteClay(p, new Vector2(-32f, 24f), 90f,
                    Hex("#FFA63B"), Hex("#F0761D"), Hex("#B5480A"), body, new Vector2(-18f, -4f));

                // Toothpick-poked clay dimple pores with tiny bottom rim light
                for (int i = 0; i < pores.Length; i++)
                {
                    float dp = SdCircle(p, pores[i], 3.8f);
                    float dpRim = SdCircle(p, pores[i] + new Vector2(1.1f, -1.2f), 3.8f);
                    oCol = DrawFill(oCol, dpRim, Hex("#FFB961", 0.45f), 1.2f);
                    oCol = DrawFill(oCol, dp, Hex("#963706", 0.65f), 1.2f);
                }

                col = DrawOutlined(col, body, 8.2f, oCol, ClayOutline);
            }

            // Sculpted clay stem, calyx & leaf
            float stem = SdCapsule(p, new Vector2(0f, 68f), new Vector2(-4f, 94f), 5.8f);
            Color darkGreen = Hex("#3D7A33");
            col = DrawOutlined(col, stem, 5.6f, darkGreen, ClayOutline);

            Vector2 lp = Rotate(p - new Vector2(26f, 84f), 0.32f);
            float leaf = SdEllipse(lp, Vector2.zero, 28f, 13.5f) + wob * 0.3f;
            if (leaf < 10f)
            {
                Color lCol = ShadeMatteClay(p, new Vector2(16f, 90f), 30f, Hex("#8CD96C"), Hex("#58AB46"), darkGreen, leaf, Vector2.zero);
                float vein = SdCapsule(lp, new Vector2(-18f, 0f), new Vector2(18f, 0f), 1.5f);
                lCol = DrawFill(lCol, vein, Hex("#2A5922", 0.7f), 1.0f);
                col = DrawOutlined(col, leaf, 5.6f, lCol, ClayOutline);
            }

            float calyx = SdEllipse(p, new Vector2(0f, 70f), 15f, 7.5f);
            col = DrawOutlined(col, calyx, 4.8f, Hex("#529E42"), ClayOutline);

            return col;
        });
    }

    // 6. Clay Watermelon (256x256)
    private static (int w, int h, Color32[] px) RenderClayWatermelon(int s)
    {
        return RenderSupersampled(s, s, 3, p =>
        {
            Color col = Color.clear;
            float wob = ClayWobble(p, 0.05f, 1.1f);
            float body = SdCircle(p, new Vector2(0f, -4f), 97f) + wob;

            if (body < 12f)
            {
                Color wCol = ShadeMatteClay(p, new Vector2(-36f, 34f), 104f,
                    Hex("#6AD472"), Hex("#3DA64C"), Hex("#226B30"), body, new Vector2(-24f, 12f));

                // Inlaid rolled dark-forest clay snake stripes with subtle clay groove border
                Vector2 sp = p - new Vector2(0f, -4f);
                float yNorm = Mathf.Clamp(sp.y / 97f, -0.98f, 0.98f);
                float latScale = Mathf.Sqrt(Mathf.Max(0.08f, 1f - yNorm * yNorm));
                float lon = sp.x / (97f * latScale);
                float wave = Mathf.Sin(sp.y * 0.17f + wob * 0.25f) * 0.075f;
                float stripePattern = Mathf.Sin((lon + wave) * Mathf.PI * 4.5f);
                float stripeMask = Smoothstep(0.18f, 0.42f, stripePattern);
                float grooveBorder = Smoothstep(0.05f, 0.22f, stripePattern) * (1f - stripeMask);

                Color darkClayStripe = ShadeMatteClay(p, new Vector2(-36f, 34f), 104f,
                    Hex("#2D733B"), Hex("#1B5228"), Hex("#103619"), body, new Vector2(16f, -18f));
                wCol = Color.Lerp(wCol, Hex("#1A4F26"), grooveBorder * 0.45f);
                wCol = Color.Lerp(wCol, darkClayStripe, stripeMask * 0.92f);

                col = DrawOutlined(col, body, 8.5f, wCol, ClayOutline);
            }

            float stem = SdCapsule(p, new Vector2(0f, 91f), new Vector2(10f, 108f), 6.5f);
            if (stem < 10f)
            {
                Color stemCol = ShadeMatteClay(p, new Vector2(-2f, 102f), 20f, Hex("#8C5F41"), Hex("#69432B"), Hex("#472B1A"), stem, Vector2.zero);
                col = DrawOutlined(col, stem, 5.2f, stemCol, ClayOutline);
            }

            return col;
        });
    }

    // 7. Clay Strawberry (256x256)
    private static (int w, int h, Color32[] px) RenderClayStrawberry(int s)
    {
        Vector2[] seeds =
        {
            new Vector2(-36f, 22f), new Vector2(0f, 26f), new Vector2(36f, 22f),
            new Vector2(-46f, -6f), new Vector2(-16f, -2f), new Vector2(16f, -2f), new Vector2(46f, -6f),
            new Vector2(-30f, -34f), new Vector2(0f, -32f), new Vector2(30f, -34f),
            new Vector2(-14f, -60f), new Vector2(14f, -60f)
        };
        float[] crownAngles = { -1.1f, -0.55f, 0f, 0.55f, 1.1f };

        return RenderSupersampled(s, s, 3, p =>
        {
            Color col = Color.clear;
            float wob = ClayWobble(p, 0.055f, 1.0f);

            float shoulderL = SdCircle(p, new Vector2(-28f, 18f), 50f);
            float shoulderR = SdCircle(p, new Vector2(28f, 18f), 50f);
            float midFill = SdCircle(p, new Vector2(0f, -18f), 56f);
            float tip = SdCircle(p, new Vector2(0f, -54f), 32f);
            float body = SmoothMin(SmoothMin(shoulderL, shoulderR, 18f), SmoothMin(midFill, tip, 22f), 20f) + wob;

            if (body < 12f)
            {
                Color sCol = ShadeMatteClay(p, new Vector2(-28f, 22f), 90f,
                    Hex("#FF5E78"), Hex("#E32D4F"), Hex("#9E1733"), body, new Vector2(-14f, -6f));

                // Pressed clay dimples + tiny sculpted ochre clay seed pellets
                for (int i = 0; i < seeds.Length; i++)
                {
                    float dimple = SdEllipse(p, seeds[i], 6.0f, 8.6f);
                    sCol = DrawFill(sCol, dimple, Hex("#7D1027", 0.55f), 1.4f);
                    float pellet = SdEllipse(p, seeds[i] + new Vector2(-0.4f, 0.5f), 4.2f, 6.6f);
                    Color pelletCol = Color.Lerp(Hex("#D9A126"), Hex("#FFE373"), Smoothstep(-4f, 4f, p.y - seeds[i].y));
                    sCol = DrawFill(sCol, pellet, pelletCol, 1.0f);
                }

                col = DrawOutlined(col, body, 8.2f, sCol, ClayOutline);
            }

            // 5-petal pinched clay crown
            float crown = 999f;
            for (int i = 0; i < crownAngles.Length; i++)
            {
                Vector2 lp = Rotate(p - new Vector2(0f, 66f), crownAngles[i]);
                crown = Mathf.Min(crown, SdEllipse(lp, new Vector2(0f, 16f), 12.5f, 28f));
            }
            crown = SmoothMin(crown, SdEllipse(p, new Vector2(0f, 66f), 33f, 14.5f), 6f) + wob * 0.35f;
            if (crown < 10f)
            {
                Color cCol = ShadeMatteClay(p, new Vector2(-14f, 82f), 46f, Hex("#8CD96C"), Hex("#56A844"), Hex("#36732B"), crown, Vector2.zero);
                col = DrawOutlined(col, crown, 6.5f, cCol, ClayOutline);
            }

            return col;
        });
    }

    // 8. Clay GoldenStarfruit (256x256)
    private static (int w, int h, Color32[] px) RenderClayStarfruit(int s)
    {
        Color clayGoldOutline = Hex("#3B2514");
        return RenderSupersampled(s, s, 3, p =>
        {
            Color col = Color.clear;
            float r = p.magnitude;

            // Warm soft matte golden aura so Starfruit reads instantly as high-value bonus
            float aura = 1f - Smoothstep(44f, 120f, r);
            if (aura > 0.001f)
                col = BlendOver(col, Hex("#FFE066", aura * 0.34f));

            float wob = ClayWobble(p, 0.055f, 0.9f);
            float angle = Mathf.Atan2(p.y, p.x) - Mathf.PI * 0.5f;
            float starWave = Mathf.Cos(angle * 5f);
            float targetRadius = Mathf.Lerp(47f, 94f, starWave * 0.5f + 0.5f);
            float sdStar = (r - targetRadius) * 0.82f + wob;

            if (sdStar < 12f)
            {
                Color stCol = ShadeMatteClay(p, new Vector2(-24f, 26f), 96f,
                    Hex("#FFF078"), Hex("#F7C12B"), Hex("#C7820E"), sdStar, Vector2.zero);

                // Sculpted clay ridge lines radiating into the 5 plump tips
                float ridge = 1f - Smoothstep(0f, 0.22f, Mathf.Abs(Mathf.Sin(angle * 2.5f)));
                float centerFade = Smoothstep(16f, 36f, r) * (1f - Smoothstep(72f, 92f, r));
                stCol = Color.Lerp(stCol, Hex("#FFF7AD"), ridge * centerFade * 0.42f);

                // Cute pressed coral-terracotta & cream clay medallion button in center
                float centerButton = SdCircle(p, Vector2.zero, 20f);
                Color btnCol = ShadeMatteClay(p, new Vector2(-6f, 8f), 22f, Hex("#FFF7CC"), Hex("#FFD95E"), Hex("#DBA01C"), centerButton, Vector2.zero);
                stCol = DrawOutlined(stCol, centerButton, 2.5f, btnCol, Hex("#B5740C", 0.55f), 1.0f);

                col = DrawOutlined(col, sdStar, 7.8f, stCol, clayGoldOutline);
            }

            return col;
        });
    }

    // 9. Clay Bomb (256x256) — Matte charcoal clay bomb + bright coral/red & yellow clay hazard strap + sculpted clay spark
    private static (int w, int h, Color32[] px) RenderClayBomb(int s)
    {
        Color bombOutline = Hex("#0E1214");
        return RenderSupersampled(s, s, 3, p =>
        {
            Color col = Color.clear;
            float wob = ClayWobble(p, 0.055f, 0.9f);

            // Soft subtle red danger glow around bomb so dark charcoal pops 100% on #3C4B52
            float dCenter = (p - new Vector2(0f, -18f)).magnitude;
            float dangerHalo = 1f - Smoothstep(74f, 106f, dCenter);
            if (dangerHalo > 0.001f)
                col = BlendOver(col, Hex("#FF4A38", dangerHalo * 0.24f));

            // Twisted terracotta/hemp clay fuse rope
            float fuseA = SdCapsule(p, new Vector2(0f, 68f), new Vector2(22f, 92f), 5.8f);
            float fuseB = SdCapsule(p, new Vector2(22f, 92f), new Vector2(52f, 94f), 5.2f);
            float fuse = SmoothMin(fuseA, fuseB, 6f) + wob * 0.25f;
            if (fuse < 10f)
            {
                float twist = Mathf.Sin((p.x + p.y) * 0.5f) * 0.5f + 0.5f;
                Color fuseCol = Color.Lerp(Hex("#8F6544"), Hex("#CCA076"), twist);
                col = DrawOutlined(col, fuse, 4.8f, fuseCol, bombOutline);
            }

            // Sculpted clay fuse collar
            float cap = SdRoundedBox(p, new Vector2(0f, 56f), new Vector2(23f, 14f), 7f) + wob * 0.3f;
            if (cap < 10f)
            {
                Color capCol = ShadeMatteClay(p, new Vector2(-10f, 64f), 28f, Hex("#52626B"), Hex("#364247"), Hex("#1E2629"), cap, Vector2.zero);
                col = DrawOutlined(col, cap, 6.5f, capCol, bombOutline);
            }

            // Main matte charcoal-black clay sphere
            float body = SdCircle(p, new Vector2(0f, -18f), 78f) + wob;
            if (body < 12f)
            {
                Color bCol = ShadeMatteClay(p, new Vector2(-28f, 14f), 86f,
                    Hex("#47565E"), Hex("#252E33"), Hex("#13181B"), body, new Vector2(-16f, -8f));

                // Sculpted clay hazard chevron belt (#FF3B30 / #FF6B4A + #FFD43B) pressed onto equator
                float bandY = p.y + 18f;
                float sdBand = Mathf.Abs(bandY) - 14.5f;
                if (sdBand < 3f)
                {
                    float chevron = Mathf.Repeat(p.x + Mathf.Abs(bandY) * 0.75f + 200f, 28f);
                    bool isYellow = chevron < 10.5f;
                    Color strapLight = isYellow ? Hex("#FFE869") : Hex("#FF6B4A");
                    Color strapMid = isYellow ? Hex("#F5C425") : Hex("#E62E2D");
                    Color strapDark = isYellow ? Hex("#BA8B0E") : Hex("#9E171A");
                    Color strapCol = ShadeMatteClay(p, new Vector2(-28f, -8f), 86f, strapLight, strapMid, strapDark, body, Vector2.zero);
                    bCol = DrawOutlined(bCol, sdBand, 2.6f, strapCol, Hex("#101417", 0.85f), 1.0f);
                }

                // Warm clay danger rim-light around outer edge for crisp separation
                float rimMask = Smoothstep(-10f, -1.5f, body);
                bCol = Color.Lerp(bCol, Hex("#FF6B4A"), rimMask * 0.25f);

                col = DrawOutlined(col, body, 8.2f, bCol, bombOutline);
            }

            // Sculpted clay burst spark at (58, 94)
            Vector2 sp = p - new Vector2(58f, 94f);
            float sr = sp.magnitude;
            float sparkGlow = 1f - Smoothstep(6f, 44f, sr);
            if (sparkGlow > 0.001f)
                col = BlendOver(col, Hex("#FF6B4A", sparkGlow * 0.55f));

            float sAngle = Mathf.Atan2(sp.y, sp.x);
            float rays = Mathf.Cos(sAngle * 6f) * 0.5f + 0.5f;
            float outerSparkR = Mathf.Lerp(13f, 31f, rays);
            float innerSparkR = Mathf.Lerp(8f, 18f, rays);
            col = DrawOutlined(col, sr - outerSparkR, 3.0f, Hex("#FF5533"), bombOutline, 1.2f);
            col = DrawFill(col, sr - innerSparkR, Hex("#FFE047"), 1.2f);
            col = DrawFill(col, sr - 7.5f, Hex("#FFFBE8"), 1.2f);

            return col;
        });
    }

    // 10. Clay HeartPickup (256x256)
    private static (int w, int h, Color32[] px) RenderClayHeart(int s)
    {
        return RenderSupersampled(s, s, 3, p =>
        {
            Color col = Color.clear;
            Vector2 hp = new Vector2(p.x, p.y + 12f);
            float wob = ClayWobble(p, 0.055f, 0.9f);

            float sdOuter = SdHeart(hp, 118f) + wob;
            float aura = 1f - Smoothstep(0f, 26f, sdOuter);
            if (aura > 0.001f)
                col = BlendOver(col, Hex("#FF6B4A", aura * 0.28f));

            if (sdOuter < 12f)
            {
                // Outer warm bisque-gold clay cookie/frame layer
                Color rimClay = ShadeMatteClay(p, new Vector2(-34f, 34f), 115f,
                    Hex("#FFE89E"), Hex("#F2C65A"), Hex("#BF8E2C"), sdOuter, new Vector2(20f, 10f));
                col = DrawOutlined(col, sdOuter, 8.5f, rimClay, ClayOutline);

                // Inner plump coral-rose sculpted clay heart
                float sdInner = SdHeart(new Vector2(hp.x, hp.y - 2f), 94f) + wob * 0.7f;
                if (sdInner < 6f)
                {
                    Color innerClay = ShadeMatteClay(p, new Vector2(-28f, 28f), 92f,
                        Hex("#FF7578"), Hex("#F24455"), Hex("#B32034"), sdInner, new Vector2(-18f, 12f));
                    col = DrawOutlined(col, sdInner, 3.2f, innerClay, Hex("#8C1928", 0.65f), 1.1f);
                }
            }

            return col;
        });
    }

    // =========================================================================
    // STARLIGHT JELLY HELPERS (Translucent Cosmic Crystal Jelly & Planets)
    // =========================================================================
    private static readonly Color JellyOutline = Hex("#10132B");

    private static Color ShadeStarlightJelly(Vector2 p, Vector2 lightCenter, float radius, Color topJelly, Color midJelly, Color deepJelly, Color rimGlowCol, float sdBody, Vector2[] bubbles)
    {
        // Translucent jelly gradient with glowing subsurface core
        float dLight = Mathf.Clamp01(1f - (p - lightCenter).magnitude / (radius * 1.55f));
        Color c = Color.Lerp(deepJelly, midJelly, Smoothstep(0.05f, 0.52f, dLight));
        c = Color.Lerp(c, topJelly, Smoothstep(0.45f, 0.96f, dLight));

        // Luminous inner core glow
        float coreMask = Smoothstep(-4f, -radius * 0.55f, sdBody);
        c = Color.Lerp(c, Color.Lerp(topJelly, Color.white, 0.32f), coreMask * 0.28f);

        // Fresnel crystal refraction rim-glow along bottom-right edge!
        float edgeRing = Smoothstep(-22f, -3f, sdBody) * (1f - Smoothstep(-3f, 0f, sdBody));
        float brDir = Mathf.Clamp01(Vector2.Dot(p.normalized, new Vector2(0.62f, -0.78f)) * 0.5f + 0.5f);
        c = Color.Lerp(c, rimGlowCol, edgeRing * Mathf.Lerp(0.28f, 0.78f, brDir));

        // Subtle crystalline facet bands inside jelly
        float facetAngle = Mathf.Atan2(p.y - lightCenter.y * 0.2f, p.x - lightCenter.x * 0.2f);
        float facet = Mathf.Sin(facetAngle * 6f + p.magnitude * 0.04f) * 0.5f + 0.5f;
        c = Color.Lerp(c, Color.white, facet * coreMask * 0.06f);

        // Suspended starlight bubbles & mini 4-point twinkle inside jelly
        if (bubbles != null)
        {
            for (int i = 0; i < bubbles.Length; i++)
            {
                float rBub = (i % 2 == 0) ? 4.2f : 2.8f;
                float db = SdCircle(p, bubbles[i], rBub);
                c = DrawFill(c, db, new Color(1f, 0.96f, 0.80f, 0.55f), 1.2f);
            }
        }

        // Crisp curved glass specular crescent + secondary jelly droplet dot on top-left
        Vector2 hp = Rotate(p - lightCenter, -0.52f);
        float specArc = SdEllipse(hp, Vector2.zero, radius * 0.14f, radius * 0.32f);
        float specDot = SdCircle(hp, new Vector2(-radius * 0.04f, -radius * 0.44f), radius * 0.075f);
        c = DrawFill(c, specArc, new Color(1f, 0.99f, 1f, 0.82f), 1.6f);
        c = DrawFill(c, specDot, new Color(1f, 0.98f, 1f, 0.72f), 1.4f);

        c.a = 1f;
        return c;
    }

    // 11. Bg_StarlightJelly (1080x1920) — Soothing #1B1F3B cosmic indigo night + #2C325C soft nebula waves
    private static (int w, int h, Color32[] px) RenderJellyBg(int w, int h)
    {
        Color skyDeep = Hex("#161A33");
        Color skyBase = Hex("#1B1F3B");
        Color nebulaIndigo = Hex("#2C325C");
        Color nebulaPlum = Hex("#29234F");
        Color horizonDark = Hex("#121529");
        Color horizonMid = Hex("#1F2447");
        Color horizonRim = Hex("#353D73");

        // Pre-placed calm, non-distracting soft distant starlight positions (away from corners, low alpha)
        Vector2[] softStars =
        {
            new Vector2(-340f, 640f), new Vector2(290f, 710f), new Vector2(-120f, 480f),
            new Vector2(360f, 340f), new Vector2(-390f, 210f), new Vector2(140f, 160f),
            new Vector2(-240f, -110f), new Vector2(320f, -190f), new Vector2(-80f, -340f),
            new Vector2(210f, 520f), new Vector2(-280f, 410f), new Vector2(40f, -40f)
        };

        return RenderSupersampled(w, h, 2, p =>
        {
            float u = (p.x + w * 0.5f) / w;
            float v = (p.y + h * 0.5f) / h;

            // 60% #1B1F3B calm cosmic indigo base
            Color col = Color.Lerp(nebulaIndigo * 0.78f, skyBase, Smoothstep(0.08f, 0.55f, v));
            col = Color.Lerp(col, skyDeep, Smoothstep(0.65f, 1.0f, v));

            // 30% #2C325C silky diagonal aurora / nebula clouds (wide, low-contrast, zero jagged edges)
            float wave1 = Mathf.Sin(u * 3.4f + v * 2.2f + Fbm(new Vector2(u * 2.2f, v * 2.0f)) * 2.4f) * 0.5f + 0.5f;
            float wave2 = Mathf.Sin(u * 2.6f - v * 3.1f + 1.7f) * 0.5f + 0.5f;
            float midZone = Smoothstep(0.12f, 0.35f, v) * (1f - Smoothstep(0.75f, 0.96f, v));
            col = Color.Lerp(col, nebulaIndigo, Smoothstep(0.28f, 0.82f, wave1) * midZone * 0.62f);
            col = Color.Lerp(col, nebulaPlum, Smoothstep(0.38f, 0.88f, wave2) * midZone * 0.35f);

            // Subtle translucent planetary ring arcs far in background (~5% contrast, super dreamy)
            Vector2 ringP = Rotate(p - new Vector2(0f, 60f), -0.24f);
            float ringEllipse = Mathf.Abs(SdEllipse(ringP, Vector2.zero, 430f, 155f));
            float ringMask = (1f - Smoothstep(0f, 18f, ringEllipse)) * (1f - Smoothstep(0.32f, 0.48f, Mathf.Abs(u - 0.5f)));
            col = Color.Lerp(col, Hex("#363E70"), ringMask * 0.25f);

            // Faint distant jelly-planet silhouette high in background
            float farMoon = SdCircle(p, new Vector2(-250f, 430f), 78f);
            if (farMoon < 4f)
            {
                Color moonCol = Color.Lerp(Hex("#24294F"), Hex("#32396B"), Smoothstep(-60f, 60f, p.y - 430f));
                col = DrawFill(col, farMoon, new Color(moonCol.r, moonCol.g, moonCol.b, 0.45f), 3.0f);
            }

            // Gentle soft distant stardust (capped low alpha so GoldenStarfruit pops 100%!)
            for (int i = 0; i < softStars.Length; i++)
            {
                float rStar = (i % 3 == 0) ? 7.5f : 4.5f;
                float sdS = (i % 3 == 0) ? SdStar4(p, softStars[i], rStar, 0.42f) : SdCircle(p, softStars[i], 3.0f);
                Color sc = (i % 4 == 0) ? Hex("#8E7CC3", 0.22f) : Hex("#7382C7", 0.24f);
                col = DrawFill(col, sdS, sc, 1.8f);
            }

            // Smooth rounded cosmic crystal-planet horizon at bottom (y < -690)
            float curveY = -715f + Mathf.Cos(p.x / 560f) * 52f;
            // Soft crystalcloud cushions along horizon
            float cloudL = SdCircle(p, new Vector2(-390f, curveY + 12f), 95f);
            float cloudR = SdCircle(p, new Vector2(395f, curveY + 8f), 105f);
            float clouds = Mathf.Min(cloudL, cloudR);
            col = DrawFill(col, clouds, Hex("#23284D", 0.55f), 4.0f);

            if (p.y < curveY + 16f)
            {
                float hMask = 1f - Smoothstep(curveY - 2f, curveY + 2f, p.y);
                Color ground = Color.Lerp(horizonDark, horizonMid, Smoothstep(-960f, curveY, p.y));
                // Soft glowing crystal rim along planet curve
                float rim = 1f - Smoothstep(0f, 10f, Mathf.Abs(p.y - curveY));
                col = Color.Lerp(col, ground, hMask);
                col = Color.Lerp(col, horizonRim, rim * 0.55f);
            }

            col.a = 1f;
            return col;
        });
    }

    // 12. Basket_StarlightJelly (512x280) — 2D straight-on flat view, translucent crystal/frosted glass basket
    private static (int w, int h, Color32[] px) RenderJellyBasket(int w, int h)
    {
        Color crystalIndigo = Hex("#2C325C");
        Color crystalViolet = Hex("#4B5596");
        Color crystalIce = Hex("#A3B8FF");
        Color jellyPink = Hex("#FF5EA8");
        Color starGold = Hex("#FFE066");

        return RenderSupersampled(w, h, 3, p =>
        {
            Color col = Color.clear;

            // Exact 2x BasketBack silhouette match (NO back oval, NO lid!)
            Vector2 bodyP = new Vector2(p.x, p.y + 16f);
            float sdOuterBody = SdTrapezoid(bodyP, 156f, 216f, 92f) - 14f;
            float sdInnerWindow = SdTrapezoid(new Vector2(p.x, p.y + 15f), 124f, 182f, 68f) - 8f;

            if (sdOuterBody < 12f)
            {
                // Translucent cosmic crystal-glass front window (clear visibility of caught fruits inside!)
                if (sdInnerWindow < 2f)
                {
                    // Soft iridescent frosted crystal glass pane (alpha ~ 0.26)
                    float glassGrad = Mathf.Clamp01((p.y + 60f) / 130f);
                    Color paneCol = Color.Lerp(Hex("#5C6BC0"), Hex("#9EC5FF"), glassGrad);
                    paneCol = Color.Lerp(paneCol, jellyPink, Mathf.Clamp01((p.x + 180f) / 360f) * 0.25f);
                    paneCol.a = 0.26f;
                    col = DrawFill(col, sdInnerWindow, paneCol, 1.5f);

                    // Delicate glowing crystal diamond lattice ribs across glass (alpha ~ 0.68)
                    Vector2 rp1 = Rotate(p, 0.65f);
                    Vector2 rp2 = Rotate(p, -0.65f);
                    float pitch = 46f;
                    float rib1 = Mathf.Abs(Mathf.Repeat(rp1.x + 400f, pitch) - pitch * 0.5f) - 3.6f;
                    float rib2 = Mathf.Abs(Mathf.Repeat(rp2.x + 400f, pitch) - pitch * 0.5f) - 3.6f;
                    float ribs = Mathf.Max(Mathf.Min(rib1, rib2), sdInnerWindow);

                    Color ribCol = Color.Lerp(crystalIce, Hex("#FFD1EB"), Smoothstep(-60f, 60f, p.y));
                    ribCol.a = 0.70f;
                    col = DrawOutlined(col, ribs, 1.8f, ribCol, Hex("#20264A", 0.55f), 1.0f);

                    // Diagonal crisp glass sheen streaks
                    float sheen1 = Mathf.Max(Mathf.Abs((p.x * 0.72f - p.y * 0.68f) + 65f) - 11f, sdInnerWindow);
                    float sheen2 = Mathf.Max(Mathf.Abs((p.x * 0.72f - p.y * 0.68f) + 40f) - 4f, sdInnerWindow);
                    col = DrawFill(col, sheen1, new Color(1f, 1f, 1f, 0.20f), 1.5f);
                    col = DrawFill(col, sheen2, new Color(1f, 1f, 1f, 0.24f), 1.5f);

                    // Tiny golden starlight sparkles embedded in crystal glass
                    float spkL = SdStar4(p, new Vector2(-88f, 12f), 9f, 0.38f);
                    float spkR = SdStar4(p, new Vector2(94f, -18f), 8f, 0.38f);
                    col = DrawFill(col, spkL, new Color(1f, 0.92f, 0.55f, 0.78f), 1.0f);
                    col = DrawFill(col, spkR, new Color(1f, 0.80f, 0.92f, 0.75f), 1.0f);
                }

                // Faceted crystal side pillars & base frame
                float sdFrameRing = Mathf.Max(sdOuterBody, -sdInnerWindow);
                float frameGrad = Mathf.Clamp01((p.y + 95f) / 170f);
                Color frameCol = Color.Lerp(crystalIndigo, crystalViolet, frameGrad);
                // Prismatic pink crystal bevel inlays on left & right side pillars
                float sideInlay = Mathf.Max(sdFrameRing + 5f, -(Mathf.Abs(p.x) - 148f));
                sideInlay = Mathf.Max(sideInlay, Mathf.Abs(p.y + 22f) - 42f);
                frameCol = DrawFill(frameCol, sideInlay, Hex("#FF5EA8", 0.85f), 1.5f);
                // Starlight gold corner accents at base
                float cornerGem = SdCircle(new Vector2(Mathf.Abs(p.x) - 140f, p.y + 84f), Vector2.zero, 7.5f);
                frameCol = DrawFill(frameCol, cornerGem, starGold, 1.2f);

                col = DrawOutlined(col, sdFrameRing, 9.5f, frameCol, JellyOutline, 1.1f);
            }

            // Top straight horizontal prismatic crystal rim (NO back oval, NO lid!)
            float sdRim = SdRoundedBox(p, new Vector2(0f, 76f), new Vector2(232f, 25f), 22f);
            if (sdRim < 12f)
            {
                float rimY = Mathf.Clamp01((p.y - 51f) / 50f);
                Color rimCol = Color.Lerp(Hex("#3B4582"), Hex("#7A93FF"), Smoothstep(0f, 0.65f, rimY));
                rimCol = Color.Lerp(rimCol, Hex("#C7D9FF"), Smoothstep(0.65f, 1.0f, rimY));

                // Prismatic #FF5EA8 & #FFE066 crystal facets near left & right ends of rim
                float endBand = Mathf.Abs(Mathf.Abs(p.x) - 168f);
                float pinkStripe = 1f - Smoothstep(10f, 13f, Mathf.Abs(Mathf.Abs(p.x) + p.y * 0.35f - 190f));
                float goldStripe = 1f - Smoothstep(6f, 8.5f, Mathf.Abs(Mathf.Abs(p.x) + p.y * 0.35f - 164f));
                rimCol = Color.Lerp(rimCol, jellyPink, pinkStripe * 0.90f);
                rimCol = Color.Lerp(rimCol, starGold, goldStripe * 0.92f);

                // Crisp white crystal specular bar across top rim
                float specBar = SdCapsule(p, new Vector2(-202f, 88f), new Vector2(202f, 88f), 4.0f);
                rimCol = DrawFill(rimCol, specBar, new Color(1f, 1f, 1f, 0.78f), 1.5f);

                col = DrawOutlined(col, sdRim, 9.5f, rimCol, JellyOutline, 1.1f);
            }

            // Glowing #FFE066 4-point star crystal gem set in center of top rim
            float sdGemMount = SdCircle(p, new Vector2(0f, 75f), 21f);
            if (sdGemMount < 10f)
            {
                Color mountCol = Color.Lerp(Hex("#2C325C"), Hex("#FF5EA8"), Smoothstep(56f, 94f, p.y));
                col = DrawOutlined(col, sdGemMount, 6.0f, mountCol, JellyOutline, 1.0f);
                float sdStar = SdStar4(p, new Vector2(0f, 75f), 13.5f, 0.42f);
                col = DrawFill(col, sdStar, starGold, 1.0f);
                col = DrawFill(col, SdCircle(p, new Vector2(0f, 75f), 4.2f), Color.white, 1.0f);
            }

            return col;
        });
    }

    // 13. Starlight Jelly Apple (256x256)
    private static (int w, int h, Color32[] px) RenderJellyApple(int s)
    {
        Vector2[] bubbles = { new Vector2(26f, -24f), new Vector2(38f, 6f), new Vector2(-12f, -44f), new Vector2(12f, 18f) };
        return RenderSupersampled(s, s, 3, p =>
        {
            Color col = Color.clear;
            float leftLobe = SdEllipse(p, new Vector2(-28f, -10f), 62f, 76f);
            float rightLobe = SdEllipse(p, new Vector2(28f, -10f), 62f, 76f);
            float body = SmoothMin(leftLobe, rightLobe, 22f) + Mathf.Max(0f, -p.y - 20f) * 0.08f;

            // Soft ruby-pink bioluminescent halo
            float halo = 1f - Smoothstep(0f, 22f, body);
            if (halo > 0.001f) col = BlendOver(col, Hex("#FF4D88", halo * 0.25f));

            if (body < 10f)
            {
                Color aCol = ShadeStarlightJelly(p, new Vector2(-36f, 24f), 90f,
                    Hex("#FF5E8E"), Hex("#E61E50"), Hex("#7D0B33"), Hex("#FFB3D9"), body, bubbles);
                float spk = SdStar4(p, new Vector2(30f, 22f), 9f, 0.38f);
                aCol = DrawFill(aCol, spk, Hex("#FFE066", 0.85f), 1.0f);
                col = DrawOutlined(col, body, 8.0f, aCol, JellyOutline);
            }

            float stem = SdCapsule(p, new Vector2(0f, 54f), new Vector2(10f, 92f), 6.5f);
            col = DrawOutlined(col, stem, 5.8f, Hex("#9A7BFF"), JellyOutline);

            Vector2 lp = Rotate(p - new Vector2(36f, 78f), 0.45f);
            float leaf = SdEllipse(lp, Vector2.zero, 30f, 15f);
            if (leaf < 9f)
            {
                Color lCol = Color.Lerp(Hex("#1BB896"), Hex("#78FFE0"), Smoothstep(-14f, 14f, lp.y));
                lCol = DrawFill(lCol, SdEllipse(lp, new Vector2(-6f, 4f), 12f, 4f), new Color(1f, 1f, 1f, 0.65f), 1.2f);
                col = DrawOutlined(col, leaf, 5.8f, lCol, JellyOutline);
            }

            return col;
        });
    }

    // 14. Starlight Jelly Banana (256x256)
    private static (int w, int h, Color32[] px) RenderJellyBanana(int s)
    {
        Vector2[] bubbles = { new Vector2(-10f, -18f), new Vector2(22f, 2f), new Vector2(-38f, -28f) };
        return RenderSupersampled(s, s, 3, p =>
        {
            Color col = Color.clear;
            Vector2 rp = Rotate(p, -0.35f);
            float outer = SdCircle(rp, new Vector2(-18f, 30f), 108f);
            float inner = SdCircle(rp, new Vector2(-38f, 68f), 86f);
            float banana = SmoothMin(Mathf.Max(outer, -inner), Mathf.Max(outer, -inner + 4f), 4f);
            banana = Mathf.Max(banana, SdEllipse(rp, new Vector2(0f, -6f), 96f, 78f));

            float halo = 1f - Smoothstep(0f, 22f, banana);
            if (halo > 0.001f) col = BlendOver(col, Hex("#FFE066", halo * 0.28f));

            if (banana < 10f)
            {
                Color bCol = ShadeStarlightJelly(p, new Vector2(-22f, 16f), 98f,
                    Hex("#FFF58C"), Hex("#FFD230"), Hex("#CC7A0A"), Hex("#FFF7BA"), banana, bubbles);

                // Luminous crystal ridge along crescent
                float gloss = Mathf.Abs(SdCircle(rp, new Vector2(-28f, 52f), 92f));
                float glossMask = (1f - Smoothstep(1.5f, 6.5f, gloss)) * (1f - Smoothstep(62f, 80f, Mathf.Abs(rp.x)));
                bCol = Color.Lerp(bCol, Color.white, glossMask * 0.72f);

                // Cosmic crystal magenta-violet tips
                bCol = DrawFill(bCol, SdCircle(rp, new Vector2(-84f, -26f), 16f), Hex("#B84DFF"), 1.5f);
                bCol = DrawFill(bCol, SdCircle(rp, new Vector2(78f, 44f), 17f), Hex("#B84DFF"), 1.5f);

                float spk = SdStar4(p, new Vector2(8f, -10f), 8.5f, 0.38f);
                bCol = DrawFill(bCol, spk, Color.white, 1.0f);

                col = DrawOutlined(col, banana, 8.0f, bCol, JellyOutline);
            }

            float stem = SdCapsule(rp, new Vector2(74f, 46f), new Vector2(92f, 64f), 7f);
            col = DrawOutlined(col, stem, 5.8f, Hex("#FF5EA8"), JellyOutline);

            return col;
        });
    }

    // 15. Starlight Jelly Orange (256x256) — Glowing tangerine jelly planet with subtle golden starlight ring band
    private static (int w, int h, Color32[] px) RenderJellyOrange(int s)
    {
        Vector2[] bubbles = { new Vector2(30f, -32f), new Vector2(46f, -10f), new Vector2(-22f, -48f), new Vector2(12f, -52f) };
        return RenderSupersampled(s, s, 3, p =>
        {
            Color col = Color.clear;
            float body = SdCircle(p, new Vector2(0f, -10f), 84f);

            float halo = 1f - Smoothstep(0f, 22f, body);
            if (halo > 0.001f) col = BlendOver(col, Hex("#FF9A3D", halo * 0.26f));

            if (body < 10f)
            {
                Color oCol = ShadeStarlightJelly(p, new Vector2(-32f, 22f), 88f,
                    Hex("#FFC247"), Hex("#FF7714"), Hex("#A82E05"), Hex("#FFE066"), body, bubbles);

                // Subtle planetary nebula swirl band across citrus sphere
                Vector2 rp = Rotate(p - new Vector2(0f, -10f), -0.22f);
                float swirl = Mathf.Abs(rp.y + Mathf.Sin(rp.x * 0.045f) * 8f);
                float swirlMask = 1f - Smoothstep(4f, 16f, swirl);
                oCol = Color.Lerp(oCol, Hex("#FFE066"), swirlMask * 0.36f);

                float spk = SdStar4(p, new Vector2(34f, 18f), 9f, 0.38f);
                oCol = DrawFill(oCol, spk, Hex("#FFF6B3", 0.9f), 1.0f);

                col = DrawOutlined(col, body, 8.0f, oCol, JellyOutline);
            }

            // Crystal stem & glowing mint-cyan leaf
            float stem = SdCapsule(p, new Vector2(0f, 68f), new Vector2(-4f, 94f), 5.5f);
            col = DrawOutlined(col, stem, 5.5f, Hex("#38D9A9"), JellyOutline);

            Vector2 lp = Rotate(p - new Vector2(26f, 84f), 0.32f);
            float leaf = SdEllipse(lp, Vector2.zero, 28f, 13f);
            Color lCol = Color.Lerp(Hex("#1BB896"), Hex("#78FFE0"), Smoothstep(-12f, 12f, lp.y));
            col = DrawOutlined(col, leaf, 5.5f, lCol, JellyOutline);

            float calyx = SdEllipse(p, new Vector2(0f, 70f), 14f, 7f);
            col = DrawOutlined(col, calyx, 4.5f, Hex("#2CE6B8"), JellyOutline);

            return col;
        });
    }

    // 16. Starlight Jelly Watermelon (256x256) — Emerald-aurora jelly planet
    private static (int w, int h, Color32[] px) RenderJellyWatermelon(int s)
    {
        Vector2[] bubbles = { new Vector2(36f, -26f), new Vector2(-28f, -44f), new Vector2(20f, 34f), new Vector2(-8f, -12f) };
        return RenderSupersampled(s, s, 3, p =>
        {
            Color col = Color.clear;
            float body = SdCircle(p, new Vector2(0f, -4f), 97f);

            float halo = 1f - Smoothstep(0f, 22f, body);
            if (halo > 0.001f) col = BlendOver(col, Hex("#3DFFA2", halo * 0.24f));

            if (body < 10f)
            {
                Color wCol = ShadeStarlightJelly(p, new Vector2(-38f, 34f), 102f,
                    Hex("#6BFFAA"), Hex("#1EC96B"), Hex("#0B5E39"), Hex("#80FFE8"), body, bubbles);

                // Luminous deep-teal & neon-mint aurora meridian stripes
                Vector2 sp = p - new Vector2(0f, -4f);
                float yNorm = Mathf.Clamp(sp.y / 97f, -0.98f, 0.98f);
                float latScale = Mathf.Sqrt(Mathf.Max(0.08f, 1f - yNorm * yNorm));
                float lon = sp.x / (97f * latScale);
                float wave = Mathf.Sin(sp.y * 0.18f) * 0.075f;
                float stripePattern = Mathf.Sin((lon + wave) * Mathf.PI * 4.5f);
                float stripeMask = Smoothstep(0.20f, 0.46f, stripePattern);
                wCol = Color.Lerp(wCol, Hex("#0A3B36"), stripeMask * 0.78f);

                // Re-apply bright glass highlight on top of stripes so jelly surface gleams!
                Vector2 hp = Rotate(p - new Vector2(-42f, 34f), -0.52f);
                wCol = DrawFill(wCol, SdEllipse(hp, Vector2.zero, 13f, 31f), new Color(1f, 1f, 1f, 0.75f), 1.6f);
                wCol = DrawFill(wCol, SdStar4(p, new Vector2(40f, 26f), 9.5f, 0.38f), Hex("#FFE066", 0.85f), 1.0f);

                col = DrawOutlined(col, body, 8.2f, wCol, JellyOutline);
            }

            float stem = SdCapsule(p, new Vector2(0f, 91f), new Vector2(10f, 108f), 6f);
            col = DrawOutlined(col, stem, 5.0f, Hex("#9A7BFF"), JellyOutline);

            return col;
        });
    }

    // 17. Starlight Jelly Strawberry (256x256)
    private static (int w, int h, Color32[] px) RenderJellyStrawberry(int s)
    {
        Vector2[] seeds =
        {
            new Vector2(-36f, 22f), new Vector2(0f, 26f), new Vector2(36f, 22f),
            new Vector2(-46f, -6f), new Vector2(-16f, -2f), new Vector2(16f, -2f), new Vector2(46f, -6f),
            new Vector2(-30f, -34f), new Vector2(0f, -32f), new Vector2(30f, -34f),
            new Vector2(-14f, -60f), new Vector2(14f, -60f)
        };
        float[] crownAngles = { -1.1f, -0.55f, 0f, 0.55f, 1.1f };

        return RenderSupersampled(s, s, 3, p =>
        {
            Color col = Color.clear;
            float shoulderL = SdCircle(p, new Vector2(-28f, 18f), 50f);
            float shoulderR = SdCircle(p, new Vector2(28f, 18f), 50f);
            float midFill = SdCircle(p, new Vector2(0f, -18f), 56f);
            float tip = SdCircle(p, new Vector2(0f, -54f), 32f);
            float body = SmoothMin(SmoothMin(shoulderL, shoulderR, 18f), SmoothMin(midFill, tip, 22f), 20f);

            float halo = 1f - Smoothstep(0f, 22f, body);
            if (halo > 0.001f) col = BlendOver(col, Hex("#FF5EA8", halo * 0.28f));

            if (body < 10f)
            {
                Color sCol = ShadeStarlightJelly(p, new Vector2(-30f, 22f), 88f,
                    Hex("#FF7AB8"), Hex("#F02E7E"), Hex("#7D0E48"), Hex("#FFB3E0"), body, null);

                // Glowing #FFE066 starlight seed crystals inside the jelly berry
                for (int i = 0; i < seeds.Length; i++)
                {
                    float seedGlow = SdCircle(p, seeds[i], 7.0f);
                    sCol = DrawFill(sCol, seedGlow, Hex("#FFE066", 0.30f), 2.0f);
                    float sdSeed = (i % 3 == 0)
                        ? SdStar4(p, seeds[i], 6.5f, 0.45f)
                        : SdEllipse(p, seeds[i], 3.8f, 6.2f);
                    sCol = DrawFill(sCol, sdSeed, Hex("#FFE066"), 1.0f);
                }

                col = DrawOutlined(col, body, 8.0f, sCol, JellyOutline);
            }

            // Luminous crystal mint-aqua crown
            float crown = 999f;
            for (int i = 0; i < crownAngles.Length; i++)
            {
                Vector2 lp = Rotate(p - new Vector2(0f, 66f), crownAngles[i]);
                crown = Mathf.Min(crown, SdEllipse(lp, new Vector2(0f, 16f), 12f, 28f));
            }
            crown = SmoothMin(crown, SdEllipse(p, new Vector2(0f, 66f), 32f, 14f), 6f);
            if (crown < 9f)
            {
                Color cCol = Color.Lerp(Hex("#19B394"), Hex("#7DFFE4"), Smoothstep(54f, 94f, p.y));
                col = DrawOutlined(col, crown, 6.2f, cCol, JellyOutline);
            }

            return col;
        });
    }

    // 18. Starlight Jelly GoldenStarfruit (256x256)
    private static (int w, int h, Color32[] px) RenderJellyStarfruit(int s)
    {
        return RenderSupersampled(s, s, 3, p =>
        {
            Color col = Color.clear;
            float r = p.magnitude;

            // Radiant cosmic starlight aura (#FFE066 + subtle #FF5EA8 outer shimmer)
            float auraOuter = 1f - Smoothstep(46f, 122f, r);
            float auraInner = 1f - Smoothstep(32f, 96f, r);
            if (auraOuter > 0.001f) col = BlendOver(col, Hex("#FF5EA8", auraOuter * 0.20f));
            if (auraInner > 0.001f) col = BlendOver(col, Hex("#FFE066", auraInner * 0.42f));

            float angle = Mathf.Atan2(p.y, p.x) - Mathf.PI * 0.5f;
            float starWave = Mathf.Cos(angle * 5f);
            float targetRadius = Mathf.Lerp(46f, 94f, starWave * 0.5f + 0.5f);
            float sdStar = (r - targetRadius) * 0.82f;

            if (sdStar < 10f)
            {
                float radialT = Mathf.Clamp01(r / 92f);
                Color stCol = Color.Lerp(Color.white, Hex("#FFE066"), Smoothstep(0.02f, 0.42f, radialT));
                stCol = Color.Lerp(stCol, Hex("#FFA62B"), Smoothstep(0.52f, 0.96f, radialT));

                // Prismatic #FF5EA8 crystal edge refraction along star perimeter
                float edgeRim = Smoothstep(-18f, -2f, sdStar);
                stCol = Color.Lerp(stCol, Hex("#FF75B5"), edgeRim * 0.45f);

                // Sharp crystal facet rays pointing to each star tip
                float facet = 1f - Smoothstep(0f, 0.16f, Mathf.Abs(Mathf.Sin(angle * 2.5f)));
                stCol = Color.Lerp(stCol, Color.white, facet * (1f - radialT * 0.6f) * 0.65f);

                // Inner glowing star gem core
                float innerStar = SdStar4(p, new Vector2(-4f, 4f), 22f, 0.42f);
                stCol = DrawFill(stCol, innerStar, new Color(1f, 1f, 0.95f, 0.85f), 1.5f);

                col = DrawOutlined(col, sdStar, 7.5f, stCol, Hex("#2B193D"));
            }

            return col;
        });
    }

    // 19. Starlight Jelly Bomb (256x256) — BLACK HOLE SINGULARITY WITH VIVID RED ACCRETION RING ("Bom = hố đen viền đỏ")
    private static (int w, int h, Color32[] px) RenderJellyBomb(int s)
    {
        return RenderSupersampled(s, s, 3, p =>
        {
            Color col = Color.clear;
            Vector2 center = new Vector2(0f, -12f);
            Vector2 dp = p - center;
            float r = dp.magnitude;

            // 1. Vivid crimson danger radiation halo (100% unmistakable against #1B1F3B dark sky!)
            float dangerAura = 1f - Smoothstep(68f, 118f, r);
            if (dangerAura > 0.001f)
                col = BlendOver(col, Hex("#FF1E38", dangerAura * 0.46f));

            // 2. Back half of tilted red-hot swirling accretion disk (behind singularity)
            Vector2 diskP = Rotate(dp, -0.32f);
            float diskRing = Mathf.Abs(SdEllipse(diskP, Vector2.zero, 112f, 32f)) - 8.5f;
            if (diskP.y > 0f && diskRing < 12f)
            {
                float diskGlow = 1f - Smoothstep(-2f, 12f, diskRing);
                col = BlendOver(col, Hex("#FF2E44", diskGlow * 0.75f));
                col = DrawFill(col, diskRing, Hex("#FF6B4A", 0.92f), 1.5f);
                col = DrawFill(col, diskRing + 4.5f, Hex("#FFE066", 0.85f), 1.2f);
            }

            // 3. Energy fuse arc curving up-right to crimson plasma spark (preserves classic Bomb silhouette!)
            float fuseArc = SdCapsule(p, new Vector2(8f, 62f), new Vector2(48f, 92f), 4.5f);
            if (fuseArc < 8f)
            {
                col = DrawOutlined(col, fuseArc, 4.0f, Hex("#FF3B4E"), Hex("#1A0812"), 1.2f);
            }

            // 4. Pitch-black singularity sphere with blazing crimson-red event-horizon ring!
            float sdVoid = r - 76f;
            if (sdVoid < 12f)
            {
                // Deep pitch-black void interior with subtle dark crimson-violet gravitational lensing swirl
                float ang = Mathf.Atan2(dp.y, dp.x) + r * 0.055f;
                float swirl = Mathf.Sin(ang * 3f) * 0.5f + 0.5f;
                Color voidCol = Color.Lerp(Hex("#04040A"), Hex("#12091A"), Smoothstep(20f, 68f, r) * swirl * 0.65f);

                // Blazing red danger ring right inside & around the event horizon
                float innerFire = Smoothstep(52f, 74f, r);
                voidCol = Color.Lerp(voidCol, Hex("#E61933"), innerFire * 0.88f);
                float photonRing = 1f - Smoothstep(0f, 3.2f, Mathf.Abs(r - 68f));
                voidCol = Color.Lerp(voidCol, Hex("#FFE066"), photonRing * 0.85f);

                // Danger red outer outline ring (#FF1E38) + crisp dark outer containment edge
                col = DrawOutlined(col, sdVoid, 9.0f, voidCol, Hex("#FF1E38"), 1.1f);
                float outerDarkRim = Mathf.Abs(sdVoid - 9.5f) - 2.2f;
                col = DrawFill(col, outerDarkRim, Hex("#1A050D", 0.85f), 1.0f);
            }

            // 5. Front half of tilted red-hot accretion disk sweeping across front of black hole!
            if (diskP.y <= 14f && diskRing < 12f)
            {
                float frontFade = Smoothstep(14f, -4f, diskP.y);
                float diskGlow = (1f - Smoothstep(-2f, 11f, diskRing)) * frontFade;
                col = BlendOver(col, Hex("#FF1E38", diskGlow * 0.65f));
                col = DrawFill(col, diskRing, Hex("#FF3B4E", 0.96f * frontFade), 1.4f);
                col = DrawFill(col, diskRing + 4.8f, Hex("#FFE066", 0.92f * frontFade), 1.2f);
            }

            // 6. Menacing red/gold supernova danger spark at top-right (54, 94)
            Vector2 sp = p - new Vector2(54f, 94f);
            float sr = sp.magnitude;
            float sparkHalo = 1f - Smoothstep(6f, 44f, sr);
            if (sparkHalo > 0.001f) col = BlendOver(col, Hex("#FF1E38", sparkHalo * 0.65f));

            float sAngle = Mathf.Atan2(sp.y, sp.x);
            float rays = Mathf.Cos(sAngle * 6f) * 0.5f + 0.5f;
            col = DrawFill(col, sr - Mathf.Lerp(12f, 32f, rays), Hex("#FF2438"), 1.4f);
            col = DrawFill(col, sr - Mathf.Lerp(7f, 18f, rays), Hex("#FFE066"), 1.2f);
            col = DrawFill(col, sr - 7.0f, Color.white, 1.2f);

            return col;
        });
    }

    // 20. Starlight Jelly HeartPickup (256x256)
    private static (int w, int h, Color32[] px) RenderJellyHeart(int s)
    {
        Vector2[] bubbles = { new Vector2(28f, 10f), new Vector2(-12f, -28f), new Vector2(14f, -18f) };
        return RenderSupersampled(s, s, 3, p =>
        {
            Color col = Color.clear;
            Vector2 hp = new Vector2(p.x, p.y + 12f);
            float sdOuter = SdHeart(hp, 118f);

            float aura = 1f - Smoothstep(0f, 28f, sdOuter);
            if (aura > 0.001f) col = BlendOver(col, Hex("#FF5EA8", aura * 0.36f));

            if (sdOuter < 10f)
            {
                // Glowing #FFE066 starlight crystal outer bezel
                float bezelGrad = Mathf.Clamp01((p.y + 80f) / 170f);
                Color bezelCol = Color.Lerp(Hex("#FFB833"), Hex("#FFF08A"), bezelGrad);
                col = DrawOutlined(col, sdOuter, 8.2f, bezelCol, JellyOutline);

                // Translucent #FF5EA8 starlight jelly crystal core
                float sdInner = SdHeart(new Vector2(hp.x, hp.y - 2f), 94f);
                if (sdInner < 5f)
                {
                    Color hCol = ShadeStarlightJelly(p, new Vector2(-30f, 26f), 92f,
                        Hex("#FF8CC6"), Hex("#FF3D94"), Hex("#8F1156"), Hex("#FFE066"), sdInner, bubbles);
                    hCol = DrawFill(hCol, SdStar4(p, new Vector2(30f, 24f), 10f, 0.38f), Color.white, 1.0f);
                    col = DrawOutlined(col, sdInner, 3.0f, hCol, Hex("#7A124B", 0.55f), 1.1f);
                }
            }

            return col;
        });
    }
}
