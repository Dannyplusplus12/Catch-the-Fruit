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
    /// Configures Gachapon Machine & Capsule sprites and installs the rebuilt Neo-Pop
    /// GachaponShowcase inside Shop -> GACHA tab in MainScene.
    /// - Enforces clean 90% opacity Shop backdrop & hides ThemeSwitcherRow inside Shop.
    /// - Adds FEATURED POOL strip (4 real thumbnails + rarity dots/borders) & POOL & ODDS button.
    /// - Builds solid dark RARE+ IN 10 pity bar with enlarged 10th star/capsule slot.
    /// - Adds rotating spotlight/sunburst stage behind the red Gacha machine dome.
    /// - Builds WCAG-contrasted arcade PULL • 500 button and removes legacy hint text.
    /// - Builds scrollable POOL & ODDS popup showing all pool items, % odds, and DUPE -> COINS note.
    /// </summary>
    public static class GachaponShowcaseBuilder
    {
        private const string GachaSpritesDir = "Assets/Sprites/UI/Gacha";
        private const string PacksSpritesDir = "Assets/Sprites/UI/Packs";
        private const string MainScenePath = "Assets/Scenes/MainScene.unity";

        private static readonly Color DarkCardBg = new Color(0.071f, 0.094f, 0.133f, 1f);     // #121822
        private static readonly Color DarkInnerBg = new Color(0.047f, 0.067f, 0.098f, 1f);    // #0C1118
        private static readonly Color InkDark = new Color(0.094f, 0.133f, 0.180f, 1f);        // #18222E
        private static readonly Color HardShadowCol = new Color(0.02f, 0.03f, 0.05f, 0.95f);
        private static readonly Color ArcadeGold = new Color(1.00f, 0.84f, 0.12f, 1f);        // #FFD720
        private static readonly Color ArcadeCyan = new Color(0.00f, 0.83f, 1.00f, 1f);        // #00D4FF
        private static readonly Color ArcadeGreen = new Color(0.11f, 0.78f, 0.38f, 1f);       // #1CC761
        private static readonly Color ArcadeRed = new Color(1.00f, 0.23f, 0.31f, 1f);         // #FF3B4E

        [MenuItem("Catch The Fruit/UI/Setup Gachapon Showcase (Gacha Tab)")]
        public static void SetupGachaponShowcase()
        {
            ConfigureSprites();

            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != MainScenePath && File.Exists(Path.GetFullPath(MainScenePath)))
            {
                scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
            }

            ShopUI shopUI = Object.FindFirstObjectByType<ShopUI>(FindObjectsInactive.Include);
            if (shopUI == null)
            {
                Debug.LogError("[GachaponShowcaseBuilder] ShopUI not found!");
                return;
            }

            var shopSo = new SerializedObject(shopUI);
            GameObject gachaRoot = shopSo.FindProperty("gachaSectionRoot").objectReferenceValue as GameObject;
            if (gachaRoot == null)
            {
                Debug.LogError("[GachaponShowcaseBuilder] gachaSectionRoot not wired on ShopUI!");
                return;
            }

            // 1. Enforce clean Shop backdrop (~90% opacity) & hide ThemeSwitcherRow in Shop
            GameObject shopModal = shopSo.FindProperty("shopModalPanel").objectReferenceValue as GameObject;
            if (shopModal != null)
            {
                var modalImg = shopModal.GetComponent<Image>();
                if (modalImg != null)
                {
                    Color c = modalImg.color;
                    c.a = 0.90f;
                    modalImg.color = c;
                }
                var te = shopModal.GetComponent<ThemeElement>();
                if (te != null)
                {
                    te.graphicAlphaOverride = 0.90f;
                    EditorUtility.SetDirty(te);
                }

                Transform switcherTf = shopModal.transform.Find("ShopSafeContent/ThemeSwitcherRow");
                if (switcherTf != null)
                {
                    switcherTf.gameObject.SetActive(false);
                    var switcherProp = shopSo.FindProperty("themeSwitcherRow");
                    if (switcherProp != null) switcherProp.objectReferenceValue = switcherTf.gameObject;
                }

                Transform mainMenuTf = shopModal.transform.root.Find("MainMenuPanel");
                if (mainMenuTf != null)
                {
                    var mmProp = shopSo.FindProperty("mainMenuPanelToHide");
                    if (mmProp != null) mmProp.objectReferenceValue = mainMenuTf.gameObject;
                }

                Transform stripsDim = shopModal.transform.Find("ShopSafeContent/ShopStripsDim");
                if (stripsDim != null)
                {
                    var dimImg = stripsDim.GetComponent<Image>();
                    if (dimImg != null)
                    {
                        Color dc = dimImg.color;
                        dc.a = 0.65f;
                        dimImg.color = dc;
                    }
                }
            }
            shopSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(shopUI);

            // Reclaim vertical space freed by hiding ThemeSwitcherRow
            var gachaRt = gachaRoot.GetComponent<RectTransform>();
            if (gachaRt != null)
            {
                gachaRt.anchorMin = Vector2.zero;
                gachaRt.anchorMax = Vector2.one;
                gachaRt.offsetMin = new Vector2(28f, 28f);
                gachaRt.offsetMax = new Vector2(-28f, -244f);
            }

            var legacyObjs = new List<GameObject>();
            foreach (Transform c in gachaRoot.transform)
            {
                if (c.name == "GachaponShowcase")
                {
                    Object.DestroyImmediate(c.gameObject);
                    continue;
                }
                legacyObjs.Add(c.gameObject);
                c.gameObject.SetActive(false);
            }

            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                "Assets/TextMesh Pro/Examples & Extras/Resources/Fonts & Materials/Anton SDF.asset");
            if (font == null)
                font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                    "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");

            TMP_FontAsset oswaldFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                "Assets/TextMesh Pro/Resources/Fonts & Materials/Oswald Bold SDF.asset");
            if (oswaldFont == null) oswaldFont = font;

            Sprite stickerSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/UI_NeoSticker.png");
            Sprite frameSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/UI_NeoInkFrame.png");
            Sprite starburstSp = AssetDatabase.LoadAssetAtPath<Sprite>($"{PacksSpritesDir}/HeroStarburst.png");
            Sprite coinSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/CoinIcon.png");
            Sprite bodySp = AssetDatabase.LoadAssetAtPath<Sprite>($"{GachaSpritesDir}/Gacha_MachineBody.png");
            Sprite glassSp = AssetDatabase.LoadAssetAtPath<Sprite>($"{GachaSpritesDir}/Gacha_DomeGlass.png");
            Sprite knobSp = AssetDatabase.LoadAssetAtPath<Sprite>($"{GachaSpritesDir}/Gacha_Knob.png");

            Sprite cFull = LoadCap("Common", "Full"), cTop = LoadCap("Common", "Top"), cBot = LoadCap("Common", "Bot");
            Sprite rFull = LoadCap("Rare", "Full"),   rTop = LoadCap("Rare", "Top"),   rBot = LoadCap("Rare", "Bot");
            Sprite eFull = LoadCap("Epic", "Full"),   eTop = LoadCap("Epic", "Top"),   eBot = LoadCap("Epic", "Bot");
            Sprite jFull = LoadCap("Jackpot", "Full"),jTop = LoadCap("Jackpot", "Top"),jBot = LoadCap("Jackpot", "Bot");

            var rootGo = CreateUI("GachaponShowcase", gachaRoot.transform);
            Stretch(rootGo.GetComponent<RectTransform>());
            var showcase = rootGo.AddComponent<GachaponShowcase>();

            // -----------------------------------------------------------------
            // 1. FEATURED POOL Strip + POOL & ODDS Button (Top)
            // -----------------------------------------------------------------
            var featCard = CreateCard("FeaturedPoolCard", rootGo.transform, new Vector2(0f, 650f), new Vector2(944f, 250f), DarkCardBg, stickerSp, new Vector2(8f, -8f));
            AddBorderOutline(featCard.transform, frameSp, new Color(0.24f, 0.32f, 0.44f, 1f));

            var featTitle = CreateUI("Title", featCard.transform);
            var featTitleRt = featTitle.GetComponent<RectTransform>();
            featTitleRt.anchoredPosition = new Vector2(-240f, 84f);
            featTitleRt.sizeDelta = new Vector2(400f, 48f);
            AddTMP(featTitle, "FEATURED POOL", 34, font, ArcadeGold, TextAlignmentOptions.MidlineLeft);

            // Clear POOL & ODDS button replacing the tiny '?' button
            var ratesBtn = CreateStickerButton(
                "PoolOddsBtn",
                featCard.transform,
                "POOL & ODDS",
                new Vector2(326f, 84f),
                new Vector2(236f, 54f),
                ArcadeCyan,
                font,
                stickerSp,
                26,
                new Vector2(4f, -4f)
            );
            AddBorderOutline(ratesBtn.transform, frameSp, InkDark);

            // 4 real reward thumbnail tiles
            var featuredBindings = new GachaponShowcase.FeaturedTileBinding[4];
            float tileW = 208f, tileH = 148f, tileGap = 16f;
            float startX = -((tileW * 4f + tileGap * 3f) * 0.5f) + tileW * 0.5f;
            for (int i = 0; i < 4; i++)
            {
                float x = startX + i * (tileW + tileGap);
                var tileGo = CreateUI($"FeaturedTile_{i}", featCard.transform);
                var tileRt = tileGo.GetComponent<RectTransform>();
                tileRt.anchoredPosition = new Vector2(x, -26f);
                tileRt.sizeDelta = new Vector2(tileW, tileH);
                var tileBorder = tileGo.AddComponent<Image>();
                tileBorder.sprite = stickerSp;
                tileBorder.color = GachaponShowcase.RarityRareColor;

                var innerGo = CreateUI("Inner", tileGo.transform);
                var innerRt = innerGo.GetComponent<RectTransform>();
                Stretch(innerRt);
                innerRt.offsetMin = new Vector2(5f, 5f);
                innerRt.offsetMax = new Vector2(-5f, -5f);
                var innerImg = innerGo.AddComponent<Image>();
                innerImg.color = DarkInnerBg;
                innerImg.raycastTarget = false;

                var iconGo = CreateUI("Icon", innerGo.transform);
                var iconRt = iconGo.GetComponent<RectTransform>();
                iconRt.anchoredPosition = new Vector2(0f, 8f);
                iconRt.sizeDelta = new Vector2(126f, 88f);
                var iconImg = iconGo.AddComponent<Image>();
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;

                var rTextGo = CreateUI("RarityText", innerGo.transform);
                var rTextRt = rTextGo.GetComponent<RectTransform>();
                rTextRt.anchoredPosition = new Vector2(-24f, 54f);
                rTextRt.sizeDelta = new Vector2(120f, 24f);
                var rTmp = AddTMP(rTextGo, "RARE", 17, oswaldFont, GachaponShowcase.RarityRareColor, TextAlignmentOptions.MidlineLeft);

                var dotGo = CreateUI("RarityDot", innerGo.transform);
                var dotRt = dotGo.GetComponent<RectTransform>();
                dotRt.anchoredPosition = new Vector2(78f, 54f);
                dotRt.sizeDelta = new Vector2(18f, 18f);
                var dotImg = dotGo.AddComponent<Image>();
                dotImg.sprite = stickerSp;
                dotImg.color = GachaponShowcase.RarityRareColor;
                dotImg.raycastTarget = false;

                var nameGo = CreateUI("NameText", innerGo.transform);
                var nameRt = nameGo.GetComponent<RectTransform>();
                nameRt.anchoredPosition = new Vector2(0f, -49f);
                nameRt.sizeDelta = new Vector2(186f, 28f);
                var nameTmp = AddTMP(nameGo, "REWARD", 19, oswaldFont, Color.white, TextAlignmentOptions.Center);

                featuredBindings[i] = new GachaponShowcase.FeaturedTileBinding
                {
                    root = tileGo,
                    borderImage = tileBorder,
                    iconImage = iconImg,
                    rarityDot = dotImg,
                    nameText = nameTmp,
                    rarityText = rTmp
                };
            }

            // -----------------------------------------------------------------
            // 2. Solid Dark Pity Bar: RARE+ IN 10 (10th slot enlarged w/ star!)
            // -----------------------------------------------------------------
            var pityCard = CreateCard("PityBarCard", rootGo.transform, new Vector2(0f, 456f), new Vector2(944f, 94f), DarkCardBg, stickerSp, new Vector2(7f, -7f));
            AddBorderOutline(pityCard.transform, frameSp, ArcadeGold);

            var pityLabelGo = CreateUI("PityLabel", pityCard.transform);
            var pityLabelRt = pityLabelGo.GetComponent<RectTransform>();
            pityLabelRt.anchoredPosition = new Vector2(-318f, 0f);
            pityLabelRt.sizeDelta = new Vector2(260f, 54f);
            var pityLabelTmp = AddTMP(pityLabelGo, "RARE+ IN 10", 32, font, ArcadeGold, TextAlignmentOptions.MidlineLeft);

            var ledsRow = CreateUI("PityLeds", pityCard.transform);
            var ledsRt = ledsRow.GetComponent<RectTransform>();
            ledsRt.anchoredPosition = new Vector2(138f, 0f);
            ledsRt.sizeDelta = new Vector2(610f, 68f);
            var hlg = ledsRow.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 16f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            var pityLeds = new Image[10];
            Image pityFinalIcon = null;
            for (int i = 0; i < 10; i++)
            {
                bool isFinal = (i == 9);
                var lGo = CreateUI($"Led_{i}", ledsRow.transform);
                var lRt = lGo.GetComponent<RectTransform>();
                float sz = isFinal ? 58f : 32f;
                lRt.sizeDelta = new Vector2(sz, sz);
                var lLe = lGo.AddComponent<LayoutElement>();
                lLe.preferredWidth = sz;
                lLe.preferredHeight = sz;
                var lImg = lGo.AddComponent<Image>();
                lImg.sprite = stickerSp;
                lImg.color = isFinal ? new Color(1f, 0.84f, 0.12f, 0.92f) : new Color(1f, 1f, 1f, 0.20f);
                pityLeds[i] = lImg;

                if (isFinal)
                {
                    var starGo = CreateUI("FinalStarIcon", lGo.transform);
                    var starRt = starGo.GetComponent<RectTransform>();
                    starRt.sizeDelta = new Vector2(44f, 44f);
                    pityFinalIcon = starGo.AddComponent<Image>();
                    pityFinalIcon.sprite = jFull != null ? jFull : starburstSp;
                    pityFinalIcon.preserveAspect = true;
                    pityFinalIcon.color = Color.white;
                    pityFinalIcon.raycastTarget = false;
                }
            }

            // -----------------------------------------------------------------
            // 3. Stage Spotlight / Sunburst behind the red Gacha Machine
            // -----------------------------------------------------------------
            var stageSunGo = CreateUI("StageSunburst", rootGo.transform);
            var stageSunRt = stageSunGo.GetComponent<RectTransform>();
            stageSunRt.anchoredPosition = new Vector2(0f, 118f);
            stageSunRt.sizeDelta = new Vector2(780f, 780f);
            var stageSunImg = stageSunGo.AddComponent<Image>();
            stageSunImg.sprite = starburstSp;
            stageSunImg.preserveAspect = true;
            stageSunImg.color = new Color(1f, 0.86f, 0.24f, 0.20f);
            stageSunImg.raycastTarget = false;

            // Machine Pivot (Body -> Dome Capsules -> Dome Glass -> Rotary Knob)
            var machineGo = CreateUI("MachinePivot", rootGo.transform);
            var machineRt = machineGo.GetComponent<RectTransform>();
            machineRt.anchoredPosition = new Vector2(0f, -12f);
            machineRt.sizeDelta = new Vector2(586f, 782f);

            var bodyGo = CreateUI("MachineBody", machineGo.transform);
            Stretch(bodyGo.GetComponent<RectTransform>());
            var bodyImg = bodyGo.AddComponent<Image>();
            bodyImg.sprite = bodySp;
            bodyImg.preserveAspect = true;
            bodyImg.raycastTarget = false;

            // 7 colorful capsules nestled inside the dome
            Vector2[] capPositions =
            {
                new Vector2(-106f, 119f),
                new Vector2(  -8f, 129f),
                new Vector2(  99f, 113f),
                new Vector2( -62f, 190f),
                new Vector2(  42f, 197f),
                new Vector2( -99f, 234f),
                new Vector2(  20f, 252f),
            };
            Sprite[] capPool = { cFull, rFull, eFull, jFull, cFull, rFull, eFull };
            var domeCaps = new RectTransform[capPositions.Length];
            for (int i = 0; i < capPositions.Length; i++)
            {
                var cGo = CreateUI($"DomeCapsule_{i}", machineGo.transform);
                var cRt = cGo.GetComponent<RectTransform>();
                cRt.anchoredPosition = capPositions[i];
                cRt.sizeDelta = new Vector2(104f, 104f);
                var cImg = cGo.AddComponent<Image>();
                cImg.sprite = capPool[i];
                cImg.preserveAspect = true;
                cImg.raycastTarget = false;
                domeCaps[i] = cRt;
            }

            // Glass Specular Streaks Over Capsules
            var glassGo = CreateUI("DomeGlass", machineGo.transform);
            Stretch(glassGo.GetComponent<RectTransform>());
            var glassImg = glassGo.AddComponent<Image>();
            glassImg.sprite = glassSp;
            glassImg.preserveAspect = true;
            glassImg.raycastTarget = false;

            // Rotary Gold Knob (clickable + breathes/wobbles via GachaponShowcase.Update)
            var knobGo = CreateUI("RotaryKnob", machineGo.transform);
            var knobRt = knobGo.GetComponent<RectTransform>();
            knobRt.anchoredPosition = new Vector2(0f, -125f);
            knobRt.sizeDelta = new Vector2(152f, 152f);
            var knobImg = knobGo.AddComponent<Image>();
            knobImg.sprite = knobSp;
            knobImg.preserveAspect = true;
            var knobBtn = knobGo.AddComponent<Button>();
            knobBtn.targetGraphic = knobImg;

            // Dropping Capsule
            var dropGo = CreateUI("DropCapsule", rootGo.transform);
            var dropRt = dropGo.GetComponent<RectTransform>();
            dropRt.sizeDelta = new Vector2(150f, 150f);
            var dropImg = dropGo.AddComponent<Image>();
            dropImg.preserveAspect = true;
            dropImg.raycastTarget = false;
            dropGo.SetActive(false);

            // -----------------------------------------------------------------
            // 4. Arcade PULL • 500 Button (WCAG auto-contrast, NO hint text!)
            // -----------------------------------------------------------------
            var pullGo = CreateCard("PullButton", rootGo.transform, new Vector2(0f, -504f), new Vector2(540f, 126f), ArcadeGreen, stickerSp, new Vector2(8f, -8f));
            AddBorderOutline(pullGo.transform, frameSp, InkDark);
            var pullImg = pullGo.GetComponent<Image>();
            var pullBtn = pullGo.AddComponent<Button>();
            pullBtn.targetGraphic = pullImg;

            var pullCoinGo = CreateUI("CoinIcon", pullGo.transform);
            var pullCoinRt = pullCoinGo.GetComponent<RectTransform>();
            pullCoinRt.anchoredPosition = new Vector2(-180f, 0f);
            pullCoinRt.sizeDelta = new Vector2(62f, 62f);
            var pullCoinImg = pullCoinGo.AddComponent<Image>();
            pullCoinImg.sprite = coinSp;
            pullCoinImg.preserveAspect = true;
            pullCoinImg.raycastTarget = false;

            var pullLblGo = CreateUI("CostText", pullGo.transform);
            var pullLblRt = pullLblGo.GetComponent<RectTransform>();
            pullLblRt.anchoredPosition = new Vector2(36f, 0f);
            pullLblRt.sizeDelta = new Vector2(340f, 80f);
            Color pullTextCol = ThemeManager.GetReadableTextColor(ArcadeGreen, InkDark, Color.white);
            var pullCostTmp = AddTMP(pullLblGo, "PULL • 500", 54, font, pullTextCol, TextAlignmentOptions.Center);

            // Toast text
            var toastGo = CreateUI("ToastText", rootGo.transform);
            toastGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -615f);
            toastGo.GetComponent<RectTransform>().sizeDelta = new Vector2(560f, 52f);
            var toastTmp = AddTMP(toastGo, "", 32, font, ArcadeGold, TextAlignmentOptions.Center);
            toastGo.SetActive(false);

            // -----------------------------------------------------------------
            // 5. POOL & ODDS Popup (Full item pool, % rates, DUPE -> COINS)
            // -----------------------------------------------------------------
            var ratesPanel = CreateUI("RatesPanel", rootGo.transform);
            Stretch(ratesPanel.GetComponent<RectTransform>());
            var ratesDim = ratesPanel.AddComponent<Image>();
            ratesDim.color = new Color(0.03f, 0.04f, 0.08f, 0.90f);
            var ratesCloseBtn = ratesPanel.AddComponent<Button>();
            ratesCloseBtn.transition = Selectable.Transition.None;

            var ratesCard = CreateCard("RatesCard", ratesPanel.transform, Vector2.zero, new Vector2(920f, 1180f), DarkCardBg, stickerSp, new Vector2(10f, -10f));
            AddBorderOutline(ratesCard.transform, frameSp, ArcadeGold);
            // Swallow clicks inside the card so only backdrop or X closes
            var cardBlocker = ratesCard.GetComponent<Image>();
            cardBlocker.raycastTarget = true;

            var ratesTitle = CreateUI("Title", ratesCard.transform);
            ratesTitle.GetComponent<RectTransform>().anchoredPosition = new Vector2(-40f, 514f);
            ratesTitle.GetComponent<RectTransform>().sizeDelta = new Vector2(680f, 70f);
            AddTMP(ratesTitle, "POOL & ODDS", 48, font, ArcadeGold, TextAlignmentOptions.MidlineLeft);

            var ratesCardCloseBtn = CreateStickerButton("CloseBtn", ratesCard.transform, "X", new Vector2(394f, 514f), new Vector2(74f, 74f), ArcadeRed, font, stickerSp, 40, new Vector2(4f, -4f));
            AddBorderOutline(ratesCardCloseBtn.transform, frameSp, InkDark);

            // Rarity odds summary strip
            var oddsBar = CreateUI("OddsSummaryBar", ratesCard.transform);
            var oddsBarRt = oddsBar.GetComponent<RectTransform>();
            oddsBarRt.anchoredPosition = new Vector2(0f, 434f);
            oddsBarRt.sizeDelta = new Vector2(844f, 64f);
            var oddsBarImg = oddsBar.AddComponent<Image>();
            oddsBarImg.sprite = stickerSp;
            oddsBarImg.color = DarkInnerBg;
            oddsBarImg.raycastTarget = false;

            var ratesBody = CreateUI("Body", oddsBar.transform);
            Stretch(ratesBody.GetComponent<RectTransform>());
            ratesBody.GetComponent<RectTransform>().offsetMin = new Vector2(16f, 4f);
            ratesBody.GetComponent<RectTransform>().offsetMax = new Vector2(-16f, -4f);
            var ratesTmp = AddTMP(ratesBody, "COMMON 60%  •  RARE 28%  •  EPIC 10%  •  JACKPOT 2%", 25, oswaldFont, Color.white, TextAlignmentOptions.Center);
            ratesTmp.richText = true;

            // Pity + DUPE -> COINS note
            var dupeBar = CreateUI("DupeNoteBar", ratesCard.transform);
            var dupeBarRt = dupeBar.GetComponent<RectTransform>();
            dupeBarRt.anchoredPosition = new Vector2(0f, 366f);
            dupeBarRt.sizeDelta = new Vector2(844f, 48f);
            var dupeBarImg = dupeBar.AddComponent<Image>();
            dupeBarImg.sprite = stickerSp;
            dupeBarImg.color = new Color(0.11f, 0.16f, 0.24f, 1f);
            dupeBarImg.raycastTarget = false;

            var dupeTmpGo = CreateUI("Text", dupeBar.transform);
            Stretch(dupeTmpGo.GetComponent<RectTransform>());
            var ratesDupeTmp = AddTMP(dupeTmpGo, "PITY: RARE+ AT 10  •  DUPE → COINS (+200 / +350 / +450)", 22, oswaldFont, ArcadeGold, TextAlignmentOptions.Center);

            // Scrollable Pool List
            var scrollGo = CreateUI("PoolScroll", ratesCard.transform);
            var scrollRt = scrollGo.GetComponent<RectTransform>();
            scrollRt.anchoredPosition = new Vector2(0f, -106f);
            scrollRt.sizeDelta = new Vector2(844f, 846f);
            var scrollRect = scrollGo.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Elastic;
            scrollGo.AddComponent<RectMask2D>();

            var contentGo = CreateUI("Content", scrollGo.transform);
            var contentRt = contentGo.GetComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.anchoredPosition = Vector2.zero;
            contentRt.sizeDelta = new Vector2(0f, 0f);
            var vlg = contentGo.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 14f;
            vlg.padding = new RectOffset(4, 4, 4, 16);
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            var csf = contentGo.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scrollRect.content = contentRt;
            scrollRect.viewport = scrollRt;

            // Pool Entry Row Template (cloned per item at runtime)
            var tplGo = CreateUI("PoolEntryTemplate", contentGo.transform);
            var tplLe = tplGo.AddComponent<LayoutElement>();
            tplLe.preferredHeight = 112f;
            var tplBorder = tplGo.AddComponent<Image>();
            tplBorder.sprite = stickerSp;
            tplBorder.color = GachaponShowcase.RarityRareColor;

            var tplInner = CreateUI("Inner", tplGo.transform);
            var tplInnerRt = tplInner.GetComponent<RectTransform>();
            Stretch(tplInnerRt);
            tplInnerRt.offsetMin = new Vector2(5f, 5f);
            tplInnerRt.offsetMax = new Vector2(-5f, -5f);
            var tplInnerBg = tplInner.AddComponent<Image>();
            tplInnerBg.color = DarkInnerBg;
            tplInnerBg.raycastTarget = false;

            var tplThumb = CreateUI("Thumb", tplInner.transform);
            var tplThumbRt = tplThumb.GetComponent<RectTransform>();
            tplThumbRt.anchorMin = new Vector2(0f, 0.5f);
            tplThumbRt.anchorMax = new Vector2(0f, 0.5f);
            tplThumbRt.anchoredPosition = new Vector2(68f, 0f);
            tplThumbRt.sizeDelta = new Vector2(88f, 84f);
            var tplThumbImg = tplThumb.AddComponent<Image>();
            tplThumbImg.preserveAspect = true;
            tplThumbImg.raycastTarget = false;

            var tplName = CreateUI("Name", tplInner.transform);
            var tplNameRt = tplName.GetComponent<RectTransform>();
            tplNameRt.anchorMin = new Vector2(0f, 0.5f);
            tplNameRt.anchorMax = new Vector2(0f, 0.5f);
            tplNameRt.pivot = new Vector2(0f, 0.5f);
            tplNameRt.anchoredPosition = new Vector2(132f, 16f);
            tplNameRt.sizeDelta = new Vector2(460f, 40f);
            AddTMP(tplName, "ITEM NAME", 30, font, Color.white, TextAlignmentOptions.MidlineLeft);

            var tplType = CreateUI("TypeTag", tplInner.transform);
            var tplTypeRt = tplType.GetComponent<RectTransform>();
            tplTypeRt.anchorMin = new Vector2(0f, 0.5f);
            tplTypeRt.anchorMax = new Vector2(0f, 0.5f);
            tplTypeRt.pivot = new Vector2(0f, 0.5f);
            tplTypeRt.anchoredPosition = new Vector2(132f, -22f);
            tplTypeRt.sizeDelta = new Vector2(460f, 30f);
            AddTMP(tplType, "BASKET", 22, oswaldFont, new Color(0.75f, 0.82f, 0.92f, 1f), TextAlignmentOptions.MidlineLeft);

            var tplBadge = CreateUI("RarityBadge", tplInner.transform);
            var tplBadgeRt = tplBadge.GetComponent<RectTransform>();
            tplBadgeRt.anchorMin = new Vector2(1f, 0.5f);
            tplBadgeRt.anchorMax = new Vector2(1f, 0.5f);
            tplBadgeRt.pivot = new Vector2(1f, 0.5f);
            tplBadgeRt.anchoredPosition = new Vector2(-20f, 0f);
            tplBadgeRt.sizeDelta = new Vector2(180f, 52f);
            var tplBadgeBg = tplBadge.AddComponent<Image>();
            tplBadgeBg.sprite = stickerSp;
            tplBadgeBg.color = GachaponShowcase.RarityRareColor;
            tplBadgeBg.raycastTarget = false;

            var tplBadgeTxt = CreateUI("Text", tplBadge.transform);
            Stretch(tplBadgeTxt.GetComponent<RectTransform>());
            AddTMP(tplBadgeTxt, "RARE", 24, font, InkDark, TextAlignmentOptions.Center);

            tplGo.SetActive(false);
            ratesPanel.SetActive(false);

            // -----------------------------------------------------------------
            // 6. Reveal Overlay (Capsule splits open!)
            // -----------------------------------------------------------------
            var revRoot = CreateUI("CapsuleRevealOverlay", rootGo.transform);
            Stretch(revRoot.GetComponent<RectTransform>());
            var revDim = revRoot.AddComponent<Image>();
            revDim.color = new Color(0.04f, 0.05f, 0.09f, 0.92f);
            var revCloseBtn = revRoot.AddComponent<Button>();
            revCloseBtn.transition = Selectable.Transition.None;

            var revStar = CreateUI("RevealStarburst", revRoot.transform);
            var revStarRt = revStar.GetComponent<RectTransform>();
            revStarRt.sizeDelta = new Vector2(860f, 860f);
            var revStarImg = revStar.AddComponent<Image>();
            revStarImg.sprite = starburstSp;
            revStarImg.preserveAspect = true;
            revStarImg.raycastTarget = false;

            var revCapPivot = CreateUI("RevealCapsulePivot", revRoot.transform);
            var revCapPivotRt = revCapPivot.GetComponent<RectTransform>();
            revCapPivotRt.sizeDelta = new Vector2(260f, 260f);

            var revBot = CreateUI("BotHalf", revCapPivot.transform);
            var revBotRt = revBot.GetComponent<RectTransform>();
            Stretch(revBotRt);
            var revBotImg = revBot.AddComponent<Image>();
            revBotImg.preserveAspect = true;
            revBotImg.raycastTarget = false;

            var revTop = CreateUI("TopHalf", revCapPivot.transform);
            var revTopRt = revTop.GetComponent<RectTransform>();
            Stretch(revTopRt);
            var revTopImg = revTop.AddComponent<Image>();
            revTopImg.preserveAspect = true;
            revTopImg.raycastTarget = false;

            var rewCard = CreateUI("RewardCard", revRoot.transform);
            var rewCardRt = rewCard.GetComponent<RectTransform>();
            rewCardRt.anchoredPosition = new Vector2(0f, 95f);
            rewCardRt.sizeDelta = new Vector2(360f, 400f);
            var rewBorder = rewCard.AddComponent<Image>();
            rewBorder.sprite = stickerSp;
            rewBorder.color = ArcadeGold;
            rewBorder.raycastTarget = false;

            var rewInner = CreateUI("InnerBg", rewCard.transform);
            var rewInnerRt = rewInner.GetComponent<RectTransform>();
            Stretch(rewInnerRt);
            rewInnerRt.offsetMin = new Vector2(12f, 12f);
            rewInnerRt.offsetMax = new Vector2(-12f, -12f);
            var rewBg = rewInner.AddComponent<Image>();
            rewBg.color = new Color(0.078f, 0.055f, 0.165f, 1f);
            rewBg.raycastTarget = false;

            var rewIconGo = CreateUI("Icon", rewInner.transform);
            rewIconGo.GetComponent<RectTransform>().sizeDelta = new Vector2(260f, 280f);
            var rewIconImg = rewIconGo.AddComponent<Image>();
            rewIconImg.preserveAspect = true;
            rewIconImg.raycastTarget = false;

            var revTitleGo = CreateUI("Title", revRoot.transform);
            var revTitleRt = revTitleGo.GetComponent<RectTransform>();
            revTitleRt.anchoredPosition = new Vector2(0f, 400f);
            revTitleRt.sizeDelta = new Vector2(680f, 80f);
            var revTitleTmp = AddTMP(revTitleGo, "RARE!", 60, font, ArcadeGold, TextAlignmentOptions.Center);

            var revDetailGo = CreateUI("Detail", revRoot.transform);
            var revDetailRt = revDetailGo.GetComponent<RectTransform>();
            revDetailRt.anchoredPosition = new Vector2(0f, -200f);
            revDetailRt.sizeDelta = new Vector2(640f, 110f);
            var revDetailTmp = AddTMP(revDetailGo, "", 38, font, Color.white, TextAlignmentOptions.Center);

            var revEquipBtn = CreateStickerButton("EquipBtn", revRoot.transform, "EQUIP", new Vector2(0f, -340f), new Vector2(300f, 92f), ArcadeGreen, font, stickerSp, 42, new Vector2(6f, -6f));
            revRoot.SetActive(false);

            // -----------------------------------------------------------------
            // 7. Wire SerializedObject
            // -----------------------------------------------------------------
            var so = new SerializedObject(showcase);
            so.FindProperty("stageSunburstRect").objectReferenceValue = stageSunRt;
            so.FindProperty("machinePivot").objectReferenceValue = machineRt;
            so.FindProperty("knobRect").objectReferenceValue = knobRt;
            so.FindProperty("knobButton").objectReferenceValue = knobBtn;
            WireArray(so.FindProperty("domeCapsules"), domeCaps);
            so.FindProperty("dropCapsuleRect").objectReferenceValue = dropRt;
            so.FindProperty("dropCapsuleImage").objectReferenceValue = dropImg;

            var featProp = so.FindProperty("featuredTiles");
            featProp.ClearArray();
            for (int i = 0; i < featuredBindings.Length; i++)
            {
                featProp.InsertArrayElementAtIndex(i);
                var elem = featProp.GetArrayElementAtIndex(i);
                elem.FindPropertyRelative("root").objectReferenceValue = featuredBindings[i].root;
                elem.FindPropertyRelative("borderImage").objectReferenceValue = featuredBindings[i].borderImage;
                elem.FindPropertyRelative("iconImage").objectReferenceValue = featuredBindings[i].iconImage;
                elem.FindPropertyRelative("rarityDot").objectReferenceValue = featuredBindings[i].rarityDot;
                elem.FindPropertyRelative("nameText").objectReferenceValue = featuredBindings[i].nameText;
                elem.FindPropertyRelative("rarityText").objectReferenceValue = featuredBindings[i].rarityText;
            }

            WireArray(so.FindProperty("pityLeds"), pityLeds);
            so.FindProperty("pityFinalIcon").objectReferenceValue = pityFinalIcon;
            so.FindProperty("pityLabelText").objectReferenceValue = pityLabelTmp;

            so.FindProperty("pullButton").objectReferenceValue = pullBtn;
            so.FindProperty("pullButtonBg").objectReferenceValue = pullImg;
            so.FindProperty("pullCostText").objectReferenceValue = pullCostTmp;
            so.FindProperty("ratesButton").objectReferenceValue = ratesBtn;
            so.FindProperty("ratesPanel").objectReferenceValue = ratesPanel;
            so.FindProperty("ratesText").objectReferenceValue = ratesTmp;
            so.FindProperty("ratesDupeNoteText").objectReferenceValue = ratesDupeTmp;
            so.FindProperty("poolListContent").objectReferenceValue = contentRt;
            so.FindProperty("poolEntryTemplate").objectReferenceValue = tplGo;
            so.FindProperty("jackpotIconSprite").objectReferenceValue = coinSp;
            so.FindProperty("ratesCloseButton").objectReferenceValue = ratesCloseBtn;
            so.FindProperty("ratesCardCloseButton").objectReferenceValue = ratesCardCloseBtn;
            so.FindProperty("toastText").objectReferenceValue = toastTmp;

            WireCapSet(so.FindProperty("commonCapsule"),  cFull, cTop, cBot, GachaponShowcase.RarityCommonColor);
            WireCapSet(so.FindProperty("rareCapsule"),    rFull, rTop, rBot, GachaponShowcase.RarityRareColor);
            WireCapSet(so.FindProperty("epicCapsule"),    eFull, eTop, eBot, GachaponShowcase.RarityEpicColor);
            WireCapSet(so.FindProperty("jackpotCapsule"), jFull, jTop, jBot, GachaponShowcase.RarityJackpotColor);

            so.FindProperty("revealOverlay").objectReferenceValue = revRoot;
            so.FindProperty("revealStarburstRect").objectReferenceValue = revStarRt;
            so.FindProperty("revealStarburstImage").objectReferenceValue = revStarImg;
            so.FindProperty("revealCapsulePivot").objectReferenceValue = revCapPivotRt;
            so.FindProperty("revealTopRect").objectReferenceValue = revTopRt;
            so.FindProperty("revealTopImage").objectReferenceValue = revTopImg;
            so.FindProperty("revealBotRect").objectReferenceValue = revBotRt;
            so.FindProperty("revealBotImage").objectReferenceValue = revBotImg;
            so.FindProperty("revealRewardCard").objectReferenceValue = rewCardRt;
            so.FindProperty("revealRewardBorder").objectReferenceValue = rewBorder;
            so.FindProperty("revealRewardIcon").objectReferenceValue = rewIconImg;
            so.FindProperty("revealTitleText").objectReferenceValue = revTitleTmp;
            so.FindProperty("revealDetailText").objectReferenceValue = revDetailTmp;
            so.FindProperty("revealEquipButton").objectReferenceValue = revEquipBtn;
            so.FindProperty("revealCloseButton").objectReferenceValue = revCloseBtn;

            WireArray(so.FindProperty("legacyObjectsToHide"), legacyObjs.ToArray());

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(showcase);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log("[GachaponShowcaseBuilder] Rebuilt GachaponShowcase (Featured Pool, Pool & Odds, Solid Pity Bar, Stage Sunburst, PULL • 500, Clean Backdrop)!");
        }

        private static Sprite LoadCap(string rarity, string part)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>($"{GachaSpritesDir}/Capsule_{rarity}_{part}.png");
        }

        private static void ConfigureSprites()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach (string path in Directory.GetFiles(GachaSpritesDir, "*.png"))
            {
                string rel = path.Replace("\\", "/");
                var imp = AssetImporter.GetAtPath(rel) as TextureImporter;
                if (imp == null) continue;
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.alphaIsTransparency = true;
                imp.mipmapEnabled = false;
                imp.SaveAndReimport();
            }
        }

        private static void WireCapSet(SerializedProperty p, Sprite full, Sprite top, Sprite bot, Color glow)
        {
            p.FindPropertyRelative("fullSprite").objectReferenceValue = full;
            p.FindPropertyRelative("topSprite").objectReferenceValue = top;
            p.FindPropertyRelative("botSprite").objectReferenceValue = bot;
            p.FindPropertyRelative("glowColor").colorValue = glow;
        }

        private static GameObject CreateCard(string name, Transform parent, Vector2 pos, Vector2 size, Color bgCol, Sprite sp, Vector2 shadowDist)
        {
            var go = CreateUI(name, parent);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.sprite = sp;
            img.color = bgCol;
            var sh = go.AddComponent<Shadow>();
            sh.effectColor = HardShadowCol;
            sh.effectDistance = shadowDist;
            return go;
        }

        private static void AddBorderOutline(Transform parent, Sprite frameSp, Color col)
        {
            if (frameSp == null) return;
            var fGo = CreateUI("InkFrame", parent);
            Stretch(fGo.GetComponent<RectTransform>());
            var fImg = fGo.AddComponent<Image>();
            fImg.sprite = frameSp;
            fImg.type = Image.Type.Sliced;
            fImg.color = col;
            fImg.raycastTarget = false;
        }

        private static Button CreateStickerButton(string name, Transform parent, string label, Vector2 pos, Vector2 size, Color bgCol, TMP_FontAsset font, Sprite sp, float fontSize, Vector2 shadowDist)
        {
            var go = CreateCard(name, parent, pos, size, bgCol, sp, shadowDist);
            var img = go.GetComponent<Image>();
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;

            var lblGo = CreateUI("Label", go.transform);
            Stretch(lblGo.GetComponent<RectTransform>());
            Color txtCol = ThemeManager.GetReadableTextColor(bgCol, InkDark, Color.white);
            AddTMP(lblGo, label, fontSize, font, txtCol, TextAlignmentOptions.Center);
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
    }
}
