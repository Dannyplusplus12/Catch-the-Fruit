using System;
using UnityEngine;

namespace CatchTheFruit
{
    public enum DailyOrderType
    {
        SellBigStack = 0,
        SellSpecificFruitPair = 1,
        JuicyOrJackpotSells = 2,
        ReachScoreInRun = 3,
        TotalFruitsSoldInRun = 4,
        SurviveSecondsInRun = 5
    }

    [Serializable]
    public struct DailyOrderSpec
    {
        public string DateKey;
        public DailyOrderType OrderType;
        public int TargetValue;
        public int SubRequirement;
        public FruitType TargetFruit;
        public int RewardCoins;
    }

    /// <summary>
    /// Deterministic daily mission generator & tracker for GameMode.DailyOrder.
    /// Uses real local date ("yyyyMMdd") with platform-independent FNV-1a hashing
    /// and persists completion + claim state via PlayerPrefs.
    /// </summary>
    public class DailyOrderManager : MonoBehaviour
    {
        public static DailyOrderManager Instance { get; private set; }

        private const string PrefDateKey = "CatchTheFruit_DailyOrder_Date";
        private const string PrefBestProgressKey = "CatchTheFruit_DailyOrder_BestProgress";
        private const string PrefCompletedKey = "CatchTheFruit_DailyOrder_Completed";
        private const string PrefClaimedKey = "CatchTheFruit_DailyOrder_Claimed";

        private static readonly FruitType[] EligibleRegularFruits =
        {
            FruitType.Apple,
            FruitType.Banana,
            FruitType.Orange,
            FruitType.Watermelon,
            FruitType.Strawberry
        };

        [Header("Daily Order Reward Settings")]
        [SerializeField] private int minOrderRewardCoins = 160;
        [SerializeField] private int maxOrderRewardCoins = 280;

        [Header("Template Targets (Single Run)")]
        [SerializeField] private int bigStackMinFruits = 5;
        [SerializeField] private int bigStackSellsRequired = 2;
        [SerializeField] private int specificFruitMinInStack = 2;
        [SerializeField] private int specificFruitSellsRequired = 2;
        [SerializeField] private int juicySellsRequired = 3;
        [SerializeField] private int reachScoreTarget = 600;
        [SerializeField] private int totalFruitsSoldTarget = 20;
        [SerializeField] private int surviveSecondsTarget = 45;

        private DailyOrderSpec _todayOrder;
        private int _currentRunProgress;
        private int _bestProgressToday;
        private bool _isCompleted;
        private bool _isClaimed;
        private bool _completedDuringCurrentRun;
        private bool _subscribedGame;
        private float _dateCheckTimer;

        public DailyOrderSpec TodayOrder => _todayOrder;
        public int CurrentRunProgress => _currentRunProgress;
        public int BestProgressToday => _bestProgressToday;
        public int TargetValue => Mathf.Max(1, _todayOrder.TargetValue);
        public int RewardCoins => Mathf.Max(10, _todayOrder.RewardCoins);
        public bool IsCompleted => _isCompleted;
        public bool IsClaimed => _isClaimed;
        public bool CompletedDuringCurrentRun => _completedDuringCurrentRun;

        /// <summary>
        /// True when the Main Menu DAILY ORDER button should display a red/reward attention badge
        /// (either today's order is not completed yet, or completed and waiting to be claimed).
        /// </summary>
        public bool HasAttentionBadge => !_isClaimed;

        public bool CanClaimReward => _isCompleted && !_isClaimed;

        public int DisplayedProgress
        {
            get
            {
                if (_isCompleted) return TargetValue;
                var gm = GameManager.Instance;
                bool activeDailyRun = gm != null
                    && gm.CurrentMode == GameMode.DailyOrder
                    && (gm.CurrentState == GameState.Playing
                        || gm.CurrentState == GameState.Paused
                        || gm.CurrentState == GameState.RevivePrompt
                        || gm.CurrentState == GameState.ReviveCountdown);
                return Mathf.Clamp(activeDailyRun ? _currentRunProgress : _bestProgressToday, 0, TargetValue);
            }
        }

        public float NormalizedProgress => Mathf.Clamp01((float)DisplayedProgress / TargetValue);

        public event Action OnDailyOrderStateChanged;
        public event Action<DailyOrderSpec> OnDailyOrderCompletedJustNow;
        public event Action<int, bool> OnDailyRewardClaimed;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            EnsureTodayOrderLoaded();
        }

        private void OnEnable()
        {
            TrySubscribe();
        }

        private void Start()
        {
            TrySubscribe();
            EnsureTodayOrderLoaded();
            OnDailyOrderStateChanged?.Invoke();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Unsubscribe();
        }

        private void Update()
        {
            _dateCheckTimer -= Time.unscaledDeltaTime;
            if (_dateCheckTimer <= 0f)
            {
                _dateCheckTimer = 5.0f;
                EnsureTodayOrderLoaded();
            }

            var gm = GameManager.Instance;
            if (gm == null || gm.CurrentMode != GameMode.DailyOrder || gm.CurrentState != GameState.Playing)
                return;

            if (_isCompleted) return;

            if (_todayOrder.OrderType == DailyOrderType.SurviveSecondsInRun)
            {
                int secs = Mathf.FloorToInt(gm.ElapsedPlayTime);
                if (secs != _currentRunProgress)
                {
                    SetRunProgress(secs);
                }
            }
        }

        private void TrySubscribe()
        {
            if (_subscribedGame || GameManager.Instance == null) return;
            var gm = GameManager.Instance;
            gm.OnRunStarted += HandleRunStarted;
            gm.OnScoreChanged += HandleScoreChanged;
            _subscribedGame = true;
        }

        private void Unsubscribe()
        {
            if (!_subscribedGame || GameManager.Instance == null) return;
            var gm = GameManager.Instance;
            gm.OnRunStarted -= HandleRunStarted;
            gm.OnScoreChanged -= HandleScoreChanged;
            _subscribedGame = false;
        }

        public void EnsureTodayOrderLoaded()
        {
            string today = DateTime.Now.ToString("yyyyMMdd");
            if (string.Equals(_todayOrder.DateKey, today, StringComparison.Ordinal))
                return;

            _todayOrder = BuildDeterministicOrderForDate(today);

            string savedDate = PlayerPrefs.GetString(PrefDateKey, string.Empty);
            if (string.Equals(savedDate, today, StringComparison.Ordinal))
            {
                _bestProgressToday = Mathf.Clamp(PlayerPrefs.GetInt(PrefBestProgressKey, 0), 0, _todayOrder.TargetValue);
                _isCompleted = PlayerPrefs.GetInt(PrefCompletedKey, 0) == 1;
                _isClaimed = PlayerPrefs.GetInt(PrefClaimedKey, 0) == 1;
                if (_isCompleted) _bestProgressToday = _todayOrder.TargetValue;
            }
            else
            {
                _currentRunProgress = 0;
                _bestProgressToday = 0;
                _isCompleted = false;
                _isClaimed = false;
                _completedDuringCurrentRun = false;
                SaveState();
            }

            OnDailyOrderStateChanged?.Invoke();
        }

        private DailyOrderSpec BuildDeterministicOrderForDate(string dateKey)
        {
            uint h0 = ComputeFnv1aHash(dateKey + "_CTF_ORDER_TYPE");
            uint h1 = ComputeFnv1aHash(dateKey + "_CTF_ORDER_FRUIT");
            uint h2 = ComputeFnv1aHash(dateKey + "_CTF_ORDER_REWARD");

            const int templateCount = 6;
            var orderType = (DailyOrderType)(h0 % templateCount);
            FruitType targetFruit = EligibleRegularFruits[h1 % (uint)EligibleRegularFruits.Length];

            int minCoin = Mathf.Max(50, minOrderRewardCoins);
            int maxCoin = Mathf.Max(minCoin, maxOrderRewardCoins);
            int steps = Mathf.Max(1, (maxCoin - minCoin) / 10 + 1);
            int reward = minCoin + (int)(h2 % (uint)steps) * 10;

            int targetVal = 1;
            int subReq = 0;

            switch (orderType)
            {
                case DailyOrderType.SellBigStack:
                    subReq = Mathf.Max(3, bigStackMinFruits);
                    targetVal = Mathf.Max(1, bigStackSellsRequired);
                    break;

                case DailyOrderType.SellSpecificFruitPair:
                    subReq = Mathf.Max(2, specificFruitMinInStack);
                    targetVal = Mathf.Max(1, specificFruitSellsRequired);
                    break;

                case DailyOrderType.JuicyOrJackpotSells:
                    targetVal = Mathf.Max(1, juicySellsRequired);
                    break;

                case DailyOrderType.ReachScoreInRun:
                    targetVal = Mathf.Max(100, reachScoreTarget);
                    break;

                case DailyOrderType.TotalFruitsSoldInRun:
                    targetVal = Mathf.Max(5, totalFruitsSoldTarget);
                    break;

                case DailyOrderType.SurviveSecondsInRun:
                    targetVal = Mathf.Max(15, surviveSecondsTarget);
                    break;
            }

            return new DailyOrderSpec
            {
                DateKey = dateKey,
                OrderType = orderType,
                TargetValue = targetVal,
                SubRequirement = subReq,
                TargetFruit = targetFruit,
                RewardCoins = reward
            };
        }

        private static uint ComputeFnv1aHash(string input)
        {
            uint hash = 2166136261u;
            if (string.IsNullOrEmpty(input)) return hash;
            for (int i = 0; i < input.Length; i++)
            {
                hash ^= input[i];
                hash *= 16777619u;
            }
            return hash;
        }

        private void HandleRunStarted(GameMode mode)
        {
            EnsureTodayOrderLoaded();
            _completedDuringCurrentRun = false;
            if (mode != GameMode.DailyOrder) return;

            _currentRunProgress = _isCompleted ? TargetValue : 0;
            OnDailyOrderStateChanged?.Invoke();
        }

        private void HandleScoreChanged(int newScore, int delta, int tierIndex)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.CurrentMode != GameMode.DailyOrder || gm.CurrentState != GameState.Playing)
                return;
            if (_isCompleted) return;

            if (_todayOrder.OrderType == DailyOrderType.ReachScoreInRun)
            {
                SetRunProgress(newScore);
            }
        }

        /// <summary>
        /// Called by BasketSellController whenever a batch of fruits is sold.
        /// soldCountsByFruitType is indexed by (int)FruitType.
        /// </summary>
        public void NotifyBatchSold(int finalBatchScore, int totalFruitsSold, int tierIndex, int[] soldCountsByFruitType)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.CurrentMode != GameMode.DailyOrder || gm.CurrentState != GameState.Playing)
                return;
            if (_isCompleted || totalFruitsSold <= 0) return;

            switch (_todayOrder.OrderType)
            {
                case DailyOrderType.SellBigStack:
                    if (totalFruitsSold >= _todayOrder.SubRequirement)
                    {
                        SetRunProgress(_currentRunProgress + 1);
                    }
                    break;

                case DailyOrderType.SellSpecificFruitPair:
                    int fruitIdx = (int)_todayOrder.TargetFruit;
                    if (soldCountsByFruitType != null
                        && fruitIdx >= 0
                        && fruitIdx < soldCountsByFruitType.Length
                        && soldCountsByFruitType[fruitIdx] >= _todayOrder.SubRequirement)
                    {
                        SetRunProgress(_currentRunProgress + 1);
                    }
                    break;

                case DailyOrderType.JuicyOrJackpotSells:
                    if (tierIndex >= 2)
                    {
                        SetRunProgress(_currentRunProgress + 1);
                    }
                    break;

                case DailyOrderType.TotalFruitsSoldInRun:
                    SetRunProgress(_currentRunProgress + totalFruitsSold);
                    break;
            }
        }

        private void SetRunProgress(int newProgress)
        {
            if (_isCompleted) return;

            int clamped = Mathf.Clamp(newProgress, 0, TargetValue);
            bool changed = clamped != _currentRunProgress;
            _currentRunProgress = clamped;

            if (_currentRunProgress > _bestProgressToday)
            {
                _bestProgressToday = _currentRunProgress;
                changed = true;
            }

            if (_currentRunProgress >= TargetValue)
            {
                _isCompleted = true;
                _completedDuringCurrentRun = true;
                _bestProgressToday = TargetValue;
                SaveState();

                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlayStarfruitFanfare();
                }

                if (JuiceVFXManager.Instance != null)
                {
                    Vector3 pos = new Vector3(0f, -1.6f, 0f);
                    JuiceVFXManager.Instance.SpawnCoinSparkle(pos, 26);
                    JuiceVFXManager.Instance.SpawnFloatingText(
                        pos,
                        "DAILY ORDER\nCOMPLETE!",
                        new Color(1.00f, 0.90f, 0.18f, 1f),
                        1.45f,
                        true,
                        new Color(0.24f, 1.00f, 0.62f, 1f)
                    );
                }

                OnDailyOrderCompletedJustNow?.Invoke(_todayOrder);
                OnDailyOrderStateChanged?.Invoke();
                return;
            }

            if (changed)
            {
                SaveState();
                OnDailyOrderStateChanged?.Invoke();
            }
        }

        /// <summary>
        /// Claims today's completed Daily Order coin reward.
        /// Clean hook supporting both standard 1x claim and 2X REWARD (Rewarded Ad) claim.
        /// </summary>
        public int ClaimDailyReward(bool doubled = false)
        {
            EnsureTodayOrderLoaded();
            if (!_isCompleted || _isClaimed) return 0;

            int payout = RewardCoins * (doubled ? 2 : 1);
            _isClaimed = true;
            SaveState();

            if (EconomyManager.Instance != null)
            {
                EconomyManager.Instance.AddCoins(payout);
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayStarfruitFanfare();
                AudioManager.Instance.PlayUpgradeBuy();
            }

            OnDailyRewardClaimed?.Invoke(payout, doubled);
            OnDailyOrderStateChanged?.Invoke();
            return payout;
        }

        private void SaveState()
        {
            if (string.IsNullOrEmpty(_todayOrder.DateKey)) return;
            PlayerPrefs.SetString(PrefDateKey, _todayOrder.DateKey);
            PlayerPrefs.SetInt(PrefBestProgressKey, _bestProgressToday);
            PlayerPrefs.SetInt(PrefCompletedKey, _isCompleted ? 1 : 0);
            PlayerPrefs.SetInt(PrefClaimedKey, _isClaimed ? 1 : 0);
            PlayerPrefs.Save();
        }

        public string GetHudPillText()
        {
            EnsureTodayOrderLoaded();
            if (_isClaimed)
            {
                return $"ORDER DONE ✓  •  {GetShortGoalLabel(TargetValue)}";
            }
            if (_isCompleted)
            {
                return $"ORDER COMPLETE!  •  +{RewardCoins} COINS";
            }
            return GetShortGoalLabel(DisplayedProgress);
        }

        public string GetShortGoalLabel(int progress)
        {
            int target = TargetValue;
            switch (_todayOrder.OrderType)
            {
                case DailyOrderType.SellBigStack:
                    return $"{_todayOrder.SubRequirement}+ STACK  {progress}/{target}";
                case DailyOrderType.SellSpecificFruitPair:
                    return $"{_todayOrder.SubRequirement}+ {GetFruitShortName(_todayOrder.TargetFruit)}  {progress}/{target}";
                case DailyOrderType.JuicyOrJackpotSells:
                    return $"JUICY!  {progress}/{target}";
                case DailyOrderType.ReachScoreInRun:
                    return $"SCORE  {progress}/{target}";
                case DailyOrderType.TotalFruitsSoldInRun:
                    return $"SELL FRUITS  {progress}/{target}";
                case DailyOrderType.SurviveSecondsInRun:
                    return $"SURVIVE  {progress}/{target}s";
                default:
                    return $"ORDER  {progress}/{target}";
            }
        }

        public string GetMenuSummaryText()
        {
            EnsureTodayOrderLoaded();
            string mission;
            switch (_todayOrder.OrderType)
            {
                case DailyOrderType.SellBigStack:
                    mission = $"Sell a {_todayOrder.SubRequirement}+ fruit basket {TargetValue}x in 1 run";
                    break;
                case DailyOrderType.SellSpecificFruitPair:
                    mission = $"Sell {_todayOrder.SubRequirement}+ {GetFruitShortName(_todayOrder.TargetFruit)} in one basket {TargetValue}x (1 run)";
                    break;
                case DailyOrderType.JuicyOrJackpotSells:
                    mission = $"Hit JUICY! or JACKPOT! {TargetValue}x in 1 run";
                    break;
                case DailyOrderType.ReachScoreInRun:
                    mission = $"Score {TargetValue} pts in 1 run";
                    break;
                case DailyOrderType.TotalFruitsSoldInRun:
                    mission = $"Sell {TargetValue} fruits total in 1 run";
                    break;
                case DailyOrderType.SurviveSecondsInRun:
                    mission = $"Survive {TargetValue}s in 1 run";
                    break;
                default:
                    mission = "Complete today's market order";
                    break;
            }

            if (_isClaimed)
            {
                return $"{mission}  •  CLAIMED ✓";
            }
            if (_isCompleted)
            {
                return $"{mission}  •  READY TO CLAIM +{RewardCoins}!";
            }
            return $"{mission} ({DisplayedProgress}/{TargetValue})  •  +{RewardCoins} COINS";
        }

        public static string GetFruitShortName(FruitType type)
        {
            switch (type)
            {
                case FruitType.Apple: return "APPLE";
                case FruitType.Banana: return "BANANA";
                case FruitType.Orange: return "ORANGE";
                case FruitType.Watermelon: return "MELON";
                case FruitType.Strawberry: return "BERRY";
                default: return "FRUIT";
            }
        }
    }
}
