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
        [SerializeField] private string bombPoolKey = "Bomb";
        [SerializeField] private string starfruitPoolKey = "GoldenStarfruit";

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

                float progress = Mathf.Clamp01(gm.ElapsedPlayTime / Mathf.Max(1f, rampDurationSeconds));
                // Smooth ease-out difficulty tightening from 1.4s down to 0.45s
                float curved = 1f - Mathf.Pow(1f - progress, 1.6f);
                float nextInterval = Mathf.Lerp(startSpawnInterval, minSpawnInterval, curved);
                _spawnTimer = nextInterval * UnityEngine.Random.Range(0.88f, 1.12f);
            }
        }

        private void SpawnNextItem(float elapsedTime)
        {
            if (ObjectPooler.Instance == null) return;

            string key = PickSpawnKey(elapsedTime);
            if (string.IsNullOrEmpty(key)) return;

            // Avoid spawning identically on top of the previous item
            float spawnX = UnityEngine.Random.Range(minSpawnX, maxSpawnX);
            if (Mathf.Abs(spawnX - _lastSpawnX) < 0.65f)
            {
                spawnX = Mathf.Clamp(spawnX + (spawnX > 0f ? -0.9f : 0.9f), minSpawnX, maxSpawnX);
            }
            _lastSpawnX = spawnX;

            Vector3 spawnPos = new Vector3(spawnX, spawnY, 0f);
            GameObject obj = ObjectPooler.Instance.Spawn(key, spawnPos, Quaternion.identity);
            if (obj == null) return;

            var fruit = obj.GetComponent<FruitItem>();
            if (fruit != null)
            {
                float spin = UnityEngine.Random.Range(-maxInitialSpin, maxInitialSpin);
                float drift = UnityEngine.Random.Range(-maxInitialHorizontalDrift, maxInitialHorizontalDrift);
                fruit.ResetForSpawn(spawnPos, spin, drift);
            }
        }

        private string PickSpawnKey(float elapsedTime)
        {
            float progress = Mathf.Clamp01(elapsedTime / Mathf.Max(1f, rampDurationSeconds));
            float roll = UnityEngine.Random.value;

            float bombChance = elapsedTime < bombGracePeriod
                ? 0f
                : Mathf.Lerp(startBombChance, maxBombChance, progress);

            float starChance = Mathf.Lerp(startStarfruitChance, maxStarfruitChance, progress);
            // Slight helpful boost to Golden Starfruit when basket is piling high!
            if (basketController != null && basketController.ScoringZone != null && basketController.ScoringZone.CountInside >= 4)
            {
                starChance += 0.04f;
            }

            if (roll < bombChance) return bombPoolKey;
            if (roll < bombChance + starChance) return starfruitPoolKey;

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
