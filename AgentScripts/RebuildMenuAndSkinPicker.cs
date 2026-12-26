using System.Collections.Generic;
using CatchTheFruit;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class RebuildMenuAndSkinPicker
{
    private const string IconDir = "Assets/Sprites/UI/Icons";

    private static Sprite LoadAndConfigureIcon(string name)
    {
        string path = $"{IconDir}/{name}.png";
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null)
        {
            bool dirty = false;
            if (importer.textureType != TextureImporterType.Sprite) { importer.textureType = TextureImporterType.Sprite; dirty = true; }
            if (importer.spriteImportMode != SpriteImportMode.Single) { importer.spriteImportMode = SpriteImportMode.Single; dirty = true; }
            if (!importer.alphaIsTransparency) { importer.alphaIsTransparency = true; dirty = true; }
            if (importer.mipmapEnabled) { importer.mipmapEnabled = false; dirty = true; }
            if (dirty) importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static Color Hex(string hex)
    {
        if (ColorUtility.TryParseHtmlString(hex, out Color c)) return c;
        return Color.white;
    }

    private static GameObject CreateUIObject(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    private static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static void AddThemeElement(GameObject go, bool applyGraphic, ThemeColorRole role,
        bool applyShadow = false, ThemeColorRole shadowRole = ThemeColorRole.Shadow,
        bool applyOutline = false, ThemeColorRole outlineRole = ThemeColorRole.InkSecondary)
    {
        var te = go.GetComponent<ThemeElement>();
        if (te == null) te = go.AddComponent<ThemeElement>();
        te.applyToGraphic = applyGraphic;
        te.graphicRole = role;
        te.applyToShadow = applyShadow;
        te.shadowRole = shadowRole;
        te.applyToOutline = applyOutline;
        te.outlineRole = outlineRole;
    }

    private static GameObject CreateSticker(string name, Transform parent, Sprite fillSp, Sprite frameSp,
        Color fillCol, Color inkCol, Color shadowCol, Vector2 shadowOffset, float tiltDeg,
        ThemeColorRole? fillRole = null, ThemeColorRole? frameRole = null, ThemeColorRole? shadowRole = null)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Shadow));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.localRotation = Quaternion.Euler(0f, 0f, tiltDeg);

        var bg = go.GetComponent<Image>();
        bg.sprite = fillSp;
        bg.type = fillSp != null ? Image.Type.Sliced : Image.Type.Simple;
        bg.color = fillCol;
        bg.raycastTarget = false;

        var sh = go.GetComponent<Shadow>();
        sh.effectColor = shadowCol;
        sh.effectDistance = shadowOffset;

        if (fillRole.HasValue)
            AddThemeElement(go, true, fillRole.Value, shadowRole.HasValue, shadowRole ?? ThemeColorRole.Shadow);

        var frameGo = new GameObject("InkFrame", typeof(RectTransform), typeof(Image));
        frameGo.transform.SetParent(go.transform, false);
        StretchFull(frameGo.GetComponent<RectTransform>());
        var fImg = frameGo.GetComponent<Image>();
        fImg.sprite = frameSp;
        fImg.type = frameSp != null ? Image.Type.Sliced : Image.Type.Simple;
        fImg.color = inkCol;
        fImg.raycastTarget = false;
        if (frameRole.HasValue)
            AddThemeElement(frameGo, true, frameRole.Value);

        return go;
    }

    private static TextMeshProUGUI CreateTMP(string name, Transform parent, TMP_FontAsset font, Material mat,
        string content, float size, Color col, TextAlignmentOptions align)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var tmp = go.GetComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        if (mat != null) tmp.fontSharedMaterial = mat;
        tmp.text = content;
        tmp.fontSize = size;
        tmp.color = col;
        tmp.alignment = align;
        tmp.raycastTarget = false;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        return tmp;
    }

    private static Image CreateIconImage(string name, Transform parent, Sprite sp, Color col)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = sp;
        img.color = col;
        img.preserveAspect = true;
        img.raycastTarget = false;
        return img;
    }

    private static Button CreateIconCloseButton(string name, Transform parent, Sprite fillSp, Sprite frameSp, Sprite iconSp,
        Color bgCol, Color iconCol, Color inkCol, Color shadowCol, Vector2 size)
    {
        var go = CreateSticker(name, parent, fillSp, frameSp, bgCol, inkCol, shadowCol, new Vector2(4f, -4f), 0f);
        var rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = size;
        var bg = go.GetComponent<Image>();
        bg.raycastTarget = true;
        var btn = go.AddComponent<Button>();
        btn.targetGraphic = bg;

        var ic = CreateIconImage("Icon", go.transform, iconSp, iconCol);
        ic.rectTransform.anchorMin = new Vector2(0.22f, 0.22f);
        ic.rectTransform.anchorMax = new Vector2(0.78f, 0.78f);
        ic.rectTransform.offsetMin = Vector2.zero;
        ic.rectTransform.offsetMax = Vector2.zero;
        return btn;
    }

    private static Button CreateTabButton(string name, Transform parent, Sprite fillSp, Sprite frameSp,
        TMP_FontAsset font, Material mat, string label, Color bgCol, Color txtCol, Color inkCol, Color shadowCol)
    {
        var go = CreateSticker(name, parent, fillSp, frameSp, bgCol, inkCol, shadowCol, new Vector2(3f, -3f), 0f);
        var bg = go.GetComponent<Image>();
        bg.raycastTarget = true;
        var btn = go.AddComponent<Button>();
        btn.targetGraphic = bg;

        var tmp = CreateTMP("Label", go.transform, font, mat, label, 28f, txtCol, TextAlignmentOptions.Center);
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = 18f;
        tmp.fontSizeMax = 30f;
        StretchFull(tmp.rectTransform);
        return btn;
    }

    public static string Execute()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        Sprite iconPlay = LoadAndConfigureIcon("Icon_Play");
        Sprite iconChevron = LoadAndConfigureIcon("Icon_ChevronRight");
        Sprite iconArrowLeft = LoadAndConfigureIcon("Icon_ArrowLeft");
        Sprite iconCloseX = LoadAndConfigureIcon("Icon_CloseX");
        Sprite iconCheck = LoadAndConfigureIcon("Icon_Check");
        Sprite iconLock = LoadAndConfigureIcon("Icon_Lock");

        Sprite neoSticker = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/UI_NeoSticker.png");
        Sprite neoFrame = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/UI_NeoFrame.png");

        TMP_FontAsset antonFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/Anton SDF.asset");
        if (antonFont == null) antonFont = FindFont("Anton");
        TMP_FontAsset oswaldFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/Oswald SDF.asset");
        if (oswaldFont == null) oswaldFont = FindFont("Oswald");
        if (oswaldFont == null) oswaldFont = antonFont;

        Material antonMat = antonFont != null ? antonFont.material : null;
        Material oswaldMat = oswaldFont != null ? oswaldFont.material : null;

        var uiManager = Object.FindAnyObjectByType<UIManager>(FindObjectsInactive.Include);
        if (uiManager == null) return "ERROR: UIManager not found in scene.";

        var canvas = Object.FindAnyObjectByType<Canvas>(FindObjectsInactive.Include);
        if (canvas == null) return "ERROR: Canvas not found in scene.";

        Transform menuSafe = canvas.transform.Find("MainMenuPanel/SafeArea");
        if (menuSafe == null) menuSafe = canvas.transform.Find("MainMenuPanel");
        if (menuSafe == null) return "ERROR: MainMenuPanel/SafeArea not found.";

        ThemeManager tm = Object.FindAnyObjectByType<ThemeManager>(FindObjectsInactive.Include);
        ThemeDefinition theme = (tm != null && tm.PresetTheme != null) ? tm.PresetTheme :
            AssetDatabase.LoadAssetAtPath<ThemeDefinition>("Assets/Resources/Themes/Theme_BlockyCraft.asset");

        Color primaryBg = theme != null ? theme.primaryBgColor : Hex("#FFF4DC");
        Color inkCol = theme != null ? theme.inkAndSecondaryColor : Hex("#18222E");
        Color stripCol = theme != null ? theme.secondaryStripColor : Hex("#2EA8FF");
        Color accentCol = theme != null ? theme.accentColor : Hex("#FF3B4E");
        Color popYellow = theme != null ? theme.secondaryAccentColor : Hex("#FFD720");
        Color shadowCol = theme != null ? theme.shadowColor : inkCol;
        Color textOnPrimary = theme != null ? theme.textOnPrimaryColor : inkCol;
        Color textOnInk = theme != null ? theme.textOnInkColor : primaryBg;
        Color textOnAccent = theme != null ? theme.textOnAccentColor : Color.white;

        // Grab existing ModeCards/Deck references before replacing layout
        Transform oldDeck = menuSafe.Find("ModeSelectorDeck");
        if (oldDeck != null) Object.DestroyImmediate(oldDeck.gameObject);
        Transform oldDrawer = menuSafe.Find("SkinPickerDrawer");
        if (oldDrawer != null) Object.DestroyImmediate(oldDrawer.gameObject);

        // Adjust Title Logo & Hero Basket Showcase for crisp visual breathing room
        Transform titleTr = menuSafe.Find("TitleLogo");
        if (titleTr is RectTransform tRt)
        {
            tRt.anchorMin = new Vector2(0.5f, 0.835f);
            tRt.anchorMax = new Vector2(0.5f, 0.835f);
            tRt.anchoredPosition = Vector2.zero;
            tRt.localScale = Vector3.one * 0.94f;
        }

        Transform basketAnchorTr = menuSafe.Find("BasketMenuAnchor");
        if (basketAnchorTr is RectTransform baRt)
        {
            baRt.anchorMin = new Vector2(0.71f, 0.27f);
            baRt.anchorMax = new Vector2(0.71f, 0.27f);
            baRt.anchoredPosition = Vector2.zero;
        }

        // ------------------------------------------------------------------
        // 1. REBUILD MAIN MENU WITH TRUE VISUAL HIERARCHY
        // ------------------------------------------------------------------
        GameObject deckGo = CreateUIObject("ModeSelectorDeck", menuSafe);
        deckGo.AddComponent<CanvasGroup>();
        RectTransform modeDeckRt = deckGo.GetComponent<RectTransform>();
        modeDeckRt.anchorMin = new Vector2(0.5f, 0.44f);
        modeDeckRt.anchorMax = new Vector2(0.5f, 0.44f);
        modeDeckRt.pivot = new Vector2(0.5f, 0.5f);
        modeDeckRt.anchoredPosition = Vector2.zero;
        modeDeckRt.sizeDelta = new Vector2(960f, 740f);

        GameObject casualMainRoot = CreateUIObject("CasualMainActionList", modeDeckRt);
        StretchFull(casualMainRoot.GetComponent<RectTransform>());

        // A. HERO "PLAY" BUTTON — Dominant focal point, overlapping upper-left edge of basket!
        GameObject qpGo = CreateSticker("Btn_QuickPlay", casualMainRoot.transform, neoSticker, neoFrame,
            accentCol, inkCol, shadowCol, new Vector2(12f, -12f), -3.0f,
            ThemeColorRole.Accent, ThemeColorRole.InkSecondary, ThemeColorRole.Shadow);
        RectTransform qpRt = qpGo.GetComponent<RectTransform>();
        qpRt.anchoredPosition = new Vector2(-120f, 165f);
        qpRt.sizeDelta = new Vector2(560f, 180f);
        var qpBg = qpGo.GetComponent<Image>();
        qpBg.raycastTarget = true;
        var quickPlayBtn = qpGo.AddComponent<Button>();
        quickPlayBtn.targetGraphic = qpBg;

        var qpTitle = CreateTMP("Title", qpGo.transform, antonFont, antonMat, "PLAY", 104f, textOnAccent, TextAlignmentOptions.MidlineLeft);
        AddThemeElement(qpTitle.gameObject, true, ThemeColorRole.TextOnAccent);
        qpTitle.rectTransform.anchorMin = new Vector2(0.09f, 0.08f);
        qpTitle.rectTransform.anchorMax = new Vector2(0.76f, 0.92f);
        qpTitle.rectTransform.offsetMin = Vector2.zero;
        qpTitle.rectTransform.offsetMax = Vector2.zero;

        var qpIcon = CreateIconImage("PlayIcon", qpGo.transform, iconPlay, textOnAccent);
        AddThemeElement(qpIcon.gameObject, true, ThemeColorRole.TextOnAccent);
        qpIcon.rectTransform.anchorMin = new Vector2(0.72f, 0.22f);
        qpIcon.rectTransform.anchorMax = new Vector2(0.93f, 0.78f);
        qpIcon.rectTransform.offsetMin = Vector2.zero;
        qpIcon.rectTransform.offsetMax = Vector2.zero;

        // Offset corner sticker tag: "BEST 5578"
        GameObject bestTag = CreateSticker("BestScoreTag", qpGo.transform, neoSticker, neoFrame,
            popYellow, inkCol, shadowCol, new Vector2(4f, -4f), 7.5f,
            ThemeColorRole.SecondaryAccent, ThemeColorRole.InkSecondary, ThemeColorRole.Shadow);
        RectTransform btRt = bestTag.GetComponent<RectTransform>();
        btRt.anchorMin = new Vector2(1f, 1f);
        btRt.anchorMax = new Vector2(1f, 1f);
        btRt.pivot = new Vector2(0.78f, 0.42f);
        btRt.anchoredPosition = new Vector2(-10f, 6f);
        btRt.sizeDelta = new Vector2(210f, 56f);

        var quickPlayBestTmp = CreateTMP("BestText", bestTag.transform, oswaldFont, oswaldMat, "BEST 0", 30f, inkCol, TextAlignmentOptions.Center);
        quickPlayBestTmp.enableAutoSizing = true;
        quickPlayBestTmp.fontSizeMin = 18f;
        quickPlayBestTmp.fontSizeMax = 30f;
        StretchFull(quickPlayBestTmp.rectTransform);

        // B. COMPACT "MODES" BUTTON — directly under PLAY, noticeably smaller
        GameObject amGo = CreateSticker("Btn_AnotherMode", casualMainRoot.transform, neoSticker, neoFrame,
            primaryBg, inkCol, shadowCol, new Vector2(8f, -8f), 1.6f,
            ThemeColorRole.PrimaryBg, ThemeColorRole.InkSecondary, ThemeColorRole.Shadow);
        RectTransform amRt = amGo.GetComponent<RectTransform>();
        amRt.anchoredPosition = new Vector2(-215f, -4f);
        amRt.sizeDelta = new Vector2(340f, 94f);
        var amBg = amGo.GetComponent<Image>();
        amBg.raycastTarget = true;
        var anotherModeBtn = amGo.AddComponent<Button>();
        anotherModeBtn.targetGraphic = amBg;

        var amTitle = CreateTMP("Title", amGo.transform, antonFont, antonMat, "MODES", 50f, textOnPrimary, TextAlignmentOptions.MidlineLeft);
        AddThemeElement(amTitle.gameObject, true, ThemeColorRole.TextOnPrimary);
        amTitle.rectTransform.anchorMin = new Vector2(0.10f, 0.10f);
        amTitle.rectTransform.anchorMax = new Vector2(0.78f, 0.90f);
        amTitle.rectTransform.offsetMin = Vector2.zero;
        amTitle.rectTransform.offsetMax = Vector2.zero;

        var amIcon = CreateIconImage("ChevronIcon", amGo.transform, iconChevron, textOnPrimary);
        AddThemeElement(amIcon.gameObject, true, ThemeColorRole.TextOnPrimary);
        amIcon.rectTransform.anchorMin = new Vector2(0.78f, 0.24f);
        amIcon.rectTransform.anchorMax = new Vector2(0.93f, 0.76f);
        amIcon.rectTransform.offsetMin = Vector2.zero;
        amIcon.rectTransform.offsetMax = Vector2.zero;

        // C. ASYMMETRIC SECONDARY STICKERS (60-30-10 harmony, short tabs — NOT 5 equal bars!)
        // C1. UPGRADE (InkSecondary)
        GameObject upGo = CreateSticker("Btn_Upgrade", casualMainRoot.transform, neoSticker, neoFrame,
            inkCol, inkCol, shadowCol, new Vector2(7f, -7f), -2.4f,
            ThemeColorRole.InkSecondary, ThemeColorRole.InkSecondary, ThemeColorRole.Shadow);
        RectTransform upRt = upGo.GetComponent<RectTransform>();
        upRt.anchoredPosition = new Vector2(-288f, -124f);
        upRt.sizeDelta = new Vector2(228f, 88f);
        var upBg = upGo.GetComponent<Image>();
        upBg.raycastTarget = true;
        var upgradeMenuBtn = upGo.AddComponent<Button>();
        upgradeMenuBtn.targetGraphic = upBg;

        var upTitle = CreateTMP("Title", upGo.transform, antonFont, antonMat, "UPGRADE", 40f, textOnInk, TextAlignmentOptions.Center);
        AddThemeElement(upTitle.gameObject, true, ThemeColorRole.TextOnInk);
        upTitle.enableAutoSizing = true;
        upTitle.fontSizeMin = 24f;
        upTitle.fontSizeMax = 40f;
        StretchFull(upTitle.rectTransform);

        // C2. SKINS (SecondaryStrip)
        GameObject skGo = CreateSticker("Btn_ChangeSkin", casualMainRoot.transform, neoSticker, neoFrame,
            stripCol, inkCol, shadowCol, new Vector2(7f, -7f), 2.1f,
            ThemeColorRole.SecondaryStrip, ThemeColorRole.InkSecondary, ThemeColorRole.Shadow);
        RectTransform skRt = skGo.GetComponent<RectTransform>();
        skRt.anchoredPosition = new Vector2(-38f, -134f);
        skRt.sizeDelta = new Vector2(228f, 94f);
        var skBg = skGo.GetComponent<Image>();
        skBg.raycastTarget = true;
        var changeSkinMenuBtn = skGo.AddComponent<Button>();
        changeSkinMenuBtn.targetGraphic = skBg;

        var skTitle = CreateTMP("Title", skGo.transform, antonFont, antonMat, "SKINS", 40f, Color.white, TextAlignmentOptions.Center);
        skTitle.rectTransform.anchorMin = new Vector2(0.06f, 0.34f);
        skTitle.rectTransform.anchorMax = new Vector2(0.94f, 0.92f);
        skTitle.rectTransform.offsetMin = Vector2.zero;
        skTitle.rectTransform.offsetMax = Vector2.zero;

        var changeSkinSubTmp = CreateTMP("CurrentSkinText", skGo.transform, oswaldFont, oswaldMat,
            theme != null ? theme.shortTabLabel : "BLOCKY", 20f, inkCol, TextAlignmentOptions.Center);
        changeSkinSubTmp.enableAutoSizing = true;
        changeSkinSubTmp.fontSizeMin = 13f;
        changeSkinSubTmp.fontSizeMax = 21f;
        changeSkinSubTmp.rectTransform.anchorMin = new Vector2(0.06f, 0.06f);
        changeSkinSubTmp.rectTransform.anchorMax = new Vector2(0.94f, 0.38f);
        changeSkinSubTmp.rectTransform.offsetMin = Vector2.zero;
        changeSkinSubTmp.rectTransform.offsetMax = Vector2.zero;

        // C3. DAILY (Small stamp sticker with red '!' badge pinned at top-left corner)
        GameObject dailyGo = CreateSticker("Btn_DailyOrder", casualMainRoot.transform, neoSticker, neoFrame,
            popYellow, inkCol, shadowCol, new Vector2(6f, -6f), -4.2f,
            ThemeColorRole.SecondaryAccent, ThemeColorRole.InkSecondary, ThemeColorRole.Shadow);
        RectTransform dRt = dailyGo.GetComponent<RectTransform>();
        dRt.anchoredPosition = new Vector2(-288f, -242f);
        dRt.sizeDelta = new Vector2(214f, 96f);
        var dBg = dailyGo.GetComponent<Image>();
        dBg.raycastTarget = true;
        var dailyMenuBtn = dailyGo.AddComponent<Button>();
        dailyMenuBtn.targetGraphic = dBg;

        var dTitle = CreateTMP("Title", dailyGo.transform, antonFont, antonMat, "DAILY", 40f, inkCol, TextAlignmentOptions.Center);
        dTitle.rectTransform.anchorMin = new Vector2(0.08f, 0.34f);
        dTitle.rectTransform.anchorMax = new Vector2(0.92f, 0.90f);
        dTitle.rectTransform.offsetMin = Vector2.zero;
        dTitle.rectTransform.offsetMax = Vector2.zero;

        var dailyMenuSubTmp = CreateTMP("SubText", dailyGo.transform, oswaldFont, oswaldMat, "0/2 • +240", 22f, inkCol, TextAlignmentOptions.Center);
        dailyMenuSubTmp.enableAutoSizing = true;
        dailyMenuSubTmp.fontSizeMin = 14f;
        dailyMenuSubTmp.fontSizeMax = 22f;
        dailyMenuSubTmp.rectTransform.anchorMin = new Vector2(0.06f, 0.08f);
        dailyMenuSubTmp.rectTransform.anchorMax = new Vector2(0.94f, 0.38f);
        dailyMenuSubTmp.rectTransform.offsetMin = Vector2.zero;
        dailyMenuSubTmp.rectTransform.offsetMax = Vector2.zero;

        GameObject dailyBadgeGo = CreateSticker("DailyBadge", dailyGo.transform, neoSticker, neoFrame,
            Hex("#FF2038"), inkCol, shadowCol, new Vector2(3f, -3f), -8f);
        RectTransform dbRt = dailyBadgeGo.GetComponent<RectTransform>();
        dbRt.anchorMin = new Vector2(0f, 1f);
        dbRt.anchorMax = new Vector2(0f, 1f);
        dbRt.pivot = new Vector2(0.4f, 0.55f);
        dbRt.anchoredPosition = new Vector2(8f, -6f);
        dbRt.sizeDelta = new Vector2(48f, 48f);
        var dailyBadgeTmp = CreateTMP("BadgeText", dailyBadgeGo.transform, antonFont, antonMat, "!", 30f, Color.white, TextAlignmentOptions.Center);
        StretchFull(dailyBadgeTmp.rectTransform);

        // ---- OTHER MODES SUB-LIST (with crisp ArrowLeft sprite instead of Unicode ←) ----
        GameObject casualOtherRoot = CreateUIObject("CasualOtherModesList", modeDeckRt);
        StretchFull(casualOtherRoot.GetComponent<RectTransform>());
        casualOtherRoot.SetActive(false);

        GameObject bkGo = CreateSticker("Btn_BackToMain", casualOtherRoot.transform, neoSticker, neoFrame,
            inkCol, inkCol, shadowCol, new Vector2(6f, -6f), -2.5f,
            ThemeColorRole.InkSecondary, ThemeColorRole.InkSecondary, ThemeColorRole.Shadow);
        RectTransform bkRt = bkGo.GetComponent<RectTransform>();
        bkRt.anchoredPosition = new Vector2(-175f, 250f);
        bkRt.sizeDelta = new Vector2(230f, 82f);
        var bkBg = bkGo.GetComponent<Image>();
        bkBg.raycastTarget = true;
        var backFromModesBtn = bkGo.AddComponent<Button>();
        backFromModesBtn.targetGraphic = bkBg;

        var bkIcon = CreateIconImage("BackIcon", bkGo.transform, iconArrowLeft, textOnInk);
        AddThemeElement(bkIcon.gameObject, true, ThemeColorRole.TextOnInk);
        bkIcon.rectTransform.anchorMin = new Vector2(0.10f, 0.24f);
        bkIcon.rectTransform.anchorMax = new Vector2(0.30f, 0.76f);
        bkIcon.rectTransform.offsetMin = Vector2.zero;
        bkIcon.rectTransform.offsetMax = Vector2.zero;

        var bkTmp = CreateTMP("Label", bkGo.transform, antonFont, antonMat, "BACK", 38f, textOnInk, TextAlignmentOptions.MidlineLeft);
        AddThemeElement(bkTmp.gameObject, true, ThemeColorRole.TextOnInk);
        bkTmp.rectTransform.anchorMin = new Vector2(0.34f, 0.08f);
        bkTmp.rectTransform.anchorMax = new Vector2(0.92f, 0.92f);
        bkTmp.rectTransform.offsetMin = Vector2.zero;
        bkTmp.rectTransform.offsetMax = Vector2.zero;

        var otherHeaderTmp = CreateTMP("OtherModesHeader", casualOtherRoot.transform, antonFont, antonMat, "MODES", 46f, inkCol, TextAlignmentOptions.MidlineLeft);
        otherHeaderTmp.rectTransform.anchorMin = new Vector2(0.50f, 0.79f);
        otherHeaderTmp.rectTransform.anchorMax = new Vector2(0.96f, 0.91f);
        otherHeaderTmp.rectTransform.offsetMin = Vector2.zero;
        otherHeaderTmp.rectTransform.offsetMax = Vector2.zero;

        var modeBindings = new List<UIManager.ModeCardBinding>(3);
        Button timedCardBtn = null;
        TextMeshProUGUI timedCardSub = null;
        var otherSpecs = new (GameMode mode, string name, float y, float tilt, bool hasBadge, string badgeLabel)[]
        {
            (GameMode.Timed30s, "ModeCard_Timed30s", 110f, -1.6f, false, string.Empty),
            (GameMode.Hardcore, "ModeCard_Hardcore", -46f,  1.5f, true,  "2x COINS"),
            (GameMode.Craving,  "ModeCard_Craving", -202f, -1.4f, false, string.Empty)
        };

        for (int i = 0; i < otherSpecs.Length; i++)
        {
            var spec = otherSpecs[i];
            GameObject cardGo = CreateSticker(spec.name, casualOtherRoot.transform, neoSticker, neoFrame,
                spec.mode == GameMode.Hardcore ? accentCol : primaryBg,
                inkCol, shadowCol, new Vector2(9f, -9f), spec.tilt);
            RectTransform cRt = cardGo.GetComponent<RectTransform>();
            cRt.anchoredPosition = new Vector2(-10f, spec.y);
            cRt.sizeDelta = new Vector2(560f, 130f);

            var bgImg = cardGo.GetComponent<Image>();
            bgImg.raycastTarget = true;
            var frameImg = cardGo.transform.Find("InkFrame")?.GetComponent<Image>();
            var btn = cardGo.AddComponent<Button>();
            btn.targetGraphic = bgImg;

            Color tCol = spec.mode == GameMode.Hardcore ? Color.white : textOnPrimary;
            var titleTmp = CreateTMP("Title", cardGo.transform, antonFont, antonMat, GameModeInfo.GetShortCardTitle(spec.mode), 50f, tCol, TextAlignmentOptions.MidlineLeft);
            titleTmp.rectTransform.anchorMin = new Vector2(0.06f, 0.42f);
            titleTmp.rectTransform.anchorMax = new Vector2(0.72f, 0.92f);
            titleTmp.rectTransform.offsetMin = Vector2.zero;
            titleTmp.rectTransform.offsetMax = Vector2.zero;

            var subTmp = CreateTMP("SubText", cardGo.transform, oswaldFont, oswaldMat, "BEST 0", 24f, tCol, TextAlignmentOptions.MidlineLeft);
            subTmp.rectTransform.anchorMin = new Vector2(0.06f, 0.10f);
            subTmp.rectTransform.anchorMax = new Vector2(0.86f, 0.44f);
            subTmp.rectTransform.offsetMin = Vector2.zero;
            subTmp.rectTransform.offsetMax = Vector2.zero;

            GameObject badgeRoot = null;
            TextMeshProUGUI badgeTmp = null;
            if (spec.hasBadge)
            {
                badgeRoot = CreateSticker("ModeBadge", cardGo.transform, neoSticker, neoFrame, popYellow, inkCol, shadowCol, new Vector2(4f, -4f), 4f);
                RectTransform bRt = badgeRoot.GetComponent<RectTransform>();
                bRt.anchorMin = new Vector2(1f, 0.5f);
                bRt.anchorMax = new Vector2(1f, 0.5f);
                bRt.pivot = new Vector2(1f, 0.5f);
                bRt.anchoredPosition = new Vector2(-18f, 16f);
                bRt.sizeDelta = new Vector2(150f, 44f);
                badgeTmp = CreateTMP("BadgeText", badgeRoot.transform, antonFont, antonMat, spec.badgeLabel, 24f, inkCol, TextAlignmentOptions.Center);
                StretchFull(badgeTmp.rectTransform);
            }

            if (spec.mode == GameMode.Timed30s) { timedCardBtn = btn; timedCardSub = subTmp; }
            modeBindings.Add(new UIManager.ModeCardBinding
            {
                mode = spec.mode, button = btn, cardRect = cRt, backgroundImage = bgImg,
                frameImage = frameImg, titleText = titleTmp, subText = subTmp, badgeRoot = badgeRoot, badgeText = badgeTmp
            });
        }

        // ------------------------------------------------------------------
        // 2. REBUILD COMPACT BOTTOM-SHEET SKIN PICKER (40% height, Live Preview)
        // ------------------------------------------------------------------
        GameObject drawerGo = CreateSticker("SkinPickerDrawer", menuSafe, neoSticker, neoFrame,
            primaryBg, inkCol, shadowCol, new Vector2(0f, 8f), 0f,
            ThemeColorRole.PrimaryBg, ThemeColorRole.InkSecondary, ThemeColorRole.Shadow);
        RectTransform drRt = drawerGo.GetComponent<RectTransform>();
        drRt.anchorMin = new Vector2(0f, 0f);
        drRt.anchorMax = new Vector2(1f, 0.40f);
        drRt.offsetMin = new Vector2(16f, 14f);
        drRt.offsetMax = new Vector2(-16f, 0f);

        // Slim Top Bar: 4 Tabs (ALL | BG | BASKET | FRUIT) + crisp X sprite icon
        GameObject tabBar = CreateUIObject("TabBar", drawerGo.transform);
        RectTransform tbRt = tabBar.GetComponent<RectTransform>();
        tbRt.anchorMin = new Vector2(0.03f, 0.80f);
        tbRt.anchorMax = new Vector2(0.84f, 0.96f);
        tbRt.offsetMin = Vector2.zero;
        tbRt.offsetMax = Vector2.zero;
        var tbLayout = tabBar.AddComponent<HorizontalLayoutGroup>();
        tbLayout.spacing = 12f;
        tbLayout.childControlWidth = true;
        tbLayout.childControlHeight = true;
        tbLayout.childForceExpandWidth = true;
        tbLayout.childForceExpandHeight = true;

        var tabAll = CreateTabButton("Tab_ALL", tabBar.transform, neoSticker, neoFrame, antonFont, antonMat, "ALL", accentCol, textOnAccent, inkCol, shadowCol);
        var tabBg = CreateTabButton("Tab_BG", tabBar.transform, neoSticker, neoFrame, antonFont, antonMat, "BG", primaryBg, inkCol, inkCol, shadowCol);
        var tabBasket = CreateTabButton("Tab_BASKET", tabBar.transform, neoSticker, neoFrame, antonFont, antonMat, "BASKET", primaryBg, inkCol, inkCol, shadowCol);
        var tabFruit = CreateTabButton("Tab_FRUIT", tabBar.transform, neoSticker, neoFrame, antonFont, antonMat, "FRUIT", primaryBg, inkCol, inkCol, shadowCol);

        var closeBtn = CreateIconCloseButton("CloseSkinPickerBtn", drawerGo.transform, neoSticker, neoFrame, iconCloseX,
            Hex("#FF2038"), Color.white, inkCol, shadowCol, new Vector2(76f, 70f));
        RectTransform dcRt = closeBtn.GetComponent<RectTransform>();
        dcRt.anchorMin = new Vector2(0.97f, 0.88f);
        dcRt.anchorMax = new Vector2(0.97f, 0.88f);
        dcRt.pivot = new Vector2(1f, 0.5f);
        dcRt.anchoredPosition = Vector2.zero;

        // Single Horizontal Scroll Row
        GameObject scrollGo = CreateUIObject("ThemeScrollView", drawerGo.transform);
        RectTransform srRt = scrollGo.GetComponent<RectTransform>();
        srRt.anchorMin = new Vector2(0.03f, 0.22f);
        srRt.anchorMax = new Vector2(0.97f, 0.77f);
        srRt.offsetMin = Vector2.zero;
        srRt.offsetMax = Vector2.zero;
        var scrollImg = scrollGo.AddComponent<Image>();
        scrollImg.color = new Color(0f, 0f, 0f, 0.05f);
        var scrollComp = scrollGo.AddComponent<ScrollRect>();
        scrollComp.horizontal = true;
        scrollComp.vertical = false;
        scrollComp.movementType = ScrollRect.MovementType.Elastic;

        GameObject viewportGo = CreateUIObject("Viewport", scrollGo.transform);
        StretchFull(viewportGo.GetComponent<RectTransform>());
        viewportGo.AddComponent<RectMask2D>();
        scrollComp.viewport = viewportGo.GetComponent<RectTransform>();

        GameObject contentGo = CreateUIObject("Content", viewportGo.transform);
        RectTransform contentRt = contentGo.GetComponent<RectTransform>();
        contentRt.anchorMin = new Vector2(0f, 0f);
        contentRt.anchorMax = new Vector2(0f, 1f);
        contentRt.pivot = new Vector2(0f, 0.5f);
        contentRt.anchoredPosition = Vector2.zero;
        contentRt.sizeDelta = new Vector2(2000f, 0f);
        var hlg = contentGo.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 20f;
        hlg.padding = new RectOffset(20, 20, 10, 10);
        hlg.childAlignment = TextAnchor.MiddleLeft;
        hlg.childControlWidth = false;
        hlg.childControlHeight = false;
        var csf = contentGo.AddComponent<ContentSizeFitter>();
        csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        csf.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
        scrollComp.content = contentRt;

        // Bottom Action Bar (hidden automatically when viewing an already-equipped skin!)
        GameObject actionBar = CreateUIObject("ActionBarRoot", drawerGo.transform);
        RectTransform abRt = actionBar.GetComponent<RectTransform>();
        abRt.anchorMin = new Vector2(0.03f, 0.03f);
        abRt.anchorMax = new Vector2(0.97f, 0.19f);
        abRt.offsetMin = Vector2.zero;
        abRt.offsetMax = Vector2.zero;

        var primaryGo = CreateSticker("PrimarySkinActionBtn", actionBar.transform, neoSticker, neoFrame,
            Hex("#1CC962"), inkCol, shadowCol, new Vector2(5f, -5f), 0f);
        var pBtnRt = primaryGo.GetComponent<RectTransform>();
        pBtnRt.anchorMin = new Vector2(0.14f, 0.04f);
        pBtnRt.anchorMax = new Vector2(0.86f, 0.96f);
        pBtnRt.offsetMin = Vector2.zero;
        pBtnRt.offsetMax = Vector2.zero;
        var pBg = primaryGo.GetComponent<Image>();
        pBg.raycastTarget = true;
        var primaryBtn = primaryGo.AddComponent<Button>();
        primaryBtn.targetGraphic = pBg;
        var primaryLabel = CreateTMP("Label", primaryGo.transform, antonFont, antonMat, "EQUIP", 38f, Color.white, TextAlignmentOptions.Center);
        StretchFull(primaryLabel.rectTransform);

        var shopGo = CreateSticker("SecondaryShopBtn", actionBar.transform, neoSticker, neoFrame,
            Hex("#FF8F14"), inkCol, shadowCol, new Vector2(4f, -4f), 0f);
        var sBtnRt = shopGo.GetComponent<RectTransform>();
        sBtnRt.anchorMin = new Vector2(0.76f, 0.04f);
        sBtnRt.anchorMax = new Vector2(0.99f, 0.96f);
        sBtnRt.offsetMin = Vector2.zero;
        sBtnRt.offsetMax = Vector2.zero;
        var sBg = shopGo.GetComponent<Image>();
        sBg.raycastTarget = true;
        var shopBtn = shopGo.AddComponent<Button>();
        shopBtn.targetGraphic = sBg;
        var shopLabel = CreateTMP("Label", shopGo.transform, antonFont, antonMat, "SHOP", 30f, Color.white, TextAlignmentOptions.Center);
        StretchFull(shopLabel.rectTransform);
        shopGo.SetActive(false);

        actionBar.SetActive(false);
        drawerGo.SetActive(false);

        // Wire SkinPickerUI
        var skinPicker = menuSafe.GetComponent<SkinPickerUI>();
        if (skinPicker == null) skinPicker = menuSafe.gameObject.AddComponent<SkinPickerUI>();
        var spSo = new SerializedObject(skinPicker);
        spSo.FindProperty("drawerRoot").objectReferenceValue = drawerGo;
        spSo.FindProperty("cardContainer").objectReferenceValue = contentRt;
        spSo.FindProperty("scrollRect").objectReferenceValue = scrollComp;
        spSo.FindProperty("shopUI").objectReferenceValue = Object.FindAnyObjectByType<ShopUI>(FindObjectsInactive.Include);
        spSo.FindProperty("tabAllButton").objectReferenceValue = tabAll;
        spSo.FindProperty("tabBgButton").objectReferenceValue = tabBg;
        spSo.FindProperty("tabBasketButton").objectReferenceValue = tabBasket;
        spSo.FindProperty("tabFruitButton").objectReferenceValue = tabFruit;
        spSo.FindProperty("closeButton").objectReferenceValue = closeBtn;
        spSo.FindProperty("actionBarRoot").objectReferenceValue = actionBar;
        spSo.FindProperty("primaryActionButton").objectReferenceValue = primaryBtn;
        spSo.FindProperty("primaryActionBg").objectReferenceValue = pBg;
        spSo.FindProperty("primaryActionLabel").objectReferenceValue = primaryLabel;
        spSo.FindProperty("secondaryShopButton").objectReferenceValue = shopBtn;
        spSo.FindProperty("secondaryShopLabel").objectReferenceValue = shopLabel;
        spSo.FindProperty("stickerFillSprite").objectReferenceValue = neoSticker;
        spSo.FindProperty("stickerFrameSprite").objectReferenceValue = neoFrame;
        spSo.FindProperty("checkIconSprite").objectReferenceValue = iconCheck;
        spSo.FindProperty("lockIconSprite").objectReferenceValue = iconLock;
        spSo.FindProperty("headingFont").objectReferenceValue = antonFont;
        spSo.FindProperty("bodyFont").objectReferenceValue = oswaldFont;
        spSo.FindProperty("headingMaterial").objectReferenceValue = antonMat;
        spSo.FindProperty("bodyMaterial").objectReferenceValue = oswaldMat;
        spSo.FindProperty("hideWhileOpenA").objectReferenceValue = deckGo;
        spSo.ApplyModifiedPropertiesWithoutUndo();

        // Wire UIManager references
        var uiSo = new SerializedObject(uiManager);
        uiSo.FindProperty("modeSelectorDeckRect").objectReferenceValue = modeDeckRt;
        uiSo.FindProperty("casualMainListRoot").objectReferenceValue = casualMainRoot;
        uiSo.FindProperty("casualOtherModesRoot").objectReferenceValue = casualOtherRoot;
        uiSo.FindProperty("quickPlayButton").objectReferenceValue = quickPlayBtn;
        uiSo.FindProperty("quickPlayBestText").objectReferenceValue = quickPlayBestTmp;
        uiSo.FindProperty("dailyOrderMenuButton").objectReferenceValue = dailyMenuBtn;
        uiSo.FindProperty("dailyOrderMenuSubText").objectReferenceValue = dailyMenuSubTmp;
        uiSo.FindProperty("dailyOrderMenuBadge").objectReferenceValue = dailyBadgeGo;
        uiSo.FindProperty("dailyOrderMenuBadgeText").objectReferenceValue = dailyBadgeTmp;
        uiSo.FindProperty("anotherModeButton").objectReferenceValue = anotherModeBtn;
        uiSo.FindProperty("backFromModesButton").objectReferenceValue = backFromModesBtn;
        uiSo.FindProperty("upgradeMenuButton").objectReferenceValue = upgradeMenuBtn;
        uiSo.FindProperty("changeSkinMenuButton").objectReferenceValue = changeSkinMenuBtn;
        uiSo.FindProperty("changeSkinMenuSubText").objectReferenceValue = changeSkinSubTmp;
        uiSo.FindProperty("skinPickerUI").objectReferenceValue = skinPicker;
        uiSo.FindProperty("timed30sModeButton").objectReferenceValue = timedCardBtn;
        uiSo.FindProperty("timed30sBestText").objectReferenceValue = timedCardSub;
        var modeCardsProp = uiSo.FindProperty("modeCards");
        modeCardsProp.arraySize = modeBindings.Count;
        for (int i = 0; i < modeBindings.Count; i++)
        {
            var el = modeCardsProp.GetArrayElementAtIndex(i);
            el.FindPropertyRelative("mode").enumValueIndex = (int)modeBindings[i].mode;
            el.FindPropertyRelative("button").objectReferenceValue = modeBindings[i].button;
            el.FindPropertyRelative("cardRect").objectReferenceValue = modeBindings[i].cardRect;
            el.FindPropertyRelative("backgroundImage").objectReferenceValue = modeBindings[i].backgroundImage;
            el.FindPropertyRelative("frameImage").objectReferenceValue = modeBindings[i].frameImage;
            el.FindPropertyRelative("titleText").objectReferenceValue = modeBindings[i].titleText;
            el.FindPropertyRelative("subText").objectReferenceValue = modeBindings[i].subText;
            el.FindPropertyRelative("badgeRoot").objectReferenceValue = modeBindings[i].badgeRoot;
            el.FindPropertyRelative("badgeText").objectReferenceValue = modeBindings[i].badgeText;
        }
        uiSo.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        return "OK: Rebuilt Main Menu Hierarchy + Mix-&-Match Skin Picker + crisp UI icons saved to MainScene!";
    }

    private static TMP_FontAsset FindFont(string contains)
    {
        string[] guids = AssetDatabase.FindAssets("t:TMP_FontAsset");
        foreach (string g in guids)
        {
            string p = AssetDatabase.GUIDToAssetPath(g);
            if (p.IndexOf(contains, System.StringComparison.OrdinalIgnoreCase) >= 0)
                return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(p);
        }
        return null;
    }
}
