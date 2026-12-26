#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace CatchTheFruit.EditorTools
{
    /// <summary>
    /// Solo-dev helper to generate complete SkinItemDefinition & ThemePackDefinition assets
    /// for ALL 9 themes under Assets/Resources/Skins with real sprite previewIcon wiring.
    /// </summary>
    public static class SkinCatalogGenerator
    {
        private const string OutputRoot = "Assets/Resources/Skins";

        [MenuItem("Catch The Fruit/Skins/Generate Sample Catalog Assets")]
        public static void GenerateSampleCatalog()
        {
            EnsureFolder(OutputRoot);
            EnsureFolder(OutputRoot + "/Items");
            EnsureFolder(OutputRoot + "/Packs");

            Sprite defaultApple = LoadSprite("Assets/Sprites/Apple.png");
            Sprite defaultStar = LoadSprite("Assets/Sprites/GoldenStarfruit.png");
            Sprite fxSpark = LoadSprite("Assets/Sprites/Events/EventShockwaveRing.png") ?? LoadSprite("Assets/Sprites/UI_Starburst.png");

            // ------------------------------------------------------------------
            // 0. DefaultFree — Theme 0: SUNBURST MARKET
            // ------------------------------------------------------------------
            CreateOrUpdateItem("Skin_Sunburst_Basket", "sunburst_basket", "SUNBURST BASKET",
                SkinItemType.Basket, SkinRarity.Common, SkinSource.DefaultFree, "$1.49", 0,
                LoadSprite("Assets/Sprites/Themes/Basket_SunburstMarket.png") ?? LoadSprite("Assets/Sprites/Basket.png"));
            CreateOrUpdateItem("Skin_Sunburst_BG", "sunburst_bg", "SUNBURST SKY",
                SkinItemType.Background, SkinRarity.Common, SkinSource.DefaultFree, "$0.99", 0,
                LoadSprite("Assets/Sprites/Themes/Bg_SunburstMarket.png") ?? LoadSprite("Assets/Sprites/BgGradient.png"));

            // ------------------------------------------------------------------
            // 1. Starter Pack — Theme 1: NEON ARCADE ($0.99, +1500 coins, No Forced Interstitial)
            // ------------------------------------------------------------------
            CreateThemePackSet(
                prefix: "Neon",
                packFileName: "Pack_Starter_Neon",
                packId: "pack_starter_neon",
                productId: "com.catchthefruit.starter_neon",
                packDisplayName: "NEON STARTER",
                priceLabel: "$0.99",
                badgeTag: "ONE-TIME • NO ADS",
                isStarterPack: true,
                bonusCoins: 1500,
                removeForcedInterstitial: true,
                allowAdTrial: true,
                themeIndex: 1,
                basketSprite: LoadSprite("Assets/Sprites/Themes/Basket_NeonArcade.png"),
                fruitSprite: defaultStar,
                bgSprite: LoadSprite("Assets/Sprites/Themes/Bg_NeonArcade.png"),
                fxSprite: fxSpark,
                basketRarity: SkinRarity.Rare,
                itemNames: ("NEON BASKET", "NEON FRUITS", "NEON ARCADE BG", "NEON ZAP FX"),
                itemFileNames: ("Skin_Neon_Basket", "Skin_Neon_FruitSet", "Skin_Neon_BG", "Skin_Neon_FX"),
                itemIds: ("neon_basket", "neon_fruits", "neon_bg", "neon_fx")
            );

            // ------------------------------------------------------------------
            // 2. Theme 2: MANGA ZINE ($2.49)
            // ------------------------------------------------------------------
            CreateThemePackSet(
                prefix: "Manga",
                packFileName: "Pack_MangaZine",
                packId: "pack_manga_zine",
                productId: "com.catchthefruit.pack_manga_zine",
                packDisplayName: "MANGA ZINE",
                priceLabel: "$2.49",
                badgeTag: "SAVE ~44%",
                isStarterPack: false,
                bonusCoins: 0,
                removeForcedInterstitial: false,
                allowAdTrial: true,
                themeIndex: 2,
                basketSprite: LoadSprite("Assets/Sprites/Themes/Basket_MangaZine.png"),
                fruitSprite: defaultApple,
                bgSprite: LoadSprite("Assets/Sprites/Themes/Bg_MangaZine.png"),
                fxSprite: fxSpark,
                basketRarity: SkinRarity.Epic,
                itemNames: ("MANGA BASKET", "INK FRUITS", "MANGA PAGE BG", "HALFTONE POW FX"),
                itemFileNames: ("Skin_Manga_Basket", "Skin_Manga_FruitSet", "Skin_Manga_BG", "Skin_Manga_FX"),
                itemIds: ("manga_basket", "manga_fruits", "manga_bg", "manga_fx")
            );

            // ------------------------------------------------------------------
            // 3. Theme 3: MATCHA BAKERY ($2.49)
            // ------------------------------------------------------------------
            CreateThemePackSet(
                prefix: "Matcha",
                packFileName: "Pack_MatchaBakery",
                packId: "pack_matcha_bakery",
                productId: "com.catchthefruit.pack_matcha_bakery",
                packDisplayName: "MATCHA BAKERY",
                priceLabel: "$2.49",
                badgeTag: "SAVE ~44%",
                isStarterPack: false,
                bonusCoins: 0,
                removeForcedInterstitial: false,
                allowAdTrial: true,
                themeIndex: 3,
                basketSprite: LoadSprite("Assets/Sprites/Themes/Basket_MatchaBakery.png"),
                fruitSprite: LoadSprite("Assets/Sprites/Themes/Fruits_MatchaBakery/Strawberry.png") ?? defaultApple,
                bgSprite: LoadSprite("Assets/Sprites/Themes/Bg_MatchaBakery.png"),
                fxSprite: fxSpark,
                basketRarity: SkinRarity.Rare,
                itemNames: ("MATCHA BASKET", "BAKERY FRUITS", "MATCHA CAFE BG", "MATCHA LEAF FX"),
                itemFileNames: ("Skin_Matcha_Basket", "Skin_Matcha_FruitSet", "Skin_Matcha_BG", "Skin_Matcha_FX"),
                itemIds: ("matcha_basket", "matcha_fruits", "matcha_bg", "matcha_fx")
            );

            // ------------------------------------------------------------------
            // 4. Theme 4: PIXEL ARCADE ($2.49)
            // ------------------------------------------------------------------
            CreateThemePackSet(
                prefix: "Pixel",
                packFileName: "Pack_PixelArcade",
                packId: "pack_pixel_arcade",
                productId: "com.catchthefruit.pack_pixel_arcade",
                packDisplayName: "PIXEL ARCADE",
                priceLabel: "$2.49",
                badgeTag: "SAVE ~44%",
                isStarterPack: false,
                bonusCoins: 0,
                removeForcedInterstitial: false,
                allowAdTrial: true,
                themeIndex: 4,
                basketSprite: LoadSprite("Assets/Sprites/Themes/Basket_PixelArcade.png"),
                fruitSprite: LoadSprite("Assets/Sprites/Themes/Fruits_PixelArcade/Apple.png") ?? defaultApple,
                bgSprite: LoadSprite("Assets/Sprites/Themes/Bg_PixelArcade.png"),
                fxSprite: fxSpark,
                basketRarity: SkinRarity.Rare,
                itemNames: ("PIXEL BASKET", "8-BIT FRUITS", "PIXEL NIGHT BG", "PIXEL BURST FX"),
                itemFileNames: ("Skin_Pixel_Basket", "Skin_Pixel_FruitSet", "Skin_Pixel_BG", "Skin_Pixel_FX"),
                itemIds: ("pixel_basket", "pixel_fruits", "pixel_bg", "pixel_fx")
            );

            // ------------------------------------------------------------------
            // 5. Theme 5: CLAY STUDIO ($2.49)
            // ------------------------------------------------------------------
            CreateThemePackSet(
                prefix: "Clay",
                packFileName: "Pack_ClayStudio",
                packId: "pack_clay_studio",
                productId: "com.catchthefruit.pack_clay_studio",
                packDisplayName: "CLAY STUDIO",
                priceLabel: "$2.49",
                badgeTag: "SAVE ~44%",
                isStarterPack: false,
                bonusCoins: 0,
                removeForcedInterstitial: false,
                allowAdTrial: true,
                themeIndex: 5,
                basketSprite: LoadSprite("Assets/Sprites/Themes/Basket_ClayStudio.png"),
                fruitSprite: LoadSprite("Assets/Sprites/Themes/Fruits_ClayStudio/Orange.png") ?? defaultApple,
                bgSprite: LoadSprite("Assets/Sprites/Themes/Bg_ClayStudio.png"),
                fxSprite: fxSpark,
                basketRarity: SkinRarity.Rare,
                itemNames: ("CLAY BASKET", "CLAY FRUITS", "CLAY TABLE BG", "CLAY PUFF FX"),
                itemFileNames: ("Skin_Clay_Basket", "Skin_Clay_FruitSet", "Skin_Clay_BG", "Skin_Clay_FX"),
                itemIds: ("clay_basket", "clay_fruits", "clay_bg", "clay_fx")
            );

            // ------------------------------------------------------------------
            // 6. Theme 6: STARLIGHT JELLY ($2.49)
            // ------------------------------------------------------------------
            CreateThemePackSet(
                prefix: "Starlight",
                packFileName: "Pack_StarlightJelly",
                packId: "pack_starlight_jelly",
                productId: "com.catchthefruit.pack_starlight_jelly",
                packDisplayName: "STARLIGHT JELLY",
                priceLabel: "$2.49",
                badgeTag: "EPIC PACK",
                isStarterPack: false,
                bonusCoins: 0,
                removeForcedInterstitial: false,
                allowAdTrial: true,
                themeIndex: 6,
                basketSprite: LoadSprite("Assets/Sprites/Themes/Basket_StarlightJelly.png"),
                fruitSprite: LoadSprite("Assets/Sprites/Themes/Fruits_StarlightJelly/GoldenStarfruit.png") ?? defaultStar,
                bgSprite: LoadSprite("Assets/Sprites/Themes/Bg_StarlightJelly.png"),
                fxSprite: fxSpark,
                basketRarity: SkinRarity.Epic,
                itemNames: ("STARLIGHT BASKET", "JELLY FRUITS", "STARLIGHT BG", "JELLY GLOW FX"),
                itemFileNames: ("Skin_Starlight_Basket", "Skin_Starlight_FruitSet", "Skin_Starlight_BG", "Skin_Starlight_FX"),
                itemIds: ("starlight_basket", "starlight_fruits", "starlight_bg", "starlight_fx")
            );

            // ------------------------------------------------------------------
            // 7. Theme 7: BLOCKY CRAFT ($2.49)
            // ------------------------------------------------------------------
            CreateThemePackSet(
                prefix: "Blocky",
                packFileName: "Pack_BlockyCraft",
                packId: "pack_blocky_craft",
                productId: "com.catchthefruit.pack_blocky_craft",
                packDisplayName: "BLOCKY CRAFT",
                priceLabel: "$2.49",
                badgeTag: "SAVE ~44%",
                isStarterPack: false,
                bonusCoins: 0,
                removeForcedInterstitial: false,
                allowAdTrial: true,
                themeIndex: 7,
                basketSprite: LoadSprite("Assets/Sprites/Themes/Basket_BlockyCraft.png"),
                fruitSprite: LoadSprite("Assets/Sprites/Themes/Fruits_BlockyCraft/Watermelon.png") ?? defaultApple,
                bgSprite: LoadSprite("Assets/Sprites/Themes/Bg_BlockyCraft.png"),
                fxSprite: fxSpark,
                basketRarity: SkinRarity.Rare,
                itemNames: ("BLOCKY BASKET", "VOXEL FRUITS", "BLOCKY MEADOW", "CUBE POP FX"),
                itemFileNames: ("Skin_Blocky_Basket", "Skin_Blocky_FruitSet", "Skin_Blocky_BG", "Skin_Blocky_FX"),
                itemIds: ("blocky_basket", "blocky_fruits", "blocky_bg", "blocky_fx")
            );

            // ------------------------------------------------------------------
            // 8. Theme 8: RIBBON KAWAII ($2.49)
            // ------------------------------------------------------------------
            CreateThemePackSet(
                prefix: "Ribbon",
                packFileName: "Pack_RibbonKawaii",
                packId: "pack_ribbon_kawaii",
                productId: "com.catchthefruit.pack_ribbon_kawaii",
                packDisplayName: "RIBBON KAWAII",
                priceLabel: "$2.49",
                badgeTag: "NEW • ~44%",
                isStarterPack: false,
                bonusCoins: 0,
                removeForcedInterstitial: false,
                allowAdTrial: true,
                themeIndex: 8,
                basketSprite: LoadSprite("Assets/Sprites/Themes/Basket_RibbonKawaii.png"),
                fruitSprite: LoadSprite("Assets/Sprites/Themes/Fruits_RibbonKawaii/Strawberry.png") ?? defaultApple,
                bgSprite: LoadSprite("Assets/Sprites/Themes/Bg_RibbonKawaii.png"),
                fxSprite: fxSpark,
                basketRarity: SkinRarity.Epic,
                itemNames: ("RIBBON BASKET", "KAWAII FRUITS", "PASTEL RIBBON BG", "HEART SPARK FX"),
                itemFileNames: ("Skin_Ribbon_Basket", "Skin_Ribbon_FruitSet", "Skin_Ribbon_BG", "Skin_Ribbon_FX"),
                itemIds: ("ribbon_basket", "ribbon_fruits", "ribbon_bg", "ribbon_fx")
            );

            // ------------------------------------------------------------------
            // GachaOnly Items (Common / Rare / Epic — real preview icons wired)
            // ------------------------------------------------------------------
            CreateOrUpdateItem("Skin_Gacha_C_MatchaBasket", "gacha_matcha_basket", "MINI MATCHA",
                SkinItemType.Basket, SkinRarity.Common, SkinSource.GachaOnly, "$1.49", -1,
                LoadSprite("Assets/Sprites/Themes/Basket_MatchaBakery.png"));
            CreateOrUpdateItem("Skin_Gacha_C_ClayFX", "gacha_clay_fx", "CLAY POP FX",
                SkinItemType.CashOutFX, SkinRarity.Common, SkinSource.GachaOnly, "$0.99", -1,
                LoadSprite("Assets/Sprites/Themes/Fruits_ClayStudio/Apple.png") ?? fxSpark);
            CreateOrUpdateItem("Skin_Gacha_R_PixelBG", "gacha_pixel_bg", "PIXEL POSTER",
                SkinItemType.Background, SkinRarity.Rare, SkinSource.GachaOnly, "$0.99", -1,
                LoadSprite("Assets/Sprites/Themes/Bg_PixelArcade.png"));
            CreateOrUpdateItem("Skin_Gacha_R_RibbonFruits", "gacha_ribbon_fruits", "RIBBON FRUITS",
                SkinItemType.FruitSet, SkinRarity.Rare, SkinSource.GachaOnly, "$0.99", -1,
                LoadSprite("Assets/Sprites/Themes/Fruits_RibbonKawaii/Banana.png") ?? defaultApple);
            CreateOrUpdateItem("Skin_Gacha_E_StarlightBasket", "gacha_starlight_basket", "NOVA BASKET",
                SkinItemType.Basket, SkinRarity.Epic, SkinSource.GachaOnly, "$1.49", -1,
                LoadSprite("Assets/Sprites/Themes/Basket_StarlightJelly.png"));
            CreateOrUpdateItem("Skin_Gacha_E_JellyFX", "gacha_jelly_fx", "JELLY BURST FX",
                SkinItemType.CashOutFX, SkinRarity.Epic, SkinSource.GachaOnly, "$0.99", -1,
                LoadSprite("Assets/Sprites/Themes/Fruits_StarlightJelly/Strawberry.png") ?? fxSpark);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[SkinCatalogGenerator] Created/updated ALL 9 Theme Packs + 6 Gacha items with real preview icons in Assets/Resources/Skins.");
        }

        [MenuItem("Catch The Fruit/Skins/Ensure Skin & Gacha Managers In Scene")]
        public static void EnsureManagersInScene()
        {
            var skinMgr = Object.FindFirstObjectByType<SkinManager>();
            if (skinMgr == null)
            {
                var go = new GameObject("SkinManager");
                skinMgr = go.AddComponent<SkinManager>();
                Undo.RegisterCreatedObjectUndo(go, "Create SkinManager");
            }

            var gachaMgr = Object.FindFirstObjectByType<GachaManager>();
            if (gachaMgr == null)
            {
                var go = new GameObject("GachaManager");
                gachaMgr = go.AddComponent<GachaManager>();
                Undo.RegisterCreatedObjectUndo(go, "Create GachaManager");
            }

            Selection.activeGameObject = skinMgr.gameObject;
            Debug.Log("[SkinCatalogGenerator] SkinManager and GachaManager are present in the active scene.");
        }

        private static Sprite LoadSprite(string path)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath)) return;
            string parent = Path.GetDirectoryName(assetPath)?.Replace('\\', '/');
            string folderName = Path.GetFileName(assetPath);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            {
                EnsureFolder(parent);
            }
            AssetDatabase.CreateFolder(parent, folderName);
        }

        private static void CreateThemePackSet(
            string prefix,
            string packFileName,
            string packId,
            string productId,
            string packDisplayName,
            string priceLabel,
            string badgeTag,
            bool isStarterPack,
            int bonusCoins,
            bool removeForcedInterstitial,
            bool allowAdTrial,
            int themeIndex,
            Sprite basketSprite,
            Sprite fruitSprite,
            Sprite bgSprite,
            Sprite fxSprite,
            SkinRarity basketRarity,
            (string basket, string fruit, string bg, string fx) itemNames,
            (string basket, string fruit, string bg, string fx) itemFileNames,
            (string basket, string fruit, string bg, string fx) itemIds)
        {
            var basket = CreateOrUpdateItem(itemFileNames.basket, itemIds.basket, itemNames.basket,
                SkinItemType.Basket, basketRarity, SkinSource.IAPOnly, "$1.49", themeIndex, basketSprite);
            var fruit = CreateOrUpdateItem(itemFileNames.fruit, itemIds.fruit, itemNames.fruit,
                SkinItemType.FruitSet, SkinRarity.Rare, SkinSource.IAPOnly, "$0.99", themeIndex, fruitSprite);
            var bg = CreateOrUpdateItem(itemFileNames.bg, itemIds.bg, itemNames.bg,
                SkinItemType.Background, SkinRarity.Rare, SkinSource.IAPOnly, "$0.99", themeIndex, bgSprite);
            var fx = CreateOrUpdateItem(itemFileNames.fx, itemIds.fx, itemNames.fx,
                SkinItemType.CashOutFX, SkinRarity.Rare, SkinSource.IAPOnly, "$0.99", themeIndex, fxSprite);

            CreateOrUpdatePack(
                fileName: packFileName,
                packId: packId,
                productId: productId,
                displayName: packDisplayName,
                priceLabel: priceLabel,
                badgeTag: badgeTag,
                isStarterPack: isStarterPack,
                bonusCoins: bonusCoins,
                removeForcedInterstitial: removeForcedInterstitial,
                allowAdTrial: allowAdTrial,
                items: new[] { basket, fruit, bg, fx }
            );
        }

        private static SkinItemDefinition CreateOrUpdateItem(
            string fileName,
            string itemId,
            string displayName,
            SkinItemType type,
            SkinRarity rarity,
            SkinSource source,
            string singlePrice,
            int themeIndex,
            Sprite previewIcon)
        {
            string path = $"{OutputRoot}/Items/{fileName}.asset";
            var asset = AssetDatabase.LoadAssetAtPath<SkinItemDefinition>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<SkinItemDefinition>();
                AssetDatabase.CreateAsset(asset, path);
            }

            asset.itemId = itemId;
            asset.displayName = displayName;
            asset.itemType = type;
            asset.rarity = rarity;
            asset.source = source;
            asset.singlePriceLabel = singlePrice;
            asset.singleProductId = $"com.catchthefruit.skin.{itemId}";
            asset.themeIndex = themeIndex;
            if (previewIcon != null)
            {
                asset.previewIcon = previewIcon;
            }
            asset.rarityAccentColor = GetRarityColor(rarity);

            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static Color GetRarityColor(SkinRarity rarity)
        {
            switch (rarity)
            {
                case SkinRarity.Common: return new Color(0.18f, 0.80f, 0.44f, 1f);
                case SkinRarity.Rare: return new Color(0.00f, 0.72f, 0.90f, 1f);
                case SkinRarity.Epic: return new Color(0.78f, 0.24f, 1.00f, 1f);
                default: return Color.white;
            }
        }

        private static ThemePackDefinition CreateOrUpdatePack(
            string fileName,
            string packId,
            string productId,
            string displayName,
            string priceLabel,
            string badgeTag,
            bool isStarterPack,
            int bonusCoins,
            bool removeForcedInterstitial,
            bool allowAdTrial,
            SkinItemDefinition[] items)
        {
            string path = $"{OutputRoot}/Packs/{fileName}.asset";
            var asset = AssetDatabase.LoadAssetAtPath<ThemePackDefinition>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<ThemePackDefinition>();
                AssetDatabase.CreateAsset(asset, path);
            }

            asset.packId = packId;
            asset.productId = productId;
            asset.displayName = displayName;
            asset.priceLabel = priceLabel;
            asset.badgeTag = badgeTag;
            asset.isStarterPack = isStarterPack;
            asset.bonusCoins = bonusCoins;
            asset.removeForcedInterstitial = removeForcedInterstitial;
            asset.allowAdTrial = allowAdTrial;
            asset.items = items;

            EditorUtility.SetDirty(asset);
            return asset;
        }
    }
}
#endif
