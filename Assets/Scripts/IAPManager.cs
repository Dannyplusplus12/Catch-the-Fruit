using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Purchasing;

namespace CatchTheFruit
{
    /// <summary>
    /// Production Unity IAP v5 (com.unity.purchasing 5.6+) manager.
    /// Uses StoreController -> Connect() -> FetchProducts() -> FetchPurchases(),
    /// two-step fulfillment (OnPurchasePending -> Grant -> ConfirmPurchase),
    /// localized store prices, Restore Purchases (iOS/Android), duplicate-tap protection,
    /// and an optional Editor-only Fake Store fallback.
    ///
    /// SECURITY WARNING: Fulfillment is currently client-side (no backend server).
    /// Before scaling a high-value economy, add server-side receipt validation:
    ///   - Google Play: CrossPlatformValidator(GooglePlayTangle.Data(), Application.identifier) or Play Developer API.
    ///   - Apple StoreKit 2: Send order.Info.Apple?.jwsRepresentation to your backend for App Store Server API verification.
    /// </summary>
    public class IAPManager : MonoBehaviour
    {
        public static IAPManager Instance { get; private set; }

        private const string FreeAdCoinsDatePrefKey = "CatchTheFruit_FreeAdCoinsDate";
        private const string FreeAdCoinsCountPrefKey = "CatchTheFruit_FreeAdCoinsCount";
        private const string ProcessedTxPrefKey = "CatchTheFruit_ProcessedIapTx_v1";

        [Header("Centralized Config (Single Source of Truth)")]
        [Tooltip("Auto-loads Assets/Resources/MonetizationConfig.asset if left empty.")]
        [SerializeField] private MonetizationConfig config;

        [Header("Fallback Coin Packs (Used only if MonetizationConfig is missing)")]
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

        private StoreController _store;
        private bool _isConnecting;
        private bool _isStoreConnected;
        private bool _isProductsLoaded;
        private bool _isPurchaseInProgress;
        private bool _isDestroyed;

        private string _activeProductId;
        private Action<bool> _pendingSimpleCallback;
        private Action<bool, int> _pendingCoinCallback;
        private int _pendingCoinAmount;

        private readonly Dictionary<string, Product> _productsById = new Dictionary<string, Product>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, CoinPackOffer> _coinOfferByProductId = new Dictionary<string, CoinPackOffer>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, ThemePackDefinition> _themePackByProductId = new Dictionary<string, ThemePackDefinition>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, SkinItemDefinition> _singleSkinByProductId = new Dictionary<string, SkinItemDefinition>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _processedTxIds = new HashSet<string>(StringComparer.Ordinal);

        [Serializable]
        private class TxListWrapper
        {
            public List<string> ids = new List<string>();
        }

        private string _lastFreeAdCoinsDate;
        private int _dailyFreeAdCoinsUsed;

        public CoinPackOffer[] CoinPacks => config != null && config.coinPacks != null && config.coinPacks.Length > 0
            ? config.coinPacks
            : coinPacks;

        public int FreeAdCoinAmount => config != null ? Mathf.Max(1, config.freeAdCoinAmount) : freeAdCoinAmount;
        public int MaxDailyFreeAdCoins => config != null ? Mathf.Max(1, config.maxDailyFreeAdCoins) : maxDailyFreeAdCoins;

        public string StandaloneRemoveAdsProductId => config != null
            ? config.standaloneRemoveAdsProductId
            : "com.catchthefruit.remove_ads";

        public string StandaloneRemoveAdsFallbackPrice => config != null
            ? config.standaloneRemoveAdsFallbackPrice
            : "$1.99";

        public bool IsStoreInitialized => _isStoreConnected && _isProductsLoaded;
        public bool IsPurchaseInProgress => _isPurchaseInProgress;

        public int RemainingDailyFreeAdCoins
        {
            get
            {
                EnsureDailyReset();
                return Mathf.Max(0, MaxDailyFreeAdCoins - _dailyFreeAdCoinsUsed);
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
        /// Fires when the standalone Remove Ads non-consumable purchase succeeds or is restored.
        /// </summary>
        public event Action OnRemoveAdsPurchased;

        /// <summary>
        /// Fires when a 1-run Rewarded Ad trial starts for a pack.
        /// </summary>
        public event Action<ThemePackDefinition> OnPackTrialStarted;

        /// <summary>
        /// Fires when real localized prices have been fetched from Google Play / App Store.
        /// </summary>
        public event Action OnPricesUpdated;

        /// <summary>
        /// Fires status messages for UI toasts (e.g. pending/deferred, cancelled, failed, restored).
        /// </summary>
        public event Action<string> OnPurchaseStatusMessage;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (config == null)
            {
                config = MonetizationConfig.LoadOrDefault();
            }

            LoadDailyFreeAdCoins();
            LoadProcessedTransactions();
            RebuildProductLookups();
            _ = InitializePurchasingAsync();
        }

        private void OnDestroy()
        {
            _isDestroyed = true;
            if (_store != null)
            {
                _store.OnStoreConnected -= HandleStoreConnected;
                _store.OnStoreDisconnected -= HandleStoreDisconnected;
                _store.OnProductsFetched -= HandleProductsFetched;
                _store.OnProductsFetchFailed -= HandleProductsFetchFailed;
                _store.OnPurchasesFetched -= HandlePurchasesFetched;
                _store.OnPurchasesFetchFailed -= HandlePurchasesFetchFailed;
                _store.OnPurchasePending -= HandlePurchasePending;
                _store.OnPurchaseConfirmed -= HandlePurchaseConfirmed;
                _store.OnPurchaseFailed -= HandlePurchaseFailed;
                _store.OnPurchaseDeferred -= HandlePurchaseDeferred;
                _store.OnCheckEntitlement -= HandleCheckEntitlement;
                _store.OnAuthAccountChanged -= HandleAuthAccountChanged;
            }
            if (Instance == this)
            {
                Instance = null;
            }
        }

        // ------------------------------------------------------------------
        // Localized Price Lookup
        // ------------------------------------------------------------------
        /// <summary>
        /// Returns the real store price & currency (e.g. "25.000 ₫", "$0.99", "€1.09") if loaded,
        /// otherwise falls back to the configured static label.
        /// </summary>
        public string GetLocalizedPrice(string productId, string fallbackLabel)
        {
            if (!string.IsNullOrEmpty(productId) && _productsById.TryGetValue(productId, out Product product))
            {
                string localized = product?.metadata?.localizedPriceString;
                if (!string.IsNullOrWhiteSpace(localized))
                {
                    return localized;
                }
            }
            return fallbackLabel ?? string.Empty;
        }

        // ------------------------------------------------------------------
        // Unity IAP v5 Initialization
        // ------------------------------------------------------------------
        private async Task InitializePurchasingAsync()
        {
            if (_isConnecting || _isStoreConnected) return;
            _isConnecting = true;

            try
            {
                _store = UnityIAPServices.StoreController();

                // Subscribe to ALL events BEFORE calling Connect() so pending orders from a prior session aren't missed.
                _store.OnStoreConnected += HandleStoreConnected;
                _store.OnStoreDisconnected += HandleStoreDisconnected;
                _store.OnProductsFetched += HandleProductsFetched;
                _store.OnProductsFetchFailed += HandleProductsFetchFailed;
                _store.OnPurchasesFetched += HandlePurchasesFetched;
                _store.OnPurchasesFetchFailed += HandlePurchasesFetchFailed;
                _store.OnPurchasePending += HandlePurchasePending;
                _store.OnPurchaseConfirmed += HandlePurchaseConfirmed;
                _store.OnPurchaseFailed += HandlePurchaseFailed;
                _store.OnPurchaseDeferred += HandlePurchaseDeferred;
                _store.OnCheckEntitlement += HandleCheckEntitlement;
                _store.OnAuthAccountChanged += HandleAuthAccountChanged;

                await _store.Connect();
            }
            catch (Exception ex)
            {
                _isConnecting = false;
                Debug.LogWarning($"[IAPManager] StoreController.Connect() failed: {ex.Message}");
            }
        }

        private List<ProductDefinition> BuildCatalogDefinitions()
        {
            RebuildProductLookups();
            var definitions = new List<ProductDefinition>();
            var addedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            void AddDef(string id, ProductType type)
            {
                if (string.IsNullOrWhiteSpace(id)) return;
                string trimmed = id.Trim();
                if (!addedIds.Add(trimmed)) return;
                definitions.Add(new ProductDefinition(trimmed, type));
            }

            // 1. Consumable Coin Packs
            CoinPackOffer[] packs = CoinPacks;
            if (packs != null)
            {
                for (int i = 0; i < packs.Length; i++)
                {
                    AddDef(packs[i].productId, ProductType.Consumable);
                }
            }

            // 2. Optional standalone Remove Ads (Non-Consumable)
            if (config == null || config.registerStandaloneRemoveAds)
            {
                AddDef(StandaloneRemoveAdsProductId, ProductType.NonConsumable);
            }

            // 3. Theme Packs & Starter Pack (Non-Consumable)
            if (SkinManager.Instance != null && SkinManager.Instance.AllPacks != null)
            {
                var allPacks = SkinManager.Instance.AllPacks;
                for (int i = 0; i < allPacks.Count; i++)
                {
                    var p = allPacks[i];
                    if (p == null || string.IsNullOrWhiteSpace(p.productId)) continue;
                    AddDef(p.productId, ProductType.NonConsumable);
                }
            }
            else
            {
                var loadedPacks = Resources.LoadAll<ThemePackDefinition>("Skins");
                for (int i = 0; i < loadedPacks.Length; i++)
                {
                    var p = loadedPacks[i];
                    if (p == null || string.IsNullOrWhiteSpace(p.productId)) continue;
                    AddDef(p.productId, ProductType.NonConsumable);
                }
            }

            // 4. Individual Skins (optional; OFF by default to keep initial Store SKU count small)
            if (config != null && config.registerSingleSkinsInStore)
            {
                var items = SkinManager.Instance != null && SkinManager.Instance.AllItems != null
                    ? SkinManager.Instance.AllItems
                    : new List<SkinItemDefinition>(Resources.LoadAll<SkinItemDefinition>("Skins"));

                for (int i = 0; i < items.Count; i++)
                {
                    var item = items[i];
                    if (item == null || item.source != SkinSource.IAPOnly) continue;
                    AddDef(item.GetEffectiveProductId(), ProductType.NonConsumable);
                }
            }

            return definitions;
        }

        private void RebuildProductLookups()
        {
            _coinOfferByProductId.Clear();
            _themePackByProductId.Clear();
            _singleSkinByProductId.Clear();

            CoinPackOffer[] packs = CoinPacks;
            if (packs != null)
            {
                for (int i = 0; i < packs.Length; i++)
                {
                    if (!string.IsNullOrWhiteSpace(packs[i].productId))
                    {
                        _coinOfferByProductId[packs[i].productId.Trim()] = packs[i];
                    }
                }
            }

            var themePacks = Resources.LoadAll<ThemePackDefinition>("Skins");
            for (int i = 0; i < themePacks.Length; i++)
            {
                var p = themePacks[i];
                if (p != null && !string.IsNullOrWhiteSpace(p.productId))
                {
                    _themePackByProductId[p.productId.Trim()] = p;
                }
            }

            var skinItems = Resources.LoadAll<SkinItemDefinition>("Skins");
            for (int i = 0; i < skinItems.Length; i++)
            {
                var item = skinItems[i];
                if (item != null && item.source == SkinSource.IAPOnly)
                {
                    string pid = item.GetEffectiveProductId();
                    if (!string.IsNullOrWhiteSpace(pid))
                    {
                        _singleSkinByProductId[pid] = item;
                    }
                }
            }
        }

        // ------------------------------------------------------------------
        // StoreController Events
        // ------------------------------------------------------------------
        private void HandleStoreConnected()
        {
            if (_isDestroyed) return;
            _isConnecting = false;
            _isStoreConnected = true;
            Debug.Log("[IAPManager] Unity IAP v5 Store connected. Fetching products...");

            List<ProductDefinition> defs = BuildCatalogDefinitions();
            if (defs.Count > 0)
            {
                _store.FetchProducts(defs);
            }
        }

        private void HandleStoreDisconnected(StoreConnectionFailureDescription description)
        {
            if (_isDestroyed) return;
            _isConnecting = false;
            _isStoreConnected = false;
            Debug.LogWarning($"[IAPManager] Store disconnected: {description?.Message}");
        }

        private void HandleAuthAccountChanged()
        {
            if (_isDestroyed || _store == null) return;
            // Per Unity IAP v5.4+: caches are cleared before this event; re-fetch from scratch.
            _isProductsLoaded = false;
            _productsById.Clear();
            List<ProductDefinition> defs = BuildCatalogDefinitions();
            if (defs.Count > 0)
            {
                _store.FetchProducts(defs);
            }
            _store.FetchPurchases();
        }

        private void HandleProductsFetched(List<Product> products)
        {
            if (_isDestroyed) return;
            _productsById.Clear();
            if (products != null)
            {
                for (int i = 0; i < products.Count; i++)
                {
                    Product p = products[i];
                    if (p != null && p.definition != null && !string.IsNullOrEmpty(p.definition.id))
                    {
                        _productsById[p.definition.id] = p;
                    }
                }
            }

            _isProductsLoaded = true;
            Debug.Log($"[IAPManager] Fetched {_productsById.Count} products from Store.");
            OnPricesUpdated?.Invoke();

            // Fetch existing non-consumables & pending orders
            _store.FetchPurchases();
        }

        private void HandleProductsFetchFailed(ProductFetchFailed failure)
        {
            if (_isDestroyed) return;
            int failedCount = failure?.FailedFetchProducts != null ? failure.FailedFetchProducts.Count : 0;
            Debug.LogWarning($"[IAPManager] FetchProducts failed (reason={failure?.FailureReason}, count={failedCount}).");
        }

        private void HandlePurchasesFetched(Orders orders)
        {
            if (_isDestroyed || orders == null) return;

            // Check confirmed non-consumables so restored entitlements stay unlocked on reinstall/new device
            var confirmed = orders.ConfirmedOrders;
            if (confirmed != null)
            {
                for (int i = 0; i < confirmed.Count; i++)
                {
                    FulfillOrderItems(confirmed[i], isRestoreOrSync: true);
                }
            }
        }

        private void HandlePurchasesFetchFailed(PurchasesFetchFailureDescription failure)
        {
            if (_isDestroyed) return;
            Debug.LogWarning($"[IAPManager] FetchPurchases failed ({failure?.FailureReason}): {failure?.Message}");
        }

        private void HandlePurchasePending(PendingOrder pendingOrder)
        {
            if (_isDestroyed || pendingOrder == null) return;

            // Step 1: Grant & persist content idempotently
            bool fulfilled = FulfillOrderItems(pendingOrder, isRestoreOrSync: false);

            // Step 2: Confirm order with the store so it is NOT re-delivered on next launch
            try
            {
                _store?.ConfirmPurchase(pendingOrder);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[IAPManager] ConfirmPurchase exception: {ex.Message}");
            }

            if (!fulfilled)
            {
                ReleasePendingCallbacks(success: false, coinsGranted: 0);
            }
        }

        private void HandlePurchaseConfirmed(Order order)
        {
            if (_isDestroyed) return;

            if (order is ConfirmedOrder)
            {
                Debug.Log("[IAPManager] Purchase confirmed with Store.");
                return;
            }

            if (order is FailedOrder failed)
            {
                Debug.LogWarning($"[IAPManager] Purchase confirmation failed ({failed.FailureReason}): {failed.Details}");
                OnPurchaseStatusMessage?.Invoke("PURCHASE CONFIRM FAILED");
                ReleasePendingCallbacks(success: false, coinsGranted: 0);
            }
        }

        private void HandlePurchaseFailed(FailedOrder failedOrder)
        {
            if (_isDestroyed) return;

            PurchaseFailureReason reason = failedOrder != null ? failedOrder.FailureReason : PurchaseFailureReason.Unknown;
            string details = failedOrder != null ? failedOrder.Details : string.Empty;

            if (reason == PurchaseFailureReason.UserCancelled)
            {
                Debug.Log("[IAPManager] Purchase cancelled by user.");
                OnPurchaseStatusMessage?.Invoke("PURCHASE CANCELLED");
            }
            else
            {
                Debug.LogWarning($"[IAPManager] Purchase failed ({reason}): {details}");
                OnPurchaseStatusMessage?.Invoke("PURCHASE FAILED");
            }

            ReleasePendingCallbacks(success: false, coinsGranted: 0);
        }

        private void HandlePurchaseDeferred(DeferredOrder deferredOrder)
        {
            if (_isDestroyed) return;
            Debug.Log("[IAPManager] Purchase deferred (Ask-to-Buy / pending payment). Waiting for store approval.");
            OnPurchaseStatusMessage?.Invoke("PAYMENT PENDING...");
            // Do NOT grant yet. It will arrive via OnPurchasePending once approved.
            ReleasePendingCallbacks(success: false, coinsGranted: 0);
        }

        private void HandleCheckEntitlement(Entitlement entitlement)
        {
            if (_isDestroyed || entitlement == null || entitlement.Product == null) return;
            if (entitlement.Status == EntitlementStatus.FullyEntitled)
            {
                string pid = entitlement.Product.definition.id;
                GrantNonConsumableByProductId(pid, isRestoreOrSync: true);
            }
        }

        // ------------------------------------------------------------------
        // Fulfillment (Idempotent)
        // ------------------------------------------------------------------
        private bool FulfillOrderItems(Order order, bool isRestoreOrSync)
        {
            if (order == null || order.CartOrdered == null) return false;

            string txId = order.Info?.TransactionID;
            var items = order.CartOrdered.Items();
            if (items == null || items.Count == 0) return false;

            bool anyGranted = false;
            int totalCoinsGranted = 0;

            for (int i = 0; i < items.Count; i++)
            {
                Product product = items[i]?.Product;
                if (product == null || product.definition == null) continue;
                string pid = product.definition.id;
                if (string.IsNullOrEmpty(pid)) continue;

                bool isConsumable = product.definition.type == ProductType.Consumable;
                if (isConsumable)
                {
                    if (isRestoreOrSync) continue;

                    // Prevent double-granting if OnPurchasePending re-fires before confirmation completes
                    if (!string.IsNullOrEmpty(txId) && !_processedTxIds.Add(txId))
                    {
                        Debug.Log($"[IAPManager] Skipping already-processed consumable txId={txId}");
                        anyGranted = true;
                        continue;
                    }

                    int coins = _coinOfferByProductId.TryGetValue(pid, out CoinPackOffer offer)
                        ? offer.coinAmount
                        : (_pendingCoinAmount > 0 && pid == _activeProductId ? _pendingCoinAmount : 0);

                    if (coins > 0)
                    {
                        GrantCoinsInternal(pid, coins);
                        totalCoinsGranted += coins;
                        anyGranted = true;
                    }

                    if (!string.IsNullOrEmpty(txId))
                    {
                        SaveProcessedTransactions();
                    }
                }
                else
                {
                    if (GrantNonConsumableByProductId(pid, isRestoreOrSync))
                    {
                        anyGranted = true;
                    }
                }
            }

            if (!isRestoreOrSync && anyGranted)
            {
                ReleasePendingCallbacks(success: true, coinsGranted: totalCoinsGranted);
            }

            return anyGranted;
        }

        private bool GrantNonConsumableByProductId(string productId, bool isRestoreOrSync)
        {
            if (string.IsNullOrWhiteSpace(productId)) return false;

            // Standalone Remove Ads
            if (string.Equals(productId, StandaloneRemoveAdsProductId, StringComparison.OrdinalIgnoreCase))
            {
                SkinManager.Instance?.SetRemoveForcedInterstitial(true);
                if (!isRestoreOrSync)
                {
                    AudioManager.Instance?.PlayStarfruitFanfare();
                    OnPurchaseStatusMessage?.Invoke("ADS REMOVED!");
                }
                OnRemoveAdsPurchased?.Invoke();
                return true;
            }

            // Theme Pack / Starter Pack
            if (_themePackByProductId.TryGetValue(productId, out ThemePackDefinition pack) && pack != null)
            {
                bool alreadyOwned = SkinManager.Instance != null &&
                    (SkinManager.Instance.IsPackPurchased(pack.packId) ||
                     (pack.isStarterPack && SkinManager.Instance.HasPurchasedStarterPack));

                bool granted = SkinManager.Instance == null || SkinManager.Instance.GrantPack(pack, autoEquipTheme: !isRestoreOrSync);
                if (!alreadyOwned && granted && !isRestoreOrSync)
                {
                    int bonusCoins = pack.EffectiveBonusCoins;
                    if (bonusCoins > 0)
                    {
                        GrantCoinsInternal(pack.productId, bonusCoins);
                    }
                    else
                    {
                        AudioManager.Instance?.PlayStarfruitFanfare();
                        JuiceVFXManager.Instance?.SpawnCoinSparkle(Vector3.zero, 28);
                    }
                }
                if (granted || alreadyOwned)
                {
                    OnThemePackPurchased?.Invoke(pack);
                    return true;
                }
                return false;
            }

            // Single Skin Item
            if (_singleSkinByProductId.TryGetValue(productId, out SkinItemDefinition item) && item != null)
            {
                SkinManager.Instance?.GrantItem(item.itemId, autoEquipIfEmpty: !isRestoreOrSync);
                if (!isRestoreOrSync)
                {
                    AudioManager.Instance?.PlayEventUnlock();
                    JuiceVFXManager.Instance?.SpawnCoinSparkle(Vector3.zero, 18);
                }
                OnSingleSkinPurchased?.Invoke(item);
                return true;
            }

            return false;
        }

        private void GrantCoinsInternal(string productId, int coinAmount)
        {
            if (EconomyManager.Instance != null)
            {
                EconomyManager.Instance.AddCoins(coinAmount);
            }
            AudioManager.Instance?.PlayStarfruitFanfare();
            JuiceVFXManager.Instance?.SpawnCoinSparkle(Vector3.zero, 28);
            OnCoinsGrantedCelebration?.Invoke(productId, coinAmount);
        }

        // ------------------------------------------------------------------
        // Public Purchase API (Preserves Existing Signatures)
        // ------------------------------------------------------------------
        public void PurchaseCoinPack(int packIndex, Action<bool, int> onComplete = null)
        {
            CoinPackOffer[] packs = CoinPacks;
            if (packs == null || packIndex < 0 || packIndex >= packs.Length)
            {
                onComplete?.Invoke(false, 0);
                return;
            }

            CoinPackOffer offer = packs[packIndex];
            PurchaseCoinPack(offer.productId, offer.coinAmount, onComplete);
        }

        public void PurchaseCoinPack(string productId, int coinAmount, Action<bool, int> onComplete = null)
        {
            if (string.IsNullOrWhiteSpace(productId) || coinAmount <= 0)
            {
                onComplete?.Invoke(false, 0);
                return;
            }

            if (_isPurchaseInProgress)
            {
                Debug.Log("[IAPManager] Purchase already in progress; ignoring duplicate click.");
                onComplete?.Invoke(false, 0);
                return;
            }

            if (TryGetStoreProduct(productId, out Product product))
            {
                BeginPurchaseLock(productId, onSimple: null, onCoins: onComplete, coinAmount: coinAmount);
                _store.PurchaseProduct(product);
                return;
            }

#if UNITY_EDITOR
            if (ShouldUseEditorFakeStore())
            {
                Debug.Log($"[IAPManager] Editor Fake Store purchase: {productId} (+{coinAmount} Coins).");
                GrantCoinsInternal(productId, coinAmount);
                onComplete?.Invoke(true, coinAmount);
                return;
            }
#endif

            Debug.LogWarning($"[IAPManager] Product not available from Store: {productId}");
            OnPurchaseStatusMessage?.Invoke("STORE LOADING...");
            onComplete?.Invoke(false, 0);
        }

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

            if (_isPurchaseInProgress)
            {
                Debug.Log("[IAPManager] Purchase already in progress; ignoring duplicate click.");
                onComplete?.Invoke(false);
                return;
            }

            if (TryGetStoreProduct(pack.productId, out Product product))
            {
                BeginPurchaseLock(pack.productId, onSimple: onComplete, onCoins: null, coinAmount: 0);
                _store.PurchaseProduct(product);
                return;
            }

#if UNITY_EDITOR
            if (ShouldUseEditorFakeStore())
            {
                bool granted = GrantNonConsumableByProductId(pack.productId, isRestoreOrSync: false);
                Debug.Log($"[IAPManager] Editor Fake Store Theme Pack: {pack.productId} (granted={granted}).");
                onComplete?.Invoke(granted);
                return;
            }
#endif

            Debug.LogWarning($"[IAPManager] Theme Pack not available from Store: {pack.productId}");
            OnPurchaseStatusMessage?.Invoke("STORE LOADING...");
            onComplete?.Invoke(false);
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

            if (_isPurchaseInProgress)
            {
                Debug.Log("[IAPManager] Purchase already in progress; ignoring duplicate click.");
                onComplete?.Invoke(false);
                return;
            }

            string pid = item.GetEffectiveProductId();
            if (TryGetStoreProduct(pid, out Product product))
            {
                BeginPurchaseLock(pid, onSimple: onComplete, onCoins: null, coinAmount: 0);
                _store.PurchaseProduct(product);
                return;
            }

#if UNITY_EDITOR
            if (ShouldUseEditorFakeStore())
            {
                bool granted = GrantNonConsumableByProductId(pid, isRestoreOrSync: false);
                Debug.Log($"[IAPManager] Editor Fake Store Single Skin: {pid} (granted={granted}).");
                onComplete?.Invoke(granted);
                return;
            }
#endif

            Debug.LogWarning($"[IAPManager] Single Skin not available from Store: {pid}");
            OnPurchaseStatusMessage?.Invoke("STORE LOADING...");
            onComplete?.Invoke(false);
        }

        public void PurchaseRemoveAds(Action<bool> onComplete = null)
        {
            if (SkinManager.Instance != null && SkinManager.Instance.HasRemovedForcedInterstitial)
            {
                onComplete?.Invoke(false);
                return;
            }

            if (_isPurchaseInProgress)
            {
                onComplete?.Invoke(false);
                return;
            }

            string pid = StandaloneRemoveAdsProductId;
            if (TryGetStoreProduct(pid, out Product product))
            {
                BeginPurchaseLock(pid, onSimple: onComplete, onCoins: null, coinAmount: 0);
                _store.PurchaseProduct(product);
                return;
            }

#if UNITY_EDITOR
            if (ShouldUseEditorFakeStore())
            {
                bool granted = GrantNonConsumableByProductId(pid, isRestoreOrSync: false);
                Debug.Log($"[IAPManager] Editor Fake Store Remove Ads: {pid}");
                onComplete?.Invoke(granted);
                return;
            }
#endif

            OnPurchaseStatusMessage?.Invoke("STORE LOADING...");
            onComplete?.Invoke(false);
        }

        /// <summary>
        /// Mandatory on iOS (App Store review requirement) and safe on Android.
        /// Re-delivers previously purchased Non-Consumables (Theme Packs, Starter Pack, Remove Ads).
        /// </summary>
        public void RestorePurchases(Action<bool, string> onComplete = null)
        {
            if (!_isStoreConnected || _store == null)
            {
                OnPurchaseStatusMessage?.Invoke("STORE NOT READY");
                onComplete?.Invoke(false, "Store not connected");
                return;
            }

            _store.RestoreTransactions((success, error) =>
            {
                if (success)
                {
                    Debug.Log("[IAPManager] RestoreTransactions succeeded.");
                    OnPurchaseStatusMessage?.Invoke("PURCHASES RESTORED!");
                    _store.FetchPurchases();
                }
                else
                {
                    Debug.LogWarning($"[IAPManager] RestoreTransactions failed: {error}");
                    OnPurchaseStatusMessage?.Invoke("RESTORE FAILED");
                }
                onComplete?.Invoke(success, error);
            });
        }

        // ------------------------------------------------------------------
        // Rewarded Ad Free Coins & Pack Trials
        // ------------------------------------------------------------------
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

            int rewardAmount = FreeAdCoinAmount;
            int maxDaily = MaxDailyFreeAdCoins;
            bool rewardEarned = false;

            AdManager.Instance.ShowRewardedAd(
                onRewardEarned: () =>
                {
                    rewardEarned = true;
                    EnsureDailyReset();
                    _dailyFreeAdCoinsUsed = Mathf.Min(maxDaily, _dailyFreeAdCoinsUsed + 1);
                    PlayerPrefs.SetString(FreeAdCoinsDatePrefKey, _lastFreeAdCoinsDate);
                    PlayerPrefs.SetInt(FreeAdCoinsCountPrefKey, _dailyFreeAdCoinsUsed);
                    PlayerPrefs.Save();

                    if (EconomyManager.Instance != null)
                    {
                        EconomyManager.Instance.AddCoins(rewardAmount);
                    }

                    AudioManager.Instance?.PlayStarfruitFanfare();
                    JuiceVFXManager.Instance?.SpawnCoinSparkle(Vector3.zero, 24);

                    OnCoinsGrantedCelebration?.Invoke("rewarded_ad_coins", rewardAmount);
                    onComplete?.Invoke(true, rewardAmount);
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
                        AudioManager.Instance?.PlayEventUnlock();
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

        // ------------------------------------------------------------------
        // Helpers
        // ------------------------------------------------------------------
        private bool TryGetStoreProduct(string productId, out Product product)
        {
            product = null;
            if (!_isStoreConnected || _store == null || string.IsNullOrWhiteSpace(productId))
            {
                return false;
            }
            return _productsById.TryGetValue(productId.Trim(), out product) && product != null && product.availableToPurchase;
        }

#if UNITY_EDITOR
        private bool ShouldUseEditorFakeStore()
        {
            return config == null || config.useEditorFakeStoreFallback;
        }
#endif

        private void BeginPurchaseLock(string productId, Action<bool> onSimple, Action<bool, int> onCoins, int coinAmount)
        {
            _isPurchaseInProgress = true;
            _activeProductId = productId;
            _pendingSimpleCallback = onSimple;
            _pendingCoinCallback = onCoins;
            _pendingCoinAmount = coinAmount;
        }

        private void ReleasePendingCallbacks(bool success, int coinsGranted)
        {
            Action<bool> simple = _pendingSimpleCallback;
            Action<bool, int> coins = _pendingCoinCallback;

            _isPurchaseInProgress = false;
            _activeProductId = null;
            _pendingSimpleCallback = null;
            _pendingCoinCallback = null;
            _pendingCoinAmount = 0;

            simple?.Invoke(success);
            coins?.Invoke(success, coinsGranted);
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

        private void LoadProcessedTransactions()
        {
            _processedTxIds.Clear();
            string json = PlayerPrefs.GetString(ProcessedTxPrefKey, string.Empty);
            if (string.IsNullOrEmpty(json)) return;
            try
            {
                var wrapper = JsonUtility.FromJson<TxListWrapper>(json);
                if (wrapper?.ids != null)
                {
                    for (int i = 0; i < wrapper.ids.Count; i++)
                    {
                        if (!string.IsNullOrEmpty(wrapper.ids[i]))
                            _processedTxIds.Add(wrapper.ids[i]);
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[IAPManager] Failed to load processed tx IDs: {ex.Message}");
            }
        }

        private void SaveProcessedTransactions()
        {
            var wrapper = new TxListWrapper();
            foreach (string id in _processedTxIds)
            {
                wrapper.ids.Add(id);
            }
            // Cap history size so PlayerPrefs stays tiny
            if (wrapper.ids.Count > 100)
            {
                wrapper.ids.RemoveRange(0, wrapper.ids.Count - 100);
            }
            PlayerPrefs.SetString(ProcessedTxPrefKey, JsonUtility.ToJson(wrapper));
            PlayerPrefs.Save();
        }
    }
}
