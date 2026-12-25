using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatchTheFruit
{
    /// <summary>
    /// Manages target-fruit cycling, warning blink, fairness grace window, and fruit sprite/color lookup
    /// for GameMode.Craving ("Catch ONLY 1 fruit type • Wrong fruit explodes like a Bomb!").
    /// </summary>
    public class CravingModeController : MonoBehaviour
    {
        public static CravingModeController Instance { get; private set; }

        private static readonly FruitType[] RegularFruitPool =
        {
            FruitType.Apple,
            FruitType.Banana,
            FruitType.Orange,
            FruitType.Watermelon,
            FruitType.Strawberry
        };

        [Header("Target Cycle & Fairness Timing")]
        [SerializeField] private float switchIntervalMin = 10.0f;
        [SerializeField] private float switchIntervalMax = 12.0f;
        [Tooltip("Final seconds before a switch when the HUD target icon blinks gently as a warning.")]
        [SerializeField] private float warningBlinkLeadSeconds = 2.0f;
        [Tooltip("Fairness grace window after target switches so old-target fruits already falling do not explode unfairly.")]
        [SerializeField] private float postSwitchGraceSeconds = 1.05f;
        [Tooltip("Airborne old-target fruits already below this world Y when target switches are permanently exempted from exploding.")]
        [SerializeField] private float switchLowAltitudeSafeY = 2.6f;

        [Header("Craving Spawn & Scoring Balance")]
        [Tooltip("Share of regular fruit spawns guaranteed to match CurrentTargetFruit in Craving mode (e.g. 0.50 = 50%).")]
        [SerializeField, Range(0.25f, 0.85f)] private float targetFruitSpawnChance = 0.50f;
        [Tooltip("Score bonus multiplier applied to target fruits sold in Craving mode (e.g. 1.25 = +25% bonus).")]
        [SerializeField] private float targetScoreBonusMultiplier = 1.25f;

        [Header("Fallback Fruit Sprites (Auto-resolved from Theme or Pool if unassigned)")]
        [SerializeField] private Sprite appleFallbackSprite;
        [SerializeField] private Sprite bananaFallbackSprite;
        [SerializeField] private Sprite orangeFallbackSprite;
        [SerializeField] private Sprite watermelonFallbackSprite;
        [SerializeField] private Sprite strawberryFallbackSprite;

        private bool _subscribedGame;

        public FruitType CurrentTargetFruit { get; private set; } = FruitType.Apple;
        public FruitType PreviousTargetFruit { get; private set; } = FruitType.Apple;
        public bool HasPreviousTarget { get; private set; }
        public float SwitchTimeRemaining { get; private set; }
        public float CurrentCycleDuration { get; private set; } = 11.0f;
        public float GraceTimeRemaining { get; private set; }

        public float TargetFruitSpawnChance => Mathf.Clamp(targetFruitSpawnChance, 0.25f, 0.85f);
        public float TargetScoreBonusMultiplier => Mathf.Max(1.0f, targetScoreBonusMultiplier);

        public bool IsCravingActive => GameManager.Instance != null && GameManager.Instance.CurrentMode == GameMode.Craving;
        public bool IsWarningBlinking => IsCravingActive && SwitchTimeRemaining > 0f && SwitchTimeRemaining <= warningBlinkLeadSeconds;
        public bool IsInGracePeriod => IsCravingActive && GraceTimeRemaining > 0f;
        public float NormalizedCycleRemaining => CurrentCycleDuration > 0.01f
            ? Mathf.Clamp01(SwitchTimeRemaining / CurrentCycleDuration)
            : 1f;

        /// <summary>
        /// (newTargetFruit, isInitialRunTarget)
        /// </summary>
        public event Action<FruitType, bool> OnTargetFruitChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnEnable()
        {
            TrySubscribe();
        }

        private void Start()
        {
            TrySubscribe();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Unsubscribe();
        }

        private void TrySubscribe()
        {
            if (_subscribedGame || GameManager.Instance == null) return;
            GameManager.Instance.OnRunStarted += HandleRunStarted;
            _subscribedGame = true;
        }

        private void Unsubscribe()
        {
            if (!_subscribedGame || GameManager.Instance == null) return;
            GameManager.Instance.OnRunStarted -= HandleRunStarted;
            _subscribedGame = false;
        }

        private void HandleRunStarted(GameMode mode)
        {
            if (mode != GameMode.Craving)
            {
                GraceTimeRemaining = 0f;
                HasPreviousTarget = false;
                return;
            }

            RollInitialTarget();
        }

        public void RollInitialTarget()
        {
            HasPreviousTarget = false;
            GraceTimeRemaining = 0f;
            CurrentTargetFruit = RegularFruitPool[UnityEngine.Random.Range(0, RegularFruitPool.Length)];
            PreviousTargetFruit = CurrentTargetFruit;
            ResetCycleTimer();
            OnTargetFruitChanged?.Invoke(CurrentTargetFruit, true);
        }

        private void ResetCycleTimer()
        {
            float minDur = Mathf.Max(4.0f, switchIntervalMin);
            float maxDur = Mathf.Max(minDur, switchIntervalMax);
            CurrentCycleDuration = UnityEngine.Random.Range(minDur, maxDur);
            SwitchTimeRemaining = CurrentCycleDuration;
        }

        private void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.CurrentMode != GameMode.Craving || gm.CurrentState != GameState.Playing)
                return;

            float dt = Time.deltaTime;
            if (GraceTimeRemaining > 0f)
            {
                GraceTimeRemaining = Mathf.Max(0f, GraceTimeRemaining - dt);
            }

            SwitchTimeRemaining -= dt;
            if (SwitchTimeRemaining <= 0f)
            {
                SwitchToNextTarget();
            }
        }

        public void SwitchToNextTarget()
        {
            FruitType oldTarget = CurrentTargetFruit;
            FruitType nextTarget = PickDifferentRegularFruit(oldTarget);

            PreviousTargetFruit = oldTarget;
            HasPreviousTarget = true;
            CurrentTargetFruit = nextTarget;
            GraceTimeRemaining = Mathf.Max(0.25f, postSwitchGraceSeconds);
            ResetCycleTimer();

            // Stamp low/mid-screen airborne fruits of the previous target as grace-safe so they never explode unfairly
            List<FruitItem> active = FruitItem.ActiveFruits;
            for (int i = 0; i < active.Count; i++)
            {
                FruitItem f = active[i];
                if (f == null || f.HasBeenHandled || f.IsHazard) continue;
                if (f.Type == oldTarget && f.transform.position.y <= switchLowAltitudeSafeY)
                {
                    f.MarkCravingSwitchGraceSafe();
                }
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayStickerTap();
            }

            if (JuiceVFXManager.Instance != null)
            {
                Color accent = GetFruitAccentColor(nextTarget);
                JuiceVFXManager.Instance.SpawnFloatingText(
                    new Vector3(0f, 1.35f, 0f),
                    $"CRAVING:\n{GetFruitShortName(nextTarget)}!",
                    accent,
                    1.28f,
                    true,
                    Color.white
                );
            }

            OnTargetFruitChanged?.Invoke(CurrentTargetFruit, false);
        }

        private static FruitType PickDifferentRegularFruit(FruitType exclude)
        {
            if (RegularFruitPool.Length <= 1) return RegularFruitPool[0];
            int startOffset = UnityEngine.Random.Range(0, RegularFruitPool.Length - 1);
            int cur = 0;
            for (int i = 0; i < RegularFruitPool.Length; i++)
            {
                if (RegularFruitPool[i] == exclude) continue;
                if (cur == startOffset) return RegularFruitPool[i];
                cur++;
            }
            return RegularFruitPool[0];
        }

        /// <summary>
        /// Returns true if a non-hazard fruit entering the basket in Craving mode must detonate like a Bomb.
        /// Heart & GoldenStarfruit NEVER explode. Grace-exempt old targets & Feast fruits NEVER explode.
        /// </summary>
        public bool ShouldExplodeOnBasketEnter(FruitItem fruit)
        {
            if (!IsCravingActive || fruit == null || fruit.HasBeenHandled) return false;
            if (fruit.IsHeartPickup || fruit.IsGoldenStarfruit) return false;
            if (fruit.IsFeastFruit || (EventManager.Instance != null && EventManager.Instance.ActiveEvent == EventType.Feast))
                return false;
            if (fruit.IsCravingApprovedInBasket) return false;
            if (fruit.Type == CurrentTargetFruit) return false;
            if (fruit.IsCravingGraceSafe) return false;
            if (IsInGracePeriod && HasPreviousTarget && fruit.Type == PreviousTargetFruit) return false;

            return true;
        }

        /// <summary>
        /// Returns true ONLY when a dropped/spilled fruit in Craving mode should cost 1 HP.
        /// Wrong fruits, Hearts, and Starfruits falling outside NEVER cost HP.
        /// Fruits that were spawned as wrong fruits right before switching to become the new target also do NOT cost HP if missed.
        /// </summary>
        public bool ShouldDeductLifeOnKillZone(FruitItem fruit, bool wasSpilled)
        {
            if (!IsCravingActive || fruit == null) return false;
            if (fruit.IsHazard || fruit.IsHeartPickup || fruit.IsGoldenStarfruit) return false;
            if (fruit.Type != CurrentTargetFruit) return false;

            // Fairness guard: if this fruit spawned when players were supposed to DODGE it, missing it from the air costs 0 HP
            if (!wasSpilled && fruit.HasCravingSpawnTarget && fruit.CravingTargetAtSpawn != CurrentTargetFruit)
            {
                return false;
            }

            return true;
        }

        /// <summary>
        /// Strict Magnet safety filter: MAGNET in Craving mode ONLY pulls CurrentTargetFruit, Heart, and GoldenStarfruit.
        /// NEVER pulls wrong fruits into the basket!
        /// </summary>
        public bool IsSafeForMagnet(FruitItem fruit)
        {
            if (fruit == null || fruit.IsHazard) return false;
            if (fruit.IsHeartPickup || fruit.IsGoldenStarfruit) return true;
            return fruit.Type == CurrentTargetFruit;
        }

        public static string GetPoolKeyForFruit(FruitType type)
        {
            switch (type)
            {
                case FruitType.Apple: return "Apple";
                case FruitType.Banana: return "Banana";
                case FruitType.Orange: return "Orange";
                case FruitType.Watermelon: return "Watermelon";
                case FruitType.Strawberry: return "Strawberry";
                default: return "Apple";
            }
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

        public static Color GetFruitAccentColor(FruitType type)
        {
            switch (type)
            {
                case FruitType.Apple: return new Color(1.00f, 0.24f, 0.24f, 1f);
                case FruitType.Banana: return new Color(1.00f, 0.88f, 0.18f, 1f);
                case FruitType.Orange: return new Color(1.00f, 0.56f, 0.10f, 1f);
                case FruitType.Watermelon: return new Color(0.24f, 0.86f, 0.38f, 1f);
                case FruitType.Strawberry: return new Color(1.00f, 0.26f, 0.54f, 1f);
                default: return Color.white;
            }
        }

        public Sprite GetFruitSprite(FruitType type)
        {
            ThemeDefinition theme = ThemeManager.Instance != null ? ThemeManager.Instance.CurrentTheme : null;
            if (theme != null)
            {
                Sprite themed = theme.GetFruitSprite(type);
                if (themed != null) return themed;
            }

            switch (type)
            {
                case FruitType.Apple: if (appleFallbackSprite != null) return appleFallbackSprite; break;
                case FruitType.Banana: if (bananaFallbackSprite != null) return bananaFallbackSprite; break;
                case FruitType.Orange: if (orangeFallbackSprite != null) return orangeFallbackSprite; break;
                case FruitType.Watermelon: if (watermelonFallbackSprite != null) return watermelonFallbackSprite; break;
                case FruitType.Strawberry: if (strawberryFallbackSprite != null) return strawberryFallbackSprite; break;
            }

            return null;
        }

        public void SetFallbackSprites(Sprite apple, Sprite banana, Sprite orange, Sprite watermelon, Sprite strawberry)
        {
            if (apple != null) appleFallbackSprite = apple;
            if (banana != null) bananaFallbackSprite = banana;
            if (orange != null) orangeFallbackSprite = orange;
            if (watermelon != null) watermelonFallbackSprite = watermelon;
            if (strawberry != null) strawberryFallbackSprite = strawberry;
        }
    }
}
