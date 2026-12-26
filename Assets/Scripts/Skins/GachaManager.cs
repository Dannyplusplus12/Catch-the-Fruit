using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatchTheFruit
{
    public struct GachaResult
    {
        public SkinItemDefinition item;
        public SkinRarity rarity;
        public bool isDuplicate;
        public bool isJackpot;
        public int coinsRefunded;
        public bool pityTriggered;
        public int jackpotCoins;
    }

    /// <summary>
    /// Coin-only Gacha system with transparent published rates, duplicate coin refunds,
    /// and a 10-pull Rare+ pity guarantee persisted in PlayerPrefs.
    /// No real-money IAP is ever used directly to pull.
    /// </summary>
    public class GachaManager : MonoBehaviour
    {
        public static GachaManager Instance { get; private set; }

        public const string PullsSinceRarePlusPrefKey = "CatchTheFruit_GachaPity_v1";

        public const int DefaultPullCost = 500;
        public const float DefaultCommonRate = 0.60f;
        public const float DefaultRareRate = 0.28f;
        public const float DefaultEpicRate = 0.10f;
        public const float DefaultJackpotRate = 0.02f;
        public const int DefaultJackpotCoins = 1500;

        public const int DefaultCommonDuplicateRefund = 200;
        public const int DefaultRareDuplicateRefund = 350;
        public const int DefaultEpicDuplicateRefund = 450;
        public const int DefaultPityThreshold = 10;

        [Header("Coin-Only Pull Cost")]
        [SerializeField] private int pullCost = DefaultPullCost;

        [Header("Published Drop Rates (Should Sum to 1.0)")]
        [Range(0f, 1f)] [SerializeField] private float commonRate = DefaultCommonRate;
        [Range(0f, 1f)] [SerializeField] private float rareRate = DefaultRareRate;
        [Range(0f, 1f)] [SerializeField] private float epicRate = DefaultEpicRate;
        [Range(0f, 1f)] [SerializeField] private float jackpotRate = DefaultJackpotRate;
        [SerializeField] private int jackpotCoinReward = DefaultJackpotCoins;

        [Header("Duplicate Refunds (Coins)")]
        [SerializeField] private int commonDuplicateRefund = DefaultCommonDuplicateRefund;
        [SerializeField] private int rareDuplicateRefund = DefaultRareDuplicateRefund;
        [SerializeField] private int epicDuplicateRefund = DefaultEpicDuplicateRefund;

        [Header("Pity Guarantee")]
        [Tooltip("On this pull count without a Rare+ drop, guarantee Rare or Epic.")]
        [SerializeField] private int pityThreshold = DefaultPityThreshold;

        private int _pullsSinceRarePlus;

        public int PullCost => pullCost;
        public float CommonRate => commonRate;
        public float RareRate => rareRate;
        public float EpicRate => epicRate;
        public float JackpotRate => jackpotRate;
        public int JackpotCoinReward => jackpotCoinReward;
        public int CommonDuplicateRefund => commonDuplicateRefund;
        public int RareDuplicateRefund => rareDuplicateRefund;
        public int EpicDuplicateRefund => epicDuplicateRefund;
        public int PityThreshold => Mathf.Max(1, pityThreshold);
        public int PullsSinceRarePlus => _pullsSinceRarePlus;

        public event Action<GachaResult> OnGachaPulled;
        public event Action<int, int> OnPityChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            _pullsSinceRarePlus = Mathf.Max(0, PlayerPrefs.GetInt(PullsSinceRarePlusPrefKey, 0));
        }

        private void Start()
        {
            OnPityChanged?.Invoke(_pullsSinceRarePlus, PityThreshold);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public bool CanAffordPull()
        {
            return EconomyManager.Instance != null && EconomyManager.Instance.Coins >= pullCost;
        }

        public int GetDuplicateRefund(SkinRarity rarity)
        {
            switch (rarity)
            {
                case SkinRarity.Common: return commonDuplicateRefund;
                case SkinRarity.Rare: return rareDuplicateRefund;
                case SkinRarity.Epic: return epicDuplicateRefund;
                default: return commonDuplicateRefund;
            }
        }

        public bool TryPull(out GachaResult result, out string failReason)
        {
            result = default;
            failReason = string.Empty;

            if (EconomyManager.Instance == null)
            {
                failReason = "ECONOMY_UNAVAILABLE";
                return false;
            }

            if (!EconomyManager.Instance.TrySpendCoins(pullCost))
            {
                failReason = "NOT_ENOUGH_COINS";
                return false;
            }

            result = ExecuteRoll();
            OnGachaPulled?.Invoke(result);
            OnPityChanged?.Invoke(_pullsSinceRarePlus, PityThreshold);
            return true;
        }

        private GachaResult ExecuteRoll()
        {
            var result = new GachaResult();
            int nextPullNumber = _pullsSinceRarePlus + 1;
            bool pityTriggered = nextPullNumber >= PityThreshold;

            bool isJackpot = false;
            SkinRarity rolledRarity;

            if (pityTriggered)
            {
                // Guaranteed Rare or Epic on the 10th pull without Rare+
                float rarePlusTotal = Mathf.Max(0.0001f, rareRate + epicRate);
                rolledRarity = UnityEngine.Random.value < (epicRate / rarePlusTotal)
                    ? SkinRarity.Epic
                    : SkinRarity.Rare;
                result.pityTriggered = true;
            }
            else
            {
                float total = Mathf.Max(0.0001f, commonRate + rareRate + epicRate + jackpotRate);
                float roll = UnityEngine.Random.value * total;

                if (roll < jackpotRate)
                {
                    isJackpot = true;
                    rolledRarity = SkinRarity.Epic;
                }
                else if (roll < jackpotRate + epicRate)
                {
                    rolledRarity = SkinRarity.Epic;
                }
                else if (roll < jackpotRate + epicRate + rareRate)
                {
                    rolledRarity = SkinRarity.Rare;
                }
                else
                {
                    rolledRarity = SkinRarity.Common;
                }
            }

            if (isJackpot)
            {
                result.isJackpot = true;
                result.rarity = SkinRarity.Epic;
                result.jackpotCoins = jackpotCoinReward;
                result.coinsRefunded = jackpotCoinReward;
                _pullsSinceRarePlus = 0;
                PersistPity();

                if (EconomyManager.Instance != null)
                {
                    EconomyManager.Instance.AddCoins(jackpotCoinReward);
                }
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlayStarfruitFanfare();
                }
                if (JuiceVFXManager.Instance != null)
                {
                    JuiceVFXManager.Instance.SpawnCoinSparkle(Vector3.zero, 32);
                }
                return result;
            }

            // Pick a GachaOnly item of the rolled rarity (fallback to any GachaOnly item if bucket is empty)
            SkinItemDefinition picked = PickGachaItem(rolledRarity);
            if (picked == null)
            {
                // Safety fallback if developer hasn't created GachaOnly assets yet: award refund so player never loses coins for nothing
                result.rarity = rolledRarity;
                result.isDuplicate = true;
                result.coinsRefunded = GetDuplicateRefund(rolledRarity);
                if (EconomyManager.Instance != null)
                {
                    EconomyManager.Instance.AddCoins(result.coinsRefunded);
                }
                _pullsSinceRarePlus = (rolledRarity >= SkinRarity.Rare) ? 0 : nextPullNumber;
                PersistPity();
                Debug.LogWarning("[GachaManager] No SkinItemDefinition assets with source=GachaOnly found; refunded duplicate coins.");
                return result;
            }

            result.item = picked;
            result.rarity = picked.rarity;

            bool alreadyOwned = SkinManager.Instance != null && SkinManager.Instance.IsItemOwned(picked.itemId);
            if (alreadyOwned)
            {
                result.isDuplicate = true;
                result.coinsRefunded = GetDuplicateRefund(picked.rarity);
                if (EconomyManager.Instance != null && result.coinsRefunded > 0)
                {
                    EconomyManager.Instance.AddCoins(result.coinsRefunded);
                }
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlayCoinChime();
                }
            }
            else
            {
                result.isDuplicate = false;
                result.coinsRefunded = 0;
                if (SkinManager.Instance != null)
                {
                    SkinManager.Instance.GrantItem(picked.itemId, autoEquipIfEmpty: true);
                }
                if (AudioManager.Instance != null)
                {
                    if (picked.rarity == SkinRarity.Epic)
                        AudioManager.Instance.PlayStarfruitFanfare();
                    else
                        AudioManager.Instance.PlayEventUnlock();
                }
            }

            if (result.rarity >= SkinRarity.Rare || pityTriggered)
            {
                _pullsSinceRarePlus = 0;
            }
            else
            {
                _pullsSinceRarePlus = nextPullNumber;
            }
            PersistPity();

            return result;
        }

        private SkinItemDefinition PickGachaItem(SkinRarity desiredRarity)
        {
            if (SkinManager.Instance == null) return null;

            List<SkinItemDefinition> bucket = SkinManager.Instance.GetItemsBySourceAndRarity(SkinSource.GachaOnly, desiredRarity);
            if (bucket.Count > 0)
            {
                return bucket[UnityEngine.Random.Range(0, bucket.Count)];
            }

            // Fallback across other rarities if desired bucket has no assets configured yet
            SkinRarity[] fallbacks = { SkinRarity.Rare, SkinRarity.Epic, SkinRarity.Common };
            for (int i = 0; i < fallbacks.Length; i++)
            {
                if (fallbacks[i] == desiredRarity) continue;
                bucket = SkinManager.Instance.GetItemsBySourceAndRarity(SkinSource.GachaOnly, fallbacks[i]);
                if (bucket.Count > 0)
                {
                    return bucket[UnityEngine.Random.Range(0, bucket.Count)];
                }
            }

            return null;
        }

        private void PersistPity()
        {
            PlayerPrefs.SetInt(PullsSinceRarePlusPrefKey, _pullsSinceRarePlus);
            PlayerPrefs.Save();
        }
    }
}
