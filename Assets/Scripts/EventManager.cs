using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatchTheFruit
{
    public enum EventType
    {
        None = 0,
        Magnet = 1,
        MegaBasket = 2,
        MiniFruit = 3
    }

    public class EventManager : MonoBehaviour
    {
        public static EventManager Instance { get; private set; }

        [Header("Trigger Formula: Clamp(Base + SellValue * ValueScaling + UpgradeBonus, 0, Max)")]
        [SerializeField] private float baseChance = 0.05f;
        [SerializeField] private float valueScaling = 0.002f;
        [SerializeField] private float maxTriggerChance = 0.85f;
        [SerializeField] private float postEventCooldownSeconds = 1.2f;

        [Header("Event Cash-Out Bonus")]
        [Tooltip("Score multiplier applied when selling a basket during an active Event.")]
        [SerializeField] private float activeEventSellBonusMultiplier = 1.25f;

        [Header("Per-Event Spawn Rate Boosts (Silent Scaling Lv1 -> Lv5)")]
        [SerializeField] private float magnetSpawnMultMin = 1.50f;
        [SerializeField] private float magnetSpawnMultMax = 2.25f;
        [SerializeField] private float megaSpawnMultMin = 1.90f;
        [SerializeField] private float megaSpawnMultMax = 2.75f;
        [SerializeField] private float miniSpawnMultMin = 1.65f;
        [SerializeField] private float miniSpawnMultMax = 2.45f;

        [Header("1. Magnet Vortex Settings (Silent Scaling Lv1 -> Lv5)")]
        [SerializeField] private float magnetRadiusMin = 3.25f;
        [SerializeField] private float magnetRadiusMax = 5.60f;
        [SerializeField] private float magnetSuctionSpeedMin = 11.5f;
        [SerializeField] private float magnetSuctionSpeedMax = 21.0f;
        [SerializeField] private float magnetSteerAccelMin = 32.0f;
        [SerializeField] private float magnetSteerAccelMax = 68.0f;
        [SerializeField] private float magnetSwirlStrengthMin = 5.4f;
        [SerializeField] private float magnetSwirlStrengthMax = 8.4f;
        [SerializeField] private Vector2 basketMouthLocalOffset = new Vector2(0f, 0.42f);

        [Header("2. Mega Frenzy Settings (Silent Scaling Lv1 -> Lv5)")]
        [SerializeField] private float megaWidthMin = 1.42f;
        [SerializeField] private float megaWidthMax = 1.85f;
        [SerializeField] private float megaGravityMultMin = 1.32f;
        [SerializeField] private float megaGravityMultMax = 1.68f;

        [Header("3. Mini Swarm Settings (Silent Scaling Lv1 -> Lv5)")]
        [SerializeField] private float miniScaleMinPower = 0.68f;
        [SerializeField] private float miniScaleMaxPower = 0.48f;
        [SerializeField] private float miniBurstChanceMin = 0.25f;
        [SerializeField] private float miniBurstChanceMax = 0.72f;
        [SerializeField] private float miniDoubleBurstChanceMin = 0.00f;
        [SerializeField] private float miniDoubleBurstChanceMax = 0.36f;

        [Header("Scene References")]
        [SerializeField] private BasketController basketController;
        [SerializeField] private EventTransitionController transitionController;

        private EventType _lastEventType = EventType.None;
        private float _cooldownTimer;
        private readonly List<EventType> _eligiblePool = new List<EventType>(3);

        public EventType ActiveEvent { get; private set; } = EventType.None;
        public bool IsEventActive => ActiveEvent != EventType.None;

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
                    case EventType.Magnet: return Mathf.Lerp(magnetSpawnMultMin, magnetSpawnMultMax, GetEventPowerT(EventType.Magnet));
                    case EventType.MegaBasket: return Mathf.Lerp(megaSpawnMultMin, megaSpawnMultMax, GetEventPowerT(EventType.MegaBasket));
                    case EventType.MiniFruit: return Mathf.Lerp(miniSpawnMultMin, miniSpawnMultMax, GetEventPowerT(EventType.MiniFruit));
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
            if (_cooldownTimer > 0f && GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Playing)
            {
                _cooldownTimer = Mathf.Max(0f, _cooldownTimer - Time.deltaTime);
            }
        }

        private void FixedUpdate()
        {
            if (ActiveEvent != EventType.Magnet) return;

            var gm = GameManager.Instance;
            if (gm == null || gm.CurrentState != GameState.Playing) return;
            if (basketController == null) return;

            ApplyMagnetVortexPhysics(Time.fixedDeltaTime);
        }

        public float ComputeTriggerChance(int sellValue)
        {
            float upgradeBonus = EconomyManager.Instance != null ? EconomyManager.Instance.GetTotalEventLuckBonus() : 0f;
            float rawChance = baseChance + (sellValue * valueScaling) + upgradeBonus;
            if (DifficultyDirector.Instance != null)
            {
                rawChance *= DifficultyDirector.Instance.EventLuckMultiplier;
            }
            return Mathf.Clamp(rawChance, 0f, maxTriggerChance);
        }

        /// <summary>
        /// Called by BasketSellController after a valid Double-Tap Sell completes.
        /// - If an event is currently active: ends the event smoothly and does NOT re-roll on the same sell.
        /// - If normal mode: rolls TriggerChance and activates one of the unlocked events (Level >= 1) on success.
        /// Returns true if a new event was triggered.
        /// </summary>
        public bool HandleDoubleTapSellCompleted(int sellValue)
        {
            if (ActiveEvent != EventType.None)
            {
                EndActiveEvent(animate: true);
                _cooldownTimer = postEventCooldownSeconds;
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

            return false;
        }

        public void ForceActivateEvent(EventType eventType)
        {
            if (eventType == EventType.None)
            {
                EndActiveEvent(animate: true);
                return;
            }
            ActivateEvent(eventType);
        }

        public void ResetEventsImmediate()
        {
            EventType previous = ActiveEvent;
            ActiveEvent = EventType.None;
            _cooldownTimer = 0f;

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

        private EventType PickNextEventType()
        {
            _eligiblePool.Clear();
            var eco = EconomyManager.Instance;

            EventType[] allEvents = { EventType.MiniFruit, EventType.MegaBasket, EventType.Magnet };
            for (int i = 0; i < allEvents.Length; i++)
            {
                EventType candidate = allEvents[i];
                bool unlocked = eco != null ? eco.IsEventUnlocked(candidate) : (candidate == EventType.MiniFruit);
                if (unlocked)
                {
                    _eligiblePool.Add(candidate);
                }
            }

            if (_eligiblePool.Count == 0) return EventType.None;
            if (_eligiblePool.Count == 1) return _eligiblePool[0];

            // Weighted random selection favoring higher-level events, while avoiding repeating the exact last event
            float totalWeight = 0f;
            for (int i = 0; i < _eligiblePool.Count; i++)
            {
                EventType e = _eligiblePool[i];
                if (e == _lastEventType) continue;
                float w = eco != null ? eco.GetEventSelectionWeight(e) : 1f;
                totalWeight += Mathf.Max(0.01f, w);
            }

            if (totalWeight <= 0f) return _eligiblePool[0];

            float roll = UnityEngine.Random.Range(0f, totalWeight);
            float accum = 0f;
            for (int i = 0; i < _eligiblePool.Count; i++)
            {
                EventType e = _eligiblePool[i];
                if (e == _lastEventType) continue;
                float w = eco != null ? eco.GetEventSelectionWeight(e) : 1f;
                accum += Mathf.Max(0.01f, w);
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

            List<FruitItem> activeFruits = FruitItem.ActiveFruits;
            for (int i = 0; i < activeFruits.Count; i++)
            {
                FruitItem fruit = activeFruits[i];
                if (fruit == null || fruit.HasBeenHandled || fruit.IsHazard || fruit.IsCounted || fruit.IsInBasketZone)
                    continue;

                Rigidbody2D rb = fruit.Body;
                if (rb == null || !rb.simulated) continue;

                Vector2 pos = rb.position;
                // Only pull fruits above or right beside the basket rim (not already fallen far beneath)
                if (pos.y < mouthPos.y - 0.85f) continue;

                Vector2 toMouth = mouthPos - pos;
                float distSq = toMouth.sqrMagnitude;
                if (distSq > radiusSq || distSq < 0.0001f) continue;

                float dist = Mathf.Sqrt(distSq);
                Vector2 inward = toMouth / dist;
                float prox = 1f - Mathf.Clamp01(dist / radius);

                // Snappy tangential swirl perpendicular to inward vector so fruits visibly whip & arc in!
                // Swirl fades down near the mouth so fruits funnel straight into the opening cleanly.
                float swirlSign = toMouth.x >= 0f ? 1f : -1f;
                Vector2 tangent = new Vector2(-inward.y, inward.x) * swirlSign;
                float swirlFade = Mathf.Clamp01((dist - 0.55f) / 1.45f);
                float swirlSpeed = swirlStrength * swirlFade * (0.45f + 0.55f * prox);

                float inwardSpeed = Mathf.Lerp(maxSpeed * 0.60f, maxSpeed * 1.35f, prox * prox);
                Vector2 desiredVelocity = inward * inwardSpeed + tangent * swirlSpeed;

                float accel = Mathf.Lerp(maxAccel * 0.72f, maxAccel * 1.45f, prox);
                rb.linearVelocity = Vector2.MoveTowards(rb.linearVelocity, desiredVelocity, accel * dt);

                // Spin slightly faster while whipping in & keep speed trail vibrant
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
                case EventType.Magnet: return "MAGNET VORTEX!";
                case EventType.MegaBasket: return "MEGA FRENZY!";
                case EventType.MiniFruit: return "MINI SWARM!";
                default: return string.Empty;
            }
        }

        public static string GetEventSubtitle(EventType type)
        {
            switch (type)
            {
                case EventType.Magnet: return "FRUITS WHIP INTO YOUR BASKET!";
                case EventType.MegaBasket: return "WIDE BASKET + TURBO FRUIT RAIN!";
                case EventType.MiniFruit: return "TINY FRUITS • MASSIVE STACKS!";
                default: return string.Empty;
            }
        }

        public static Color GetEventAccentColor(EventType type)
        {
            switch (type)
            {
                case EventType.Magnet: return new Color(0.14f, 0.92f, 1.00f, 1f);
                case EventType.MegaBasket: return new Color(1.00f, 0.48f, 0.10f, 1f);
                case EventType.MiniFruit: return new Color(0.32f, 0.94f, 0.42f, 1f);
                default: return Color.white;
            }
        }
    }
}
