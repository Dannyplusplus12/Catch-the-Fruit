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

        [Header("Configured Coin Packs")]
        [SerializeField] private CoinPackOffer[] coinPacks = new CoinPackOffer[]
        {
            new CoinPackOffer
            {
                productId = "com.catchthefruit.coins_500",
                displayTitle = "500 COINS",
                coinAmount = 500,
                priceLabel = "$0.99",
                badgeTag = "STARTER"
            },
            new CoinPackOffer
            {
                productId = "com.catchthefruit.coins_2000",
                displayTitle = "2,000 COINS",
                coinAmount = 2000,
                priceLabel = "$2.99",
                badgeTag = "POPULAR!"
            },
            new CoinPackOffer
            {
                productId = "com.catchthefruit.coins_5000",
                displayTitle = "5,000 COINS",
                coinAmount = 5000,
                priceLabel = "$5.99",
                badgeTag = "BEST VALUE"
            }
        };

        [Header("Free Ad Coin Reward")]
        [SerializeField] private int freeAdCoinAmount = 150;

        public CoinPackOffer[] CoinPacks => coinPacks;
        public int FreeAdCoinAmount => freeAdCoinAmount;

        /// <summary>
        /// (productId, coinsGranted)
        /// </summary>
        public event Action<string, int> OnCoinsGrantedCelebration;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            InitializePurchasing();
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
    }
}
