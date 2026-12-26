using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
#endif

namespace CatchTheFruit
{
    /// <summary>
    /// Persistent cosmetic ownership, equipped slots, starter-pack ad removal,
    /// and single-run Rewarded Ad trial manager.
    /// </summary>
    public class SkinManager : MonoBehaviour
    {
        public static SkinManager Instance { get; private set; }

        private const string OwnedItemsPrefKey = "CatchTheFruit_OwnedSkins_v1";
        private const string PurchasedPacksPrefKey = "CatchTheFruit_PurchasedPacks_v1";
        private const string StarterPackPurchasedPrefKey = "CatchTheFruit_StarterPackPurchased_v1";
        private const string RemoveForcedInterstitialPrefKey = "CatchTheFruit_RemoveForcedInterstitial_v1";
        private const string DailyPackDatePrefKey = "CatchTheFruit_DailyPacksDate_v1";
        private const string DailyPackIdsPrefKey = "CatchTheFruit_DailyPacksIds_v1";

        private const string EquippedBasketPrefKey = "CatchTheFruit_EquippedBasketId_v1";
        private const string EquippedFruitSetPrefKey = "CatchTheFruit_EquippedFruitSetId_v1";
        private const string EquippedBackgroundPrefKey = "CatchTheFruit_EquippedBackgroundId_v1";
        private const string EquippedFxPrefKey = "CatchTheFruit_EquippedFxId_v1";

        [Header("Catalog (Auto-merges with Resources/Skins)")]
        [SerializeField] private SkinItemDefinition[] catalogItems;
        [SerializeField] private ThemePackDefinition[] catalogPacks;

        [Header("Daily Pack Rotation")]
        [Tooltip("Maximum number of random non-starter Theme Packs shown in the Shop per day.")]
        [SerializeField] private int maxDailyShopPacks = 2;

        [Header("Default Free Theme Indices")]
        [Tooltip("Theme indices that are always unlocked for free without owning a SkinItemDefinition.")]
        [SerializeField] private int[] defaultFreeThemeIndices = { 0 };

        [Serializable]
        private class StringListWrapper
        {
            public List<string> values = new List<string>();
        }

        private readonly HashSet<string> _ownedItemIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _purchasedPackIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly List<SkinItemDefinition> _allItems = new List<SkinItemDefinition>();
        private readonly List<ThemePackDefinition> _allPacks = new List<ThemePackDefinition>();
        private readonly Dictionary<string, SkinItemDefinition> _itemLookup = new Dictionary<string, SkinItemDefinition>(StringComparer.OrdinalIgnoreCase);

        private bool _starterPackPurchased;
        private bool _removeForcedInterstitial;

        private string _equippedBasketId = string.Empty;
        private string _equippedFruitSetId = string.Empty;
        private string _equippedBackgroundId = string.Empty;
        private string _equippedFxId = string.Empty;

        // Trial state (1 run only, never persisted to permanent equipped/theme save)
        private ThemePackDefinition _activeTrialPack;
        private int _savedThemeIndexBeforeTrial = -1;
        private bool _subscribedToGameManager;

#if UNITY_EDITOR
        private string _debugStatusMessage = string.Empty;
        private float _debugStatusTimer;
        private GUIStyle _debugBoxStyle;
        private GUIStyle _debugTextStyle;
        private GUIStyle _debugStatusStyle;
#endif

        public bool HasPurchasedStarterPack => _starterPackPurchased;
        public bool HasRemovedForcedInterstitial => _removeForcedInterstitial;
        public bool IsTrialActive => _activeTrialPack != null;
        public ThemePackDefinition ActiveTrialPack => _activeTrialPack;

        public string EquippedBasketId => _equippedBasketId;
        public string EquippedFruitSetId => _equippedFruitSetId;
        public string EquippedBackgroundId => _equippedBackgroundId;
        public string EquippedFxId => _equippedFxId;

        public IReadOnlyList<SkinItemDefinition> AllItems => _allItems;
        public IReadOnlyList<ThemePackDefinition> AllPacks => _allPacks;

        public event Action OnSkinsChanged;
        public event Action OnEquippedSkinChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            LoadCatalog();
            LoadSave();
            EnsureDefaultFreeOwnership();
        }

        private void Start()
        {
            TrySubscribeGameManager();
            OnSkinsChanged?.Invoke();
            OnEquippedSkinChanged?.Invoke();
        }

        private void OnEnable()
        {
            TrySubscribeGameManager();
        }

        private void OnDestroy()
        {
            if (_subscribedToGameManager && GameManager.Instance != null)
            {
                GameManager.Instance.OnGameStateChanged -= HandleGameStateChanged;
                _subscribedToGameManager = false;
            }
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void TrySubscribeGameManager()
        {
            if (_subscribedToGameManager || GameManager.Instance == null) return;
            GameManager.Instance.OnGameStateChanged += HandleGameStateChanged;
            _subscribedToGameManager = true;
        }

        private void HandleGameStateChanged(GameState state)
        {
            // Automatically revert single-run ad trial when the run finishes (GameOver).
            if (state == GameState.GameOver && _activeTrialPack != null)
            {
                EndPackTrial(revertVisuals: true);
            }
        }

        private void LoadCatalog()
        {
            _allItems.Clear();
            _allPacks.Clear();
            _itemLookup.Clear();

            if (catalogItems != null)
            {
                for (int i = 0; i < catalogItems.Length; i++)
                    RegisterItem(catalogItems[i]);
            }

            var loadedItems = Resources.LoadAll<SkinItemDefinition>("Skins");
            if (loadedItems != null)
            {
                for (int i = 0; i < loadedItems.Length; i++)
                    RegisterItem(loadedItems[i]);
            }

            if (catalogPacks != null)
            {
                for (int i = 0; i < catalogPacks.Length; i++)
                    RegisterPack(catalogPacks[i]);
            }

            var loadedPacks = Resources.LoadAll<ThemePackDefinition>("Skins");
            if (loadedPacks != null)
            {
                for (int i = 0; i < loadedPacks.Length; i++)
                    RegisterPack(loadedPacks[i]);
            }

            // Keep Starter Pack first, then alphabetical by display name
            _allPacks.Sort((a, b) =>
            {
                if (a.isStarterPack != b.isStarterPack)
                    return a.isStarterPack ? -1 : 1;
                return string.Compare(a.displayName, b.displayName, StringComparison.OrdinalIgnoreCase);
            });
        }

        private void RegisterItem(SkinItemDefinition item)
        {
            if (item == null || string.IsNullOrWhiteSpace(item.itemId)) return;
            if (_itemLookup.ContainsKey(item.itemId)) return;
            _itemLookup[item.itemId] = item;
            _allItems.Add(item);
        }

        private void RegisterPack(ThemePackDefinition pack)
        {
            if (pack == null || string.IsNullOrWhiteSpace(pack.packId)) return;
            for (int i = 0; i < _allPacks.Count; i++)
            {
                if (string.Equals(_allPacks[i].packId, pack.packId, StringComparison.OrdinalIgnoreCase))
                    return;
            }
            _allPacks.Add(pack);

            // Also register any referenced items inside the pack so lookups always succeed
            if (pack.items != null)
            {
                for (int i = 0; i < pack.items.Length; i++)
                {
                    RegisterItem(pack.items[i]);
                }
            }
        }

        private void LoadSave()
        {
            _ownedItemIds.Clear();
            LoadStringSet(OwnedItemsPrefKey, _ownedItemIds);

            _purchasedPackIds.Clear();
            LoadStringSet(PurchasedPacksPrefKey, _purchasedPackIds);

            _starterPackPurchased = PlayerPrefs.GetInt(StarterPackPurchasedPrefKey, 0) == 1;
            _removeForcedInterstitial = PlayerPrefs.GetInt(RemoveForcedInterstitialPrefKey, 0) == 1;

            _equippedBasketId = PlayerPrefs.GetString(EquippedBasketPrefKey, string.Empty);
            _equippedFruitSetId = PlayerPrefs.GetString(EquippedFruitSetPrefKey, string.Empty);
            _equippedBackgroundId = PlayerPrefs.GetString(EquippedBackgroundPrefKey, string.Empty);
            _equippedFxId = PlayerPrefs.GetString(EquippedFxPrefKey, string.Empty);
        }

        private void PersistSave()
        {
            SaveStringSet(OwnedItemsPrefKey, _ownedItemIds);
            SaveStringSet(PurchasedPacksPrefKey, _purchasedPackIds);
            PlayerPrefs.SetInt(StarterPackPurchasedPrefKey, _starterPackPurchased ? 1 : 0);
            PlayerPrefs.SetInt(RemoveForcedInterstitialPrefKey, _removeForcedInterstitial ? 1 : 0);

            PlayerPrefs.SetString(EquippedBasketPrefKey, _equippedBasketId ?? string.Empty);
            PlayerPrefs.SetString(EquippedFruitSetPrefKey, _equippedFruitSetId ?? string.Empty);
            PlayerPrefs.SetString(EquippedBackgroundPrefKey, _equippedBackgroundId ?? string.Empty);
            PlayerPrefs.SetString(EquippedFxPrefKey, _equippedFxId ?? string.Empty);
            PlayerPrefs.Save();
        }

        private void EnsureDefaultFreeOwnership()
        {
            for (int i = 0; i < _allItems.Count; i++)
            {
                var item = _allItems[i];
                if (item != null && item.source == SkinSource.DefaultFree && !string.IsNullOrEmpty(item.itemId))
                {
                    _ownedItemIds.Add(item.itemId);

                    if (string.IsNullOrEmpty(GetEquippedItemId(item.itemType)))
                    {
                        SetEquippedItemIdInternal(item.itemType, item.itemId);
                    }
                }
            }
        }

        private static void LoadStringSet(string prefKey, HashSet<string> target)
        {
            string json = PlayerPrefs.GetString(prefKey, string.Empty);
            if (string.IsNullOrEmpty(json)) return;
            try
            {
                var wrapper = JsonUtility.FromJson<StringListWrapper>(json);
                if (wrapper != null && wrapper.values != null)
                {
                    for (int i = 0; i < wrapper.values.Count; i++)
                    {
                        if (!string.IsNullOrWhiteSpace(wrapper.values[i]))
                            target.Add(wrapper.values[i]);
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SkinManager] Failed to parse saved set for {prefKey}: {ex.Message}");
            }
        }

        private static void SaveStringSet(string prefKey, HashSet<string> set)
        {
            var wrapper = new StringListWrapper();
            foreach (string id in set)
            {
                if (!string.IsNullOrWhiteSpace(id))
                    wrapper.values.Add(id);
            }
            PlayerPrefs.SetString(prefKey, JsonUtility.ToJson(wrapper));
        }

        // ------------------------------------------------------------------
        // Queries
        // ------------------------------------------------------------------
        public SkinItemDefinition GetItemById(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return null;
            _itemLookup.TryGetValue(itemId, out SkinItemDefinition def);
            return def;
        }

        public List<SkinItemDefinition> GetItemsBySourceAndRarity(SkinSource source, SkinRarity rarity)
        {
            var results = new List<SkinItemDefinition>();
            for (int i = 0; i < _allItems.Count; i++)
            {
                var item = _allItems[i];
                if (item != null && item.source == source && item.rarity == rarity)
                {
                    results.Add(item);
                }
            }
            return results;
        }

        public ThemePackDefinition GetStarterPack()
        {
            for (int i = 0; i < _allPacks.Count; i++)
            {
                if (_allPacks[i] != null && _allPacks[i].isStarterPack)
                    return _allPacks[i];
            }
            return null;
        }

        public List<ThemePackDefinition> GetNonStarterPacks()
        {
            var list = new List<ThemePackDefinition>();
            for (int i = 0; i < _allPacks.Count; i++)
            {
                if (_allPacks[i] != null && !_allPacks[i].isStarterPack)
                    list.Add(_allPacks[i]);
            }
            return list;
        }

        public int MaxDailyShopPacks => Mathf.Max(1, maxDailyShopPacks);

        public TimeSpan TimeUntilDailyPackReset => DateTime.Today.AddDays(1) - DateTime.Now;

        /// <summary>
        /// Returns today's random featured Theme Packs (persisted in PlayerPrefs per local day).
        /// Prioritizes unowned packs so daily slots stay fresh and actionable.
        /// </summary>
        public List<ThemePackDefinition> GetDailyFeaturedPacks(int maxCount = -1)
        {
            int limit = maxCount > 0 ? maxCount : MaxDailyShopPacks;
            var allNonStarter = GetNonStarterPacks();
            var result = new List<ThemePackDefinition>(limit);
            if (allNonStarter.Count == 0) return result;

            if (allNonStarter.Count <= limit)
            {
                result.AddRange(allNonStarter);
                return result;
            }

            string today = DateTime.Now.ToString("yyyy-MM-dd");
            string savedDate = PlayerPrefs.GetString(DailyPackDatePrefKey, string.Empty);

            if (savedDate == today)
            {
                string savedIds = PlayerPrefs.GetString(DailyPackIdsPrefKey, string.Empty);
                if (!string.IsNullOrEmpty(savedIds))
                {
                    string[] ids = savedIds.Split(',');
                    for (int i = 0; i < ids.Length && result.Count < limit; i++)
                    {
                        string id = ids[i].Trim();
                        for (int j = 0; j < allNonStarter.Count; j++)
                        {
                            var p = allNonStarter[j];
                            if (p != null && string.Equals(p.packId, id, StringComparison.OrdinalIgnoreCase) && !result.Contains(p))
                            {
                                result.Add(p);
                                break;
                            }
                        }
                    }
                    if (result.Count > 0) return result;
                }
            }

            // Pick a fresh random selection for today (prefer unowned packs first)
            var unowned = new List<ThemePackDefinition>();
            var owned = new List<ThemePackDefinition>();
            for (int i = 0; i < allNonStarter.Count; i++)
            {
                var p = allNonStarter[i];
                if (IsPackPurchased(p.packId) || AreAllItemsInPackOwned(p))
                    owned.Add(p);
                else
                    unowned.Add(p);
            }

            var rng = new System.Random(today.GetHashCode() ^ Environment.TickCount);
            ShufflePacks(unowned, rng);
            ShufflePacks(owned, rng);

            for (int i = 0; i < unowned.Count && result.Count < limit; i++)
                result.Add(unowned[i]);
            for (int i = 0; i < owned.Count && result.Count < limit; i++)
                result.Add(owned[i]);

            var selectedIds = new List<string>(result.Count);
            for (int i = 0; i < result.Count; i++)
                selectedIds.Add(result[i].packId);

            PlayerPrefs.SetString(DailyPackDatePrefKey, today);
            PlayerPrefs.SetString(DailyPackIdsPrefKey, string.Join(",", selectedIds));
            PlayerPrefs.Save();

            return result;
        }

        public bool IsPackInDailyRotation(ThemePackDefinition pack)
        {
            if (pack == null || pack.isStarterPack) return false;
            return GetDailyFeaturedPacks().Contains(pack);
        }

        private static void ShufflePacks(List<ThemePackDefinition> list, System.Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int swapIdx = rng.Next(i + 1);
                var tmp = list[i];
                list[i] = list[swapIdx];
                list[swapIdx] = tmp;
            }
        }

        public ThemePackDefinition FindPackContainingTheme(int themeIndex)
        {
            if (themeIndex < 0) return null;
            for (int i = 0; i < _allPacks.Count; i++)
            {
                var pack = _allPacks[i];
                if (pack == null || pack.items == null) continue;
                for (int j = 0; j < pack.items.Length; j++)
                {
                    if (pack.items[j] != null && pack.items[j].themeIndex == themeIndex)
                        return pack;
                }
            }
            return null;
        }

        public bool IsItemOwned(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return false;
            if (_ownedItemIds.Contains(itemId)) return true;

            SkinItemDefinition def = GetItemById(itemId);
            return def != null && def.source == SkinSource.DefaultFree;
        }

        public bool IsPackPurchased(string packId)
        {
            if (string.IsNullOrEmpty(packId)) return false;
            return _purchasedPackIds.Contains(packId);
        }

        public bool AreAllItemsInPackOwned(ThemePackDefinition pack)
        {
            if (pack == null || pack.items == null || pack.items.Length == 0) return false;
            int validCount = 0;
            for (int i = 0; i < pack.items.Length; i++)
            {
                if (pack.items[i] == null) continue;
                validCount++;
                if (!IsItemOwned(pack.items[i].itemId))
                    return false;
            }
            return validCount > 0;
        }

        public bool IsThemeOwned(int themeIndex)
        {
            if (themeIndex < 0) return true;

            if (defaultFreeThemeIndices != null)
            {
                for (int i = 0; i < defaultFreeThemeIndices.Length; i++)
                {
                    if (defaultFreeThemeIndices[i] == themeIndex)
                        return true;
                }
            }

            for (int i = 0; i < _allItems.Count; i++)
            {
                var item = _allItems[i];
                if (item != null && item.themeIndex == themeIndex)
                {
                    if (item.source == SkinSource.DefaultFree || _ownedItemIds.Contains(item.itemId))
                        return true;
                }
            }

            return false;
        }

        public bool IsThemeUsable(int themeIndex)
        {
            return IsThemeOwned(themeIndex) || IsThemeOnTrial(themeIndex);
        }

        public bool IsThemeOnTrial(int themeIndex)
        {
            if (_activeTrialPack == null || themeIndex < 0 || _activeTrialPack.items == null) return false;
            for (int i = 0; i < _activeTrialPack.items.Length; i++)
            {
                if (_activeTrialPack.items[i] != null && _activeTrialPack.items[i].themeIndex == themeIndex)
                    return true;
            }
            return false;
        }

        public bool IsPackOnTrial(ThemePackDefinition pack)
        {
            return pack != null && _activeTrialPack == pack;
        }

        public string GetEquippedItemId(SkinItemType type)
        {
            switch (type)
            {
                case SkinItemType.Basket: return _equippedBasketId;
                case SkinItemType.FruitSet: return _equippedFruitSetId;
                case SkinItemType.Background: return _equippedBackgroundId;
                case SkinItemType.CashOutFX: return _equippedFxId;
                default: return string.Empty;
            }
        }

        public SkinItemDefinition GetEquippedItem(SkinItemType type)
        {
            return GetItemById(GetEquippedItemId(type));
        }

        // ------------------------------------------------------------------
        // Ownership & Equipping Mutations
        // ------------------------------------------------------------------
        /// <summary>
        /// Permanently disables forced interstitial ads (used by standalone Remove Ads IAP & Restore).
        /// </summary>
        public void SetRemoveForcedInterstitial(bool removed)
        {
            if (_removeForcedInterstitial == removed) return;
            _removeForcedInterstitial = removed;
            PersistSave();
            OnSkinsChanged?.Invoke();
        }

        /// <summary>
        /// Grants ownership of a single skin item. Returns true if newly added, false if already owned.
        /// </summary>
        public bool GrantItem(string itemId, bool autoEquipIfEmpty = false)
        {
            if (string.IsNullOrWhiteSpace(itemId)) return false;

            bool newlyAdded = _ownedItemIds.Add(itemId);
            if (autoEquipIfEmpty)
            {
                SkinItemDefinition def = GetItemById(itemId);
                if (def != null && string.IsNullOrEmpty(GetEquippedItemId(def.itemType)))
                {
                    SetEquippedItemIdInternal(def.itemType, def.itemId);
                }
            }

            if (newlyAdded)
            {
                PersistSave();
                OnSkinsChanged?.Invoke();
            }
            return newlyAdded;
        }

        /// <summary>
        /// Grants all items in a ThemePackDefinition. If it's a Starter Pack, marks starterPackPurchased
        /// and enables removeForcedInterstitial. Coin bonus is handled by IAPManager.
        /// </summary>
        public bool GrantPack(ThemePackDefinition pack, bool autoEquipTheme = true)
        {
            if (pack == null || string.IsNullOrWhiteSpace(pack.packId)) return false;

            bool wasStarterAlreadyOwned = _starterPackPurchased;
            if (pack.isStarterPack && wasStarterAlreadyOwned)
            {
                return false;
            }

            _purchasedPackIds.Add(pack.packId);
            if (pack.isStarterPack)
            {
                _starterPackPurchased = true;
                if (pack.removeForcedInterstitial)
                {
                    _removeForcedInterstitial = true;
                }
            }

            int themeToApply = -1;
            if (pack.items != null)
            {
                for (int i = 0; i < pack.items.Length; i++)
                {
                    SkinItemDefinition item = pack.items[i];
                    if (item == null || string.IsNullOrWhiteSpace(item.itemId)) continue;
                    _ownedItemIds.Add(item.itemId);
                    SetEquippedItemIdInternal(item.itemType, item.itemId);
                    if (themeToApply < 0 && item.themeIndex >= 0)
                    {
                        themeToApply = item.themeIndex;
                    }
                }
            }

            // Clear active trial if player just bought the pack they were trying
            if (_activeTrialPack == pack)
            {
                _activeTrialPack = null;
                _savedThemeIndexBeforeTrial = -1;
            }

            PersistSave();

            if (autoEquipTheme && themeToApply >= 0 && ThemeManager.Instance != null)
            {
                ThemeManager.Instance.ApplyTheme(themeToApply, save: true);
            }

            OnSkinsChanged?.Invoke();
            OnEquippedSkinChanged?.Invoke();
            return true;
        }

        public bool EquipItem(SkinItemDefinition item)
        {
            if (item == null) return false;
            return EquipItemById(item.itemId);
        }

        public bool EquipItemById(string itemId)
        {
            if (string.IsNullOrWhiteSpace(itemId)) return false;
            SkinItemDefinition item = GetItemById(itemId);
            if (item == null || !IsItemOwned(itemId)) return false;

            SetEquippedItemIdInternal(item.itemType, item.itemId);
            PersistSave();

            if (item.themeIndex >= 0 && ThemeManager.Instance != null && IsThemeOwned(item.themeIndex))
            {
                ThemeManager.Instance.ApplyTheme(item.themeIndex, save: true);
            }

            OnEquippedSkinChanged?.Invoke();
            return true;
        }

        private void SetEquippedItemIdInternal(SkinItemType type, string itemId)
        {
            switch (type)
            {
                case SkinItemType.Basket:
                    _equippedBasketId = itemId;
                    break;
                case SkinItemType.FruitSet:
                    _equippedFruitSetId = itemId;
                    break;
                case SkinItemType.Background:
                    _equippedBackgroundId = itemId;
                    break;
                case SkinItemType.CashOutFX:
                    _equippedFxId = itemId;
                    break;
            }
        }

        // ------------------------------------------------------------------
        // Single-Run Rewarded Ad Trial
        // ------------------------------------------------------------------
        /// <summary>
        /// Activates a cosmetic trial of the given pack for the next 1 run.
        /// Automatically reverts to the player's permanently equipped theme when GameState.GameOver fires.
        /// </summary>
        public bool StartPackTrial(ThemePackDefinition pack)
        {
            if (pack == null || !pack.allowAdTrial) return false;

            TrySubscribeGameManager();

            if (_activeTrialPack == null && ThemeManager.Instance != null)
            {
                _savedThemeIndexBeforeTrial = ThemeManager.Instance.CurrentIndex;
            }

            _activeTrialPack = pack;

            int trialThemeIndex = pack.GetPrimaryThemeIndex();
            if (trialThemeIndex >= 0 && ThemeManager.Instance != null)
            {
                // Apply visually WITHOUT saving over the player's permanent ActiveThemePrefKey
                ThemeManager.Instance.ApplyTheme(trialThemeIndex, save: false);
            }

            Debug.Log($"[SkinManager] Started 1-run trial for pack: {pack.displayName}");
            OnSkinsChanged?.Invoke();
            OnEquippedSkinChanged?.Invoke();
            return true;
        }

        public void EndPackTrial(bool revertVisuals = true)
        {
            if (_activeTrialPack == null) return;

            string endedName = _activeTrialPack.displayName;
            _activeTrialPack = null;

            int revertThemeIndex = _savedThemeIndexBeforeTrial;
            _savedThemeIndexBeforeTrial = -1;

            if (revertVisuals && ThemeManager.Instance != null)
            {
                if (revertThemeIndex >= 0 && IsThemeOwned(revertThemeIndex))
                {
                    ThemeManager.Instance.ApplyTheme(revertThemeIndex, save: false);
                }
                else
                {
                    int fallback = (defaultFreeThemeIndices != null && defaultFreeThemeIndices.Length > 0)
                        ? defaultFreeThemeIndices[0]
                        : 0;
                    ThemeManager.Instance.ApplyTheme(fallback, save: false);
                }
            }

            Debug.Log($"[SkinManager] Ended 1-run trial for pack: {endedName}");
            OnSkinsChanged?.Invoke();
            OnEquippedSkinChanged?.Invoke();
        }

#if UNITY_EDITOR
        // ------------------------------------------------------------------
        // Editor-only Debug Keys (F8: Clear Items, F9: Full Items)
        // ------------------------------------------------------------------
        private void Update()
        {
            if (_debugStatusTimer > 0f)
            {
                _debugStatusTimer = Mathf.Max(0f, _debugStatusTimer - Time.unscaledDeltaTime);
            }

            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.f8Key.wasPressedThisFrame)
            {
                DebugClearAllItems();
                _debugStatusMessage = "Cleared all items (default only)";
                _debugStatusTimer = 2.5f;
            }
            else if (kb.f9Key.wasPressedThisFrame)
            {
                DebugGrantAllItems();
                _debugStatusMessage = $"Full items granted ({_ownedItemIds.Count} items, {_purchasedPackIds.Count} packs)";
                _debugStatusTimer = 2.5f;
            }
        }

        [ContextMenu("Debug/Clear All Items")]
        public void DebugClearAllItems()
        {
            _ownedItemIds.Clear();
            _purchasedPackIds.Clear();
            _starterPackPurchased = false;
            _removeForcedInterstitial = false;

            _equippedBasketId = string.Empty;
            _equippedFruitSetId = string.Empty;
            _equippedBackgroundId = string.Empty;
            _equippedFxId = string.Empty;

            _activeTrialPack = null;
            _savedThemeIndexBeforeTrial = -1;

            EnsureDefaultFreeOwnership();
            PersistSave();

            if (ThemeManager.Instance != null)
            {
                int fallback = (defaultFreeThemeIndices != null && defaultFreeThemeIndices.Length > 0)
                    ? defaultFreeThemeIndices[0]
                    : 0;
                ThemeManager.Instance.ApplyTheme(fallback, save: true);
            }

            Debug.Log("[SkinManager][DEBUG] Cleared all owned items & packs (kept default free items).");
            OnSkinsChanged?.Invoke();
            OnEquippedSkinChanged?.Invoke();
        }

        [ContextMenu("Debug/Grant All Items")]
        public void DebugGrantAllItems()
        {
            for (int i = 0; i < _allItems.Count; i++)
            {
                var item = _allItems[i];
                if (item == null || string.IsNullOrWhiteSpace(item.itemId)) continue;
                _ownedItemIds.Add(item.itemId);
                if (string.IsNullOrEmpty(GetEquippedItemId(item.itemType)))
                {
                    SetEquippedItemIdInternal(item.itemType, item.itemId);
                }
            }

            for (int i = 0; i < _allPacks.Count; i++)
            {
                var pack = _allPacks[i];
                if (pack == null || string.IsNullOrWhiteSpace(pack.packId)) continue;
                _purchasedPackIds.Add(pack.packId);
                if (pack.isStarterPack)
                {
                    _starterPackPurchased = true;
                    if (pack.removeForcedInterstitial)
                    {
                        _removeForcedInterstitial = true;
                    }
                }
            }

            _activeTrialPack = null;
            _savedThemeIndexBeforeTrial = -1;

            PersistSave();

            Debug.Log($"[SkinManager][DEBUG] Granted ALL items ({_ownedItemIds.Count}) & packs ({_purchasedPackIds.Count}).");
            OnSkinsChanged?.Invoke();
            OnEquippedSkinChanged?.Invoke();
        }

        private void OnGUI()
        {
            if (!Application.isPlaying) return;

            int fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.018f), 12, 22);
            if (_debugBoxStyle == null)
            {
                _debugBoxStyle = new GUIStyle(GUI.skin.box);
                var bgTex = new Texture2D(1, 1);
                bgTex.SetPixel(0, 0, new Color(0.05f, 0.07f, 0.12f, 0.78f));
                bgTex.Apply();
                _debugBoxStyle.normal.background = bgTex;
                _debugBoxStyle.padding = new RectOffset(10, 10, 6, 6);
            }
            if (_debugTextStyle == null)
            {
                _debugTextStyle = new GUIStyle(GUI.skin.label)
                {
                    fontStyle = FontStyle.Bold,
                    richText = false
                };
                _debugTextStyle.normal.textColor = new Color(0.95f, 0.97f, 1.0f, 1f);
            }
            if (_debugStatusStyle == null)
            {
                _debugStatusStyle = new GUIStyle(GUI.skin.label)
                {
                    fontStyle = FontStyle.Bold
                };
                _debugStatusStyle.normal.textColor = new Color(0.35f, 1.0f, 0.55f, 1f);
            }

            _debugTextStyle.fontSize = fontSize;
            _debugStatusStyle.fontSize = Mathf.Max(11, fontSize - 1);

            string keysLabel = "[F8] Clear Items   |   [F9] Full Items";
            Vector2 labelSize = _debugTextStyle.CalcSize(new GUIContent(keysLabel));

            float padX = 12f;
            float padY = 12f;
            float boxW = labelSize.x + 20f;
            float boxH = labelSize.y + 12f;
            float boxX = padX;
            float boxY = Screen.height - boxH - padY;

            GUI.Box(new Rect(boxX, boxY, boxW, boxH), GUIContent.none, _debugBoxStyle);
            GUI.Label(new Rect(boxX + 10f, boxY + 6f, labelSize.x, labelSize.y), keysLabel, _debugTextStyle);

            if (_debugStatusTimer > 0f && !string.IsNullOrEmpty(_debugStatusMessage))
            {
                Vector2 statusSize = _debugStatusStyle.CalcSize(new GUIContent(_debugStatusMessage));
                float statusX = boxX;
                float statusY = boxY - statusSize.y - 4f;
                GUI.Label(new Rect(statusX + 2f, statusY, statusSize.x, statusSize.y), _debugStatusMessage, _debugStatusStyle);
            }
        }
#endif
    }
}
