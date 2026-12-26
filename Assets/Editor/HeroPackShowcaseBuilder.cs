using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace CatchTheFruit.Editor
{
    /// <summary>
    /// Configures the generated Booster Pack PNGs + HeroStarburst halo
    /// and installs the clean Balatro-style HeroPackShowcase (NO on-screen arrows —
    /// keyboard Left/Right debug only, clickable zoom preview cards, alive tear overlay).
    /// </summary>
    public static class HeroPackShowcaseBuilder
    {
        private const string PacksSpritesDir = "Assets/Sprites/UI/Packs";
        private const string PacksAssetsDir = "Assets/Resources/Skins/Packs";
        private const string ThemesDir = "Assets/Resources/Themes";
        private const string MainScenePath = "Assets/Scenes/MainScene.unity";

        private struct PackSpec
        {
            public string packId;
            public string filePrefix;
            public string assetFile;
            public string themeAsset;
            public string haloHex;
            public string accentHex;
            public string cardBgHex;
        }

        private static readonly PackSpec[] Specs =
        {
            new PackSpec { packId = "pack_starter_neon",    filePrefix = "Pack_Starter_Neon",    assetFile = "Pack_Starter_Neon.asset",    themeAsset = "Theme_NeonArcade.asset",     haloHex = "#00F0FF", accentHex = "#FF2E93", cardBgHex = "#140E2A" },
            new PackSpec { packId = "pack_manga_zine",      filePrefix = "Pack_MangaZine",       assetFile = "Pack_MangaZine.asset",       themeAsset = "Theme_MangaZine.asset",      haloHex = "#E62429", accentHex = "#E62429", cardBgHex = "#1E1E1E" },
            new PackSpec { packId = "pack_matcha_bakery",   filePrefix = "Pack_MatchaBakery",    assetFile = "Pack_MatchaBakery.asset",    themeAsset = "Theme_MatchaBakery.asset",   haloHex = "#F8CC30", accentHex = "#E84A5F", cardBgHex = "#344634" },
            new PackSpec { packId = "pack_pixel_arcade",    filePrefix = "Pack_PixelArcade",     assetFile = "Pack_PixelArcade.asset",     themeAsset = "Theme_PixelArcade.asset",    haloHex = "#FBF236", accentHex = "#D95763", cardBgHex = "#222034" },
            new PackSpec { packId = "pack_clay_studio",     filePrefix = "Pack_ClayStudio",      assetFile = "Pack_ClayStudio.asset",      themeAsset = "Theme_ClayStudio.asset",     haloHex = "#F5CA69", accentHex = "#FF6B4A", cardBgHex = "#232C30" },
            new PackSpec { packId = "pack_starlight_jelly", filePrefix = "Pack_StarlightJelly",  assetFile = "Pack_StarlightJelly.asset",  themeAsset = "Theme_StarlightJelly.asset", haloHex = "#FF5EA8", accentHex = "#FFE066", cardBgHex = "#1B1F3B" },
            new PackSpec { packId = "pack_blocky_craft",    filePrefix = "Pack_BlockyCraft",     assetFile = "Pack_BlockyCraft.asset",     themeAsset = "Theme_BlockyCraft.asset",    haloHex = "#FFD426", accentHex = "#D93B3B", cardBgHex = "#2B1D12" },
            new PackSpec { packId = "pack_ribbon_kawaii",   filePrefix = "Pack_RibbonKawaii",    assetFile = "Pack_RibbonKawaii.asset",    themeAsset = "Theme_RibbonKawaii.asset",   haloHex = "#FFD84D", accentHex = "#E63946", cardBgHex = "#52363A" },
        };

        [MenuItem("Catch The Fruit/UI/Setup Hero Pack Showcase (Packs Tab)")]
        public static void SetupHeroPackShowcase()
        {
            ConfigurePackSpriteImporters();

            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != MainScenePath && File.Exists(Path.GetFullPath(MainScenePath)))
            {
                scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
            }

            ShopUI shopUI = Object.FindFirstObjectByType<ShopUI>(FindObjectsInactive.Include);
            if (shopUI == null)
            {
                Debug.LogError("[HeroPackShowcaseBuilder] ShopUI not found in active scene!");
                return;
            }

            var shopSo = new SerializedObject(shopUI);
            GameObject packsSection = shopSo.FindProperty("packsSectionRoot").objectReferenceValue as GameObject;
            if (packsSection == null)
            {
                Debug.LogError("[HeroPackShowcaseBuilder] packsSectionRoot is not wired on ShopUI!");
                return;
            }

            var legacyObjs = new List<GameObject>();
            foreach (Transform child in packsSection.transform)
            {
                if (child.name == "HeroPackShowcase")
                {
                    Object.DestroyImmediate(child.gameObject);
                    continue;
                }
                legacyObjs.Add(child.gameObject);
                child.gameObject.SetActive(false);
            }

            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                "Assets/TextMesh Pro/Examples & Extras/Resources/Fonts & Materials/Anton SDF.asset");
            if (font == null)
                font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                    "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");

            Sprite starburstSp = AssetDatabase.LoadAssetAtPath<Sprite>($"{PacksSpritesDir}/HeroStarburst.png")
                ?? AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/RadialRing.png");
            Sprite stickerSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/UI_NeoSticker.png");
            Sprite[] defaultFruits = LoadDefaultFruitSprites();

            var rootGo = CreateUI("HeroPackShowcase", packsSection.transform);
            Stretch(rootGo.GetComponent<RectTransform>());
            var showcase = rootGo.AddComponent<HeroPackShowcase>();

            // Crisp Rotating Starburst Halo
            var starGo = CreateUI("StarburstHalo", rootGo.transform);
            var starRt = starGo.GetComponent<RectTransform>();
            starRt.anchoredPosition = new Vector2(0f, 80f);
            starRt.sizeDelta = new Vector2(760f, 760f);
            var starImg = starGo.AddComponent<Image>();
            starImg.sprite = starburstSp;
            starImg.preserveAspect = true;
            starImg.raycastTarget = false;
            starImg.color = new Color(0f, 0.94f, 1f, 0.85f);

            // Clean Header (NO debug counters, NO arrows on screen!)
            var kickerGo = CreateUI("DailyKickerText", rootGo.transform);
            var kickerRt = kickerGo.GetComponent<RectTransform>();
            kickerRt.anchoredPosition = new Vector2(0f, 670f);
            kickerRt.sizeDelta = new Vector2(460f, 40f);
            var kickerTmp = AddTMP(kickerGo, "TODAY'S DROP", 26, font, Hex("#FFD720"), TextAlignmentOptions.Center);

            var titleGo = CreateUI("PackTitleText", rootGo.transform);
            var titleRt = titleGo.GetComponent<RectTransform>();
            titleRt.anchoredPosition = new Vector2(0f, 610f);
            titleRt.sizeDelta = new Vector2(700f, 76f);
            var titleTmp = AddTMP(titleGo, "NEON STARTER", 56, font, Color.white, TextAlignmentOptions.Center);

            // 3 Clickable Fan-Out Preview Cards (BASKET | LOOPING FRUITS | BG)
            var fanCards = new HeroPackShowcase.ItemFanCard[3];
            for (int i = 0; i < 3; i++)
            {
                fanCards[i] = BuildFanCard($"FanCard_{i}", rootGo.transform, font, stickerSp, new Vector2(158f, 184f), clickable: true);
                fanCards[i].root.gameObject.SetActive(false);
            }

            // Hero Pack Pivot
            var heroGo = CreateUI("HeroPackPivot", rootGo.transform);
            var heroRt = heroGo.GetComponent<RectTransform>();
            heroRt.anchoredPosition = new Vector2(0f, 75f);
            heroRt.sizeDelta = new Vector2(410f, 564f);
            var heroTapBtn = heroGo.AddComponent<Button>();
            heroTapBtn.transition = Selectable.Transition.None;

            var hitImg = heroGo.AddComponent<Image>();
            hitImg.color = new Color(1f, 1f, 1f, 0.004f);

            var bodyGo = CreateUI("PackBody", heroGo.transform);
            Stretch(bodyGo.GetComponent<RectTransform>());
            var bodyImg = bodyGo.AddComponent<Image>();
            bodyImg.preserveAspect = true;
            bodyImg.raycastTarget = false;

            // Masked Shimmer Sweep
            var maskGo = CreateUI("ShimmerMask", heroGo.transform);
            Stretch(maskGo.GetComponent<RectTransform>());
            var maskImg = maskGo.AddComponent<Image>();
            maskImg.preserveAspect = true;
            maskImg.raycastTarget = false;
            var maskComp = maskGo.AddComponent<Mask>();
            maskComp.showMaskGraphic = false;

            var shimGo = CreateUI("ShimmerSweep", maskGo.transform);
            var shimRt = shimGo.GetComponent<RectTransform>();
            shimRt.sizeDelta = new Vector2(88f, 740f);
            shimRt.localRotation = Quaternion.Euler(0f, 0f, -22f);
            var shimImg = shimGo.AddComponent<Image>();
            shimImg.color = new Color(1f, 1f, 1f, 0.28f);
            shimImg.raycastTarget = false;

            var capGo = CreateUI("PackCap", heroGo.transform);
            var capRt = capGo.GetComponent<RectTransform>();
            Stretch(capRt);
            var capImg = capGo.AddComponent<Image>();
            capImg.preserveAspect = true;
            capImg.raycastTarget = false;

            // Save Badge stuck to Hero Pack top-right corner
            var badgeGo = CreateUI("PackBadge", heroGo.transform);
            var badgeRt = badgeGo.GetComponent<RectTransform>();
            badgeRt.anchoredPosition = new Vector2(158f, 224f);
            badgeRt.sizeDelta = new Vector2(198f, 56f);
            badgeRt.localRotation = Quaternion.Euler(0f, 0f, 9f);
            var badgeBg = badgeGo.AddComponent<Image>();
            badgeBg.sprite = stickerSp;
            badgeBg.color = Hex("#FF2E93");
            badgeBg.raycastTarget = false;
            var badgeTxtGo = CreateUI("BadgeText", badgeGo.transform);
            Stretch(badgeTxtGo.GetComponent<RectTransform>());
            var badgeTmp = AddTMP(badgeTxtGo, "SAVE -44%", 26, font, Color.white, TextAlignmentOptions.Center);

            // Tap hint
            var hintGo = CreateUI("TapHintText", rootGo.transform);
            var hintRt = hintGo.GetComponent<RectTransform>();
            hintRt.anchoredPosition = new Vector2(0f, -268f);
            hintRt.sizeDelta = new Vector2(480f, 48f);
            var hintTmp = AddTMP(hintGo, "TAP PACK TO PEEK!", 32, font, Hex("#FFF4DC"), TextAlignmentOptions.Center);

            // Sprouting Bottom Action Tray
            var trayGo = CreateUI("ActionTray", rootGo.transform);
            var trayRt = trayGo.GetComponent<RectTransform>();
            trayRt.anchoredPosition = new Vector2(0f, -350f);
            trayRt.sizeDelta = new Vector2(700f, 152f);
            var trayBg = trayGo.AddComponent<Image>();
            trayBg.sprite = stickerSp;
            trayBg.color = Hex("#18222E");
            var trayCg = trayGo.AddComponent<CanvasGroup>();

            var tryBtn = CreateStickerButton("TryAdBtn", trayGo.transform, "TRY 1 RUN", new Vector2(-192f, 0f), new Vector2(246f, 92f), Hex("#2EA8FF"), font, stickerSp, 32);
            var buyBtn = CreateStickerButton("BuyPackBtn", trayGo.transform, "$2.49", new Vector2(142f, -14f), new Vector2(350f, 88f), Hex("#1CC761"), font, stickerSp, 44);

            var anchorGo = CreateUI("AnchorPriceText", trayGo.transform);
            var anchorRt = anchorGo.GetComponent<RectTransform>();
            anchorRt.anchoredPosition = new Vector2(142f, 46f);
            anchorRt.sizeDelta = new Vector2(180f, 34f);
            var anchorTmp = AddTMP(anchorGo, "<s>$4.46</s>", 26, font, new Color(1f, 1f, 1f, 0.78f), TextAlignmentOptions.Center);
            anchorTmp.richText = true;

            // Zoom Preview Overlay (click any of the 3 fanned cards to inspect up close!)
            var zoomRoot = CreateUI("CardZoomOverlay", rootGo.transform);
            Stretch(zoomRoot.GetComponent<RectTransform>());
            var zoomBackdrop = zoomRoot.AddComponent<Image>();
            zoomBackdrop.color = new Color(0.04f, 0.05f, 0.09f, 0.84f);
            var zoomCloseBtn = zoomRoot.AddComponent<Button>();
            zoomCloseBtn.transition = Selectable.Transition.None;

            var zoomCardGo = CreateUI("ZoomCard", zoomRoot.transform);
            var zoomCardRt = zoomCardGo.GetComponent<RectTransform>();
            zoomCardRt.anchoredPosition = new Vector2(0f, 60f);
            zoomCardRt.sizeDelta = new Vector2(540f, 660f);
            var zoomBorderImg = zoomCardGo.AddComponent<Image>();
            zoomBorderImg.sprite = stickerSp;
            zoomBorderImg.color = Hex("#FF2E93");
            zoomBorderImg.raycastTarget = false;

            var zoomInnerGo = CreateUI("InnerBg", zoomCardGo.transform);
            var zoomInnerRt = zoomInnerGo.GetComponent<RectTransform>();
            Stretch(zoomInnerRt);
            zoomInnerRt.offsetMin = new Vector2(14f, 14f);
            zoomInnerRt.offsetMax = new Vector2(-14f, -14f);
            var zoomBgImg = zoomInnerGo.AddComponent<Image>();
            zoomBgImg.color = Hex("#140E2A");
            zoomBgImg.raycastTarget = false;

            var zoomIconGo = CreateUI("Icon", zoomInnerGo.transform);
            var zoomIconRt = zoomIconGo.GetComponent<RectTransform>();
            zoomIconRt.anchoredPosition = new Vector2(0f, 38f);
            zoomIconRt.sizeDelta = new Vector2(430f, 470f);
            var zoomIconImg = zoomIconGo.AddComponent<Image>();
            zoomIconImg.preserveAspect = true;
            zoomIconImg.raycastTarget = false;

            var zoomTitleGo = CreateUI("Title", zoomInnerGo.transform);
            var zoomTitleRt = zoomTitleGo.GetComponent<RectTransform>();
            zoomTitleRt.anchoredPosition = new Vector2(0f, -245f);
            zoomTitleRt.sizeDelta = new Vector2(460f, 62f);
            var zoomTitleTmp = AddTMP(zoomTitleGo, "ITEM", 40, font, Color.white, TextAlignmentOptions.Center);

            zoomRoot.SetActive(false);

            // Tear-Open Celebration Overlay
            var tearRoot = CreateUI("TearOpenOverlay", rootGo.transform);
            Stretch(tearRoot.GetComponent<RectTransform>());
            var tearBg = tearRoot.AddComponent<Image>();
            tearBg.color = new Color(0.05f, 0.06f, 0.10f, 0.90f);
            var tearCloseBtn = tearRoot.AddComponent<Button>();
            tearCloseBtn.transition = Selectable.Transition.None;

            var tearStarGo = CreateUI("TearStarburst", tearRoot.transform);
            var tearStarRt = tearStarGo.GetComponent<RectTransform>();
            tearStarRt.sizeDelta = new Vector2(880f, 880f);
            var tearStarImg = tearStarGo.AddComponent<Image>();
            tearStarImg.sprite = starburstSp;
            tearStarImg.preserveAspect = true;
            tearStarImg.raycastTarget = false;

            var tearPivotGo = CreateUI("TearPackPivot", tearRoot.transform);
            var tearPivotRt = tearPivotGo.GetComponent<RectTransform>();
            tearPivotRt.sizeDelta = new Vector2(360f, 495f);

            var tearBodyGo = CreateUI("TearBody", tearPivotGo.transform);
            Stretch(tearBodyGo.GetComponent<RectTransform>());
            var tearBodyImg = tearBodyGo.AddComponent<Image>();
            tearBodyImg.preserveAspect = true;
            tearBodyImg.raycastTarget = false;

            var tearCapGo = CreateUI("TearCap", tearPivotGo.transform);
            var tearCapRt = tearCapGo.GetComponent<RectTransform>();
            Stretch(tearCapRt);
            var tearCapImg = tearCapGo.AddComponent<Image>();
            tearCapImg.preserveAspect = true;
            tearCapImg.raycastTarget = false;

            var tearRewardCards = new HeroPackShowcase.ItemFanCard[3];
            for (int i = 0; i < 3; i++)
            {
                tearRewardCards[i] = BuildFanCard($"TearReward_{i}", tearRoot.transform, font, stickerSp, new Vector2(160f, 188f), clickable: false);
            }

            var tearTitleGo = CreateUI("TearTitleText", tearRoot.transform);
            var tearTitleRt = tearTitleGo.GetComponent<RectTransform>();
            tearTitleRt.anchoredPosition = new Vector2(0f, 480f);
            tearTitleRt.sizeDelta = new Vector2(720f, 84f);
            var tearTitleTmp = AddTMP(tearTitleGo, "OPENED!", 60, font, Hex("#FFD720"), TextAlignmentOptions.Center);

            tearRoot.SetActive(false);

            // Wire SerializedObject
            var so = new SerializedObject(showcase);
            so.FindProperty("allowKeyboardDebugNav").boolValue = true;
            SerializedProperty entriesProp = so.FindProperty("packEntries");
            entriesProp.ClearArray();
            for (int i = 0; i < Specs.Length; i++)
            {
                var sp = Specs[i];
                entriesProp.InsertArrayElementAtIndex(i);
                var elem = entriesProp.GetArrayElementAtIndex(i);
                elem.FindPropertyRelative("packId").stringValue = sp.packId;
                elem.FindPropertyRelative("pack").objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<ThemePackDefinition>($"{PacksAssetsDir}/{sp.assetFile}");
                elem.FindPropertyRelative("bodySprite").objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<Sprite>($"{PacksSpritesDir}/{sp.filePrefix}_Body.png");
                elem.FindPropertyRelative("capSprite").objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<Sprite>($"{PacksSpritesDir}/{sp.filePrefix}_Cap.png");
                elem.FindPropertyRelative("haloColor").colorValue = Hex(sp.haloHex);
                elem.FindPropertyRelative("accentColor").colorValue = Hex(sp.accentHex);
                elem.FindPropertyRelative("cardBgColor").colorValue = Hex(sp.cardBgHex);

                WireArray(elem.FindPropertyRelative("fruitCycleSprites"), CollectThemeFruitSprites(sp.themeAsset, defaultFruits));
            }

            so.FindProperty("stageRoot").objectReferenceValue = rootGo.GetComponent<RectTransform>();
            so.FindProperty("starburstRect").objectReferenceValue = starRt;
            so.FindProperty("starburstImage").objectReferenceValue = starImg;
            so.FindProperty("heroPackPivot").objectReferenceValue = heroRt;
            so.FindProperty("packBodyImage").objectReferenceValue = bodyImg;
            so.FindProperty("packCapImage").objectReferenceValue = capImg;
            so.FindProperty("packCapRect").objectReferenceValue = capRt;
            so.FindProperty("shimmerMaskImage").objectReferenceValue = maskImg;
            so.FindProperty("shimmerOverlay").objectReferenceValue = shimImg;
            so.FindProperty("packTapButton").objectReferenceValue = heroTapBtn;

            so.FindProperty("dailyKickerText").objectReferenceValue = kickerTmp;
            so.FindProperty("packTitleText").objectReferenceValue = titleTmp;
            so.FindProperty("packBadgeText").objectReferenceValue = badgeTmp;
            so.FindProperty("packBadgeRoot").objectReferenceValue = badgeGo;

            WireFanCards(so.FindProperty("fanCards"), fanCards);

            so.FindProperty("zoomOverlayRoot").objectReferenceValue = zoomRoot;
            so.FindProperty("zoomCardRect").objectReferenceValue = zoomCardRt;
            so.FindProperty("zoomBorder").objectReferenceValue = zoomBorderImg;
            so.FindProperty("zoomBg").objectReferenceValue = zoomBgImg;
            so.FindProperty("zoomIcon").objectReferenceValue = zoomIconImg;
            so.FindProperty("zoomTitleText").objectReferenceValue = zoomTitleTmp;
            so.FindProperty("zoomCloseButton").objectReferenceValue = zoomCloseBtn;

            so.FindProperty("actionTrayRect").objectReferenceValue = trayRt;
            so.FindProperty("actionTrayGroup").objectReferenceValue = trayCg;
            so.FindProperty("anchorPriceText").objectReferenceValue = anchorTmp;
            so.FindProperty("buyButton").objectReferenceValue = buyBtn;
            so.FindProperty("buyButtonBg").objectReferenceValue = buyBtn.GetComponent<Image>();
            so.FindProperty("buyButtonLabel").objectReferenceValue = buyBtn.GetComponentInChildren<TMP_Text>(true);
            so.FindProperty("tryAdButton").objectReferenceValue = tryBtn;
            so.FindProperty("tryAdLabel").objectReferenceValue = tryBtn.GetComponentInChildren<TMP_Text>(true);
            so.FindProperty("tapHintText").objectReferenceValue = hintTmp;

            so.FindProperty("tearOverlayRoot").objectReferenceValue = tearRoot;
            so.FindProperty("tearBackdrop").objectReferenceValue = tearBg;
            so.FindProperty("tearStarburstRect").objectReferenceValue = tearStarRt;
            so.FindProperty("tearStarburstImage").objectReferenceValue = tearStarImg;
            so.FindProperty("tearPackPivot").objectReferenceValue = tearPivotRt;
            so.FindProperty("tearBodyImage").objectReferenceValue = tearBodyImg;
            so.FindProperty("tearCapRect").objectReferenceValue = tearCapRt;
            so.FindProperty("tearCapImage").objectReferenceValue = tearCapImg;
            so.FindProperty("tearTitleText").objectReferenceValue = tearTitleTmp;
            so.FindProperty("tearCloseButton").objectReferenceValue = tearCloseBtn;
            WireFanCards(so.FindProperty("tearRewardCards"), tearRewardCards);

            WireArray(so.FindProperty("legacyObjectsToHide"), legacyObjs.ToArray());

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(showcase);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log("[HeroPackShowcaseBuilder] Rebuilt clean HeroPackShowcase (zero on-screen arrows, keyboard debug, clickable card zoom, alive tear celebration)!");
        }

        private static Sprite[] LoadDefaultFruitSprites()
        {
            string[] names = { "Apple.png", "Banana.png", "Orange.png", "Watermelon.png", "Strawberry.png", "GoldenStarfruit.png", "Bomb.png", "HeartPickup.png" };
            var list = new List<Sprite>();
            foreach (string n in names)
            {
                var sp = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Sprites/{n}");
                if (sp != null) list.Add(sp);
            }
            return list.ToArray();
        }

        private static Sprite[] CollectThemeFruitSprites(string themeAssetFile, Sprite[] fallback)
        {
            var theme = AssetDatabase.LoadAssetAtPath<ThemeDefinition>($"{ThemesDir}/{themeAssetFile}");
            if (theme == null) return fallback;
            var list = new List<Sprite>();
            AddIfNotNull(list, theme.appleSprite);
            AddIfNotNull(list, theme.bananaSprite);
            AddIfNotNull(list, theme.orangeSprite);
            AddIfNotNull(list, theme.watermelonSprite);
            AddIfNotNull(list, theme.strawberrySprite);
            AddIfNotNull(list, theme.goldenStarfruitSprite);
            AddIfNotNull(list, theme.bombSprite);
            AddIfNotNull(list, theme.heartPickupSprite);
            return list.Count > 0 ? list.ToArray() : fallback;
        }

        private static void AddIfNotNull(List<Sprite> list, Sprite s)
        {
            if (s != null) list.Add(s);
        }

        [MenuItem("Catch The Fruit/UI/Configure Pack Sprites Only")]
        public static void ConfigurePackSpriteImporters()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            string burstPath = $"{PacksSpritesDir}/HeroStarburst.png";
            var burstImp = AssetImporter.GetAtPath(burstPath) as TextureImporter;
            if (burstImp != null)
            {
                burstImp.textureType = TextureImporterType.Sprite;
                burstImp.spriteImportMode = SpriteImportMode.Single;
                burstImp.alphaIsTransparency = true;
                burstImp.mipmapEnabled = false;
                burstImp.SaveAndReimport();
            }

            foreach (var sp in Specs)
            {
                bool isPixel = sp.filePrefix.Contains("Pixel");
                foreach (string suffix in new[] { "Full", "Cap", "Body" })
                {
                    string path = $"{PacksSpritesDir}/{sp.filePrefix}_{suffix}.png";
                    var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (importer == null) continue;
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.alphaIsTransparency = true;
                    importer.mipmapEnabled = false;
                    importer.filterMode = isPixel ? FilterMode.Point : FilterMode.Bilinear;
                    importer.textureCompression = isPixel
                        ? TextureImporterCompression.Uncompressed
                        : TextureImporterCompression.CompressedHQ;
                    importer.SaveAndReimport();
                }
            }
        }

        private static HeroPackShowcase.ItemFanCard BuildFanCard(string name, Transform parent, TMP_FontAsset font, Sprite stickerSp, Vector2 size, bool clickable)
        {
            var go = CreateUI(name, parent);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = size;
            var border = go.AddComponent<Image>();
            border.sprite = stickerSp;
            border.color = Hex("#FF2E93");
            border.raycastTarget = clickable;

            Button btn = null;
            if (clickable)
            {
                btn = go.AddComponent<Button>();
                btn.targetGraphic = border;
                btn.transition = Selectable.Transition.None;
            }

            var innerGo = CreateUI("InnerBg", go.transform);
            var innerRt = innerGo.GetComponent<RectTransform>();
            Stretch(innerRt);
            innerRt.offsetMin = new Vector2(7f, 7f);
            innerRt.offsetMax = new Vector2(-7f, -7f);
            var bg = innerGo.AddComponent<Image>();
            bg.color = Hex("#140E2A");
            bg.raycastTarget = false;

            var iconGo = CreateUI("Icon", innerGo.transform);
            var iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.anchoredPosition = new Vector2(0f, 16f);
            iconRt.sizeDelta = new Vector2(size.x - 30f, size.y - 62f);
            var icon = iconGo.AddComponent<Image>();
            icon.preserveAspect = true;
            icon.raycastTarget = false;

            var labelGo = CreateUI("TypeLabel", innerGo.transform);
            var labelRt = labelGo.GetComponent<RectTransform>();
            labelRt.anchoredPosition = new Vector2(0f, -size.y * 0.34f);
            labelRt.sizeDelta = new Vector2(size.x - 16f, 30f);
            var tmp = AddTMP(labelGo, "ITEM", 22, font, Color.white, TextAlignmentOptions.Center);

            return new HeroPackShowcase.ItemFanCard
            {
                root = rt,
                button = btn,
                bg = bg,
                border = border,
                icon = icon,
                typeLabel = tmp
            };
        }

        private static Button CreateStickerButton(string name, Transform parent, string label, Vector2 pos, Vector2 size, Color bgCol, TMP_FontAsset font, Sprite sp, float fontSize)
        {
            var go = CreateUI(name, parent);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.sprite = sp;
            img.color = bgCol;
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;

            var lblGo = CreateUI("Label", go.transform);
            Stretch(lblGo.GetComponent<RectTransform>());
            AddTMP(lblGo, label, fontSize, font, Color.white, TextAlignmentOptions.Center);
            return btn;
        }

        private static TMP_Text AddTMP(GameObject go, string text, float size, TMP_FontAsset font, Color col, TextAlignmentOptions align)
        {
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            if (font != null) tmp.font = font;
            tmp.color = col;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = Mathf.Max(14f, size * 0.55f);
            tmp.fontSizeMax = size;
            return tmp;
        }

        private static GameObject CreateUI(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void WireArray<T>(SerializedProperty prop, T[] items) where T : Object
        {
            prop.ClearArray();
            if (items == null) return;
            for (int i = 0; i < items.Length; i++)
            {
                prop.InsertArrayElementAtIndex(i);
                prop.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            }
        }

        private static void WireFanCards(SerializedProperty prop, HeroPackShowcase.ItemFanCard[] cards)
        {
            prop.ClearArray();
            for (int i = 0; i < cards.Length; i++)
            {
                prop.InsertArrayElementAtIndex(i);
                var elem = prop.GetArrayElementAtIndex(i);
                elem.FindPropertyRelative("root").objectReferenceValue = cards[i].root;
                elem.FindPropertyRelative("button").objectReferenceValue = cards[i].button;
                elem.FindPropertyRelative("bg").objectReferenceValue = cards[i].bg;
                elem.FindPropertyRelative("border").objectReferenceValue = cards[i].border;
                elem.FindPropertyRelative("icon").objectReferenceValue = cards[i].icon;
                elem.FindPropertyRelative("typeLabel").objectReferenceValue = cards[i].typeLabel;
            }
        }

        private static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.white;
        }
    }
}
