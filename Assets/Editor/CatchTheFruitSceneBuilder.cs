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
            PhysicsMaterial2D basketMat = CreateOrUpdatePhysicsMaterial(
                $"{PhysicsFolder}/BasketMat.physicsMaterial2D", 0.6f, 0.15f);
            PhysicsMaterial2D fruitMat = CreateOrUpdatePhysicsMaterial(
                $"{PhysicsFolder}/FruitMat.physicsMaterial2D", 0.4f, 0.25f);

            Material spriteDefaultMat = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
            Material particleMat = CreateParticleMaterial($"{MaterialsFolder}/JuiceParticleMat.mat");
            Material trailMat = CreateTrailMaterial($"{MaterialsFolder}/FruitTrailMat.mat");

            TMP_FontAsset fontAsset = LoadDefaultTMPFont();
            Material boldOutlineTMPMat = CreateTMPOutlineMaterial($"{MaterialsFolder}/BoldOutlineTMPMat.mat", fontAsset);

            // Step 3: Build Prefabs
            GameObject basketPrefab = BuildBasketPrefab(basketMat, spriteDefaultMat, fontAsset, boldOutlineTMPMat);

            var fruitPrefabs = new Dictionary<string, GameObject>
            {
                ["Apple"] = BuildFruitPrefab("Apple", FruitType.Apple, "Apple.png", 10,
                    new Color(0.95f, 0.18f, 0.18f, 1f), 1.0f, 0.30f, 0.78f, false, false, false, fruitMat, spriteDefaultMat, trailMat),

                ["Banana"] = BuildFruitPrefab("Banana", FruitType.Banana, "Banana.png", 15,
                    new Color(1.00f, 0.86f, 0.14f, 1f), 0.85f, 0.32f, 0.76f, true, false, false, fruitMat, spriteDefaultMat, trailMat),

                ["Orange"] = BuildFruitPrefab("Orange", FruitType.Orange, "Orange.png", 10,
                    new Color(1.00f, 0.55f, 0.08f, 1f), 1.1f, 0.30f, 0.84f, false, false, false, fruitMat, spriteDefaultMat, trailMat),

                ["Watermelon"] = BuildFruitPrefab("Watermelon", FruitType.Watermelon, "Watermelon.png", 25,
                    new Color(0.22f, 0.78f, 0.30f, 1f), 2.0f, 0.36f, 0.96f, false, false, false, fruitMat, spriteDefaultMat, trailMat),

                ["Strawberry"] = BuildFruitPrefab("Strawberry", FruitType.Strawberry, "Strawberry.png", 20,
                    new Color(0.98f, 0.20f, 0.46f, 1f), 0.6f, 0.26f, 0.76f, false, false, false, fruitMat, spriteDefaultMat, trailMat),

                ["GoldenStarfruit"] = BuildFruitPrefab("GoldenStarfruit", FruitType.GoldenStarfruit, "GoldenStarfruit.png", 50,
                    new Color(1.00f, 0.88f, 0.16f, 1f), 0.9f, 0.32f, 0.80f, false, false, true, fruitMat, spriteDefaultMat, trailMat),

                ["Bomb"] = BuildFruitPrefab("Bomb", FruitType.Bomb, "Bomb.png", 0,
                    new Color(1.00f, 0.38f, 0.10f, 1f), 1.4f, 0.31f, 0.76f, false, true, false, fruitMat, spriteDefaultMat, trailMat)
            };

            GameObject floatingTextPrefab = BuildFloatingTextPrefab(fontAsset, boldOutlineTMPMat);

            // Step 4: Assemble MainScene.unity
            BuildMainScene(basketPrefab, fruitPrefabs, floatingTextPrefab, spriteDefaultMat, particleMat, fontAsset, boldOutlineTMPMat);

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

        private static Material CreateTMPOutlineMaterial(string assetPath, TMP_FontAsset fontAsset)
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
                mat.CopyPropertiesFromMaterial(fontAsset.material);
            }

            mat.EnableKeyword("OUTLINE_ON");
            mat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.22f);
            mat.SetColor(ShaderUtilities.ID_OutlineColor, new Color32(42, 22, 14, 255));
            mat.SetFloat(ShaderUtilities.ID_FaceDilate, 0.08f);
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
            promptTmp.fontSize = 3.2f;
            promptTmp.fontStyle = FontStyles.Bold;
            promptTmp.alignment = TextAlignmentOptions.Center;
            promptTmp.color = new Color(1f, 0.96f, 0.72f, 1f);
            promptTmp.sortingOrder = 22;
            promptGo.GetComponent<RectTransform>().sizeDelta = new Vector2(5.2f, 0.9f);
            promptGo.SetActive(false);

            // Wire serialized fields cleanly
            SetField(controller, "scoringZone", scoringZone);
            SetField(juice, "visualRoot", visual.transform);
            SetField(juice, "basketController", controller);
            SetField(scoringZone, "basketJuice", juice);
            SetField(sellController, "scoringZone", scoringZone);
            SetField(sellController, "basketJuice", juice);
            SetField(sellController, "sellPromptText", promptTmp);

            string path = $"{PrefabsFolder}/Basket.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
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
            PhysicsMaterial2D fruitMat,
            Material spriteMat,
            Material trailMat)
        {
            GameObject go = new GameObject(key);
            go.transform.localScale = Vector3.one * baseScale;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = LoadSprite(spriteFile);
            if (spriteMat != null) sr.sharedMaterial = spriteMat;
            sr.sortingOrder = isHazard ? 6 : 5;

            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = 1.2f;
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

            // Subtle falling air-trail
            GameObject trailGo = new GameObject("AirTrail");
            trailGo.transform.SetParent(go.transform, false);
            var trail = trailGo.AddComponent<TrailRenderer>();
            trail.time = 0.20f;
            trail.startWidth = 0.22f * (baseScale / 0.30f);
            trail.endWidth = 0.02f;
            trail.minVertexDistance = 0.05f;
            trail.sortingOrder = 4;
            trail.sharedMaterial = trailMat;
            var grad = new Gradient();
            Color trailStart = Color.Lerp(juiceColor, Color.white, 0.35f);
            grad.SetKeys(
                new[] { new GradientColorKey(trailStart, 0f), new GradientColorKey(juiceColor, 1f) },
                new[] { new GradientAlphaKey(0.45f, 0f), new GradientAlphaKey(0f, 1f) }
            );
            trail.colorGradient = grad;

            var item = go.AddComponent<FruitItem>();
            SetField(item, "fruitType", (int)fruitType);
            SetField(item, "poolKey", key);
            SetField(item, "basePoints", basePoints);
            SetField(item, "juiceColor", juiceColor);
            SetField(item, "isHazard", isHazard);
            SetField(item, "isGoldenStarfruit", isGoldenStarfruit);
            SetField(item, "baseScale", baseScale);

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
            tmp.fontSize = 5.4f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.sortingOrder = 25;

            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(5f, 1.5f);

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
            Material spriteMat,
            Material particleMat,
            TMP_FontAsset fontAsset,
            Material outlineMat)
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

            // 3. Environment (Sky-to-Meadow Background + Drifting Parallax Clouds)
            GameObject envRoot = new GameObject("Environment");

            GameObject bgGo = new GameObject("Background");
            bgGo.transform.SetParent(envRoot.transform, false);
            bgGo.transform.position = new Vector3(0f, 0f, 5f);
            bgGo.transform.localScale = new Vector3(1.30f, 1.04f, 1f);
            var bgSr = bgGo.AddComponent<SpriteRenderer>();
            bgSr.sprite = LoadSprite("BgGradient.png");
            if (spriteMat != null) bgSr.sharedMaterial = spriteMat;
            bgSr.sortingOrder = -10;

            GameObject cloudsRoot = new GameObject("CloudsRoot");
            cloudsRoot.transform.SetParent(envRoot.transform, false);
            var cloudParallax = cloudsRoot.AddComponent<CloudParallax>();
            SetupParallaxClouds(cloudsRoot.transform, cloudParallax, spriteMat);

            // 4. Basket Instance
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

            // VFX Particle Systems
            ParticleSystem juiceSplash = CreateJuiceSplashPS(systemsRoot.transform, particleMat);
            ParticleSystem bombExplosion = CreateBombExplosionPS(systemsRoot.transform, particleMat);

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
            BuildUICanvas(fontAsset, outlineMat, out damageFlashOverlay);

            // Wire GameManager & VFXManager
            SetField(gameManager, "basketController", basketController);
            SetField(gameManager, "fruitSpawner", spawner);
            SetField(gameManager, "objectPooler", pooler);
            SetField(gameManager, "vfxManager", vfxManager);
            SetField(gameManager, "cameraShake", cameraShake);

            SetField(vfxManager, "juiceSplashSystem", juiceSplash);
            SetField(vfxManager, "bombExplosionSystem", bombExplosion);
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

        private static void ConfigureObjectPooler(ObjectPooler pooler, Dictionary<string, GameObject> fruitPrefabs, GameObject floatingTextPrefab)
        {
            var so = new SerializedObject(pooler);
            SerializedProperty poolsProp = so.FindProperty("pools");
            poolsProp.ClearArray();

            var entries = new List<(string key, GameObject prefab, int init, int max)>
            {
                ("Apple", fruitPrefabs["Apple"], 10, 32),
                ("Banana", fruitPrefabs["Banana"], 10, 32),
                ("Orange", fruitPrefabs["Orange"], 10, 32),
                ("Watermelon", fruitPrefabs["Watermelon"], 6, 20),
                ("Strawberry", fruitPrefabs["Strawberry"], 10, 32),
                ("GoldenStarfruit", fruitPrefabs["GoldenStarfruit"], 4, 10),
                ("Bomb", fruitPrefabs["Bomb"], 6, 16),
                ("FloatingText", floatingTextPrefab, 14, 40)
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
        // Portrait uGUI Canvas (1080x1920, Match = 0.5) with Stylized Arcade UI & Safe Area
        // ------------------------------------------------------------------
        private static void BuildUICanvas(TMP_FontAsset font, Material outlineMat, out UnityEngine.UI.Image damageFlashOverlay)
        {
            Sprite btnGlossySprite = LoadSprite("UI_ButtonGlossy.png");
            Sprite cardPanelSprite = LoadSprite("UI_PanelCard.png");
            Sprite hudPillSprite = LoadSprite("UI_HudPill.png");
            Sprite titleRibbonSprite = LoadSprite("UI_TitleRibbon.png");
            Sprite heartFull = LoadSprite("HeartFull.png");
            Sprite heartEmpty = LoadSprite("HeartEmpty.png");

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

            // Top Bar HUD Panel strictly inside HUD_SafeArea
            GameObject topBar = CreateUIObject("TopBarPanel", hudSafeArea.transform);
            RectTransform topBarRt = topBar.GetComponent<RectTransform>();
            topBarRt.anchorMin = new Vector2(0f, 1f);
            topBarRt.anchorMax = new Vector2(1f, 1f);
            topBarRt.pivot = new Vector2(0.5f, 1f);
            topBarRt.anchoredPosition = new Vector2(0f, 0f);
            topBarRt.sizeDelta = new Vector2(-44f, 234f);

            // Top-Left: Stylized Arcade Score Pill
            GameObject scoreCard = CreatePanel("ScoreCard", topBar.transform, hudPillSprite, new Color(0.20f, 0.16f, 0.28f, 0.94f));
            RectTransform scoreCardRt = scoreCard.GetComponent<RectTransform>();
            scoreCardRt.anchorMin = new Vector2(0f, 1f);
            scoreCardRt.anchorMax = new Vector2(0f, 1f);
            scoreCardRt.pivot = new Vector2(0f, 1f);
            scoreCardRt.anchoredPosition = new Vector2(0f, 0f);
            scoreCardRt.sizeDelta = new Vector2(300f, 142f);

            var scoreText = CreateTMP("ScoreText", scoreCard.transform, font, "0", 66f, Color.white, TextAlignmentOptions.Center, outlineMat);
            RectTransform scoreTextRt = scoreText.rectTransform;
            scoreTextRt.anchorMin = new Vector2(0f, 0.34f);
            scoreTextRt.anchorMax = new Vector2(1f, 0.96f);
            scoreTextRt.offsetMin = Vector2.zero;
            scoreTextRt.offsetMax = Vector2.zero;

            var bestText = CreateTMP("HighScoreText", scoreCard.transform, font, "BEST 0", 26f, new Color(1f, 0.90f, 0.36f, 1f), TextAlignmentOptions.Center, outlineMat);
            RectTransform bestTextRt = bestText.rectTransform;
            bestTextRt.anchorMin = new Vector2(0f, 0.08f);
            bestTextRt.anchorMax = new Vector2(1f, 0.38f);
            bestTextRt.offsetMin = Vector2.zero;
            bestTextRt.offsetMax = Vector2.zero;

            // Top-Center (Lives Mode): Hearts Row — cleanly below notch!
            GameObject heartsRow = CreateUIObject("HeartsRow", topBar.transform);
            RectTransform heartsRt = heartsRow.GetComponent<RectTransform>();
            heartsRt.anchorMin = new Vector2(0.5f, 1f);
            heartsRt.anchorMax = new Vector2(0.5f, 1f);
            heartsRt.pivot = new Vector2(0.5f, 1f);
            heartsRt.anchoredPosition = new Vector2(18f, -18f);
            heartsRt.sizeDelta = new Vector2(264f, 84f);

            var hlg = heartsRow.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hlg.spacing = 12f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;

            var heartImages = new UnityEngine.UI.Image[3];
            for (int i = 0; i < 3; i++)
            {
                GameObject hGo = CreateUIObject($"Heart_{i + 1}", heartsRow.transform);
                hGo.GetComponent<RectTransform>().sizeDelta = new Vector2(76f, 76f);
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
            timerRt.anchoredPosition = new Vector2(24f, -4f);
            timerRt.sizeDelta = new Vector2(308f, 126f);

            var timerText = CreateTMP("TimerText", timerContainer.transform, font, "00:30.0", 58f, Color.white, TextAlignmentOptions.Center, outlineMat);
            StretchFull(timerText.rectTransform);
            timerContainer.SetActive(false);

            // Top-Right: Glossy Arcade Pause Button
            var pauseBtn = CreateStyledButton("PauseButton", topBar.transform, btnGlossySprite, font, "||", 44f,
                new Color(1f, 0.62f, 0.12f, 1f), Color.white, new Vector2(118f, 118f), outlineMat);
            RectTransform pauseBtnRt = pauseBtn.GetComponent<RectTransform>();
            pauseBtnRt.anchorMin = new Vector2(1f, 1f);
            pauseBtnRt.anchorMax = new Vector2(1f, 1f);
            pauseBtnRt.pivot = new Vector2(1f, 1f);
            pauseBtnRt.anchoredPosition = new Vector2(0f, -4f);

            // Below Top Row: Dynamic Heat-Colored Stack / Status Pill
            GameObject comboBadge = CreatePanel("ComboBadge", topBar.transform, hudPillSprite, new Color(0.24f, 0.34f, 0.52f, 0.96f));
            var comboBadgeImage = comboBadge.GetComponent<UnityEngine.UI.Image>();
            RectTransform comboRt = comboBadge.GetComponent<RectTransform>();
            comboRt.anchorMin = new Vector2(0.5f, 0f);
            comboRt.anchorMax = new Vector2(0.5f, 0f);
            comboRt.pivot = new Vector2(0.5f, 0f);
            comboRt.anchoredPosition = new Vector2(0f, 0f);
            comboRt.sizeDelta = new Vector2(520f, 76f);
            var comboText = CreateTMP("ComboText", comboBadge.transform, font, "STACK & 2x TAP ANYWHERE!", 30f, Color.white, TextAlignmentOptions.Center, outlineMat);
            StretchFull(comboText.rectTransform);
            comboBadge.SetActive(false);

            // 3. Main Menu Overlay (full-screen dim + safe-area content with 2 Stylized Mode Cards)
            GameObject mainMenu = CreateUIObject("MainMenuPanel", canvasGo.transform);
            StretchFull(mainMenu.GetComponent<RectTransform>());
            var menuDim = mainMenu.AddComponent<UnityEngine.UI.Image>();
            menuDim.color = new Color(0.10f, 0.18f, 0.30f, 0.36f);

            GameObject menuSafe = CreateUIObject("MenuSafeContent", mainMenu.transform);
            StretchFull(menuSafe.GetComponent<RectTransform>());
            var menuSafeFitter = menuSafe.AddComponent<SafeAreaFitter>();
            SetField(menuSafeFitter, "topPadding", 24f);

            // Stylized Golden Ribbon Title Logo
            GameObject titleBanner = CreatePanel("TitleLogo", menuSafe.transform, titleRibbonSprite, Color.white);
            RectTransform titleRt = titleBanner.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0.5f, 0.77f);
            titleRt.anchorMax = new Vector2(0.5f, 0.77f);
            titleRt.pivot = new Vector2(0.5f, 0.5f);
            titleRt.anchoredPosition = Vector2.zero;
            titleRt.sizeDelta = new Vector2(860f, 290f);

            var titleMain = CreateTMP("TitleText", titleBanner.transform, font, "CATCH THE\nFRUIT!", 92f,
                new Color(1.00f, 0.28f, 0.20f, 1f), TextAlignmentOptions.Center, outlineMat);
            StretchFull(titleMain.rectTransform);

            var selectHint = CreateTMP("SelectModeLabel", menuSafe.transform, font, "CHOOSE MODE TO PLAY", 36f,
                new Color(1f, 0.96f, 0.70f, 1f), TextAlignmentOptions.Center, outlineMat);
            RectTransform shRt = selectHint.rectTransform;
            shRt.anchorMin = new Vector2(0.5f, 0.60f);
            shRt.anchorMax = new Vector2(0.5f, 0.60f);
            shRt.sizeDelta = new Vector2(780f, 62f);
            shRt.anchoredPosition = Vector2.zero;

            // 2 Oversized Glossy Arcade Mode Cards (Double-Tap Sell Default + 30s Harvest)
            GameObject modesColumn = CreateUIObject("ModeButtonsColumn", menuSafe.transform);
            RectTransform mcRt = modesColumn.GetComponent<RectTransform>();
            mcRt.anchorMin = new Vector2(0.5f, 0.39f);
            mcRt.anchorMax = new Vector2(0.5f, 0.39f);
            mcRt.pivot = new Vector2(0.5f, 0.5f);
            mcRt.sizeDelta = new Vector2(900f, 470f);
            mcRt.anchoredPosition = Vector2.zero;

            var vlg = modesColumn.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            vlg.spacing = 34f;
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = false;
            vlg.childControlHeight = false;

            TMPro.TextMeshProUGUI doubleTapBestText, timedBestText;
            var doubleTapBtn = CreateModeCardButton("ModeBtn_DoubleTapSell", modesColumn.transform, btnGlossySprite, hudPillSprite, font, outlineMat,
                "DOUBLE-TAP SELL", GameModeInfo.GetSubtitle(GameMode.DoubleTapSell),
                new Color(0.20f, 0.80f, 0.34f, 1f), out doubleTapBestText);

            var timedBtn = CreateModeCardButton("ModeBtn_Timed30s", modesColumn.transform, btnGlossySprite, hudPillSprite, font, outlineMat,
                "30s HARVEST", GameModeInfo.GetSubtitle(GameMode.Timed30s),
                new Color(1.00f, 0.58f, 0.14f, 1f), out timedBestText);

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

            var pauseTitle = CreateTMP("PauseTitle", pauseCard.transform, font, "PAUSED", 74f,
                new Color(1.00f, 0.58f, 0.12f, 1f), TextAlignmentOptions.Center, outlineMat);
            RectTransform ptRt = pauseTitle.rectTransform;
            ptRt.anchorMin = new Vector2(0.5f, 1f);
            ptRt.anchorMax = new Vector2(0.5f, 1f);
            ptRt.pivot = new Vector2(0.5f, 1f);
            ptRt.anchoredPosition = new Vector2(0f, -44f);
            ptRt.sizeDelta = new Vector2(600f, 96f);

            var pauseModeTitle = CreateTMP("PauseModeTitle", pauseCard.transform, font, "DOUBLE-TAP SELL", 34f,
                new Color(0.32f, 0.22f, 0.16f, 1f), TextAlignmentOptions.Center);
            RectTransform pmtRt = pauseModeTitle.rectTransform;
            pmtRt.anchorMin = new Vector2(0.5f, 1f);
            pmtRt.anchorMax = new Vector2(0.5f, 1f);
            pmtRt.pivot = new Vector2(0.5f, 1f);
            pmtRt.anchoredPosition = new Vector2(0f, -138f);
            pmtRt.sizeDelta = new Vector2(560f, 52f);

            var resumeBtn = CreateStyledButton("ResumeButton", pauseCard.transform, btnGlossySprite, font, "RESUME", 46f,
                new Color(0.20f, 0.80f, 0.34f, 1f), Color.white, new Vector2(500f, 130f), outlineMat);
            resumeBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 60f);

            var pauseRestartBtn = CreateStyledButton("RestartButton", pauseCard.transform, btnGlossySprite, font, "RESTART", 44f,
                new Color(1.00f, 0.58f, 0.14f, 1f), Color.white, new Vector2(500f, 122f), outlineMat);
            pauseRestartBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -88f);

            var pauseMenuBtn = CreateStyledButton("MainMenuButton", pauseCard.transform, btnGlossySprite, font, "MAIN MENU", 42f,
                new Color(0.42f, 0.52f, 0.68f, 1f), Color.white, new Vector2(500f, 118f), outlineMat);
            pauseMenuBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -228f);
            pausePanel.SetActive(false);

            // 5. Game Over Panel (Chunky Arcade Card + Dopamine Score Display)
            GameObject gameOverPanel = CreateUIObject("GameOverPanel", canvasGo.transform);
            StretchFull(gameOverPanel.GetComponent<RectTransform>());
            var goBackdrop = gameOverPanel.AddComponent<UnityEngine.UI.Image>();
            goBackdrop.color = new Color(0.10f, 0.08f, 0.16f, 0.72f);

            GameObject goCard = CreatePanel("GameOverCard", gameOverPanel.transform, cardPanelSprite, new Color(1.00f, 0.96f, 0.86f, 1f));
            RectTransform goCardRt = goCard.GetComponent<RectTransform>();
            goCardRt.anchorMin = new Vector2(0.5f, 0.5f);
            goCardRt.anchorMax = new Vector2(0.5f, 0.5f);
            goCardRt.sizeDelta = new Vector2(800f, 920f);

            GameObject goModePill = CreatePanel("GameOverModePill", goCard.transform, hudPillSprite, new Color(0.22f, 0.18f, 0.30f, 1f));
            RectTransform gmpRt = goModePill.GetComponent<RectTransform>();
            gmpRt.anchorMin = new Vector2(0.5f, 1f);
            gmpRt.anchorMax = new Vector2(0.5f, 1f);
            gmpRt.pivot = new Vector2(0.5f, 1f);
            gmpRt.anchoredPosition = new Vector2(0f, -42f);
            gmpRt.sizeDelta = new Vector2(490f, 70f);
            var goModeBadgeText = CreateTMP("GameOverModeText", goModePill.transform, font, "DOUBLE-TAP SELL", 32f,
                new Color(1f, 0.92f, 0.40f, 1f), TextAlignmentOptions.Center, outlineMat);
            StretchFull(goModeBadgeText.rectTransform);

            var goTitle = CreateTMP("GameOverTitle", goCard.transform, font, "ROUND OVER", 72f,
                new Color(0.96f, 0.24f, 0.22f, 1f), TextAlignmentOptions.Center, outlineMat);
            RectTransform goTitleRt = goTitle.rectTransform;
            goTitleRt.anchorMin = new Vector2(0.5f, 1f);
            goTitleRt.anchorMax = new Vector2(0.5f, 1f);
            goTitleRt.pivot = new Vector2(0.5f, 1f);
            goTitleRt.anchoredPosition = new Vector2(0f, -120f);
            goTitleRt.sizeDelta = new Vector2(680f, 100f);

            var scoreLabel = CreateTMP("FinalScoreLabel", goCard.transform, font, "FINAL SCORE", 32f,
                new Color(0.42f, 0.32f, 0.24f, 1f), TextAlignmentOptions.Center);
            scoreLabel.rectTransform.anchoredPosition = new Vector2(0f, 195f);
            scoreLabel.rectTransform.sizeDelta = new Vector2(560f, 52f);

            var finalScoreText = CreateTMP("FinalScoreText", goCard.transform, font, "0", 122f,
                new Color(1.00f, 0.86f, 0.16f, 1f), TextAlignmentOptions.Center, outlineMat);
            finalScoreText.rectTransform.anchoredPosition = new Vector2(0f, 95f);
            finalScoreText.rectTransform.sizeDelta = new Vector2(620f, 146f);

            var goBestText = CreateTMP("GameOverBestScoreText", goCard.transform, font, "BEST: 0", 42f,
                new Color(0.86f, 0.46f, 0.06f, 1f), TextAlignmentOptions.Center);
            goBestText.rectTransform.anchoredPosition = new Vector2(0f, -18f);
            goBestText.rectTransform.sizeDelta = new Vector2(600f, 65f);

            // NEW BEST! Glossy Gold Badge
            GameObject newBestBadge = CreatePanel("NewBestBadge", goCard.transform, hudPillSprite, new Color(1.00f, 0.78f, 0.08f, 1f));
            RectTransform nbRt = newBestBadge.GetComponent<RectTransform>();
            nbRt.anchoredPosition = new Vector2(0f, -98f);
            nbRt.sizeDelta = new Vector2(390f, 76f);
            var nbText = CreateTMP("NewBestText", newBestBadge.transform, font, "NEW BEST!", 38f,
                Color.white, TextAlignmentOptions.Center, outlineMat);
            StretchFull(nbText.rectTransform);
            newBestBadge.SetActive(false);

            var playAgainBtn = CreateStyledButton("PlayAgainButton", goCard.transform, btnGlossySprite, font, "PLAY AGAIN", 50f,
                new Color(0.20f, 0.80f, 0.34f, 1f), Color.white, new Vector2(540f, 142f), outlineMat);
            playAgainBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -230f);

            var goMenuBtn = CreateStyledButton("GameOverMenuButton", goCard.transform, btnGlossySprite, font, "MAIN MENU", 38f,
                new Color(0.42f, 0.52f, 0.68f, 1f), Color.white, new Vector2(440f, 106f), outlineMat);
            goMenuBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -365f);

            gameOverPanel.SetActive(false);

            // Wire all UIManager serialized references
            var so = new SerializedObject(uiManager);
            so.FindProperty("topBarPanel").objectReferenceValue = topBar;
            so.FindProperty("mainMenuPanel").objectReferenceValue = mainMenu;
            so.FindProperty("pausePanel").objectReferenceValue = pausePanel;
            so.FindProperty("gameOverPanel").objectReferenceValue = gameOverPanel;

            so.FindProperty("scoreText").objectReferenceValue = scoreText;
            so.FindProperty("highScoreText").objectReferenceValue = bestText;
            so.FindProperty("heartsContainer").objectReferenceValue = heartsRow;
            so.FindProperty("heartFullSprite").objectReferenceValue = heartFull;
            so.FindProperty("heartEmptySprite").objectReferenceValue = heartEmpty;
            so.FindProperty("timerContainer").objectReferenceValue = timerContainer;
            so.FindProperty("timerText").objectReferenceValue = timerText;
            so.FindProperty("comboBadgeRoot").objectReferenceValue = comboBadge;
            so.FindProperty("comboBadgeImage").objectReferenceValue = comboBadgeImage;
            so.FindProperty("comboText").objectReferenceValue = comboText;
            so.FindProperty("pauseButton").objectReferenceValue = pauseBtn;

            SerializedProperty heartsProp = so.FindProperty("heartImages");
            heartsProp.ClearArray();
            for (int i = 0; i < heartImages.Length; i++)
            {
                heartsProp.InsertArrayElementAtIndex(i);
                heartsProp.GetArrayElementAtIndex(i).objectReferenceValue = heartImages[i];
            }

            so.FindProperty("titleLogoRect").objectReferenceValue = titleRt;
            so.FindProperty("doubleTapSellModeButton").objectReferenceValue = doubleTapBtn;
            so.FindProperty("doubleTapSellBestText").objectReferenceValue = doubleTapBestText;
            so.FindProperty("timed30sModeButton").objectReferenceValue = timedBtn;
            so.FindProperty("timed30sBestText").objectReferenceValue = timedBestText;

            so.FindProperty("pauseModeTitleText").objectReferenceValue = pauseModeTitle;
            so.FindProperty("resumeButton").objectReferenceValue = resumeBtn;
            so.FindProperty("pauseRestartButton").objectReferenceValue = pauseRestartBtn;
            so.FindProperty("pauseMenuButton").objectReferenceValue = pauseMenuBtn;

            so.FindProperty("gameOverModeBadgeText").objectReferenceValue = goModeBadgeText;
            so.FindProperty("finalScoreText").objectReferenceValue = finalScoreText;
            so.FindProperty("gameOverBestScoreText").objectReferenceValue = goBestText;
            so.FindProperty("newBestBadge").objectReferenceValue = newBestBadge;
            so.FindProperty("playAgainButton").objectReferenceValue = playAgainBtn;
            so.FindProperty("gameOverMenuButton").objectReferenceValue = goMenuBtn;

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static UnityEngine.UI.Button CreateModeCardButton(
            string name,
            Transform parent,
            Sprite btnSprite,
            Sprite pillSprite,
            TMP_FontAsset font,
            Material outlineMat,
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

            // Mode Title (Top-Left, crisp outlined arcade text)
            var titleTmp = CreateTMP("ModeTitle", go.transform, font, title, 52f, Color.white, TextAlignmentOptions.MidlineLeft, outlineMat);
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

            bestText = CreateTMP("BestText", bestPill.transform, font, "BEST 0", 28f, new Color(1f, 0.94f, 0.42f, 1f), TextAlignmentOptions.Center, outlineMat);
            StretchFull(bestText.rectTransform);

            // 1-Line Rule Subtitle (Bottom)
            var subTmp = CreateTMP("ModeSubtitle", go.transform, font, subtitle, 28f, new Color(1f, 1f, 0.96f, 0.98f), TextAlignmentOptions.MidlineLeft, outlineMat);
            RectTransform subRt = subTmp.rectTransform;
            subRt.anchorMin = new Vector2(0f, 0.12f);
            subRt.anchorMax = new Vector2(1f, 0.46f);
            subRt.offsetMin = new Vector2(44f, 0f);
            subRt.offsetMax = new Vector2(-36f, 0f);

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
            Material outlineMat = null)
        {
            GameObject go = CreateUIObject(name, parent);
            var tmp = go.AddComponent<TMPro.TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            if (outlineMat != null) tmp.fontSharedMaterial = outlineMat;
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = FontStyles.Bold;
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

            var tmp = CreateTMP("Label", go.transform, font, label, fontSize, textColor, TextAlignmentOptions.Center, outlineMat);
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
    }
}
