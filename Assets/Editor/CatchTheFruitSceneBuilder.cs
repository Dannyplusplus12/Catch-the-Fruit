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
            TMP_FontAsset subFont = LoadSubtitleTMPFont(arcadeFont);
            Material boldOutlineTMPMat = CreateTMPOutlineMaterial($"{MaterialsFolder}/BoldOutlineTMPMat.mat", arcadeFont, 0.25f, 0.28f);
            Material subOutlineTMPMat = subFont == arcadeFont
                ? boldOutlineTMPMat
                : CreateTMPOutlineMaterial($"{MaterialsFolder}/ChunkySubTMPMat.mat", subFont, 0.22f, 0.26f);

            // Step 3: Build Prefabs
            GameObject basketPrefab = BuildBasketPrefab(basketMat, spriteDefaultMat, arcadeFont, boldOutlineTMPMat);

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

            // Step 4: Assemble MainScene.unity
            BuildMainScene(basketPrefab, fruitPrefabs, floatingTextPrefab, wallBounceMat, spriteDefaultMat, particleMat, arcadeFont, subFont, boldOutlineTMPMat, subOutlineTMPMat);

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
        private static GameObject BuildBasketPrefab(PhysicsMaterial2D basketMat, Material spriteMat, TMP_FontAsset fontAsset, Material outlineMat)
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
            var sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = LoadSprite("Basket.png");
            if (spriteMat != null) sr.sharedMaterial = spriteMat;
            sr.color = new Color(1f, 1f, 1f, 0.70f);
            sr.sortingOrder = 10;

            // Back interior wall sits BEHIND fruits (sortingOrder = 2) for realistic inside-the-basket depth
            GameObject backInterior = new GameObject("BackInterior");
            backInterior.transform.SetParent(visual.transform, false);
            var backSr = backInterior.AddComponent<SpriteRenderer>();
            backSr.sprite = LoadSprite("BasketBack.png");
            if (spriteMat != null) backSr.sharedMaterial = spriteMat;
            backSr.color = Color.white;
            backSr.sortingOrder = 2;

            // U-Shaped Physics Container (3 separate BoxCollider2D walls)
            GameObject walls = new GameObject("Walls");
            walls.transform.SetParent(root.transform, false);

            CreateWallCollider(walls.transform, "BottomFloor", new Vector3(0f, -0.34f, 0f), 0f, new Vector2(1.42f, 0.16f), basketMat);
            CreateWallCollider(walls.transform, "LeftWall", new Vector3(-0.79f, 0.04f, 0f), 14f, new Vector2(0.16f, 0.90f), basketMat);
            CreateWallCollider(walls.transform, "RightWall", new Vector3(0.79f, 0.04f, 0f), -14f, new Vector2(0.16f, 0.90f), basketMat);

            // Basket Cavity Scoring Trigger Zone
            GameObject scoringGo = new GameObject("ScoringZone");
            scoringGo.transform.SetParent(root.transform, false);
            scoringGo.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            var triggerBox = scoringGo.AddComponent<BoxCollider2D>();
            triggerBox.isTrigger = true;
            triggerBox.size = new Vector2(1.40f, 0.72f);
            var scoringZone = scoringGo.AddComponent<BasketScoringZone>();

            // World-Space Double-Tap Sell Prompt below basket rim (MarketSell mode affordance)
            GameObject promptGo = new GameObject("SellPromptText");
            promptGo.transform.SetParent(root.transform, false);
            promptGo.transform.localPosition = new Vector3(0f, -0.76f, 0f);
            var promptTmp = promptGo.AddComponent<TMPro.TextMeshPro>();
            if (fontAsset != null) promptTmp.font = fontAsset;
            if (outlineMat != null) promptTmp.fontSharedMaterial = outlineMat;
            promptTmp.text = "2x TAP SELL (1) • 1.0x";
            promptTmp.fontSize = 3.4f;
            promptTmp.fontStyle = FontStyles.Bold;
            promptTmp.characterSpacing = 4f;
            promptTmp.alignment = TextAlignmentOptions.Center;
            promptTmp.color = new Color(1f, 0.96f, 0.72f, 1f);
            promptTmp.sortingOrder = 22;
            promptGo.GetComponent<RectTransform>().sizeDelta = new Vector2(5.4f, 0.9f);
            promptGo.SetActive(false);

            // Put Basket + colliders on dedicated Basket layer (ignores ScreenWalls)
            SetLayerRecursively(root, LayerMask.NameToLayer("Basket"));

            // Wire serialized fields cleanly
            SetField(controller, "scoringZone", scoringZone);
            SetField(juice, "visualRoot", visual.transform);
            SetField(juice, "basketController", controller);
            SetField(juice, "defaultBasketSprite", LoadSprite("Basket.png"));
            WireBasketSpinFrames(juice);
            SetField(scoringZone, "basketJuice", juice);
            SetField(sellController, "scoringZone", scoringZone);
            SetField(sellController, "basketJuice", juice);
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
            TMP_FontAsset subFont,
            Material outlineMat,
            Material subOutlineMat)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Main Camera (9:16 portrait target, Ortho Size = 5)
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.45f, 0.82f, 1f, 1f);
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

            GameObject bgGo = new GameObject("Background");
            bgGo.transform.SetParent(envRoot.transform, false);
            bgGo.transform.position = new Vector3(0f, 0f, 5f);
            bgGo.transform.localScale = new Vector3(1.30f, 1.04f, 1f);
            var bgSr = bgGo.AddComponent<SpriteRenderer>();
            bgSr.sprite = LoadSprite("BgGradient.png");
            if (spriteMat != null) bgSr.sharedMaterial = spriteMat;
            bgSr.sortingOrder = -10;

            GameObject bgOverlayGo = new GameObject("BackgroundOverlay");
            bgOverlayGo.transform.SetParent(envRoot.transform, false);
            bgOverlayGo.transform.position = new Vector3(0f, 0f, 4.9f);
            bgOverlayGo.transform.localScale = new Vector3(1.30f, 1.04f, 1f);
            var bgOverlaySr = bgOverlayGo.AddComponent<SpriteRenderer>();
            bgOverlaySr.sprite = LoadSprite("BgGradient.png");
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
            basketInstance.transform.position = new Vector3(0f, -3.55f, 0f);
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
            systemsRoot.AddComponent<AudioManager>();

            // Meta Economy, Mock IAP, Unity Ads & Random Event Systems
            systemsRoot.AddComponent<EconomyManager>();
            systemsRoot.AddComponent<IAPManager>();
            systemsRoot.AddComponent<AdManager>();
            var eventManager = systemsRoot.AddComponent<EventManager>();
            var eventTransition = systemsRoot.AddComponent<EventTransitionController>();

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

            // 7. Complete Portrait Canvas UI (1080x1920, Scale With Screen Size, Match = 0.5)
            UnityEngine.UI.Image damageFlashOverlay;
            UIManager uiManagerRef;
            BuildUICanvas(
                arcadeFont,
                subFont,
                outlineMat,
                subOutlineMat,
                eventTransition,
                out damageFlashOverlay,
                out uiManagerRef);

            // Wire EventManager & EventTransitionController
            var basketVisual = basketInstance.transform.Find("Visual");
            var basketFrontSr = basketVisual != null ? basketVisual.GetComponent<SpriteRenderer>() : null;
            var basketBackT = basketVisual != null ? basketVisual.Find("BackInterior") : null;
            var basketBackSr = basketBackT != null ? basketBackT.GetComponent<SpriteRenderer>() : null;
            var basketJuiceComp = basketInstance.GetComponent<BasketJuice>();

            SetField(eventManager, "basketController", basketController);
            SetField(eventManager, "transitionController", eventTransition);

            SetField(eventTransition, "baseBgRenderer", bgSr);
            SetField(eventTransition, "overlayBgRenderer", bgOverlaySr);
            SetField(eventTransition, "normalBgSprite", LoadSprite("BgGradient.png"));
            SetField(eventTransition, "magnetBgSprite", LoadSprite("Events/Bg_Magnet.png"));
            SetField(eventTransition, "frenzyBgSprite", LoadSprite("Events/Bg_Frenzy.png"));
            SetField(eventTransition, "miniBgSprite", LoadSprite("Events/Bg_Mini.png"));
            SetField(eventTransition, "cloudsRoot", cloudsRoot.transform);
            SetField(eventTransition, "basketController", basketController);
            SetField(eventTransition, "basketJuice", basketJuiceComp);
            SetField(eventTransition, "basketFrontRenderer", basketFrontSr);
            SetField(eventTransition, "basketBackRenderer", basketBackSr);
            SetField(eventTransition, "normalBasketSprite", LoadSprite("Basket.png"));
            SetField(eventTransition, "magnetBasketSprite", LoadSprite("Events/Basket_Magnet.png"));
            SetField(eventTransition, "frenzyBasketSprite", LoadSprite("Events/Basket_Frenzy.png"));
            SetField(eventTransition, "miniBasketSprite", LoadSprite("Events/Basket_Mini.png"));
            SetField(eventTransition, "mainCamera", cam);
            SetField(eventTransition, "shockwaveRingRenderer", shockwaveSr);
            SetField(eventTransition, "eventConfettiSystem", eventConfetti);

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
        // Portrait uGUI Canvas (1080x1920, Match = 0.5) with Chunky Arcade UI & Safe Area
        // ------------------------------------------------------------------
        private static void BuildUICanvas(
            TMP_FontAsset font,
            TMP_FontAsset subFont,
            Material outlineMat,
            Material subOutlineMat,
            EventTransitionController eventTransition,
            out UnityEngine.UI.Image damageFlashOverlay,
            out UIManager uiManagerOut)
        {
            Sprite btnGlossySprite = LoadSprite("UI_ButtonGlossy.png");
            Sprite cardPanelSprite = LoadSprite("UI_PanelCard.png");
            Sprite hudPillSprite = LoadSprite("UI_HudPill.png");
            Sprite titleRibbonSprite = LoadSprite("UI_TitleRibbon.png");
            Sprite scorePlaqueSprite = LoadSprite("UI_ScorePlaque.png");
            Sprite starburstSprite = LoadSprite("UI_Starburst.png");
            Sprite coinIconSprite = LoadSprite("UI/CoinIcon.png") ?? LoadSprite("UI_CoinIcon.png");
            Sprite adPlayIconSprite = LoadSprite("UI/AdPlayIcon.png");
            Sprite radialRingSprite = LoadSprite("UI/RadialRing.png");
            Sprite roundedRectSprite = LoadSprite("RoundedRect.png");
            Sprite soundOnSprite = LoadSprite("UI_SoundOn.png");
            Sprite soundOffSprite = LoadSprite("UI_SoundOff.png");
            Sprite heartFull = LoadSprite("HeartFull.png");
            Sprite heartEmpty = LoadSprite("HeartEmpty.png");
            Sprite heartPickup = LoadSprite("HeartPickup.png");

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

            // 2. HUD_SafeArea Container (dynamically fits Screen.safeArea + 12px top padding)
            GameObject hudSafeArea = CreateUIObject("HUD_SafeArea", canvasGo.transform);
            StretchFull(hudSafeArea.GetComponent<RectTransform>());
            var safeAreaFitter = hudSafeArea.AddComponent<SafeAreaFitter>();
            SetField(safeAreaFitter, "topPadding", 12f);

            // Top Bar HUD Panel strictly inside HUD_SafeArea (non-overlapping layout for all portrait ratios)
            GameObject topBar = CreateUIObject("TopBarPanel", hudSafeArea.transform);
            RectTransform topBarRt = topBar.GetComponent<RectTransform>();
            topBarRt.anchorMin = new Vector2(0f, 1f);
            topBarRt.anchorMax = new Vector2(1f, 1f);
            topBarRt.pivot = new Vector2(0.5f, 1f);
            topBarRt.anchoredPosition = new Vector2(0f, 0f);
            topBarRt.sizeDelta = new Vector2(-44f, 248f);
            var topBarCG = topBar.AddComponent<CanvasGroup>();

            // Top-Left Focal Point: Radial Starburst Glow BEHIND Score Plaque
            GameObject starburstGo = CreateUIObject("ScoreStarburst", topBar.transform);
            RectTransform starburstRt = starburstGo.GetComponent<RectTransform>();
            starburstRt.anchorMin = new Vector2(0f, 1f);
            starburstRt.anchorMax = new Vector2(0f, 1f);
            starburstRt.pivot = new Vector2(0.5f, 0.5f);
            starburstRt.anchoredPosition = new Vector2(150f, -82f);
            starburstRt.sizeDelta = new Vector2(400f, 256f);
            var starburstImg = starburstGo.AddComponent<UnityEngine.UI.Image>();
            starburstImg.sprite = starburstSprite;
            starburstImg.color = new Color(1.00f, 0.88f, 0.20f, 0f);
            starburstImg.raycastTarget = false;

            // Top-Left: Glossy Golden-Amber Arcade Score Plaque (spans x: [0, 300] on 1036px bar)
            GameObject scoreCard = CreatePanel("ScoreCard", topBar.transform, scorePlaqueSprite != null ? scorePlaqueSprite : hudPillSprite, Color.white);
            RectTransform scoreCardRt = scoreCard.GetComponent<RectTransform>();
            scoreCardRt.anchorMin = new Vector2(0f, 1f);
            scoreCardRt.anchorMax = new Vector2(0f, 1f);
            scoreCardRt.pivot = new Vector2(0.5f, 0.5f);
            scoreCardRt.anchoredPosition = new Vector2(150f, -82f);
            scoreCardRt.sizeDelta = new Vector2(300f, 148f);

            var scoreText = CreateTMP("ScoreText", scoreCard.transform, font, "0", 72f, Color.white, TextAlignmentOptions.Center, outlineMat, 4f);
            scoreText.enableVertexGradient = true;
            scoreText.colorGradient = new VertexGradient(
                new Color(1.00f, 1.00f, 0.94f, 1f),
                new Color(1.00f, 1.00f, 0.94f, 1f),
                new Color(1.00f, 0.86f, 0.30f, 1f),
                new Color(1.00f, 0.86f, 0.30f, 1f)
            );
            RectTransform scoreTextRt = scoreText.rectTransform;
            scoreTextRt.anchorMin = new Vector2(0f, 0.34f);
            scoreTextRt.anchorMax = new Vector2(1f, 0.96f);
            scoreTextRt.offsetMin = Vector2.zero;
            scoreTextRt.offsetMax = Vector2.zero;

            var bestText = CreateTMP("HighScoreText", scoreCard.transform, font, "BEST 0", 26f, new Color(1f, 0.97f, 0.72f, 1f), TextAlignmentOptions.Center, outlineMat, 3f);
            RectTransform bestTextRt = bestText.rectTransform;
            bestTextRt.anchorMin = new Vector2(0f, 0.08f);
            bestTextRt.anchorMax = new Vector2(1f, 0.38f);
            bestTextRt.offsetMin = Vector2.zero;
            bestTextRt.offsetMax = Vector2.zero;

            // Top-Center (Lives Mode): Hearts Row — cleanly centered in the open gap between ScoreCard [0..300] and Mute [830..926]
            GameObject heartsRow = CreateUIObject("HeartsRow", topBar.transform);
            RectTransform heartsRt = heartsRow.GetComponent<RectTransform>();
            heartsRt.anchorMin = new Vector2(0.5f, 1f);
            heartsRt.anchorMax = new Vector2(0.5f, 1f);
            heartsRt.pivot = new Vector2(0.5f, 1f);
            heartsRt.anchoredPosition = new Vector2(47f, -34f);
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

            // Top-Center (Timed30s Mode): Glossy Arcade Countdown Timer (00:30.0)
            GameObject timerContainer = CreatePanel("TimerContainer", topBar.transform, hudPillSprite, new Color(0.18f, 0.22f, 0.36f, 0.96f));
            RectTransform timerRt = timerContainer.GetComponent<RectTransform>();
            timerRt.anchorMin = new Vector2(0.5f, 1f);
            timerRt.anchorMax = new Vector2(0.5f, 1f);
            timerRt.pivot = new Vector2(0.5f, 1f);
            timerRt.anchoredPosition = new Vector2(47f, -14f);
            timerRt.sizeDelta = new Vector2(244f, 106f);

            var timerText = CreateTMP("TimerText", timerContainer.transform, font, "00:30.0", 52f, Color.white, TextAlignmentOptions.Center, outlineMat, 3.5f);
            StretchFull(timerText.rectTransform);
            timerContainer.SetActive(false);

            // Top-Right: Glossy Arcade Mute Toggle Button + Pause Button side-by-side (spans [830..1036])
            var pauseBtn = CreateStyledButton("PauseButton", topBar.transform, btnGlossySprite, font, "||", 42f,
                new Color(1f, 0.62f, 0.12f, 1f), Color.white, new Vector2(96f, 96f), outlineMat);
            RectTransform pauseBtnRt = pauseBtn.GetComponent<RectTransform>();
            pauseBtnRt.anchorMin = new Vector2(1f, 1f);
            pauseBtnRt.anchorMax = new Vector2(1f, 1f);
            pauseBtnRt.pivot = new Vector2(1f, 1f);
            pauseBtnRt.anchoredPosition = new Vector2(0f, -16f);

            UnityEngine.UI.Image muteIconImg;
            var muteBtn = CreateIconButton("MuteButton", topBar.transform, btnGlossySprite, soundOnSprite,
                new Color(0.22f, 0.72f, 0.96f, 1f), new Vector2(96f, 96f), out muteIconImg);
            RectTransform muteBtnRt = muteBtn.GetComponent<RectTransform>();
            muteBtnRt.anchorMin = new Vector2(1f, 1f);
            muteBtnRt.anchorMax = new Vector2(1f, 1f);
            muteBtnRt.pivot = new Vector2(1f, 1f);
            muteBtnRt.anchoredPosition = new Vector2(-110f, -16f);

            // Below Top Row: Dynamic Heat-Colored Stack / Status Pill
            GameObject comboBadge = CreatePanel("ComboBadge", topBar.transform, hudPillSprite, new Color(0.24f, 0.34f, 0.52f, 0.96f));
            var comboBadgeImage = comboBadge.GetComponent<UnityEngine.UI.Image>();
            RectTransform comboRt = comboBadge.GetComponent<RectTransform>();
            comboRt.anchorMin = new Vector2(0.5f, 0f);
            comboRt.anchorMax = new Vector2(0.5f, 0f);
            comboRt.pivot = new Vector2(0.5f, 0f);
            comboRt.anchoredPosition = new Vector2(0f, 0f);
            comboRt.sizeDelta = new Vector2(520f, 72f);
            var comboText = CreateTMP("ComboText", comboBadge.transform, font, "STACK & 2x TAP ANYWHERE!", 32f, Color.white, TextAlignmentOptions.Center, outlineMat, 3.5f);
            StretchFull(comboText.rectTransform);
            comboBadge.SetActive(false);

            // Start inactive so Edit mode mirrors MainMenu cleanly without overlapping CoinCounterPill
            topBar.SetActive(false);

            // Pulsing Active Event Pill right below TopBarPanel ("MAGNET RUSH! • ACTIVE UNTIL SELL")
            GameObject activeEventPill = CreatePanel("ActiveEventPill", hudSafeArea.transform, hudPillSprite, new Color(0.14f, 0.72f, 0.96f, 0.96f));
            var activeEventPillBg = activeEventPill.GetComponent<UnityEngine.UI.Image>();
            RectTransform aepRt = activeEventPill.GetComponent<RectTransform>();
            aepRt.anchorMin = new Vector2(0.5f, 1f);
            aepRt.anchorMax = new Vector2(0.5f, 1f);
            aepRt.pivot = new Vector2(0.5f, 1f);
            aepRt.anchoredPosition = new Vector2(0f, -264f);
            aepRt.sizeDelta = new Vector2(720f, 64f);
            var activeEventPillText = CreateTMP("ActiveEventPillText", activeEventPill.transform, font, "MAGNET RUSH! • ACTIVE UNTIL SELL", 30f, Color.white, TextAlignmentOptions.Center, outlineMat, 3.5f);
            StretchFull(activeEventPillText.rectTransform);
            activeEventPill.SetActive(false);

            // Stylized Arcade Event Banner Slide-In (Mid-Upper Playfield, non-blocking)
            GameObject eventBanner = CreatePanel("EventBanner", hudSafeArea.transform, titleRibbonSprite, new Color(0.18f, 0.78f, 0.98f, 1f));
            var eventBannerBg = eventBanner.GetComponent<UnityEngine.UI.Image>();
            RectTransform ebRt = eventBanner.GetComponent<RectTransform>();
            ebRt.anchorMin = new Vector2(0.5f, 0.65f);
            ebRt.anchorMax = new Vector2(0.5f, 0.65f);
            ebRt.pivot = new Vector2(0.5f, 0.5f);
            ebRt.anchoredPosition = Vector2.zero;
            ebRt.sizeDelta = new Vector2(880f, 224f);

            var ebTitle = CreateTMP("EventBannerTitle", eventBanner.transform, font, "MAGNET RUSH!", 74f,
                new Color(1.00f, 0.96f, 0.42f, 1f), TextAlignmentOptions.Center, outlineMat, 5f);
            ebTitle.rectTransform.anchorMin = new Vector2(0f, 0.42f);
            ebTitle.rectTransform.anchorMax = new Vector2(1f, 0.92f);
            ebTitle.rectTransform.offsetMin = Vector2.zero;
            ebTitle.rectTransform.offsetMax = Vector2.zero;

            var ebSub = CreateTMP("EventBannerSub", eventBanner.transform, subFont, "FRUITS WHIP INTO YOUR BASKET!", 30f,
                Color.white, TextAlignmentOptions.Center, subOutlineMat, 1.5f);
            ebSub.rectTransform.anchorMin = new Vector2(0f, 0.14f);
            ebSub.rectTransform.anchorMax = new Vector2(1f, 0.44f);
            ebSub.rectTransform.offsetMin = Vector2.zero;
            ebSub.rectTransform.offsetMax = Vector2.zero;
            eventBanner.SetActive(false);

            // Full-screen non-blocking HUD FX Layer for flying coins/stars and flying heal hearts
            GameObject hudFxLayerGo = CreateUIObject("HudFxLayer", canvasGo.transform);
            RectTransform hudFxLayerRt = hudFxLayerGo.GetComponent<RectTransform>();
            StretchFull(hudFxLayerRt);

            // 3. Main Menu Overlay (Handcrafted Fruit Ninja-style Arcade Layout — NO cream boxes, NO generic pills!)
            Sprite playWatermelonSprite = LoadSprite("UI/UI_PlayWatermelonBadge.png");
            Sprite harvestOrangeSprite = LoadSprite("UI/UI_HarvestOrangeBadge.png");
            Sprite shopWoodSignSprite = LoadSprite("UI/UI_ShopWoodSign.png");
            Sprite woodBestRibbonSprite = LoadSprite("UI/UI_WoodBestRibbon.png");
            Sprite leafClusterSprite = LoadSprite("UI/UI_LeafCluster.png");

            GameObject mainMenu = CreateUIObject("MainMenuPanel", canvasGo.transform);
            StretchFull(mainMenu.GetComponent<RectTransform>());
            var mainMenuCG = mainMenu.AddComponent<CanvasGroup>();
            var menuDim = mainMenu.AddComponent<UnityEngine.UI.Image>();
            menuDim.color = new Color(0.08f, 0.16f, 0.28f, 0.0f);
            menuDim.raycastTarget = false;

            GameObject menuSafe = CreateUIObject("MenuSafeContent", mainMenu.transform);
            StretchFull(menuSafe.GetComponent<RectTransform>());
            var menuSafeFitter = menuSafe.AddComponent<SafeAreaFitter>();
            SetField(menuSafeFitter, "topPadding", 24f);

            // Subtle rotating radial sunburst behind upper title area (pure warm arcade atmosphere)
            GameObject menuSunburstGo = CreateUIObject("MenuSunburst", menuSafe.transform);
            menuSunburstGo.AddComponent<CanvasGroup>();
            RectTransform menuSunburstRt = menuSunburstGo.GetComponent<RectTransform>();
            menuSunburstRt.anchorMin = new Vector2(0.5f, 0.78f);
            menuSunburstRt.anchorMax = new Vector2(0.5f, 0.78f);
            menuSunburstRt.pivot = new Vector2(0.5f, 0.5f);
            menuSunburstRt.anchoredPosition = Vector2.zero;
            menuSunburstRt.sizeDelta = new Vector2(1080f, 1080f);
            var menuSunburstImg = menuSunburstGo.AddComponent<UnityEngine.UI.Image>();
            menuSunburstImg.sprite = starburstSprite;
            menuSunburstImg.color = new Color(1.00f, 0.94f, 0.58f, 0.24f);
            menuSunburstImg.raycastTarget = false;

            // Floating Handcrafted Arcade Title Logo (NO box behind text!)
            GameObject titleBanner = CreateUIObject("TitleLogo", menuSafe.transform);
            titleBanner.AddComponent<CanvasGroup>();
            RectTransform titleRt = titleBanner.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0.5f, 0.77f);
            titleRt.anchorMax = new Vector2(0.5f, 0.77f);
            titleRt.pivot = new Vector2(0.5f, 0.5f);
            titleRt.anchoredPosition = Vector2.zero;
            titleRt.sizeDelta = new Vector2(940f, 340f);

            // Decorative orchard leaves tucked behind logo
            GameObject leafLeft = CreateUIObject("LeafLeft", titleBanner.transform);
            RectTransform llRt = leafLeft.GetComponent<RectTransform>();
            llRt.anchoredPosition = new Vector2(-325f, 70f);
            llRt.sizeDelta = new Vector2(148f, 148f);
            llRt.localRotation = Quaternion.Euler(0f, 0f, 18f);
            var llImg = leafLeft.AddComponent<UnityEngine.UI.Image>();
            llImg.sprite = leafClusterSprite;
            llImg.preserveAspect = true;
            llImg.raycastTarget = false;

            GameObject leafRight = CreateUIObject("LeafRight", titleBanner.transform);
            RectTransform lrRt = leafRight.GetComponent<RectTransform>();
            lrRt.anchoredPosition = new Vector2(335f, -38f);
            lrRt.sizeDelta = new Vector2(142f, 142f);
            lrRt.localScale = new Vector3(-1f, 1f, 1f);
            lrRt.localRotation = Quaternion.Euler(0f, 0f, -14f);
            var lrImg = leafRight.AddComponent<UnityEngine.UI.Image>();
            lrImg.sprite = leafClusterSprite;
            lrImg.preserveAspect = true;
            lrImg.raycastTarget = false;

            // Staggered dynamic words: "CATCH" / "THE" / "FRUIT!"
            var catchTmp = CreateTMP("TitleCatch", titleBanner.transform, font, "CATCH", 118f, Color.white, TextAlignmentOptions.Center, outlineMat, 5f);
            catchTmp.enableVertexGradient = true;
            catchTmp.colorGradient = new VertexGradient(
                new Color(1.00f, 0.98f, 0.56f, 1f),
                new Color(1.00f, 0.96f, 0.44f, 1f),
                new Color(1.00f, 0.58f, 0.12f, 1f),
                new Color(1.00f, 0.48f, 0.08f, 1f)
            );
            catchTmp.rectTransform.anchoredPosition = new Vector2(-108f, 92f);
            catchTmp.rectTransform.sizeDelta = new Vector2(460f, 140f);
            catchTmp.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -5.5f);

            var theTmp = CreateTMP("TitleThe", titleBanner.transform, font, "THE", 82f, Color.white, TextAlignmentOptions.Center, outlineMat, 4f);
            theTmp.enableVertexGradient = true;
            theTmp.colorGradient = new VertexGradient(
                Color.white,
                Color.white,
                new Color(1.00f, 0.88f, 0.34f, 1f),
                new Color(1.00f, 0.80f, 0.24f, 1f)
            );
            theTmp.rectTransform.anchoredPosition = new Vector2(218f, 82f);
            theTmp.rectTransform.sizeDelta = new Vector2(220f, 110f);
            theTmp.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 7.5f);

            var fruitTmp = CreateTMP("TitleFruit", titleBanner.transform, font, "FRUIT!", 172f, Color.white, TextAlignmentOptions.Center, outlineMat, 6f);
            fruitTmp.enableVertexGradient = true;
            fruitTmp.colorGradient = new VertexGradient(
                new Color(1.00f, 0.86f, 0.22f, 1f),
                new Color(1.00f, 0.72f, 0.16f, 1f),
                new Color(1.00f, 0.20f, 0.16f, 1f),
                new Color(0.92f, 0.10f, 0.22f, 1f)
            );
            fruitTmp.rectTransform.anchoredPosition = new Vector2(8f, -54f);
            fruitTmp.rectTransform.sizeDelta = new Vector2(780f, 198f);
            fruitTmp.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -2.5f);

            // Hero Cluster: Circular Juicy Watermelon PLAY Badge (left) + Tilted 2.5D Basket Showcase Anchor (right)
            GameObject heroCluster = CreateUIObject("HeroCluster", menuSafe.transform);
            RectTransform hcRt = heroCluster.GetComponent<RectTransform>();
            hcRt.anchorMin = new Vector2(0.5f, 0.515f);
            hcRt.anchorMax = new Vector2(0.5f, 0.515f);
            hcRt.pivot = new Vector2(0.5f, 0.5f);
            hcRt.sizeDelta = new Vector2(960f, 360f);
            hcRt.anchoredPosition = Vector2.zero;

            TMPro.TextMeshProUGUI doubleTapBestText;
            var doubleTapBtn = CreateWatermelonPlayButton("PlayButton", heroCluster.transform, playWatermelonSprite, woodBestRibbonSprite, font, outlineMat,
                out doubleTapBestText);
            doubleTapBtn.gameObject.AddComponent<CanvasGroup>();
            RectTransform playRt = doubleTapBtn.GetComponent<RectTransform>();
            playRt.anchorMin = new Vector2(0.5f, 0.5f);
            playRt.anchorMax = new Vector2(0.5f, 0.5f);
            playRt.pivot = new Vector2(0.5f, 0.5f);
            playRt.anchoredPosition = new Vector2(-216f, 8f);

            // Empty World Anchor right beside PLAY badge where the tilted 2D Basket plays its cylindrical weave spin!
            GameObject basketAnchorGo = CreateUIObject("BasketMenuAnchor", heroCluster.transform);
            RectTransform basketAnchorRt = basketAnchorGo.GetComponent<RectTransform>();
            basketAnchorRt.anchorMin = new Vector2(0.5f, 0.5f);
            basketAnchorRt.anchorMax = new Vector2(0.5f, 0.5f);
            basketAnchorRt.pivot = new Vector2(0.5f, 0.5f);
            basketAnchorRt.anchoredPosition = new Vector2(236f, 12f);
            basketAnchorRt.sizeDelta = new Vector2(260f, 260f);

            // Asymmetric Secondary Actions Row: Juicy Orange Slice ("30S HARVEST") + Rustic Wood Sign ("UPGRADE SHOP")
            GameObject secondaryRow = CreateUIObject("SecondaryButtonsRow", menuSafe.transform);
            RectTransform srRt = secondaryRow.GetComponent<RectTransform>();
            srRt.anchorMin = new Vector2(0.5f, 0.215f);
            srRt.anchorMax = new Vector2(0.5f, 0.215f);
            srRt.pivot = new Vector2(0.5f, 0.5f);
            srRt.sizeDelta = new Vector2(960f, 260f);
            srRt.anchoredPosition = Vector2.zero;

            TMPro.TextMeshProUGUI timedBestText;
            var timedBtn = CreateOrangeHarvestButton("ModeBtn_Timed30s", secondaryRow.transform, harvestOrangeSprite, woodBestRibbonSprite, font, outlineMat,
                out timedBestText);
            timedBtn.gameObject.AddComponent<CanvasGroup>();
            RectTransform timedRt = timedBtn.GetComponent<RectTransform>();
            timedRt.anchorMin = new Vector2(0.5f, 0.5f);
            timedRt.anchorMax = new Vector2(0.5f, 0.5f);
            timedRt.pivot = new Vector2(0.5f, 0.5f);
            timedRt.anchoredPosition = new Vector2(-248f, -4f);
            timedRt.localRotation = Quaternion.Euler(0f, 0f, -6f);

            var mainMenuShopBtn = CreateWoodSignShopButton("MainMenuShopButton", secondaryRow.transform, shopWoodSignSprite, font, subFont, outlineMat, subOutlineMat);
            mainMenuShopBtn.gameObject.AddComponent<CanvasGroup>();
            RectTransform mmsRt = mainMenuShopBtn.GetComponent<RectTransform>();
            mmsRt.anchorMin = new Vector2(0.5f, 0.5f);
            mmsRt.anchorMax = new Vector2(0.5f, 0.5f);
            mmsRt.pivot = new Vector2(0.5f, 0.5f);
            mmsRt.anchoredPosition = new Vector2(204f, -14f);
            mmsRt.localRotation = Quaternion.Euler(0f, 0f, 4f);

            // Clean, ultra-short control hint at the bottom
            var menuHint = CreateTMP("MenuHintText", menuSafe.transform, subFont, "DRAG BASKET  •  2x TAP TO SELL", 24f,
                new Color(1f, 0.98f, 0.86f, 0.92f), TextAlignmentOptions.Center, subOutlineMat, 2f);
            menuHint.gameObject.AddComponent<CanvasGroup>();
            RectTransform mhRt = menuHint.rectTransform;
            mhRt.anchorMin = new Vector2(0.5f, 0.08f);
            mhRt.anchorMax = new Vector2(0.5f, 0.08f);
            mhRt.pivot = new Vector2(0.5f, 0.5f);
            mhRt.anchoredPosition = Vector2.zero;
            mhRt.sizeDelta = new Vector2(760f, 44f);

            // 4. Pause Overlay (Chunky Arcade Panel Card)
            GameObject pausePanel = CreateUIObject("PausePanel", canvasGo.transform);
            StretchFull(pausePanel.GetComponent<RectTransform>());
            var pauseBackdrop = pausePanel.AddComponent<UnityEngine.UI.Image>();
            pauseBackdrop.color = new Color(0.08f, 0.10f, 0.18f, 0.66f);

            GameObject pauseCard = CreatePanel("PauseCard", pausePanel.transform, cardPanelSprite, new Color(1.00f, 0.96f, 0.86f, 1f));
            RectTransform pauseCardRt = pauseCard.GetComponent<RectTransform>();
            pauseCardRt.anchorMin = new Vector2(0.5f, 0.5f);
            pauseCardRt.anchorMax = new Vector2(0.5f, 0.5f);
            pauseCardRt.sizeDelta = new Vector2(740f, 730f);

            var pauseTitle = CreateTMP("PauseTitle", pauseCard.transform, font, "PAUSED", 80f,
                new Color(1.00f, 0.58f, 0.12f, 1f), TextAlignmentOptions.Center, outlineMat, 5f);
            RectTransform ptRt = pauseTitle.rectTransform;
            ptRt.anchorMin = new Vector2(0.5f, 1f);
            ptRt.anchorMax = new Vector2(0.5f, 1f);
            ptRt.pivot = new Vector2(0.5f, 1f);
            ptRt.anchoredPosition = new Vector2(0f, -44f);
            ptRt.sizeDelta = new Vector2(600f, 96f);

            var pauseModeTitle = CreateTMP("PauseModeTitle", pauseCard.transform, font, "DOUBLE-TAP SELL", 38f,
                new Color(1.00f, 0.92f, 0.50f, 1f), TextAlignmentOptions.Center, outlineMat, 4f);
            RectTransform pmtRt = pauseModeTitle.rectTransform;
            pmtRt.anchorMin = new Vector2(0.5f, 1f);
            pmtRt.anchorMax = new Vector2(0.5f, 1f);
            pmtRt.pivot = new Vector2(0.5f, 1f);
            pmtRt.anchoredPosition = new Vector2(0f, -138f);
            pmtRt.sizeDelta = new Vector2(560f, 56f);

            var resumeBtn = CreateStyledButton("ResumeButton", pauseCard.transform, btnGlossySprite, font, "RESUME", 50f,
                new Color(0.20f, 0.80f, 0.34f, 1f), Color.white, new Vector2(500f, 130f), outlineMat);
            resumeBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 60f);

            var pauseRestartBtn = CreateStyledButton("RestartButton", pauseCard.transform, btnGlossySprite, font, "RESTART", 48f,
                new Color(1.00f, 0.58f, 0.14f, 1f), Color.white, new Vector2(500f, 122f), outlineMat);
            pauseRestartBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -88f);

            var pauseMenuBtn = CreateStyledButton("MainMenuButton", pauseCard.transform, btnGlossySprite, font, "MAIN MENU", 46f,
                new Color(0.42f, 0.52f, 0.68f, 1f), Color.white, new Vector2(500f, 118f), outlineMat);
            pauseMenuBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -228f);
            pausePanel.SetActive(false);

            // 5. Game Over Panel (Chunky Arcade Card + Dopamine Score + Animated Coin Tally + Shop)
            GameObject gameOverPanel = CreateUIObject("GameOverPanel", canvasGo.transform);
            StretchFull(gameOverPanel.GetComponent<RectTransform>());
            var goBackdrop = gameOverPanel.AddComponent<UnityEngine.UI.Image>();
            goBackdrop.color = new Color(0.10f, 0.08f, 0.16f, 0.72f);

            GameObject goCard = CreatePanel("GameOverCard", gameOverPanel.transform, cardPanelSprite, new Color(1.00f, 0.96f, 0.86f, 1f));
            RectTransform goCardRt = goCard.GetComponent<RectTransform>();
            goCardRt.anchorMin = new Vector2(0.5f, 0.5f);
            goCardRt.anchorMax = new Vector2(0.5f, 0.5f);
            goCardRt.sizeDelta = new Vector2(820f, 1080f);

            GameObject goModePill = CreatePanel("GameOverModePill", goCard.transform, hudPillSprite, new Color(0.22f, 0.18f, 0.30f, 1f));
            RectTransform gmpRt = goModePill.GetComponent<RectTransform>();
            gmpRt.anchorMin = new Vector2(0.5f, 1f);
            gmpRt.anchorMax = new Vector2(0.5f, 1f);
            gmpRt.pivot = new Vector2(0.5f, 1f);
            gmpRt.anchoredPosition = new Vector2(0f, -40f);
            gmpRt.sizeDelta = new Vector2(490f, 68f);
            var goModeBadgeText = CreateTMP("GameOverModeText", goModePill.transform, font, "DOUBLE-TAP SELL", 36f,
                new Color(1f, 0.92f, 0.40f, 1f), TextAlignmentOptions.Center, outlineMat, 3.5f);
            StretchFull(goModeBadgeText.rectTransform);

            var goTitle = CreateTMP("GameOverTitle", goCard.transform, font, "ROUND OVER", 76f,
                new Color(0.96f, 0.24f, 0.22f, 1f), TextAlignmentOptions.Center, outlineMat, 5f);
            RectTransform goTitleRt = goTitle.rectTransform;
            goTitleRt.anchorMin = new Vector2(0.5f, 1f);
            goTitleRt.anchorMax = new Vector2(0.5f, 1f);
            goTitleRt.pivot = new Vector2(0.5f, 1f);
            goTitleRt.anchoredPosition = new Vector2(0f, -116f);
            goTitleRt.sizeDelta = new Vector2(680f, 96f);

            var scoreLabel = CreateTMP("FinalScoreLabel", goCard.transform, font, "FINAL SCORE", 36f,
                new Color(1.00f, 0.96f, 0.80f, 1f), TextAlignmentOptions.Center, outlineMat, 4f);
            scoreLabel.rectTransform.anchoredPosition = new Vector2(0f, 286f);
            scoreLabel.rectTransform.sizeDelta = new Vector2(560f, 52f);

            var finalScoreText = CreateTMP("FinalScoreText", goCard.transform, font, "0", 124f,
                new Color(1.00f, 0.88f, 0.16f, 1f), TextAlignmentOptions.Center, outlineMat, 5f);
            finalScoreText.rectTransform.anchoredPosition = new Vector2(0f, 188f);
            finalScoreText.rectTransform.sizeDelta = new Vector2(620f, 148f);

            var goBestText = CreateTMP("GameOverBestScoreText", goCard.transform, font, "BEST: 0", 44f,
                new Color(1.00f, 0.72f, 0.18f, 1f), TextAlignmentOptions.Center, outlineMat, 4f);
            goBestText.rectTransform.anchoredPosition = new Vector2(0f, 82f);
            goBestText.rectTransform.sizeDelta = new Vector2(600f, 60f);

            // NEW BEST! Glossy Gold Badge
            GameObject newBestBadge = CreatePanel("NewBestBadge", goCard.transform, hudPillSprite, new Color(1.00f, 0.78f, 0.08f, 1f));
            RectTransform nbRt = newBestBadge.GetComponent<RectTransform>();
            nbRt.anchoredPosition = new Vector2(0f, 6f);
            nbRt.sizeDelta = new Vector2(360f, 68f);
            var nbText = CreateTMP("NewBestText", newBestBadge.transform, font, "NEW BEST!", 40f,
                Color.white, TextAlignmentOptions.Center, outlineMat, 4f);
            StretchFull(nbText.rectTransform);
            newBestBadge.SetActive(false);

            // Animated "+XX COINS" Earned Row
            GameObject goCoinsRow = CreatePanel("GameOverCoinsRow", goCard.transform, hudPillSprite, new Color(0.20f, 0.14f, 0.30f, 0.92f));
            RectTransform gcrRt = goCoinsRow.GetComponent<RectTransform>();
            gcrRt.anchoredPosition = new Vector2(0f, -86f);
            gcrRt.sizeDelta = new Vector2(460f, 86f);

            GameObject goCoinIconGo = CreateUIObject("CoinIcon", goCoinsRow.transform);
            RectTransform gciRt = goCoinIconGo.GetComponent<RectTransform>();
            gciRt.anchorMin = new Vector2(0f, 0.5f);
            gciRt.anchorMax = new Vector2(0f, 0.5f);
            gciRt.pivot = new Vector2(0f, 0.5f);
            gciRt.anchoredPosition = new Vector2(22f, 0f);
            gciRt.sizeDelta = new Vector2(62f, 62f);
            var gciImg = goCoinIconGo.AddComponent<UnityEngine.UI.Image>();
            gciImg.sprite = coinIconSprite;
            gciImg.preserveAspect = true;
            gciImg.raycastTarget = false;

            var goCoinsEarnedText = CreateTMP("GameOverCoinsEarnedText", goCoinsRow.transform, font, "+0 COINS", 44f,
                new Color(1.00f, 0.90f, 0.24f, 1f), TextAlignmentOptions.Center, outlineMat, 4f);
            goCoinsEarnedText.rectTransform.anchorMin = new Vector2(0.18f, 0f);
            goCoinsEarnedText.rectTransform.anchorMax = new Vector2(0.96f, 1f);
            goCoinsEarnedText.rectTransform.offsetMin = Vector2.zero;
            goCoinsEarnedText.rectTransform.offsetMax = Vector2.zero;

            var playAgainBtn = CreateStyledButton("PlayAgainButton", goCard.transform, btnGlossySprite, font, "PLAY AGAIN", 54f,
                new Color(0.20f, 0.80f, 0.34f, 1f), Color.white, new Vector2(640f, 138f), outlineMat);
            playAgainBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -228f);

            var goShopBtn = CreateStyledButton("GameOverShopButton", goCard.transform, btnGlossySprite, font, "SHOP", 44f,
                new Color(0.54f, 0.24f, 0.94f, 1f), new Color(1.00f, 0.96f, 0.62f, 1f), new Vector2(305f, 114f), outlineMat);
            goShopBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(-168f, -376f);

            var goMenuBtn = CreateStyledButton("GameOverMenuButton", goCard.transform, btnGlossySprite, font, "MENU", 44f,
                new Color(0.42f, 0.52f, 0.68f, 1f), Color.white, new Vector2(305f, 114f), outlineMat);
            goMenuBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(168f, -376f);

            gameOverPanel.SetActive(false);

            // 6. Second Chance? Rewarded Ad Revive Prompt Modal
            GameObject revivePromptPanel = CreateUIObject("RevivePromptPanel", canvasGo.transform);
            StretchFull(revivePromptPanel.GetComponent<RectTransform>());
            var revBackdrop = revivePromptPanel.AddComponent<UnityEngine.UI.Image>();
            revBackdrop.color = new Color(0.08f, 0.06f, 0.16f, 0.78f);

            GameObject revCard = CreatePanel("ReviveCard", revivePromptPanel.transform, cardPanelSprite, new Color(1.00f, 0.96f, 0.86f, 1f));
            RectTransform revCardRt = revCard.GetComponent<RectTransform>();
            revCardRt.anchorMin = new Vector2(0.5f, 0.5f);
            revCardRt.anchorMax = new Vector2(0.5f, 0.5f);
            revCardRt.sizeDelta = new Vector2(820f, 920f);

            var revTitle = CreateTMP("ReviveTitle", revCard.transform, font, "SECOND CHANCE?", 74f,
                new Color(1.00f, 0.56f, 0.12f, 1f), TextAlignmentOptions.Center, outlineMat, 5f);
            revTitle.rectTransform.anchoredPosition = new Vector2(0f, 342f);
            revTitle.rectTransform.sizeDelta = new Vector2(720f, 96f);

            var revSub = CreateTMP("ReviveSub", revCard.transform, subFont, "+2 LIVES  •  CLEAR ALL BOMBS!", 30f,
                new Color(0.18f, 0.64f, 0.34f, 1f), TextAlignmentOptions.Center, subOutlineMat, 1.5f);
            revSub.rectTransform.anchoredPosition = new Vector2(0f, 266f);
            revSub.rectTransform.sizeDelta = new Vector2(700f, 54f);

            // 5-Second Radial Countdown Ring
            GameObject ringBgGo = CreateUIObject("ReviveRingBg", revCard.transform);
            RectTransform ringBgRt = ringBgGo.GetComponent<RectTransform>();
            ringBgRt.anchoredPosition = new Vector2(0f, 64f);
            ringBgRt.sizeDelta = new Vector2(280f, 280f);
            var ringBgImg = ringBgGo.AddComponent<UnityEngine.UI.Image>();
            ringBgImg.sprite = radialRingSprite;
            ringBgImg.color = new Color(0.22f, 0.18f, 0.28f, 0.35f);
            ringBgImg.raycastTarget = false;

            GameObject ringFillGo = CreateUIObject("ReviveRingFill", ringBgGo.transform);
            StretchFull(ringFillGo.GetComponent<RectTransform>());
            var reviveRadialRingImg = ringFillGo.AddComponent<UnityEngine.UI.Image>();
            reviveRadialRingImg.sprite = radialRingSprite;
            reviveRadialRingImg.color = new Color(0.20f, 0.88f, 0.42f, 1f);
            reviveRadialRingImg.type = UnityEngine.UI.Image.Type.Filled;
            reviveRadialRingImg.fillMethod = UnityEngine.UI.Image.FillMethod.Radial360;
            reviveRadialRingImg.fillOrigin = 2; // Top
            reviveRadialRingImg.fillClockwise = false;
            reviveRadialRingImg.fillAmount = 1f;
            reviveRadialRingImg.raycastTarget = false;

            var reviveTimerText = CreateTMP("ReviveTimerText", ringBgGo.transform, font, "5", 118f,
                Color.white, TextAlignmentOptions.Center, outlineMat, 5f);
            StretchFull(reviveTimerText.rectTransform);

            // Big Green "WATCH AD TO REVIVE" Button with AdPlayIcon
            var reviveWatchAdBtn = CreateStyledButton("WatchAdReviveButton", revCard.transform, btnGlossySprite, font,
                "    WATCH AD TO REVIVE", 44f, new Color(0.18f, 0.82f, 0.34f, 1f), Color.white,
                new Vector2(680f, 152f), outlineMat);
            reviveWatchAdBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -182f);

            GameObject revAdIcon = CreateUIObject("AdIcon", reviveWatchAdBtn.transform);
            RectTransform raiRt = revAdIcon.GetComponent<RectTransform>();
            raiRt.anchorMin = new Vector2(0f, 0.5f);
            raiRt.anchorMax = new Vector2(0f, 0.5f);
            raiRt.pivot = new Vector2(0f, 0.5f);
            raiRt.anchoredPosition = new Vector2(36f, 2f);
            raiRt.sizeDelta = new Vector2(84f, 84f);
            var raiImg = revAdIcon.AddComponent<UnityEngine.UI.Image>();
            raiImg.sprite = adPlayIconSprite;
            raiImg.preserveAspect = true;
            raiImg.raycastTarget = false;

            // Subtle "No Thanks" Skip Button
            var reviveSkipBtn = CreateStyledButton("ReviveSkipButton", revCard.transform, hudPillSprite, subFont,
                "No Thanks", 32f, new Color(0.36f, 0.36f, 0.44f, 0.88f), new Color(0.92f, 0.92f, 0.96f, 1f),
                new Vector2(320f, 80f), subOutlineMat);
            reviveSkipBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -342f);

            revivePromptPanel.SetActive(false);

            // 7. 3-2-1-GO! Micro-Countdown Overlay
            GameObject reviveCountdownPanel = CreateUIObject("ReviveCountdownPanel", canvasGo.transform);
            StretchFull(reviveCountdownPanel.GetComponent<RectTransform>());
            var rcDim = reviveCountdownPanel.AddComponent<UnityEngine.UI.Image>();
            rcDim.color = new Color(0.06f, 0.10f, 0.18f, 0.32f);
            rcDim.raycastTarget = false;

            var reviveCountdownText = CreateTMP("ReviveCountdownText", reviveCountdownPanel.transform, font, "3", 196f,
                new Color(1.00f, 0.92f, 0.20f, 1f), TextAlignmentOptions.Center, outlineMat, 6f);
            reviveCountdownText.rectTransform.sizeDelta = new Vector2(600f, 260f);
            reviveCountdownPanel.SetActive(false);

            // 8. Persistent Coin Counter Pill (Top-Right inside Safe Area for Main Menu & Game Over)
            GameObject coinHudSafe = CreateUIObject("CoinHudSafeArea", canvasGo.transform);
            StretchFull(coinHudSafe.GetComponent<RectTransform>());
            var coinSafeFitter = coinHudSafe.AddComponent<SafeAreaFitter>();
            SetField(coinSafeFitter, "topPadding", 12f);

            GameObject coinPill = CreatePanel("CoinCounterPill", coinHudSafe.transform, hudPillSprite, new Color(0.18f, 0.14f, 0.28f, 0.94f));
            RectTransform coinPillRt = coinPill.GetComponent<RectTransform>();
            coinPillRt.anchorMin = new Vector2(1f, 1f);
            coinPillRt.anchorMax = new Vector2(1f, 1f);
            coinPillRt.pivot = new Vector2(1f, 1f);
            coinPillRt.anchoredPosition = new Vector2(-24f, -14f);
            coinPillRt.sizeDelta = new Vector2(316f, 88f);

            GameObject hudCoinImgGo = CreateUIObject("CoinIcon", coinPill.transform);
            RectTransform hciRt = hudCoinImgGo.GetComponent<RectTransform>();
            hciRt.anchorMin = new Vector2(0f, 0.5f);
            hciRt.anchorMax = new Vector2(0f, 0.5f);
            hciRt.pivot = new Vector2(0f, 0.5f);
            hciRt.anchoredPosition = new Vector2(16f, 0f);
            hciRt.sizeDelta = new Vector2(66f, 66f);
            var hciImg = hudCoinImgGo.AddComponent<UnityEngine.UI.Image>();
            hciImg.sprite = coinIconSprite;
            hciImg.preserveAspect = true;
            hciImg.raycastTarget = false;

            var hudCoinCountText = CreateTMP("CoinCountText", coinPill.transform, font, "0", 44f,
                new Color(1.00f, 0.92f, 0.26f, 1f), TextAlignmentOptions.Center, outlineMat, 3.5f);
            hudCoinCountText.rectTransform.anchorMin = new Vector2(0.24f, 0f);
            hudCoinCountText.rectTransform.anchorMax = new Vector2(0.76f, 1f);
            hudCoinCountText.rectTransform.offsetMin = Vector2.zero;
            hudCoinCountText.rectTransform.offsetMax = Vector2.zero;

            var openTopUpBtn = CreateStyledButton("AddCoinsButton", coinPill.transform, btnGlossySprite, font, "+", 50f,
                new Color(0.18f, 0.84f, 0.34f, 1f), Color.white, new Vector2(78f, 78f), outlineMat);
            RectTransform plusRt = openTopUpBtn.GetComponent<RectTransform>();
            plusRt.anchorMin = new Vector2(1f, 0.5f);
            plusRt.anchorMax = new Vector2(1f, 0.5f);
            plusRt.pivot = new Vector2(1f, 0.5f);
            plusRt.anchoredPosition = new Vector2(-10f, 0f);

            // 9. Upgrade Shop Modal & Coin Packs / IAP Mock Popup
            BuildShopAndCoinPackModals(
                canvasGo.transform,
                shopUI,
                coinHudSafe,
                coinPillRt,
                hudCoinCountText,
                openTopUpBtn,
                btnGlossySprite,
                cardPanelSprite,
                hudPillSprite,
                roundedRectSprite,
                coinIconSprite,
                adPlayIconSprite,
                font,
                subFont,
                outlineMat,
                subOutlineMat);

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

            // Wire all UIManager serialized references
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
            so.FindProperty("menuSunburstRect").objectReferenceValue = menuSunburstRt;
            so.FindProperty("titleLogoRect").objectReferenceValue = titleRt;
            so.FindProperty("basketMenuAnchorRect").objectReferenceValue = basketAnchorRt;
            so.FindProperty("doubleTapSellModeButton").objectReferenceValue = doubleTapBtn;
            so.FindProperty("doubleTapSellBestText").objectReferenceValue = doubleTapBestText;
            so.FindProperty("timed30sModeButton").objectReferenceValue = timedBtn;
            so.FindProperty("timed30sBestText").objectReferenceValue = timedBestText;
            so.FindProperty("menuHintRect").objectReferenceValue = mhRt;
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
            Sprite btnGlossySprite,
            Sprite cardPanelSprite,
            Sprite hudPillSprite,
            Sprite roundedRectSprite,
            Sprite coinIconSprite,
            Sprite adPlayIconSprite,
            TMP_FontAsset font,
            TMP_FontAsset subFont,
            Material outlineMat,
            Material subOutlineMat)
        {
            // --- A. UPGRADE SHOP MODAL ---
            GameObject shopModal = CreateUIObject("UpgradeShopPanel", canvasParent);
            StretchFull(shopModal.GetComponent<RectTransform>());
            var shopDim = shopModal.AddComponent<UnityEngine.UI.Image>();
            shopDim.color = new Color(0.08f, 0.08f, 0.18f, 0.78f);

            GameObject shopCard = CreatePanel("ShopModalCard", shopModal.transform, cardPanelSprite, new Color(1.00f, 0.96f, 0.88f, 1f));
            RectTransform scRt = shopCard.GetComponent<RectTransform>();
            scRt.anchorMin = new Vector2(0.5f, 0.5f);
            scRt.anchorMax = new Vector2(0.5f, 0.5f);
            scRt.sizeDelta = new Vector2(940f, 1320f);

            var shopHeader = CreateTMP("ShopTitle", shopCard.transform, font, "UPGRADE SHOP", 66f,
                new Color(0.54f, 0.22f, 0.94f, 1f), TextAlignmentOptions.Center, outlineMat, 4.5f);
            shopHeader.rectTransform.anchoredPosition = new Vector2(14f, 568f);
            shopHeader.rectTransform.sizeDelta = new Vector2(540f, 94f);

            // Debug Add-Coins Button (Top-Left, opposite the red X close button; controlled by ShopUI.showDebugButtons)
            var debugAddCoinsBtn = CreateStyledButton("DebugAddCoinsButton", shopCard.transform, btnGlossySprite, font, "+1K [DBG]", 28f,
                new Color(0.18f, 0.62f, 0.78f, 1f), new Color(1.00f, 0.96f, 0.62f, 1f), new Vector2(174f, 78f), outlineMat);
            debugAddCoinsBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(-354f, 574f);

            var closeShopBtn = CreateStyledButton("CloseShopButton", shopCard.transform, btnGlossySprite, font, "X", 46f,
                new Color(0.94f, 0.24f, 0.26f, 1f), Color.white, new Vector2(96f, 96f), outlineMat);
            closeShopBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(390f, 574f);

            // Shop Modal Coin Balance Pill with "+" button
            GameObject shopCoinPill = CreatePanel("ShopCoinPill", shopCard.transform, hudPillSprite, new Color(0.18f, 0.14f, 0.30f, 0.95f));
            RectTransform scpRt = shopCoinPill.GetComponent<RectTransform>();
            scpRt.anchoredPosition = new Vector2(0f, 466f);
            scpRt.sizeDelta = new Vector2(400f, 84f);

            GameObject scIcon = CreateUIObject("CoinIcon", shopCoinPill.transform);
            RectTransform sciRt = scIcon.GetComponent<RectTransform>();
            sciRt.anchorMin = new Vector2(0f, 0.5f);
            sciRt.anchorMax = new Vector2(0f, 0.5f);
            sciRt.pivot = new Vector2(0f, 0.5f);
            sciRt.anchoredPosition = new Vector2(18f, 0f);
            sciRt.sizeDelta = new Vector2(58f, 58f);
            var sciImg = scIcon.AddComponent<UnityEngine.UI.Image>();
            sciImg.sprite = coinIconSprite;
            sciImg.preserveAspect = true;
            sciImg.raycastTarget = false;

            var shopModalCoinText = CreateTMP("ShopModalCoinText", shopCoinPill.transform, font, "0", 42f,
                new Color(1.00f, 0.90f, 0.24f, 1f), TextAlignmentOptions.Center, outlineMat, 3.5f);
            shopModalCoinText.rectTransform.anchorMin = new Vector2(0.22f, 0f);
            shopModalCoinText.rectTransform.anchorMax = new Vector2(0.78f, 1f);
            shopModalCoinText.rectTransform.offsetMin = Vector2.zero;
            shopModalCoinText.rectTransform.offsetMax = Vector2.zero;

            var shopTopUpBtn = CreateStyledButton("ShopAddCoinsBtn", shopCoinPill.transform, btnGlossySprite, font, "+", 44f,
                new Color(0.18f, 0.84f, 0.34f, 1f), Color.white, new Vector2(72f, 72f), outlineMat);
            RectTransform stpRt = shopTopUpBtn.GetComponent<RectTransform>();
            stpRt.anchorMin = new Vector2(1f, 0.5f);
            stpRt.anchorMax = new Vector2(1f, 0.5f);
            stpRt.pivot = new Vector2(1f, 0.5f);
            stpRt.anchoredPosition = new Vector2(-8f, 0f);

            Sprite lockIconSprite = LoadSprite("UI/LockIcon.png");

            // 3 Per-Event Upgrade Cards — strictly ordered: 1. Mini Swarm (Lv 1), 2. Mega Frenzy (Locked), 3. Magnet Vortex (Locked)
            var cardSpecs = new (
                UpgradeType type,
                string title,
                string desc,
                Color cardPastel,
                Color accentColor,
                Color titleColor,
                bool startsLocked,
                string initialCost,
                float yPos)[]
            {
                (
                    UpgradeType.MiniSwarm,
                    "MINI SWARM",
                    "Shrinks fruits so you can pack way more!",
                    new Color(0.83f, 0.98f, 0.88f, 1f),   // Mint / Emerald pastel
                    new Color(0.14f, 0.78f, 0.44f, 1f),
                    new Color(0.10f, 0.62f, 0.34f, 1f),
                    false,
                    "80",
                    206f
                ),
                (
                    UpgradeType.MegaFrenzy,
                    "MEGA FRENZY",
                    "Wider basket & crazy fruit rain!",
                    new Color(1.00f, 0.91f, 0.78f, 1f),   // Warm Orange / Gold pastel
                    new Color(1.00f, 0.50f, 0.12f, 1f),
                    new Color(0.88f, 0.38f, 0.06f, 1f),
                    true,
                    "150",
                    -104f
                ),
                (
                    UpgradeType.MagnetVortex,
                    "MAGNET VORTEX",
                    "Pulls nearby fruits right into your basket!",
                    new Color(0.85f, 0.91f, 1.00f, 1f),   // Electric Cyan / Violet pastel
                    new Color(0.42f, 0.34f, 0.98f, 1f),
                    new Color(0.28f, 0.24f, 0.84f, 1f),
                    true,
                    "300",
                    -414f
                )
            };

            const int pillCount = 5;
            Color lockedCardBase = new Color(0.76f, 0.78f, 0.82f, 1f);
            Color lockedBadgeBg = new Color(0.28f, 0.30f, 0.36f, 0.96f);
            Color lockedTitleTint = new Color(0.42f, 0.44f, 0.50f, 1f);

            var cardBindings = new ShopUI.UpgradeCardBinding[cardSpecs.Length];
            for (int i = 0; i < cardSpecs.Length; i++)
            {
                var spec = cardSpecs[i];
                Color initialCardColor = spec.startsLocked
                    ? Color.Lerp(spec.cardPastel, lockedCardBase, 0.78f)
                    : spec.cardPastel;

                GameObject cardGo = CreatePanel($"UpgradeCard_{spec.type}", shopCard.transform, cardPanelSprite, initialCardColor);
                RectTransform cardRt = cardGo.GetComponent<RectTransform>();
                cardRt.anchoredPosition = new Vector2(0f, spec.yPos);
                cardRt.sizeDelta = new Vector2(846f, 282f);
                var cardBgImg = cardGo.GetComponent<UnityEngine.UI.Image>();

                // Bold Event Title (Top-Left)
                Color initialTitleColor = spec.startsLocked
                    ? Color.Lerp(spec.titleColor, lockedTitleTint, 0.62f)
                    : spec.titleColor;
                var titleTmp = CreateTMP("Title", cardGo.transform, font, spec.title, 46f,
                    initialTitleColor, TextAlignmentOptions.MidlineLeft, outlineMat, 3.5f);
                titleTmp.rectTransform.anchorMin = new Vector2(0f, 0.66f);
                titleTmp.rectTransform.anchorMax = new Vector2(0.50f, 0.93f);
                titleTmp.rectTransform.offsetMin = new Vector2(34f, 0f);
                titleTmp.rectTransform.offsetMax = Vector2.zero;

                // Level / LOCKED Badge Pill
                GameObject lvPill = CreatePanel("LevelPill", cardGo.transform, hudPillSprite, spec.startsLocked ? lockedBadgeBg : spec.accentColor);
                RectTransform lpRt = lvPill.GetComponent<RectTransform>();
                lpRt.anchorMin = new Vector2(0.58f, 0.79f);
                lpRt.anchorMax = new Vector2(0.58f, 0.79f);
                lpRt.pivot = new Vector2(0.5f, 0.5f);
                lpRt.anchoredPosition = Vector2.zero;
                lpRt.sizeDelta = new Vector2(188f, 54f);
                var lvBadgeImg = lvPill.GetComponent<UnityEngine.UI.Image>();

                // Crisp Padlock Icon inside Badge (shown when Locked at Level 0)
                GameObject lockIconGo = CreateUIObject("LockIcon", lvPill.transform);
                RectTransform liRt = lockIconGo.GetComponent<RectTransform>();
                liRt.anchorMin = new Vector2(0f, 0.5f);
                liRt.anchorMax = new Vector2(0f, 0.5f);
                liRt.pivot = new Vector2(0f, 0.5f);
                liRt.anchoredPosition = new Vector2(14f, 1f);
                liRt.sizeDelta = new Vector2(34f, 34f);
                var liImg = lockIconGo.AddComponent<UnityEngine.UI.Image>();
                liImg.sprite = lockIconSprite;
                liImg.preserveAspect = true;
                liImg.raycastTarget = false;
                lockIconGo.SetActive(spec.startsLocked);

                var lvTmp = CreateTMP("LevelText", lvPill.transform, font, spec.startsLocked ? "LOCKED" : "LV 1 / 5", 28f,
                    Color.white, TextAlignmentOptions.Center, outlineMat, 3f);
                StretchFull(lvTmp.rectTransform);
                if (spec.startsLocked)
                {
                    lvTmp.rectTransform.offsetMin = new Vector2(36f, 0f);
                    lvTmp.rectTransform.offsetMax = new Vector2(-8f, 0f);
                }

                // Clean 1-line Flavor Description (NO raw stat numbers!)
                var descTmp = CreateTMP("Desc", cardGo.transform, subFont, spec.desc, 25f,
                    spec.startsLocked ? new Color(0.36f, 0.36f, 0.42f, 0.82f) : new Color(0.22f, 0.18f, 0.20f, 1f),
                    TextAlignmentOptions.MidlineLeft, null, 0.5f);
                descTmp.rectTransform.anchorMin = new Vector2(0f, 0.37f);
                descTmp.rectTransform.anchorMax = new Vector2(0.68f, 0.65f);
                descTmp.rectTransform.offsetMin = new Vector2(34f, 0f);
                descTmp.rectTransform.offsetMax = Vector2.zero;

                // 5 Segmented Rounded Pills inside a HorizontalLayoutGroup
                GameObject pillsRowGo = CreateUIObject("SegmentedPillsRow", cardGo.transform);
                RectTransform prRt = pillsRowGo.GetComponent<RectTransform>();
                prRt.anchorMin = new Vector2(0f, 0.12f);
                prRt.anchorMax = new Vector2(0.67f, 0.29f);
                prRt.offsetMin = new Vector2(34f, 0f);
                prRt.offsetMax = Vector2.zero;

                var hlg = pillsRowGo.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
                hlg.spacing = 12f;
                hlg.childAlignment = TextAnchor.MiddleLeft;
                hlg.childControlWidth = true;
                hlg.childControlHeight = true;
                hlg.childForceExpandWidth = true;
                hlg.childForceExpandHeight = true;

                var pillRts = new RectTransform[pillCount];
                var pillBorders = new UnityEngine.UI.Image[pillCount];
                var pillFills = new UnityEngine.UI.Image[pillCount];

                Color filledFillCol = Color.Lerp(spec.accentColor, Color.white, 0.10f);
                Color filledBorderCol = Color.Lerp(spec.accentColor, new Color(0.10f, 0.08f, 0.14f, 1f), 0.50f);
                Color emptyFillCol = spec.startsLocked ? new Color(0.22f, 0.24f, 0.28f, 0.48f) : new Color(0.26f, 0.24f, 0.30f, 0.32f);
                Color emptyBorderCol = spec.startsLocked ? new Color(0.18f, 0.20f, 0.24f, 0.65f) : new Color(0.22f, 0.20f, 0.26f, 0.50f);

                for (int p = 0; p < pillCount; p++)
                {
                    bool filled = (!spec.startsLocked && p == 0);

                    GameObject pillGo = CreatePanel($"Pill_{p + 1}", pillsRowGo.transform, roundedRectSprite, filled ? filledBorderCol : emptyBorderCol);
                    var borderImg = pillGo.GetComponent<UnityEngine.UI.Image>();
                    pillRts[p] = pillGo.GetComponent<RectTransform>();
                    pillBorders[p] = borderImg;

                    GameObject pillFillGo = CreatePanel("Fill", pillGo.transform, roundedRectSprite, filled ? filledFillCol : emptyFillCol);
                    RectTransform pfRt = pillFillGo.GetComponent<RectTransform>();
                    StretchFull(pfRt);
                    pfRt.offsetMin = new Vector2(4f, 4f);
                    pfRt.offsetMax = new Vector2(-4f, -4f);
                    pillFills[p] = pillFillGo.GetComponent<UnityEngine.UI.Image>();
                }

                // Right-Side Action Button ("UPGRADE" / "UNLOCK" + Price Row, or disabled "MAX")
                Color initialBtnBg = spec.startsLocked
                    ? new Color(0.46f, 0.48f, 0.54f, 1f)
                    : new Color(0.46f, 0.48f, 0.54f, 1f);
                var buyBtn = CreateStyledButton("BuyButton", cardGo.transform, btnGlossySprite, font, string.Empty, 36f,
                    initialBtnBg, Color.white, new Vector2(228f, 152f), outlineMat);
                RectTransform bbRt = buyBtn.GetComponent<RectTransform>();
                bbRt.anchorMin = new Vector2(1f, 0.5f);
                bbRt.anchorMax = new Vector2(1f, 0.5f);
                bbRt.pivot = new Vector2(1f, 0.5f);
                bbRt.anchoredPosition = new Vector2(-26f, 0f);

                var btnColors = buyBtn.colors;
                btnColors.disabledColor = new Color(0.92f, 0.88f, 0.76f, 0.96f);
                buyBtn.colors = btnColors;

                // Reuse default Label as centered MAX label (hidden until Lv 5)
                var maxLabel = buyBtn.GetComponentInChildren<TMP_Text>();
                if (maxLabel != null)
                {
                    maxLabel.gameObject.name = "MaxLabel";
                    maxLabel.text = "MAX";
                    maxLabel.fontSize = 46f;
                    maxLabel.gameObject.SetActive(false);
                }

                // Top Action Text ("UNLOCK" vs "UPGRADE")
                var actionTmp = CreateTMP("ActionLabel", buyBtn.transform, font, spec.startsLocked ? "UNLOCK" : "UPGRADE", 30f,
                    new Color(1.00f, 0.98f, 0.86f, 1f), TextAlignmentOptions.Center, outlineMat, 3.5f);
                actionTmp.rectTransform.anchorMin = new Vector2(0.06f, 0.52f);
                actionTmp.rectTransform.anchorMax = new Vector2(0.94f, 0.92f);
                actionTmp.rectTransform.offsetMin = Vector2.zero;
                actionTmp.rectTransform.offsetMax = Vector2.zero;

                // Bottom Price Row (Coin Icon + Cost)
                GameObject priceRow = CreateUIObject("PriceRow", buyBtn.transform);
                RectTransform priceRt = priceRow.GetComponent<RectTransform>();
                priceRt.anchorMin = new Vector2(0.06f, 0.08f);
                priceRt.anchorMax = new Vector2(0.94f, 0.54f);
                priceRt.offsetMin = Vector2.zero;
                priceRt.offsetMax = Vector2.zero;

                GameObject buyCoin = CreateUIObject("BuyCoinIcon", priceRow.transform);
                RectTransform bciRt = buyCoin.GetComponent<RectTransform>();
                bciRt.anchorMin = new Vector2(0f, 0.5f);
                bciRt.anchorMax = new Vector2(0f, 0.5f);
                bciRt.pivot = new Vector2(0f, 0.5f);
                bciRt.anchoredPosition = new Vector2(14f, 2f);
                bciRt.sizeDelta = new Vector2(46f, 46f);
                var bciImg = buyCoin.AddComponent<UnityEngine.UI.Image>();
                bciImg.sprite = coinIconSprite;
                bciImg.preserveAspect = true;
                bciImg.raycastTarget = false;

                var costTmp = CreateTMP("CostText", priceRow.transform, font, spec.initialCost, 38f,
                    Color.white, TextAlignmentOptions.Center, outlineMat, 3.5f);
                costTmp.rectTransform.anchorMin = new Vector2(0.28f, 0f);
                costTmp.rectTransform.anchorMax = new Vector2(0.96f, 1f);
                costTmp.rectTransform.offsetMin = Vector2.zero;
                costTmp.rectTransform.offsetMax = Vector2.zero;

                cardBindings[i] = new ShopUI.UpgradeCardBinding
                {
                    upgradeType = spec.type,
                    cardRoot = cardRt,
                    cardBackground = cardBgImg,
                    titleText = titleTmp,
                    descriptionText = descTmp,
                    levelBadgeBg = lvBadgeImg,
                    lockIconObject = lockIconGo,
                    levelText = lvTmp,
                    pillSegments = pillRts,
                    pillBorders = pillBorders,
                    pillFills = pillFills,
                    buyButton = buyBtn,
                    buyButtonBg = buyBtn.GetComponent<UnityEngine.UI.Image>(),
                    actionLabelText = actionTmp,
                    priceRowObject = priceRow,
                    costText = costTmp,
                    maxLabelText = maxLabel,
                    unlockedCardColor = spec.cardPastel,
                    accentColor = spec.accentColor,
                    titleColor = spec.titleColor
                };
            }

            shopModal.SetActive(false);

            // --- B. COIN PACKS / IAP MOCK POPUP ---
            GameObject packsModal = CreateUIObject("CoinPacksPanel", canvasParent);
            StretchFull(packsModal.GetComponent<RectTransform>());
            var packsDim = packsModal.AddComponent<UnityEngine.UI.Image>();
            packsDim.color = new Color(0.06f, 0.06f, 0.14f, 0.82f);

            GameObject packsCard = CreatePanel("CoinPacksCard", packsModal.transform, cardPanelSprite, new Color(1.00f, 0.96f, 0.88f, 1f));
            RectTransform pcRt = packsCard.GetComponent<RectTransform>();
            pcRt.anchorMin = new Vector2(0.5f, 0.5f);
            pcRt.anchorMax = new Vector2(0.5f, 0.5f);
            pcRt.sizeDelta = new Vector2(900f, 1140f);

            var packsTitle = CreateTMP("CoinPacksTitle", packsCard.transform, font, "COIN PACKS", 74f,
                new Color(1.00f, 0.66f, 0.08f, 1f), TextAlignmentOptions.Center, outlineMat, 5f);
            packsTitle.rectTransform.anchoredPosition = new Vector2(0f, 476f);
            packsTitle.rectTransform.sizeDelta = new Vector2(680f, 96f);

            var closePacksBtn = CreateStyledButton("CloseCoinPacksButton", packsCard.transform, btnGlossySprite, font, "X", 46f,
                new Color(0.94f, 0.24f, 0.26f, 1f), Color.white, new Vector2(92f, 92f), outlineMat);
            closePacksBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(370f, 484f);

            var pack500Btn = CreateCoinPackRow("Pack_500", packsCard.transform, btnGlossySprite, coinIconSprite, font, subFont, outlineMat, subOutlineMat,
                "500 COINS", "STARTER PACK", "$0.99", new Color(0.24f, 0.72f, 0.96f, 1f), 278f);

            var pack2000Btn = CreateCoinPackRow("Pack_2000", packsCard.transform, btnGlossySprite, coinIconSprite, font, subFont, outlineMat, subOutlineMat,
                "2,000 COINS", "MOST POPULAR!", "$2.99", new Color(0.64f, 0.28f, 0.96f, 1f), 88f);

            var pack5000Btn = CreateCoinPackRow("Pack_5000", packsCard.transform, btnGlossySprite, coinIconSprite, font, subFont, outlineMat, subOutlineMat,
                "5,000 COINS", "BEST VALUE!", "$5.99", new Color(1.00f, 0.56f, 0.12f, 1f), -102f);

            // "WATCH AD FOR +150 FREE COINS" Button
            var freeAdBtn = CreateStyledButton("FreeAdCoinsButton", packsCard.transform, btnGlossySprite, font,
                "    WATCH AD: +150 FREE COINS", 40f, new Color(0.18f, 0.80f, 0.36f, 1f), Color.white,
                new Vector2(780f, 146f), outlineMat);
            freeAdBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -312f);

            GameObject freeAdIcon = CreateUIObject("AdPlayIcon", freeAdBtn.transform);
            RectTransform faiRt = freeAdIcon.GetComponent<RectTransform>();
            faiRt.anchorMin = new Vector2(0f, 0.5f);
            faiRt.anchorMax = new Vector2(0f, 0.5f);
            faiRt.pivot = new Vector2(0f, 0.5f);
            faiRt.anchoredPosition = new Vector2(28f, 2f);
            faiRt.sizeDelta = new Vector2(78f, 78f);
            var faiImg = freeAdIcon.AddComponent<UnityEngine.UI.Image>();
            faiImg.sprite = adPlayIconSprite;
            faiImg.preserveAspect = true;
            faiImg.raycastTarget = false;

            var iapToast = CreateTMP("IAPToastText", packsCard.transform, font, "+500 COINS ADDED!", 46f,
                new Color(1.00f, 0.92f, 0.20f, 1f), TextAlignmentOptions.Center, outlineMat, 4f);
            iapToast.rectTransform.anchoredPosition = new Vector2(0f, -458f);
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
            shopSo.FindProperty("shopTopUpButton").objectReferenceValue = shopTopUpBtn;
            shopSo.FindProperty("shopModalCoinPillRect").objectReferenceValue = scpRt;
            shopSo.FindProperty("shopModalCoinText").objectReferenceValue = shopModalCoinText;
            shopSo.FindProperty("showDebugButtons").boolValue = true;
            shopSo.FindProperty("debugAddCoinsButton").objectReferenceValue = debugAddCoinsBtn;
            shopSo.FindProperty("debugAddCoinsAmount").intValue = 1000;

            SerializedProperty cardsProp = shopSo.FindProperty("upgradeCards");
            cardsProp.ClearArray();
            for (int i = 0; i < cardBindings.Length; i++)
            {
                var binding = cardBindings[i];
                cardsProp.InsertArrayElementAtIndex(i);
                SerializedProperty elem = cardsProp.GetArrayElementAtIndex(i);
                elem.FindPropertyRelative("upgradeType").enumValueIndex = (int)binding.upgradeType;
                elem.FindPropertyRelative("cardRoot").objectReferenceValue = binding.cardRoot;
                elem.FindPropertyRelative("cardBackground").objectReferenceValue = binding.cardBackground;
                elem.FindPropertyRelative("titleText").objectReferenceValue = binding.titleText;
                elem.FindPropertyRelative("descriptionText").objectReferenceValue = binding.descriptionText;
                elem.FindPropertyRelative("levelBadgeBg").objectReferenceValue = binding.levelBadgeBg;
                elem.FindPropertyRelative("lockIconObject").objectReferenceValue = binding.lockIconObject;
                elem.FindPropertyRelative("levelText").objectReferenceValue = binding.levelText;

                SerializedProperty segProp = elem.FindPropertyRelative("pillSegments");
                SerializedProperty borderProp = elem.FindPropertyRelative("pillBorders");
                SerializedProperty fillProp = elem.FindPropertyRelative("pillFills");
                segProp.ClearArray();
                borderProp.ClearArray();
                fillProp.ClearArray();
                for (int p = 0; p < binding.pillSegments.Length; p++)
                {
                    segProp.InsertArrayElementAtIndex(p);
                    segProp.GetArrayElementAtIndex(p).objectReferenceValue = binding.pillSegments[p];

                    borderProp.InsertArrayElementAtIndex(p);
                    borderProp.GetArrayElementAtIndex(p).objectReferenceValue = binding.pillBorders[p];

                    fillProp.InsertArrayElementAtIndex(p);
                    fillProp.GetArrayElementAtIndex(p).objectReferenceValue = binding.pillFills[p];
                }

                elem.FindPropertyRelative("buyButton").objectReferenceValue = binding.buyButton;
                elem.FindPropertyRelative("buyButtonBg").objectReferenceValue = binding.buyButtonBg;
                elem.FindPropertyRelative("actionLabelText").objectReferenceValue = binding.actionLabelText;
                elem.FindPropertyRelative("priceRowObject").objectReferenceValue = binding.priceRowObject;
                elem.FindPropertyRelative("costText").objectReferenceValue = binding.costText;
                elem.FindPropertyRelative("maxLabelText").objectReferenceValue = binding.maxLabelText;
                elem.FindPropertyRelative("unlockedCardColor").colorValue = binding.unlockedCardColor;
                elem.FindPropertyRelative("accentColor").colorValue = binding.accentColor;
                elem.FindPropertyRelative("titleColor").colorValue = binding.titleColor;
            }

            shopSo.FindProperty("coinPacksModalPanel").objectReferenceValue = packsModal;
            shopSo.FindProperty("closeCoinPacksButton").objectReferenceValue = closePacksBtn;
            shopSo.FindProperty("pack500Button").objectReferenceValue = pack500Btn;
            shopSo.FindProperty("pack2000Button").objectReferenceValue = pack2000Btn;
            shopSo.FindProperty("pack5000Button").objectReferenceValue = pack5000Btn;
            shopSo.FindProperty("freeAdCoinsButton").objectReferenceValue = freeAdBtn;
            shopSo.FindProperty("iapToastText").objectReferenceValue = iapToast;
            shopSo.ApplyModifiedPropertiesWithoutUndo();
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
    }
}
