using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace CatchTheFruit.Editor
{
    public static class CatchTheFruitSceneBuilder
    {
        private const string PrefabsFolder = "Assets/Prefabs";
        private const string PhysicsFolder = "Assets/PhysicsMaterials";
        private const string MaterialsFolder = "Assets/Materials";
        private const string ScenesFolder = "Assets/Scenes";
        private const string SpritesFolder = "Assets/Sprites";
        private const string MainScenePath = "Assets/Scenes/MainScene.unity";

        [MenuItem("Catch The Fruit/2. Build Complete Game (Prefabs + MainScene)")]
        public static void BuildAll()
        {
            EnsureFolders();
            EnsureTMPEssentials();

            // Step 1: Ensure procedural sprites exist
            FruitAssetGenerator.GenerateAllSprites();

            // Step 2: Create Physics Materials & Render Materials
            EnsurePhysicsLayersAndMatrix();

            PhysicsMaterial2D basketMat = CreateOrUpdatePhysicsMaterial(
                $"{PhysicsFolder}/BasketMat.physicsMaterial2D", 0.6f, 0.15f);
            PhysicsMaterial2D fruitMat = CreateOrUpdatePhysicsMaterial(
                $"{PhysicsFolder}/FruitMat.physicsMaterial2D", 0.4f, 0.25f);
            PhysicsMaterial2D wallBounceMat = CreateOrUpdatePhysicsMaterial(
                $"{PhysicsFolder}/WallBounceMat.physicsMaterial2D", 0.05f, 0.65f);

            Material spriteDefaultMat = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
            Material particleMat = CreateParticleMaterial($"{MaterialsFolder}/JuiceParticleMat.mat");
            Material trailMat = CreateTrailMaterial($"{MaterialsFolder}/FruitTrailMat.mat");

            TMP_FontAsset arcadeFont = LoadArcadeTMPFont();
            TMP_FontAsset antonFont = LoadTMPFontByPath("Assets/TextMesh Pro/Examples & Extras/Resources/Fonts & Materials/Anton SDF.asset", arcadeFont);
            TMP_FontAsset oswaldFont = LoadTMPFontByPath("Assets/TextMesh Pro/Examples & Extras/Resources/Fonts & Materials/Oswald Bold SDF.asset", arcadeFont);
            TMP_FontAsset subFont = LoadSubtitleTMPFont(oswaldFont);
            Material boldOutlineTMPMat = CreateTMPOutlineMaterial($"{MaterialsFolder}/BoldOutlineTMPMat.mat", arcadeFont, 0.14f, 0.14f);
            Material cleanArcadeTMPMat = CreateTMPCleanMaterial($"{MaterialsFolder}/NeoCleanArcadeMat.mat", antonFont);
            Material cleanOswaldTMPMat = CreateTMPCleanMaterial($"{MaterialsFolder}/NeoCleanOswaldMat.mat", oswaldFont);
            Material subOutlineTMPMat = cleanOswaldTMPMat != null ? cleanOswaldTMPMat : boldOutlineTMPMat;

            // Step 3: Create / Update Multi-Theme ScriptableObject assets + Full Skin Catalog
            ThemeDefinition[] themeAssets = CreateOrUpdateThemeDefinitions();
            CatchTheFruit.EditorTools.SkinCatalogGenerator.GenerateSampleCatalog();

            // Step 4: Build Prefabs
            GameObject basketPrefab = BuildBasketPrefab(basketMat, spriteDefaultMat, oswaldFont, cleanOswaldTMPMat, themeAssets[0]);

            var fruitPrefabs = new Dictionary<string, GameObject>
            {
                ["Apple"] = BuildFruitPrefab("Apple", FruitType.Apple, "Apple.png", 10,
                    new Color(0.95f, 0.18f, 0.18f, 1f), 1.0f, 0.30f, 0.78f, false, false, false, false, fruitMat, spriteDefaultMat, trailMat),

                ["Banana"] = BuildFruitPrefab("Banana", FruitType.Banana, "Banana.png", 15,
                    new Color(1.00f, 0.86f, 0.14f, 1f), 0.85f, 0.32f, 0.76f, true, false, false, false, fruitMat, spriteDefaultMat, trailMat),

                ["Orange"] = BuildFruitPrefab("Orange", FruitType.Orange, "Orange.png", 10,
                    new Color(1.00f, 0.55f, 0.08f, 1f), 1.1f, 0.30f, 0.84f, false, false, false, false, fruitMat, spriteDefaultMat, trailMat),

                ["Watermelon"] = BuildFruitPrefab("Watermelon", FruitType.Watermelon, "Watermelon.png", 25,
                    new Color(0.22f, 0.78f, 0.30f, 1f), 2.0f, 0.36f, 0.96f, false, false, false, false, fruitMat, spriteDefaultMat, trailMat),

                ["Strawberry"] = BuildFruitPrefab("Strawberry", FruitType.Strawberry, "Strawberry.png", 20,
                    new Color(0.98f, 0.20f, 0.46f, 1f), 0.6f, 0.26f, 0.76f, false, false, false, false, fruitMat, spriteDefaultMat, trailMat),

                ["GoldenStarfruit"] = BuildFruitPrefab("GoldenStarfruit", FruitType.GoldenStarfruit, "GoldenStarfruit.png", 50,
                    new Color(1.00f, 0.88f, 0.16f, 1f), 0.9f, 0.32f, 0.80f, false, false, true, false, fruitMat, spriteDefaultMat, trailMat),

                ["Bomb"] = BuildFruitPrefab("Bomb", FruitType.Bomb, "Bomb.png", 0,
                    new Color(1.00f, 0.38f, 0.10f, 1f), 1.4f, 0.31f, 0.76f, false, true, false, false, fruitMat, spriteDefaultMat, trailMat),

                ["Heart"] = BuildFruitPrefab("Heart", FruitType.Heart, "HeartPickup.png", 150,
                    new Color(1.00f, 0.30f, 0.56f, 1f), 0.78f, 0.31f, 0.78f, false, false, false, true, fruitMat, spriteDefaultMat, trailMat)
            };

            GameObject floatingTextPrefab = BuildFloatingTextPrefab(arcadeFont, boldOutlineTMPMat);

            // Step 5: Assemble MainScene.unity
            BuildMainScene(basketPrefab, fruitPrefabs, floatingTextPrefab, wallBounceMat, spriteDefaultMat, particleMat, arcadeFont, antonFont, oswaldFont, subFont, boldOutlineTMPMat, cleanArcadeTMPMat, cleanOswaldTMPMat, subOutlineTMPMat, themeAssets);

            // Step 5: Configure Portrait PlayerSettings & Build Settings
            ConfigureProjectSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[CatchTheFruitSceneBuilder] Complete game built: sprites, physics materials, prefabs, and MainScene.unity ready!");
        }

        private static void EnsureFolders()
        {
            string[] folders = { "Assets/Sprites", "Assets/Scripts", "Assets/Editor", PrefabsFolder, PhysicsFolder, MaterialsFolder, ScenesFolder };
            foreach (string folder in folders)
            {
                string full = Path.Combine(Application.dataPath, folder.Substring("Assets/".Length));
                if (!Directory.Exists(full)) Directory.CreateDirectory(full);
            }
            AssetDatabase.Refresh();
        }

        private static void EnsureTMPEssentials()
        {
            if (TMP_Settings.instance == null && !Directory.Exists(Path.Combine(Application.dataPath, "TextMesh Pro")))
            {
                TMP_PackageResourceImporter.ImportResources(true, false, false);
                AssetDatabase.Refresh();
            }
        }

        private static void EnsurePhysicsLayersAndMatrix()
        {
            Object[] tagManagerAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (tagManagerAssets != null && tagManagerAssets.Length > 0)
            {
                var tagManager = new SerializedObject(tagManagerAssets[0]);
                SerializedProperty layersProp = tagManager.FindProperty("layers");
                if (layersProp != null)
                {
                    SetLayerName(layersProp, 8, "Basket");
                    SetLayerName(layersProp, 9, "ScreenWalls");
                    SetLayerName(layersProp, 10, "FallingItem");
                    tagManager.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            int basketLayer = LayerMask.NameToLayer("Basket");
            int wallsLayer = LayerMask.NameToLayer("ScreenWalls");
            int itemLayer = LayerMask.NameToLayer("FallingItem");

            if (basketLayer >= 0 && wallsLayer >= 0)
            {
                Physics2D.IgnoreLayerCollision(basketLayer, wallsLayer, true);
            }
            if (itemLayer >= 0 && wallsLayer >= 0)
            {
                Physics2D.IgnoreLayerCollision(itemLayer, wallsLayer, false);
            }
            if (itemLayer >= 0 && basketLayer >= 0)
            {
                Physics2D.IgnoreLayerCollision(itemLayer, basketLayer, false);
            }
        }

        private static void SetLayerName(SerializedProperty layersProp, int index, string layerName)
        {
            if (index < layersProp.arraySize)
            {
                SerializedProperty elem = layersProp.GetArrayElementAtIndex(index);
                if (elem != null) elem.stringValue = layerName;
            }
        }

        private static void SetLayerRecursively(GameObject go, int layer)
        {
            if (go == null || layer < 0) return;
            go.layer = layer;
            for (int i = 0; i < go.transform.childCount; i++)
            {
                SetLayerRecursively(go.transform.GetChild(i).gameObject, layer);
            }
        }

        private static TMP_FontAsset LoadArcadeTMPFont()
        {
            // Prefer chunky bold arcade font (Bangers SDF) with LiberationSans SDF as fallback
            TMP_FontAsset bangers = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                "Assets/TextMesh Pro/Examples & Extras/Resources/Fonts & Materials/Bangers SDF.asset");
            TMP_FontAsset fallback = LoadDefaultTMPFont();

            if (bangers != null)
            {
                if (fallback != null && bangers != fallback)
                {
                    if (bangers.fallbackFontAssetTable == null)
                        bangers.fallbackFontAssetTable = new List<TMP_FontAsset>();
                    if (!bangers.fallbackFontAssetTable.Contains(fallback))
                    {
                        bangers.fallbackFontAssetTable.Add(fallback);
                        EditorUtility.SetDirty(bangers);
                    }
                }
                return bangers;
            }

            TMP_FontAsset roboto = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                "Assets/TextMesh Pro/Examples & Extras/Resources/Fonts & Materials/Roboto-Bold SDF.asset");
            if (roboto != null) return roboto;

            return fallback;
        }

        private static TMP_FontAsset LoadSubtitleTMPFont(TMP_FontAsset primaryFallback)
        {
            TMP_FontAsset roboto = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                "Assets/TextMesh Pro/Examples & Extras/Resources/Fonts & Materials/Roboto-Bold SDF.asset");
            if (roboto != null) return roboto;
            return primaryFallback;
        }

        private static TMP_FontAsset LoadDefaultTMPFont()
        {
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            if (font != null) return font;

            if (TMP_Settings.instance != null && TMP_Settings.defaultFontAsset != null)
                return TMP_Settings.defaultFontAsset;

            string[] guids = AssetDatabase.FindAssets("t:TMP_FontAsset");
            if (guids.Length > 0)
            {
                return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guids[0]));
            }
            return null;
        }

        private static Sprite LoadSprite(string fileName)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesFolder}/{fileName}");
        }

        private static PhysicsMaterial2D CreateOrUpdatePhysicsMaterial(string assetPath, float friction, float bounciness)
        {
            var mat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(assetPath);
            if (mat == null)
            {
                mat = new PhysicsMaterial2D(Path.GetFileNameWithoutExtension(assetPath));
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            mat.friction = friction;
            mat.bounciness = bounciness;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateParticleMaterial(string assetPath)
        {
            Shader shader = Shader.Find("Sprites/Default");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            else
            {
                mat.shader = shader;
            }

            Texture2D softCircle = AssetDatabase.LoadAssetAtPath<Texture2D>($"{SpritesFolder}/SoftCircle.png");
            if (softCircle != null) mat.mainTexture = softCircle;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateTrailMaterial(string assetPath)
        {
            Shader shader = Shader.Find("Sprites/Default");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            else
            {
                mat.shader = shader;
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateTMPOutlineMaterial(string assetPath, TMP_FontAsset fontAsset, float faceDilate = 0.25f, float outlineWidth = 0.28f)
        {
            if (fontAsset == null || fontAsset.material == null) return null;

            var mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                mat = new Material(fontAsset.material);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            else
            {
                mat.shader = fontAsset.material.shader;
                mat.CopyPropertiesFromMaterial(fontAsset.material);
            }

            // Chunky arcade SDF styling: Face Dilate = 0.25, thick dark-brown/black Outline = 0.28, crisp Underlay shadow
            mat.EnableKeyword("OUTLINE_ON");
            mat.SetFloat(ShaderUtilities.ID_FaceDilate, faceDilate);
            mat.SetFloat(ShaderUtilities.ID_OutlineWidth, outlineWidth);
            mat.SetColor(ShaderUtilities.ID_OutlineColor, new Color32(34, 16, 10, 255));

            mat.EnableKeyword("UNDERLAY_ON");
            mat.SetColor(ShaderUtilities.ID_UnderlayColor, new Color32(18, 8, 4, 215));
            mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.35f);
            mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.55f);
            mat.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.25f);
            mat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.12f);

            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ------------------------------------------------------------------
        // Basket Prefab
        // ------------------------------------------------------------------
        private static TMP_FontAsset LoadTMPFontByPath(string path, TMP_FontAsset fallback)
        {
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (font != null)
            {
                TMP_FontAsset def = LoadDefaultTMPFont();
                if (def != null && font != def)
                {
                    if (font.fallbackFontAssetTable == null) font.fallbackFontAssetTable = new List<TMP_FontAsset>();
                    if (!font.fallbackFontAssetTable.Contains(def))
                    {
                        font.fallbackFontAssetTable.Add(def);
                        EditorUtility.SetDirty(font);
                    }
                }
                return font;
            }
            return fallback;
        }

        private static Material CreateTMPCleanMaterial(string assetPath, TMP_FontAsset fontAsset)
        {
            if (fontAsset == null || fontAsset.material == null) return null;
            var mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                mat = new Material(fontAsset.material);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            else
            {
                mat.shader = fontAsset.material.shader;
                mat.CopyPropertiesFromMaterial(fontAsset.material);
            }
            mat.DisableKeyword("OUTLINE_ON");
            mat.DisableKeyword("UNDERLAY_ON");
            mat.SetFloat(ShaderUtilities.ID_FaceDilate, 0.0f);
            mat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        [MenuItem("Catch The Fruit/Sync Theme Assets & Wire Active Scene")]
        public static void SyncThemesAndActiveScene()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            FruitAssetGenerator.ConfigureImportedArtSprites();
            ThemeDefinition[] syncedThemes = CreateOrUpdateThemeDefinitions();

            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != MainScenePath && File.Exists(Path.GetFullPath(MainScenePath)) && !scene.isDirty)
            {
                scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
            }

            var tm = UnityEngine.Object.FindFirstObjectByType<ThemeManager>(FindObjectsInactive.Include);
            if (tm != null && syncedThemes != null && syncedThemes.Length > 0)
            {
                var tmSo = new SerializedObject(tm);
                SerializedProperty themesArr = tmSo.FindProperty("themes");
                themesArr.ClearArray();
                for (int i = 0; i < syncedThemes.Length; i++)
                {
                    themesArr.InsertArrayElementAtIndex(i);
                    themesArr.GetArrayElementAtIndex(i).objectReferenceValue = syncedThemes[i];
                }
                tmSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(tm);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[CatchTheFruitSceneBuilder] Synced {syncedThemes?.Length ?? 0} ThemeDefinition assets and wired MainScene ThemeManager.");
        }

        public static ThemeDefinition[] CreateOrUpdateThemeDefinitions()
        {
            string themesDir = "Assets/Resources/Themes";
            string fullDir = Path.Combine(Application.dataPath, "Resources/Themes");
            if (!Directory.Exists(fullDir))
            {
                Directory.CreateDirectory(fullDir);
                AssetDatabase.Refresh();
            }

            // 1. SUNBURST MARKET (Default)
            var sunburst = CreateOrLoadTheme($"{themesDir}/Theme_SunburstMarket.asset");
            sunburst.themeId = "sunburst_market";
            sunburst.displayName = "SUNBURST MARKET";
            sunburst.shortTabLabel = "SUNBURST";
            sunburst.primaryBgColor = Hex("#FFF4DC");
            sunburst.inkAndSecondaryColor = Hex("#18222E");
            sunburst.secondaryStripColor = Hex("#2EA8FF");
            sunburst.accentColor = Hex("#FF3B4E");
            sunburst.secondaryAccentColor = Hex("#FFD720");
            sunburst.shadowColor = Hex("#18222E");
            sunburst.textOnPrimaryColor = Hex("#18222E");
            sunburst.textOnInkColor = Hex("#FFF4DC");
            sunburst.textOnAccentColor = Color.white;
            sunburst.dimBackdropColor = new Color(0.094f, 0.133f, 0.180f, 0.62f);
            sunburst.cameraClearColor = Hex("#5597A3");
            sunburst.cloudTint = Color.white;
            sunburst.showClouds = false;
            sunburst.backgroundSprite = LoadSprite("Themes/Bg_SunburstMarket.png") ?? LoadSprite("BgGradient.png");
            sunburst.basketSprite = LoadSprite("Themes/Basket_SunburstMarket.png") ?? LoadSprite("Basket.png");
            sunburst.basketBackSprite = LoadSprite("BasketBack.png");
            sunburst.basketBackTint = new Color(0.88f, 0.72f, 0.52f, 1f);
            sunburst.spinFrames = null;
            sunburst.eventBasketTint = Color.white;
            CatchTheFruit.EditorTools.AudioAssetGenerator.WireThemeDefinitionStems(sunburst, "BGM_SunburstMarket");
            EditorUtility.SetDirty(sunburst);

            // 2. NEON ARCADE
            var neon = CreateOrLoadTheme($"{themesDir}/Theme_NeonArcade.asset");
            neon.themeId = "neon_arcade";
            neon.displayName = "NEON ARCADE";
            neon.shortTabLabel = "NEON";
            neon.primaryBgColor = Hex("#140E2A");
            neon.inkAndSecondaryColor = Hex("#00F0FF");
            neon.secondaryStripColor = Hex("#2E1F5E");
            neon.accentColor = Hex("#FF2E93");
            neon.secondaryAccentColor = Hex("#00F0FF");
            neon.shadowColor = Hex("#090612");
            neon.textOnPrimaryColor = Hex("#F5F0FF");
            neon.textOnInkColor = Hex("#090612");
            neon.textOnAccentColor = Color.white;
            neon.dimBackdropColor = new Color(0.035f, 0.024f, 0.071f, 0.72f);
            neon.cameraClearColor = Hex("#140E2A");
            neon.cloudTint = new Color(0.45f, 0.35f, 0.90f, 0.45f);
            neon.showClouds = false;
            neon.backgroundSprite = LoadSprite("Themes/Bg_NeonArcade.png") ?? LoadSprite("BgGradient.png");
            neon.basketSprite = LoadSprite("Themes/Basket_NeonArcade.png") ?? LoadSprite("Basket.png");
            neon.basketBackSprite = LoadSprite("BasketBack.png");
            neon.basketBackTint = Hex("#2E1F5E");
            neon.spinFrames = null;
            neon.eventBasketTint = Color.white;
            CatchTheFruit.EditorTools.AudioAssetGenerator.WireThemeDefinitionStems(neon, "BGM_NeonArcade");
            EditorUtility.SetDirty(neon);

            // 3. MANGA ZINE
            var manga = CreateOrLoadTheme($"{themesDir}/Theme_MangaZine.asset");
            manga.themeId = "manga_zine";
            manga.displayName = "MANGA ZINE";
            manga.shortTabLabel = "MANGA";
            manga.primaryBgColor = Hex("#F2EEE3");
            manga.inkAndSecondaryColor = Hex("#111111");
            manga.secondaryStripColor = Hex("#2B2B2B");
            manga.accentColor = Hex("#E62429");
            manga.secondaryAccentColor = Hex("#FFFFFF");
            manga.shadowColor = Hex("#111111");
            manga.textOnPrimaryColor = Hex("#111111");
            manga.textOnInkColor = Hex("#F2EEE3");
            manga.textOnAccentColor = Color.white;
            manga.dimBackdropColor = new Color(0.067f, 0.067f, 0.067f, 0.62f);
            manga.cameraClearColor = Hex("#D4CEC2");
            manga.cloudTint = Color.white;
            manga.showClouds = false;
            manga.backgroundSprite = LoadSprite("Themes/Bg_MangaZine.png") ?? LoadSprite("BgGradient.png");
            manga.basketSprite = LoadSprite("Themes/Basket_MangaZine.png") ?? LoadSprite("Basket.png");
            manga.basketBackSprite = LoadSprite("BasketBack.png");
            manga.basketBackTint = new Color(0.75f, 0.70f, 0.60f, 1f);
            manga.spinFrames = null;
            manga.eventBasketTint = Color.white;
            CatchTheFruit.EditorTools.AudioAssetGenerator.WireThemeDefinitionStems(manga, "BGM_MangaZine");
            EditorUtility.SetDirty(manga);

            // 4. MATCHA BAKERY
            var matcha = CreateOrLoadTheme($"{themesDir}/Theme_MatchaBakery.asset");
            matcha.themeId = "matcha_bakery";
            matcha.displayName = "MATCHA BAKERY";
            matcha.shortTabLabel = "MATCHA";
            matcha.primaryBgColor = Hex("#DCE8D6");
            matcha.inkAndSecondaryColor = Hex("#4A3728");
            matcha.secondaryStripColor = Hex("#6B8E67");
            matcha.accentColor = Hex("#E84A5F");
            matcha.secondaryAccentColor = Hex("#F8CC30");
            matcha.shadowColor = Hex("#4A3728");
            matcha.textOnPrimaryColor = Hex("#4A3728");
            matcha.textOnInkColor = Hex("#FAF3E6");
            matcha.textOnAccentColor = Color.white;
            matcha.dimBackdropColor = new Color(0.290f, 0.216f, 0.157f, 0.62f);
            matcha.cameraClearColor = Hex("#DCE8D6");
            matcha.cloudTint = Color.white;
            matcha.showClouds = false;
            matcha.backgroundSprite = LoadSprite("Themes/Bg_MatchaBakery.png") ?? LoadSprite("BgGradient.png");
            matcha.basketSprite = LoadSprite("Themes/Basket_MatchaBakery.png") ?? LoadSprite("Basket.png");
            matcha.basketBackSprite = LoadSprite("BasketBack.png");
            matcha.basketBackTint = new Color(0.84f, 0.72f, 0.56f, 1f);
            matcha.spinFrames = null;
            matcha.eventBasketTint = Color.white;
            WireThemeFruitSprites(matcha, "MatchaBakery");
            CatchTheFruit.EditorTools.AudioAssetGenerator.WireThemeDefinitionStems(matcha, "BGM_SunburstMarket");
            EditorUtility.SetDirty(matcha);

            // 5. PIXEL ARCADE
            var pixel = CreateOrLoadTheme($"{themesDir}/Theme_PixelArcade.asset");
            pixel.themeId = "pixel_arcade";
            pixel.displayName = "PIXEL ARCADE";
            pixel.shortTabLabel = "PIXEL";
            pixel.primaryBgColor = Hex("#222034");
            pixel.inkAndSecondaryColor = Hex("#FBF236");
            pixel.secondaryStripColor = Hex("#3F3F74");
            pixel.accentColor = Hex("#D95763");
            pixel.secondaryAccentColor = Hex("#FBF236");
            pixel.shadowColor = Hex("#100E1C");
            pixel.textOnPrimaryColor = Hex("#F4F2FF");
            pixel.textOnInkColor = Hex("#141224");
            pixel.textOnAccentColor = Color.white;
            pixel.dimBackdropColor = new Color(0.063f, 0.055f, 0.110f, 0.70f);
            pixel.cameraClearColor = Hex("#222034");
            pixel.cloudTint = Color.white;
            pixel.showClouds = false;
            pixel.backgroundSprite = LoadSprite("Themes/Bg_PixelArcade.png") ?? LoadSprite("BgGradient.png");
            pixel.basketSprite = LoadSprite("Themes/Basket_PixelArcade.png") ?? LoadSprite("Basket.png");
            pixel.basketBackSprite = LoadSprite("Themes/BasketBack_PixelArcade.png") ?? LoadSprite("BasketBack.png");
            pixel.basketBackTint = Color.white;
            pixel.spinFrames = null;
            pixel.eventBasketTint = Color.white;
            WireThemeFruitSprites(pixel, "PixelArcade");
            CatchTheFruit.EditorTools.AudioAssetGenerator.WireThemeDefinitionStems(pixel, "BGM_NeonArcade");
            EditorUtility.SetDirty(pixel);

            // 6. CLAY STUDIO
            var clay = CreateOrLoadTheme($"{themesDir}/Theme_ClayStudio.asset");
            clay.themeId = "clay_studio";
            clay.displayName = "CLAY STUDIO";
            clay.shortTabLabel = "CLAY";
            clay.primaryBgColor = Hex("#3C4B52");
            clay.inkAndSecondaryColor = Hex("#232C30");
            clay.secondaryStripColor = Hex("#4E616A");
            clay.accentColor = Hex("#FF6B4A");
            clay.secondaryAccentColor = Hex("#F5CA69");
            clay.shadowColor = Hex("#151B1E");
            clay.textOnPrimaryColor = Hex("#F7F1E8");
            clay.textOnInkColor = Hex("#F7F1E8");
            clay.textOnAccentColor = Color.white;
            clay.dimBackdropColor = new Color(0.137f, 0.173f, 0.188f, 0.68f);
            clay.cameraClearColor = Hex("#3C4B52");
            clay.cloudTint = Color.white;
            clay.showClouds = false;
            clay.backgroundSprite = LoadSprite("Themes/Bg_ClayStudio.png") ?? LoadSprite("BgGradient.png");
            clay.basketSprite = LoadSprite("Themes/Basket_ClayStudio.png") ?? LoadSprite("Basket.png");
            clay.basketBackSprite = LoadSprite("BasketBack.png");
            clay.basketBackTint = Hex("#8C5543");
            clay.spinFrames = null;
            clay.eventBasketTint = Color.white;
            WireThemeFruitSprites(clay, "ClayStudio");
            CatchTheFruit.EditorTools.AudioAssetGenerator.WireThemeDefinitionStems(clay, "BGM_SunburstMarket");
            EditorUtility.SetDirty(clay);

            // 7. STARLIGHT JELLY
            var jelly = CreateOrLoadTheme($"{themesDir}/Theme_StarlightJelly.asset");
            jelly.themeId = "starlight_jelly";
            jelly.displayName = "STARLIGHT JELLY";
            jelly.shortTabLabel = "STARLIGHT";
            jelly.primaryBgColor = Hex("#1B1F3B");
            jelly.inkAndSecondaryColor = Hex("#2C325C");
            jelly.secondaryStripColor = Hex("#2C325C");
            jelly.accentColor = Hex("#FF5EA8");
            jelly.secondaryAccentColor = Hex("#FFE066");
            jelly.shadowColor = Hex("#0B0D1C");
            jelly.textOnPrimaryColor = Hex("#F5F4FF");
            jelly.textOnInkColor = Hex("#FFE066");
            jelly.textOnAccentColor = Color.white;
            jelly.dimBackdropColor = new Color(0.067f, 0.078f, 0.157f, 0.72f);
            jelly.cameraClearColor = Hex("#1B1F3B");
            jelly.cloudTint = new Color(0.55f, 0.48f, 0.95f, 0.40f);
            jelly.showClouds = false;
            jelly.backgroundSprite = LoadSprite("Themes/Bg_StarlightJelly.png") ?? LoadSprite("BgGradient.png");
            jelly.basketSprite = LoadSprite("Themes/Basket_StarlightJelly.png") ?? LoadSprite("Basket.png");
            jelly.basketBackSprite = LoadSprite("BasketBack.png");
            jelly.basketBackTint = Hex("#2C325C");
            jelly.spinFrames = null;
            jelly.eventBasketTint = Color.white;
            WireThemeFruitSprites(jelly, "StarlightJelly");
            CatchTheFruit.EditorTools.AudioAssetGenerator.WireThemeDefinitionStems(jelly, "BGM_NeonArcade");
            EditorUtility.SetDirty(jelly);

            // 8. BLOCKY CRAFT (Voxel blocky homage — IP-safe)
            var blocky = CreateOrLoadTheme($"{themesDir}/Theme_BlockyCraft.asset");
            blocky.themeId = "blocky_craft";
            blocky.displayName = "BLOCKY CRAFT";
            blocky.shortTabLabel = "BLOCKY";
            blocky.primaryBgColor = Hex("#E8DEC8");
            blocky.inkAndSecondaryColor = Hex("#2B1D12");
            blocky.secondaryStripColor = Hex("#5D885B");
            blocky.accentColor = Hex("#D93B3B");
            blocky.secondaryAccentColor = Hex("#FFD426");
            blocky.shadowColor = Hex("#1F150D");
            blocky.textOnPrimaryColor = Hex("#2B1D12");
            blocky.textOnInkColor = Hex("#FAF3E3");
            blocky.textOnAccentColor = Color.white;
            blocky.dimBackdropColor = new Color(0.169f, 0.114f, 0.071f, 0.65f);
            blocky.cameraClearColor = Hex("#7AA9C4");
            blocky.cloudTint = Color.white;
            blocky.showClouds = false;
            blocky.backgroundSprite = LoadSprite("Themes/Bg_BlockyCraft.png") ?? LoadSprite("BgGradient.png");
            blocky.basketSprite = LoadSprite("Themes/Basket_BlockyCraft.png") ?? LoadSprite("Basket.png");
            blocky.basketBackSprite = LoadSprite("Themes/BasketBack_BlockyCraft.png") ?? LoadSprite("BasketBack.png");
            blocky.basketBackTint = Color.white;
            blocky.spinFrames = null;
            blocky.eventBasketTint = Color.white;
            WireThemeFruitSprites(blocky, "BlockyCraft");
            CatchTheFruit.EditorTools.AudioAssetGenerator.WireThemeDefinitionStems(blocky, "BGM_SunburstMarket");
            EditorUtility.SetDirty(blocky);

            // 9. RIBBON KAWAII (Pastel ribbon kawaii homage — IP-safe)
            var kawaii = CreateOrLoadTheme($"{themesDir}/Theme_RibbonKawaii.asset");
            kawaii.themeId = "ribbon_kawaii";
            kawaii.displayName = "RIBBON KAWAII";
            kawaii.shortTabLabel = "KAWAII";
            kawaii.primaryBgColor = Hex("#FFF8F0");
            kawaii.inkAndSecondaryColor = Hex("#52363A");
            kawaii.secondaryStripColor = Hex("#E8CFD7");
            kawaii.accentColor = Hex("#E63946");
            kawaii.secondaryAccentColor = Hex("#FFD84D");
            kawaii.shadowColor = Hex("#4A2C32");
            kawaii.textOnPrimaryColor = Hex("#52363A");
            kawaii.textOnInkColor = Hex("#FFF8F0");
            kawaii.textOnAccentColor = Color.white;
            kawaii.dimBackdropColor = new Color(0.322f, 0.212f, 0.227f, 0.62f);
            kawaii.cameraClearColor = Hex("#E8CFD7");
            kawaii.cloudTint = Color.white;
            kawaii.showClouds = false;
            kawaii.backgroundSprite = LoadSprite("Themes/Bg_RibbonKawaii.png") ?? LoadSprite("BgGradient.png");
            kawaii.basketSprite = LoadSprite("Themes/Basket_RibbonKawaii.png") ?? LoadSprite("Basket.png");
            kawaii.basketBackSprite = LoadSprite("BasketBack.png");
            kawaii.basketBackTint = Hex("#D9B8AE");
            kawaii.spinFrames = null;
            kawaii.eventBasketTint = Color.white;
            WireThemeFruitSprites(kawaii, "RibbonKawaii");
            CatchTheFruit.EditorTools.AudioAssetGenerator.WireThemeDefinitionStems(kawaii, "BGM_SunburstMarket");
            EditorUtility.SetDirty(kawaii);

            AssetDatabase.SaveAssets();
            return new[] { sunburst, neon, manga, matcha, pixel, clay, jelly, blocky, kawaii };
        }

        private static void WireThemeFruitSprites(ThemeDefinition theme, string pascalName)
        {
            if (theme == null || string.IsNullOrEmpty(pascalName)) return;
            string folder = $"Themes/Fruits_{pascalName}";
            theme.appleSprite = LoadSprite($"{folder}/Apple.png");
            theme.bananaSprite = LoadSprite($"{folder}/Banana.png");
            theme.orangeSprite = LoadSprite($"{folder}/Orange.png");
            theme.watermelonSprite = LoadSprite($"{folder}/Watermelon.png");
            theme.strawberrySprite = LoadSprite($"{folder}/Strawberry.png");
            theme.goldenStarfruitSprite = LoadSprite($"{folder}/GoldenStarfruit.png");
            theme.bombSprite = LoadSprite($"{folder}/Bomb.png");
            theme.heartPickupSprite = LoadSprite($"{folder}/HeartPickup.png");
        }

        private static ThemeDefinition CreateOrLoadTheme(string assetPath)
        {
            var t = AssetDatabase.LoadAssetAtPath<ThemeDefinition>(assetPath);
            if (t == null)
            {
                t = ScriptableObject.CreateInstance<ThemeDefinition>();
                AssetDatabase.CreateAsset(t, assetPath);
            }
            return t;
        }

        private static Color Hex(string hex)
        {
            if (ColorUtility.TryParseHtmlString(hex, out Color c)) return c;
            return Color.white;
        }

        private static GameObject BuildBasketPrefab(PhysicsMaterial2D basketMat, Material spriteMat, TMP_FontAsset fontAsset, Material outlineMat, ThemeDefinition defaultTheme)
        {
            GameObject root = new GameObject("Basket");

            var rb = root.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.useFullKinematicContacts = true;

            var controller = root.AddComponent<BasketController>();
            var juice = root.AddComponent<BasketJuice>();
            var sellController = root.AddComponent<BasketSellController>();

            // Visual Child (animated by BasketJuice without moving physics walls)
            // Front basket sits IN FRONT of fruits (sortingOrder = 10) with reduced opacity so fruits look nestled inside!
            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            visual.transform.localScale = new Vector3(0.78f, 0.78f, 1f);
            Sprite defaultBasketSp = (defaultTheme != null && defaultTheme.basketSprite != null) ? defaultTheme.basketSprite : LoadSprite("Basket.png");
            var sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = defaultBasketSp;
            if (spriteMat != null) sr.sharedMaterial = spriteMat;
            sr.color = new Color(1f, 1f, 1f, 0.72f);
            sr.sortingOrder = 10;

            // Back interior wall sits BEHIND fruits (sortingOrder = 2) for realistic inside-the-basket depth
            GameObject backInterior = new GameObject("BackInterior");
            backInterior.transform.SetParent(visual.transform, false);
            var backSr = backInterior.AddComponent<SpriteRenderer>();
            backSr.sprite = LoadSprite("BasketBack.png");
            if (spriteMat != null) backSr.sharedMaterial = spriteMat;
            backSr.color = defaultTheme != null ? defaultTheme.basketBackTint : Color.white;
            backSr.sortingOrder = 2;

            // Menu Showcase Bouncing Fruits inside the hero basket rim (hidden automatically during gameplay!)
            GameObject menuFruits = new GameObject("MenuFruitsShowcase");
            menuFruits.transform.SetParent(visual.transform, false);
            var showcaseSpecs = new (string file, Vector3 pos, float scale, float rotZ)[]
            {
                ("Watermelon.png", new Vector3(-0.42f, 0.44f, 0f), 0.34f, -12f),
                ("Apple.png",      new Vector3(0.08f,  0.50f, 0f), 0.30f, 10f),
                ("Orange.png",     new Vector3(0.56f,  0.40f, 0f), 0.30f, -16f),
                ("Banana.png",     new Vector3(-0.14f, 0.66f, 0f), 0.28f, 22f),
                ("Strawberry.png", new Vector3(0.36f,  0.60f, 0f), 0.26f, -8f)
            };
            for (int i = 0; i < showcaseSpecs.Length; i++)
            {
                var fs = showcaseSpecs[i];
                GameObject fGo = new GameObject($"MenuFruit_{i}");
                fGo.transform.SetParent(menuFruits.transform, false);
                fGo.transform.localPosition = fs.pos;
                fGo.transform.localScale = Vector3.one * fs.scale;
                fGo.transform.localRotation = Quaternion.Euler(0f, 0f, fs.rotZ);
                var fSr = fGo.AddComponent<SpriteRenderer>();
                fSr.sprite = LoadSprite(fs.file);
                if (spriteMat != null) fSr.sharedMaterial = spriteMat;
                fSr.sortingOrder = 6;
            }
            menuFruits.SetActive(true);

            // U-Shaped Physics Container (3 separate BoxCollider2D walls)
            GameObject walls = new GameObject("Walls");
            walls.transform.SetParent(root.transform, false);

            CreateWallCollider(walls.transform, "BottomFloor", new Vector3(0f, -0.51f, 0f), 0f, new Vector2(1.42f, 0.16f), basketMat);
            CreateWallCollider(walls.transform, "LeftWall", new Vector3(-0.79f, -0.04f, 0f), 14f, new Vector2(0.16f, 1.06f), basketMat);
            CreateWallCollider(walls.transform, "RightWall", new Vector3(0.79f, -0.04f, 0f), -14f, new Vector2(0.16f, 1.06f), basketMat);

            // Basket Cavity Scoring Trigger Zone
            GameObject scoringGo = new GameObject("ScoringZone");
            scoringGo.transform.SetParent(root.transform, false);
            scoringGo.transform.localPosition = new Vector3(0f, 0f, 0f);
            var triggerBox = scoringGo.AddComponent<BoxCollider2D>();
            triggerBox.isTrigger = true;
            triggerBox.size = new Vector2(1.40f, 0.88f);
            var scoringZone = scoringGo.AddComponent<BasketScoringZone>();

            // World-Space Flat Neo-Pop "2X TAP SELL" Tag below basket rim (matches top STACK bar!)
            Sprite tagPlateSprite = LoadSprite("UI/UI_NeoSticker.png");
            GameObject sellTagRoot = new GameObject("SellPromptTag");
            sellTagRoot.transform.SetParent(root.transform, false);
            sellTagRoot.transform.localPosition = new Vector3(0f, -0.78f, 0f);
            sellTagRoot.transform.localRotation = Quaternion.Euler(0f, 0f, -1.5f);

            GameObject tagShadowGo = new GameObject("Shadow");
            tagShadowGo.transform.SetParent(sellTagRoot.transform, false);
            tagShadowGo.transform.localPosition = new Vector3(0.055f, -0.055f, 0f);
            tagShadowGo.transform.localScale = new Vector3(3.88f, 0.56f, 1f);
            var tagShadowSr = tagShadowGo.AddComponent<SpriteRenderer>();
            tagShadowSr.sprite = tagPlateSprite;
            if (spriteMat != null) tagShadowSr.sharedMaterial = spriteMat;
            tagShadowSr.color = new Color(0.04f, 0.05f, 0.08f, 1f);
            tagShadowSr.sortingOrder = 20;

            GameObject tagPlateGo = new GameObject("Plate");
            tagPlateGo.transform.SetParent(sellTagRoot.transform, false);
            tagPlateGo.transform.localScale = new Vector3(3.88f, 0.56f, 1f);
            var tagPlateSr = tagPlateGo.AddComponent<SpriteRenderer>();
            tagPlateSr.sprite = tagPlateSprite;
            if (spriteMat != null) tagPlateSr.sharedMaterial = spriteMat;
            tagPlateSr.color = new Color(0.094f, 0.133f, 0.180f, 1f);
            tagPlateSr.sortingOrder = 21;

            GameObject promptGo = new GameObject("SellPromptText");
            promptGo.transform.SetParent(sellTagRoot.transform, false);
            promptGo.transform.localPosition = Vector3.zero;
            var promptTmp = promptGo.AddComponent<TMPro.TextMeshPro>();
            if (fontAsset != null) promptTmp.font = fontAsset;
            if (outlineMat != null) promptTmp.fontSharedMaterial = outlineMat;
            promptTmp.text = "2X TAP SELL (1) • 1.0x";
            promptTmp.fontSize = 2.6f;
            promptTmp.fontStyle = FontStyles.Normal;
            promptTmp.characterSpacing = 2f;
            promptTmp.alignment = TextAlignmentOptions.Center;
            promptTmp.color = Color.white;
            promptTmp.sortingOrder = 22;
            promptGo.GetComponent<RectTransform>().sizeDelta = new Vector2(3.7f, 0.54f);
            sellTagRoot.SetActive(false);

            // Put Basket + colliders on dedicated Basket layer (ignores ScreenWalls)
            SetLayerRecursively(root, LayerMask.NameToLayer("Basket"));

            // Wire serialized fields cleanly
            SetField(controller, "scoringZone", scoringZone);
            SetField(juice, "visualRoot", visual.transform);
            SetField(juice, "basketController", controller);
            SetField(juice, "defaultBasketSprite", defaultBasketSp);
            SetField(juice, "menuFruitsContainer", menuFruits);
            // Clear legacy procedural spin frames so the crisp themed basket renders directly
            var juiceSo = new SerializedObject(juice);
            SerializedProperty arrProp = juiceSo.FindProperty("menuSpinFrames");
            if (arrProp != null) arrProp.ClearArray();
            juiceSo.ApplyModifiedPropertiesWithoutUndo();
            SetField(scoringZone, "basketJuice", juice);
            SetField(sellController, "scoringZone", scoringZone);
            SetField(sellController, "basketJuice", juice);
            SetField(sellController, "sellPromptRoot", sellTagRoot);
            SetField(sellController, "sellPromptPlate", tagPlateSr);
            SetField(sellController, "sellPromptText", promptTmp);

            string path = $"{PrefabsFolder}/Basket.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void WireBasketSpinFrames(BasketJuice juice)
        {
            const int frameCount = 12;
            var so = new SerializedObject(juice);
            SerializedProperty arrProp = so.FindProperty("menuSpinFrames");
            if (arrProp == null) return;
            arrProp.ClearArray();

            for (int i = 0; i < frameCount; i++)
            {
                Sprite sp = LoadSprite($"BasketSpin/Basket_Spin_{i:D2}.png");
                arrProp.InsertArrayElementAtIndex(i);
                arrProp.GetArrayElementAtIndex(i).objectReferenceValue = sp;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateWallCollider(Transform parent, string name, Vector3 localPos, float zAngle, Vector2 size, PhysicsMaterial2D mat)
        {
            GameObject wall = new GameObject(name);
            wall.transform.SetParent(parent, false);
            wall.transform.localPosition = localPos;
            wall.transform.localRotation = Quaternion.Euler(0f, 0f, zAngle);
            var box = wall.AddComponent<BoxCollider2D>();
            box.size = size;
            box.sharedMaterial = mat;
        }

        // ------------------------------------------------------------------
        // Fruit & Bomb Prefabs
        // ------------------------------------------------------------------
        private static GameObject BuildFruitPrefab(
            string key,
            FruitType fruitType,
            string spriteFile,
            int basePoints,
            Color juiceColor,
            float mass,
            float baseScale,
            float circleRadius,
            bool usePolygonCollider,
            bool isHazard,
            bool isGoldenStarfruit,
            bool isHeartPickup,
            PhysicsMaterial2D fruitMat,
            Material spriteMat,
            Material trailMat)
        {
            GameObject go = new GameObject(key);
            go.transform.localScale = Vector3.one * baseScale;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = LoadSprite(spriteFile);
            if (spriteMat != null) sr.sharedMaterial = spriteMat;
            sr.sortingOrder = (isHazard || isHeartPickup) ? 6 : 5;

            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = isHeartPickup ? 1.05f : 1.2f;
            rb.mass = mass;
            rb.linearDamping = 0.5f;
            rb.angularDamping = 0.8f;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            if (usePolygonCollider)
            {
                var poly = go.AddComponent<PolygonCollider2D>();
                poly.sharedMaterial = fruitMat;
            }
            else
            {
                var circle = go.AddComponent<CircleCollider2D>();
                circle.radius = circleRadius;
                circle.sharedMaterial = fruitMat;
            }

            // Falling air-trail (Heart gets a bright pink-gold sparkle ribbon)
            GameObject trailGo = new GameObject("AirTrail");
            trailGo.transform.SetParent(go.transform, false);
            var trail = trailGo.AddComponent<TrailRenderer>();
            trail.time = isHeartPickup ? 0.30f : 0.20f;
            trail.startWidth = (isHeartPickup ? 0.28f : 0.22f) * (baseScale / 0.30f);
            trail.endWidth = 0.02f;
            trail.minVertexDistance = 0.05f;
            trail.sortingOrder = 4;
            trail.sharedMaterial = trailMat;
            var grad = new Gradient();
            Color trailStart = isHeartPickup
                ? new Color(1.00f, 0.92f, 0.48f, 1f)
                : Color.Lerp(juiceColor, Color.white, 0.35f);
            Color trailEnd = isHeartPickup
                ? new Color(1.00f, 0.26f, 0.54f, 1f)
                : juiceColor;
            grad.SetKeys(
                new[] { new GradientColorKey(trailStart, 0f), new GradientColorKey(trailEnd, 1f) },
                new[] { new GradientAlphaKey(isHeartPickup ? 0.68f : 0.45f, 0f), new GradientAlphaKey(0f, 1f) }
            );
            trail.colorGradient = grad;

            var item = go.AddComponent<FruitItem>();
            SetField(item, "fruitType", (int)fruitType);
            SetField(item, "poolKey", key);
            SetField(item, "basePoints", basePoints);
            SetField(item, "juiceColor", juiceColor);
            SetField(item, "isHazard", isHazard);
            SetField(item, "isGoldenStarfruit", isGoldenStarfruit);
            SetField(item, "isHeartPickup", isHeartPickup);
            SetField(item, "baseScale", baseScale);

            // Put all falling items (fruits, bombs, hearts) on FallingItem layer so they bounce off ScreenWalls
            SetLayerRecursively(go, LayerMask.NameToLayer("FallingItem"));

            string path = $"{PrefabsFolder}/{key}.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        // ------------------------------------------------------------------
        // Floating Text World-Space TMP Prefab
        // ------------------------------------------------------------------
        private static GameObject BuildFloatingTextPrefab(TMP_FontAsset fontAsset, Material outlineMat)
        {
            GameObject go = new GameObject("FloatingTextPopup");
            var tmp = go.AddComponent<TMPro.TextMeshPro>();
            if (fontAsset != null) tmp.font = fontAsset;
            if (outlineMat != null) tmp.fontSharedMaterial = outlineMat;
            tmp.text = "+10";
            tmp.fontSize = 5.6f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.characterSpacing = 4f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.enableVertexGradient = true;
            tmp.colorGradient = new VertexGradient(
                new Color(1.00f, 0.99f, 0.72f, 1f),
                new Color(1.00f, 0.99f, 0.72f, 1f),
                new Color(1.00f, 0.76f, 0.08f, 1f),
                new Color(1.00f, 0.76f, 0.08f, 1f)
            );
            tmp.sortingOrder = 25;

            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(5.6f, 1.8f);

            var popup = go.AddComponent<FloatingTextPopup>();
            SetField(popup, "poolKey", "FloatingText");

            string path = $"{PrefabsFolder}/FloatingTextPopup.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        // ------------------------------------------------------------------
        // MainScene.unity Assembly
        // ------------------------------------------------------------------
        private static void BuildMainScene(
            GameObject basketPrefab,
            Dictionary<string, GameObject> fruitPrefabs,
            GameObject floatingTextPrefab,
            PhysicsMaterial2D wallBounceMat,
            Material spriteMat,
            Material particleMat,
            TMP_FontAsset arcadeFont,
            TMP_FontAsset antonFont,
            TMP_FontAsset oswaldFont,
            TMP_FontAsset subFont,
            Material outlineMat,
            Material cleanArcadeMat,
            Material cleanOswaldMat,
            Material subOutlineMat,
            ThemeDefinition[] themes)
        {
            ThemeDefinition defaultTheme = (themes != null && themes.Length > 0) ? themes[0] : null;
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Main Camera (9:16 portrait target, Ortho Size = 5)
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = defaultTheme != null ? defaultTheme.cameraClearColor : Hex("#FFF4DC");
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<UniversalAdditionalCameraData>();
            var cameraShake = camGo.AddComponent<CameraShake>();

            // 2. Global Light 2D (URP 2D safety)
            GameObject lightGo = new GameObject("Global Light 2D");
            var light2D = lightGo.AddComponent<Light2D>();
            light2D.lightType = Light2D.LightType.Global;
            light2D.color = Color.white;
            light2D.intensity = 1f;

            // 3. Environment (Sky-to-Meadow Background + Event Overlay + Drifting Parallax Clouds + Shockwave + Screen Bounce Walls)
            GameObject envRoot = new GameObject("Environment");

            Sprite defaultBgSp = (defaultTheme != null && defaultTheme.backgroundSprite != null) ? defaultTheme.backgroundSprite : LoadSprite("BgGradient.png");
            Sprite defaultBasketSp = (defaultTheme != null && defaultTheme.basketSprite != null) ? defaultTheme.basketSprite : LoadSprite("Basket.png");

            GameObject bgGo = new GameObject("Background");
            bgGo.transform.SetParent(envRoot.transform, false);
            bgGo.transform.position = new Vector3(0f, 0f, 5f);
            bgGo.transform.localScale = new Vector3(1.04f, 1.04f, 1f);
            var bgSr = bgGo.AddComponent<SpriteRenderer>();
            bgSr.sprite = defaultBgSp;
            if (spriteMat != null) bgSr.sharedMaterial = spriteMat;
            bgSr.sortingOrder = -10;

            // Subtle hype-only spinning rays (hidden during calm gameplay; fades in on Stack >= 5 or MEGA/FEAST)
            GameObject centerBurstGo = new GameObject("BgCenterSunburst");
            centerBurstGo.transform.SetParent(envRoot.transform, false);
            centerBurstGo.transform.position = new Vector3(0f, -1.2f, 4.95f);
            centerBurstGo.transform.localScale = new Vector3(2.45f, 2.45f, 1f);
            var centerBurstSr = centerBurstGo.AddComponent<SpriteRenderer>();
            centerBurstSr.sprite = LoadSprite("UI_Starburst.png");
            if (spriteMat != null) centerBurstSr.sharedMaterial = spriteMat;
            centerBurstSr.color = new Color(1.00f, 0.94f, 0.72f, 0f);
            centerBurstSr.sortingOrder = -9;
            centerBurstGo.AddComponent<SlowSpin2D>();

            GameObject bgOverlayGo = new GameObject("BackgroundOverlay");
            bgOverlayGo.transform.SetParent(envRoot.transform, false);
            bgOverlayGo.transform.position = new Vector3(0f, 0f, 4.9f);
            bgOverlayGo.transform.localScale = new Vector3(1.04f, 1.04f, 1f);
            var bgOverlaySr = bgOverlayGo.AddComponent<SpriteRenderer>();
            bgOverlaySr.sprite = defaultBgSp;
            if (spriteMat != null) bgOverlaySr.sharedMaterial = spriteMat;
            bgOverlaySr.color = new Color(1f, 1f, 1f, 0f);
            bgOverlaySr.sortingOrder = -9;

            GameObject shockwaveGo = new GameObject("EventShockwaveRing");
            shockwaveGo.transform.SetParent(envRoot.transform, false);
            shockwaveGo.transform.position = Vector3.zero;
            var shockwaveSr = shockwaveGo.AddComponent<SpriteRenderer>();
            shockwaveSr.sprite = LoadSprite("Events/EventShockwaveRing.png");
            if (spriteMat != null) shockwaveSr.sharedMaterial = spriteMat;
            shockwaveSr.color = new Color(1f, 1f, 1f, 0f);
            shockwaveSr.sortingOrder = 15;

            GameObject bombShockwaveGo = new GameObject("BombShockwaveRing");
            bombShockwaveGo.transform.SetParent(envRoot.transform, false);
            bombShockwaveGo.transform.position = Vector3.zero;
            var bombShockwaveSr = bombShockwaveGo.AddComponent<SpriteRenderer>();
            bombShockwaveSr.sprite = LoadSprite("Events/EventShockwaveRing.png");
            if (spriteMat != null) bombShockwaveSr.sharedMaterial = spriteMat;
            bombShockwaveSr.color = new Color(1f, 0.42f, 0.08f, 0f);
            bombShockwaveSr.sortingOrder = 16;

            GameObject cloudsRoot = new GameObject("CloudsRoot");
            cloudsRoot.transform.SetParent(envRoot.transform, false);
            var cloudParallax = cloudsRoot.AddComponent<CloudParallax>();
            SetupParallaxClouds(cloudsRoot.transform, cloudParallax, spriteMat);

            // Responsive Screen-Edge Bounce Walls (ignored by Basket layer; ricochets Fruits, Bombs, Hearts)
            GameObject screenWallsGo = new GameObject("ScreenBoundaryWalls");
            screenWallsGo.transform.SetParent(envRoot.transform, false);
            int wallsLayer = LayerMask.NameToLayer("ScreenWalls");
            if (wallsLayer >= 0) screenWallsGo.layer = wallsLayer;

            GameObject leftWallGo = new GameObject("LeftWall");
            leftWallGo.transform.SetParent(screenWallsGo.transform, false);
            if (wallsLayer >= 0) leftWallGo.layer = wallsLayer;
            var leftWallBox = leftWallGo.AddComponent<BoxCollider2D>();
            leftWallBox.sharedMaterial = wallBounceMat;

            GameObject rightWallGo = new GameObject("RightWall");
            rightWallGo.transform.SetParent(screenWallsGo.transform, false);
            if (wallsLayer >= 0) rightWallGo.layer = wallsLayer;
            var rightWallBox = rightWallGo.AddComponent<BoxCollider2D>();
            rightWallBox.sharedMaterial = wallBounceMat;

            var wallBounds = screenWallsGo.AddComponent<ScreenWallBounds>();
            SetField(wallBounds, "targetCamera", cam);
            SetField(wallBounds, "leftWall", leftWallBox);
            SetField(wallBounds, "rightWall", rightWallBox);
            SetField(wallBounds, "wallBounceMaterial", wallBounceMat);
            SetField(wallBounds, "edgeOffset", 0.15f);
            wallBounds.UpdateWallBounds(true);

            // 4. Basket Instance (also serves as the tilted 2.5D cylindrical weave showcase in Main Menu!)
            GameObject basketInstance = (GameObject)PrefabUtility.InstantiatePrefab(basketPrefab);
            basketInstance.transform.position = new Vector3(0f, -3.3f, 0f);
            var basketController = basketInstance.GetComponent<BasketController>();
            SetField(basketController, "mainCamera", cam);
            var basketSellController = basketInstance.GetComponent<BasketSellController>();
            if (basketSellController != null) SetField(basketSellController, "mainCamera", cam);

            // 5. Game Systems
            GameObject systemsRoot = new GameObject("GameSystems");
            var gameManager = systemsRoot.AddComponent<GameManager>();
            var pooler = systemsRoot.AddComponent<ObjectPooler>();
            var spawner = systemsRoot.AddComponent<FruitSpawner>();
            var vfxManager = systemsRoot.AddComponent<JuiceVFXManager>();
            var audioSource = systemsRoot.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            var audioManager = systemsRoot.AddComponent<AudioManager>();
            CatchTheFruit.EditorTools.AudioAssetGenerator.WireAudioManagerInEditor(audioManager);

            // Meta Economy, Mock IAP, Unity Ads & Random Event Systems
            systemsRoot.AddComponent<EconomyManager>();
            systemsRoot.AddComponent<IAPManager>();
            systemsRoot.AddComponent<AdManager>();
            systemsRoot.AddComponent<SkinManager>();
            systemsRoot.AddComponent<GachaManager>();
            var eventManager = systemsRoot.AddComponent<EventManager>();
            var eventTransition = systemsRoot.AddComponent<EventTransitionController>();
            var themeManager = systemsRoot.AddComponent<ThemeManager>();

            // Local Player Telemetry, DDA AI Director & Live Debug HUD (hidden by default; press F3 to toggle)
            DDAConfig ddaConfig = CreateOrLoadDDAConfig();
            var profileManager = systemsRoot.AddComponent<PlayerProfileManager>();
            var difficultyDirector = systemsRoot.AddComponent<DifficultyDirector>();
            var ddaOverlay = systemsRoot.AddComponent<DDADebugOverlay>();
            SetField(ddaOverlay, "showDebugOverlay", false);
            SetField(ddaOverlay, "showToggleButton", false);
            SetField(profileManager, "config", ddaConfig);
            SetField(difficultyDirector, "config", ddaConfig);

            // VFX Particle Systems
            ParticleSystem juiceSplash = CreateJuiceSplashPS(systemsRoot.transform, particleMat);
            ParticleSystem bombExplosion = CreateBombExplosionPS(systemsRoot.transform, particleMat);
            ParticleSystem eventConfetti = CreateEventConfettiPS(systemsRoot.transform, particleMat);

            // Wire ObjectPooler pools
            ConfigureObjectPooler(pooler, fruitPrefabs, floatingTextPrefab);

            // Wire FruitSpawner weights & references
            ConfigureFruitSpawner(spawner, basketController);

            // 6. EventSystem (New Input System!)
            GameObject esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            // 7. Complete Portrait Neo-Pop Sticker Bomb Canvas UI (1080x1920, Match = 0.5)
            UnityEngine.UI.Image damageFlashOverlay;
            UIManager uiManagerRef;
            BuildUICanvas(
                arcadeFont,
                antonFont,
                oswaldFont,
                subFont,
                outlineMat,
                cleanArcadeMat,
                cleanOswaldMat,
                subOutlineMat,
                eventTransition,
                defaultTheme,
                themes,
                out damageFlashOverlay,
                out uiManagerRef);

            // Wire EventManager, EventTransitionController & ThemeManager
            var basketVisual = basketInstance.transform.Find("Visual");
            var basketFrontSr = basketVisual != null ? basketVisual.GetComponent<SpriteRenderer>() : null;
            var basketBackT = basketVisual != null ? basketVisual.Find("BackInterior") : null;
            var basketBackSr = basketBackT != null ? basketBackT.GetComponent<SpriteRenderer>() : null;
            var basketJuiceComp = basketInstance.GetComponent<BasketJuice>();

            SetField(eventManager, "basketController", basketController);
            SetField(eventManager, "transitionController", eventTransition);

            SetField(eventTransition, "baseBgRenderer", bgSr);
            SetField(eventTransition, "overlayBgRenderer", bgOverlaySr);
            SetField(eventTransition, "normalBgSprite", defaultBgSp);
            SetField(eventTransition, "magnetBgSprite", LoadSprite("Events/Bg_Magnet.png"));
            SetField(eventTransition, "frenzyBgSprite", LoadSprite("Events/Bg_Frenzy.png"));
            SetField(eventTransition, "miniBgSprite", LoadSprite("Events/Bg_Mini.png"));
            SetField(eventTransition, "cloudsRoot", cloudsRoot.transform);
            SetField(eventTransition, "basketController", basketController);
            SetField(eventTransition, "basketJuice", basketJuiceComp);
            SetField(eventTransition, "basketFrontRenderer", basketFrontSr);
            Sprite defaultBasketBackSp = (defaultTheme != null && defaultTheme.basketBackSprite != null)
                ? defaultTheme.basketBackSprite
                : LoadSprite("BasketBack.png");
            SetField(eventTransition, "basketBackRenderer", basketBackSr);
            SetField(eventTransition, "normalBasketSprite", defaultBasketSp);
            SetField(eventTransition, "magnetBasketSprite", LoadSprite("Events/Basket_Magnet.png"));
            SetField(eventTransition, "frenzyBasketSprite", LoadSprite("Events/Basket_Frenzy.png"));
            SetField(eventTransition, "miniBasketSprite", LoadSprite("Events/Basket_Mini.png"));
            SetField(eventTransition, "goldBasketSprite", LoadSprite("Events/Basket_Gold.png"));
            SetField(eventTransition, "feastBasketSprite", LoadSprite("Events/Basket_Feast.png"));
            SetField(eventTransition, "normalBasketBackSprite", defaultBasketBackSp);
            SetField(eventTransition, "magnetBasketBackSprite", LoadSprite("Events/BasketBack_Magnet.png"));
            SetField(eventTransition, "frenzyBasketBackSprite", LoadSprite("Events/BasketBack_Frenzy.png"));
            SetField(eventTransition, "miniBasketBackSprite", LoadSprite("Events/BasketBack_Mini.png"));
            SetField(eventTransition, "goldBasketBackSprite", LoadSprite("Events/BasketBack_Gold.png"));
            SetField(eventTransition, "feastBasketBackSprite", LoadSprite("Events/BasketBack_Feast.png"));
            SetField(eventTransition, "mainCamera", cam);
            SetField(eventTransition, "shockwaveRingRenderer", shockwaveSr);
            SetField(eventTransition, "eventConfettiSystem", eventConfetti);

            // Wire ThemeManager (reload assets by path so serialized scene references are always persistent)
            var tmSo = new SerializedObject(themeManager);
            SerializedProperty themesArr = tmSo.FindProperty("themes");
            themesArr.ClearArray();
            string[] themePaths =
            {
                "Assets/Resources/Themes/Theme_SunburstMarket.asset",
                "Assets/Resources/Themes/Theme_NeonArcade.asset",
                "Assets/Resources/Themes/Theme_MangaZine.asset",
                "Assets/Resources/Themes/Theme_MatchaBakery.asset",
                "Assets/Resources/Themes/Theme_PixelArcade.asset",
                "Assets/Resources/Themes/Theme_ClayStudio.asset",
                "Assets/Resources/Themes/Theme_StarlightJelly.asset"
            };
            for (int i = 0; i < themePaths.Length; i++)
            {
                ThemeDefinition assetRef = AssetDatabase.LoadAssetAtPath<ThemeDefinition>(themePaths[i]);
                if (assetRef == null && themes != null && i < themes.Length) assetRef = themes[i];
                themesArr.InsertArrayElementAtIndex(i);
                themesArr.GetArrayElementAtIndex(i).objectReferenceValue = assetRef;
            }
            tmSo.FindProperty("defaultThemeIndex").intValue = 0;
            tmSo.FindProperty("baseBgRenderer").objectReferenceValue = bgSr;
            tmSo.FindProperty("bgCenterSunburst").objectReferenceValue = centerBurstGo;
            tmSo.FindProperty("eventTransitionController").objectReferenceValue = eventTransition;
            tmSo.FindProperty("basketJuice").objectReferenceValue = basketJuiceComp;
            tmSo.FindProperty("basketFrontRenderer").objectReferenceValue = basketFrontSr;
            tmSo.FindProperty("basketBackRenderer").objectReferenceValue = basketBackSr;
            tmSo.FindProperty("cloudsRoot").objectReferenceValue = cloudsRoot;
            tmSo.FindProperty("mainCamera").objectReferenceValue = cam;
            tmSo.ApplyModifiedPropertiesWithoutUndo();

            // Wire GameManager & VFXManager
            SetField(gameManager, "basketController", basketController);
            SetField(gameManager, "fruitSpawner", spawner);
            SetField(gameManager, "objectPooler", pooler);
            SetField(gameManager, "vfxManager", vfxManager);
            SetField(gameManager, "cameraShake", cameraShake);
            SetField(gameManager, "uiManager", uiManagerRef);
            SetField(gameManager, "startTransitionDuration", 0.56f);

            SetField(vfxManager, "juiceSplashSystem", juiceSplash);
            SetField(vfxManager, "bombExplosionSystem", bombExplosion);
            SetField(vfxManager, "bombShockwaveRing", bombShockwaveSr);
            SetField(vfxManager, "damageFlashOverlay", damageFlashOverlay);

            BuildAndWireExtendedModes(systemsRoot, uiManagerRef, defaultTheme);

            EditorSceneManager.SaveScene(scene, MainScenePath);
        }

        private static void SetupParallaxClouds(Transform parent, CloudParallax parallax, Material spriteMat)
        {
            Sprite cloudSprite = LoadSprite("Cloud.png");
            var cloudSpecs = new (string name, Vector3 pos, float scale, float speed, float alpha, float phase)[]
            {
                ("Cloud_Far_1",  new Vector3(-2.1f, 3.85f, 3f), 0.55f, 0.14f, 0.65f, 0.0f),
                ("Cloud_Far_2",  new Vector3(1.9f,  3.15f, 3f), 0.48f, 0.11f, 0.58f, 1.8f),
                ("Cloud_Mid_1",  new Vector3(0.4f,  2.25f, 2f), 0.72f, 0.24f, 0.80f, 3.1f),
                ("Cloud_Mid_2",  new Vector3(-2.8f, 1.35f, 2f), 0.62f, 0.20f, 0.74f, 4.7f),
                ("Cloud_Near_1", new Vector3(2.4f,  4.15f, 1f), 0.84f, 0.34f, 0.88f, 2.4f)
            };

            var so = new SerializedObject(parallax);
            SerializedProperty listProp = so.FindProperty("clouds");
            listProp.ClearArray();

            for (int i = 0; i < cloudSpecs.Length; i++)
            {
                var spec = cloudSpecs[i];
                GameObject cGo = new GameObject(spec.name);
                cGo.transform.SetParent(parent, false);
                cGo.transform.position = spec.pos;
                cGo.transform.localScale = Vector3.one * spec.scale;

                var sr = cGo.AddComponent<SpriteRenderer>();
                sr.sprite = cloudSprite;
                if (spriteMat != null) sr.sharedMaterial = spriteMat;
                sr.color = new Color(1f, 1f, 1f, spec.alpha);
                sr.sortingOrder = -6 + (i / 2);

                listProp.InsertArrayElementAtIndex(i);
                SerializedProperty elem = listProp.GetArrayElementAtIndex(i);
                elem.FindPropertyRelative("cloudTransform").objectReferenceValue = cGo.transform;
                elem.FindPropertyRelative("speed").floatValue = spec.speed;
                elem.FindPropertyRelative("bobAmplitude").floatValue = 0.07f;
                elem.FindPropertyRelative("bobFrequency").floatValue = 0.55f + i * 0.08f;
                elem.FindPropertyRelative("baseY").floatValue = spec.pos.y;
                elem.FindPropertyRelative("phaseOffset").floatValue = spec.phase;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static ParticleSystem CreateJuiceSplashPS(Transform parent, Material particleMat)
        {
            GameObject go = new GameObject("JuiceSplashVFX");
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.6f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.55f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 5.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.28f);
            main.gravityModifier = 1.6f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 120;

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.16f;

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            AnimationCurve sizeCurve = new AnimationCurve(
                new Keyframe(0f, 1f),
                new Keyframe(0.7f, 0.7f),
                new Keyframe(1f, 0f)
            );
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = particleMat;
            renderer.sortingOrder = 18;
            return ps;
        }

        private static ParticleSystem CreateBombExplosionPS(Transform parent, Material particleMat)
        {
            GameObject go = new GameObject("BombExplosionVFX");
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.8f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.72f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3.5f, 8.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.55f);
            main.gravityModifier = 0.8f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1f, 0.22f, 0.08f, 1f),
                new Color(1f, 0.85f, 0.16f, 1f)
            );
            main.maxParticles = 160;

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.25f;

            var colorOverLife = ps.colorOverLifetime;
            colorOverLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.92f, 0.3f), 0f), new GradientColorKey(new Color(1f, 0.3f, 0.08f), 0.45f), new GradientColorKey(new Color(0.2f, 0.18f, 0.18f), 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.6f), new GradientAlphaKey(0f, 1f) }
            );
            colorOverLife.color = new ParticleSystem.MinMaxGradient(grad);

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.1f));

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = particleMat;
            renderer.sortingOrder = 20;
            return ps;
        }

        private static ParticleSystem CreateEventConfettiPS(Transform parent, Material particleMat)
        {
            GameObject go = new GameObject("EventConfettiVFX");
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 1.2f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.65f, 1.35f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 7.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.34f);
            main.gravityModifier = 0.75f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 200;

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 2.4f;

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.6f),
                new Keyframe(0.25f, 1.15f),
                new Keyframe(1f, 0f)
            ));

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = particleMat;
            renderer.sortingOrder = 19;
            return ps;
        }

        private static void ConfigureObjectPooler(ObjectPooler pooler, Dictionary<string, GameObject> fruitPrefabs, GameObject floatingTextPrefab)
        {
            var so = new SerializedObject(pooler);
            SerializedProperty poolsProp = so.FindProperty("pools");
            poolsProp.ClearArray();

            var entries = new List<(string key, GameObject prefab, int init, int max)>
            {
                ("Apple", fruitPrefabs["Apple"], 14, 72),
                ("Banana", fruitPrefabs["Banana"], 14, 72),
                ("Orange", fruitPrefabs["Orange"], 14, 72),
                ("Watermelon", fruitPrefabs["Watermelon"], 8, 40),
                ("Strawberry", fruitPrefabs["Strawberry"], 14, 72),
                ("GoldenStarfruit", fruitPrefabs["GoldenStarfruit"], 6, 18),
                ("Bomb", fruitPrefabs["Bomb"], 6, 20),
                ("Heart", fruitPrefabs["Heart"], 4, 12),
                ("FloatingText", floatingTextPrefab, 18, 60)
            };

            for (int i = 0; i < entries.Count; i++)
            {
                poolsProp.InsertArrayElementAtIndex(i);
                SerializedProperty elem = poolsProp.GetArrayElementAtIndex(i);
                elem.FindPropertyRelative("key").stringValue = entries[i].key;
                elem.FindPropertyRelative("prefab").objectReferenceValue = entries[i].prefab;
                elem.FindPropertyRelative("initialSize").intValue = entries[i].init;
                elem.FindPropertyRelative("maxSize").intValue = entries[i].max;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigureFruitSpawner(FruitSpawner spawner, BasketController basketController)
        {
            var so = new SerializedObject(spawner);
            SerializedProperty listProp = so.FindProperty("regularFruits");
            listProp.ClearArray();

            var weights = new (string key, float weight)[]
            {
                ("Apple", 1.25f),
                ("Orange", 1.20f),
                ("Banana", 1.05f),
                ("Strawberry", 1.00f),
                ("Watermelon", 0.65f)
            };

            for (int i = 0; i < weights.Length; i++)
            {
                listProp.InsertArrayElementAtIndex(i);
                SerializedProperty elem = listProp.GetArrayElementAtIndex(i);
                elem.FindPropertyRelative("poolKey").stringValue = weights[i].key;
                elem.FindPropertyRelative("weight").floatValue = weights[i].weight;
            }

            so.FindProperty("basketController").objectReferenceValue = basketController;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ------------------------------------------------------------------
        // Portrait uGUI Canvas (1080x1920, Match = 0.5) — NEO-POP STICKER BOMB
        // NO rounded-rect soup, NO glossy pills, NO thick muddy outlines!
        // Sharp cutouts, -6°..+5° tilts, hard offset shadows (+10, -10), bold ink borders.
        // ------------------------------------------------------------------
        private static void BuildUICanvas(
            TMP_FontAsset arcadeFont,
            TMP_FontAsset antonFont,
            TMP_FontAsset oswaldFont,
            TMP_FontAsset subFont,
            Material outlineMat,
            Material cleanArcadeMat,
            Material cleanOswaldMat,
            Material subOutlineMat,
            EventTransitionController eventTransition,
            ThemeDefinition defaultTheme,
            ThemeDefinition[] themes,
            out UnityEngine.UI.Image damageFlashOverlay,
            out UIManager uiManagerOut)
        {
            Sprite neoStickerSprite = LoadSprite("UI/UI_NeoSticker.png");
            Sprite neoFrameSprite = LoadSprite("UI/UI_NeoFrame.png");
            Sprite slantedTickSprite = LoadSprite("UI/UI_SlantedTick.png");
            Sprite diagonalTabSprite = LoadSprite("UI/UI_DiagonalTab.png");
            Sprite starburstSprite = LoadSprite("UI_Starburst.png");
            Sprite coinIconSprite = LoadSprite("UI/CoinIcon.png") ?? LoadSprite("UI_CoinIcon.png");
            Sprite adPlayIconSprite = LoadSprite("UI/AdPlayIcon.png");
            Sprite radialRingSprite = LoadSprite("UI/RadialRing.png");
            Sprite soundOnSprite = LoadSprite("UI_SoundOn.png");
            Sprite soundOffSprite = LoadSprite("UI_SoundOff.png");
            Sprite heartFull = LoadSprite("HeartFull.png");
            Sprite heartEmpty = LoadSprite("HeartEmpty.png");
            Sprite heartPickup = LoadSprite("HeartPickup.png");

            Color primaryBg = defaultTheme != null ? defaultTheme.primaryBgColor : Hex("#FFF4DC");
            Color inkCol = defaultTheme != null ? defaultTheme.inkAndSecondaryColor : Hex("#18222E");
            Color stripCol = defaultTheme != null ? defaultTheme.secondaryStripColor : Hex("#2EA8FF");
            Color accentCol = defaultTheme != null ? defaultTheme.accentColor : Hex("#FF3B4E");
            Color popYellow = defaultTheme != null ? defaultTheme.secondaryAccentColor : Hex("#FFD720");
            Color shadowCol = defaultTheme != null ? defaultTheme.shadowColor : Hex("#18222E");
            Color textOnPrimary = defaultTheme != null ? defaultTheme.textOnPrimaryColor : inkCol;
            Color textOnInk = defaultTheme != null ? defaultTheme.textOnInkColor : primaryBg;
            Color textOnAccent = defaultTheme != null ? defaultTheme.textOnAccentColor : Color.white;
            Color dimCol = defaultTheme != null ? defaultTheme.dimBackdropColor : new Color(0.094f, 0.133f, 0.180f, 0.62f);

            GameObject canvasGo = new GameObject("UICanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            var scaler = canvasGo.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            var uiManager = canvasGo.AddComponent<UIManager>();
            uiManagerOut = uiManager;
            var shopUI = canvasGo.AddComponent<ShopUI>();

            // 1. Red Damage Vignette Overlay (edge-to-edge full screen, non-blocking)
            GameObject flashGo = CreateUIObject("DamageFlashOverlay", canvasGo.transform);
            StretchFull(flashGo.GetComponent<RectTransform>());
            damageFlashOverlay = flashGo.AddComponent<UnityEngine.UI.Image>();
            damageFlashOverlay.color = new Color(0.95f, 0.08f, 0.08f, 0f);
            damageFlashOverlay.raycastTarget = false;

            // 2. HUD_SafeArea Container (Gameplay Top Bar)
            GameObject hudSafeArea = CreateUIObject("HUD_SafeArea", canvasGo.transform);
            StretchFull(hudSafeArea.GetComponent<RectTransform>());
            var safeAreaFitter = hudSafeArea.AddComponent<SafeAreaFitter>();
            SetField(safeAreaFitter, "topPadding", 16f);

            GameObject topBar = CreateUIObject("TopBarPanel", hudSafeArea.transform);
            RectTransform topBarRt = topBar.GetComponent<RectTransform>();
            topBarRt.anchorMin = new Vector2(0f, 1f);
            topBarRt.anchorMax = new Vector2(1f, 1f);
            topBarRt.pivot = new Vector2(0.5f, 1f);
            topBarRt.anchoredPosition = Vector2.zero;
            topBarRt.sizeDelta = new Vector2(-40f, 240f);
            var topBarCG = topBar.AddComponent<CanvasGroup>();

            // Score Starburst behind Score Sticker (pops on payout)
            GameObject starburstGo = CreateUIObject("ScoreStarburst", topBar.transform);
            RectTransform starburstRt = starburstGo.GetComponent<RectTransform>();
            starburstRt.anchorMin = new Vector2(0f, 1f);
            starburstRt.anchorMax = new Vector2(0f, 1f);
            starburstRt.pivot = new Vector2(0.5f, 0.5f);
            starburstRt.anchoredPosition = new Vector2(150f, -84f);
            starburstRt.sizeDelta = new Vector2(360f, 230f);
            var starburstImg = starburstGo.AddComponent<UnityEngine.UI.Image>();
            starburstImg.sprite = starburstSprite;
            starburstImg.color = new Color(1.00f, 0.88f, 0.20f, 0f);
            starburstImg.raycastTarget = false;

            // Top-Left: Sharp Tilted Neo-Pop Score Sticker (hard offset shadow!)
            GameObject scoreCard = CreateNeoStickerPanel("ScoreCard", topBar.transform, neoStickerSprite, neoFrameSprite,
                primaryBg, inkCol, shadowCol, new Vector2(10f, -10f), -2.5f,
                ThemeColorRole.PrimaryBg, ThemeColorRole.InkSecondary, ThemeColorRole.Shadow);
            RectTransform scoreCardRt = scoreCard.GetComponent<RectTransform>();
            scoreCardRt.anchorMin = new Vector2(0f, 1f);
            scoreCardRt.anchorMax = new Vector2(0f, 1f);
            scoreCardRt.pivot = new Vector2(0.5f, 0.5f);
            scoreCardRt.anchoredPosition = new Vector2(148f, -80f);
            scoreCardRt.sizeDelta = new Vector2(276f, 136f);

            var scoreText = CreateCleanTMP("ScoreText", scoreCard.transform, antonFont, "0", 74f,
                textOnPrimary, TextAlignmentOptions.Center, cleanArcadeMat, 1.5f);
            AddThemeElement(scoreText.gameObject, true, ThemeColorRole.TextOnPrimary);
            RectTransform scoreTextRt = scoreText.rectTransform;
            scoreTextRt.anchorMin = new Vector2(0f, 0.30f);
            scoreTextRt.anchorMax = new Vector2(1f, 0.96f);
            scoreTextRt.offsetMin = Vector2.zero;
            scoreTextRt.offsetMax = Vector2.zero;

            // Small high-contrast BEST strip pinned bottom of Score Sticker
            GameObject bestStrip = CreateNeoStickerPanel("BestStrip", scoreCard.transform, neoStickerSprite, null,
                inkCol, inkCol, shadowCol, Vector2.zero, 0f,
                ThemeColorRole.InkSecondary, ThemeColorRole.InkSecondary, ThemeColorRole.Shadow);
            RectTransform bsRt = bestStrip.GetComponent<RectTransform>();
            bsRt.anchorMin = new Vector2(0.06f, 0.04f);
            bsRt.anchorMax = new Vector2(0.94f, 0.32f);
            bsRt.offsetMin = Vector2.zero;
            bsRt.offsetMax = Vector2.zero;
            var bestText = CreateCleanTMP("HighScoreText", bestStrip.transform, oswaldFont, "BEST 0", 24f,
                textOnInk, TextAlignmentOptions.Center, cleanOswaldMat, 2.0f);
            AddThemeElement(bestText.gameObject, true, ThemeColorRole.TextOnInk);
            StretchFull(bestText.rectTransform);

            // Top-Center (Lives Mode): Hearts Row
            GameObject heartsRow = CreateUIObject("HeartsRow", topBar.transform);
            RectTransform heartsRt = heartsRow.GetComponent<RectTransform>();
            heartsRt.anchorMin = new Vector2(0.5f, 1f);
            heartsRt.anchorMax = new Vector2(0.5f, 1f);
            heartsRt.pivot = new Vector2(0.5f, 1f);
            heartsRt.anchoredPosition = new Vector2(36f, -34f);
            heartsRt.sizeDelta = new Vector2(216f, 68f);

            var hlg = heartsRow.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hlg.spacing = 10f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;

            var heartImages = new UnityEngine.UI.Image[3];
            for (int i = 0; i < 3; i++)
            {
                GameObject hGo = CreateUIObject($"Heart_{i + 1}", heartsRow.transform);
                hGo.GetComponent<RectTransform>().sizeDelta = new Vector2(64f, 64f);
                var img = hGo.AddComponent<UnityEngine.UI.Image>();
                img.sprite = heartFull;
                img.preserveAspect = true;
                img.raycastTarget = false;
                heartImages[i] = img;
            }

            // Top-Center (Timed30s Mode): Sharp Tilted Timer Sticker
            GameObject timerContainer = CreateNeoStickerPanel("TimerContainer", topBar.transform, neoStickerSprite, neoFrameSprite,
                inkCol, inkCol, shadowCol, new Vector2(8f, -8f), 2f,
                ThemeColorRole.InkSecondary, ThemeColorRole.InkSecondary, ThemeColorRole.Shadow);
            RectTransform timerRt = timerContainer.GetComponent<RectTransform>();
            timerRt.anchorMin = new Vector2(0.5f, 1f);
            timerRt.anchorMax = new Vector2(0.5f, 1f);
            timerRt.pivot = new Vector2(0.5f, 1f);
            timerRt.anchoredPosition = new Vector2(36f, -18f);
            timerRt.sizeDelta = new Vector2(236f, 98f);

            var timerText = CreateCleanTMP("TimerText", timerContainer.transform, antonFont, "00:30.0", 50f,
                textOnInk, TextAlignmentOptions.Center, cleanArcadeMat, 1.5f);
            StretchFull(timerText.rectTransform);
            timerContainer.SetActive(false);

            // Top-Right: Sharp Square Mute & Pause Stickers
            var pauseBtn = CreateNeoButton("PauseButton", topBar.transform, neoStickerSprite, neoFrameSprite,
                antonFont, "||", 42f, accentCol, textOnAccent, inkCol, shadowCol, new Vector2(90f, 90f),
                new Vector2(7f, -7f), 2.5f, cleanArcadeMat,
                ThemeColorRole.Accent, ThemeColorRole.InkSecondary, ThemeColorRole.Shadow, ThemeColorRole.TextOnAccent);
            RectTransform pauseBtnRt = pauseBtn.GetComponent<RectTransform>();
            pauseBtnRt.anchorMin = new Vector2(1f, 1f);
            pauseBtnRt.anchorMax = new Vector2(1f, 1f);
            pauseBtnRt.pivot = new Vector2(1f, 1f);
            pauseBtnRt.anchoredPosition = new Vector2(-6f, -18f);

            UnityEngine.UI.Image muteIconImg;
            var muteBtn = CreateNeoIconButton("MuteButton", topBar.transform, neoStickerSprite, neoFrameSprite,
                soundOnSprite, stripCol, inkCol, shadowCol, new Vector2(90f, 90f), new Vector2(7f, -7f), -2.5f,
                out muteIconImg, ThemeColorRole.SecondaryStrip, ThemeColorRole.InkSecondary, ThemeColorRole.Shadow);
            RectTransform muteBtnRt = muteBtn.GetComponent<RectTransform>();
            muteBtnRt.anchorMin = new Vector2(1f, 1f);
            muteBtnRt.anchorMax = new Vector2(1f, 1f);
            muteBtnRt.pivot = new Vector2(1f, 1f);
            muteBtnRt.anchoredPosition = new Vector2(-112f, -18f);

            // Below Top Row: Crisp Neo-Pop Stack Badge (no rounded pill!)
            GameObject comboBadge = CreateNeoStickerPanel("ComboBadge", topBar.transform, neoStickerSprite, neoFrameSprite,
                inkCol, inkCol, shadowCol, new Vector2(8f, -8f), -1.5f,
                ThemeColorRole.InkSecondary, ThemeColorRole.InkSecondary, ThemeColorRole.Shadow);
            var comboBadgeImage = comboBadge.GetComponent<UnityEngine.UI.Image>();
            RectTransform comboRt = comboBadge.GetComponent<RectTransform>();
            comboRt.anchorMin = new Vector2(0.5f, 0f);
            comboRt.anchorMax = new Vector2(0.5f, 0f);
            comboRt.pivot = new Vector2(0.5f, 0f);
            comboRt.anchoredPosition = new Vector2(0f, 6f);
            comboRt.sizeDelta = new Vector2(460f, 62f);
            var comboText = CreateCleanTMP("ComboText", comboBadge.transform, oswaldFont, "STACK 0", 30f,
                Color.white, TextAlignmentOptions.Center, cleanOswaldMat, 2.0f);
            StretchFull(comboText.rectTransform);
            comboBadge.SetActive(false);

            topBar.SetActive(false);

            // Active Event Bar Strip right below TopBarPanel
            GameObject activeEventPill = CreateNeoStickerPanel("ActiveEventPill", hudSafeArea.transform, neoStickerSprite, neoFrameSprite,
                accentCol, inkCol, shadowCol, new Vector2(8f, -8f), 1.5f,
                ThemeColorRole.Accent, ThemeColorRole.InkSecondary, ThemeColorRole.Shadow);
            var activeEventPillBg = activeEventPill.GetComponent<UnityEngine.UI.Image>();
            RectTransform aepRt = activeEventPill.GetComponent<RectTransform>();
            aepRt.anchorMin = new Vector2(0.5f, 1f);
            aepRt.anchorMax = new Vector2(0.5f, 1f);
            aepRt.pivot = new Vector2(0.5f, 1f);
            aepRt.anchoredPosition = new Vector2(0f, -258f);
            aepRt.sizeDelta = new Vector2(660f, 60f);
            var activeEventPillText = CreateCleanTMP("ActiveEventPillText", activeEventPill.transform, antonFont, "MINI  •  4.0s", 32f,
                Color.white, TextAlignmentOptions.Center, cleanArcadeMat, 2.0f);
            StretchFull(activeEventPillText.rectTransform);
            activeEventPill.SetActive(false);

            // Full-Width Diagonal Event Banner Slide-In
            GameObject eventBanner = CreateNeoStickerPanel("EventBanner", hudSafeArea.transform, neoStickerSprite, neoFrameSprite,
                accentCol, inkCol, shadowCol, new Vector2(12f, -12f), -3f,
                ThemeColorRole.Accent, ThemeColorRole.InkSecondary, ThemeColorRole.Shadow);
            var eventBannerBg = eventBanner.GetComponent<UnityEngine.UI.Image>();
            RectTransform ebRt = eventBanner.GetComponent<RectTransform>();
            ebRt.anchorMin = new Vector2(0.5f, 0.65f);
            ebRt.anchorMax = new Vector2(0.5f, 0.65f);
            ebRt.pivot = new Vector2(0.5f, 0.5f);
            ebRt.anchoredPosition = Vector2.zero;
            ebRt.sizeDelta = new Vector2(1020f, 196f);

            var ebTitle = CreateCleanTMP("EventBannerTitle", eventBanner.transform, antonFont, "MAGNET", 86f,
                Color.white, TextAlignmentOptions.Center, cleanArcadeMat, 3.0f);
            ebTitle.rectTransform.anchorMin = new Vector2(0f, 0.36f);
            ebTitle.rectTransform.anchorMax = new Vector2(1f, 0.94f);
            ebTitle.rectTransform.offsetMin = Vector2.zero;
            ebTitle.rectTransform.offsetMax = Vector2.zero;

            var ebSub = CreateCleanTMP("EventBannerSub", eventBanner.transform, oswaldFont, "PULLS FRUIT IN!", 30f,
                popYellow, TextAlignmentOptions.Center, cleanOswaldMat, 2.0f);
            ebSub.rectTransform.anchorMin = new Vector2(0f, 0.08f);
            ebSub.rectTransform.anchorMax = new Vector2(1f, 0.40f);
            ebSub.rectTransform.offsetMin = Vector2.zero;
            ebSub.rectTransform.offsetMax = Vector2.zero;
            eventBanner.SetActive(false);

            // Full-screen non-blocking HUD FX Layer
            GameObject hudFxLayerGo = CreateUIObject("HudFxLayer", canvasGo.transform);
            RectTransform hudFxLayerRt = hudFxLayerGo.GetComponent<RectTransform>();
            StretchFull(hudFxLayerRt);

            // ------------------------------------------------------------------
            // 3. MAIN MENU — NEO-POP STICKER BOMB (One-Handed Portrait Layout)
            // Huge real basket low-right, giant tilted PLAY sticker overlapping rim,
            // 2 diagonal tabs protruding from left edge (30S / SHOP), NO leaf clipart, NO hint line!
            // ------------------------------------------------------------------
            GameObject mainMenu = CreateUIObject("MainMenuPanel", canvasGo.transform);
            StretchFull(mainMenu.GetComponent<RectTransform>());
            var mainMenuCG = mainMenu.AddComponent<CanvasGroup>();
            var menuDim = mainMenu.AddComponent<UnityEngine.UI.Image>();
            menuDim.color = new Color(0f, 0f, 0f, 0f);
            menuDim.raycastTarget = false;

            GameObject menuSafe = CreateUIObject("MenuSafeContent", mainMenu.transform);
            StretchFull(menuSafe.GetComponent<RectTransform>());
            var menuSafeFitter = menuSafe.AddComponent<SafeAreaFitter>();
            SetField(menuSafeFitter, "topPadding", 20f);

            // Top-Left Quick Theme Switch Chip (opposite the single Top-Right Coin Sticker)
            var quickThemeBtn = CreateNeoButton("QuickThemeButton", menuSafe.transform, neoStickerSprite, neoFrameSprite,
                oswaldFont, defaultTheme != null ? defaultTheme.shortTabLabel : "SUNBURST", 28f,
                inkCol, textOnInk, inkCol, shadowCol, new Vector2(216f, 68f),
                new Vector2(6f, -6f), -3f, cleanOswaldMat,
                ThemeColorRole.InkSecondary, ThemeColorRole.InkSecondary, ThemeColorRole.Shadow, ThemeColorRole.TextOnInk);
            RectTransform qtRt = quickThemeBtn.GetComponent<RectTransform>();
            qtRt.anchorMin = new Vector2(0f, 1f);
            qtRt.anchorMax = new Vector2(0f, 1f);
            qtRt.pivot = new Vector2(0f, 1f);
            qtRt.anchoredPosition = new Vector2(26f, -24f);
            var quickThemeLabel = quickThemeBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>();

            // Stacked Sticker Arcade Title Logo — tightly locked "CATCH THE" + huge "FRUIT!" (NO leaves!)
            GameObject titleBanner = CreateUIObject("TitleLogo", menuSafe.transform);
            titleBanner.AddComponent<CanvasGroup>();
            RectTransform titleRt = titleBanner.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0.5f, 0.78f);
            titleRt.anchorMax = new Vector2(0.5f, 0.78f);
            titleRt.pivot = new Vector2(0.5f, 0.5f);
            titleRt.anchoredPosition = Vector2.zero;
            titleRt.sizeDelta = new Vector2(960f, 340f);

            // Top Ink Sticker Strip: "CATCH THE" tightly spaced
            GameObject catchStrip = CreateNeoStickerPanel("CatchTheStrip", titleBanner.transform, neoStickerSprite, neoFrameSprite,
                inkCol, inkCol, shadowCol, new Vector2(10f, -10f), -4f,
                ThemeColorRole.InkSecondary, ThemeColorRole.InkSecondary, ThemeColorRole.Shadow);
            RectTransform csRt = catchStrip.GetComponent<RectTransform>();
            csRt.anchoredPosition = new Vector2(-38f, 118f);
            csRt.sizeDelta = new Vector2(610f, 118f);

            var catchTheTmp = CreateCleanTMP("TitleCatchThe", catchStrip.transform, antonFont, "CATCH THE", 92f,
                textOnInk, TextAlignmentOptions.Center, cleanArcadeMat, 1.5f);
            AddThemeElement(catchTheTmp.gameObject, true, ThemeColorRole.TextOnInk);
            StretchFull(catchTheTmp.rectTransform);

            // Huge Accent Sticker Stamp overlapping underneath: "FRUIT!"
            GameObject fruitStrip = CreateNeoStickerPanel("FruitStrip", titleBanner.transform, neoStickerSprite, neoFrameSprite,
                accentCol, inkCol, shadowCol, new Vector2(14f, -14f), 2.5f,
                ThemeColorRole.Accent, ThemeColorRole.InkSecondary, ThemeColorRole.Shadow);
            RectTransform fsRt = fruitStrip.GetComponent<RectTransform>();
            fsRt.anchoredPosition = new Vector2(22f, -48f);
            fsRt.sizeDelta = new Vector2(740f, 196f);

            var fruitTmp = CreateCleanTMP("TitleFruit", fruitStrip.transform, antonFont, "FRUIT!", 174f,
                textOnAccent, TextAlignmentOptions.Center, cleanArcadeMat, 1.0f);
            AddThemeElement(fruitTmp.gameObject, true, ThemeColorRole.TextOnAccent);
            StretchFull(fruitTmp.rectTransform);

            // World Anchor for HUGE Real Basket Showcase — low center-right, bottom grazing lower edge!
            GameObject basketAnchorGo = CreateUIObject("BasketMenuAnchor", menuSafe.transform);
            RectTransform basketAnchorRt = basketAnchorGo.GetComponent<RectTransform>();
            basketAnchorRt.anchorMin = new Vector2(0.64f, 0.145f);
            basketAnchorRt.anchorMax = new Vector2(0.64f, 0.145f);
            basketAnchorRt.pivot = new Vector2(0.5f, 0.5f);
            basketAnchorRt.anchoredPosition = Vector2.zero;
            basketAnchorRt.sizeDelta = new Vector2(260f, 260f);

            // Giant Tilted PLAY Cutout Sticker — overlaps diagonally onto top-left rim of the huge basket!
            TMPro.TextMeshProUGUI doubleTapBestText;
            var doubleTapBtn = CreateNeoPlaySticker("PlayButton", menuSafe.transform, neoStickerSprite, neoFrameSprite,
                antonFont, oswaldFont, cleanArcadeMat, cleanOswaldMat,
                accentCol, popYellow, inkCol, shadowCol, textOnAccent, inkCol,
                out doubleTapBestText);
            doubleTapBtn.gameObject.AddComponent<CanvasGroup>();
            RectTransform playRt = doubleTapBtn.GetComponent<RectTransform>();
            playRt.anchorMin = new Vector2(0.39f, 0.34f);
            playRt.anchorMax = new Vector2(0.39f, 0.34f);
            playRt.pivot = new Vector2(0.5f, 0.5f);
            playRt.anchoredPosition = Vector2.zero;
            playRt.localRotation = Quaternion.Euler(0f, 0f, -6f);

            // Left-Edge Protruding Diagonal Tabs: "30S" and "SHOP" (NO boxes, straight off left edge!)
            TMPro.TextMeshProUGUI timedBestText;
            var timedBtn = CreateNeoLeftTab("ModeBtn_Timed30s", menuSafe.transform, diagonalTabSprite,
                antonFont, oswaldFont, cleanArcadeMat, cleanOswaldMat,
                "30S", stripCol, shadowCol, Color.white, true, out timedBestText,
                ThemeColorRole.SecondaryStrip, ThemeColorRole.Shadow);
            timedBtn.gameObject.AddComponent<CanvasGroup>();
            RectTransform timedRt = timedBtn.GetComponent<RectTransform>();
            timedRt.anchorMin = new Vector2(0f, 0.59f);
            timedRt.anchorMax = new Vector2(0f, 0.59f);
            timedRt.pivot = new Vector2(0f, 0.5f);
            timedRt.anchoredPosition = new Vector2(-12f, 0f);
            timedRt.sizeDelta = new Vector2(300f, 120f);
            timedRt.localRotation = Quaternion.Euler(0f, 0f, -3f);

            TMPro.TextMeshProUGUI unusedShopSub;
            var mainMenuShopBtn = CreateNeoLeftTab("MainMenuShopButton", menuSafe.transform, diagonalTabSprite,
                antonFont, oswaldFont, cleanArcadeMat, cleanOswaldMat,
                "SHOP", inkCol, shadowCol, textOnInk, false, out unusedShopSub,
                ThemeColorRole.InkSecondary, ThemeColorRole.Shadow);
            mainMenuShopBtn.gameObject.AddComponent<CanvasGroup>();
            RectTransform mmsRt = mainMenuShopBtn.GetComponent<RectTransform>();
            mmsRt.anchorMin = new Vector2(0f, 0.495f);
            mmsRt.anchorMax = new Vector2(0f, 0.495f);
            mmsRt.pivot = new Vector2(0f, 0.5f);
            mmsRt.anchoredPosition = new Vector2(-12f, 0f);
            mmsRt.sizeDelta = new Vector2(280f, 108f);
            mmsRt.localRotation = Quaternion.Euler(0f, 0f, 3f);

            // ------------------------------------------------------------------
            // 4. Pause Overlay (Neo-Pop Sticker Card)
            // ------------------------------------------------------------------
            GameObject pausePanel = CreateUIObject("PausePanel", canvasGo.transform);
            StretchFull(pausePanel.GetComponent<RectTransform>());
            var pauseBackdrop = pausePanel.AddComponent<UnityEngine.UI.Image>();
            pauseBackdrop.color = dimCol;
            AddThemeElement(pausePanel, true, ThemeColorRole.DimBackdrop);

            GameObject pauseCard = CreateNeoStickerPanel("PauseCard", pausePanel.transform, neoStickerSprite, neoFrameSprite,
                primaryBg, inkCol, shadowCol, new Vector2(14f, -14f), -1.5f,
                ThemeColorRole.PrimaryBg, ThemeColorRole.InkSecondary, ThemeColorRole.Shadow);
            RectTransform pauseCardRt = pauseCard.GetComponent<RectTransform>();
            pauseCardRt.anchorMin = new Vector2(0.5f, 0.5f);
            pauseCardRt.anchorMax = new Vector2(0.5f, 0.5f);
            pauseCardRt.sizeDelta = new Vector2(720f, 680f);

            var pauseTitle = CreateCleanTMP("PauseTitle", pauseCard.transform, antonFont, "PAUSED", 92f,
                textOnPrimary, TextAlignmentOptions.Center, cleanArcadeMat, 2.0f);
            AddThemeElement(pauseTitle.gameObject, true, ThemeColorRole.TextOnPrimary);
            pauseTitle.rectTransform.anchoredPosition = new Vector2(0f, 224f);
            pauseTitle.rectTransform.sizeDelta = new Vector2(600f, 110f);

            var pauseModeTitle = CreateCleanTMP("PauseModeTitle", pauseCard.transform, oswaldFont, "DOUBLE-TAP SELL", 32f,
                accentCol, TextAlignmentOptions.Center, cleanOswaldMat, 2.5f);
            AddThemeElement(pauseModeTitle.gameObject, true, ThemeColorRole.Accent);
            pauseModeTitle.rectTransform.anchoredPosition = new Vector2(0f, 146f);
            pauseModeTitle.rectTransform.sizeDelta = new Vector2(560f, 48f);

            var resumeBtn = CreateNeoButton("ResumeButton", pauseCard.transform, neoStickerSprite, neoFrameSprite,
                antonFont, "RESUME", 56f, Hex("#1CC962"), Color.white, inkCol, shadowCol, new Vector2(520f, 118f),
                new Vector2(9f, -9f), 1.5f, cleanArcadeMat);
            resumeBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 36f);

            var pauseRestartBtn = CreateNeoButton("RestartButton", pauseCard.transform, neoStickerSprite, neoFrameSprite,
                antonFont, "RESTART", 52f, accentCol, Color.white, inkCol, shadowCol, new Vector2(520f, 112f),
                new Vector2(9f, -9f), -1.5f, cleanArcadeMat,
                ThemeColorRole.Accent, ThemeColorRole.InkSecondary, ThemeColorRole.Shadow, ThemeColorRole.TextOnAccent);
            pauseRestartBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -104f);

            var pauseMenuBtn = CreateNeoButton("MainMenuButton", pauseCard.transform, neoStickerSprite, neoFrameSprite,
                antonFont, "MENU", 48f, inkCol, textOnInk, inkCol, shadowCol, new Vector2(520f, 106f),
                new Vector2(9f, -9f), 1.0f, cleanArcadeMat,
                ThemeColorRole.InkSecondary, ThemeColorRole.InkSecondary, ThemeColorRole.Shadow, ThemeColorRole.TextOnInk);
            pauseMenuBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -238f);
            pausePanel.SetActive(false);

            // ------------------------------------------------------------------
            // 5. Game Over Panel (Neo-Pop Sticker Bomb)
            // ------------------------------------------------------------------
            GameObject gameOverPanel = CreateUIObject("GameOverPanel", canvasGo.transform);
            StretchFull(gameOverPanel.GetComponent<RectTransform>());
            var goBackdrop = gameOverPanel.AddComponent<UnityEngine.UI.Image>();
            goBackdrop.color = dimCol;
            AddThemeElement(gameOverPanel, true, ThemeColorRole.DimBackdrop);

            GameObject goCard = CreateNeoStickerPanel("GameOverCard", gameOverPanel.transform, neoStickerSprite, neoFrameSprite,
                primaryBg, inkCol, shadowCol, new Vector2(14f, -14f), 1.5f,
                ThemeColorRole.PrimaryBg, ThemeColorRole.InkSecondary, ThemeColorRole.Shadow);
            RectTransform goCardRt = goCard.GetComponent<RectTransform>();
            goCardRt.anchorMin = new Vector2(0.5f, 0.5f);
            goCardRt.anchorMax = new Vector2(0.5f, 0.5f);
            goCardRt.sizeDelta = new Vector2(820f, 1020f);

            GameObject goModePill = CreateNeoStickerPanel("GameOverModeTag", goCard.transform, neoStickerSprite, neoFrameSprite,
                inkCol, inkCol, shadowCol, new Vector2(6f, -6f), -2.5f,
                ThemeColorRole.InkSecondary, ThemeColorRole.InkSecondary, ThemeColorRole.Shadow);
            RectTransform gmpRt = goModePill.GetComponent<RectTransform>();
            gmpRt.anchoredPosition = new Vector2(0f, 430f);
            gmpRt.sizeDelta = new Vector2(420f, 62f);
            var goModeBadgeText = CreateCleanTMP("GameOverModeText", goModePill.transform, oswaldFont, "CLASSIC", 32f,
                textOnInk, TextAlignmentOptions.Center, cleanOswaldMat, 2.5f);
            AddThemeElement(goModeBadgeText.gameObject, true, ThemeColorRole.TextOnInk);
            StretchFull(goModeBadgeText.rectTransform);

            var goTitle = CreateCleanTMP("GameOverTitle", goCard.transform, antonFont, "ROUND OVER", 86f,
                accentCol, TextAlignmentOptions.Center, cleanArcadeMat, 2.0f);
            AddThemeElement(goTitle.gameObject, true, ThemeColorRole.Accent);
            goTitle.rectTransform.anchoredPosition = new Vector2(0f, 336f);
            goTitle.rectTransform.sizeDelta = new Vector2(700f, 104f);

            var finalScoreText = CreateCleanTMP("FinalScoreText", goCard.transform, antonFont, "0", 156f,
                textOnPrimary, TextAlignmentOptions.Center, cleanArcadeMat, 1.5f);
            AddThemeElement(finalScoreText.gameObject, true, ThemeColorRole.TextOnPrimary);
            finalScoreText.rectTransform.anchoredPosition = new Vector2(0f, 180f);
            finalScoreText.rectTransform.sizeDelta = new Vector2(680f, 178f);

            var goBestText = CreateCleanTMP("GameOverBestScoreText", goCard.transform, oswaldFont, "BEST 0", 42f,
                textOnPrimary, TextAlignmentOptions.Center, cleanOswaldMat, 2.0f);
            AddThemeElement(goBestText.gameObject, true, ThemeColorRole.TextOnPrimary);
            goBestText.rectTransform.anchoredPosition = new Vector2(0f, 64f);
            goBestText.rectTransform.sizeDelta = new Vector2(600f, 56f);

            // NEW BEST! Diagonal Tag
            GameObject newBestBadge = CreateNeoStickerPanel("NewBestBadge", goCard.transform, neoStickerSprite, neoFrameSprite,
                popYellow, inkCol, shadowCol, new Vector2(7f, -7f), -4f,
                ThemeColorRole.SecondaryAccent, ThemeColorRole.InkSecondary, ThemeColorRole.Shadow);
            RectTransform nbRt = newBestBadge.GetComponent<RectTransform>();
            nbRt.anchoredPosition = new Vector2(180f, 250f);
            nbRt.sizeDelta = new Vector2(280f, 64f);
            var nbText = CreateCleanTMP("NewBestText", newBestBadge.transform, antonFont, "NEW BEST!", 38f,
                inkCol, TextAlignmentOptions.Center, cleanArcadeMat, 1.5f);
            StretchFull(nbText.rectTransform);
            newBestBadge.SetActive(false);

            // "+XX" Coins Earned Strip
            GameObject goCoinsRow = CreateNeoStickerPanel("GameOverCoinsRow", goCard.transform, neoStickerSprite, neoFrameSprite,
                inkCol, inkCol, shadowCol, new Vector2(8f, -8f), -1.5f,
                ThemeColorRole.InkSecondary, ThemeColorRole.InkSecondary, ThemeColorRole.Shadow);
            RectTransform gcrRt = goCoinsRow.GetComponent<RectTransform>();
            gcrRt.anchoredPosition = new Vector2(0f, -44f);
            gcrRt.sizeDelta = new Vector2(390f, 82f);

            GameObject goCoinIconGo = CreateUIObject("CoinIcon", goCoinsRow.transform);
            RectTransform gciRt = goCoinIconGo.GetComponent<RectTransform>();
            gciRt.anchorMin = new Vector2(0f, 0.5f);
            gciRt.anchorMax = new Vector2(0f, 0.5f);
            gciRt.pivot = new Vector2(0f, 0.5f);
            gciRt.anchoredPosition = new Vector2(20f, 0f);
            gciRt.sizeDelta = new Vector2(56f, 56f);
            var gciImg = goCoinIconGo.AddComponent<UnityEngine.UI.Image>();
            gciImg.sprite = coinIconSprite;
            gciImg.preserveAspect = true;
            gciImg.raycastTarget = false;

            var goCoinsEarnedText = CreateCleanTMP("GameOverCoinsEarnedText", goCoinsRow.transform, antonFont, "+0 COINS", 46f,
                popYellow, TextAlignmentOptions.Center, cleanArcadeMat, 1.5f);
            goCoinsEarnedText.rectTransform.anchorMin = new Vector2(0.18f, 0f);
            goCoinsEarnedText.rectTransform.anchorMax = new Vector2(0.96f, 1f);
            goCoinsEarnedText.rectTransform.offsetMin = Vector2.zero;
            goCoinsEarnedText.rectTransform.offsetMax = Vector2.zero;

            var playAgainBtn = CreateNeoButton("PlayAgainButton", goCard.transform, neoStickerSprite, neoFrameSprite,
                antonFont, "PLAY AGAIN", 62f, Hex("#1CC962"), Color.white, inkCol, shadowCol, new Vector2(640f, 134f),
                new Vector2(10f, -10f), -2f, cleanArcadeMat);
            playAgainBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -206f);

            var goShopBtn = CreateNeoButton("GameOverShopButton", goCard.transform, neoStickerSprite, neoFrameSprite,
                antonFont, "SHOP", 48f, accentCol, Color.white, inkCol, shadowCol, new Vector2(305f, 112f),
                new Vector2(8f, -8f), 2.5f, cleanArcadeMat,
                ThemeColorRole.Accent, ThemeColorRole.InkSecondary, ThemeColorRole.Shadow, ThemeColorRole.TextOnAccent);
            goShopBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(-168f, -364f);

            var goMenuBtn = CreateNeoButton("GameOverMenuButton", goCard.transform, neoStickerSprite, neoFrameSprite,
                antonFont, "MENU", 48f, inkCol, textOnInk, inkCol, shadowCol, new Vector2(305f, 112f),
                new Vector2(8f, -8f), -2f, cleanArcadeMat,
                ThemeColorRole.InkSecondary, ThemeColorRole.InkSecondary, ThemeColorRole.Shadow, ThemeColorRole.TextOnInk);
            goMenuBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(168f, -364f);

            gameOverPanel.SetActive(false);

            // ------------------------------------------------------------------
            // 6. Second Chance? Rewarded Ad Revive Prompt Modal
            // ------------------------------------------------------------------
            GameObject revivePromptPanel = CreateUIObject("RevivePromptPanel", canvasGo.transform);
            StretchFull(revivePromptPanel.GetComponent<RectTransform>());
            var revBackdrop = revivePromptPanel.AddComponent<UnityEngine.UI.Image>();
            revBackdrop.color = dimCol;
            AddThemeElement(revivePromptPanel, true, ThemeColorRole.DimBackdrop);

            GameObject revCard = CreateNeoStickerPanel("ReviveCard", revivePromptPanel.transform, neoStickerSprite, neoFrameSprite,
                primaryBg, inkCol, shadowCol, new Vector2(14f, -14f), -1.5f,
                ThemeColorRole.PrimaryBg, ThemeColorRole.InkSecondary, ThemeColorRole.Shadow);
            RectTransform revCardRt = revCard.GetComponent<RectTransform>();
            revCardRt.anchorMin = new Vector2(0.5f, 0.5f);
            revCardRt.anchorMax = new Vector2(0.5f, 0.5f);
            revCardRt.sizeDelta = new Vector2(800f, 880f);

            var revTitle = CreateCleanTMP("ReviveTitle", revCard.transform, antonFont, "REVIVE?", 96f,
                accentCol, TextAlignmentOptions.Center, cleanArcadeMat, 2.0f);
            AddThemeElement(revTitle.gameObject, true, ThemeColorRole.Accent);
            revTitle.rectTransform.anchoredPosition = new Vector2(0f, 326f);
            revTitle.rectTransform.sizeDelta = new Vector2(680f, 110f);

            // 5-Second Radial Countdown Ring
            GameObject ringBgGo = CreateUIObject("ReviveRingBg", revCard.transform);
            RectTransform ringBgRt = ringBgGo.GetComponent<RectTransform>();
            ringBgRt.anchoredPosition = new Vector2(0f, 82f);
            ringBgRt.sizeDelta = new Vector2(270f, 270f);
            var ringBgImg = ringBgGo.AddComponent<UnityEngine.UI.Image>();
            ringBgImg.sprite = radialRingSprite;
            ringBgImg.color = new Color(inkCol.r, inkCol.g, inkCol.b, 0.18f);
            ringBgImg.raycastTarget = false;

            GameObject ringFillGo = CreateUIObject("ReviveRingFill", ringBgGo.transform);
            StretchFull(ringFillGo.GetComponent<RectTransform>());
            var reviveRadialRingImg = ringFillGo.AddComponent<UnityEngine.UI.Image>();
            reviveRadialRingImg.sprite = radialRingSprite;
            reviveRadialRingImg.color = Hex("#1CC962");
            reviveRadialRingImg.type = UnityEngine.UI.Image.Type.Filled;
            reviveRadialRingImg.fillMethod = UnityEngine.UI.Image.FillMethod.Radial360;
            reviveRadialRingImg.fillOrigin = 2;
            reviveRadialRingImg.fillClockwise = false;
            reviveRadialRingImg.fillAmount = 1f;
            reviveRadialRingImg.raycastTarget = false;

            var reviveTimerText = CreateCleanTMP("ReviveTimerText", ringBgGo.transform, antonFont, "5", 118f,
                textOnPrimary, TextAlignmentOptions.Center, cleanArcadeMat, 1.0f);
            AddThemeElement(reviveTimerText.gameObject, true, ThemeColorRole.TextOnPrimary);
            StretchFull(reviveTimerText.rectTransform);

            var reviveWatchAdBtn = CreateNeoButton("WatchAdReviveButton", revCard.transform, neoStickerSprite, neoFrameSprite,
                antonFont, "   WATCH AD", 52f, Hex("#1CC962"), Color.white, inkCol, shadowCol, new Vector2(640f, 138f),
                new Vector2(10f, -10f), -1.5f, cleanArcadeMat);
            reviveWatchAdBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -162f);

            GameObject revAdIcon = CreateUIObject("AdIcon", reviveWatchAdBtn.transform);
            RectTransform raiRt = revAdIcon.GetComponent<RectTransform>();
            raiRt.anchorMin = new Vector2(0f, 0.5f);
            raiRt.anchorMax = new Vector2(0f, 0.5f);
            raiRt.pivot = new Vector2(0f, 0.5f);
            raiRt.anchoredPosition = new Vector2(36f, 0f);
            raiRt.sizeDelta = new Vector2(76f, 76f);
            var raiImg = revAdIcon.AddComponent<UnityEngine.UI.Image>();
            raiImg.sprite = adPlayIconSprite;
            raiImg.preserveAspect = true;
            raiImg.raycastTarget = false;

            var reviveSkipBtn = CreateNeoButton("ReviveSkipButton", revCard.transform, neoStickerSprite, neoFrameSprite,
                oswaldFont, "SKIP", 36f, inkCol, textOnInk, inkCol, shadowCol, new Vector2(260f, 78f),
                new Vector2(6f, -6f), 2f, cleanOswaldMat,
                ThemeColorRole.InkSecondary, ThemeColorRole.InkSecondary, ThemeColorRole.Shadow, ThemeColorRole.TextOnInk);
            reviveSkipBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -314f);

            revivePromptPanel.SetActive(false);

            // ------------------------------------------------------------------
            // 7. 3-2-1-GO! Micro-Countdown Overlay
            // ------------------------------------------------------------------
            GameObject reviveCountdownPanel = CreateUIObject("ReviveCountdownPanel", canvasGo.transform);
            StretchFull(reviveCountdownPanel.GetComponent<RectTransform>());
            var rcDim = reviveCountdownPanel.AddComponent<UnityEngine.UI.Image>();
            rcDim.color = new Color(0.06f, 0.08f, 0.14f, 0.36f);
            rcDim.raycastTarget = false;

            var reviveCountdownText = CreateCleanTMP("ReviveCountdownText", reviveCountdownPanel.transform, antonFont, "3", 210f,
                popYellow, TextAlignmentOptions.Center, outlineMat, 3f);
            reviveCountdownText.rectTransform.sizeDelta = new Vector2(600f, 260f);
            reviveCountdownPanel.SetActive(false);

            // ------------------------------------------------------------------
            // 8. Upgrade Shop Overlay & Coin Packs Modal
            // (Built BEFORE CoinHudSafeArea so the SINGLE Coin Sticker renders cleanly above both Menu & Shop!)
            // ------------------------------------------------------------------
            GameObject coinHudSafe = CreateUIObject("CoinHudSafeArea", canvasGo.transform);
            StretchFull(coinHudSafe.GetComponent<RectTransform>());
            var coinSafeFitter = coinHudSafe.AddComponent<SafeAreaFitter>();
            SetField(coinSafeFitter, "topPadding", 20f);

            // Single Top-Right Neo-Pop Coin Sticker: Icon + Bold Number ONLY (NO rounded gray pill, NO green '+'!)
            GameObject coinTagGo = CreateNeoStickerPanel("CoinCounterSticker", coinHudSafe.transform, neoStickerSprite, neoFrameSprite,
                primaryBg, inkCol, shadowCol, new Vector2(7f, -7f), 2.5f,
                ThemeColorRole.PrimaryBg, ThemeColorRole.InkSecondary, ThemeColorRole.Shadow);
            RectTransform coinPillRt = coinTagGo.GetComponent<RectTransform>();
            coinPillRt.anchorMin = new Vector2(1f, 1f);
            coinPillRt.anchorMax = new Vector2(1f, 1f);
            coinPillRt.pivot = new Vector2(1f, 1f);
            coinPillRt.anchoredPosition = new Vector2(-26f, -20f);
            coinPillRt.sizeDelta = new Vector2(236f, 74f);
            var coinTagImg = coinTagGo.GetComponent<UnityEngine.UI.Image>();
            coinTagImg.raycastTarget = true;
            var openTopUpBtn = coinTagGo.AddComponent<UnityEngine.UI.Button>();
            openTopUpBtn.targetGraphic = coinTagImg;

            GameObject hudCoinImgGo = CreateUIObject("CoinIcon", coinTagGo.transform);
            RectTransform hciRt = hudCoinImgGo.GetComponent<RectTransform>();
            hciRt.anchorMin = new Vector2(0f, 0.5f);
            hciRt.anchorMax = new Vector2(0f, 0.5f);
            hciRt.pivot = new Vector2(0f, 0.5f);
            hciRt.anchoredPosition = new Vector2(12f, 0f);
            hciRt.sizeDelta = new Vector2(54f, 54f);
            var hciImg = hudCoinImgGo.AddComponent<UnityEngine.UI.Image>();
            hciImg.sprite = coinIconSprite;
            hciImg.preserveAspect = true;
            hciImg.raycastTarget = false;

            var hudCoinCountText = CreateCleanTMP("CoinCountText", coinTagGo.transform, oswaldFont, "0", 44f,
                textOnPrimary, TextAlignmentOptions.MidlineRight, cleanOswaldMat, 1.0f);
            AddThemeElement(hudCoinCountText.gameObject, true, ThemeColorRole.TextOnPrimary);
            hudCoinCountText.rectTransform.anchorMin = new Vector2(0.28f, 0f);
            hudCoinCountText.rectTransform.anchorMax = new Vector2(0.92f, 1f);
            hudCoinCountText.rectTransform.offsetMin = Vector2.zero;
            hudCoinCountText.rectTransform.offsetMax = Vector2.zero;

            // Build Upgrade Shop (Diagonal Full-Width Strips) & Coin Packs
            BuildShopAndCoinPackModals(
                canvasGo.transform,
                shopUI,
                coinHudSafe,
                coinPillRt,
                hudCoinCountText,
                openTopUpBtn,
                neoStickerSprite,
                neoFrameSprite,
                slantedTickSprite,
                coinIconSprite,
                adPlayIconSprite,
                antonFont,
                oswaldFont,
                cleanArcadeMat,
                cleanOswaldMat,
                defaultTheme,
                themes);

            // Keep single persistent coin sticker above Shop overlay in draw order
            coinHudSafe.transform.SetAsLastSibling();

            // Wire EventTransitionController HUD references
            if (eventTransition != null)
            {
                SetField(eventTransition, "eventBannerRoot", ebRt);
                SetField(eventTransition, "eventBannerBg", eventBannerBg);
                SetField(eventTransition, "eventBannerTitleText", ebTitle);
                SetField(eventTransition, "eventBannerSubText", ebSub);
                SetField(eventTransition, "activeEventPillRoot", activeEventPill);
                SetField(eventTransition, "activeEventPillBg", activeEventPillBg);
                SetField(eventTransition, "activeEventPillText", activeEventPillText);
            }

            // Wire UIManager serialized references
            var so = new SerializedObject(uiManager);
            so.FindProperty("topBarPanel").objectReferenceValue = topBar;
            so.FindProperty("mainMenuPanel").objectReferenceValue = mainMenu;
            so.FindProperty("pausePanel").objectReferenceValue = pausePanel;
            so.FindProperty("gameOverPanel").objectReferenceValue = gameOverPanel;

            so.FindProperty("scoreCardRect").objectReferenceValue = scoreCardRt;
            so.FindProperty("scoreStarburstImage").objectReferenceValue = starburstImg;
            so.FindProperty("scoreText").objectReferenceValue = scoreText;
            so.FindProperty("highScoreText").objectReferenceValue = bestText;
            so.FindProperty("heartsContainer").objectReferenceValue = heartsRow;
            so.FindProperty("heartFullSprite").objectReferenceValue = heartFull;
            so.FindProperty("heartEmptySprite").objectReferenceValue = heartEmpty;
            so.FindProperty("heartPickupSprite").objectReferenceValue = heartPickup;
            so.FindProperty("timerContainer").objectReferenceValue = timerContainer;
            so.FindProperty("timerText").objectReferenceValue = timerText;
            so.FindProperty("comboBadgeRoot").objectReferenceValue = comboBadge;
            so.FindProperty("comboBadgeImage").objectReferenceValue = comboBadgeImage;
            so.FindProperty("comboText").objectReferenceValue = comboText;
            so.FindProperty("pauseButton").objectReferenceValue = pauseBtn;
            so.FindProperty("muteButton").objectReferenceValue = muteBtn;
            so.FindProperty("muteIconImage").objectReferenceValue = muteIconImg;
            so.FindProperty("soundOnSprite").objectReferenceValue = soundOnSprite;
            so.FindProperty("soundOffSprite").objectReferenceValue = soundOffSprite;

            so.FindProperty("hudFxLayer").objectReferenceValue = hudFxLayerRt;
            so.FindProperty("coinParticleSprite").objectReferenceValue = coinIconSprite;

            SerializedProperty heartsProp = so.FindProperty("heartImages");
            heartsProp.ClearArray();
            for (int i = 0; i < heartImages.Length; i++)
            {
                heartsProp.InsertArrayElementAtIndex(i);
                heartsProp.GetArrayElementAtIndex(i).objectReferenceValue = heartImages[i];
            }

            so.FindProperty("mainMenuCanvasGroup").objectReferenceValue = mainMenuCG;
            so.FindProperty("menuSunburstRect").objectReferenceValue = null;
            so.FindProperty("titleLogoRect").objectReferenceValue = titleRt;
            so.FindProperty("basketMenuAnchorRect").objectReferenceValue = basketAnchorRt;
            so.FindProperty("doubleTapSellModeButton").objectReferenceValue = doubleTapBtn;
            so.FindProperty("doubleTapSellBestText").objectReferenceValue = doubleTapBestText;
            so.FindProperty("timed30sModeButton").objectReferenceValue = timedBtn;
            so.FindProperty("timed30sBestText").objectReferenceValue = timedBestText;
            so.FindProperty("menuHintRect").objectReferenceValue = null;
            so.FindProperty("topBarCanvasGroup").objectReferenceValue = topBarCG;

            so.FindProperty("pauseModeTitleText").objectReferenceValue = pauseModeTitle;
            so.FindProperty("resumeButton").objectReferenceValue = resumeBtn;
            so.FindProperty("pauseRestartButton").objectReferenceValue = pauseRestartBtn;
            so.FindProperty("pauseMenuButton").objectReferenceValue = pauseMenuBtn;

            so.FindProperty("gameOverModeBadgeText").objectReferenceValue = goModeBadgeText;
            so.FindProperty("finalScoreText").objectReferenceValue = finalScoreText;
            so.FindProperty("gameOverBestScoreText").objectReferenceValue = goBestText;
            so.FindProperty("newBestBadge").objectReferenceValue = newBestBadge;
            so.FindProperty("gameOverCoinsRow").objectReferenceValue = goCoinsRow;
            so.FindProperty("gameOverCoinsEarnedText").objectReferenceValue = goCoinsEarnedText;
            so.FindProperty("playAgainButton").objectReferenceValue = playAgainBtn;
            so.FindProperty("gameOverShopButton").objectReferenceValue = goShopBtn;
            so.FindProperty("gameOverMenuButton").objectReferenceValue = goMenuBtn;

            so.FindProperty("shopUI").objectReferenceValue = shopUI;
            so.FindProperty("mainMenuShopButton").objectReferenceValue = mainMenuShopBtn;
            so.FindProperty("quickThemeCycleButton").objectReferenceValue = quickThemeBtn;
            so.FindProperty("quickThemeLabel").objectReferenceValue = quickThemeLabel;
            so.FindProperty("revivePromptPanel").objectReferenceValue = revivePromptPanel;
            so.FindProperty("reviveRadialRingImage").objectReferenceValue = reviveRadialRingImg;
            so.FindProperty("reviveTimerText").objectReferenceValue = reviveTimerText;
            so.FindProperty("reviveWatchAdButton").objectReferenceValue = reviveWatchAdBtn;
            so.FindProperty("reviveSkipButton").objectReferenceValue = reviveSkipBtn;
            so.FindProperty("reviveCountdownPanel").objectReferenceValue = reviveCountdownPanel;
            so.FindProperty("reviveCountdownText").objectReferenceValue = reviveCountdownText;

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildShopAndCoinPackModals(
            Transform canvasParent,
            ShopUI shopUI,
            GameObject coinHudRoot,
            RectTransform coinPillRect,
            TMP_Text hudCoinCountText,
            UnityEngine.UI.Button openTopUpBtn,
            Sprite neoStickerSprite,
            Sprite neoFrameSprite,
            Sprite slantedTickSprite,
            Sprite coinIconSprite,
            Sprite adPlayIconSprite,
            TMP_FontAsset antonFont,
            TMP_FontAsset oswaldFont,
            Material cleanArcadeMat,
            Material cleanOswaldMat,
            ThemeDefinition defaultTheme,
            ThemeDefinition[] themes)
        {
            Color primaryBg = defaultTheme != null ? defaultTheme.primaryBgColor : Hex("#FFF4DC");
            Color inkCol = defaultTheme != null ? defaultTheme.inkAndSecondaryColor : Hex("#18222E");
            Color accentCol = defaultTheme != null ? defaultTheme.accentColor : Hex("#FF3B4E");
            Color shadowCol = defaultTheme != null ? defaultTheme.shadowColor : Hex("#18222E");
            Color textOnPrimary = defaultTheme != null ? defaultTheme.textOnPrimaryColor : inkCol;
            Color textOnInk = defaultTheme != null ? defaultTheme.textOnInkColor : primaryBg;
            Color dimCol = defaultTheme != null ? defaultTheme.dimBackdropColor : new Color(0.094f, 0.133f, 0.180f, 0.68f);

            // --- A. UPGRADE SHOP OVERLAY (Open Neo-Pop Canvas — NO giant cream rounded box!) ---
            GameObject shopModal = CreateUIObject("UpgradeShopPanel", canvasParent);
            StretchFull(shopModal.GetComponent<RectTransform>());
            var shopDim = shopModal.AddComponent<UnityEngine.UI.Image>();
            shopDim.color = dimCol;
            AddThemeElement(shopModal, true, ThemeColorRole.DimBackdrop);

            GameObject shopSafe = CreateUIObject("ShopSafeContent", shopModal.transform);
            StretchFull(shopSafe.GetComponent<RectTransform>());
            var shopSafeFitter = shopSafe.AddComponent<SafeAreaFitter>();
            SetField(shopSafeFitter, "topPadding", 20f);

            // Header Left: Bold tilted "SHOP" Sticker
            GameObject shopTitleTag = CreateNeoStickerPanel("ShopTitleTag", shopSafe.transform, neoStickerSprite, neoFrameSprite,
                accentCol, inkCol, shadowCol, new Vector2(10f, -10f), -4f,
                ThemeColorRole.Accent, ThemeColorRole.InkSecondary, ThemeColorRole.Shadow);
            RectTransform sttRt = shopTitleTag.GetComponent<RectTransform>();
            sttRt.anchorMin = new Vector2(0f, 1f);
            sttRt.anchorMax = new Vector2(0f, 1f);
            sttRt.pivot = new Vector2(0f, 1f);
            sttRt.anchoredPosition = new Vector2(28f, -24f);
            sttRt.sizeDelta = new Vector2(280f, 108f);
            var shopHeader = CreateCleanTMP("ShopTitle", shopTitleTag.transform, antonFont, "SHOP", 76f,
                Color.white, TextAlignmentOptions.Center, cleanArcadeMat, 2.0f);
            StretchFull(shopHeader.rectTransform);

            // Debug +1K button tucked neatly right next to SHOP tag
            var debugAddCoinsBtn = CreateNeoButton("DebugAddCoinsButton", shopSafe.transform, neoStickerSprite, neoFrameSprite,
                oswaldFont, "+1K", 26f, Hex("#00A896"), Color.white, inkCol, shadowCol, new Vector2(98f, 64f),
                new Vector2(5f, -5f), 2.5f, cleanOswaldMat);
            RectTransform dbgRt = debugAddCoinsBtn.GetComponent<RectTransform>();
            dbgRt.anchorMin = new Vector2(0f, 1f);
            dbgRt.anchorMax = new Vector2(0f, 1f);
            dbgRt.pivot = new Vector2(0f, 1f);
            dbgRt.anchoredPosition = new Vector2(332f, -38f);

            // Sharp Square "X" Close Button (placed clearly LEFT of top-right Coin Sticker so zero overlap!)
            var closeShopBtn = CreateNeoButton("CloseShopButton", shopSafe.transform, neoStickerSprite, neoFrameSprite,
                antonFont, "X", 48f, Hex("#FF3B4E"), Color.white, inkCol, shadowCol, new Vector2(78f, 78f),
                new Vector2(6f, -6f), -3f, cleanArcadeMat);
            RectTransform clsRt = closeShopBtn.GetComponent<RectTransform>();
            clsRt.anchorMin = new Vector2(1f, 1f);
            clsRt.anchorMax = new Vector2(1f, 1f);
            clsRt.pivot = new Vector2(1f, 1f);
            clsRt.anchoredPosition = new Vector2(-286f, -18f);

            // Theme Switcher Row (scrollable horizontal layout supporting 5+ skin packs cleanly)
            GameObject themeRow = CreateUIObject("ThemeSwitcherRow", shopSafe.transform);
            RectTransform trRt = themeRow.GetComponent<RectTransform>();
            trRt.anchorMin = new Vector2(0.5f, 1f);
            trRt.anchorMax = new Vector2(0.5f, 1f);
            trRt.pivot = new Vector2(0.5f, 1f);
            trRt.anchoredPosition = new Vector2(0f, -238f);
            trRt.sizeDelta = new Vector2(980f, 80f);
            themeRow.AddComponent<UnityEngine.UI.RectMask2D>();
            var themeScroll = themeRow.AddComponent<UnityEngine.UI.ScrollRect>();
            themeScroll.horizontal = true;
            themeScroll.vertical = false;
            themeScroll.movementType = UnityEngine.UI.ScrollRect.MovementType.Elastic;
            themeScroll.inertia = true;

            GameObject themeContent = CreateUIObject("Content", themeRow.transform);
            RectTransform tcRt = themeContent.GetComponent<RectTransform>();
            tcRt.anchorMin = new Vector2(0.5f, 0.5f);
            tcRt.anchorMax = new Vector2(0.5f, 0.5f);
            tcRt.pivot = new Vector2(0.5f, 0.5f);
            tcRt.anchoredPosition = Vector2.zero;
            tcRt.sizeDelta = new Vector2(980f, 88f);
            var hlg = themeContent.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hlg.spacing = 12f;
            hlg.padding = new RectOffset(8, 8, 6, 6);
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
            var csf = themeContent.AddComponent<UnityEngine.UI.ContentSizeFitter>();
            csf.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
            csf.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.Unconstrained;
            themeScroll.content = tcRt;
            themeScroll.viewport = trRt;

            int themeCount = themes != null ? themes.Length : 5;
            var themeBindings = new ShopUI.ThemeButtonBinding[themeCount];
            float[] themeTilts = { -1.6f, 1.4f, -1.2f, 1.5f, -1.4f };
            string[] fallbackNames = { "SUNBURST", "NEON", "MANGA", "MATCHA", "PIXEL", "CLAY", "STARLIGHT" };
            for (int t = 0; t < themeCount; t++)
            {
                string label = (themes != null && themes[t] != null) ? themes[t].shortTabLabel : fallbackNames[t % fallbackNames.Length];
                bool isFirst = (t == 0);
                var tBtn = CreateNeoButton($"ThemeBtn_{label}", themeContent.transform, neoStickerSprite, neoFrameSprite,
                    oswaldFont, label, 26f, isFirst ? accentCol : primaryBg, isFirst ? Color.white : textOnPrimary,
                    inkCol, shadowCol, new Vector2(180f, 68f), new Vector2(5f, -5f), themeTilts[t % themeTilts.Length], cleanOswaldMat);
                var tTmp = tBtn.GetComponentInChildren<TMP_Text>();
                if (tTmp != null)
                {
                    tTmp.enableAutoSizing = true;
                    tTmp.fontSizeMin = 18f;
                    tTmp.fontSizeMax = 26f;
                }
                var frameChild = tBtn.transform.Find("InkFrame")?.GetComponent<UnityEngine.UI.Image>();

                // Optional Lock Indicator (top-right corner of theme chip)
                GameObject lockGo = CreateUIObject("LockIndicator", tBtn.transform);
                RectTransform lkRt = lockGo.GetComponent<RectTransform>();
                lkRt.anchorMin = new Vector2(1f, 1f);
                lkRt.anchorMax = new Vector2(1f, 1f);
                lkRt.pivot = new Vector2(0.5f, 0.5f);
                lkRt.anchoredPosition = new Vector2(-10f, -10f);
                lkRt.sizeDelta = new Vector2(28f, 28f);
                var lkImg = lockGo.AddComponent<UnityEngine.UI.Image>();
                lkImg.sprite = LoadSprite("UI/LockIcon.png");
                lkImg.preserveAspect = true;
                lkImg.raycastTarget = false;
                lockGo.SetActive(false);

                // Optional Trial Badge (top-left pill on theme chip)
                GameObject trialGo = CreateNeoStickerPanel("TrialBadge", tBtn.transform, neoStickerSprite, neoFrameSprite,
                    Hex("#FFD422"), inkCol, shadowCol, Vector2.zero, -4f);
                RectTransform trbRt = trialGo.GetComponent<RectTransform>();
                trbRt.anchorMin = new Vector2(0.5f, 1f);
                trbRt.anchorMax = new Vector2(0.5f, 1f);
                trbRt.pivot = new Vector2(0.5f, 0.5f);
                trbRt.anchoredPosition = new Vector2(0f, 8f);
                trbRt.sizeDelta = new Vector2(90f, 26f);
                var trbTmp = CreateCleanTMP("Label", trialGo.transform, oswaldFont, "TRIAL", 16f, inkCol, TextAlignmentOptions.Center, cleanOswaldMat, 1.0f);
                StretchFull(trbTmp.rectTransform);
                trialGo.SetActive(false);

                themeBindings[t] = new ShopUI.ThemeButtonBinding
                {
                    themeIndex = t,
                    button = tBtn,
                    background = tBtn.GetComponent<UnityEngine.UI.Image>(),
                    label = tTmp,
                    borderFrame = frameChild,
                    lockIndicator = lockGo,
                    trialBadge = trialGo
                };
            }

            // 5 Diagonal Full-Width Skill Strips (REAL Event Basket Sprites — NO composite fakes, NO flavor descriptions!)
            Sprite miniSp = LoadSprite("Events/Basket_Mini.png");
            Sprite megaSp = LoadSprite("Events/Basket_Frenzy.png");
            Sprite magnetSp = LoadSprite("Events/Basket_Magnet.png");
            Sprite goldSp = LoadSprite("Events/Basket_Gold.png");
            Sprite feastSp = LoadSprite("Events/Basket_Feast.png");

            var stripSpecs = new (UpgradeType type, string title, Sprite basketSp, Color accent, bool locked, string cost, string dur)[]
            {
                (UpgradeType.MiniSwarm,    "MINI",   miniSp,   Hex("#1CC962"), false, "90",  "4.0s > 5.0s"),
                (UpgradeType.MegaFrenzy,   "MEGA",   megaSp,   Hex("#FF7B1A"), true,  "120", "4.0s"),
                (UpgradeType.MagnetVortex, "MAGNET", magnetSp, Hex("#00B8E6"), true,  "220", "4.0s"),
                (UpgradeType.Gold,         "GOLD",   goldSp,   Hex("#F5B800"), true,  "320", "3.5s"),
                (UpgradeType.Feast,        "FEAST",  feastSp,  Hex("#FF3B5C"), true,  "450", "2.5s")
            };

            const int tickCount = 5;
            var cardBindings = new ShopUI.UpgradeCardBinding[stripSpecs.Length];

            GameObject stripsContainer = CreateUIObject("DiagonalStripsContainer", shopSafe.transform);
            RectTransform scContRt = stripsContainer.GetComponent<RectTransform>();
            scContRt.anchorMin = new Vector2(0.5f, 0.5f);
            scContRt.anchorMax = new Vector2(0.5f, 0.5f);
            scContRt.pivot = new Vector2(0.5f, 0.5f);
            scContRt.anchoredPosition = new Vector2(0f, -172f);
            scContRt.sizeDelta = new Vector2(1080f, 1280f);

            // Dedicated dark ink dim layer directly behind the 5 diagonal strips (alpha 0.50)
            // so strips separate cleanly from CATCH THE FRUIT! logo behind Shop
            GameObject stripsDimGo = CreateUIObject("ShopStripsDim", shopSafe.transform);
            stripsDimGo.transform.SetSiblingIndex(stripsContainer.transform.GetSiblingIndex());
            RectTransform sdRt = stripsDimGo.GetComponent<RectTransform>();
            sdRt.anchorMin = new Vector2(0f, 0f);
            sdRt.anchorMax = new Vector2(1f, 1f);
            sdRt.offsetMin = new Vector2(0f, 0f);
            sdRt.offsetMax = new Vector2(0f, -248f);
            var sdImg = stripsDimGo.AddComponent<UnityEngine.UI.Image>();
            sdImg.color = new Color(0.055f, 0.082f, 0.118f, 0.50f);
            sdImg.raycastTarget = false;

            for (int i = 0; i < stripSpecs.Length; i++)
            {
                var spec = stripSpecs[i];
                float yPos = 480f - i * 240f;
                float tiltZ = (i % 2 == 0) ? -2.2f : 1.4f;

                Color stripFill = spec.locked
                    ? Color.Lerp(primaryBg, new Color(0.45f, 0.48f, 0.54f, 1f), 0.38f)
                    : primaryBg;

                GameObject stripGo = CreateNeoStickerPanel($"SkillStrip_{spec.title}", stripsContainer.transform,
                    neoStickerSprite, neoFrameSprite, stripFill, inkCol, shadowCol, new Vector2(0f, -10f), tiltZ,
                    ThemeColorRole.PrimaryBg, ThemeColorRole.InkSecondary, ThemeColorRole.Shadow);
                RectTransform stripRt = stripGo.GetComponent<RectTransform>();
                stripRt.anchorMin = new Vector2(0.5f, 0.5f);
                stripRt.anchorMax = new Vector2(0.5f, 0.5f);
                stripRt.pivot = new Vector2(0.5f, 0.5f);
                stripRt.anchoredPosition = new Vector2(0f, yPos);
                stripRt.sizeDelta = new Vector2(1240f, 168f);

                // Left solid accent color tab bar inside strip
                GameObject accentBar = CreateUIObject("AccentBar", stripGo.transform);
                RectTransform abRt = accentBar.GetComponent<RectTransform>();
                abRt.anchorMin = new Vector2(0f, 0f);
                abRt.anchorMax = new Vector2(0f, 1f);
                abRt.pivot = new Vector2(0f, 0.5f);
                abRt.anchoredPosition = new Vector2(96f, 0f);
                abRt.sizeDelta = new Vector2(22f, 0f);
                var abImg = accentBar.AddComponent<UnityEngine.UI.Image>();
                abImg.color = spec.accent;
                abImg.raycastTarget = false;

                // Direct REAL Event Basket Sprite (Left Hero)
                GameObject basketIconGo = CreateUIObject("RealEventBasket", stripGo.transform);
                RectTransform biRt = basketIconGo.GetComponent<RectTransform>();
                biRt.anchorMin = new Vector2(0.5f, 0.5f);
                biRt.anchorMax = new Vector2(0.5f, 0.5f);
                biRt.pivot = new Vector2(0.5f, 0.5f);
                biRt.anchoredPosition = new Vector2(-372f, 0f);
                biRt.sizeDelta = new Vector2(226f, 130f);
                biRt.localRotation = Quaternion.Euler(0f, 0f, -tiltZ * 1.1f);
                var basketImg = basketIconGo.AddComponent<UnityEngine.UI.Image>();
                basketImg.sprite = spec.basketSp;
                basketImg.preserveAspect = true;
                basketImg.raycastTarget = false;

                // Center: Bold Skill Title + Level + Duration
                var titleTmp = CreateCleanTMP("Title", stripGo.transform, antonFont, spec.title, 60f,
                    textOnPrimary, TextAlignmentOptions.MidlineLeft, cleanArcadeMat, 1.5f);
                titleTmp.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
                titleTmp.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                titleTmp.rectTransform.pivot = new Vector2(0f, 0.5f);
                titleTmp.rectTransform.anchoredPosition = new Vector2(-232f, 24f);
                titleTmp.rectTransform.sizeDelta = new Vector2(250f, 70f);

                var lvTmp = CreateCleanTMP("LevelText", stripGo.transform, oswaldFont, spec.locked ? "LOCKED" : "LV 1/5", 26f,
                    spec.accent, TextAlignmentOptions.MidlineLeft, cleanOswaldMat, 1.5f);
                lvTmp.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
                lvTmp.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                lvTmp.rectTransform.pivot = new Vector2(0f, 0.5f);
                lvTmp.rectTransform.anchoredPosition = new Vector2(24f, 34f);
                lvTmp.rectTransform.sizeDelta = new Vector2(140f, 40f);

                var durTmp = CreateCleanTMP("DurationInfo", stripGo.transform, oswaldFont, spec.dur, 24f,
                    textOnPrimary, TextAlignmentOptions.MidlineLeft, cleanOswaldMat, 1.0f);
                durTmp.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
                durTmp.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                durTmp.rectTransform.pivot = new Vector2(0f, 0.5f);
                durTmp.rectTransform.anchoredPosition = new Vector2(24f, 4f);
                durTmp.rectTransform.sizeDelta = new Vector2(180f, 34f);

                // 5 Crisp Slanted Level Ticks
                var tickSegs = new RectTransform[tickCount];
                var tickFills = new UnityEngine.UI.Image[tickCount];
                for (int p = 0; p < tickCount; p++)
                {
                    GameObject tickGo = CreateUIObject($"Tick_{p + 1}", stripGo.transform);
                    RectTransform tRt = tickGo.GetComponent<RectTransform>();
                    tRt.anchorMin = new Vector2(0.5f, 0.5f);
                    tRt.anchorMax = new Vector2(0.5f, 0.5f);
                    tRt.pivot = new Vector2(0.5f, 0.5f);
                    tRt.anchoredPosition = new Vector2(-198f + p * 74f, -38f);
                    tRt.sizeDelta = new Vector2(68f, 36f);
                    var tImg = tickGo.AddComponent<UnityEngine.UI.Image>();
                    tImg.sprite = slantedTickSprite;
                    tImg.color = (!spec.locked && p == 0) ? spec.accent : new Color(inkCol.r, inkCol.g, inkCol.b, 0.22f);
                    tImg.raycastTarget = false;
                    tickSegs[p] = tRt;
                    tickFills[p] = tImg;
                }

                // Right High-Contrast Action Button
                var buyBtn = CreateNeoButton("BuyButton", stripGo.transform, neoStickerSprite, neoFrameSprite,
                    antonFont, string.Empty, 36f, Hex("#5C6373"), Color.white, inkCol, shadowCol,
                    new Vector2(246f, 114f), new Vector2(7f, -7f), -tiltZ * 0.5f, cleanArcadeMat);
                RectTransform bbRt = buyBtn.GetComponent<RectTransform>();
                bbRt.anchorMin = new Vector2(0.5f, 0.5f);
                bbRt.anchorMax = new Vector2(0.5f, 0.5f);
                bbRt.pivot = new Vector2(0.5f, 0.5f);
                bbRt.anchoredPosition = new Vector2(364f, 0f);
                var buyShadow = buyBtn.GetComponent<UnityEngine.UI.Shadow>();

                var maxLabel = buyBtn.GetComponentInChildren<TMP_Text>();
                if (maxLabel != null)
                {
                    maxLabel.gameObject.name = "MaxLabel";
                    maxLabel.text = "MAX";
                    maxLabel.fontSize = 48f;
                    maxLabel.gameObject.SetActive(false);
                }

                var actionTmp = CreateCleanTMP("ActionLabel", buyBtn.transform, oswaldFont, spec.locked ? "UNLOCK" : "UP", 26f,
                    Color.white, TextAlignmentOptions.Center, cleanOswaldMat, 2.0f);
                actionTmp.rectTransform.anchorMin = new Vector2(0f, 0.54f);
                actionTmp.rectTransform.anchorMax = new Vector2(1f, 0.94f);
                actionTmp.rectTransform.offsetMin = Vector2.zero;
                actionTmp.rectTransform.offsetMax = Vector2.zero;

                GameObject priceRow = CreateUIObject("PriceRow", buyBtn.transform);
                RectTransform priceRt = priceRow.GetComponent<RectTransform>();
                priceRt.anchorMin = new Vector2(0.06f, 0.08f);
                priceRt.anchorMax = new Vector2(0.94f, 0.58f);
                priceRt.offsetMin = Vector2.zero;
                priceRt.offsetMax = Vector2.zero;

                GameObject buyCoin = CreateUIObject("BuyCoinIcon", priceRow.transform);
                RectTransform bciRt = buyCoin.GetComponent<RectTransform>();
                bciRt.anchorMin = new Vector2(0f, 0.5f);
                bciRt.anchorMax = new Vector2(0f, 0.5f);
                bciRt.pivot = new Vector2(0f, 0.5f);
                bciRt.anchoredPosition = new Vector2(30f, 0f);
                bciRt.sizeDelta = new Vector2(44f, 44f);
                var bciImg = buyCoin.AddComponent<UnityEngine.UI.Image>();
                bciImg.sprite = coinIconSprite;
                bciImg.preserveAspect = true;
                bciImg.raycastTarget = false;

                var costTmp = CreateCleanTMP("CostText", priceRow.transform, antonFont, spec.cost, 42f,
                    Color.white, TextAlignmentOptions.Center, cleanArcadeMat, 1.5f);
                costTmp.rectTransform.anchorMin = new Vector2(0.32f, 0f);
                costTmp.rectTransform.anchorMax = new Vector2(0.92f, 1f);
                costTmp.rectTransform.offsetMin = Vector2.zero;
                costTmp.rectTransform.offsetMax = Vector2.zero;

                cardBindings[i] = new ShopUI.UpgradeCardBinding
                {
                    upgradeType = spec.type,
                    cardRoot = stripRt,
                    cardBackground = stripGo.GetComponent<UnityEngine.UI.Image>(),
                    skillBasketImage = basketImg,
                    titleText = titleTmp,
                    levelText = lvTmp,
                    durationInfoText = durTmp,
                    tickSegments = tickSegs,
                    tickFills = tickFills,
                    buyButton = buyBtn,
                    buyButtonBg = buyBtn.GetComponent<UnityEngine.UI.Image>(),
                    buyButtonShadow = buyShadow,
                    actionLabelText = actionTmp,
                    priceRowObject = priceRow,
                    costText = costTmp,
                    maxLabelText = maxLabel,
                    accentColor = spec.accent
                };
            }

            shopModal.SetActive(false);

            // --- B. COIN PACKS / IAP MOCK POPUP (Neo-Pop Sticker Style) ---
            GameObject packsModal = CreateUIObject("CoinPacksPanel", canvasParent);
            StretchFull(packsModal.GetComponent<RectTransform>());
            var packsDim = packsModal.AddComponent<UnityEngine.UI.Image>();
            packsDim.color = dimCol;
            AddThemeElement(packsModal, true, ThemeColorRole.DimBackdrop);

            GameObject packsCard = CreateNeoStickerPanel("CoinPacksCard", packsModal.transform, neoStickerSprite, neoFrameSprite,
                primaryBg, inkCol, shadowCol, new Vector2(14f, -14f), 1.0f,
                ThemeColorRole.PrimaryBg, ThemeColorRole.InkSecondary, ThemeColorRole.Shadow);
            RectTransform pcRt = packsCard.GetComponent<RectTransform>();
            pcRt.anchorMin = new Vector2(0.5f, 0.5f);
            pcRt.anchorMax = new Vector2(0.5f, 0.5f);
            pcRt.sizeDelta = new Vector2(880f, 1080f);

            var packsTitle = CreateCleanTMP("CoinPacksTitle", packsCard.transform, antonFont, "COINS", 88f,
                textOnPrimary, TextAlignmentOptions.Center, cleanArcadeMat, 2.0f);
            AddThemeElement(packsTitle.gameObject, true, ThemeColorRole.TextOnPrimary);
            packsTitle.rectTransform.anchoredPosition = new Vector2(0f, 444f);
            packsTitle.rectTransform.sizeDelta = new Vector2(560f, 104f);

            var closePacksBtn = CreateNeoButton("CloseCoinPacksButton", packsCard.transform, neoStickerSprite, neoFrameSprite,
                antonFont, "X", 46f, accentCol, Color.white, inkCol, shadowCol, new Vector2(88f, 88f),
                new Vector2(6f, -6f), -3f, cleanArcadeMat);
            closePacksBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(364f, 448f);

            var pack500Btn = CreateNeoCoinPackRow("Pack_500", packsCard.transform, neoStickerSprite, neoFrameSprite, coinIconSprite,
                antonFont, oswaldFont, cleanArcadeMat, cleanOswaldMat, "500", "$0.99", Hex("#2EA8FF"), inkCol, shadowCol, 250f, -1.5f);
            var pack2000Btn = CreateNeoCoinPackRow("Pack_2000", packsCard.transform, neoStickerSprite, neoFrameSprite, coinIconSprite,
                antonFont, oswaldFont, cleanArcadeMat, cleanOswaldMat, "2,000", "$2.99", Hex("#A838FF"), inkCol, shadowCol, 72f, 1.5f);
            var pack5000Btn = CreateNeoCoinPackRow("Pack_5000", packsCard.transform, neoStickerSprite, neoFrameSprite, coinIconSprite,
                antonFont, oswaldFont, cleanArcadeMat, cleanOswaldMat, "5,000", "$5.99", Hex("#FF7B1A"), inkCol, shadowCol, -106f, -1.0f);

            var freeAdBtn = CreateNeoButton("FreeAdCoinsButton", packsCard.transform, neoStickerSprite, neoFrameSprite,
                antonFont, "   +150 FREE", 48f, Hex("#1CC962"), Color.white, inkCol, shadowCol,
                new Vector2(760f, 134f), new Vector2(9f, -9f), 1.5f, cleanArcadeMat);
            freeAdBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -304f);

            GameObject freeAdIcon = CreateUIObject("AdPlayIcon", freeAdBtn.transform);
            RectTransform faiRt = freeAdIcon.GetComponent<RectTransform>();
            faiRt.anchorMin = new Vector2(0f, 0.5f);
            faiRt.anchorMax = new Vector2(0f, 0.5f);
            faiRt.pivot = new Vector2(0f, 0.5f);
            faiRt.anchoredPosition = new Vector2(36f, 0f);
            faiRt.sizeDelta = new Vector2(72f, 72f);
            var faiImg = freeAdIcon.AddComponent<UnityEngine.UI.Image>();
            faiImg.sprite = adPlayIconSprite;
            faiImg.preserveAspect = true;
            faiImg.raycastTarget = false;

            var iapToast = CreateCleanTMP("IAPToastText", packsCard.transform, antonFont, "+500 COINS", 48f,
                accentCol, TextAlignmentOptions.Center, cleanArcadeMat, 2.0f);
            iapToast.rectTransform.anchoredPosition = new Vector2(0f, -448f);
            iapToast.rectTransform.sizeDelta = new Vector2(760f, 72f);
            iapToast.gameObject.SetActive(false);

            packsModal.SetActive(false);

            // Wire ShopUI SerializedObject
            var shopSo = new SerializedObject(shopUI);
            shopSo.FindProperty("coinHudRoot").objectReferenceValue = coinHudRoot;
            shopSo.FindProperty("coinPillRect").objectReferenceValue = coinPillRect;
            shopSo.FindProperty("coinCountText").objectReferenceValue = hudCoinCountText;
            shopSo.FindProperty("openTopUpButton").objectReferenceValue = openTopUpBtn;

            shopSo.FindProperty("shopModalPanel").objectReferenceValue = shopModal;
            shopSo.FindProperty("closeShopButton").objectReferenceValue = closeShopBtn;
            shopSo.FindProperty("showDebugButtons").boolValue = true;
            shopSo.FindProperty("debugAddCoinsButton").objectReferenceValue = debugAddCoinsBtn;
            shopSo.FindProperty("debugAddCoinsAmount").intValue = 1000;

            shopSo.FindProperty("miniBasketSprite").objectReferenceValue = miniSp;
            shopSo.FindProperty("megaBasketSprite").objectReferenceValue = megaSp;
            shopSo.FindProperty("magnetBasketSprite").objectReferenceValue = magnetSp;
            shopSo.FindProperty("goldBasketSprite").objectReferenceValue = goldSp;
            shopSo.FindProperty("feastBasketSprite").objectReferenceValue = feastSp;

            SerializedProperty tbProp = shopSo.FindProperty("themeButtons");
            tbProp.ClearArray();
            for (int i = 0; i < themeBindings.Length; i++)
            {
                tbProp.InsertArrayElementAtIndex(i);
                SerializedProperty elem = tbProp.GetArrayElementAtIndex(i);
                elem.FindPropertyRelative("themeIndex").intValue = themeBindings[i].themeIndex;
                elem.FindPropertyRelative("button").objectReferenceValue = themeBindings[i].button;
                elem.FindPropertyRelative("background").objectReferenceValue = themeBindings[i].background;
                elem.FindPropertyRelative("label").objectReferenceValue = themeBindings[i].label;
                elem.FindPropertyRelative("borderFrame").objectReferenceValue = themeBindings[i].borderFrame;
                elem.FindPropertyRelative("lockIndicator").objectReferenceValue = themeBindings[i].lockIndicator;
                elem.FindPropertyRelative("trialBadge").objectReferenceValue = themeBindings[i].trialBadge;
            }

            SerializedProperty cardsProp = shopSo.FindProperty("upgradeCards");
            cardsProp.ClearArray();
            for (int i = 0; i < cardBindings.Length; i++)
            {
                var binding = cardBindings[i];
                cardsProp.InsertArrayElementAtIndex(i);
                SerializedProperty elem = cardsProp.GetArrayElementAtIndex(i);
                elem.FindPropertyRelative("upgradeType").intValue = (int)binding.upgradeType;
                elem.FindPropertyRelative("cardRoot").objectReferenceValue = binding.cardRoot;
                elem.FindPropertyRelative("cardBackground").objectReferenceValue = binding.cardBackground;
                elem.FindPropertyRelative("skillBasketImage").objectReferenceValue = binding.skillBasketImage;
                elem.FindPropertyRelative("titleText").objectReferenceValue = binding.titleText;
                elem.FindPropertyRelative("levelText").objectReferenceValue = binding.levelText;
                elem.FindPropertyRelative("durationInfoText").objectReferenceValue = binding.durationInfoText;

                SerializedProperty segProp = elem.FindPropertyRelative("tickSegments");
                SerializedProperty fillProp = elem.FindPropertyRelative("tickFills");
                segProp.ClearArray();
                fillProp.ClearArray();
                for (int p = 0; p < binding.tickSegments.Length; p++)
                {
                    segProp.InsertArrayElementAtIndex(p);
                    segProp.GetArrayElementAtIndex(p).objectReferenceValue = binding.tickSegments[p];
                    fillProp.InsertArrayElementAtIndex(p);
                    fillProp.GetArrayElementAtIndex(p).objectReferenceValue = binding.tickFills[p];
                }

                elem.FindPropertyRelative("buyButton").objectReferenceValue = binding.buyButton;
                elem.FindPropertyRelative("buyButtonBg").objectReferenceValue = binding.buyButtonBg;
                elem.FindPropertyRelative("buyButtonShadow").objectReferenceValue = binding.buyButtonShadow;
                elem.FindPropertyRelative("actionLabelText").objectReferenceValue = binding.actionLabelText;
                elem.FindPropertyRelative("priceRowObject").objectReferenceValue = binding.priceRowObject;
                elem.FindPropertyRelative("costText").objectReferenceValue = binding.costText;
                elem.FindPropertyRelative("maxLabelText").objectReferenceValue = binding.maxLabelText;
                elem.FindPropertyRelative("accentColor").colorValue = binding.accentColor;
            }

            shopSo.FindProperty("coinPacksModalPanel").objectReferenceValue = packsModal;
            shopSo.FindProperty("closeCoinPacksButton").objectReferenceValue = closePacksBtn;
            shopSo.FindProperty("pack500Button").objectReferenceValue = pack500Btn;
            shopSo.FindProperty("pack2000Button").objectReferenceValue = pack2000Btn;
            shopSo.FindProperty("pack5000Button").objectReferenceValue = pack5000Btn;
            shopSo.FindProperty("freeAdCoinsButton").objectReferenceValue = freeAdBtn;
            shopSo.FindProperty("iapToastText").objectReferenceValue = iapToast;

            // Build & wire Shop Tabs, Packs (All 9 Themes), Gacha Crate + Reveal, Confirm & No-Coins Popups
            ShopSkinsUIBuilder.BuildAndWire(
                shopSo,
                shopSafe.transform,
                canvasParent,
                stripsContainer,
                neoStickerSprite,
                neoFrameSprite,
                slantedTickSprite,
                coinIconSprite,
                adPlayIconSprite,
                LoadSprite("UI_Starburst.png"),
                LoadSprite("UI/UI_GachaCrate.png"),
                LoadSprite("UI/UI_GachaLid.png"),
                antonFont,
                oswaldFont,
                cleanArcadeMat,
                cleanOswaldMat,
                primaryBg,
                inkCol,
                accentCol,
                shadowCol,
                textOnPrimary,
                dimCol
            );

            shopSo.ApplyModifiedPropertiesWithoutUndo();
        }

        // ------------------------------------------------------------------
        // Neo-Pop Sticker Bomb UI Helper Constructors
        // ------------------------------------------------------------------
        private static void AddThemeElement(GameObject go, bool applyGraphic, ThemeColorRole graphicRole, bool applyShadow = false, ThemeColorRole shadowRole = ThemeColorRole.Shadow)
        {
            var te = go.AddComponent<ThemeElement>();
            te.applyToGraphic = applyGraphic;
            te.graphicRole = graphicRole;
            te.graphicAlphaOverride = -1f;
            te.applyToShadow = applyShadow;
            te.shadowRole = shadowRole;
            te.shadowAlphaOverride = 1f;
        }

        private static GameObject CreateNeoStickerPanel(
            string name,
            Transform parent,
            Sprite fillSprite,
            Sprite frameSprite,
            Color fillColor,
            Color borderColor,
            Color shadowColor,
            Vector2 shadowOffset,
            float tiltZ,
            ThemeColorRole? fillRole = null,
            ThemeColorRole? borderRole = null,
            ThemeColorRole? shadowRole = null)
        {
            GameObject go = CreateUIObject(name, parent);
            var rt = go.GetComponent<RectTransform>();
            rt.localRotation = Quaternion.Euler(0f, 0f, tiltZ);

            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = fillSprite;
            img.type = UnityEngine.UI.Image.Type.Simple;
            img.color = fillColor;
            img.raycastTarget = false;

            if (shadowOffset.sqrMagnitude > 0.01f)
            {
                var sh = go.AddComponent<UnityEngine.UI.Shadow>();
                sh.effectColor = new Color(shadowColor.r, shadowColor.g, shadowColor.b, 1f);
                sh.effectDistance = shadowOffset;
                sh.useGraphicAlpha = false;
            }

            if (fillRole.HasValue || shadowRole.HasValue)
            {
                AddThemeElement(go, fillRole.HasValue, fillRole ?? ThemeColorRole.PrimaryBg, shadowRole.HasValue && shadowOffset.sqrMagnitude > 0.01f, shadowRole ?? ThemeColorRole.Shadow);
            }

            if (frameSprite != null)
            {
                GameObject frameGo = CreateUIObject("InkFrame", go.transform);
                StretchFull(frameGo.GetComponent<RectTransform>());
                var fImg = frameGo.AddComponent<UnityEngine.UI.Image>();
                fImg.sprite = frameSprite;
                fImg.type = UnityEngine.UI.Image.Type.Sliced;
                fImg.color = borderColor;
                fImg.raycastTarget = false;
                if (borderRole.HasValue)
                {
                    AddThemeElement(frameGo, true, borderRole.Value);
                }
            }

            return go;
        }

        private static UnityEngine.UI.Button CreateNeoButton(
            string name,
            Transform parent,
            Sprite fillSprite,
            Sprite frameSprite,
            TMP_FontAsset font,
            string label,
            float fontSize,
            Color bgColor,
            Color textColor,
            Color borderColor,
            Color shadowColor,
            Vector2 size,
            Vector2 shadowOffset,
            float tiltZ,
            Material textMat = null,
            ThemeColorRole? bgRole = null,
            ThemeColorRole? borderRole = null,
            ThemeColorRole? shadowRole = null,
            ThemeColorRole? textRole = null)
        {
            GameObject go = CreateNeoStickerPanel(name, parent, fillSprite, frameSprite,
                bgColor, borderColor, shadowColor, shadowOffset, tiltZ, bgRole, borderRole, shadowRole);
            go.GetComponent<RectTransform>().sizeDelta = size;
            var img = go.GetComponent<UnityEngine.UI.Image>();
            img.raycastTarget = true;

            var btn = go.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.06f, 1.06f, 1.06f, 1f);
            colors.pressedColor = new Color(0.84f, 0.84f, 0.84f, 1f);
            btn.colors = colors;

            var tmp = CreateCleanTMP("Label", go.transform, font, label, fontSize, textColor, TextAlignmentOptions.Center, textMat, 1.5f);
            StretchFull(tmp.rectTransform);
            if (textRole.HasValue)
            {
                AddThemeElement(tmp.gameObject, true, textRole.Value);
            }
            return btn;
        }

        private static UnityEngine.UI.Button CreateNeoIconButton(
            string name,
            Transform parent,
            Sprite fillSprite,
            Sprite frameSprite,
            Sprite iconSprite,
            Color bgColor,
            Color borderColor,
            Color shadowColor,
            Vector2 size,
            Vector2 shadowOffset,
            float tiltZ,
            out UnityEngine.UI.Image iconImage,
            ThemeColorRole? bgRole = null,
            ThemeColorRole? borderRole = null,
            ThemeColorRole? shadowRole = null)
        {
            GameObject go = CreateNeoStickerPanel(name, parent, fillSprite, frameSprite,
                bgColor, borderColor, shadowColor, shadowOffset, tiltZ, bgRole, borderRole, shadowRole);
            go.GetComponent<RectTransform>().sizeDelta = size;
            var img = go.GetComponent<UnityEngine.UI.Image>();
            img.raycastTarget = true;

            var btn = go.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.06f, 1.06f, 1.06f, 1f);
            colors.pressedColor = new Color(0.84f, 0.84f, 0.84f, 1f);
            btn.colors = colors;

            GameObject iconGo = CreateUIObject("Icon", go.transform);
            RectTransform iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0.18f, 0.18f);
            iconRt.anchorMax = new Vector2(0.82f, 0.82f);
            iconRt.offsetMin = Vector2.zero;
            iconRt.offsetMax = Vector2.zero;
            iconImage = iconGo.AddComponent<UnityEngine.UI.Image>();
            iconImage.sprite = iconSprite;
            iconImage.preserveAspect = true;
            iconImage.raycastTarget = false;
            return btn;
        }

        private static UnityEngine.UI.Button CreateNeoPlaySticker(
            string name,
            Transform parent,
            Sprite fillSprite,
            Sprite frameSprite,
            TMP_FontAsset antonFont,
            TMP_FontAsset oswaldFont,
            Material cleanArcadeMat,
            Material cleanOswaldMat,
            Color bgColor,
            Color tagColor,
            Color inkColor,
            Color shadowColor,
            Color labelColor,
            Color tagTextColor,
            out TMPro.TextMeshProUGUI bestText)
        {
            GameObject go = CreateNeoStickerPanel(name, parent, fillSprite, frameSprite,
                bgColor, inkColor, shadowColor, new Vector2(14f, -14f), -6f,
                ThemeColorRole.Accent, ThemeColorRole.InkSecondary, ThemeColorRole.Shadow);
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(468f, 206f);
            var img = go.GetComponent<UnityEngine.UI.Image>();
            img.raycastTarget = true;

            var btn = go.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.06f, 1.06f, 1.06f, 1f);
            colors.pressedColor = new Color(0.84f, 0.84f, 0.84f, 1f);
            btn.colors = colors;

            var labelTmp = CreateCleanTMP("Label", go.transform, antonFont, "PLAY", 124f, labelColor, TextAlignmentOptions.Center, cleanArcadeMat, 2.0f);
            AddThemeElement(labelTmp.gameObject, true, ThemeColorRole.TextOnAccent);
            StretchFull(labelTmp.rectTransform);
            labelTmp.rectTransform.offsetMin = new Vector2(0f, 6f);

            // Counter-tilted BEST tag pinned to top-right edge of PLAY sticker
            GameObject bestTag = CreateNeoStickerPanel("BestTag", go.transform, fillSprite, frameSprite,
                tagColor, inkColor, shadowColor, new Vector2(6f, -6f), 8f,
                ThemeColorRole.SecondaryAccent, ThemeColorRole.InkSecondary, ThemeColorRole.Shadow);
            RectTransform btRt = bestTag.GetComponent<RectTransform>();
            btRt.anchorMin = new Vector2(1f, 1f);
            btRt.anchorMax = new Vector2(1f, 1f);
            btRt.pivot = new Vector2(0.75f, 0.45f);
            btRt.anchoredPosition = new Vector2(-12f, 2f);
            btRt.sizeDelta = new Vector2(214f, 58f);

            bestText = CreateCleanTMP("BestText", bestTag.transform, oswaldFont, "BEST 0", 28f,
                tagTextColor, TextAlignmentOptions.Center, cleanOswaldMat, 1.5f);
            StretchFull(bestText.rectTransform);
            return btn;
        }

        private static UnityEngine.UI.Button CreateNeoLeftTab(
            string name,
            Transform parent,
            Sprite tabSprite,
            TMP_FontAsset antonFont,
            TMP_FontAsset oswaldFont,
            Material cleanArcadeMat,
            Material cleanOswaldMat,
            string title,
            Color bgColor,
            Color shadowColor,
            Color textColor,
            bool showBest,
            out TMPro.TextMeshProUGUI bestText,
            ThemeColorRole bgRole,
            ThemeColorRole shadowRole)
        {
            GameObject go = CreateUIObject(name, parent);
            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = tabSprite;
            img.color = bgColor;
            img.raycastTarget = true;

            var sh = go.AddComponent<UnityEngine.UI.Shadow>();
            sh.effectColor = new Color(shadowColor.r, shadowColor.g, shadowColor.b, 1f);
            sh.effectDistance = new Vector2(10f, -10f);
            sh.useGraphicAlpha = false;

            AddThemeElement(go, true, bgRole, true, shadowRole);

            var btn = go.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.06f, 1.06f, 1.06f, 1f);
            colors.pressedColor = new Color(0.84f, 0.84f, 0.84f, 1f);
            btn.colors = colors;

            var titleTmp = CreateCleanTMP("TabTitle", go.transform, antonFont, title, showBest ? 58f : 56f,
                textColor, TextAlignmentOptions.MidlineLeft, cleanArcadeMat, 1.5f);
            titleTmp.rectTransform.anchorMin = new Vector2(0f, showBest ? 0.34f : 0.08f);
            titleTmp.rectTransform.anchorMax = new Vector2(0.86f, 0.94f);
            titleTmp.rectTransform.offsetMin = new Vector2(38f, 0f);
            titleTmp.rectTransform.offsetMax = Vector2.zero;

            if (showBest)
            {
                bestText = CreateCleanTMP("BestText", go.transform, oswaldFont, "BEST 0", 24f,
                    new Color(textColor.r, textColor.g, textColor.b, 0.90f), TextAlignmentOptions.MidlineLeft, cleanOswaldMat, 1.5f);
                bestText.rectTransform.anchorMin = new Vector2(0f, 0.06f);
                bestText.rectTransform.anchorMax = new Vector2(0.82f, 0.38f);
                bestText.rectTransform.offsetMin = new Vector2(38f, 0f);
                bestText.rectTransform.offsetMax = Vector2.zero;
            }
            else
            {
                bestText = null;
                AddThemeElement(titleTmp.gameObject, true, ThemeColorRole.TextOnInk);
            }

            return btn;
        }

        private static UnityEngine.UI.Button CreateNeoCoinPackRow(
            string name,
            Transform parent,
            Sprite fillSprite,
            Sprite frameSprite,
            Sprite coinSprite,
            TMP_FontAsset antonFont,
            TMP_FontAsset oswaldFont,
            Material cleanArcadeMat,
            Material cleanOswaldMat,
            string title,
            string price,
            Color bgColor,
            Color borderColor,
            Color shadowColor,
            float yPos,
            float tiltZ)
        {
            var btn = CreateNeoButton(name, parent, fillSprite, frameSprite, antonFont, string.Empty, 40f,
                bgColor, Color.white, borderColor, shadowColor, new Vector2(760f, 146f), new Vector2(8f, -8f), tiltZ, cleanArcadeMat);
            btn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, yPos);

            GameObject iconGo = CreateUIObject("CoinIcon", btn.transform);
            RectTransform iRt = iconGo.GetComponent<RectTransform>();
            iRt.anchorMin = new Vector2(0f, 0.5f);
            iRt.anchorMax = new Vector2(0f, 0.5f);
            iRt.pivot = new Vector2(0f, 0.5f);
            iRt.anchoredPosition = new Vector2(28f, 0f);
            iRt.sizeDelta = new Vector2(88f, 88f);
            var iImg = iconGo.AddComponent<UnityEngine.UI.Image>();
            iImg.sprite = coinSprite;
            iImg.preserveAspect = true;
            iImg.raycastTarget = false;

            var tTmp = CreateCleanTMP("PackTitle", btn.transform, antonFont, title, 64f, Color.white, TextAlignmentOptions.MidlineLeft, cleanArcadeMat, 1.5f);
            tTmp.rectTransform.anchorMin = new Vector2(0.19f, 0.08f);
            tTmp.rectTransform.anchorMax = new Vector2(0.66f, 0.92f);
            tTmp.rectTransform.offsetMin = Vector2.zero;
            tTmp.rectTransform.offsetMax = Vector2.zero;

            var pTmp = CreateCleanTMP("PriceText", btn.transform, oswaldFont, price, 48f, Hex("#FFF4DC"), TextAlignmentOptions.Center, cleanOswaldMat, 1.0f);
            pTmp.rectTransform.anchorMin = new Vector2(0.68f, 0.08f);
            pTmp.rectTransform.anchorMax = new Vector2(0.96f, 0.92f);
            pTmp.rectTransform.offsetMin = Vector2.zero;
            pTmp.rectTransform.offsetMax = Vector2.zero;
            return btn;
        }

        private static TMPro.TextMeshProUGUI CreateCleanTMP(
            string name,
            Transform parent,
            TMP_FontAsset font,
            string text,
            float fontSize,
            Color color,
            TextAlignmentOptions alignment,
            Material cleanMat = null,
            float characterSpacing = 1.5f)
        {
            GameObject go = CreateUIObject(name, parent);
            var tmp = go.AddComponent<TMPro.TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            if (cleanMat != null) tmp.fontSharedMaterial = cleanMat;
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = FontStyles.Normal;
            tmp.characterSpacing = characterSpacing;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static UnityEngine.UI.Button CreateCoinPackRow(
            string name,
            Transform parent,
            Sprite btnSprite,
            Sprite coinSprite,
            TMP_FontAsset font,
            TMP_FontAsset subFont,
            Material outlineMat,
            Material subOutlineMat,
            string title,
            string badge,
            string price,
            Color bgColor,
            float yPos)
        {
            var btn = CreateStyledButton(name, parent, btnSprite, font, string.Empty, 40f, bgColor, Color.white, new Vector2(780f, 162f), outlineMat);
            btn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, yPos);

            GameObject iconGo = CreateUIObject("CoinIcon", btn.transform);
            RectTransform iRt = iconGo.GetComponent<RectTransform>();
            iRt.anchorMin = new Vector2(0f, 0.5f);
            iRt.anchorMax = new Vector2(0f, 0.5f);
            iRt.pivot = new Vector2(0f, 0.5f);
            iRt.anchoredPosition = new Vector2(30f, 4f);
            iRt.sizeDelta = new Vector2(96f, 96f);
            var iImg = iconGo.AddComponent<UnityEngine.UI.Image>();
            iImg.sprite = coinSprite;
            iImg.preserveAspect = true;
            iImg.raycastTarget = false;

            var tTmp = CreateTMP("PackTitle", btn.transform, font, title, 48f, new Color(1f, 0.96f, 0.54f, 1f), TextAlignmentOptions.MidlineLeft, outlineMat, 3.5f);
            tTmp.rectTransform.anchorMin = new Vector2(0.19f, 0.45f);
            tTmp.rectTransform.anchorMax = new Vector2(0.68f, 0.92f);
            tTmp.rectTransform.offsetMin = Vector2.zero;
            tTmp.rectTransform.offsetMax = Vector2.zero;

            var bTmp = CreateTMP("PackBadge", btn.transform, subFont, badge, 26f, Color.white, TextAlignmentOptions.MidlineLeft, subOutlineMat, 1f);
            bTmp.rectTransform.anchorMin = new Vector2(0.19f, 0.14f);
            bTmp.rectTransform.anchorMax = new Vector2(0.68f, 0.48f);
            bTmp.rectTransform.offsetMin = Vector2.zero;
            bTmp.rectTransform.offsetMax = Vector2.zero;

            var pTmp = CreateTMP("PriceText", btn.transform, font, price, 48f, Color.white, TextAlignmentOptions.Center, outlineMat, 4f);
            pTmp.rectTransform.anchorMin = new Vector2(0.68f, 0.10f);
            pTmp.rectTransform.anchorMax = new Vector2(0.96f, 0.92f);
            pTmp.rectTransform.offsetMin = Vector2.zero;
            pTmp.rectTransform.offsetMax = Vector2.zero;

            return btn;
        }

        private static UnityEngine.UI.Button CreateWatermelonPlayButton(
            string name,
            Transform parent,
            Sprite watermelonSprite,
            Sprite ribbonSprite,
            TMP_FontAsset font,
            Material outlineMat,
            out TMPro.TextMeshProUGUI bestText)
        {
            GameObject go = CreateUIObject(name, parent);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(336f, 336f);

            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = watermelonSprite;
            img.preserveAspect = true;
            img.raycastTarget = true;

            var btn = go.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.06f, 1.06f, 1.06f, 1f);
            colors.pressedColor = new Color(0.86f, 0.86f, 0.86f, 1f);
            btn.colors = colors;

            var labelTmp = CreateTMP("Label", go.transform, font, "PLAY", 88f, Color.white, TextAlignmentOptions.Center, outlineMat, 5f);
            labelTmp.enableVertexGradient = true;
            labelTmp.colorGradient = new VertexGradient(
                Color.white,
                Color.white,
                new Color(1.00f, 0.94f, 0.56f, 1f),
                new Color(1.00f, 0.90f, 0.42f, 1f)
            );
            StretchFull(labelTmp.rectTransform);
            labelTmp.rectTransform.offsetMin = new Vector2(0f, 14f);
            labelTmp.rectTransform.offsetMax = new Vector2(0f, 0f);
            labelTmp.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -3f);

            // Golden swallowtail pennant ribbon pinned across lower rim for BEST X
            GameObject bestRibbon = CreateUIObject("PlayBestRibbon", go.transform);
            RectTransform brRt = bestRibbon.GetComponent<RectTransform>();
            brRt.anchorMin = new Vector2(0.5f, 0f);
            brRt.anchorMax = new Vector2(0.5f, 0f);
            brRt.pivot = new Vector2(0.5f, 0.5f);
            brRt.anchoredPosition = new Vector2(0f, 22f);
            brRt.sizeDelta = new Vector2(268f, 90f);
            brRt.localRotation = Quaternion.Euler(0f, 0f, -4f);
            var brImg = bestRibbon.AddComponent<UnityEngine.UI.Image>();
            brImg.sprite = ribbonSprite;
            brImg.preserveAspect = true;
            brImg.raycastTarget = false;

            bestText = CreateTMP("BestText", bestRibbon.transform, font, "BEST 0", 31f,
                Color.white, TextAlignmentOptions.Center, outlineMat, 3f);
            StretchFull(bestText.rectTransform);

            return btn;
        }

        private static UnityEngine.UI.Button CreateOrangeHarvestButton(
            string name,
            Transform parent,
            Sprite orangeSprite,
            Sprite ribbonSprite,
            TMP_FontAsset font,
            Material outlineMat,
            out TMPro.TextMeshProUGUI bestText)
        {
            GameObject go = CreateUIObject(name, parent);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(246f, 246f);

            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = orangeSprite;
            img.preserveAspect = true;
            img.raycastTarget = true;

            var btn = go.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.06f, 1.06f, 1.06f, 1f);
            colors.pressedColor = new Color(0.86f, 0.86f, 0.86f, 1f);
            btn.colors = colors;

            var titleTmp = CreateTMP("ModeTitle", go.transform, font, "30S\nHARVEST", 48f, Color.white, TextAlignmentOptions.Center, outlineMat, 4f);
            titleTmp.lineSpacing = -14f;
            StretchFull(titleTmp.rectTransform);
            titleTmp.rectTransform.offsetMin = new Vector2(0f, 18f);
            titleTmp.rectTransform.offsetMax = new Vector2(0f, -6f);

            GameObject bestRibbon = CreateUIObject("HarvestBestRibbon", go.transform);
            RectTransform brRt = bestRibbon.GetComponent<RectTransform>();
            brRt.anchorMin = new Vector2(0.5f, 0f);
            brRt.anchorMax = new Vector2(0.5f, 0f);
            brRt.pivot = new Vector2(0.5f, 0.5f);
            brRt.anchoredPosition = new Vector2(0f, 20f);
            brRt.sizeDelta = new Vector2(228f, 76f);
            brRt.localRotation = Quaternion.Euler(0f, 0f, 3f);
            var brImg = bestRibbon.AddComponent<UnityEngine.UI.Image>();
            brImg.sprite = ribbonSprite;
            brImg.preserveAspect = true;
            brImg.raycastTarget = false;

            bestText = CreateTMP("BestText", bestRibbon.transform, font, "BEST 0", 26f,
                Color.white, TextAlignmentOptions.Center, outlineMat, 3f);
            StretchFull(bestText.rectTransform);

            return btn;
        }

        private static UnityEngine.UI.Button CreateWoodSignShopButton(
            string name,
            Transform parent,
            Sprite woodSignSprite,
            TMP_FontAsset font,
            TMP_FontAsset subFont,
            Material outlineMat,
            Material subOutlineMat)
        {
            GameObject go = CreateUIObject(name, parent);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(428f, 214f);

            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = woodSignSprite;
            img.preserveAspect = true;
            img.raycastTarget = true;

            var btn = go.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.06f, 1.06f, 1.06f, 1f);
            colors.pressedColor = new Color(0.86f, 0.86f, 0.86f, 1f);
            btn.colors = colors;

            var titleTmp = CreateTMP("ShopTitle", go.transform, font, "UPGRADE\nSHOP", 50f, Color.white, TextAlignmentOptions.Center, outlineMat, 4f);
            titleTmp.lineSpacing = -10f;
            titleTmp.enableVertexGradient = true;
            titleTmp.colorGradient = new VertexGradient(
                new Color(1.00f, 0.98f, 0.72f, 1f),
                new Color(1.00f, 0.98f, 0.72f, 1f),
                new Color(1.00f, 0.78f, 0.24f, 1f),
                new Color(1.00f, 0.78f, 0.24f, 1f)
            );
            RectTransform titleRt = titleTmp.rectTransform;
            titleRt.anchorMin = new Vector2(0.08f, 0.26f);
            titleRt.anchorMax = new Vector2(0.92f, 0.90f);
            titleRt.offsetMin = Vector2.zero;
            titleRt.offsetMax = Vector2.zero;

            var subTmp = CreateTMP("ShopSubtitle", go.transform, subFont, "POWER-UPS", 22f, new Color(1.00f, 0.94f, 0.76f, 0.96f), TextAlignmentOptions.Center, subOutlineMat, 2f);
            RectTransform subRt = subTmp.rectTransform;
            subRt.anchorMin = new Vector2(0.10f, 0.12f);
            subRt.anchorMax = new Vector2(0.90f, 0.34f);
            subRt.offsetMin = Vector2.zero;
            subRt.offsetMax = Vector2.zero;

            return btn;
        }

        private static UnityEngine.UI.Button CreateHeroPlayButton(
            string name,
            Transform parent,
            Sprite btnSprite,
            Sprite pillSprite,
            TMP_FontAsset font,
            Material outlineMat,
            string label,
            Color bgColor,
            out TMPro.TextMeshProUGUI bestText)
        {
            GameObject go = CreateUIObject(name, parent);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(470f, 224f);

            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = btnSprite;
            img.type = btnSprite != null ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            img.color = bgColor;
            img.raycastTarget = true;

            var btn = go.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.06f, 1.06f, 1.06f, 1f);
            colors.pressedColor = new Color(0.86f, 0.86f, 0.86f, 1f);
            btn.colors = colors;

            var labelTmp = CreateTMP("Label", go.transform, font, label, 88f, Color.white, TextAlignmentOptions.Center, outlineMat, 5f);
            labelTmp.enableVertexGradient = true;
            labelTmp.colorGradient = new VertexGradient(
                Color.white,
                Color.white,
                new Color(1.00f, 0.94f, 0.62f, 1f),
                new Color(1.00f, 0.94f, 0.62f, 1f)
            );
            StretchFull(labelTmp.rectTransform);
            labelTmp.rectTransform.offsetMin = new Vector2(0f, 8f);
            labelTmp.rectTransform.offsetMax = new Vector2(0f, 0f);

            // Compact floating gold BEST X badge on top-right corner
            GameObject bestPill = CreatePanel("PlayBestBadge", go.transform, pillSprite, new Color(1.00f, 0.74f, 0.10f, 1f));
            RectTransform bpRt = bestPill.GetComponent<RectTransform>();
            bpRt.anchorMin = new Vector2(1f, 1f);
            bpRt.anchorMax = new Vector2(1f, 1f);
            bpRt.pivot = new Vector2(0.85f, 0.5f);
            bpRt.anchoredPosition = new Vector2(8f, -4f);
            bpRt.sizeDelta = new Vector2(232f, 68f);
            bpRt.localRotation = Quaternion.Euler(0f, 0f, -5f);

            bestText = CreateTMP("BestText", bestPill.transform, font, "BEST 0", 30f,
                Color.white, TextAlignmentOptions.Center, outlineMat, 3f);
            StretchFull(bestText.rectTransform);

            return btn;
        }

        private static UnityEngine.UI.Button CreateCompactModeButton(
            string name,
            Transform parent,
            Sprite btnSprite,
            Sprite pillSprite,
            TMP_FontAsset font,
            Material outlineMat,
            string title,
            Color bgColor,
            out TMPro.TextMeshProUGUI bestText)
        {
            GameObject go = CreateUIObject(name, parent);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(416f, 166f);

            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = btnSprite;
            img.type = btnSprite != null ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            img.color = bgColor;
            img.raycastTarget = true;

            var btn = go.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.06f, 1.06f, 1.06f, 1f);
            colors.pressedColor = new Color(0.86f, 0.86f, 0.86f, 1f);
            btn.colors = colors;

            var titleTmp = CreateTMP("ModeTitle", go.transform, font, title, 44f, Color.white, TextAlignmentOptions.Center, outlineMat, 4f);
            RectTransform titleRt = titleTmp.rectTransform;
            titleRt.anchorMin = new Vector2(0.05f, 0.46f);
            titleRt.anchorMax = new Vector2(0.95f, 0.92f);
            titleRt.offsetMin = Vector2.zero;
            titleRt.offsetMax = Vector2.zero;

            GameObject bestPill = CreatePanel("BestPill", go.transform, pillSprite, new Color(0.14f, 0.10f, 0.18f, 0.72f));
            RectTransform bpRt = bestPill.GetComponent<RectTransform>();
            bpRt.anchorMin = new Vector2(0.5f, 0.26f);
            bpRt.anchorMax = new Vector2(0.5f, 0.26f);
            bpRt.pivot = new Vector2(0.5f, 0.5f);
            bpRt.anchoredPosition = Vector2.zero;
            bpRt.sizeDelta = new Vector2(224f, 54f);

            bestText = CreateTMP("BestText", bestPill.transform, font, "BEST 0", 28f, new Color(1f, 0.94f, 0.42f, 1f), TextAlignmentOptions.Center, outlineMat, 3f);
            StretchFull(bestText.rectTransform);

            return btn;
        }

        private static UnityEngine.UI.Button CreateCompactShopButton(
            string name,
            Transform parent,
            Sprite btnSprite,
            TMP_FontAsset font,
            TMP_FontAsset subFont,
            Material outlineMat,
            Material subOutlineMat,
            string title,
            string subtitle,
            Color bgColor)
        {
            GameObject go = CreateUIObject(name, parent);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(416f, 166f);

            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = btnSprite;
            img.type = btnSprite != null ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            img.color = bgColor;
            img.raycastTarget = true;

            var btn = go.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.06f, 1.06f, 1.06f, 1f);
            colors.pressedColor = new Color(0.86f, 0.86f, 0.86f, 1f);
            btn.colors = colors;

            var titleTmp = CreateTMP("ShopTitle", go.transform, font, title, 42f, new Color(1.00f, 0.96f, 0.62f, 1f), TextAlignmentOptions.Center, outlineMat, 4f);
            RectTransform titleRt = titleTmp.rectTransform;
            titleRt.anchorMin = new Vector2(0.05f, 0.36f);
            titleRt.anchorMax = new Vector2(0.95f, 0.90f);
            titleRt.offsetMin = Vector2.zero;
            titleRt.offsetMax = Vector2.zero;

            var subTmp = CreateTMP("ShopSubtitle", go.transform, subFont, subtitle, 24f, new Color(1f, 1f, 1f, 0.92f), TextAlignmentOptions.Center, subOutlineMat, 2f);
            RectTransform subRt = subTmp.rectTransform;
            subRt.anchorMin = new Vector2(0.08f, 0.12f);
            subRt.anchorMax = new Vector2(0.92f, 0.38f);
            subRt.offsetMin = Vector2.zero;
            subRt.offsetMax = Vector2.zero;

            return btn;
        }

        private static UnityEngine.UI.Button CreateModeCardButton(
            string name,
            Transform parent,
            Sprite btnSprite,
            Sprite pillSprite,
            TMP_FontAsset font,
            TMP_FontAsset subFont,
            Material outlineMat,
            Material subOutlineMat,
            string title,
            string subtitle,
            Color bgColor,
            out TMPro.TextMeshProUGUI bestText)
        {
            GameObject go = CreateUIObject(name, parent);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(880f, 212f);

            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = btnSprite;
            img.type = btnSprite != null ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            img.color = bgColor;
            img.raycastTarget = true;

            var btn = go.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.06f, 1.06f, 1.06f, 1f);
            colors.pressedColor = new Color(0.86f, 0.86f, 0.86f, 1f);
            btn.colors = colors;

            // Mode Title (Top-Left, crisp outlined chunky arcade text)
            var titleTmp = CreateTMP("ModeTitle", go.transform, font, title, 56f, Color.white, TextAlignmentOptions.MidlineLeft, outlineMat, 4f);
            RectTransform titleRt = titleTmp.rectTransform;
            titleRt.anchorMin = new Vector2(0f, 0.44f);
            titleRt.anchorMax = new Vector2(0.68f, 0.90f);
            titleRt.offsetMin = new Vector2(44f, 0f);
            titleRt.offsetMax = Vector2.zero;

            // Best Score Pill (Top-Right)
            GameObject bestPill = CreatePanel("BestPill", go.transform, pillSprite, new Color(0.14f, 0.10f, 0.18f, 0.72f));
            RectTransform bpRt = bestPill.GetComponent<RectTransform>();
            bpRt.anchorMin = new Vector2(1f, 0.68f);
            bpRt.anchorMax = new Vector2(1f, 0.68f);
            bpRt.pivot = new Vector2(1f, 0.5f);
            bpRt.anchoredPosition = new Vector2(-38f, 0f);
            bpRt.sizeDelta = new Vector2(246f, 68f);

            bestText = CreateTMP("BestText", bestPill.transform, font, "BEST 0", 32f, new Color(1f, 0.94f, 0.42f, 1f), TextAlignmentOptions.Center, outlineMat, 3f);
            StretchFull(bestText.rectTransform);

            // 1-Line Rule Subtitle (Bottom, chunky bold outlined Roboto-Bold)
            var subTmp = CreateTMP("ModeSubtitle", go.transform, subFont, subtitle, 26f, new Color(1f, 1f, 0.96f, 0.98f), TextAlignmentOptions.MidlineLeft, subOutlineMat, 1f);
            RectTransform subRt = subTmp.rectTransform;
            subRt.anchorMin = new Vector2(0f, 0.12f);
            subRt.anchorMax = new Vector2(1f, 0.46f);
            subRt.offsetMin = new Vector2(44f, 0f);
            subRt.offsetMax = new Vector2(-36f, 0f);

            return btn;
        }

        private static UnityEngine.UI.Button CreateIconButton(
            string name,
            Transform parent,
            Sprite bgSprite,
            Sprite iconSprite,
            Color bgColor,
            Vector2 size,
            out UnityEngine.UI.Image iconImage)
        {
            GameObject go = CreateUIObject(name, parent);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = size;

            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = bgSprite;
            img.type = bgSprite != null ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            img.color = bgColor;
            img.raycastTarget = true;

            var btn = go.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.06f, 1.06f, 1.06f, 1f);
            colors.pressedColor = new Color(0.86f, 0.86f, 0.86f, 1f);
            btn.colors = colors;

            GameObject iconGo = CreateUIObject("Icon", go.transform);
            RectTransform iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0.18f, 0.18f);
            iconRt.anchorMax = new Vector2(0.82f, 0.82f);
            iconRt.offsetMin = Vector2.zero;
            iconRt.offsetMax = Vector2.zero;

            iconImage = iconGo.AddComponent<UnityEngine.UI.Image>();
            iconImage.sprite = iconSprite;
            iconImage.preserveAspect = true;
            iconImage.raycastTarget = false;
            return btn;
        }

        private static GameObject CreateUIObject(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static GameObject CreatePanel(string name, Transform parent, Sprite sprite, Color color)
        {
            GameObject go = CreateUIObject(name, parent);
            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = sprite;
            img.type = sprite != null ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            img.color = color;
            img.raycastTarget = false;
            return go;
        }

        private static TMPro.TextMeshProUGUI CreateTMP(
            string name,
            Transform parent,
            TMP_FontAsset font,
            string text,
            float fontSize,
            Color color,
            TextAlignmentOptions alignment,
            Material outlineMat = null,
            float characterSpacing = 3.5f)
        {
            GameObject go = CreateUIObject(name, parent);
            var tmp = go.AddComponent<TMPro.TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            if (outlineMat != null) tmp.fontSharedMaterial = outlineMat;
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.characterSpacing = characterSpacing;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static UnityEngine.UI.Button CreateStyledButton(
            string name,
            Transform parent,
            Sprite sprite,
            TMP_FontAsset font,
            string label,
            float fontSize,
            Color bgColor,
            Color textColor,
            Vector2 size,
            Material outlineMat = null)
        {
            GameObject go = CreateUIObject(name, parent);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = size;

            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = sprite;
            img.type = sprite != null ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            img.color = bgColor;
            img.raycastTarget = true;

            var btn = go.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.06f, 1.06f, 1.06f, 1f);
            colors.pressedColor = new Color(0.86f, 0.86f, 0.86f, 1f);
            btn.colors = colors;

            var tmp = CreateTMP("Label", go.transform, font, label, fontSize, textColor, TextAlignmentOptions.Center, outlineMat, 4f);
            StretchFull(tmp.rectTransform);
            return btn;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0.5f);
        }

        private static void ConfigureProjectSettings()
        {
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.defaultScreenWidth = 1080;
            PlayerSettings.defaultScreenHeight = 1920;

            var scenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(MainScenePath, true)
            };
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void SetField(Object target, string fieldName, Object value)
        {
            var so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(fieldName);
            if (prop != null)
            {
                prop.objectReferenceValue = value;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void SetField(Object target, string fieldName, int value)
        {
            var so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(fieldName);
            if (prop != null)
            {
                prop.intValue = value;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void SetField(Object target, string fieldName, float value)
        {
            var so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(fieldName);
            if (prop != null)
            {
                prop.floatValue = value;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void SetField(Object target, string fieldName, bool value)
        {
            var so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(fieldName);
            if (prop != null)
            {
                prop.boolValue = value;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void SetField(Object target, string fieldName, string value)
        {
            var so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(fieldName);
            if (prop != null)
            {
                prop.stringValue = value;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void SetField(Object target, string fieldName, Color value)
        {
            var so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(fieldName);
            if (prop != null)
            {
                prop.colorValue = value;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private const string DDAConfigAssetPath = "Assets/Resources/DDAConfig.asset";

        [MenuItem("Catch The Fruit/3. Setup DDA System In Active Scene")]
        public static void SetupDDAInActiveScene()
        {
            DDAConfig ddaConfig = CreateOrLoadDDAConfig();

            var gm = Object.FindFirstObjectByType<GameManager>();
            GameObject systemsRoot = gm != null ? gm.gameObject : GameObject.Find("GameSystems");
            if (systemsRoot == null)
            {
                systemsRoot = new GameObject("GameSystems");
            }

            var profileManager = systemsRoot.GetComponent<PlayerProfileManager>();
            if (profileManager == null) profileManager = systemsRoot.AddComponent<PlayerProfileManager>();

            var difficultyDirector = systemsRoot.GetComponent<DifficultyDirector>();
            if (difficultyDirector == null) difficultyDirector = systemsRoot.AddComponent<DifficultyDirector>();

            var debugOverlay = systemsRoot.GetComponent<DDADebugOverlay>();
            if (debugOverlay == null) debugOverlay = systemsRoot.AddComponent<DDADebugOverlay>();

            SetField(profileManager, "config", ddaConfig);
            SetField(difficultyDirector, "config", ddaConfig);

            EditorUtility.SetDirty(systemsRoot);
            EditorSceneManager.MarkSceneDirty(systemsRoot.scene);
            EditorSceneManager.SaveScene(systemsRoot.scene);
            AssetDatabase.SaveAssets();
            Debug.Log($"[CatchTheFruitSceneBuilder] DDA System wired on '{systemsRoot.name}' with '{DDAConfigAssetPath}'.");
        }

        private static DDAConfig CreateOrLoadDDAConfig()
        {
            string resourcesDir = Path.Combine(Application.dataPath, "Resources");
            if (!Directory.Exists(resourcesDir))
            {
                Directory.CreateDirectory(resourcesDir);
                AssetDatabase.Refresh();
            }

            var existing = AssetDatabase.LoadAssetAtPath<DDAConfig>(DDAConfigAssetPath);
            if (existing != null)
            {
                return existing;
            }

            var created = ScriptableObject.CreateInstance<DDAConfig>();
            AssetDatabase.CreateAsset(created, DDAConfigAssetPath);
            EditorUtility.SetDirty(created);
            AssetDatabase.SaveAssets();
            return created;
        }

        [MenuItem("Catch The Fruit/4. Setup 3 New Modes & UI In Active Scene")]
        public static void SetupExtendedModesInActiveScene()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("[CatchTheFruitSceneBuilder] Please exit Play Mode before running Setup 3 New Modes & UI.");
                return;
            }

            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != MainScenePath && File.Exists(Path.GetFullPath(MainScenePath)) && !scene.isDirty)
            {
                scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
            }

            var gm = Object.FindFirstObjectByType<GameManager>(FindObjectsInactive.Include);
            GameObject systemsRoot = gm != null ? gm.gameObject : GameObject.Find("GameSystems");
            if (systemsRoot == null)
            {
                systemsRoot = new GameObject("GameSystems");
            }

            var uiManager = Object.FindFirstObjectByType<UIManager>(FindObjectsInactive.Include);
            var tm = Object.FindFirstObjectByType<ThemeManager>(FindObjectsInactive.Include);
            ThemeDefinition defaultTheme = AssetDatabase.LoadAssetAtPath<ThemeDefinition>("Assets/Resources/Themes/Theme_SunburstMarket.asset");
            if (defaultTheme == null && tm != null && tm.Themes != null && tm.Themes.Length > 0)
            {
                defaultTheme = tm.Themes[0];
            }

            BuildAndWireExtendedModes(systemsRoot, uiManager, defaultTheme);

            if (systemsRoot != null) EditorUtility.SetDirty(systemsRoot);
            if (uiManager != null) EditorUtility.SetDirty(uiManager);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[CatchTheFruitSceneBuilder] Wired Hardcore, Daily Order, and Craving modes + UI in active scene!");
        }

        private static void DestroyExistingChildIfPresent(Transform parent, string childName)
        {
            if (parent == null) return;
            Transform existing = parent.Find(childName);
            if (existing != null)
            {
                Object.DestroyImmediate(existing.gameObject);
            }
        }

        private static void BuildAndWireExtendedModes(GameObject systemsRoot, UIManager uiManager, ThemeDefinition defaultTheme)
        {
            if (systemsRoot != null)
            {
                var dailyMgr = systemsRoot.GetComponent<DailyOrderManager>();
                if (dailyMgr == null) dailyMgr = systemsRoot.AddComponent<DailyOrderManager>();

                var cravingCtrl = systemsRoot.GetComponent<CravingModeController>();
                if (cravingCtrl == null) cravingCtrl = systemsRoot.AddComponent<CravingModeController>();

                SetField(cravingCtrl, "appleFallbackSprite", LoadSprite("Apple.png"));
                SetField(cravingCtrl, "bananaFallbackSprite", LoadSprite("Banana.png"));
                SetField(cravingCtrl, "orangeFallbackSprite", LoadSprite("Orange.png"));
                SetField(cravingCtrl, "watermelonFallbackSprite", LoadSprite("Watermelon.png"));
                SetField(cravingCtrl, "strawberryFallbackSprite", LoadSprite("Strawberry.png"));
            }

            if (uiManager == null) return;

            TMP_FontAsset arcadeFont = LoadArcadeTMPFont();
            TMP_FontAsset antonFont = LoadTMPFontByPath("Assets/TextMesh Pro/Examples & Extras/Resources/Fonts & Materials/Anton SDF.asset", arcadeFont);
            TMP_FontAsset oswaldFont = LoadTMPFontByPath("Assets/TextMesh Pro/Examples & Extras/Resources/Fonts & Materials/Oswald Bold SDF.asset", arcadeFont);
            Material cleanArcadeMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsFolder}/NeoCleanArcadeMat.mat")
                ?? CreateTMPCleanMaterial($"{MaterialsFolder}/NeoCleanArcadeMat.mat", antonFont);
            Material cleanOswaldMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsFolder}/NeoCleanOswaldMat.mat")
                ?? CreateTMPCleanMaterial($"{MaterialsFolder}/NeoCleanOswaldMat.mat", oswaldFont);

            Sprite neoStickerSprite = LoadSprite("UI/UI_NeoSticker.png");
            Sprite neoFrameSprite = LoadSprite("UI/UI_NeoFrame.png");
            Sprite coinIconSprite = LoadSprite("UI/CoinIcon.png") ?? LoadSprite("UI_CoinIcon.png");
            Sprite adPlayIconSprite = LoadSprite("UI/AdPlayIcon.png");
            Sprite starburstSprite = LoadSprite("UI_Starburst.png");
            Sprite appleSprite = LoadSprite("Apple.png");

            Color primaryBg = defaultTheme != null ? defaultTheme.primaryBgColor : Hex("#FFF4DC");
            Color inkCol = defaultTheme != null ? defaultTheme.inkAndSecondaryColor : Hex("#18222E");
            Color accentCol = defaultTheme != null ? defaultTheme.accentColor : Hex("#FF3B4E");
            Color popYellow = defaultTheme != null ? defaultTheme.secondaryAccentColor : Hex("#FFD720");
            Color shadowCol = defaultTheme != null ? defaultTheme.shadowColor : Hex("#18222E");
            Color textOnPrimary = defaultTheme != null ? defaultTheme.textOnPrimaryColor : inkCol;
            Color textOnInk = defaultTheme != null ? defaultTheme.textOnInkColor : primaryBg;
            Color dimCol = defaultTheme != null ? defaultTheme.dimBackdropColor : new Color(0.094f, 0.133f, 0.180f, 0.68f);

            Transform canvasTr = uiManager.transform;
            Transform hudSafeArea = canvasTr.Find("HUD_SafeArea");
            Transform mainMenu = canvasTr.Find("MainMenuPanel");
            Transform menuSafe = mainMenu != null ? mainMenu.Find("MenuSafeContent") : null;
            Transform gameOverCard = canvasTr.Find("GameOverPanel/GameOverCard");
            Transform goCoinsRow = gameOverCard != null ? gameOverCard.Find("GameOverCoinsRow") : null;
            Transform coinHudSafe = canvasTr.Find("CoinHudSafeArea");

            // ------------------------------------------------------------------
            // 1. DAILY ORDER HUD Pill (inside HUD_SafeArea, non-blocking)
            // ------------------------------------------------------------------
            RectTransform dailyHudRt = null;
            UnityEngine.UI.Image dailyHudBg = null;
            TMPro.TextMeshProUGUI dailyHudText = null;
            RectTransform dailyHudFillRt = null;

            if (hudSafeArea != null)
            {
                DestroyExistingChildIfPresent(hudSafeArea, "DailyOrderHudPill");
                GameObject dailyPill = CreateNeoStickerPanel("DailyOrderHudPill", hudSafeArea, neoStickerSprite, neoFrameSprite,
                    new Color(0.08f, 0.11f, 0.18f, 0.96f), inkCol, shadowCol, new Vector2(7f, -7f), -1.0f,
                    null, ThemeColorRole.InkSecondary, ThemeColorRole.Shadow);
                dailyHudRt = dailyPill.GetComponent<RectTransform>();
                dailyHudRt.anchorMin = new Vector2(0.5f, 1f);
                dailyHudRt.anchorMax = new Vector2(0.5f, 1f);
                dailyHudRt.pivot = new Vector2(0.5f, 1f);
                dailyHudRt.anchoredPosition = new Vector2(0f, -252f);
                dailyHudRt.sizeDelta = new Vector2(510f, 70f);
                dailyHudBg = dailyPill.GetComponent<UnityEngine.UI.Image>();

                dailyHudText = CreateCleanTMP("DailyOrderHudText", dailyPill.transform, oswaldFont, "JUICY!  0/3", 30f,
                    Color.white, TextAlignmentOptions.Center, cleanOswaldMat, 1.8f);
                dailyHudText.enableAutoSizing = true;
                dailyHudText.fontSizeMin = 20f;
                dailyHudText.fontSizeMax = 30f;
                dailyHudText.rectTransform.anchorMin = new Vector2(0.04f, 0.22f);
                dailyHudText.rectTransform.anchorMax = new Vector2(0.96f, 0.94f);
                dailyHudText.rectTransform.offsetMin = Vector2.zero;
                dailyHudText.rectTransform.offsetMax = Vector2.zero;

                GameObject trackGo = CreateUIObject("ProgressTrack", dailyPill.transform);
                RectTransform trackRt = trackGo.GetComponent<RectTransform>();
                trackRt.anchorMin = new Vector2(0.05f, 0f);
                trackRt.anchorMax = new Vector2(0.95f, 0f);
                trackRt.pivot = new Vector2(0.5f, 0f);
                trackRt.anchoredPosition = new Vector2(0f, 6f);
                trackRt.sizeDelta = new Vector2(0f, 8f);
                var trackImg = trackGo.AddComponent<UnityEngine.UI.Image>();
                trackImg.color = new Color(0f, 0f, 0f, 0.48f);
                trackImg.raycastTarget = false;

                GameObject fillGo = CreateUIObject("Fill", trackGo.transform);
                dailyHudFillRt = fillGo.GetComponent<RectTransform>();
                dailyHudFillRt.anchorMin = Vector2.zero;
                dailyHudFillRt.anchorMax = new Vector2(0.35f, 1f);
                dailyHudFillRt.offsetMin = Vector2.zero;
                dailyHudFillRt.offsetMax = Vector2.zero;
                var fillImg = fillGo.AddComponent<UnityEngine.UI.Image>();
                fillImg.color = Hex("#1CC962");
                fillImg.raycastTarget = false;

                dailyPill.SetActive(false);
            }

            // ------------------------------------------------------------------
            // 2. CRAVING Target Fruit HUD Card (inside HUD_SafeArea, prominent & safe)
            // ------------------------------------------------------------------
            RectTransform cravingHudRt = null;
            UnityEngine.UI.Image cravingHudBg = null;
            UnityEngine.UI.Image cravingGlowFrame = null;
            UnityEngine.UI.Image cravingIcon = null;
            TMPro.TextMeshProUGUI cravingHeaderTmp = null;
            TMPro.TextMeshProUGUI cravingNameTmp = null;
            RectTransform cravingFillRt = null;
            UnityEngine.UI.Image cravingFillImg = null;

            if (hudSafeArea != null)
            {
                DestroyExistingChildIfPresent(hudSafeArea, "CravingTargetHud");
                GameObject cravingCard = CreateNeoStickerPanel("CravingTargetHud", hudSafeArea, neoStickerSprite, neoFrameSprite,
                    new Color(0.07f, 0.08f, 0.14f, 0.96f), popYellow, shadowCol, new Vector2(9f, -9f), 1.0f);
                cravingHudRt = cravingCard.GetComponent<RectTransform>();
                cravingHudRt.anchorMin = new Vector2(0.5f, 1f);
                cravingHudRt.anchorMax = new Vector2(0.5f, 1f);
                cravingHudRt.pivot = new Vector2(0.5f, 1f);
                cravingHudRt.anchoredPosition = new Vector2(0f, -250f);
                cravingHudRt.sizeDelta = new Vector2(436f, 122f);
                cravingHudBg = cravingCard.GetComponent<UnityEngine.UI.Image>();
                cravingGlowFrame = cravingCard.transform.Find("InkFrame")?.GetComponent<UnityEngine.UI.Image>();
                if (cravingGlowFrame != null) cravingGlowFrame.color = popYellow;

                GameObject haloGo = CreateUIObject("TargetHalo", cravingCard.transform);
                RectTransform haloRt = haloGo.GetComponent<RectTransform>();
                haloRt.anchorMin = new Vector2(0f, 0.5f);
                haloRt.anchorMax = new Vector2(0f, 0.5f);
                haloRt.pivot = new Vector2(0.5f, 0.5f);
                haloRt.anchoredPosition = new Vector2(68f, 4f);
                haloRt.sizeDelta = new Vector2(108f, 108f);
                var haloImg = haloGo.AddComponent<UnityEngine.UI.Image>();
                haloImg.sprite = starburstSprite;
                haloImg.color = new Color(1.00f, 0.90f, 0.26f, 0.36f);
                haloImg.raycastTarget = false;

                GameObject iconGo = CreateUIObject("CravingTargetIcon", cravingCard.transform);
                RectTransform iconRt = iconGo.GetComponent<RectTransform>();
                iconRt.anchorMin = new Vector2(0f, 0.5f);
                iconRt.anchorMax = new Vector2(0f, 0.5f);
                iconRt.pivot = new Vector2(0.5f, 0.5f);
                iconRt.anchoredPosition = new Vector2(68f, 4f);
                iconRt.sizeDelta = new Vector2(88f, 88f);
                cravingIcon = iconGo.AddComponent<UnityEngine.UI.Image>();
                cravingIcon.sprite = appleSprite;
                cravingIcon.preserveAspect = true;
                cravingIcon.raycastTarget = false;

                cravingHeaderTmp = CreateCleanTMP("CravingHeaderText", cravingCard.transform, oswaldFont, "ONLY CATCH", 22f,
                    new Color(1.00f, 0.94f, 0.68f, 1f), TextAlignmentOptions.BottomLeft, cleanOswaldMat, 2.2f);
                cravingHeaderTmp.rectTransform.anchorMin = new Vector2(0.30f, 0.56f);
                cravingHeaderTmp.rectTransform.anchorMax = new Vector2(0.95f, 0.92f);
                cravingHeaderTmp.rectTransform.offsetMin = Vector2.zero;
                cravingHeaderTmp.rectTransform.offsetMax = Vector2.zero;

                cravingNameTmp = CreateCleanTMP("CravingFruitNameText", cravingCard.transform, antonFont, "APPLE", 50f,
                    Color.white, TextAlignmentOptions.TopLeft, cleanArcadeMat, 1.5f);
                cravingNameTmp.enableAutoSizing = true;
                cravingNameTmp.fontSizeMin = 30f;
                cravingNameTmp.fontSizeMax = 50f;
                cravingNameTmp.rectTransform.anchorMin = new Vector2(0.30f, 0.14f);
                cravingNameTmp.rectTransform.anchorMax = new Vector2(0.95f, 0.60f);
                cravingNameTmp.rectTransform.offsetMin = Vector2.zero;
                cravingNameTmp.rectTransform.offsetMax = Vector2.zero;

                GameObject trackGo = CreateUIObject("CravingTimerTrack", cravingCard.transform);
                RectTransform trackRt = trackGo.GetComponent<RectTransform>();
                trackRt.anchorMin = new Vector2(0.05f, 0f);
                trackRt.anchorMax = new Vector2(0.95f, 0f);
                trackRt.pivot = new Vector2(0.5f, 0f);
                trackRt.anchoredPosition = new Vector2(0f, 6f);
                trackRt.sizeDelta = new Vector2(0f, 8f);
                var trackImg = trackGo.AddComponent<UnityEngine.UI.Image>();
                trackImg.color = new Color(0f, 0f, 0f, 0.50f);
                trackImg.raycastTarget = false;

                GameObject fillGo = CreateUIObject("Fill", trackGo.transform);
                cravingFillRt = fillGo.GetComponent<RectTransform>();
                cravingFillRt.anchorMin = Vector2.zero;
                cravingFillRt.anchorMax = Vector2.one;
                cravingFillRt.offsetMin = Vector2.zero;
                cravingFillRt.offsetMax = Vector2.zero;
                cravingFillImg = fillGo.AddComponent<UnityEngine.UI.Image>();
                cravingFillImg.color = Hex("#FF3B4E");
                cravingFillImg.raycastTarget = false;

                // Keep EventBanner on top of HUD pills when sliding across screen
                Transform eb = hudSafeArea.Find("EventBanner");
                if (eb != null) eb.SetAsLastSibling();

                cravingCard.SetActive(false);
            }

            // ------------------------------------------------------------------
            // 3. CASUAL 5-ITEM NEO-POP MAIN MENU + OTHER MODES + LIVE SKIN PICKER
            // ------------------------------------------------------------------
            RectTransform modeDeckRt = null;
            var modeBindings = new List<UIManager.ModeCardBinding>(3);
            TMPro.TextMeshProUGUI selectedInfoTmp = null;
            UnityEngine.UI.Button menuClaimBtn = null;
            UnityEngine.UI.Button newShopBtn = null;
            UnityEngine.UI.Button timedCardBtn = null;
            TMPro.TextMeshProUGUI timedCardSub = null;
            TMPro.TextMeshProUGUI playModeSubTagTmp = null;
            GameObject play2xBadgeGo = null;

            GameObject casualMainRoot = null;
            GameObject casualOtherRoot = null;
            UnityEngine.UI.Button quickPlayBtn = null;
            TMPro.TextMeshProUGUI quickPlayBestTmp = null;
            UnityEngine.UI.Button dailyMenuBtn = null;
            TMPro.TextMeshProUGUI dailyMenuSubTmp = null;
            GameObject dailyMenuBadgeGo = null;
            TMPro.TextMeshProUGUI dailyMenuBadgeTmp = null;
            UnityEngine.UI.Button anotherModeBtn = null;
            UnityEngine.UI.Button backFromModesBtn = null;
            UnityEngine.UI.Button upgradeMenuBtn = null;
            UnityEngine.UI.Button changeSkinMenuBtn = null;
            TMPro.TextMeshProUGUI changeSkinSubTmp = null;
            SkinPickerUI skinPickerComp = null;

            if (menuSafe != null)
            {
                Transform titleTr = menuSafe.Find("TitleLogo");
                if (titleTr is RectTransform tRt)
                {
                    tRt.anchorMin = new Vector2(0.5f, 0.815f);
                    tRt.anchorMax = new Vector2(0.5f, 0.815f);
                    tRt.anchoredPosition = Vector2.zero;
                    tRt.localScale = Vector3.one * 0.96f;
                }

                // Live Hero Basket showcase anchored right alongside the action stack
                Transform basketAnchorTr = menuSafe.Find("BasketMenuAnchor");
                if (basketAnchorTr is RectTransform baRt)
                {
                    baRt.anchorMin = new Vector2(0.75f, 0.23f);
                    baRt.anchorMax = new Vector2(0.75f, 0.23f);
                    baRt.anchoredPosition = Vector2.zero;
                }

                // Hide legacy floating PlayButton & ambiguous QuickThemeButton ("BLOCKY")
                Transform legacyPlayBtn = menuSafe.Find("PlayButton");
                if (legacyPlayBtn != null) legacyPlayBtn.gameObject.SetActive(false);
                Transform legacyQuickTheme = menuSafe.Find("QuickThemeButton");
                if (legacyQuickTheme != null) legacyQuickTheme.gameObject.SetActive(false);
                Transform oldTimed = menuSafe.Find("ModeBtn_Timed30s");
                if (oldTimed != null) oldTimed.gameObject.SetActive(false);
                Transform oldShop = menuSafe.Find("MainMenuShopButton");
                if (oldShop != null) oldShop.gameObject.SetActive(false);

                DestroyExistingChildIfPresent(menuSafe, "ModeSelectorDeck");
                GameObject deckGo = CreateUIObject("ModeSelectorDeck", menuSafe);
                deckGo.AddComponent<CanvasGroup>();
                modeDeckRt = deckGo.GetComponent<RectTransform>();
                modeDeckRt.anchorMin = new Vector2(0.36f, 0.42f);
                modeDeckRt.anchorMax = new Vector2(0.36f, 0.42f);
                modeDeckRt.pivot = new Vector2(0.5f, 0.5f);
                modeDeckRt.anchoredPosition = Vector2.zero;
                modeDeckRt.sizeDelta = new Vector2(640f, 680f);

                // ---- A. PRIMARY 5-ITEM CASUAL LIST ----
                casualMainRoot = CreateUIObject("CasualMainActionList", modeDeckRt);
                StretchFull(casualMainRoot.GetComponent<RectTransform>());

                // 1. QUICK PLAY (Hero Accent Card — launches Double-Tap Sell immediately)
                GameObject qpGo = CreateNeoStickerPanel("Btn_QuickPlay", casualMainRoot.transform, neoStickerSprite, neoFrameSprite,
                    accentCol, inkCol, shadowCol, new Vector2(10f, -10f), -2.0f,
                    ThemeColorRole.Accent, ThemeColorRole.InkSecondary, ThemeColorRole.Shadow);
                RectTransform qpRt = qpGo.GetComponent<RectTransform>();
                qpRt.anchoredPosition = new Vector2(0f, 250f);
                qpRt.sizeDelta = new Vector2(560f, 134f);
                var qpBg = qpGo.GetComponent<UnityEngine.UI.Image>();
                qpBg.raycastTarget = true;
                quickPlayBtn = qpGo.AddComponent<UnityEngine.UI.Button>();
                quickPlayBtn.targetGraphic = qpBg;

                var qpTitle = CreateCleanTMP("Title", qpGo.transform, antonFont, "QUICK PLAY", 66f,
                    Color.white, TextAlignmentOptions.MidlineLeft, cleanArcadeMat, 1.5f);
                AddThemeElement(qpTitle.gameObject, true, ThemeColorRole.TextOnAccent);
                qpTitle.rectTransform.anchorMin = new Vector2(0.07f, 0.30f);
                qpTitle.rectTransform.anchorMax = new Vector2(0.92f, 0.94f);
                qpTitle.rectTransform.offsetMin = Vector2.zero;
                qpTitle.rectTransform.offsetMax = Vector2.zero;

                quickPlayBestTmp = CreateCleanTMP("BestText", qpGo.transform, oswaldFont, "BEST 0", 28f,
                    popYellow, TextAlignmentOptions.MidlineLeft, cleanOswaldMat, 1.6f);
                quickPlayBestTmp.rectTransform.anchorMin = new Vector2(0.07f, 0.06f);
                quickPlayBestTmp.rectTransform.anchorMax = new Vector2(0.88f, 0.38f);
                quickPlayBestTmp.rectTransform.offsetMin = Vector2.zero;
                quickPlayBestTmp.rectTransform.offsetMax = Vector2.zero;

                var qpArrow = CreateCleanTMP("Arrow", qpGo.transform, antonFont, "▶", 56f,
                    Color.white, TextAlignmentOptions.Center, cleanArcadeMat, 1.0f);
                AddThemeElement(qpArrow.gameObject, true, ThemeColorRole.TextOnAccent);
                qpArrow.rectTransform.anchorMin = new Vector2(0.80f, 0.14f);
                qpArrow.rectTransform.anchorMax = new Vector2(0.96f, 0.86f);
                qpArrow.rectTransform.offsetMin = Vector2.zero;
                qpArrow.rectTransform.offsetMax = Vector2.zero;

                // 2. DAILY ORDER (Progress + non-overlapping red badge tucked inside right)
                GameObject dailyGo = CreateNeoStickerPanel("Btn_DailyOrder", casualMainRoot.transform, neoStickerSprite, neoFrameSprite,
                    popYellow, inkCol, shadowCol, new Vector2(8f, -8f), 1.4f);
                RectTransform dRt = dailyGo.GetComponent<RectTransform>();
                dRt.anchoredPosition = new Vector2(10f, 112f);
                dRt.sizeDelta = new Vector2(540f, 108f);
                var dBg = dailyGo.GetComponent<UnityEngine.UI.Image>();
                dBg.raycastTarget = true;
                dailyMenuBtn = dailyGo.AddComponent<UnityEngine.UI.Button>();
                dailyMenuBtn.targetGraphic = dBg;

                var dTitle = CreateCleanTMP("Title", dailyGo.transform, antonFont, "DAILY ORDER", 46f,
                    inkCol, TextAlignmentOptions.MidlineLeft, cleanArcadeMat, 1.3f);
                dTitle.rectTransform.anchorMin = new Vector2(0.07f, 0.40f);
                dTitle.rectTransform.anchorMax = new Vector2(0.76f, 0.94f);
                dTitle.rectTransform.offsetMin = Vector2.zero;
                dTitle.rectTransform.offsetMax = Vector2.zero;

                dailyMenuSubTmp = CreateCleanTMP("SubText", dailyGo.transform, oswaldFont, "0/5 • +200", 26f,
                    inkCol, TextAlignmentOptions.MidlineLeft, cleanOswaldMat, 1.4f);
                dailyMenuSubTmp.rectTransform.anchorMin = new Vector2(0.07f, 0.06f);
                dailyMenuSubTmp.rectTransform.anchorMax = new Vector2(0.76f, 0.42f);
                dailyMenuSubTmp.rectTransform.offsetMin = Vector2.zero;
                dailyMenuSubTmp.rectTransform.offsetMax = Vector2.zero;

                dailyMenuBadgeGo = CreateNeoStickerPanel("DailyBadge", dailyGo.transform, neoStickerSprite, neoFrameSprite,
                    Hex("#FF2038"), inkCol, shadowCol, new Vector2(4f, -4f), -5f);
                RectTransform dbRt = dailyMenuBadgeGo.GetComponent<RectTransform>();
                dbRt.anchorMin = new Vector2(1f, 0.5f);
                dbRt.anchorMax = new Vector2(1f, 0.5f);
                dbRt.pivot = new Vector2(1f, 0.5f);
                dbRt.anchoredPosition = new Vector2(-18f, 0f);
                dbRt.sizeDelta = new Vector2(110f, 54f);
                dailyMenuBadgeTmp = CreateCleanTMP("BadgeText", dailyMenuBadgeGo.transform, antonFont, "!", 30f,
                    Color.white, TextAlignmentOptions.Center, cleanArcadeMat, 1.0f);
                dailyMenuBadgeTmp.enableAutoSizing = true;
                dailyMenuBadgeTmp.fontSizeMin = 18f;
                dailyMenuBadgeTmp.fontSizeMax = 30f;
                StretchFull(dailyMenuBadgeTmp.rectTransform);

                // 3. ANOTHER MODE (Opens OtherModesList)
                GameObject amGo = CreateNeoStickerPanel("Btn_AnotherMode", casualMainRoot.transform, neoStickerSprite, neoFrameSprite,
                    primaryBg, inkCol, shadowCol, new Vector2(8f, -8f), -1.3f,
                    ThemeColorRole.PrimaryBg, ThemeColorRole.InkSecondary, ThemeColorRole.Shadow);
                RectTransform amRt = amGo.GetComponent<RectTransform>();
                amRt.anchoredPosition = new Vector2(-6f, -18f);
                amRt.sizeDelta = new Vector2(540f, 104f);
                var amBg = amGo.GetComponent<UnityEngine.UI.Image>();
                amBg.raycastTarget = true;
                anotherModeBtn = amGo.AddComponent<UnityEngine.UI.Button>();
                anotherModeBtn.targetGraphic = amBg;

                var amTitle = CreateCleanTMP("Title", amGo.transform, antonFont, "ANOTHER MODE", 46f,
                    textOnPrimary, TextAlignmentOptions.MidlineLeft, cleanArcadeMat, 1.3f);
                AddThemeElement(amTitle.gameObject, true, ThemeColorRole.TextOnPrimary);
                amTitle.rectTransform.anchorMin = new Vector2(0.07f, 0.36f);
                amTitle.rectTransform.anchorMax = new Vector2(0.84f, 0.92f);
                amTitle.rectTransform.offsetMin = Vector2.zero;
                amTitle.rectTransform.offsetMax = Vector2.zero;

                var amSub = CreateCleanTMP("SubText", amGo.transform, oswaldFont, "30S • HARDCORE • CRAVING", 22f,
                    textOnPrimary, TextAlignmentOptions.MidlineLeft, cleanOswaldMat, 1.3f);
                AddThemeElement(amSub.gameObject, true, ThemeColorRole.TextOnPrimary);
                amSub.rectTransform.anchorMin = new Vector2(0.07f, 0.08f);
                amSub.rectTransform.anchorMax = new Vector2(0.84f, 0.40f);
                amSub.rectTransform.offsetMin = Vector2.zero;
                amSub.rectTransform.offsetMax = Vector2.zero;

                var amArrow = CreateCleanTMP("Arrow", amGo.transform, antonFont, "▸", 48f,
                    textOnPrimary, TextAlignmentOptions.Center, cleanArcadeMat, 1.0f);
                AddThemeElement(amArrow.gameObject, true, ThemeColorRole.TextOnPrimary);
                amArrow.rectTransform.anchorMin = new Vector2(0.83f, 0.14f);
                amArrow.rectTransform.anchorMax = new Vector2(0.96f, 0.86f);
                amArrow.rectTransform.offsetMin = Vector2.zero;
                amArrow.rectTransform.offsetMax = Vector2.zero;

                // 4. UPGRADE (Opens ShopUI -> Upgrades tab)
                GameObject upGo = CreateNeoStickerPanel("Btn_Upgrade", casualMainRoot.transform, neoStickerSprite, neoFrameSprite,
                    inkCol, inkCol, shadowCol, new Vector2(8f, -8f), 1.5f,
                    ThemeColorRole.InkSecondary, ThemeColorRole.InkSecondary, ThemeColorRole.Shadow);
                RectTransform upRt = upGo.GetComponent<RectTransform>();
                upRt.anchoredPosition = new Vector2(6f, -142f);
                upRt.sizeDelta = new Vector2(540f, 100f);
                var upBg = upGo.GetComponent<UnityEngine.UI.Image>();
                upBg.raycastTarget = true;
                upgradeMenuBtn = upGo.AddComponent<UnityEngine.UI.Button>();
                upgradeMenuBtn.targetGraphic = upBg;
                newShopBtn = upgradeMenuBtn;

                var upTitle = CreateCleanTMP("Title", upGo.transform, antonFont, "UPGRADE", 46f,
                    textOnInk, TextAlignmentOptions.MidlineLeft, cleanArcadeMat, 1.3f);
                AddThemeElement(upTitle.gameObject, true, ThemeColorRole.TextOnInk);
                upTitle.rectTransform.anchorMin = new Vector2(0.07f, 0.28f);
                upTitle.rectTransform.anchorMax = new Vector2(0.86f, 0.92f);
                upTitle.rectTransform.offsetMin = Vector2.zero;
                upTitle.rectTransform.offsetMax = Vector2.zero;

                var upSub = CreateCleanTMP("SubText", upGo.transform, oswaldFont, "SKILLS & POWER-UPS", 22f,
                    popYellow, TextAlignmentOptions.MidlineLeft, cleanOswaldMat, 1.4f);
                upSub.rectTransform.anchorMin = new Vector2(0.07f, 0.06f);
                upSub.rectTransform.anchorMax = new Vector2(0.86f, 0.36f);
                upSub.rectTransform.offsetMin = Vector2.zero;
                upSub.rectTransform.offsetMax = Vector2.zero;

                // 5. CHANGE SKIN (Opens bottom-docked Live Preview SkinPickerDrawer)
                GameObject skGo = CreateNeoStickerPanel("Btn_ChangeSkin", casualMainRoot.transform, neoStickerSprite, neoFrameSprite,
                    Hex("#1CC962"), inkCol, shadowCol, new Vector2(8f, -8f), -1.6f);
                RectTransform skRt = skGo.GetComponent<RectTransform>();
                skRt.anchoredPosition = new Vector2(-4f, -264f);
                skRt.sizeDelta = new Vector2(540f, 100f);
                var skBg = skGo.GetComponent<UnityEngine.UI.Image>();
                skBg.raycastTarget = true;
                changeSkinMenuBtn = skGo.AddComponent<UnityEngine.UI.Button>();
                changeSkinMenuBtn.targetGraphic = skBg;

                var skTitle = CreateCleanTMP("Title", skGo.transform, antonFont, "CHANGE SKIN", 46f,
                    Color.white, TextAlignmentOptions.MidlineLeft, cleanArcadeMat, 1.3f);
                skTitle.rectTransform.anchorMin = new Vector2(0.07f, 0.30f);
                skTitle.rectTransform.anchorMax = new Vector2(0.86f, 0.92f);
                skTitle.rectTransform.offsetMin = Vector2.zero;
                skTitle.rectTransform.offsetMax = Vector2.zero;

                changeSkinSubTmp = CreateCleanTMP("CurrentSkinText", skGo.transform, oswaldFont,
                    defaultTheme != null ? defaultTheme.shortTabLabel : "SUNBURST", 22f,
                    inkCol, TextAlignmentOptions.MidlineLeft, cleanOswaldMat, 1.4f);
                changeSkinSubTmp.rectTransform.anchorMin = new Vector2(0.07f, 0.06f);
                changeSkinSubTmp.rectTransform.anchorMax = new Vector2(0.86f, 0.36f);
                changeSkinSubTmp.rectTransform.offsetMin = Vector2.zero;
                changeSkinSubTmp.rectTransform.offsetMax = Vector2.zero;

                var skArrow = CreateCleanTMP("Arrow", skGo.transform, antonFont, "▸", 46f,
                    Color.white, TextAlignmentOptions.Center, cleanArcadeMat, 1.0f);
                skArrow.rectTransform.anchorMin = new Vector2(0.83f, 0.14f);
                skArrow.rectTransform.anchorMax = new Vector2(0.96f, 0.86f);
                skArrow.rectTransform.offsetMin = Vector2.zero;
                skArrow.rectTransform.offsetMax = Vector2.zero;

                // ---- B. OTHER MODES SUB-LIST (Shown when tapping ANOTHER MODE) ----
                casualOtherRoot = CreateUIObject("CasualOtherModesList", modeDeckRt);
                StretchFull(casualOtherRoot.GetComponent<RectTransform>());
                casualOtherRoot.SetActive(false);

                // Back button at top
                backFromModesBtn = CreateNeoButton("Btn_BackToMain", casualOtherRoot.transform, neoStickerSprite, neoFrameSprite,
                    antonFont, "← BACK", 36f, inkCol, textOnInk, inkCol, shadowCol,
                    new Vector2(230f, 82f), new Vector2(6f, -6f), -2.5f, cleanArcadeMat,
                    ThemeColorRole.InkSecondary, ThemeColorRole.InkSecondary, ThemeColorRole.Shadow, ThemeColorRole.TextOnInk);
                RectTransform bkRt = backFromModesBtn.GetComponent<RectTransform>();
                bkRt.anchoredPosition = new Vector2(-155f, 260f);

                var otherHeaderTmp = CreateCleanTMP("OtherModesHeader", casualOtherRoot.transform, antonFont, "OTHER MODES", 38f,
                    inkCol, TextAlignmentOptions.MidlineLeft, cleanArcadeMat, 1.4f);
                otherHeaderTmp.rectTransform.anchorMin = new Vector2(0.45f, 0.82f);
                otherHeaderTmp.rectTransform.anchorMax = new Vector2(0.98f, 0.96f);
                otherHeaderTmp.rectTransform.offsetMin = Vector2.zero;
                otherHeaderTmp.rectTransform.offsetMax = Vector2.zero;

                var otherSpecs = new (GameMode mode, string name, string desc, float y, float tilt, bool hasBadge, string badgeLabel)[]
                {
                    (GameMode.Timed30s, "ModeCard_Timed30s", "30s rush! Fruits inside at 0s score", 118f, -1.6f, false, string.Empty),
                    (GameMode.Hardcore, "ModeCard_Hardcore", "1 HP • Fast pace • Double coins",   -42f,  1.5f, true,  "2x COINS"),
                    (GameMode.Craving,  "ModeCard_Craving",  "Catch target fruit only!",         -202f, -1.4f, false, string.Empty)
                };

                for (int i = 0; i < otherSpecs.Length; i++)
                {
                    var spec = otherSpecs[i];
                    GameObject cardGo = CreateNeoStickerPanel(spec.name, casualOtherRoot.transform, neoStickerSprite, neoFrameSprite,
                        spec.mode == GameMode.Hardcore ? accentCol : primaryBg,
                        inkCol, shadowCol, new Vector2(9f, -9f), spec.tilt);
                    RectTransform cRt = cardGo.GetComponent<RectTransform>();
                    cRt.anchoredPosition = new Vector2(0f, spec.y);
                    cRt.sizeDelta = new Vector2(560f, 134f);

                    var bgImg = cardGo.GetComponent<UnityEngine.UI.Image>();
                    bgImg.raycastTarget = true;
                    var frameImg = cardGo.transform.Find("InkFrame")?.GetComponent<UnityEngine.UI.Image>();
                    var btn = cardGo.AddComponent<UnityEngine.UI.Button>();
                    btn.targetGraphic = bgImg;

                    Color tCol = spec.mode == GameMode.Hardcore ? Color.white : textOnPrimary;
                    var titleTmp = CreateCleanTMP("Title", cardGo.transform, antonFont, GameModeInfo.GetShortCardTitle(spec.mode), 50f,
                        tCol, TextAlignmentOptions.MidlineLeft, cleanArcadeMat, 1.3f);
                    titleTmp.rectTransform.anchorMin = new Vector2(0.06f, 0.42f);
                    titleTmp.rectTransform.anchorMax = new Vector2(0.72f, 0.92f);
                    titleTmp.rectTransform.offsetMin = Vector2.zero;
                    titleTmp.rectTransform.offsetMax = Vector2.zero;

                    var subTmp = CreateCleanTMP("SubText", cardGo.transform, oswaldFont, "BEST 0", 24f,
                        tCol, TextAlignmentOptions.MidlineLeft, cleanOswaldMat, 1.3f);
                    subTmp.rectTransform.anchorMin = new Vector2(0.06f, 0.10f);
                    subTmp.rectTransform.anchorMax = new Vector2(0.86f, 0.44f);
                    subTmp.rectTransform.offsetMin = Vector2.zero;
                    subTmp.rectTransform.offsetMax = Vector2.zero;

                    GameObject badgeRoot = null;
                    TMPro.TextMeshProUGUI badgeTmp = null;
                    if (spec.hasBadge)
                    {
                        badgeRoot = CreateNeoStickerPanel("ModeBadge", cardGo.transform, neoStickerSprite, neoFrameSprite,
                            popYellow, inkCol, shadowCol, new Vector2(4f, -4f), 4f);
                        RectTransform bRt = badgeRoot.GetComponent<RectTransform>();
                        bRt.anchorMin = new Vector2(1f, 0.5f);
                        bRt.anchorMax = new Vector2(1f, 0.5f);
                        bRt.pivot = new Vector2(1f, 0.5f);
                        bRt.anchoredPosition = new Vector2(-18f, 16f);
                        bRt.sizeDelta = new Vector2(150f, 44f);

                        badgeTmp = CreateCleanTMP("BadgeText", badgeRoot.transform, antonFont, spec.badgeLabel, 24f,
                            inkCol, TextAlignmentOptions.Center, cleanArcadeMat, 1.0f);
                        StretchFull(badgeTmp.rectTransform);
                    }

                    if (spec.mode == GameMode.Timed30s)
                    {
                        timedCardBtn = btn;
                        timedCardSub = subTmp;
                    }

                    modeBindings.Add(new UIManager.ModeCardBinding
                    {
                        mode = spec.mode,
                        button = btn,
                        cardRect = cRt,
                        backgroundImage = bgImg,
                        frameImage = frameImg,
                        titleText = titleTmp,
                        subText = subTmp,
                        badgeRoot = badgeRoot,
                        badgeText = badgeTmp
                    });
                }

                // ---- C. LIVE-PREVIEW SKIN PICKER DRAWER (Bottom-docked) ----
                DestroyExistingChildIfPresent(menuSafe, "SkinPickerDrawer");
                GameObject drawerGo = CreateNeoStickerPanel("SkinPickerDrawer", menuSafe, neoStickerSprite, neoFrameSprite,
                    primaryBg, inkCol, shadowCol, new Vector2(0f, 8f), 0f,
                    ThemeColorRole.PrimaryBg, ThemeColorRole.InkSecondary, ThemeColorRole.Shadow);
                RectTransform drRt = drawerGo.GetComponent<RectTransform>();
                drRt.anchorMin = new Vector2(0f, 0f);
                drRt.anchorMax = new Vector2(1f, 0.44f);
                drRt.offsetMin = new Vector2(18f, 18f);
                drRt.offsetMax = new Vector2(-18f, 0f);

                // Drawer Header
                var drTitleTmp = CreateCleanTMP("DrawerTitle", drawerGo.transform, antonFont, "CHANGE SKIN", 42f,
                    textOnPrimary, TextAlignmentOptions.MidlineLeft, cleanArcadeMat, 1.3f);
                drTitleTmp.rectTransform.anchorMin = new Vector2(0.04f, 0.82f);
                drTitleTmp.rectTransform.anchorMax = new Vector2(0.45f, 0.96f);
                drTitleTmp.rectTransform.offsetMin = Vector2.zero;
                drTitleTmp.rectTransform.offsetMax = Vector2.zero;

                var previewNameTmp = CreateCleanTMP("PreviewThemeName", drawerGo.transform, oswaldFont, "SUNBURST MARKET", 26f,
                    textOnPrimary, TextAlignmentOptions.Center, cleanOswaldMat, 1.2f);
                previewNameTmp.rectTransform.anchorMin = new Vector2(0.36f, 0.82f);
                previewNameTmp.rectTransform.anchorMax = new Vector2(0.76f, 0.96f);
                previewNameTmp.rectTransform.offsetMin = Vector2.zero;
                previewNameTmp.rectTransform.offsetMax = Vector2.zero;

                GameObject statusBadgeGo = CreateNeoStickerPanel("PreviewStatusBadge", drawerGo.transform, neoStickerSprite, neoFrameSprite,
                    popYellow, inkCol, shadowCol, new Vector2(3f, -3f), -2f);
                RectTransform sbRt = statusBadgeGo.GetComponent<RectTransform>();
                sbRt.anchorMin = new Vector2(0.04f, 0.69f);
                sbRt.anchorMax = new Vector2(0.30f, 0.79f);
                sbRt.offsetMin = Vector2.zero;
                sbRt.offsetMax = Vector2.zero;
                var previewStatusBg = statusBadgeGo.GetComponent<UnityEngine.UI.Image>();
                var previewStatusTmp = CreateCleanTMP("StatusText", statusBadgeGo.transform, antonFont, "EQUIPPED", 22f,
                    inkCol, TextAlignmentOptions.Center, cleanArcadeMat, 1.0f);
                StretchFull(previewStatusTmp.rectTransform);

                var drCloseBtn = CreateNeoButton("CloseSkinPickerBtn", drawerGo.transform, neoStickerSprite, neoFrameSprite,
                    antonFont, "✕", 36f, Hex("#FF2038"), Color.white, inkCol, shadowCol,
                    new Vector2(82f, 70f), new Vector2(4f, -4f), 0f, cleanArcadeMat);
                RectTransform dcRt = drCloseBtn.GetComponent<RectTransform>();
                dcRt.anchorMin = new Vector2(1f, 1f);
                dcRt.anchorMax = new Vector2(1f, 1f);
                dcRt.pivot = new Vector2(1f, 1f);
                dcRt.anchoredPosition = new Vector2(-18f, -16f);

                // Horizontal ScrollRect for Theme Cards
                GameObject scrollGo = CreateUIObject("ThemeScrollView", drawerGo.transform);
                RectTransform srRt = scrollGo.GetComponent<RectTransform>();
                srRt.anchorMin = new Vector2(0.03f, 0.22f);
                srRt.anchorMax = new Vector2(0.97f, 0.68f);
                srRt.offsetMin = Vector2.zero;
                srRt.offsetMax = Vector2.zero;
                var scrollImg = scrollGo.AddComponent<UnityEngine.UI.Image>();
                scrollImg.color = new Color(0f, 0f, 0f, 0.06f);
                var scrollComp = scrollGo.AddComponent<UnityEngine.UI.ScrollRect>();
                scrollComp.horizontal = true;
                scrollComp.vertical = false;
                scrollComp.movementType = UnityEngine.UI.ScrollRect.MovementType.Elastic;

                GameObject viewportGo = CreateUIObject("Viewport", scrollGo.transform);
                StretchFull(viewportGo.GetComponent<RectTransform>());
                viewportGo.AddComponent<UnityEngine.UI.RectMask2D>();
                scrollComp.viewport = viewportGo.GetComponent<RectTransform>();

                GameObject contentGo = CreateUIObject("Content", viewportGo.transform);
                RectTransform contentRt = contentGo.GetComponent<RectTransform>();
                contentRt.anchorMin = new Vector2(0f, 0f);
                contentRt.anchorMax = new Vector2(0f, 1f);
                contentRt.pivot = new Vector2(0f, 0.5f);
                contentRt.anchoredPosition = Vector2.zero;
                contentRt.sizeDelta = new Vector2(2000f, 0f);
                var hlg = contentGo.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
                hlg.spacing = 22f;
                hlg.padding = new RectOffset(18, 18, 10, 10);
                hlg.childAlignment = TextAnchor.MiddleLeft;
                hlg.childControlWidth = false;
                hlg.childControlHeight = false;
                var csf = contentGo.AddComponent<UnityEngine.UI.ContentSizeFitter>();
                csf.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
                csf.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.Unconstrained;
                scrollComp.content = contentRt;

                // Bottom Action Bar
                var drPrimaryBtn = CreateNeoButton("PrimarySkinActionBtn", drawerGo.transform, neoStickerSprite, neoFrameSprite,
                    antonFont, "IN USE", 40f, popYellow, inkCol, inkCol, shadowCol,
                    new Vector2(620f, 94f), new Vector2(6f, -6f), -1f, cleanArcadeMat);
                RectTransform dpRt = drPrimaryBtn.GetComponent<RectTransform>();
                dpRt.anchorMin = new Vector2(0.5f, 0.04f);
                dpRt.anchorMax = new Vector2(0.5f, 0.04f);
                dpRt.pivot = new Vector2(0.5f, 0f);
                dpRt.anchoredPosition = new Vector2(0f, 10f);
                var drPrimaryBg = drPrimaryBtn.GetComponent<UnityEngine.UI.Image>();
                var drPrimaryLabel = drPrimaryBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>();

                var drShopBtn = CreateNeoButton("SecondaryShopBtn", drawerGo.transform, neoStickerSprite, neoFrameSprite,
                    antonFont, "SHOP", 32f, Hex("#FF8F14"), Color.white, inkCol, shadowCol,
                    new Vector2(200f, 94f), new Vector2(5f, -5f), 2f, cleanArcadeMat);
                RectTransform dsRt = drShopBtn.GetComponent<RectTransform>();
                dsRt.anchorMin = new Vector2(1f, 0.04f);
                dsRt.anchorMax = new Vector2(1f, 0.04f);
                dsRt.pivot = new Vector2(1f, 0f);
                dsRt.anchoredPosition = new Vector2(-24f, 10f);
                var drShopLabel = drShopBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>();
                drShopBtn.gameObject.SetActive(false);

                skinPickerComp = menuSafe.GetComponent<SkinPickerUI>();
                if (skinPickerComp == null) skinPickerComp = menuSafe.gameObject.AddComponent<SkinPickerUI>();
                var spSo = new SerializedObject(skinPickerComp);
                spSo.FindProperty("drawerRoot").objectReferenceValue = drawerGo;
                spSo.FindProperty("cardContainer").objectReferenceValue = contentRt;
                spSo.FindProperty("scrollRect").objectReferenceValue = scrollComp;
                spSo.FindProperty("shopUI").objectReferenceValue = Object.FindAnyObjectByType<ShopUI>(FindObjectsInactive.Include);
                spSo.FindProperty("titleText").objectReferenceValue = drTitleTmp;
                spSo.FindProperty("previewNameText").objectReferenceValue = previewNameTmp;
                spSo.FindProperty("previewStatusBadgeText").objectReferenceValue = previewStatusTmp;
                spSo.FindProperty("previewStatusBadgeBg").objectReferenceValue = previewStatusBg;
                spSo.FindProperty("closeButton").objectReferenceValue = drCloseBtn;
                spSo.FindProperty("primaryActionButton").objectReferenceValue = drPrimaryBtn;
                spSo.FindProperty("primaryActionBg").objectReferenceValue = drPrimaryBg;
                spSo.FindProperty("primaryActionLabel").objectReferenceValue = drPrimaryLabel;
                spSo.FindProperty("secondaryShopButton").objectReferenceValue = drShopBtn;
                spSo.FindProperty("secondaryShopLabel").objectReferenceValue = drShopLabel;
                spSo.FindProperty("stickerFillSprite").objectReferenceValue = neoStickerSprite;
                spSo.FindProperty("stickerFrameSprite").objectReferenceValue = neoFrameSprite;
                spSo.FindProperty("headingFont").objectReferenceValue = antonFont;
                spSo.FindProperty("bodyFont").objectReferenceValue = oswaldFont;
                spSo.FindProperty("headingMaterial").objectReferenceValue = cleanArcadeMat;
                spSo.FindProperty("bodyMaterial").objectReferenceValue = cleanOswaldMat;
                spSo.FindProperty("hideWhileOpenA").objectReferenceValue = deckGo;
                spSo.ApplyModifiedPropertiesWithoutUndo();

                drawerGo.SetActive(false);
            }

            // ------------------------------------------------------------------
            // 4. GAME OVER Hardcore "2x COINS" Badge
            // ------------------------------------------------------------------
            GameObject goHardcore2xBadge = null;
            if (goCoinsRow != null)
            {
                DestroyExistingChildIfPresent(goCoinsRow, "Hardcore2xBadge");
                goHardcore2xBadge = CreateNeoStickerPanel("Hardcore2xBadge", goCoinsRow, neoStickerSprite, neoFrameSprite,
                    popYellow, inkCol, shadowCol, new Vector2(5f, -5f), 7f);
                RectTransform h2Rt = goHardcore2xBadge.GetComponent<RectTransform>();
                h2Rt.anchorMin = new Vector2(1f, 1f);
                h2Rt.anchorMax = new Vector2(1f, 1f);
                h2Rt.pivot = new Vector2(0.65f, 0.45f);
                h2Rt.anchoredPosition = new Vector2(12f, 8f);
                h2Rt.sizeDelta = new Vector2(160f, 46f);
                var h2Tmp = CreateCleanTMP("BadgeText", goHardcore2xBadge.transform, antonFont, "2x COINS!", 25f,
                    inkCol, TextAlignmentOptions.Center, cleanArcadeMat, 1.2f);
                StretchFull(h2Tmp.rectTransform);
                goHardcore2xBadge.SetActive(false);
            }

            // ------------------------------------------------------------------
            // 5. DAILY ORDER Reward Celebration & Claim Popup (with 2X Ad Hook)
            // ------------------------------------------------------------------
            DestroyExistingChildIfPresent(canvasTr, "DailyRewardPopupPanel");
            GameObject dailyPopup = CreateUIObject("DailyRewardPopupPanel", canvasTr);
            StretchFull(dailyPopup.GetComponent<RectTransform>());
            var popupDim = dailyPopup.AddComponent<UnityEngine.UI.Image>();
            popupDim.color = dimCol;
            AddThemeElement(dailyPopup, true, ThemeColorRole.DimBackdrop);

            GameObject popupCard = CreateNeoStickerPanel("DailyRewardCard", dailyPopup.transform, neoStickerSprite, neoFrameSprite,
                primaryBg, inkCol, shadowCol, new Vector2(14f, -14f), -1.2f,
                ThemeColorRole.PrimaryBg, ThemeColorRole.InkSecondary, ThemeColorRole.Shadow);
            RectTransform pcRt = popupCard.GetComponent<RectTransform>();
            pcRt.anchorMin = new Vector2(0.5f, 0.5f);
            pcRt.anchorMax = new Vector2(0.5f, 0.5f);
            pcRt.sizeDelta = new Vector2(820f, 760f);

            var popupCloseBtn = CreateNeoButton("CloseDailyPopupButton", popupCard.transform, neoStickerSprite, neoFrameSprite,
                antonFont, "X", 42f, accentCol, Color.white, inkCol, shadowCol, new Vector2(74f, 74f),
                new Vector2(5f, -5f), 3f, cleanArcadeMat);
            RectTransform pcbRt = popupCloseBtn.GetComponent<RectTransform>();
            pcbRt.anchorMin = new Vector2(1f, 1f);
            pcbRt.anchorMax = new Vector2(1f, 1f);
            pcbRt.pivot = new Vector2(1f, 1f);
            pcbRt.anchoredPosition = new Vector2(-18f, -18f);

            var popupTitle = CreateCleanTMP("PopupTitle", popupCard.transform, antonFont, "ORDER COMPLETE!", 74f,
                accentCol, TextAlignmentOptions.Center, cleanArcadeMat, 2.0f);
            AddThemeElement(popupTitle.gameObject, true, ThemeColorRole.Accent);
            popupTitle.rectTransform.anchoredPosition = new Vector2(0f, 246f);
            popupTitle.rectTransform.sizeDelta = new Vector2(700f, 96f);

            var popupMissionTmp = CreateCleanTMP("PopupMissionText", popupCard.transform, oswaldFont, "JUICY!  3/3", 38f,
                textOnPrimary, TextAlignmentOptions.Center, cleanOswaldMat, 2.0f);
            AddThemeElement(popupMissionTmp.gameObject, true, ThemeColorRole.TextOnPrimary);
            popupMissionTmp.rectTransform.anchoredPosition = new Vector2(0f, 148f);
            popupMissionTmp.rectTransform.sizeDelta = new Vector2(680f, 56f);

            GameObject rewardBox = CreateNeoStickerPanel("RewardCoinsBox", popupCard.transform, neoStickerSprite, neoFrameSprite,
                inkCol, popYellow, shadowCol, new Vector2(8f, -8f), 1.5f);
            RectTransform rbRt = rewardBox.GetComponent<RectTransform>();
            rbRt.anchoredPosition = new Vector2(0f, 22f);
            rbRt.sizeDelta = new Vector2(460f, 112f);

            GameObject rCoinGo = CreateUIObject("CoinIcon", rewardBox.transform);
            RectTransform rciRt = rCoinGo.GetComponent<RectTransform>();
            rciRt.anchorMin = new Vector2(0f, 0.5f);
            rciRt.anchorMax = new Vector2(0f, 0.5f);
            rciRt.pivot = new Vector2(0f, 0.5f);
            rciRt.anchoredPosition = new Vector2(24f, 0f);
            rciRt.sizeDelta = new Vector2(68f, 68f);
            var rciImg = rCoinGo.AddComponent<UnityEngine.UI.Image>();
            rciImg.sprite = coinIconSprite;
            rciImg.preserveAspect = true;
            rciImg.raycastTarget = false;

            var popupCoinsTmp = CreateCleanTMP("PopupCoinsText", rewardBox.transform, antonFont, "+200 COINS", 56f,
                popYellow, TextAlignmentOptions.Center, cleanArcadeMat, 1.5f);
            popupCoinsTmp.rectTransform.anchorMin = new Vector2(0.18f, 0f);
            popupCoinsTmp.rectTransform.anchorMax = new Vector2(0.96f, 1f);
            popupCoinsTmp.rectTransform.offsetMin = Vector2.zero;
            popupCoinsTmp.rectTransform.offsetMax = Vector2.zero;

            var claim1xBtn = CreateNeoButton("DailyClaimButton", popupCard.transform, neoStickerSprite, neoFrameSprite,
                antonFont, "CLAIM", 52f, Hex("#1CC962"), Color.white, inkCol, shadowCol, new Vector2(336f, 126f),
                new Vector2(8f, -8f), -1.8f, cleanArcadeMat);
            claim1xBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(-184f, -196f);

            var claim2xBtn = CreateNeoButton("DailyClaim2xAdButton", popupCard.transform, neoStickerSprite, neoFrameSprite,
                antonFont, "   2X (+400)", 40f, Hex("#FF7B1A"), Color.white, inkCol, shadowCol, new Vector2(356f, 126f),
                new Vector2(8f, -8f), 1.8f, cleanArcadeMat);
            claim2xBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(182f, -196f);
            var claim2xLabelTmp = claim2xBtn.GetComponentInChildren<TMPro.TextMeshProUGUI>();

            GameObject adIconGo = CreateUIObject("AdIcon", claim2xBtn.transform);
            RectTransform aiRt = adIconGo.GetComponent<RectTransform>();
            aiRt.anchorMin = new Vector2(0f, 0.5f);
            aiRt.anchorMax = new Vector2(0f, 0.5f);
            aiRt.pivot = new Vector2(0f, 0.5f);
            aiRt.anchoredPosition = new Vector2(18f, 0f);
            aiRt.sizeDelta = new Vector2(54f, 54f);
            var aiImg = adIconGo.AddComponent<UnityEngine.UI.Image>();
            aiImg.sprite = adPlayIconSprite;
            aiImg.preserveAspect = true;
            aiImg.raycastTarget = false;

            dailyPopup.SetActive(false);

            if (coinHudSafe != null)
            {
                coinHudSafe.SetAsLastSibling();
            }

            // ------------------------------------------------------------------
            // 6. Wire UIManager Serialized Fields
            // ------------------------------------------------------------------
            var so = new SerializedObject(uiManager);
            so.FindProperty("dailyOrderHudRoot").objectReferenceValue = dailyHudRt;
            so.FindProperty("dailyOrderHudBg").objectReferenceValue = dailyHudBg;
            so.FindProperty("dailyOrderHudText").objectReferenceValue = dailyHudText;
            so.FindProperty("dailyOrderHudFillRect").objectReferenceValue = dailyHudFillRt;

            so.FindProperty("dailyRewardPopupPanel").objectReferenceValue = dailyPopup;
            so.FindProperty("dailyPopupMissionText").objectReferenceValue = popupMissionTmp;
            so.FindProperty("dailyPopupCoinsText").objectReferenceValue = popupCoinsTmp;
            so.FindProperty("dailyClaimButton").objectReferenceValue = claim1xBtn;
            so.FindProperty("dailyClaim2xAdButton").objectReferenceValue = claim2xBtn;
            so.FindProperty("dailyClaim2xLabel").objectReferenceValue = claim2xLabelTmp;
            so.FindProperty("dailyPopupCloseButton").objectReferenceValue = popupCloseBtn;

            so.FindProperty("cravingHudRoot").objectReferenceValue = cravingHudRt;
            so.FindProperty("cravingHudBg").objectReferenceValue = cravingHudBg;
            so.FindProperty("cravingHudGlowFrame").objectReferenceValue = cravingGlowFrame;
            so.FindProperty("cravingTargetIcon").objectReferenceValue = cravingIcon;
            so.FindProperty("cravingHeaderText").objectReferenceValue = cravingHeaderTmp;
            so.FindProperty("cravingFruitNameText").objectReferenceValue = cravingNameTmp;
            so.FindProperty("cravingTimerFillRect").objectReferenceValue = cravingFillRt;
            so.FindProperty("cravingTimerFillImage").objectReferenceValue = cravingFillImg;

            so.FindProperty("modeSelectorDeckRect").objectReferenceValue = modeDeckRt;
            so.FindProperty("selectedModeInfoText").objectReferenceValue = selectedInfoTmp;
            so.FindProperty("menuClaimDailyButton").objectReferenceValue = menuClaimBtn;
            so.FindProperty("playButtonModeTagText").objectReferenceValue = playModeSubTagTmp;
            so.FindProperty("playButton2xBadge").objectReferenceValue = play2xBadgeGo;
            so.FindProperty("gameOverHardcore2xBadge").objectReferenceValue = goHardcore2xBadge;

            if (newShopBtn != null)
            {
                so.FindProperty("mainMenuShopButton").objectReferenceValue = newShopBtn;
            }
            if (timedCardBtn != null)
            {
                so.FindProperty("timed30sModeButton").objectReferenceValue = timedCardBtn;
            }
            if (timedCardSub != null)
            {
                so.FindProperty("timed30sBestText").objectReferenceValue = timedCardSub;
            }

            // Wire Casual 5-Item Main Menu & Live Skin Picker
            so.FindProperty("casualMainListRoot").objectReferenceValue = casualMainRoot;
            so.FindProperty("casualOtherModesRoot").objectReferenceValue = casualOtherRoot;
            so.FindProperty("quickPlayButton").objectReferenceValue = quickPlayBtn;
            so.FindProperty("quickPlayBestText").objectReferenceValue = quickPlayBestTmp;
            so.FindProperty("dailyOrderMenuButton").objectReferenceValue = dailyMenuBtn;
            so.FindProperty("dailyOrderMenuSubText").objectReferenceValue = dailyMenuSubTmp;
            so.FindProperty("dailyOrderMenuBadge").objectReferenceValue = dailyMenuBadgeGo;
            so.FindProperty("dailyOrderMenuBadgeText").objectReferenceValue = dailyMenuBadgeTmp;
            so.FindProperty("anotherModeButton").objectReferenceValue = anotherModeBtn;
            so.FindProperty("backFromModesButton").objectReferenceValue = backFromModesBtn;
            so.FindProperty("upgradeMenuButton").objectReferenceValue = upgradeMenuBtn;
            so.FindProperty("changeSkinMenuButton").objectReferenceValue = changeSkinMenuBtn;
            so.FindProperty("changeSkinMenuSubText").objectReferenceValue = changeSkinSubTmp;
            so.FindProperty("skinPickerUI").objectReferenceValue = skinPickerComp;

            SerializedProperty cardsProp = so.FindProperty("modeCards");
            cardsProp.ClearArray();
            for (int i = 0; i < modeBindings.Count; i++)
            {
                var b = modeBindings[i];
                cardsProp.InsertArrayElementAtIndex(i);
                SerializedProperty elem = cardsProp.GetArrayElementAtIndex(i);
                elem.FindPropertyRelative("mode").intValue = (int)b.mode;
                elem.FindPropertyRelative("button").objectReferenceValue = b.button;
                elem.FindPropertyRelative("cardRect").objectReferenceValue = b.cardRect;
                elem.FindPropertyRelative("backgroundImage").objectReferenceValue = b.backgroundImage;
                elem.FindPropertyRelative("frameImage").objectReferenceValue = b.frameImage;
                elem.FindPropertyRelative("titleText").objectReferenceValue = b.titleText;
                elem.FindPropertyRelative("subText").objectReferenceValue = b.subText;
                elem.FindPropertyRelative("badgeRoot").objectReferenceValue = b.badgeRoot;
                elem.FindPropertyRelative("badgeText").objectReferenceValue = b.badgeText;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
