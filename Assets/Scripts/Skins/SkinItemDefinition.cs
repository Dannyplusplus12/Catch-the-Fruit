using System;
using UnityEngine;

namespace CatchTheFruit
{
    public enum SkinItemType
    {
        Basket = 0,
        FruitSet = 1,
        Background = 2,
        CashOutFX = 3
    }

    public enum SkinRarity
    {
        Common = 0,
        Rare = 1,
        Epic = 2
    }

    public enum SkinSource
    {
        DefaultFree = 0,
        IAPOnly = 1,
        GachaOnly = 2
    }

    /// <summary>
    /// Data definition for a single cosmetic skin item (Basket, FruitSet, Background, or CashOutFX).
    /// Create via Assets -> Create -> Catch The Fruit -> Skins -> Skin Item Definition.
    /// </summary>
    [CreateAssetMenu(fileName = "NewSkinItem", menuName = "Catch The Fruit/Skins/Skin Item Definition")]
    public class SkinItemDefinition : ScriptableObject
    {
        [Header("Identity")]
        public string itemId = "skin_item_id";
        public string displayName = "NEW SKIN";
        public SkinItemType itemType = SkinItemType.Basket;
        public SkinRarity rarity = SkinRarity.Common;
        public Sprite previewIcon;

        [Header("Acquisition & Pricing")]
        public SkinSource source = SkinSource.IAPOnly;
        [Tooltip("Anchor price when sold individually (BG/FruitSet/FX = $0.99, Basket = $1.49).")]
        public string singlePriceLabel = "$0.99";
        [Tooltip("Optional Unity IAP product ID for single-item purchase.")]
        public string singleProductId = "";

        [Header("Theme Mapping")]
        [Tooltip("Maps to ThemeManager.Themes index when applicable. Leave -1 if not mapped to a ThemeDefinition.")]
        public int themeIndex = -1;

        [Header("Optional Visual Tint (UI badge/card accent)")]
        public Color rarityAccentColor = Color.clear;

        public float ParseSinglePriceValue()
        {
            return ParsePriceUsd(singlePriceLabel, GetDefaultSinglePriceValue(itemType));
        }

        public string GetEffectiveSinglePriceLabel()
        {
            if (!string.IsNullOrWhiteSpace(singlePriceLabel))
                return singlePriceLabel.Trim();
            return GetDefaultSinglePriceLabel(itemType);
        }

        public string GetEffectiveProductId()
        {
            if (!string.IsNullOrWhiteSpace(singleProductId))
                return singleProductId.Trim();
            return $"com.catchthefruit.skin.{itemId}";
        }

        public static string GetDefaultSinglePriceLabel(SkinItemType type)
        {
            return type == SkinItemType.Basket ? "$1.49" : "$0.99";
        }

        public static float GetDefaultSinglePriceValue(SkinItemType type)
        {
            return type == SkinItemType.Basket ? 1.49f : 0.99f;
        }

        public static float ParsePriceUsd(string label, float fallback)
        {
            if (string.IsNullOrWhiteSpace(label)) return fallback;
            string cleaned = label.Replace("$", "").Replace(",", "").Trim();
            if (float.TryParse(cleaned, System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out float parsed) && parsed >= 0f)
            {
                return parsed;
            }
            return fallback;
        }

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(singlePriceLabel))
            {
                singlePriceLabel = GetDefaultSinglePriceLabel(itemType);
            }
        }
    }
}
