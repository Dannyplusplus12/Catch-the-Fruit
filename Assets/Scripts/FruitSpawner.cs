using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatchTheFruit
{
    public class FruitSpawner : MonoBehaviour
    {
        [Serializable]
        public class SpawnEntry
        {
            public string poolKey;
            public float weight = 1f;
        }

        [Header("Spawn Bounds")]
        [SerializeField] private float minSpawnX = -2.2f;
        [SerializeField] private float maxSpawnX = 2.2f;
        [SerializeField] private float spawnY = 5.8f;

        [Header("Progressive Difficulty")]
        [SerializeField] private float startSpawnInterval = 1.4f;
        [SerializeField] private float minSpawnInterval = 0.45f;
        [SerializeField] private float rampDurationSeconds = 120f;
        [SerializeField] private float startFallSpeedMultiplier = 0.90f;
        [SerializeField] private float maxFallSpeedMultiplier = 1.0f;

        [Header("Special Item Chances")]
        [SerializeField] private float bombGracePeriod = 4.5f;
        [SerializeField] private float startBombChance = 0.06f;
        [SerializeField] private float maxBombChance = 0.19f;
        [SerializeField] private float startStarfruitChance = 0.035f;
        [SerializeField] private float maxStarfruitChance = 0.085f;
        [SerializeField] private float baseHeartChance = 0.065f;
        [SerializeField] private float lowLivesHeartBonusPerMissing = 0.03f;
        [SerializeField] private string bombPoolKey = "Bomb";
        [SerializeField] private string starfruitPoolKey = "GoldenStarfruit";
        [SerializeField] private string heartPoolKey = "Heart";

        [Header("Regular Fruit Pool Weights")]
        [SerializeField] private List<SpawnEntry> regularFruits = new List<SpawnEntry>();

        [Header("Drop Variance")]
        [SerializeField] private float maxInitialHorizontalDrift = 0.45f;
        [SerializeField] private float maxInitialSpin = 140f;

        [Header("Mini Swarm Cluster Burst")]
        [SerializeField] private float miniBurstHorizontalSpreadMin = 0.22f;
        [SerializeField] private float miniBurstHorizontalSpreadMax = 0.38f;
        [SerializeField] private float miniBurstVerticalStepMin = 0.28f;
        [SerializeField] private float miniBurstVerticalStepMax = 0.42f;
        [SerializeField] private float miniBurstMaxDrift = 0.18f;
        [SerializeField] private float miniBurstDriftJitter = 0.06f;

        [Header("Event Pacing")]
        [SerializeField] private float postFeastSpawnPauseSeconds = 0.6f;

        [Header("Hardcore Mode Pacing")]
        [SerializeField] private float hardcoreStartSpawnMult = 1.25f;
        [SerializeField] private float hardcoreStartGravityMult = 1.08f;
        [SerializeField] private float hardcoreRampOffsetSeconds = 16f;

        [Header("Craving Mode Pacing")]
        [Tooltip("Scales actual Bomb spawn chance in Craving mode since wrong fruits also act as bombs.")]
        [SerializeField, Range(0f, 1.5f)] private float cravingBombChanceMultiplier = 0.55f;

        [Header("Mobile Landscape Balance")]
        [Tooltip("Caps the horizontal spawn corridor in landscape so ultra-wide phones stay fair and engaging.")]
        [SerializeField] private float landscapeMaxSpawnHalfWidth = 5.6f;
        [Tooltip("Slightly faster spawn cadence in landscape (< 1 = shorter intervals) to fill the wider corridor.")]
        [SerializeField, Range(0.6f, 1.2f)] private float landscapeSpawnIntervalMultiplier = 0.88f;
        [Tooltip("Slightly gentler fall speed in landscape (< 1 = more travel time across wider lanes).")]
        [SerializeField, Range(0.7f, 1.2f)] private float landscapeFallSpeedMultiplier = 0.90f;
        [Tooltip("Prevents unfair back-to-back spawns at opposite far edges in landscape.")]
        [SerializeField] private float landscapeMaxConsecutiveJumpX = 5.4f;

        [SerializeField] private BasketController basketController;

        private float _spawnTimer;
        private float _lastSpawnX;
        private bool _subscribedEvents;

        private void OnEnable()
        {
            TrySubscribeEvents();
        }

        private void Start()
        {
            TrySubscribeEvents();
        }

        private void OnDisable()
        {
            UnsubscribeEvents();
        }

        private void OnDestroy()
        {
            UnsubscribeEvents();
        }

        private void TrySubscribeEvents()
        {
            if (_subscribedEvents || EventManager.Instance == null) return;
            EventManager.Instance.OnEventEnded += HandleEventEnded;
            _subscribedEvents = true;
        }

        private void UnsubscribeEvents()
        {
            if (!_subscribedEvents) return;
            if (EventManager.Instance != null)
            {
                EventManager.Instance.OnEventEnded -= HandleEventEnded;
            }
            _subscribedEvents = false;
        }

        private void HandleEventEnded(EventType endedEvent)
        {
            if (endedEvent != EventType.Feast) return;
            var gm = GameManager.Instance;
            if (gm == null || gm.CurrentState != GameState.Playing) return;

            _spawnTimer = Mathf.Max(_spawnTimer, postFeastSpawnPauseSeconds);
        }

        public void ResetSpawner()
        {
            _spawnTimer = 0.4f;
            _lastSpawnX = 0f;
        }

        private void Update()
        {
            if (!_subscribedEvents) TrySubscribeEvents();

            var gm = GameManager.Instance;
            if (gm == null || gm.CurrentState != GameState.Playing) return;

            _spawnTimer -= Time.deltaTime;
            if (_spawnTimer <= 0f)
            {
                SpawnNextItem(gm.ElapsedPlayTime);

                var em = EventManager.Instance;
                var dda = DifficultyDirector.Instance;
                float ddaSpawnRateMult = dda != null ? dda.SpawnRateMultiplier : 1f;

                // Smooth ease-out difficulty tightening from 1.4s down to 0.45s
                bool isHardcore = gm.CurrentMode == GameMode.Hardcore;
                float effectiveElapsed = isHardcore ? (gm.ElapsedPlayTime + Mathf.Max(0f, hardcoreRampOffsetSeconds)) : gm.ElapsedPlayTime;
                float curved = EvaluateDifficultyCurve(effectiveElapsed);
                float nextInterval = Mathf.Lerp(startSpawnInterval, minSpawnInterval, curved);
                if (isHardcore)
                {
                    nextInterval /= Mathf.Max(1f, hardcoreStartSpawnMult);
                }

                // Subtle DDA spawn pacing adjustment (higher mult = slightly faster cadence)
                nextInterval /= Mathf.Max(0.5f, ddaSpawnRateMult);

                // Event spawn rate rule: MEGA/MAGNET/GOLD stay at 1.0x, MINI uses a mild boost (1.0x–1.25x), and only FEAST triggers rapid fruit rain.
                float eventRateMult = em != null ? Mathf.Max(1f, em.CurrentSpawnRateMultiplier) : 1f;
                nextInterval /= eventRateMult;

                if (IsLandscapeViewport())
                {
                    nextInterval *= landscapeSpawnIntervalMultiplier;
                }

                float minFloor = (em != null && em.ActiveEvent == EventType.Feast) ? 0.09f : 0.14f;
                _spawnTimer = Mathf.Max(minFloor, nextInterval * UnityEngine.Random.Range(0.88f, 1.12f));
            }
        }

        private static bool IsLandscapeViewport()
        {
            Camera cam = Camera.main;
            return cam != null ? cam.aspect >= 1.0f : Screen.width >= Screen.height;
        }

        private void GetEffectiveSpawnBounds(out float effectiveMinX, out float effectiveMaxX)
        {
            // Clamp spawn bounds inside responsive screen wall width so items never spawn outside narrow phones
            effectiveMinX = minSpawnX;
            effectiveMaxX = maxSpawnX;
            if (ScreenWallBounds.Instance != null)
            {
                float safeHalf = Mathf.Max(1.0f, ScreenWallBounds.Instance.VisibleHalfWidth - 0.35f);
                if (IsLandscapeViewport())
                {
                    float baseHalf = Mathf.Max(Mathf.Abs(minSpawnX), Mathf.Abs(maxSpawnX));
                    float landscapeHalf = Mathf.Clamp(safeHalf - 0.35f, baseHalf, landscapeMaxSpawnHalfWidth);
                    effectiveMinX = -landscapeHalf;
                    effectiveMaxX = landscapeHalf;
                }
                else
                {
                    effectiveMinX = Mathf.Max(minSpawnX, -safeHalf);
                    effectiveMaxX = Mathf.Min(maxSpawnX, safeHalf);
                }
            }
        }

        private float EvaluateDifficultyCurve(float elapsedTime)
        {
            var dda = DifficultyDirector.Instance;
            float rampMult = dda != null ? dda.EffectiveRampRateMultiplier : 1f;
            float progress = Mathf.Clamp01((elapsedTime * rampMult) / Mathf.Max(1f, rampDurationSeconds));
            return 1f - Mathf.Pow(1f - progress, 1.6f);
        }

        private void SpawnNextItem(float elapsedTime)
        {
            var gm = GameManager.Instance;
            bool isHardcore = gm != null && gm.CurrentMode == GameMode.Hardcore;
            bool isCraving = gm != null && gm.CurrentMode == GameMode.Craving;
            float effectiveElapsed = isHardcore ? (elapsedTime + Mathf.Max(0f, hardcoreRampOffsetSeconds)) : elapsedTime;

            string primaryKey = PickSpawnKey(elapsedTime, effectiveElapsed);
            float fallSpeedMult = Mathf.Lerp(startFallSpeedMultiplier, maxFallSpeedMultiplier, EvaluateDifficultyCurve(effectiveElapsed));
            if (isHardcore)
            {
                fallSpeedMult *= Mathf.Max(1f, hardcoreStartGravityMult);
            }
            if (IsLandscapeViewport())
            {
                fallSpeedMult *= landscapeFallSpeedMultiplier;
            }
            var em = EventManager.Instance;
            bool spawnMiniBurst = em != null
                && em.ActiveEvent == EventType.MiniFruit
                && primaryKey != bombPoolKey
                && UnityEngine.Random.value < em.CurrentMiniBurstChance;

            GetEffectiveSpawnBounds(out float effectiveMinX, out float effectiveMaxX);

            float rangeMinX = effectiveMinX;
            float rangeMaxX = effectiveMaxX;
            if (spawnMiniBurst)
            {
                float clusterMinX = effectiveMinX + miniBurstHorizontalSpreadMax;
                float clusterMaxX = effectiveMaxX - miniBurstHorizontalSpreadMax;
                if (clusterMinX < clusterMaxX)
                {
                    rangeMinX = clusterMinX;
                    rangeMaxX = clusterMaxX;
                }
            }

            // Avoid spawning identically on top of the previous item, and limit unfair opposite-edge jumps in landscape
            float anchorX = UnityEngine.Random.Range(rangeMinX, rangeMaxX);
            if (IsLandscapeViewport() && landscapeMaxConsecutiveJumpX > 0.5f)
            {
                float minJump = Mathf.Max(rangeMinX, _lastSpawnX - landscapeMaxConsecutiveJumpX);
                float maxJump = Mathf.Min(rangeMaxX, _lastSpawnX + landscapeMaxConsecutiveJumpX);
                anchorX = Mathf.Clamp(anchorX, minJump, maxJump);
            }
            if (Mathf.Abs(anchorX - _lastSpawnX) < 0.65f)
            {
                anchorX = Mathf.Clamp(anchorX + (anchorX > 0f ? -0.9f : 0.9f), rangeMinX, rangeMaxX);
            }
            _lastSpawnX = anchorX;

            if (spawnMiniBurst)
            {
                float clusterDrift = UnityEngine.Random.Range(-miniBurstMaxDrift, miniBurstMaxDrift);
                SpawnItemAt(primaryKey, anchorX, spawnY, clusterDrift, fallSpeedMult);

                float sideSign = UnityEngine.Random.value < 0.5f ? -1f : 1f;
                float x1 = Mathf.Clamp(
                    anchorX + sideSign * UnityEngine.Random.Range(miniBurstHorizontalSpreadMin, miniBurstHorizontalSpreadMax),
                    effectiveMinX,
                    effectiveMaxX);
                float y1 = spawnY + UnityEngine.Random.Range(miniBurstVerticalStepMin, miniBurstVerticalStepMax);
                float drift1 = clusterDrift + UnityEngine.Random.Range(-miniBurstDriftJitter, miniBurstDriftJitter);
                bool lockClusterToPrimary = isCraving
                    && primaryKey != bombPoolKey
                    && primaryKey != heartPoolKey
                    && primaryKey != starfruitPoolKey;
                string mateKey1 = lockClusterToPrimary ? primaryKey : PickWeightedRegularFruit();
                SpawnItemAt(mateKey1, x1, y1, drift1, fallSpeedMult);

                if (UnityEngine.Random.value < em.CurrentMiniDoubleBurstChance)
                {
                    float x2 = Mathf.Clamp(
                        anchorX - sideSign * UnityEngine.Random.Range(miniBurstHorizontalSpreadMin, miniBurstHorizontalSpreadMax),
                        effectiveMinX,
                        effectiveMaxX);
                    float y2 = spawnY + UnityEngine.Random.Range(miniBurstVerticalStepMin * 1.9f, miniBurstVerticalStepMax * 1.9f);
                    float drift2 = clusterDrift + UnityEngine.Random.Range(-miniBurstDriftJitter, miniBurstDriftJitter);
                    string mateKey2 = lockClusterToPrimary ? primaryKey : PickWeightedRegularFruit();
                    SpawnItemAt(mateKey2, x2, y2, drift2, fallSpeedMult);
                }
            }
            else
            {
                float drift = UnityEngine.Random.Range(-maxInitialHorizontalDrift, maxInitialHorizontalDrift);
                SpawnItemAt(primaryKey, anchorX, spawnY, drift, fallSpeedMult);
            }
        }

        private void SpawnItemAt(string key, float spawnX, float yPos, float horizontalDrift, float fallSpeedMult)
        {
            if (ObjectPooler.Instance == null || string.IsNullOrEmpty(key)) return;

            Vector3 spawnPos = new Vector3(spawnX, yPos, 0f);
            GameObject obj = ObjectPooler.Instance.Spawn(key, spawnPos, Quaternion.identity);
            if (obj == null) return;

            var fruit = obj.GetComponent<FruitItem>();
            if (fruit != null)
            {
                float spin = fruit.IsHeartPickup
                    ? UnityEngine.Random.Range(-22f, 22f)
                    : UnityEngine.Random.Range(-maxInitialSpin, maxInitialSpin);
                fruit.ResetForSpawn(spawnPos, spin, horizontalDrift);
                fruit.ApplyProgressionGravityMultiplier(fallSpeedMult);

                var gm = GameManager.Instance;
                if (gm != null && gm.CurrentMode == GameMode.Craving && CravingModeController.Instance != null)
                {
                    fruit.StampCravingSpawnTarget(CravingModeController.Instance.CurrentTargetFruit);
                }

                if (fruit.IsHazard)
                {
                    AudioManager.Instance?.PlayBombWarning();
                }

                var dda = DifficultyDirector.Instance;
                if (dda != null)
                {
                    fruit.ApplyDDAGravityMultiplier(dda.GravityMultiplier);
                }

                var em = EventManager.Instance;
                if (em != null && em.IsEventActive)
                {
                    fruit.ApplyEventModifiers(em.CurrentFruitScaleMultiplier, em.CurrentFruitGravityMultiplier);
                    if (em.ActiveEvent == EventType.Feast && !fruit.IsHazard)
                    {
                        fruit.MarkAsFeastFruit();
                    }
                }
            }
        }

        private string PickSpawnKey(float rawElapsedTime, float effectiveElapsedTime)
        {
            var dda = DifficultyDirector.Instance;
            var gm = GameManager.Instance;
            float rampMult = dda != null ? dda.EffectiveRampRateMultiplier : 1f;
            float progress = Mathf.Clamp01((effectiveElapsedTime * rampMult) / Mathf.Max(1f, rampDurationSeconds));
            float roll = UnityEngine.Random.value;

            var em = EventManager.Instance;
            float bombChance;
            if (em != null && em.SuppressBombsActive)
            {
                // FEAST guarantees 0% bomb spawn!
                bombChance = 0f;
            }
            else
            {
                float effectiveGrace = (gm != null && gm.CurrentMode == GameMode.Hardcore)
                    ? bombGracePeriod / Mathf.Max(1f, hardcoreStartSpawnMult)
                    : bombGracePeriod;

                bombChance = rawElapsedTime < effectiveGrace
                    ? 0f
                    : Mathf.Lerp(startBombChance, maxBombChance, progress);

                if (gm != null && gm.CurrentMode == GameMode.Craving)
                {
                    bombChance *= Mathf.Clamp(cravingBombChanceMultiplier, 0f, 1.5f);
                }

                // Slightly reduce bomb density during active fever events so events feel super rewarding
                if (em != null && em.IsEventActive)
                {
                    bombChance *= 0.62f;
                }

                if (dda != null)
                {
                    bombChance = Mathf.Clamp(bombChance * dda.BombChanceMultiplier, 0f, dda.Config.absoluteMaxBombChance);
                }
            }

            float heartChance = baseHeartChance;
            if (gm != null && GameModeInfo.UsesLives(gm.CurrentMode) && gm.Lives < gm.MaxLives)
            {
                int missingLives = Mathf.Max(0, gm.MaxLives - gm.Lives);
                heartChance += missingLives * lowLivesHeartBonusPerMissing;
            }

            if (dda != null)
            {
                heartChance = Mathf.Clamp(heartChance * dda.HeartChanceMultiplier, 0f, dda.Config.absoluteMaxHeartChance);
            }

            float starChance = Mathf.Lerp(startStarfruitChance, maxStarfruitChance, progress);
            // Slight helpful boost to Golden Starfruit when basket is piling high!
            if (basketController != null && basketController.ScoringZone != null && basketController.ScoringZone.CountInside >= 4)
            {
                starChance += 0.04f;
            }

            if (em != null && em.ActiveEvent == EventType.Feast)
            {
                starChance += em.CurrentFeastStarfruitBonus;
            }

            if (dda != null)
            {
                float starCap = (em != null && em.ActiveEvent == EventType.Feast) ? 0.28f : 0.18f;
                starChance = Mathf.Clamp(starChance * dda.StarfruitChanceMultiplier, 0f, starCap);
            }

            if (roll < bombChance) return bombPoolKey;
            if (roll < bombChance + heartChance) return heartPoolKey;
            if (roll < bombChance + heartChance + starChance) return starfruitPoolKey;

            return PickWeightedRegularFruit();
        }

        private string PickWeightedRegularFruit()
        {
            if (regularFruits == null || regularFruits.Count == 0) return "Apple";

            var gm = GameManager.Instance;
            if (gm != null && gm.CurrentMode == GameMode.Craving && CravingModeController.Instance != null)
            {
                string targetKey = CravingModeController.GetPoolKeyForFruit(CravingModeController.Instance.CurrentTargetFruit);
                bool hasTargetInPool = false;
                float nonTargetWeight = 0f;
                for (int i = 0; i < regularFruits.Count; i++)
                {
                    if (string.Equals(regularFruits[i].poolKey, targetKey, StringComparison.OrdinalIgnoreCase))
                    {
                        hasTargetInPool = true;
                        targetKey = regularFruits[i].poolKey;
                    }
                    else
                    {
                        nonTargetWeight += Mathf.Max(0f, regularFruits[i].weight);
                    }
                }

                if (hasTargetInPool)
                {
                    // During FEAST in Craving mode, spawn ONLY target regular fruits so Jackpot rain never explodes!
                    if (EventManager.Instance != null && EventManager.Instance.ActiveEvent == EventType.Feast)
                    {
                        return targetKey;
                    }

                    if (nonTargetWeight <= 0f || UnityEngine.Random.value < CravingModeController.Instance.TargetFruitSpawnChance)
                    {
                        return targetKey;
                    }

                    float rNon = UnityEngine.Random.Range(0f, nonTargetWeight);
                    float accNon = 0f;
                    for (int i = 0; i < regularFruits.Count; i++)
                    {
                        if (string.Equals(regularFruits[i].poolKey, targetKey, StringComparison.OrdinalIgnoreCase)) continue;
                        accNon += Mathf.Max(0f, regularFruits[i].weight);
                        if (rNon <= accNon) return regularFruits[i].poolKey;
                    }
                }
            }

            float totalWeight = 0f;
            for (int i = 0; i < regularFruits.Count; i++)
            {
                totalWeight += Mathf.Max(0f, regularFruits[i].weight);
            }

            float r = UnityEngine.Random.Range(0f, totalWeight);
            float accum = 0f;
            for (int i = 0; i < regularFruits.Count; i++)
            {
                accum += Mathf.Max(0f, regularFruits[i].weight);
                if (r <= accum) return regularFruits[i].poolKey;
            }

            return regularFruits[0].poolKey;
        }
    }
}
