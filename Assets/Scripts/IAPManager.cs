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
        public string priceLabel;
        public string badgeTag;
    }

    /// <summary>
    /// Mock-ready In-App Purchase facade for Coin Packs.
    /// Grants coins immediately in Editor/Simulator and exposes clean hooks for Unity IAP.
    /// </summary>
    public class IAPManager : MonoBehaviour
    {
        public static IAPManager Instance { get; private set; }

        private const string FreeAdCoinsDatePrefKey = "CatchTheFruit_FreeAdCoinsDate";
        private const string FreeAdCoinsCountPrefKey = "CatchTheFruit_FreeAdCoinsCount";

        [Header("Configured Coin Packs")]
        [SerializeField] private CoinPackOffer[] coinPacks = new CoinPackOffer[]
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

        [Header("Free Ad Coin Reward")]
        [SerializeField] private int freeAdCoinAmount = 100;
        [SerializeField] private int maxDailyFreeAdCoins = 5;

        private string _lastFreeAdCoinsDate;
        private int _dailyFreeAdCoinsUsed;

        public CoinPackOffer[] CoinPacks => coinPacks;
        public int FreeAdCoinAmount => freeAdCoinAmount;
        public int MaxDailyFreeAdCoins => maxDailyFreeAdCoins;

        public int RemainingDailyFreeAdCoins
        {
            get
            {
                EnsureDailyReset();
                return Mathf.Max(0, maxDailyFreeAdCoins - _dailyFreeAdCoinsUsed);
            }
        }

        public bool CanWatchFreeCoinAd => RemainingDailyFreeAdCoins > 0;

        /// <summary>
        /// (productId, coinsGranted)
        /// </summary>
        public event Action<string, int> OnCoinsGrantedCelebration;

        /// <summary>
        /// Fires when a ThemePackDefinition or Starter Pack purchase succeeds.
        /// </summary>
        public event Action<ThemePackDefinition> OnThemePackPurchased;

        /// <summary>
        /// Fires when a single SkinItemDefinition purchase succeeds.
        /// </summary>
        public event Action<SkinItemDefinition> OnSingleSkinPurchased;

        /// <summary>
        /// Fires when a 1-run Rewarded Ad trial starts for a pack.
        /// </summary>
        public event Action<ThemePackDefinition> OnPackTrialStarted;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            LoadDailyFreeAdCoins();
            InitializePurchasing();
        }

        private void LoadDailyFreeAdCoins()
        {
            _lastFreeAdCoinsDate = PlayerPrefs.GetString(FreeAdCoinsDatePrefKey, string.Empty);
            _dailyFreeAdCoinsUsed = Mathf.Max(0, PlayerPrefs.GetInt(FreeAdCoinsCountPrefKey, 0));
            EnsureDailyReset();
        }

        private void EnsureDailyReset()
        {
            string today = DateTime.Now.ToString("yyyy-MM-dd");
            if (_lastFreeAdCoinsDate != today)
            {
                _lastFreeAdCoinsDate = today;
                _dailyFreeAdCoinsUsed = 0;
                PlayerPrefs.SetString(FreeAdCoinsDatePrefKey, _lastFreeAdCoinsDate);
                PlayerPrefs.SetInt(FreeAdCoinsCountPrefKey, _dailyFreeAdCoinsUsed);
                PlayerPrefs.Save();
            }
        }

        private void InitializePurchasing()
        {
            // TODO: Connect Unity IAP (Unity.Services.Core + UnityEngine.Purchasing):
            // 1. Initialize UnityServices.InitializeAsync()
            // 2. Build ConfigurationBuilder with ProductType.Consumable for each coinPacks[i].productId
            // 3. Call UnityPurchasing.Initialize(listener, builder)
        }

        public void PurchaseCoinPack(int packIndex, Action<bool, int> onComplete = null)
        {
            if (coinPacks == null || packIndex < 0 || packIndex >= coinPacks.Length)
            {
                onComplete?.Invoke(false, 0);
                return;
            }

            CoinPackOffer offer = coinPacks[packIndex];
            PurchaseCoinPack(offer.productId, offer.coinAmount, onComplete);
        }

        public void PurchaseCoinPack(string productId, int coinAmount, Action<bool, int> onComplete = null)
        {
            // TODO: Connect Unity IAP:
            // Replace mock grant below with _storeController.InitiatePurchase(productId)
            // and fulfill EconomyManager.Instance.AddCoins(coinAmount) inside ProcessPurchase(PurchaseEventArgs args).

            if (EconomyManager.Instance != null)
            {
                EconomyManager.Instance.AddCoins(coinAmount);
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayStarfruitFanfare();
            }

            if (JuiceVFXManager.Instance != null)
            {
                JuiceVFXManager.Instance.SpawnCoinSparkle(Vector3.zero, 28);
            }

            Debug.Log($"[IAPManager] Mock IAP purchase succeeded: {productId} (+{coinAmount} Coins).");
            OnCoinsGrantedCelebration?.Invoke(productId, coinAmount);
            onComplete?.Invoke(true, coinAmount);
        }

        public void WatchAdForFreeCoins(Action<bool, int> onComplete = null)
        {
            if (!CanWatchFreeCoinAd)
            {
                onComplete?.Invoke(false, 0);
                return;
            }

            if (AdManager.Instance == null || !AdManager.Instance.IsRewardedAdReady())
            {
                onComplete?.Invoke(false, 0);
                return;
            }

            bool rewardEarned = false;
            AdManager.Instance.ShowRewardedAd(
                onRewardEarned: () =>
                {
                    rewardEarned = true;
                    EnsureDailyReset();
                    _dailyFreeAdCoinsUsed = Mathf.Min(maxDailyFreeAdCoins, _dailyFreeAdCoinsUsed + 1);
                    PlayerPrefs.SetString(FreeAdCoinsDatePrefKey, _lastFreeAdCoinsDate);
                    PlayerPrefs.SetInt(FreeAdCoinsCountPrefKey, _dailyFreeAdCoinsUsed);
                    PlayerPrefs.Save();

                    if (EconomyManager.Instance != null)
                    {
                        EconomyManager.Instance.AddCoins(freeAdCoinAmount);
                    }

                    if (AudioManager.Instance != null)
                    {
                        AudioManager.Instance.PlayStarfruitFanfare();
                    }

                    if (JuiceVFXManager.Instance != null)
                    {
                        JuiceVFXManager.Instance.SpawnCoinSparkle(Vector3.zero, 24);
                    }

                    OnCoinsGrantedCelebration?.Invoke("rewarded_ad_coins", freeAdCoinAmount);
                    onComplete?.Invoke(true, freeAdCoinAmount);
                },
                onAdClosed: () =>
                {
                    if (!rewardEarned)
                    {
                        onComplete?.Invoke(false, 0);
                    }
                }
            );
        }

        // ------------------------------------------------------------------
        // Mock-Ready Cosmetic / Theme Pack IAP Methods
        // ------------------------------------------------------------------
        public void PurchaseThemePack(ThemePackDefinition pack, Action<bool> onComplete = null)
        {
            if (pack == null)
            {
                onComplete?.Invoke(false);
                return;
            }

            if (SkinManager.Instance != null && pack.isStarterPack && SkinManager.Instance.HasPurchasedStarterPack)
            {
                Debug.Log($"[IAPManager] Starter Pack already purchased: {pack.packId}");
                onComplete?.Invoke(false);
                return;
            }

            // TODO: Connect Unity IAP:
            // Replace mock grant below with _storeController.InitiatePurchase(pack.productId)
            // (ProductType.NonConsumable) and fulfill inside ProcessPurchase(PurchaseEventArgs args).

            bool granted = SkinManager.Instance == null || SkinManager.Instance.GrantPack(pack, autoEquipTheme: true);
            if (!granted)
            {
                onComplete?.Invoke(false);
                return;
            }

            int bonusCoins = pack.EffectiveBonusCoins;
            if (bonusCoins > 0 && EconomyManager.Instance != null)
            {
                EconomyManager.Instance.AddCoins(bonusCoins);
                OnCoinsGrantedCelebration?.Invoke(pack.productId, bonusCoins);
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayStarfruitFanfare();
            }

            if (JuiceVFXManager.Instance != null)
            {
                JuiceVFXManager.Instance.SpawnCoinSparkle(Vector3.zero, 28);
            }

            Debug.Log($"[IAPManager] Mock IAP Theme Pack succeeded: {pack.productId} (starter={pack.isStarterPack}, bonusCoins={bonusCoins}, removeInterstitial={pack.EffectiveRemoveForcedInterstitial}).");
            OnThemePackPurchased?.Invoke(pack);
            onComplete?.Invoke(true);
        }

        public void PurchaseSingleSkinItem(SkinItemDefinition item, Action<bool> onComplete = null)
        {
            if (item == null)
            {
                onComplete?.Invoke(false);
                return;
            }

            if (SkinManager.Instance != null && SkinManager.Instance.IsItemOwned(item.itemId))
            {
                onComplete?.Invoke(false);
                return;
            }

            // TODO: Connect Unity IAP:
            // Replace mock grant below with _storeController.InitiatePurchase(item.GetEffectiveProductId())
            // (ProductType.NonConsumable) and fulfill inside ProcessPurchase(PurchaseEventArgs args).

            if (SkinManager.Instance != null)
            {
                SkinManager.Instance.GrantItem(item.itemId, autoEquipIfEmpty: true);
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayEventUnlock();
            }

            if (JuiceVFXManager.Instance != null)
            {
                JuiceVFXManager.Instance.SpawnCoinSparkle(Vector3.zero, 18);
            }

            Debug.Log($"[IAPManager] Mock IAP Single Skin succeeded: {item.GetEffectiveProductId()} ({item.displayName}).");
            OnSingleSkinPurchased?.Invoke(item);
            onComplete?.Invoke(true);
        }

        public void WatchAdForPackTrial(ThemePackDefinition pack, Action<bool> onComplete = null)
        {
            if (pack == null || !pack.allowAdTrial)
            {
                onComplete?.Invoke(false);
                return;
            }

            if (AdManager.Instance == null || !AdManager.Instance.IsRewardedAdReady())
            {
                onComplete?.Invoke(false);
                return;
            }

            bool rewardEarned = false;
            AdManager.Instance.ShowRewardedAd(
                onRewardEarned: () =>
                {
                    rewardEarned = true;
                    bool started = SkinManager.Instance != null && SkinManager.Instance.StartPackTrial(pack);
                    if (started)
                    {
                        if (AudioManager.Instance != null)
                        {
                            AudioManager.Instance.PlayEventUnlock();
                        }
                        OnPackTrialStarted?.Invoke(pack);
                    }
                    onComplete?.Invoke(started);
                },
                onAdClosed: () =>
                {
                    if (!rewardEarned)
                    {
                        onComplete?.Invoke(false);
                    }
                }
            );
        }
    }
}
