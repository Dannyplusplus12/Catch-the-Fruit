using System;
using UnityEngine;

namespace CatchTheFruit
{
    [Serializable]
    public struct CoinPackOffer
    {
        public string productId;
        public string displayTitle;
        public int coinAmount;
        [Tooltip("Fallback label shown only while Store prices are loading or in offline Editor mode.")]
        public string priceLabel;
        public string badgeTag;
    }

    /// <summary>
    /// Single source of truth for ALL Ad IDs, Privacy Settings, and IAP Product IDs.
    /// Asset location: Assets/Resources/MonetizationConfig.asset
    /// Fill in your real Production IDs here before building Release APK/AAB/IPA.
    /// </summary>
    [CreateAssetMenu(fileName = "MonetizationConfig", menuName = "Catch The Fruit/Monetization Config")]
    public class MonetizationConfig : ScriptableObject
    {
        public const string ResourcesPath = "MonetizationConfig";

        [Header("=== RELEASE MODE SWITCHES ===")]
        [Tooltip("KEEP TRUE while developing & testing! Flip to FALSE ONLY when submitting to Google Play / App Store.")]
        public bool useTestAds = true;

        [Tooltip("Allows testing Rewarded Ads & Interstitials in Unity Editor even without internet or real Game IDs.")]
        public bool useEditorOfflineAdFallback = true;

        [Tooltip("Duration (seconds) of simulated ad inside Unity Editor when offline fallback runs.")]
        [Range(0.25f, 5f)]
        public float editorMockAdDuration = 1.2f;

        [Tooltip("In Unity Editor, use Unity IAP Fake Store when real store connection is unavailable. Disabled automatically on Android/iOS builds.")]
        public bool useEditorFakeStoreFallback = true;

        [Header("=== UNITY ADS — TEST IDs (Safe for Dev) ===")]
        [Tooltip("Unity Cloud Dashboard -> Monetization -> Project IDs (Android). Placeholder until you create a Unity Cloud project.")]
        public string androidTestGameId = "1234567";
        public string iOSTestGameId = "1234568";
        public string androidTestRewardedId = "Rewarded_Android";
        public string iOSTestRewardedId = "Rewarded_iOS";
        public string androidTestInterstitialId = "Interstitial_Android";
        public string iOSTestInterstitialId = "Interstitial_iOS";

        [Header("=== UNITY ADS — PRODUCTION IDs (Paste Real IDs Here) ===")]
        [Tooltip("Paste real Android Game ID from Unity Dashboard here before Release.")]
        public string androidProductionGameId = "";
        [Tooltip("Paste real iOS Game ID from Unity Dashboard here before Release.")]
        public string iOSProductionGameId = "";
        public string androidRewardedId = "Rewarded_Android";
        public string iOSRewardedId = "Rewarded_iOS";
        public string androidInterstitialId = "Interstitial_Android";
        public string iOSInterstitialId = "Interstitial_iOS";

        [Header("=== AD PACING & PRIVACY (GDPR / CCPA / iOS) ===")]
        [Tooltip("Initial retry delay (seconds) after an ad load failure (exponential backoff).")]
        public float reloadRetryDelaySeconds = 5f;
        public float maxReloadRetryDelaySeconds = 30f;

        [Tooltip("Used only if DifficultyDirector is absent from the scene.")]
        public int fallbackMinRunsBeforeInterstitial = 2;
        public float fallbackInterstitialCooldownSeconds = 90f;

        [Tooltip("If true, sends gdpr.consent=false / privacy.consent=false until the player explicitly opts in via SetPrivacyConsent().")]
        public bool requireExplicitPrivacyConsent = false;
        [Tooltip("Optional link to your published Privacy Policy (required by Google Play & App Store).")]
        public string privacyPolicyUrl = "";

        [Header("=== IAP — STORE IDENTIFIERS & CATALOG ===")]
        [Tooltip("Reference package/bundle ID you will configure in Project Settings + Play Console + App Store Connect.")]
        public string recommendedBundleId = "com.yourstudio.catchthefruit";

        [Tooltip("If true, registers a standalone non-consumable Remove Ads SKU in addition to the Starter Pack.")]
        public bool registerStandaloneRemoveAds = true;
        public string standaloneRemoveAdsProductId = "com.catchthefruit.remove_ads";
        public string standaloneRemoveAdsFallbackPrice = "$1.99";

        [Tooltip("Beginner-friendly default: FALSE registers only Coin Packs + Theme Packs + Remove Ads (~12 SKUs). Enable TRUE only if you create every single skin SKU on Google Play & App Store Connect.")]
        public bool registerSingleSkinsInStore = false;

        [Tooltip("WARNING: Local receipt validation is NOT configured for Apple StoreKit 2. For high-value economy games, add server-side receipt validation (Apple App Store Server API / Google Play Developer API).")]
        [TextArea(2, 4)]
        public string securityNote = "Client-side fulfillment is active (no backend server). Non-consumables restore via StoreController.RestoreTransactions / FetchPurchases.";

        [Header("=== IAP — CONSUMABLE COIN PACKS ===")]
        public CoinPackOffer[] coinPacks = new CoinPackOffer[]
        {
            new CoinPackOffer
            {
                productId = "com.catchthefruit.coins_750",
                displayTitle = "750 COINS",
                coinAmount = 750,
                priceLabel = "$0.49",
                badgeTag = "STARTER"
            },
            new CoinPackOffer
            {
                productId = "com.catchthefruit.coins_1800",
                displayTitle = "1,800 COINS",
                coinAmount = 1800,
                priceLabel = "$0.99",
                badgeTag = "POPULAR!"
            },
            new CoinPackOffer
            {
                productId = "com.catchthefruit.coins_6500",
                displayTitle = "6,500 COINS",
                coinAmount = 6500,
                priceLabel = "$2.99",
                badgeTag = "BEST VALUE"
            }
        };

        [Header("=== FREE REWARDED AD COINS ===")]
        public int freeAdCoinAmount = 100;
        public int maxDailyFreeAdCoins = 5;

        private static MonetizationConfig _cached;

        public static MonetizationConfig LoadOrDefault()
        {
            if (_cached == null)
            {
                _cached = Resources.Load<MonetizationConfig>(ResourcesPath);
            }
            return _cached;
        }

        public string GetActiveGameId(bool isIOS)
        {
            if (useTestAds)
            {
                return (isIOS ? iOSTestGameId : androidTestGameId)?.Trim() ?? string.Empty;
            }
            string prod = (isIOS ? iOSProductionGameId : androidProductionGameId)?.Trim() ?? string.Empty;
            return prod;
        }

        public string GetActiveRewardedId(bool isIOS)
        {
            if (useTestAds)
            {
                return (isIOS ? iOSTestRewardedId : androidTestRewardedId)?.Trim() ?? string.Empty;
            }
            return (isIOS ? iOSRewardedId : androidRewardedId)?.Trim() ?? string.Empty;
        }

        public string GetActiveInterstitialId(bool isIOS)
        {
            if (useTestAds)
            {
                return (isIOS ? iOSTestInterstitialId : androidTestInterstitialId)?.Trim() ?? string.Empty;
            }
            return (isIOS ? iOSInterstitialId : androidInterstitialId)?.Trim() ?? string.Empty;
        }

        public bool HasPlaceholderGameId(bool isIOS)
        {
            string id = GetActiveGameId(isIOS);
            return string.IsNullOrWhiteSpace(id) || id == "1234567" || id == "1234568";
        }
    }
}
