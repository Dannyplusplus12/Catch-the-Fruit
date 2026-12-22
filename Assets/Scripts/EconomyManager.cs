using System;
using UnityEngine;

namespace CatchTheFruit
{
    public enum UpgradeType
    {
        MiniSwarm = 0,
        MegaFrenzy = 1,
        MagnetVortex = 2,
        Gold = 3,
        Clone = 4,
        Feast = 5
    }

    public class EconomyManager : MonoBehaviour
    {
        public static EconomyManager Instance { get; private set; }

        // Keep legacy PlayerPrefs keys for the original 3 skills so player saves migrate seamlessly
        private const string LegacySavePrefKey = "CatchTheFruit_EconomySave_v1";
        private const string CoinsPrefKey = "CatchTheFruit_Coins_v2";
        private const string MiniSwarmLevelKey = "EventLvl_MiniSwarm";
        private const string MegaFrenzyLevelKey = "EventLvl_MegaFrenzy";
        private const string MagnetVortexLevelKey = "EventLvl_MagnetVortex";
        private const string GoldLevelKey = "EventLvl_Gold";
        private const string CloneLevelKey = "EventLvl_Clone";
        private const string FeastLevelKey = "EventLvl_Feast";

        [Serializable]
        private class LegacyCoinHolder
        {
            public int coins = 0;
        }

        [Header("Run Coin Payout")]
        [Tooltip("Score points required to earn 1 Meta Coin at run end (e.g., 10 = Score / 10).")]
        [SerializeField] private float scorePerBaseCoin = 10f;

        [Header("Per-Event Upgrade Caps (5 Segmented Pills)")]
        [SerializeField] private int maxUpgradeLevel = 5;

        [Header("Upgrade Cost Tables (Index = Current Level; Index 0 = Unlock Cost)")]
        [Tooltip("MINI starts unlocked at Level 1. Costs: Lv1->2, Lv2->3, Lv3->4, Lv4->5.")]
        [SerializeField] private int[] miniSwarmCosts = { 0, 90, 170, 290, 460 };
        [Tooltip("MEGA starts locked at Level 0. Index 0 is the UNLOCK cost.")]
        [SerializeField] private int[] megaFrenzyCosts = { 120, 200, 320, 480, 700 };
        [Tooltip("MAGNET starts locked at Level 0. Index 0 is the UNLOCK cost.")]
        [SerializeField] private int[] magnetVortexCosts = { 220, 310, 450, 650, 920 };
        [Tooltip("GOLD starts locked at Level 0. Index 0 is the UNLOCK cost.")]
        [SerializeField] private int[] goldCosts = { 320, 420, 580, 800, 1100 };
        [Tooltip("CLONE starts locked at Level 0. Index 0 is the UNLOCK cost.")]
        [SerializeField] private int[] cloneCosts = { 420, 540, 720, 980, 1320 };
        [Tooltip("FEAST starts locked at Level 0. Index 0 is the UNLOCK cost.")]
        [SerializeField] private int[] feastCosts = { 550, 700, 920, 1220, 1600 };

        [Header("Silent Event Luck & Weight Scaling (Under the Hood)")]
        [Tooltip("Modest silent bonus trigger probability added per upgrade level above Level 1 across unlocked events.")]
        [SerializeField] private float luckBonusPerUpgradeLevel = 0.008f;
        [Tooltip("Modest silent bonus trigger probability added for each newly unlocked event beyond MINI.")]
        [SerializeField] private float luckBonusPerExtraUnlock = 0.008f;
        [Tooltip("Additional selection weight per level above Level 1 when rolling among unlocked events.")]
        [SerializeField] private float selectionWeightBonusPerLevel = 0.25f;

        private int _coins;
        private int _miniSwarmLevel = 1;
        private int _megaFrenzyLevel = 0;
        private int _magnetVortexLevel = 0;
        private int _goldLevel = 0;
        private int _cloneLevel = 0;
        private int _feastLevel = 0;

        public int Coins => _coins;
        public int MaxUpgradeLevel => maxUpgradeLevel;
        public int MiniSwarmLevel => _miniSwarmLevel;
        public int MegaFrenzyLevel => _megaFrenzyLevel;
        public int MagnetVortexLevel => _magnetVortexLevel;
        public int GoldLevel => _goldLevel;
        public int CloneLevel => _cloneLevel;
        public int FeastLevel => _feastLevel;

        /// <summary>
        /// (newTotalCoins, deltaChange)
        /// </summary>
        public event Action<int, int> OnCoinsChanged;
        public event Action OnUpgradesChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            LoadSave();
        }

        private void Start()
        {
            OnCoinsChanged?.Invoke(_coins, 0);
            OnUpgradesChanged?.Invoke();
        }

        private void LoadSave()
        {
            // Migrate existing coin balance once if CoinsPrefKey doesn't exist yet
            if (PlayerPrefs.HasKey(CoinsPrefKey))
            {
                _coins = Mathf.Max(0, PlayerPrefs.GetInt(CoinsPrefKey, 0));
            }
            else
            {
                int migratedCoins = 0;
                string legacyJson = PlayerPrefs.GetString(LegacySavePrefKey, string.Empty);
                if (!string.IsNullOrEmpty(legacyJson))
                {
                    try
                    {
                        var legacy = JsonUtility.FromJson<LegacyCoinHolder>(legacyJson);
                        if (legacy != null) migratedCoins = Mathf.Max(0, legacy.coins);
                    }
                    catch (Exception)
                    {
                        migratedCoins = 0;
                    }
                }
                _coins = migratedCoins;
                PlayerPrefs.SetInt(CoinsPrefKey, _coins);
            }

            // MINI starts unlocked at Level 1; all other 5 skills start locked at Level 0
            _miniSwarmLevel = Mathf.Clamp(PlayerPrefs.GetInt(MiniSwarmLevelKey, 1), 1, maxUpgradeLevel);
            _megaFrenzyLevel = Mathf.Clamp(PlayerPrefs.GetInt(MegaFrenzyLevelKey, 0), 0, maxUpgradeLevel);
            _magnetVortexLevel = Mathf.Clamp(PlayerPrefs.GetInt(MagnetVortexLevelKey, 0), 0, maxUpgradeLevel);
            _goldLevel = Mathf.Clamp(PlayerPrefs.GetInt(GoldLevelKey, 0), 0, maxUpgradeLevel);
            _cloneLevel = Mathf.Clamp(PlayerPrefs.GetInt(CloneLevelKey, 0), 0, maxUpgradeLevel);
            _feastLevel = Mathf.Clamp(PlayerPrefs.GetInt(FeastLevelKey, 0), 0, maxUpgradeLevel);
        }

        private void PersistSave()
        {
            PlayerPrefs.SetInt(CoinsPrefKey, _coins);
            PlayerPrefs.SetInt(MiniSwarmLevelKey, _miniSwarmLevel);
            PlayerPrefs.SetInt(MegaFrenzyLevelKey, _megaFrenzyLevel);
            PlayerPrefs.SetInt(MagnetVortexLevelKey, _magnetVortexLevel);
            PlayerPrefs.SetInt(GoldLevelKey, _goldLevel);
            PlayerPrefs.SetInt(CloneLevelKey, _cloneLevel);
            PlayerPrefs.SetInt(FeastLevelKey, _feastLevel);
            PlayerPrefs.Save();
        }

        public int CalculateRunCoins(int score)
        {
            if (score <= 0) return 0;
            float raw = score / Mathf.Max(1f, scorePerBaseCoin);
            return Mathf.Max(1, Mathf.FloorToInt(raw));
        }

        public int AwardRunCoins(int score)
        {
            int earned = CalculateRunCoins(score);
            if (earned > 0)
            {
                AddCoins(earned);
            }
            return earned;
        }

        public void AddCoins(int amount)
        {
            if (amount <= 0) return;
            _coins += amount;
            PersistSave();
            OnCoinsChanged?.Invoke(_coins, amount);
        }

        public bool TrySpendCoins(int amount)
        {
            if (amount <= 0) return true;
            if (_coins < amount) return false;
            _coins -= amount;
            PersistSave();
            OnCoinsChanged?.Invoke(_coins, -amount);
            return true;
        }

        public int GetUpgradeLevel(UpgradeType type)
        {
            switch (type)
            {
                case UpgradeType.MiniSwarm: return _miniSwarmLevel;
                case UpgradeType.MegaFrenzy: return _megaFrenzyLevel;
                case UpgradeType.MagnetVortex: return _magnetVortexLevel;
                case UpgradeType.Gold: return _goldLevel;
                case UpgradeType.Clone: return _cloneLevel;
                case UpgradeType.Feast: return _feastLevel;
                default: return 0;
            }
        }

        public int GetEventLevel(EventType eventType)
        {
            switch (eventType)
            {
                case EventType.MiniFruit: return _miniSwarmLevel;
                case EventType.MegaBasket: return _megaFrenzyLevel;
                case EventType.Magnet: return _magnetVortexLevel;
                case EventType.Gold: return _goldLevel;
                case EventType.Clone: return _cloneLevel;
                case EventType.Feast: return _feastLevel;
                default: return 0;
            }
        }

        public bool IsEventUnlocked(EventType eventType)
        {
            return GetEventLevel(eventType) >= 1;
        }

        public bool IsUpgradeUnlocked(UpgradeType type)
        {
            return GetUpgradeLevel(type) >= 1;
        }

        public bool IsUpgradeMaxed(UpgradeType type)
        {
            return GetUpgradeLevel(type) >= maxUpgradeLevel;
        }

        /// <summary>
        /// Silent normalized 0..1 power scalar for a specific event across Level 1..MaxUpgradeLevel.
        /// </summary>
        public float GetEventPowerNormalized(EventType eventType)
        {
            int lv = GetEventLevel(eventType);
            if (lv <= 1) return 0f;
            return Mathf.Clamp01((lv - 1f) / Mathf.Max(1f, maxUpgradeLevel - 1f));
        }

        /// <summary>
        /// Modest silent bonus trigger chance contributed by unlocked & upgraded events on Double-Tap Sell.
        /// </summary>
        public float GetTotalEventLuckBonus()
        {
            int extraUpgradeSteps =
                Mathf.Max(0, _miniSwarmLevel - 1) +
                Mathf.Max(0, _megaFrenzyLevel - 1) +
                Mathf.Max(0, _magnetVortexLevel - 1) +
                Mathf.Max(0, _goldLevel - 1) +
                Mathf.Max(0, _cloneLevel - 1) +
                Mathf.Max(0, _feastLevel - 1);

            int extraUnlockedEvents =
                (_megaFrenzyLevel >= 1 ? 1 : 0) +
                (_magnetVortexLevel >= 1 ? 1 : 0) +
                (_goldLevel >= 1 ? 1 : 0) +
                (_cloneLevel >= 1 ? 1 : 0) +
                (_feastLevel >= 1 ? 1 : 0);

            return extraUpgradeSteps * luckBonusPerUpgradeLevel + extraUnlockedEvents * luckBonusPerExtraUnlock;
        }

        /// <summary>
        /// Silent weighted selection score for an event. Returns 0 when locked (excluded from pool).
        /// Higher-level events have proportionally greater selection weight.
        /// </summary>
        public float GetEventSelectionWeight(EventType eventType)
        {
            int lv = GetEventLevel(eventType);
            if (lv <= 0) return 0f;
            return 1f + (lv - 1) * selectionWeightBonusPerLevel;
        }

        public int GetUpgradeCost(UpgradeType type)
        {
            int level = GetUpgradeLevel(type);
            if (level >= maxUpgradeLevel) return 0;

            int[] table = GetCostTable(type);
            if (table != null && level >= 0 && level < table.Length && table[level] > 0)
            {
                return table[level];
            }

            int fallbackBase = 120;
            switch (type)
            {
                case UpgradeType.MiniSwarm: fallbackBase = 90; break;
                case UpgradeType.MegaFrenzy: fallbackBase = 120; break;
                case UpgradeType.MagnetVortex: fallbackBase = 220; break;
                case UpgradeType.Gold: fallbackBase = 320; break;
                case UpgradeType.Clone: fallbackBase = 420; break;
                case UpgradeType.Feast: fallbackBase = 550; break;
            }
            float raw = fallbackBase * Mathf.Pow(1.55f, Mathf.Max(0, level));
            return Mathf.Max(10, Mathf.RoundToInt(raw / 10f) * 10);
        }

        private int[] GetCostTable(UpgradeType type)
        {
            switch (type)
            {
                case UpgradeType.MiniSwarm: return miniSwarmCosts;
                case UpgradeType.MegaFrenzy: return megaFrenzyCosts;
                case UpgradeType.MagnetVortex: return magnetVortexCosts;
                case UpgradeType.Gold: return goldCosts;
                case UpgradeType.Clone: return cloneCosts;
                case UpgradeType.Feast: return feastCosts;
                default: return miniSwarmCosts;
            }
        }

        public bool CanAffordUpgrade(UpgradeType type)
        {
            if (IsUpgradeMaxed(type)) return false;
            return _coins >= GetUpgradeCost(type);
        }

        public bool TryPurchaseUpgrade(UpgradeType type)
        {
            return TryPurchaseUpgrade(type, out _);
        }

        public bool TryPurchaseUpgrade(UpgradeType type, out bool wasUnlock)
        {
            wasUnlock = false;
            if (IsUpgradeMaxed(type)) return false;

            int levelBefore = GetUpgradeLevel(type);
            int cost = GetUpgradeCost(type);
            if (!TrySpendCoins(cost)) return false;

            wasUnlock = (levelBefore == 0);

            switch (type)
            {
                case UpgradeType.MiniSwarm:
                    _miniSwarmLevel = Mathf.Min(maxUpgradeLevel, _miniSwarmLevel + 1);
                    break;
                case UpgradeType.MegaFrenzy:
                    _megaFrenzyLevel = Mathf.Min(maxUpgradeLevel, _megaFrenzyLevel + 1);
                    break;
                case UpgradeType.MagnetVortex:
                    _magnetVortexLevel = Mathf.Min(maxUpgradeLevel, _magnetVortexLevel + 1);
                    break;
                case UpgradeType.Gold:
                    _goldLevel = Mathf.Min(maxUpgradeLevel, _goldLevel + 1);
                    break;
                case UpgradeType.Clone:
                    _cloneLevel = Mathf.Min(maxUpgradeLevel, _cloneLevel + 1);
                    break;
                case UpgradeType.Feast:
                    _feastLevel = Mathf.Min(maxUpgradeLevel, _feastLevel + 1);
                    break;
            }

            PersistSave();
            OnUpgradesChanged?.Invoke();

            if (AudioManager.Instance != null)
            {
                if (wasUnlock)
                    AudioManager.Instance.PlayEventUnlock();
                else
                    AudioManager.Instance.PlayUpgradeBuy();
            }

            return true;
        }

        public static EventType UpgradeToEventType(UpgradeType type)
        {
            switch (type)
            {
                case UpgradeType.MiniSwarm: return EventType.MiniFruit;
                case UpgradeType.MegaFrenzy: return EventType.MegaBasket;
                case UpgradeType.MagnetVortex: return EventType.Magnet;
                case UpgradeType.Gold: return EventType.Gold;
                case UpgradeType.Clone: return EventType.Clone;
                case UpgradeType.Feast: return EventType.Feast;
                default: return EventType.None;
            }
        }

        public static string GetSkillShortName(UpgradeType type)
        {
            switch (type)
            {
                case UpgradeType.MiniSwarm: return "MINI";
                case UpgradeType.MegaFrenzy: return "MEGA";
                case UpgradeType.MagnetVortex: return "MAGNET";
                case UpgradeType.Gold: return "GOLD";
                case UpgradeType.Clone: return "CLONE";
                case UpgradeType.Feast: return "FEAST";
                default: return string.Empty;
            }
        }
    }
}
