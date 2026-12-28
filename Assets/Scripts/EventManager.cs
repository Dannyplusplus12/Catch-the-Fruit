using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine.InputSystem;
#endif

namespace CatchTheFruit
{
    public enum EventType
    {
        None = 0,
        Magnet = 1,
        MegaBasket = 2,
        MiniFruit = 3,
        Gold = 4,
        Feast = 5
    }

    public class EventManager : MonoBehaviour
    {
        public static EventManager Instance { get; private set; }

        [Header("Trigger Formula: Clamp(Base + SellValue * ValueScaling + UpgradeBonus, 0, MaxBase) + Pity")]
        [SerializeField] private float baseChance = 0.02f;
        [SerializeField] private float valueScaling = 0.00045f;
        [Tooltip("Base ceiling before Hidden Pity and DDA EventLuckMultiplier.")]
        [SerializeField] private float maxTriggerChance = 0.42f;
        [Tooltip("Hard safety cap after adding Hidden Pity and DDA multiplier.")]
        [SerializeField] private float maxTotalTriggerChance = 0.82f;
        [SerializeField] private float postEventCooldownSeconds = 7.0f;

        [Header("Hidden Pity Streak Ramp (No UI Bar — Surprise Jackpot!)")]
        [Tooltip("Pity bonus added on a missed single-fruit sell (sellValue > 0, outside event & cooldown).")]
        [SerializeField] private float pityBonusPerFruit = 0.02f;
        [Tooltip("Flat pity bonus added when selling >= 2 fruits and missing the roll.")]
        [SerializeField] private float pityMultiFruitFlatBonus = 0.06f;
        [Tooltip("Maximum accumulated hidden pity bonus.")]
        [SerializeField] private float maxPityBonus = 0.40f;

        [Header("Event Cash-Out Bonus (Non-Gold Events)")]
        [Tooltip("Score multiplier applied when selling non-gold fruits during an active Event.")]
        [SerializeField] private float activeEventSellBonusMultiplier = 1.25f;

        [Header("Selection Weights (FEAST is rarest jackpot)")]
        [SerializeField] private float standardSelectionWeightMult = 1.0f;
        [SerializeField] private float feastSelectionWeightMult = 0.35f;

        [Header("Timer-Based Fever Durations (Lv1 -> Lv5)")]
        [SerializeField] private float[] miniDurations = { 4.0f, 5.0f, 6.0f, 7.0f, 8.0f };
        [SerializeField] private float[] megaDurations = { 4.0f, 5.0f, 6.0f, 7.0f, 8.0f };
        [SerializeField] private float[] magnetDurations = { 4.0f, 5.0f, 6.0f, 7.0f, 8.0f };
        [SerializeField] private float[] goldDurations = { 3.5f, 4.5f, 5.5f, 6.5f, 7.5f };
        [Tooltip("FEAST is always the shortest duration across every level.")]
        [SerializeField] private float[] feastDurations = { 2.5f, 3.0f, 3.5f, 4.0f, 4.5f };

        [Header("Per-Event Spawn Rate Boosts (Only MINI mild & FEAST heavy)")]
        [SerializeField] private float miniSpawnMultMin = 1.00f;
        [SerializeField] private float miniSpawnMultMax = 1.25f;
        [SerializeField] private float megaSpawnMultMin = 1.00f;
        [SerializeField] private float megaSpawnMultMax = 1.00f;
        [SerializeField] private float magnetSpawnMultMin = 1.00f;
        [SerializeField] private float magnetSpawnMultMax = 1.00f;
        [SerializeField] private float goldSpawnMultMin = 1.00f;
        [SerializeField] private float goldSpawnMultMax = 1.00f;
        [SerializeField] private float feastSpawnMultMin = 2.85f;
        [SerializeField] private float feastSpawnMultMax = 3.85f;

        [Header("1. MINI Settings (Lv1 -> Lv5)")]
        [SerializeField] private float miniScaleMinPower = 0.68f;
        [SerializeField] private float miniScaleMaxPower = 0.48f;
        [SerializeField] private float miniBurstChanceMin = 0.25f;
        [SerializeField] private float miniBurstChanceMax = 0.72f;
        [SerializeField] private float miniDoubleBurstChanceMin = 0.00f;
        [SerializeField] private float miniDoubleBurstChanceMax = 0.36f;

        [Header("2. MEGA Settings (Lv1 -> Lv5)")]
        [SerializeField] private float megaWidthMin = 1.42f;
        [SerializeField] private float megaWidthMax = 1.85f;
        [SerializeField] private float megaGravityMultMin = 1.00f;
        [SerializeField] private float megaGravityMultMax = 1.00f;

        [Header("3. MAGNET Settings (Lv1 -> Lv5)")]
        [SerializeField] private float magnetRadiusMin = 3.25f;
        [SerializeField] private float magnetRadiusMax = 5.60f;
        [SerializeField] private float magnetSuctionSpeedMin = 11.5f;
        [SerializeField] private float magnetSuctionSpeedMax = 21.0f;
        [SerializeField] private float magnetSteerAccelMin = 32.0f;
        [SerializeField] private float magnetSteerAccelMax = 68.0f;
        [SerializeField] private float magnetSwirlStrengthMin = 5.4f;
        [SerializeField] private float magnetSwirlStrengthMax = 8.4f;
        [SerializeField] private Vector2 basketMouthLocalOffset = new Vector2(0f, 0.42f);

        [Header("4. GOLD Settings (Lv1 -> Lv5)")]
        [SerializeField] private float goldValueMultMin = 1.50f;
        [SerializeField] private float goldValueMultMax = 2.50f;
        [SerializeField] private int goldBonusCoinsPerFruitMin = 1;
        [SerializeField] private int goldBonusCoinsPerFruitMax = 3;

        [Header("5. FEAST Settings (Lv1 -> Lv5)")]
        [SerializeField] private float feastStarfruitBonusMin = 0.08f;
        [SerializeField] private float feastStarfruitBonusMax = 0.16f;

        [Header("Scene References")]
        [SerializeField] private BasketController basketController;
        [SerializeField] private EventTransitionController transitionController;

        private EventType _lastEventType = EventType.None;
        private float _cooldownTimer;
        private float _pityBonus;
        private readonly List<EventType> _eligiblePool = new List<EventType>(5);

        private static readonly EventType[] AllEventTypes =
        {
            EventType.MiniFruit,
            EventType.MegaBasket,
            EventType.Magnet,
            EventType.Gold,
            EventType.Feast
        };

        public EventType ActiveEvent { get; private set; } = EventType.None;
        public bool IsEventActive => ActiveEvent != EventType.None;
        public float ActiveEventTimeRemaining { get; private set; }
        public float ActiveEventTotalDuration { get; private set; }
        public float ActiveEventNormalizedRemaining => ActiveEventTotalDuration > 0f
            ? Mathf.Clamp01(ActiveEventTimeRemaining / ActiveEventTotalDuration)
            : 0f;

        public float CooldownRemaining => _cooldownTimer;
        public float CurrentPityBonus => _pityBonus;

        public bool IsFeastNoPenaltyActive => ActiveEvent == EventType.Feast;
        public bool SuppressBombsActive => ActiveEvent == EventType.Feast;

        public float ActiveEventSellBonusMultiplier => IsEventActive ? activeEventSellBonusMultiplier : 1f;

        private float GetEventPowerT(EventType eventType)
        {
            return EconomyManager.Instance != null
                ? EconomyManager.Instance.GetEventPowerNormalized(eventType)
                : 0f;
        }

        public float CurrentSpawnRateMultiplier
        {
            get
            {
                switch (ActiveEvent)
                {
                    case EventType.MiniFruit: return Mathf.Lerp(miniSpawnMultMin, miniSpawnMultMax, GetEventPowerT(EventType.MiniFruit));
                    case EventType.MegaBasket: return Mathf.Lerp(megaSpawnMultMin, megaSpawnMultMax, GetEventPowerT(EventType.MegaBasket));
                    case EventType.Magnet: return Mathf.Lerp(magnetSpawnMultMin, magnetSpawnMultMax, GetEventPowerT(EventType.Magnet));
                    case EventType.Gold: return Mathf.Lerp(goldSpawnMultMin, goldSpawnMultMax, GetEventPowerT(EventType.Gold));
                    case EventType.Feast: return Mathf.Lerp(feastSpawnMultMin, feastSpawnMultMax, GetEventPowerT(EventType.Feast));
                    default: return 1f;
                }
            }
        }

        public float CurrentBasketWidthMultiplier => ActiveEvent == EventType.MegaBasket
            ? Mathf.Lerp(megaWidthMin, megaWidthMax, GetEventPowerT(EventType.MegaBasket))
            : 1f;

        public float CurrentFruitGravityMultiplier => ActiveEvent == EventType.MegaBasket
            ? Mathf.Lerp(megaGravityMultMin, megaGravityMultMax, GetEventPowerT(EventType.MegaBasket))
            : 1f;

        public float CurrentFruitScaleMultiplier => ActiveEvent == EventType.MiniFruit
            ? Mathf.Lerp(miniScaleMinPower, miniScaleMaxPower, GetEventPowerT(EventType.MiniFruit))
            : 1f;

        public float CurrentMiniBurstChance => ActiveEvent == EventType.MiniFruit
            ? Mathf.Lerp(miniBurstChanceMin, miniBurstChanceMax, GetEventPowerT(EventType.MiniFruit))
            : 0f;

        public float CurrentMiniDoubleBurstChance => ActiveEvent == EventType.MiniFruit
            ? Mathf.Lerp(miniDoubleBurstChanceMin, miniDoubleBurstChanceMax, GetEventPowerT(EventType.MiniFruit))
            : 0f;

        public float CurrentMagnetRadius => Mathf.Lerp(magnetRadiusMin, magnetRadiusMax, GetEventPowerT(EventType.Magnet));
        public float CurrentMagnetSuctionSpeed => Mathf.Lerp(magnetSuctionSpeedMin, magnetSuctionSpeedMax, GetEventPowerT(EventType.Magnet));
        public float CurrentMagnetSteerAccel => Mathf.Lerp(magnetSteerAccelMin, magnetSteerAccelMax, GetEventPowerT(EventType.Magnet));
        public float CurrentMagnetSwirlStrength => Mathf.Lerp(magnetSwirlStrengthMin, magnetSwirlStrengthMax, GetEventPowerT(EventType.Magnet));

        public float CurrentGoldFruitMultiplier => Mathf.Lerp(goldValueMultMin, goldValueMultMax, GetEventPowerT(EventType.Gold));
        public int CurrentGoldBonusCoinsPerFruit => Mathf.RoundToInt(Mathf.Lerp(goldBonusCoinsPerFruitMin, goldBonusCoinsPerFruitMax, GetEventPowerT(EventType.Gold)));

        public float CurrentFeastStarfruitBonus => ActiveEvent == EventType.Feast
            ? Mathf.Lerp(feastStarfruitBonusMin, feastStarfruitBonusMax, GetEventPowerT(EventType.Feast))
            : 0f;

        public event Action<EventType> OnEventStarted;
        public event Action<EventType> OnEventEnded;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.CurrentState != GameState.Playing)
            {
                return;
            }

            float dt = Time.deltaTime;
            if (ActiveEvent != EventType.None)
            {
                ActiveEventTimeRemaining = Mathf.Max(0f, ActiveEventTimeRemaining - dt);
                if (ActiveEventTimeRemaining <= 0f)
                {
                    EndActiveEvent(animate: true);
                    _cooldownTimer = postEventCooldownSeconds;
                }
            }
            else if (_cooldownTimer > 0f)
            {
                _cooldownTimer = Mathf.Max(0f, _cooldownTimer - dt);
            }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            HandleDebugSkillHotkeys();
#endif
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private void HandleDebugSkillHotkeys()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame)
                TriggerDebugEvent(EventType.MiniFruit);
            else if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame)
                TriggerDebugEvent(EventType.MegaBasket);
            else if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame)
                TriggerDebugEvent(EventType.Magnet);
            else if (kb.digit4Key.wasPressedThisFrame || kb.numpad4Key.wasPressedThisFrame)
                TriggerDebugEvent(EventType.Gold);
            else if (kb.digit5Key.wasPressedThisFrame || kb.numpad5Key.wasPressedThisFrame)
                TriggerDebugEvent(EventType.Feast);
        }

        private void TriggerDebugEvent(EventType eventType)
        {
            Debug.Log($"[EventManager] Debug key triggered skill: {GetEventTitle(eventType)}");
            ForceActivateEvent(eventType);
        }
#endif

        private void FixedUpdate()
        {
            if (ActiveEvent != EventType.Magnet) return;

            var gm = GameManager.Instance;
            if (gm == null || gm.CurrentState != GameState.Playing) return;
            if (basketController == null) return;

            ApplyMagnetVortexPhysics(Time.fixedDeltaTime);
        }

        public float GetEventDurationForLevel(EventType eventType, int level)
        {
            float[] table = GetDurationTable(eventType);
            if (table == null || table.Length == 0) return 4.0f;

            int clampedLv = Mathf.Clamp(level, 1, table.Length);
            return table[clampedLv - 1];
        }

        public float GetCurrentEventDuration(EventType eventType)
        {
            int lv = EconomyManager.Instance != null ? EconomyManager.Instance.GetEventLevel(eventType) : 1;
            return GetEventDurationForLevel(eventType, Mathf.Max(1, lv));
        }

        private float[] GetDurationTable(EventType eventType)
        {
            switch (eventType)
            {
                case EventType.MiniFruit: return miniDurations;
                case EventType.MegaBasket: return megaDurations;
                case EventType.Magnet: return magnetDurations;
                case EventType.Gold: return goldDurations;
                case EventType.Feast: return feastDurations;
                default: return miniDurations;
            }
        }

        public float ComputeTriggerChance(int sellValue)
        {
            float upgradeBonus = EconomyManager.Instance != null ? EconomyManager.Instance.GetTotalEventLuckBonus() : 0f;
            float baseChanceCapped = Mathf.Clamp(baseChance + (sellValue * valueScaling) + upgradeBonus, 0f, maxTriggerChance);
            float rawWithPity = baseChanceCapped + _pityBonus;
            if (DifficultyDirector.Instance != null)
            {
                rawWithPity *= DifficultyDirector.Instance.EventLuckMultiplier;
            }
            return Mathf.Clamp(rawWithPity, 0f, maxTotalTriggerChance);
        }

        public bool HandleDoubleTapSellCompleted(int sellValue)
        {
            return HandleDoubleTapSellCompleted(sellValue, 1);
        }

        /// <summary>
        /// Timer-Based Fever:
        /// - Double-Tap Sell NEVER ends an active Event; players can sell repeatedly while timer runs.
        /// - Outside an Event and cooldown, rolls TriggerChance (with Hidden Pity + DDA luck).
        /// - On miss, accumulates Hidden Pity silently; on trigger, resets Pity to 0.
        /// </summary>
        public bool HandleDoubleTapSellCompleted(int sellValue, int countSold)
        {
            if (ActiveEvent != EventType.None)
            {
                // Keep the Event running until its timer reaches 0!
                return false;
            }

            if (sellValue <= 0 || _cooldownTimer > 0f)
            {
                return false;
            }

            EventType candidate = PickNextEventType();
            if (candidate == EventType.None)
            {
                return false;
            }

            float chance = ComputeTriggerChance(sellValue);
            float roll = UnityEngine.Random.value;
            if (roll <= chance)
            {
                ActivateEvent(candidate);
                return true;
            }

            // Hidden Pity Streak Ramp on miss
            int safeCount = Mathf.Max(1, countSold);
            float addPity = safeCount >= 2 ? pityMultiFruitFlatBonus : (pityBonusPerFruit * safeCount);
            _pityBonus = Mathf.Clamp(_pityBonus + addPity, 0f, maxPityBonus);
            return false;
        }

        public void ForceActivateEvent(EventType eventType)
        {
            if (eventType == EventType.None)
            {
                EndActiveEvent(animate: true);
                return;
            }
            if (ActiveEvent != EventType.None)
            {
                EventType previous = ActiveEvent;
                RestoreActiveFruitsToNormalPhysics();
                OnEventEnded?.Invoke(previous);
            }
            ActivateEvent(eventType);
        }

        public void ResetEventsImmediate()
        {
            EventType previous = ActiveEvent;
            ActiveEvent = EventType.None;
            ActiveEventTimeRemaining = 0f;
            ActiveEventTotalDuration = 0f;
            _cooldownTimer = 0f;
            _pityBonus = 0f;

            RestoreActiveFruitsToNormalPhysics();

            if (basketController != null)
            {
                basketController.SetWidthMultiplier(1f);
            }

            if (transitionController != null)
            {
                transitionController.ResetImmediateToNormal();
            }

            if (previous != EventType.None)
            {
                OnEventEnded?.Invoke(previous);
            }
        }

        public void EndActiveEvent(bool animate)
        {
            if (ActiveEvent == EventType.None) return;

            EventType ending = ActiveEvent;
            ActiveEvent = EventType.None;
            ActiveEventTimeRemaining = 0f;
            ActiveEventTotalDuration = 0f;

            RestoreActiveFruitsToNormalPhysics();

            if (transitionController != null)
            {
                if (animate)
                    transitionController.TransitionToNormal();
                else
                    transitionController.ResetImmediateToNormal();
            }
            else if (basketController != null)
            {
                basketController.SetWidthMultiplier(1f);
            }

            if (animate && AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayEventEnd();
            }

            OnEventEnded?.Invoke(ending);
        }

        private void ActivateEvent(EventType eventType)
        {
            ActiveEvent = eventType;
            _lastEventType = eventType;
            _pityBonus = 0f;

            float duration = Mathf.Max(0.5f, GetCurrentEventDuration(eventType));
            ActiveEventTotalDuration = duration;
            ActiveEventTimeRemaining = duration;

            ApplyActiveEventModifiersToFallingFruits(eventType);

            if (transitionController != null)
            {
                transitionController.TransitionToEvent(eventType, CurrentBasketWidthMultiplier);
            }
            else if (basketController != null)
            {
                basketController.SetWidthMultiplier(CurrentBasketWidthMultiplier);
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayEventStart();
            }

            OnEventStarted?.Invoke(eventType);
        }

        private float GetBaseSelectionWeight(EventType eventType)
        {
            return eventType == EventType.Feast ? Mathf.Max(0.01f, feastSelectionWeightMult) : Mathf.Max(0.01f, standardSelectionWeightMult);
        }

        private EventType PickNextEventType()
        {
            _eligiblePool.Clear();
            var eco = EconomyManager.Instance;

            for (int i = 0; i < AllEventTypes.Length; i++)
            {
                EventType candidate = AllEventTypes[i];
                bool unlocked = eco != null ? eco.IsEventUnlocked(candidate) : (candidate == EventType.MiniFruit);
                if (unlocked)
                {
                    _eligiblePool.Add(candidate);
                }
            }

            if (_eligiblePool.Count == 0) return EventType.None;
            if (_eligiblePool.Count == 1) return _eligiblePool[0];

            // Weighted random selection favoring higher-level events, with FEAST heavily down-weighted (0.35x)
            float totalWeight = 0f;
            for (int i = 0; i < _eligiblePool.Count; i++)
            {
                EventType e = _eligiblePool[i];
                if (e == _lastEventType) continue;
                float ecoW = eco != null ? eco.GetEventSelectionWeight(e) : 1f;
                float w = Mathf.Max(0.01f, ecoW * GetBaseSelectionWeight(e));
                totalWeight += w;
            }

            if (totalWeight <= 0f) return _eligiblePool[0];

            float roll = UnityEngine.Random.Range(0f, totalWeight);
            float accum = 0f;
            for (int i = 0; i < _eligiblePool.Count; i++)
            {
                EventType e = _eligiblePool[i];
                if (e == _lastEventType) continue;
                float ecoW = eco != null ? eco.GetEventSelectionWeight(e) : 1f;
                float w = Mathf.Max(0.01f, ecoW * GetBaseSelectionWeight(e));
                accum += w;
                if (roll <= accum) return e;
            }

            return _eligiblePool[0];
        }

        private void ApplyMagnetVortexPhysics(float dt)
        {
            Vector2 mouthPos = (Vector2)basketController.transform.position + basketMouthLocalOffset;
            float radius = CurrentMagnetRadius;
            float radiusSq = radius * radius;
            float maxSpeed = CurrentMagnetSuctionSpeed;
            float maxAccel = CurrentMagnetSteerAccel;
            float swirlStrength = CurrentMagnetSwirlStrength;

            bool isCravingMode = GameManager.Instance != null
                && GameManager.Instance.CurrentMode == GameMode.Craving
                && CravingModeController.Instance != null;

            List<FruitItem> activeFruits = FruitItem.ActiveFruits;
            for (int i = 0; i < activeFruits.Count; i++)
            {
                FruitItem fruit = activeFruits[i];
                if (fruit == null || fruit.HasBeenHandled || fruit.IsHazard || fruit.IsCounted || fruit.IsInBasketZone)
                    continue;

                // CRITICAL Craving rule: MAGNET ONLY pulls CurrentTargetFruit, Heart, and GoldenStarfruit!
                if (isCravingMode && !CravingModeController.Instance.IsSafeForMagnet(fruit))
                    continue;

                Rigidbody2D rb = fruit.Body;
                if (rb == null || !rb.simulated) continue;

                Vector2 pos = rb.position;
                if (pos.y < mouthPos.y - 0.85f) continue;

                Vector2 toMouth = mouthPos - pos;
                float distSq = toMouth.sqrMagnitude;
                if (distSq > radiusSq || distSq < 0.0001f) continue;

                float dist = Mathf.Sqrt(distSq);
                Vector2 inward = toMouth / dist;
                float prox = 1f - Mathf.Clamp01(dist / radius);

                float swirlSign = toMouth.x >= 0f ? 1f : -1f;
                Vector2 tangent = new Vector2(-inward.y, inward.x) * swirlSign;
                float swirlFade = Mathf.Clamp01((dist - 0.55f) / 1.45f);
                float swirlSpeed = swirlStrength * swirlFade * (0.45f + 0.55f * prox);

                float inwardSpeed = Mathf.Lerp(maxSpeed * 0.60f, maxSpeed * 1.35f, prox * prox);
                Vector2 desiredVelocity = inward * inwardSpeed + tangent * swirlSpeed;

                float accel = Mathf.Lerp(maxAccel * 0.72f, maxAccel * 1.45f, prox);
                rb.linearVelocity = Vector2.MoveTowards(rb.linearVelocity, desiredVelocity, accel * dt);

                rb.angularVelocity = Mathf.Lerp(rb.angularVelocity, swirlSign * 360f, dt * 4f);
                fruit.BoostSpeedTrail();
            }
        }

        private void ApplyActiveEventModifiersToFallingFruits(EventType eventType)
        {
            List<FruitItem> activeFruits = FruitItem.ActiveFruits;
            for (int i = 0; i < activeFruits.Count; i++)
            {
                FruitItem fruit = activeFruits[i];
                if (fruit == null || fruit.HasBeenHandled) continue;

                if (eventType == EventType.MegaBasket)
                {
                    fruit.ApplyEventModifiers(1f, CurrentFruitGravityMultiplier);
                }
                else if (eventType == EventType.MiniFruit && !fruit.IsHazard && !fruit.IsCounted)
                {
                    fruit.ApplyEventModifiers(CurrentFruitScaleMultiplier, 1f);
                }
                else if (eventType == EventType.Gold && fruit.IsInBasketZone && !fruit.IsHazard && !fruit.IsHeartPickup)
                {
                    fruit.ApplyGoldBuff(CurrentGoldFruitMultiplier, CurrentGoldBonusCoinsPerFruit);
                }
                else if (eventType == EventType.Feast)
                {
                    if (fruit.IsHazard)
                    {
                        // Clear existing bombs safely when FEAST jackpot begins!
                        if (JuiceVFXManager.Instance != null)
                        {
                            JuiceVFXManager.Instance.SpawnCoinSparkle(fruit.transform.position, 10);
                        }
                        fruit.RecycleSilent();
                    }
                    else
                    {
                        // Mark existing airborne fruits as FEAST-safe (essential in Craving mode so Jackpot rain never explodes!)
                        fruit.MarkAsFeastFruit();
                    }
                }
            }
        }

        private void RestoreActiveFruitsToNormalPhysics()
        {
            List<FruitItem> activeFruits = FruitItem.ActiveFruits;
            for (int i = 0; i < activeFruits.Count; i++)
            {
                FruitItem fruit = activeFruits[i];
                if (fruit == null || fruit.HasBeenHandled) continue;
                fruit.RestoreDefaultGravity();
            }
        }

        public static string GetEventTitle(EventType type)
        {
            switch (type)
            {
                case EventType.MiniFruit: return "MINI";
                case EventType.MegaBasket: return "MEGA";
                case EventType.Magnet: return "MAGNET";
                case EventType.Gold: return "GOLD";
                case EventType.Feast: return "FEAST";
                default: return string.Empty;
            }
        }

        public static string GetEventSubtitle(EventType type)
        {
            switch (type)
            {
                case EventType.MiniFruit: return "TINY FRUITS • MASSIVE STACKS!";
                case EventType.MegaBasket: return "GIANT WIDE BASKET • EASY CATCHES!";
                case EventType.Magnet: return "FRUITS WHIP INTO YOUR BASKET!";
                case EventType.Gold: return "GOLDEN FRUITS • BONUS COINS & SCORE!";
                case EventType.Feast: return "NO BOMBS • NO HP LOSS • RAIN!";
                default: return string.Empty;
            }
        }

        public static Color GetEventAccentColor(EventType type)
        {
            switch (type)
            {
                case EventType.MiniFruit: return new Color(0.32f, 0.94f, 0.42f, 1f);
                case EventType.MegaBasket: return new Color(1.00f, 0.48f, 0.10f, 1f);
                case EventType.Magnet: return new Color(0.14f, 0.92f, 1.00f, 1f);
                case EventType.Gold: return new Color(1.00f, 0.84f, 0.14f, 1f);
                case EventType.Feast: return new Color(1.00f, 0.32f, 0.48f, 1f);
                default: return Color.white;
            }
        }
    }
}
