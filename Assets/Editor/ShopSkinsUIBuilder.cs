#if UNITY_EDITOR
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace CatchTheFruit.Editor
{
    /// <summary>
    /// Modular Neo-Pop Sticker Bomb builder for the Shop Tabs, Theme Packs (all 9 themes),
    /// Single-Item Expandable Drawers, Skin Preview, Gacha Crate + Reveal Animator,
    /// Purchase Confirmation Popup, and Insufficient Coins Popup.
    /// Invoked automatically from CatchTheFruitSceneBuilder.BuildAll().
    /// </summary>
    public static class ShopSkinsUIBuilder
    {
        public static void BuildAndWire(
            SerializedObject shopSo,
            Transform shopSafeParent,
            Transform canvasParent,
            GameObject upgradesSectionRoot,
            Sprite neoSticker,
            Sprite neoFrame,
            Sprite slantedTick,
            Sprite coinIcon,
            Sprite adPlayIcon,
            Sprite starburst,
            Sprite gachaCrate,
            Sprite gachaLid,
            TMP_FontAsset antonFont,
            TMP_FontAsset oswaldFont,
            Material cleanArcadeMat,
            Material cleanOswaldMat,
            Color primaryBg,
            Color inkCol,
            Color accentCol,
            Color shadowCol,
            Color textOnPrimary,
            Color dimCol)
        {
            // 1. Slanted 3-Tab Bar (UPGRADES / PACKS / GACHA) tucked neatly beneath Header
            GameObject tabBar = CreateUIObject("ShopTabBar", shopSafeParent);
            RectTransform tbRt = tabBar.GetComponent<RectTransform>();
            tbRt.anchorMin = new Vector2(0.5f, 1f);
            tbRt.anchorMax = new Vector2(0.5f, 1f);
            tbRt.pivot = new Vector2(0.5f, 1f);
            tbRt.anchoredPosition = new Vector2(0f, -148f);
            tbRt.sizeDelta = new Vector2(980f, 76f);

            var upBtn = CreateTabButton("Tab_Upgrades", tabBar.transform, neoSticker, neoFrame, oswaldFont, "UPGRADES",
                accentCol, Color.white, inkCol, shadowCol, new Vector2(-324f, 0f), new Vector2(304f, 68f), -1.6f, cleanOswaldMat);
            var pkBtn = CreateTabButton("Tab_Packs", tabBar.transform, neoSticker, neoFrame, oswaldFont, "PACKS",
                primaryBg, textOnPrimary, inkCol, shadowCol, new Vector2(0f, 0f), new Vector2(304f, 68f), 1.0f, cleanOswaldMat);
            var gaBtn = CreateTabButton("Tab_Gacha", tabBar.transform, neoSticker, neoFrame, oswaldFont, "GACHA",
                primaryBg, textOnPrimary, inkCol, shadowCol, new Vector2(324f, 0f), new Vector2(304f, 68f), -1.2f, cleanOswaldMat);

            // Shop-level Toast (always visible inside Shop regardless of CoinPacksPanel state)
            var shopToast = CreateTMP("ShopToastText", shopSafeParent, antonFont, "UNLOCKED!", 40f,
                Hex("#FFD422"), TextAlignmentOptions.Center, cleanArcadeMat);
            shopToast.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            shopToast.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            shopToast.rectTransform.pivot = new Vector2(0.5f, 1f);
            shopToast.rectTransform.anchoredPosition = new Vector2(0f, -322f);
            shopToast.rectTransform.sizeDelta = new Vector2(860f, 60f);
            shopToast.gameObject.SetActive(false);

            // 2. Load generated Skin Packs from Resources/Skins/Packs
            ThemePackDefinition[] allPacks = LoadAllPacksSorted();
            ThemePackDefinition starterPack = null;
            var regularPacks = new List<ThemePackDefinition>();
            for (int i = 0; i < allPacks.Length; i++)
            {
                if (allPacks[i] == null) continue;
                if (allPacks[i].isStarterPack && starterPack == null) starterPack = allPacks[i];
                else regularPacks.Add(allPacks[i]);
            }

            // 3. Build PacksSectionRoot
            GameObject packsRoot = CreateUIObject("PacksSectionRoot", shopSafeParent);
            RectTransform prRt = packsRoot.GetComponent<RectTransform>();
            prRt.anchorMin = new Vector2(0f, 0f);
            prRt.anchorMax = new Vector2(1f, 1f);
            prRt.offsetMin = new Vector2(24f, 24f);
            prRt.offsetMax = new Vector2(-24f, -334f);

            var packsScroll = packsRoot.AddComponent<ScrollRect>();
            packsScroll.horizontal = false;
            packsScroll.vertical = true;
            packsScroll.movementType = ScrollRect.MovementType.Elastic;
            packsScroll.inertia = true;
            packsRoot.AddComponent<RectMask2D>();

            GameObject packsContent = CreateUIObject("PacksContent", packsRoot.transform);
            RectTransform pcRt = packsContent.GetComponent<RectTransform>();
            pcRt.anchorMin = new Vector2(0f, 1f);
            pcRt.anchorMax = new Vector2(1f, 1f);
            pcRt.pivot = new Vector2(0.5f, 1f);
            pcRt.anchoredPosition = Vector2.zero;
            pcRt.sizeDelta = new Vector2(0f, 0f);
            var vlg = packsContent.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 24f;
            vlg.padding = new RectOffset(18, 18, 16, 48);
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            var csf = packsContent.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            packsScroll.content = pcRt;
            packsScroll.viewport = prRt;

            // Starter Pack Banner (auto-hides after purchase)
            GameObject starterBanner = null;
            TMP_Text starterTitle = null, starterPrice = null, starterBadge = null;
            Button starterBuyBtn = null;
            if (starterPack != null)
            {
                starterBanner = CreateSticker("StarterPackBanner", packsContent.transform, neoSticker, neoFrame,
                    Hex("#FFD422"), inkCol, shadowCol, new Vector2(8f, -8f), -0.8f);
                var sbLe = starterBanner.AddComponent<LayoutElement>();
                sbLe.preferredHeight = 196f;

                // Collage thumbnail from Starter Pack basket & background
                if (starterPack.items != null && starterPack.items.Length > 0 && starterPack.items[0] != null && starterPack.items[0].previewIcon != null)
                {
                    var thumb = CreateImage("StarterThumb", starterBanner.transform, starterPack.items[0].previewIcon, true);
                    thumb.rectTransform.anchorMin = new Vector2(0f, 0.5f);
                    thumb.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                    thumb.rectTransform.anchoredPosition = new Vector2(120f, 0f);
                    thumb.rectTransform.sizeDelta = new Vector2(180f, 132f);
                }

                starterBadge = CreateTMP("StarterBadge", starterBanner.transform, oswaldFont, starterPack.GetDisplayBadge(), 24f,
                    Hex("#FF2E54"), TextAlignmentOptions.MidlineLeft, cleanOswaldMat);
                starterBadge.rectTransform.anchorMin = new Vector2(0f, 0.5f);
                starterBadge.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                starterBadge.rectTransform.pivot = new Vector2(0f, 0.5f);
                starterBadge.rectTransform.anchoredPosition = new Vector2(236f, 44f);
                starterBadge.rectTransform.sizeDelta = new Vector2(440f, 36f);

                starterTitle = CreateTMP("StarterTitle", starterBanner.transform, antonFont, starterPack.displayName, 48f,
                    inkCol, TextAlignmentOptions.MidlineLeft, cleanArcadeMat);
                starterTitle.rectTransform.anchorMin = new Vector2(0f, 0.5f);
                starterTitle.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                starterTitle.rectTransform.pivot = new Vector2(0f, 0.5f);
                starterTitle.rectTransform.anchoredPosition = new Vector2(236f, 2f);
                starterTitle.rectTransform.sizeDelta = new Vector2(450f, 58f);

                var bonusTmp = CreateTMP("StarterBonus", starterBanner.transform, oswaldFont, $"+{starterPack.EffectiveBonusCoins:N0} COINS • NO FORCED ADS", 24f,
                    inkCol, TextAlignmentOptions.MidlineLeft, cleanOswaldMat);
                bonusTmp.rectTransform.anchorMin = new Vector2(0f, 0.5f);
                bonusTmp.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                bonusTmp.rectTransform.pivot = new Vector2(0f, 0.5f);
                bonusTmp.rectTransform.anchoredPosition = new Vector2(236f, -44f);
                bonusTmp.rectTransform.sizeDelta = new Vector2(450f, 34f);

                starterBuyBtn = CreateButton("StarterBuyButton", starterBanner.transform, neoSticker, neoFrame,
                    antonFont, starterPack.priceLabel, 42f, Hex("#1CC962"), Color.white, inkCol, shadowCol,
                    new Vector2(214f, 110f), new Vector2(6f, -6f), 1.5f, cleanArcadeMat);
                RectTransform sbbRt = starterBuyBtn.GetComponent<RectTransform>();
                sbbRt.anchorMin = new Vector2(1f, 0.5f);
                sbbRt.anchorMax = new Vector2(1f, 0.5f);
                sbbRt.pivot = new Vector2(1f, 0.5f);
                sbbRt.anchoredPosition = new Vector2(-28f, 0f);
                starterPrice = starterBuyBtn.GetComponentInChildren<TMP_Text>();
            }

            // Build all regular Theme Pack cards
            var packBindingsProp = shopSo.FindProperty("themePackCards");
            packBindingsProp.ClearArray();
            for (int i = 0; i < regularPacks.Count; i++)
            {
                var pack = regularPacks[i];
                BuildPackCard(
                    packBindingsProp,
                    i,
                    pack,
                    packsContent.transform,
                    neoSticker, neoFrame, adPlayIcon,
                    antonFont, oswaldFont, cleanArcadeMat, cleanOswaldMat,
                    primaryBg, inkCol, accentCol, shadowCol, textOnPrimary
                );
            }
            packsRoot.SetActive(false);

            // 4. Build GachaSectionRoot (Arcade Mystery Crate + 10-tick Pity + Rates + Reveal)
            GameObject gachaRoot = CreateUIObject("GachaSectionRoot", shopSafeParent);
            RectTransform grRt = gachaRoot.GetComponent<RectTransform>();
            grRt.anchorMin = new Vector2(0f, 0f);
            grRt.anchorMax = new Vector2(1f, 1f);
            grRt.offsetMin = new Vector2(28f, 28f);
            grRt.offsetMax = new Vector2(-28f, -334f);

            // Top-left Pity Sticker with 10 slanted ticks
            GameObject pityCard = CreateSticker("PitySticker", gachaRoot.transform, neoSticker, neoFrame,
                primaryBg, inkCol, shadowCol, new Vector2(6f, -6f), -1.5f);
            RectTransform ptyRt = pityCard.GetComponent<RectTransform>();
            ptyRt.anchorMin = new Vector2(0f, 1f);
            ptyRt.anchorMax = new Vector2(0f, 1f);
            ptyRt.pivot = new Vector2(0f, 1f);
            ptyRt.anchoredPosition = new Vector2(20f, -18f);
            ptyRt.sizeDelta = new Vector2(456f, 112f);

            var pityLabel = CreateTMP("PityText", pityCard.transform, oswaldFont, "PITY 0/10", 30f,
                textOnPrimary, TextAlignmentOptions.MidlineLeft, cleanOswaldMat);
            pityLabel.rectTransform.anchoredPosition = new Vector2(-10f, 22f);
            pityLabel.rectTransform.sizeDelta = new Vector2(396f, 38f);

            var pityTicksProp = shopSo.FindProperty("gachaPityTicks");
            pityTicksProp.ClearArray();
            for (int t = 0; t < 10; t++)
            {
                GameObject tk = CreateUIObject($"PityTick_{t + 1}", pityCard.transform);
                RectTransform tkRt = tk.GetComponent<RectTransform>();
                tkRt.anchorMin = new Vector2(0.5f, 0.5f);
                tkRt.anchorMax = new Vector2(0.5f, 0.5f);
                tkRt.anchoredPosition = new Vector2(-180f + t * 40f, -24f);
                tkRt.sizeDelta = new Vector2(34f, 26f);
                var tkImg = tk.AddComponent<Image>();
                tkImg.sprite = slantedTick;
                tkImg.color = new Color(inkCol.r, inkCol.g, inkCol.b, 0.25f);
                tkImg.raycastTarget = false;
                pityTicksProp.InsertArrayElementAtIndex(t);
                pityTicksProp.GetArrayElementAtIndex(t).objectReferenceValue = tkImg;
            }

            // Top-right Rates (i) Button
            var ratesBtn = CreateButton("GachaRatesButton", gachaRoot.transform, neoSticker, neoFrame,
                antonFont, "i  RATES", 34f, Hex("#00B8E6"), Color.white, inkCol, shadowCol,
                new Vector2(220f, 88f), new Vector2(6f, -6f), 2.0f, cleanArcadeMat);
            RectTransform rbRt = ratesBtn.GetComponent<RectTransform>();
            rbRt.anchorMin = new Vector2(1f, 1f);
            rbRt.anchorMax = new Vector2(1f, 1f);
            rbRt.pivot = new Vector2(1f, 1f);
            rbRt.anchoredPosition = new Vector2(-20f, -26f);

            // Center Crate Stage (Rotating Starburst + Crate Body + Lid)
            GameObject stage = CreateUIObject("GachaCrateStage", gachaRoot.transform);
            RectTransform stRt = stage.GetComponent<RectTransform>();
            stRt.anchorMin = new Vector2(0.5f, 0.5f);
            stRt.anchorMax = new Vector2(0.5f, 0.5f);
            stRt.anchoredPosition = new Vector2(0f, 56f);
            stRt.sizeDelta = new Vector2(660f, 660f);

            var sbImg = CreateImage("StarburstGlow", stage.transform, starburst, true);
            sbImg.color = new Color(1f, 0.88f, 0.24f, 0.35f);
            sbImg.rectTransform.sizeDelta = new Vector2(640f, 640f);

            GameObject crateRoot = CreateUIObject("CrateRoot", stage.transform);
            RectTransform crRt = crateRoot.GetComponent<RectTransform>();
            crRt.anchoredPosition = new Vector2(0f, -24f);
            crRt.sizeDelta = new Vector2(440f, 380f);

            var crateBody = CreateImage("CrateBody", crateRoot.transform, gachaCrate, true);
            crateBody.rectTransform.anchoredPosition = new Vector2(0f, -28f);
            crateBody.rectTransform.sizeDelta = new Vector2(420f, 328f);

            var lidImg = CreateImage("CrateLid", crateRoot.transform, gachaLid, true);
            lidImg.rectTransform.anchoredPosition = new Vector2(0f, 134f);
            lidImg.rectTransform.sizeDelta = new Vector2(456f, 144f);

            // Bottom Chunky PULL Button (Coin-only: 500)
            var pullBtn = CreateButton("GachaPullButton", gachaRoot.transform, neoSticker, neoFrame,
                antonFont, string.Empty, 48f, Hex("#FF7B1A"), Color.white, inkCol, shadowCol,
                new Vector2(560f, 142f), new Vector2(10f, -10f), -1.4f, cleanArcadeMat);
            RectTransform plbRt = pullBtn.GetComponent<RectTransform>();
            plbRt.anchorMin = new Vector2(0.5f, 0f);
            plbRt.anchorMax = new Vector2(0.5f, 0f);
            plbRt.pivot = new Vector2(0.5f, 0f);
            plbRt.anchoredPosition = new Vector2(0f, 146f);

            var pullTitle = CreateTMP("PullTitle", pullBtn.transform, antonFont, "PULL", 60f,
                Color.white, TextAlignmentOptions.MidlineLeft, cleanArcadeMat);
            pullTitle.rectTransform.anchoredPosition = new Vector2(-120f, 0f);
            pullTitle.rectTransform.sizeDelta = new Vector2(210f, 80f);

            var pullCoin = CreateImage("PullCoinIcon", pullBtn.transform, coinIcon, true);
            pullCoin.rectTransform.anchoredPosition = new Vector2(56f, 0f);
            pullCoin.rectTransform.sizeDelta = new Vector2(64f, 64f);

            var pullCost = CreateTMP("PullCostText", pullBtn.transform, antonFont, "500", 54f,
                Color.white, TextAlignmentOptions.MidlineLeft, cleanArcadeMat);
            pullCost.rectTransform.anchoredPosition = new Vector2(168f, 0f);
            pullCost.rectTransform.sizeDelta = new Vector2(160f, 70f);

            var coinOnlyHint = CreateTMP("CoinOnlyHint", gachaRoot.transform, oswaldFont, "COINS ONLY • GUARANTEED RARE+ EVERY 10 PULLS", 24f,
                new Color(1f, 1f, 1f, 0.85f), TextAlignmentOptions.Center, cleanOswaldMat);
            coinOnlyHint.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            coinOnlyHint.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            coinOnlyHint.rectTransform.anchoredPosition = new Vector2(0f, 92f);
            coinOnlyHint.rectTransform.sizeDelta = new Vector2(820f, 40f);

            // Rarity Flash Overlay (full canvas)
            var flashImg = CreateImage("GachaRarityFlash", canvasParent, neoSticker, false);
            StretchFull(flashImg.rectTransform);
            flashImg.color = new Color(1f, 1f, 1f, 0f);
            flashImg.raycastTarget = false;
            flashImg.gameObject.SetActive(false);

            // Gacha Result Reveal Overlay
            GameObject resultOverlay = CreateUIObject("GachaResultOverlay", canvasParent);
            StretchFull(resultOverlay.GetComponent<RectTransform>());
            var resDim = resultOverlay.AddComponent<Image>();
            resDim.color = new Color(0.05f, 0.07f, 0.12f, 0.82f);

            var resCard = CreateSticker("GachaResultCard", resultOverlay.transform, neoSticker, neoFrame,
                primaryBg, Hex("#00B8E6"), shadowCol, new Vector2(14f, -14f), -1.5f);
            RectTransform rcRt = resCard.GetComponent<RectTransform>();
            rcRt.sizeDelta = new Vector2(760f, 880f);
            var resBorder = resCard.transform.Find("InkFrame")?.GetComponent<Image>();

            var resTitle = CreateTMP("ResultTitle", resCard.transform, antonFont, "RARE", 74f,
                accentCol, TextAlignmentOptions.Center, cleanArcadeMat);
            resTitle.rectTransform.anchoredPosition = new Vector2(0f, 344f);
            resTitle.rectTransform.sizeDelta = new Vector2(680f, 90f);

            var resIcon = CreateImage("ResultIcon", resCard.transform, null, true);
            resIcon.rectTransform.anchoredPosition = new Vector2(0f, 68f);
            resIcon.rectTransform.sizeDelta = new Vector2(420f, 340f);

            var resDetail = CreateTMP("ResultDetail", resCard.transform, oswaldFont, "ITEM\nNEW!", 40f,
                textOnPrimary, TextAlignmentOptions.Center, cleanOswaldMat);
            resDetail.rectTransform.anchoredPosition = new Vector2(0f, -172f);
            resDetail.rectTransform.sizeDelta = new Vector2(660f, 120f);

            var resEquipBtn = CreateButton("EquipNowButton", resCard.transform, neoSticker, neoFrame,
                antonFont, "EQUIP NOW", 42f, Hex("#1CC962"), Color.white, inkCol, shadowCol,
                new Vector2(320f, 108f), new Vector2(7f, -7f), -1.5f, cleanArcadeMat);
            resEquipBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(-170f, -318f);

            var resOkBtn = CreateButton("ResultOkButton", resCard.transform, neoSticker, neoFrame,
                antonFont, "OK", 42f, Hex("#2EA8FF"), Color.white, inkCol, shadowCol,
                new Vector2(260f, 108f), new Vector2(7f, -7f), 1.5f, cleanArcadeMat);
            resOkBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(180f, -318f);
            resultOverlay.SetActive(false);

            // Attach & wire GachaRevealAnimator
            var revealAnim = gachaRoot.AddComponent<GachaRevealAnimator>();
            var animSo = new SerializedObject(revealAnim);
            animSo.FindProperty("crateRoot").objectReferenceValue = crRt;
            animSo.FindProperty("lidRect").objectReferenceValue = lidImg.rectTransform;
            animSo.FindProperty("starburstRect").objectReferenceValue = sbImg.rectTransform;
            animSo.FindProperty("starburstImage").objectReferenceValue = sbImg;
            animSo.FindProperty("rarityFlashOverlay").objectReferenceValue = flashImg;
            animSo.FindProperty("resultOverlayRoot").objectReferenceValue = resultOverlay;
            animSo.FindProperty("resultCardRect").objectReferenceValue = rcRt;
            animSo.FindProperty("resultRarityBorder").objectReferenceValue = resBorder;
            animSo.ApplyModifiedPropertiesWithoutUndo();

            // Gacha Rates Popup
            GameObject ratesPopup = CreateUIObject("GachaRatesPanel", canvasParent);
            StretchFull(ratesPopup.GetComponent<RectTransform>());
            var ratesDim = ratesPopup.AddComponent<Image>();
            ratesDim.color = dimCol;
            var ratesCard = CreateSticker("RatesCard", ratesPopup.transform, neoSticker, neoFrame,
                primaryBg, inkCol, shadowCol, new Vector2(12f, -12f), 1.0f);
            ratesCard.GetComponent<RectTransform>().sizeDelta = new Vector2(820f, 640f);
            var ratesHeader = CreateTMP("RatesTitle", ratesCard.transform, antonFont, "DROP RATES", 62f,
                textOnPrimary, TextAlignmentOptions.Center, cleanArcadeMat);
            ratesHeader.rectTransform.anchoredPosition = new Vector2(0f, 224f);
            ratesHeader.rectTransform.sizeDelta = new Vector2(680f, 80f);
            var ratesBody = CreateTMP("RatesBody", ratesCard.transform, oswaldFont, "", 34f,
                textOnPrimary, TextAlignmentOptions.Center, cleanOswaldMat);
            ratesBody.rectTransform.anchoredPosition = new Vector2(0f, -10f);
            ratesBody.rectTransform.sizeDelta = new Vector2(720f, 340f);
            var ratesClose = CreateButton("RatesCloseButton", ratesCard.transform, neoSticker, neoFrame,
                antonFont, "X", 42f, accentCol, Color.white, inkCol, shadowCol,
                new Vector2(84f, 84f), new Vector2(6f, -6f), -3f, cleanArcadeMat);
            ratesClose.GetComponent<RectTransform>().anchoredPosition = new Vector2(336f, 232f);
            ratesPopup.SetActive(false);

            gachaRoot.SetActive(false);

            // 5. Purchase Confirmation Popup (user requirement #2)
            GameObject confirmModal = CreateUIObject("PurchaseConfirmPanel", canvasParent);
            StretchFull(confirmModal.GetComponent<RectTransform>());
            var cfDim = confirmModal.AddComponent<Image>();
            cfDim.color = dimCol;
            var cfCard = CreateSticker("ConfirmCard", confirmModal.transform, neoSticker, neoFrame,
                primaryBg, inkCol, shadowCol, new Vector2(12f, -12f), -0.8f);
            cfCard.GetComponent<RectTransform>().sizeDelta = new Vector2(780f, 760f);

            var cfHeader = CreateTMP("ConfirmHeader", cfCard.transform, oswaldFont, "CONFIRM PURCHASE", 30f,
                accentCol, TextAlignmentOptions.Center, cleanOswaldMat);
            cfHeader.rectTransform.anchoredPosition = new Vector2(0f, 304f);
            cfHeader.rectTransform.sizeDelta = new Vector2(640f, 44f);

            var cfIcon = CreateImage("ConfirmIcon", cfCard.transform, null, true);
            cfIcon.rectTransform.anchoredPosition = new Vector2(0f, 118f);
            cfIcon.rectTransform.sizeDelta = new Vector2(360f, 250f);

            var cfTitle = CreateTMP("ConfirmTitle", cfCard.transform, antonFont, "PACK NAME", 54f,
                textOnPrimary, TextAlignmentOptions.Center, cleanArcadeMat);
            cfTitle.rectTransform.anchoredPosition = new Vector2(0f, -66f);
            cfTitle.rectTransform.sizeDelta = new Vector2(680f, 72f);

            var cfSub = CreateTMP("ConfirmSubtitle", cfCard.transform, oswaldFont, "4 ITEMS BUNDLE", 30f,
                textOnPrimary, TextAlignmentOptions.Center, cleanOswaldMat);
            cfSub.rectTransform.anchoredPosition = new Vector2(0f, -128f);
            cfSub.rectTransform.sizeDelta = new Vector2(680f, 44f);

            var cfBuyBtn = CreateButton("ConfirmBuyButton", cfCard.transform, neoSticker, neoFrame,
                antonFont, "$2.49", 46f, Hex("#1CC962"), Color.white, inkCol, shadowCol,
                new Vector2(310f, 114f), new Vector2(8f, -8f), -1.5f, cleanArcadeMat);
            cfBuyBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(-170f, -264f);
            var cfPriceText = cfBuyBtn.GetComponentInChildren<TMP_Text>();

            var cfCancelBtn = CreateButton("ConfirmCancelButton", cfCard.transform, neoSticker, neoFrame,
                antonFont, "CANCEL", 38f, Hex("#5C6373"), Color.white, inkCol, shadowCol,
                new Vector2(280f, 114f), new Vector2(8f, -8f), 1.5f, cleanArcadeMat);
            cfCancelBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(180f, -264f);
            confirmModal.SetActive(false);

            // 6. Insufficient Coins Popup (Gacha)
            GameObject noCoinsModal = CreateUIObject("NoCoinsPanel", canvasParent);
            StretchFull(noCoinsModal.GetComponent<RectTransform>());
            var ncDim = noCoinsModal.AddComponent<Image>();
            ncDim.color = dimCol;
            var ncCard = CreateSticker("NoCoinsCard", noCoinsModal.transform, neoSticker, neoFrame,
                primaryBg, inkCol, shadowCol, new Vector2(12f, -12f), 1.2f);
            ncCard.GetComponent<RectTransform>().sizeDelta = new Vector2(760f, 580f);

            var ncIcon = CreateImage("NoCoinsIcon", ncCard.transform, coinIcon, true);
            ncIcon.rectTransform.anchoredPosition = new Vector2(0f, 166f);
            ncIcon.rectTransform.sizeDelta = new Vector2(116f, 116f);

            var ncTitle = CreateTMP("NoCoinsTitle", ncCard.transform, antonFont, "NEED 500 MORE", 54f,
                accentCol, TextAlignmentOptions.Center, cleanArcadeMat);
            ncTitle.rectTransform.anchoredPosition = new Vector2(0f, 54f);
            ncTitle.rectTransform.sizeDelta = new Vector2(660f, 70f);

            var ncAdBtn = CreateButton("NoCoinsWatchAdButton", ncCard.transform, neoSticker, neoFrame,
                antonFont, "WATCH AD +100", 38f, Hex("#1CC962"), Color.white, inkCol, shadowCol,
                new Vector2(560f, 102f), new Vector2(7f, -7f), -1.0f, cleanArcadeMat);
            ncAdBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -76f);

            var ncShopBtn = CreateButton("NoCoinsShopButton", ncCard.transform, neoSticker, neoFrame,
                antonFont, "COIN SHOP", 38f, Hex("#2EA8FF"), Color.white, inkCol, shadowCol,
                new Vector2(560f, 102f), new Vector2(7f, -7f), 1.0f, cleanArcadeMat);
            ncShopBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -200f);

            var ncClose = CreateButton("NoCoinsCloseButton", ncCard.transform, neoSticker, neoFrame,
                antonFont, "X", 40f, accentCol, Color.white, inkCol, shadowCol,
                new Vector2(80f, 80f), new Vector2(5f, -5f), -3f, cleanArcadeMat);
            ncClose.GetComponent<RectTransform>().anchoredPosition = new Vector2(310f, 218f);
            noCoinsModal.SetActive(false);

            // 7. Skin Preview Popup (SkinPreviewController)
            GameObject previewModal = CreateUIObject("SkinPreviewPanel", canvasParent);
            StretchFull(previewModal.GetComponent<RectTransform>());
            var pvDim = previewModal.AddComponent<Image>();
            pvDim.color = dimCol;
            var pvCard = CreateSticker("PreviewCard", previewModal.transform, neoSticker, neoFrame,
                primaryBg, inkCol, shadowCol, new Vector2(12f, -12f), 0.8f);
            pvCard.GetComponent<RectTransform>().sizeDelta = new Vector2(780f, 820f);

            var pvRarityBg = CreateSticker("RarityBadge", pvCard.transform, neoSticker, neoFrame,
                Hex("#00B8E6"), inkCol, Vector2.zero, -3f);
            RectTransform pvrRt = pvRarityBg.GetComponent<RectTransform>();
            pvrRt.anchoredPosition = new Vector2(-230f, 336f);
            pvrRt.sizeDelta = new Vector2(170f, 52f);
            var pvRarityText = CreateTMP("RarityText", pvRarityBg.transform, oswaldFont, "RARE", 26f,
                Color.white, TextAlignmentOptions.Center, cleanOswaldMat);
            StretchFull(pvRarityText.rectTransform);

            var pvClose = CreateButton("PreviewCloseButton", pvCard.transform, neoSticker, neoFrame,
                antonFont, "X", 42f, accentCol, Color.white, inkCol, shadowCol,
                new Vector2(84f, 84f), new Vector2(6f, -6f), -3f, cleanArcadeMat);
            pvClose.GetComponent<RectTransform>().anchoredPosition = new Vector2(320f, 336f);

            var pvImg = CreateImage("PreviewImage", pvCard.transform, null, true);
            pvImg.rectTransform.anchoredPosition = new Vector2(0f, 92f);
            pvImg.rectTransform.sizeDelta = new Vector2(460f, 360f);

            var pvTitle = CreateTMP("PreviewTitle", pvCard.transform, antonFont, "SKIN NAME", 54f,
                textOnPrimary, TextAlignmentOptions.Center, cleanArcadeMat);
            pvTitle.rectTransform.anchoredPosition = new Vector2(0f, -148f);
            pvTitle.rectTransform.sizeDelta = new Vector2(680f, 70f);

            var pvType = CreateTMP("PreviewType", pvCard.transform, oswaldFont, "BASKET SKIN", 28f,
                textOnPrimary, TextAlignmentOptions.Center, cleanOswaldMat);
            pvType.rectTransform.anchoredPosition = new Vector2(0f, -206f);
            pvType.rectTransform.sizeDelta = new Vector2(680f, 40f);

            var pvActionBtn = CreateButton("PreviewActionButton", pvCard.transform, neoSticker, neoFrame,
                antonFont, "EQUIP", 44f, Hex("#1CC962"), Color.white, inkCol, shadowCol,
                new Vector2(460f, 114f), new Vector2(8f, -8f), -1.2f, cleanArcadeMat);
            pvActionBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -310f);
            previewModal.SetActive(false);

            var previewCtrl = shopSafeParent.gameObject.AddComponent<SkinPreviewController>();
            var pvSo = new SerializedObject(previewCtrl);
            pvSo.FindProperty("previewModalRoot").objectReferenceValue = previewModal;
            pvSo.FindProperty("previewImage").objectReferenceValue = pvImg;
            pvSo.FindProperty("rarityBadgeBg").objectReferenceValue = pvRarityBg.GetComponent<Image>();
            pvSo.FindProperty("rarityText").objectReferenceValue = pvRarityText;
            pvSo.FindProperty("titleText").objectReferenceValue = pvTitle;
            pvSo.FindProperty("typeText").objectReferenceValue = pvType;
            pvSo.FindProperty("actionButton").objectReferenceValue = pvActionBtn;
            pvSo.FindProperty("actionButtonBg").objectReferenceValue = pvActionBtn.GetComponent<Image>();
            pvSo.FindProperty("actionLabel").objectReferenceValue = pvActionBtn.GetComponentInChildren<TMP_Text>();
            pvSo.FindProperty("closeButton").objectReferenceValue = pvClose;
            pvSo.ApplyModifiedPropertiesWithoutUndo();

            // 8. Wire all new properties onto ShopUI SerializedObject
            shopSo.FindProperty("upgradesTabButton").objectReferenceValue = upBtn;
            shopSo.FindProperty("packsTabButton").objectReferenceValue = pkBtn;
            shopSo.FindProperty("gachaTabButton").objectReferenceValue = gaBtn;
            shopSo.FindProperty("upgradesTabBg").objectReferenceValue = upBtn.GetComponent<Image>();
            shopSo.FindProperty("packsTabBg").objectReferenceValue = pkBtn.GetComponent<Image>();
            shopSo.FindProperty("gachaTabBg").objectReferenceValue = gaBtn.GetComponent<Image>();
            shopSo.FindProperty("upgradesSectionRoot").objectReferenceValue = upgradesSectionRoot;
            shopSo.FindProperty("packsSectionRoot").objectReferenceValue = packsRoot;
            shopSo.FindProperty("gachaSectionRoot").objectReferenceValue = gachaRoot;
            shopSo.FindProperty("shopToastText").objectReferenceValue = shopToast;

            shopSo.FindProperty("confirmModalPanel").objectReferenceValue = confirmModal;
            shopSo.FindProperty("confirmPreviewIcon").objectReferenceValue = cfIcon;
            shopSo.FindProperty("confirmTitleText").objectReferenceValue = cfTitle;
            shopSo.FindProperty("confirmSubtitleText").objectReferenceValue = cfSub;
            shopSo.FindProperty("confirmPriceText").objectReferenceValue = cfPriceText;
            shopSo.FindProperty("confirmBuyButton").objectReferenceValue = cfBuyBtn;
            shopSo.FindProperty("confirmCancelButton").objectReferenceValue = cfCancelBtn;

            shopSo.FindProperty("noCoinsModalPanel").objectReferenceValue = noCoinsModal;
            shopSo.FindProperty("noCoinsTitleText").objectReferenceValue = ncTitle;
            shopSo.FindProperty("noCoinsWatchAdButton").objectReferenceValue = ncAdBtn;
            shopSo.FindProperty("noCoinsOpenShopButton").objectReferenceValue = ncShopBtn;
            shopSo.FindProperty("noCoinsCloseButton").objectReferenceValue = ncClose;

            shopSo.FindProperty("skinPreviewController").objectReferenceValue = previewCtrl;

            shopSo.FindProperty("starterPackBannerRoot").objectReferenceValue = starterBanner;
            shopSo.FindProperty("starterPackOverride").objectReferenceValue = starterPack;
            shopSo.FindProperty("starterPackTitleText").objectReferenceValue = starterTitle;
            shopSo.FindProperty("starterPackPriceText").objectReferenceValue = starterPrice;
            shopSo.FindProperty("starterPackBadgeText").objectReferenceValue = starterBadge;
            shopSo.FindProperty("starterPackBuyButton").objectReferenceValue = starterBuyBtn;

            shopSo.FindProperty("gachaRevealAnimator").objectReferenceValue = revealAnim;
            shopSo.FindProperty("gachaPullButton").objectReferenceValue = pullBtn;
            shopSo.FindProperty("gachaPullCostText").objectReferenceValue = pullCost;
            shopSo.FindProperty("gachaPityText").objectReferenceValue = pityLabel;
            shopSo.FindProperty("gachaRatesInfoButton").objectReferenceValue = ratesBtn;
            shopSo.FindProperty("gachaRatesPanel").objectReferenceValue = ratesPopup;
            shopSo.FindProperty("gachaRatesCloseButton").objectReferenceValue = ratesClose;
            shopSo.FindProperty("gachaRatesText").objectReferenceValue = ratesBody;
            shopSo.FindProperty("gachaResultPanel").objectReferenceValue = resultOverlay;
            shopSo.FindProperty("gachaResultIcon").objectReferenceValue = resIcon;
            shopSo.FindProperty("gachaResultTitleText").objectReferenceValue = resTitle;
            shopSo.FindProperty("gachaResultDetailText").objectReferenceValue = resDetail;
            shopSo.FindProperty("gachaResultEquipButton").objectReferenceValue = resEquipBtn;
            shopSo.FindProperty("gachaResultOkButton").objectReferenceValue = resOkBtn;
        }

        private static void BuildPackCard(
            SerializedProperty packBindingsProp,
            int index,
            ThemePackDefinition pack,
            Transform parent,
            Sprite neoSticker,
            Sprite neoFrame,
            Sprite adPlayIcon,
            TMP_FontAsset antonFont,
            TMP_FontAsset oswaldFont,
            Material cleanArcadeMat,
            Material cleanOswaldMat,
            Color primaryBg,
            Color inkCol,
            Color accentCol,
            Color shadowCol,
            Color textOnPrimary)
        {
            GameObject card = CreateSticker($"PackCard_{pack.packId}", parent, neoSticker, neoFrame,
                primaryBg, inkCol, shadowCol, new Vector2(8f, -8f), (index % 2 == 0) ? -0.6f : 0.6f);
            var cardVlg = card.AddComponent<VerticalLayoutGroup>();
            cardVlg.padding = new RectOffset(24, 24, 20, 20);
            cardVlg.spacing = 14f;
            cardVlg.childControlWidth = true;
            cardVlg.childControlHeight = false;
            cardVlg.childForceExpandWidth = true;
            cardVlg.childForceExpandHeight = false;
            var cardCsf = card.AddComponent<ContentSizeFitter>();
            cardCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Header Row: Pack Name + Badge
            GameObject headerRow = CreateUIObject("HeaderRow", card.transform);
            headerRow.AddComponent<LayoutElement>().preferredHeight = 56f;
            var titleTmp = CreateTMP("PackTitle", headerRow.transform, antonFont, pack.displayName, 44f,
                textOnPrimary, TextAlignmentOptions.MidlineLeft, cleanArcadeMat);
            titleTmp.rectTransform.anchorMin = new Vector2(0f, 0f);
            titleTmp.rectTransform.anchorMax = new Vector2(0.68f, 1f);
            titleTmp.rectTransform.offsetMin = Vector2.zero;
            titleTmp.rectTransform.offsetMax = Vector2.zero;

            var badgeGo = CreateSticker("BadgeTag", headerRow.transform, neoSticker, neoFrame,
                accentCol, inkCol, Vector2.zero, 2.5f);
            RectTransform bdRt = badgeGo.GetComponent<RectTransform>();
            bdRt.anchorMin = new Vector2(1f, 0.5f);
            bdRt.anchorMax = new Vector2(1f, 0.5f);
            bdRt.pivot = new Vector2(1f, 0.5f);
            bdRt.anchoredPosition = new Vector2(0f, 2f);
            bdRt.sizeDelta = new Vector2(210f, 44f);
            var badgeTmp = CreateTMP("BadgeText", badgeGo.transform, oswaldFont, pack.GetDisplayBadge(), 24f,
                Color.white, TextAlignmentOptions.Center, cleanOswaldMat);
            StretchFull(badgeTmp.rectTransform);

            // 4-Item Live Preview Strip (tappable thumbnails!)
            GameObject previewRow = CreateUIObject("PreviewStrip", card.transform);
            previewRow.AddComponent<LayoutElement>().preferredHeight = 132f;
            var pvHlg = previewRow.AddComponent<HorizontalLayoutGroup>();
            pvHlg.spacing = 14f;
            pvHlg.childAlignment = TextAnchor.MiddleCenter;
            pvHlg.childControlWidth = true;
            pvHlg.childControlHeight = true;
            pvHlg.childForceExpandWidth = true;
            pvHlg.childForceExpandHeight = true;

            // Expandable Single-Items Drawer (collapsed by default)
            GameObject singlesDrawer = CreateUIObject("SinglesDrawer", card.transform);
            var sdVlg = singlesDrawer.AddComponent<VerticalLayoutGroup>();
            sdVlg.spacing = 10f;
            sdVlg.padding = new RectOffset(0, 0, 8, 4);
            sdVlg.childControlWidth = true;
            sdVlg.childControlHeight = false;
            sdVlg.childForceExpandWidth = true;
            sdVlg.childForceExpandHeight = false;
            singlesDrawer.SetActive(false);

            // Action Row: TRY 1 RUN | ITEMS v | <s>$4.46</s> $2.49
            GameObject actionRow = CreateUIObject("ActionRow", card.transform);
            actionRow.AddComponent<LayoutElement>().preferredHeight = 84f;

            var tryBtn = CreateButton("TryAdButton", actionRow.transform, neoSticker, neoFrame,
                oswaldFont, "  TRY 1 RUN", 24f, Hex("#2EA8FF"), Color.white, inkCol, shadowCol,
                new Vector2(226f, 70f), new Vector2(5f, -5f), -1.0f, cleanOswaldMat);
            RectTransform trBtnRt = tryBtn.GetComponent<RectTransform>();
            trBtnRt.anchorMin = new Vector2(0f, 0.5f);
            trBtnRt.anchorMax = new Vector2(0f, 0.5f);
            trBtnRt.pivot = new Vector2(0f, 0.5f);
            trBtnRt.anchoredPosition = new Vector2(0f, 0f);
            var trIcon = CreateImage("AdIcon", tryBtn.transform, adPlayIcon, true);
            trIcon.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            trIcon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            trIcon.rectTransform.anchoredPosition = new Vector2(26f, 0f);
            trIcon.rectTransform.sizeDelta = new Vector2(36f, 36f);

            var toggleBtn = CreateButton("ToggleSinglesButton", actionRow.transform, neoSticker, neoFrame,
                oswaldFont, "ITEMS v", 24f, primaryBg, textOnPrimary, inkCol, shadowCol,
                new Vector2(158f, 70f), new Vector2(5f, -5f), 0.8f, cleanOswaldMat);
            RectTransform tgRt = toggleBtn.GetComponent<RectTransform>();
            tgRt.anchorMin = new Vector2(0.5f, 0.5f);
            tgRt.anchorMax = new Vector2(0.5f, 0.5f);
            tgRt.anchoredPosition = new Vector2(-46f, 0f);

            var anchorTmp = CreateTMP("AnchorTotalText", actionRow.transform, oswaldFont, $"<s>{pack.GetAnchorTotalLabel()}</s>", 26f,
                new Color(textOnPrimary.r, textOnPrimary.g, textOnPrimary.b, 0.65f), TextAlignmentOptions.MidlineRight, cleanOswaldMat);
            anchorTmp.rectTransform.anchorMin = new Vector2(1f, 0.5f);
            anchorTmp.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            anchorTmp.rectTransform.pivot = new Vector2(1f, 0.5f);
            anchorTmp.rectTransform.anchoredPosition = new Vector2(-232f, 0f);
            anchorTmp.rectTransform.sizeDelta = new Vector2(120f, 44f);

            var bundleBtn = CreateButton("BuyBundleButton", actionRow.transform, neoSticker, neoFrame,
                antonFont, pack.priceLabel, 36f, Hex("#1CC962"), Color.white, inkCol, shadowCol,
                new Vector2(216f, 74f), new Vector2(6f, -6f), -1.0f, cleanArcadeMat);
            RectTransform bbRt = bundleBtn.GetComponent<RectTransform>();
            bbRt.anchorMin = new Vector2(1f, 0.5f);
            bbRt.anchorMax = new Vector2(1f, 0.5f);
            bbRt.pivot = new Vector2(1f, 0.5f);
            bbRt.anchoredPosition = new Vector2(0f, 0f);

            // Reorder so drawer expands cleanly BELOW action row
            singlesDrawer.transform.SetAsLastSibling();

            // Populate Pack Binding
            packBindingsProp.InsertArrayElementAtIndex(index);
            var pb = packBindingsProp.GetArrayElementAtIndex(index);
            pb.FindPropertyRelative("pack").objectReferenceValue = pack;
            pb.FindPropertyRelative("root").objectReferenceValue = card;
            pb.FindPropertyRelative("titleText").objectReferenceValue = titleTmp;
            pb.FindPropertyRelative("badgeText").objectReferenceValue = badgeTmp;
            pb.FindPropertyRelative("anchorTotalText").objectReferenceValue = anchorTmp;
            pb.FindPropertyRelative("bundlePriceText").objectReferenceValue = bundleBtn.GetComponentInChildren<TMP_Text>();
            pb.FindPropertyRelative("buyBundleButton").objectReferenceValue = bundleBtn;
            pb.FindPropertyRelative("buyBundleLabel").objectReferenceValue = bundleBtn.GetComponentInChildren<TMP_Text>();
            pb.FindPropertyRelative("tryAdButton").objectReferenceValue = tryBtn;
            pb.FindPropertyRelative("tryAdLabel").objectReferenceValue = tryBtn.GetComponentInChildren<TMP_Text>();
            pb.FindPropertyRelative("toggleItemsButton").objectReferenceValue = toggleBtn;
            pb.FindPropertyRelative("singleItemsContainer").objectReferenceValue = singlesDrawer;

            var singlesProp = pb.FindPropertyRelative("singleItemBindings");
            singlesProp.ClearArray();
            int itemCount = pack.items != null ? pack.items.Length : 0;
            for (int j = 0; j < itemCount; j++)
            {
                var item = pack.items[j];
                if (item == null) continue;

                // Preview tile in top strip (tappable to zoom/preview)
                var pvTile = CreateSticker($"PvTile_{item.itemId}", previewRow.transform, neoSticker, neoFrame,
                    Color.Lerp(primaryBg, inkCol, 0.08f), inkCol, Vector2.zero, 0f);
                var pvBtn = pvTile.AddComponent<Button>();
                var pvImg = pvTile.GetComponent<Image>();
                pvImg.raycastTarget = true;
                var pvIcon = CreateImage("Icon", pvTile.transform, item.previewIcon, true);
                pvIcon.rectTransform.anchorMin = new Vector2(0.10f, 0.12f);
                pvIcon.rectTransform.anchorMax = new Vector2(0.90f, 0.88f);
                pvIcon.rectTransform.offsetMin = Vector2.zero;
                pvIcon.rectTransform.offsetMax = Vector2.zero;

                // Single item row inside drawer
                GameObject row = CreateSticker($"Single_{item.itemId}", singlesDrawer.transform, neoSticker, neoFrame,
                    Color.Lerp(primaryBg, inkCol, 0.06f), inkCol, Vector2.zero, 0f);
                row.AddComponent<LayoutElement>().preferredHeight = 76f;

                var sIcon = CreateImage("Icon", row.transform, item.previewIcon, true);
                sIcon.rectTransform.anchorMin = new Vector2(0f, 0.5f);
                sIcon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                sIcon.rectTransform.anchoredPosition = new Vector2(46f, 0f);
                sIcon.rectTransform.sizeDelta = new Vector2(64f, 54f);

                var sName = CreateTMP("Name", row.transform, oswaldFont, item.displayName, 26f,
                    textOnPrimary, TextAlignmentOptions.MidlineLeft, cleanOswaldMat);
                sName.rectTransform.anchorMin = new Vector2(0f, 0f);
                sName.rectTransform.anchorMax = new Vector2(0.68f, 1f);
                sName.rectTransform.offsetMin = new Vector2(92f, 0f);
                sName.rectTransform.offsetMax = Vector2.zero;

                var sBtn = CreateButton("ActionBtn", row.transform, neoSticker, neoFrame,
                    oswaldFont, item.GetEffectiveSinglePriceLabel(), 24f, Hex("#00B8E6"), Color.white, inkCol, shadowCol,
                    new Vector2(180f, 54f), new Vector2(4f, -4f), 0f, cleanOswaldMat);
                RectTransform sbRt = sBtn.GetComponent<RectTransform>();
                sbRt.anchorMin = new Vector2(1f, 0.5f);
                sbRt.anchorMax = new Vector2(1f, 0.5f);
                sbRt.pivot = new Vector2(1f, 0.5f);
                sbRt.anchoredPosition = new Vector2(-12f, 0f);

                singlesProp.InsertArrayElementAtIndex(j);
                var sb = singlesProp.GetArrayElementAtIndex(j);
                sb.FindPropertyRelative("item").objectReferenceValue = item;
                sb.FindPropertyRelative("root").objectReferenceValue = row;
                sb.FindPropertyRelative("icon").objectReferenceValue = sIcon;
                sb.FindPropertyRelative("nameText").objectReferenceValue = sName;
                sb.FindPropertyRelative("priceText").objectReferenceValue = sBtn.GetComponentInChildren<TMP_Text>();
                sb.FindPropertyRelative("buyButton").objectReferenceValue = sBtn;
                sb.FindPropertyRelative("buyButtonBg").objectReferenceValue = sBtn.GetComponent<Image>();
                sb.FindPropertyRelative("statusText").objectReferenceValue = sBtn.GetComponentInChildren<TMP_Text>();
                sb.FindPropertyRelative("previewButton").objectReferenceValue = pvBtn;
            }
        }

        private static ThemePackDefinition[] LoadAllPacksSorted()
        {
            string[] guids = AssetDatabase.FindAssets("t:ThemePackDefinition", new[] { "Assets/Resources/Skins/Packs" });
            var list = new List<ThemePackDefinition>();
            for (int i = 0; i < guids.Length; i++)
            {
                var p = AssetDatabase.LoadAssetAtPath<ThemePackDefinition>(AssetDatabase.GUIDToAssetPath(guids[i]));
                if (p != null) list.Add(p);
            }
            list.Sort((a, b) =>
            {
                if (a.isStarterPack != b.isStarterPack) return a.isStarterPack ? -1 : 1;
                return a.GetPrimaryThemeIndex().CompareTo(b.GetPrimaryThemeIndex());
            });
            return list.ToArray();
        }

        // ------------------------------------------------------------------
        // Compact UI helpers (matching CatchTheFruitSceneBuilder Neo-Pop style)
        // ------------------------------------------------------------------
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

        private static GameObject CreateSticker(string name, Transform parent, Sprite fill, Sprite frame,
            Color bg, Color border, Vector2 shadowOffset, float tiltZ)
        {
            return CreateSticker(name, parent, fill, frame, bg, border, border, shadowOffset, tiltZ);
        }

        private static GameObject CreateSticker(string name, Transform parent, Sprite fill, Sprite frame,
            Color bg, Color border, Color shadowCol, Vector2 shadowOffset, float tiltZ)
        {
            var go = CreateUIObject(name, parent);
            go.GetComponent<RectTransform>().localRotation = Quaternion.Euler(0f, 0f, tiltZ);
            var img = go.AddComponent<Image>();
            img.sprite = fill;
            img.color = bg;
            img.raycastTarget = false;

            if (shadowOffset.sqrMagnitude > 0.01f)
            {
                var sh = go.AddComponent<Shadow>();
                sh.effectColor = new Color(shadowCol.r, shadowCol.g, shadowCol.b, 1f);
                sh.effectDistance = shadowOffset;
                sh.useGraphicAlpha = false;
            }

            if (frame != null)
            {
                var fGo = CreateUIObject("InkFrame", go.transform);
                StretchFull(fGo.GetComponent<RectTransform>());
                var fImg = fGo.AddComponent<Image>();
                fImg.sprite = frame;
                fImg.type = Image.Type.Sliced;
                fImg.color = border;
                fImg.raycastTarget = false;
            }
            return go;
        }

        private static Button CreateTabButton(string name, Transform parent, Sprite fill, Sprite frame,
            TMP_FontAsset font, string label, Color bg, Color txtCol, Color border, Color shadowCol,
            Vector2 pos, Vector2 size, float tiltZ, Material mat)
        {
            var btn = CreateButton(name, parent, fill, frame, font, label, 30f, bg, txtCol, border, shadowCol, size, new Vector2(5f, -5f), tiltZ, mat);
            btn.GetComponent<RectTransform>().anchoredPosition = pos;
            return btn;
        }

        private static Button CreateButton(string name, Transform parent, Sprite fill, Sprite frame,
            TMP_FontAsset font, string label, float fontSize, Color bg, Color txtCol, Color border, Color shadowCol,
            Vector2 size, Vector2 shadowOffset, float tiltZ, Material mat)
        {
            var go = CreateSticker(name, parent, fill, frame, bg, border, shadowCol, shadowOffset, tiltZ);
            go.GetComponent<RectTransform>().sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.raycastTarget = true;
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            if (!string.IsNullOrEmpty(label))
            {
                var tmp = CreateTMP("Label", go.transform, font, label, fontSize, txtCol, TextAlignmentOptions.Center, mat);
                StretchFull(tmp.rectTransform);
            }
            return btn;
        }

        private static Image CreateImage(string name, Transform parent, Sprite sprite, bool preserveAspect)
        {
            var go = CreateUIObject(name, parent);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = preserveAspect;
            img.raycastTarget = false;
            return img;
        }

        private static TMP_Text CreateTMP(string name, Transform parent, TMP_FontAsset font, string text,
            float fontSize, Color color, TextAlignmentOptions align, Material mat)
        {
            var go = CreateUIObject(name, parent);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            if (mat != null) tmp.fontSharedMaterial = mat;
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = Mathf.Max(14f, fontSize * 0.6f);
            tmp.fontSizeMax = fontSize;
            return tmp;
        }

        private static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.white;
        }
    }
}
#endif
