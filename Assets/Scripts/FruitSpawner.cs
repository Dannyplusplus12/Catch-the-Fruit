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

        [SerializeField] private BasketController basketController;

        private float _spawnTimer;
        private float _lastSpawnX;

        public void ResetSpawner()
        {
            _spawnTimer = 0.4f;
            _lastSpawnX = 0f;
        }

        private void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.CurrentState != GameState.Playing) return;

            _spawnTimer -= Time.deltaTime;
            if (_spawnTimer <= 0f)
            {
                SpawnNextItem(gm.ElapsedPlayTime);

                // Mini Swarm burst: bonus simultaneous mini-fruits scaling with Mini Swarm level
                var em = EventManager.Instance;
                if (em != null && em.ActiveEvent == EventType.MiniFruit && UnityEngine.Random.value < em.CurrentMiniBurstChance)
                {
                    SpawnSpecificItem(PickWeightedRegularFruit(), horizontalOffset: UnityEngine.Random.Range(-0.85f, 0.85f));
                    if (UnityEngine.Random.value < em.CurrentMiniDoubleBurstChance)
                    {
                        SpawnSpecificItem(PickWeightedRegularFruit(), horizontalOffset: UnityEngine.Random.Range(-1.15f, 1.15f));
                    }
                }

                var dda = DifficultyDirector.Instance;
                float rampMult = dda != null ? dda.EffectiveRampRateMultiplier : 1f;
                float ddaSpawnRateMult = dda != null ? dda.SpawnRateMultiplier : 1f;

                float progress = Mathf.Clamp01((gm.ElapsedPlayTime * rampMult) / Mathf.Max(1f, rampDurationSeconds));
                // Smooth ease-out difficulty tightening from 1.4s down to 0.45s
                float curved = 1f - Mathf.Pow(1f - progress, 1.6f);
                float nextInterval = Mathf.Lerp(startSpawnInterval, minSpawnInterval, curved);

                // Subtle DDA spawn pacing adjustment (higher mult = slightly faster cadence)
                nextInterval /= Mathf.Max(0.5f, ddaSpawnRateMult);

                // Universal Event Rule: ALL events boost fruit spawn rate (FEAST is fastest downpour!)
                float eventRateMult = em != null ? Mathf.Max(1f, em.CurrentSpawnRateMultiplier) : 1f;
                nextInterval /= eventRateMult;

                float minFloor = (em != null && em.ActiveEvent == EventType.Feast) ? 0.09f : 0.14f;
                _spawnTimer = Mathf.Max(minFloor, nextInterval * UnityEngine.Random.Range(0.88f, 1.12f));
            }
        }

        private void SpawnNextItem(float elapsedTime)
        {
            string key = PickSpawnKey(elapsedTime);
            SpawnSpecificItem(key, 0f);
        }

        private void SpawnSpecificItem(string key, float horizontalOffset)
        {
            if (ObjectPooler.Instance == null || string.IsNullOrEmpty(key)) return;

            // Clamp spawn bounds inside responsive screen wall width so items never spawn outside narrow phones
            float effectiveMinX = minSpawnX;
            float effectiveMaxX = maxSpawnX;
            if (ScreenWallBounds.Instance != null)
            {
                float safeHalf = Mathf.Max(1.0f, ScreenWallBounds.Instance.VisibleHalfWidth - 0.35f);
                effectiveMinX = Mathf.Max(minSpawnX, -safeHalf);
                effectiveMaxX = Mathf.Min(maxSpawnX, safeHalf);
            }

            // Avoid spawning identically on top of the previous item
            float spawnX = Mathf.Approximately(horizontalOffset, 0f)
                ? UnityEngine.Random.Range(effectiveMinX, effectiveMaxX)
                : Mathf.Clamp(_lastSpawnX + horizontalOffset, effectiveMinX, effectiveMaxX);

            if (Mathf.Approximately(horizontalOffset, 0f) && Mathf.Abs(spawnX - _lastSpawnX) < 0.65f)
            {
                spawnX = Mathf.Clamp(spawnX + (spawnX > 0f ? -0.9f : 0.9f), effectiveMinX, effectiveMaxX);
            }
            _lastSpawnX = spawnX;

            Vector3 spawnPos = new Vector3(spawnX, spawnY, 0f);
            GameObject obj = ObjectPooler.Instance.Spawn(key, spawnPos, Quaternion.identity);
            if (obj == null) return;

            var fruit = obj.GetComponent<FruitItem>();
            if (fruit != null)
            {
                float spin = fruit.IsHeartPickup
                    ? UnityEngine.Random.Range(-22f, 22f)
                    : UnityEngine.Random.Range(-maxInitialSpin, maxInitialSpin);
                float drift = UnityEngine.Random.Range(-maxInitialHorizontalDrift, maxInitialHorizontalDrift);
                fruit.ResetForSpawn(spawnPos, spin, drift);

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
                }
            }
        }

        private string PickSpawnKey(float elapsedTime)
        {
            var dda = DifficultyDirector.Instance;
            float rampMult = dda != null ? dda.EffectiveRampRateMultiplier : 1f;
            float progress = Mathf.Clamp01((elapsedTime * rampMult) / Mathf.Max(1f, rampDurationSeconds));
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
                bombChance = elapsedTime < bombGracePeriod
                    ? 0f
                    : Mathf.Lerp(startBombChance, maxBombChance, progress);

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
            var gm = GameManager.Instance;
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
