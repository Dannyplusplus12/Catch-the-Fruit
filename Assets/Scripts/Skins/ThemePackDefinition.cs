using System;
using UnityEngine;

namespace CatchTheFruit
{
    /// <summary>
    /// Data definition for a Theme Pack bundle (up to 4 items: Basket + FruitSet + Background + CashOutFX)
    /// or the one-time Starter Pack.
    /// Create via Assets -> Create -> Catch The Fruit -> Skins -> Theme Pack Definition.
    /// </summary>
    [CreateAssetMenu(fileName = "NewThemePack", menuName = "Catch The Fruit/Skins/Theme Pack Definition")]
    public class ThemePackDefinition : ScriptableObject
    {
        public const int MaxItemsPerPack = 4;

        [Header("Identity")]
        public string packId = "pack_id";
        public string productId = "com.catchthefruit.pack_id";
        public string displayName = "THEME PACK";
        public string priceLabel = "$2.49";
        public string badgeTag = "SAVE ~44%";

        [Header("Starter Pack Options")]
        [Tooltip("If true: priced at $0.99, one-time purchase, grants bonusCoins and removes forced interstitials.")]
        public bool isStarterPack = false;
        public int bonusCoins = 1500;
        public bool removeForcedInterstitial = true;

        [Header("Bundle Contents (Max 4: Basket, FruitSet, Background, CashOutFX)")]
        public SkinItemDefinition[] items = new SkinItemDefinition[0];

        [Header("Ad Trial")]
        [Tooltip("Allow watching 1 Rewarded Ad to try this pack for the next 1 run.")]
        public bool allowAdTrial = true;

        public int EffectiveBonusCoins => isStarterPack ? Mathf.Max(0, bonusCoins) : 0;
        public bool EffectiveRemoveForcedInterstitial => isStarterPack && removeForcedInterstitial;

        public float ParseBundlePriceValue()
        {
            float fallback = isStarterPack ? 0.99f : 2.49f;
            return SkinItemDefinition.ParsePriceUsd(priceLabel, fallback);
        }

        public float GetAnchorTotalPrice()
        {
            if (items == null || items.Length == 0) return 0f;
            float sum = 0f;
            int count = Mathf.Min(items.Length, MaxItemsPerPack);
            for (int i = 0; i < count; i++)
            {
                if (items[i] != null)
                {
                    sum += items[i].ParseSinglePriceValue();
                }
            }
            return sum;
        }

        public string GetAnchorTotalLabel()
        {
            float total = GetAnchorTotalPrice();
            return total > 0f ? $"${total:0.00}" : string.Empty;
        }

        public int GetSavingsPercent()
        {
            float anchor = GetAnchorTotalPrice();
            float bundle = ParseBundlePriceValue();
            if (anchor <= 0.01f || bundle >= anchor) return 0;
            return Mathf.RoundToInt((1f - (bundle / anchor)) * 100f);
        }

        public string GetDisplayBadge()
        {
            if (!string.IsNullOrWhiteSpace(badgeTag)) return badgeTag.Trim();
            if (isStarterPack) return "ONE-TIME!";
            int pct = GetSavingsPercent();
            return pct > 0 ? $"SAVE ~{pct}%" : string.Empty;
        }

        public int GetPrimaryThemeIndex()
        {
            if (items == null) return -1;
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i] != null && items[i].themeIndex >= 0)
                    return items[i].themeIndex;
            }
            return -1;
        }

        public bool ContainsItem(string itemId)
        {
            if (items == null || string.IsNullOrEmpty(itemId)) return false;
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i] != null && string.Equals(items[i].itemId, itemId, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        private void OnValidate()
        {
            if (items != null && items.Length > MaxItemsPerPack)
            {
                Array.Resize(ref items, MaxItemsPerPack);
            }
            if (isStarterPack)
            {
                if (string.IsNullOrWhiteSpace(priceLabel) || priceLabel == "$2.49")
                    priceLabel = "$0.99";
                if (bonusCoins <= 0)
                    bonusCoins = 1500;
            }
        }
    }
}
