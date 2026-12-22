using System.Collections.Generic;
using UnityEngine;

namespace CatchTheFruit
{
    [RequireComponent(typeof(BoxCollider2D))]
    public class BasketScoringZone : MonoBehaviour
    {
        [Header("Scoring & Physics Rules")]
        [SerializeField] private float settleDuration = 0.25f;
        [SerializeField] private float explosionRadius = 3.25f;
        [SerializeField] private float explosionMinBurstSpeed = 11.5f;
        [SerializeField] private float explosionMaxBurstSpeed = 16.5f;
        [SerializeField] private float explosionMaxScatterAngleDeg = 58f;

        [Header("References")]
        [SerializeField] private BasketJuice basketJuice;

        private readonly HashSet<FruitItem> _fruitsInside = new HashSet<FruitItem>();
        private readonly List<FruitItem> _iterationBuffer = new List<FruitItem>(16);
        private int _lastReportedCount = -1;

        public int CountInside
        {
            get
            {
                int count = 0;
                foreach (var f in _fruitsInside)
                {
                    if (f != null && f.gameObject.activeInHierarchy && !f.HasBeenHandled && !f.IsHazard)
                        count++;
                }
                return count;
            }
        }

        private void Awake()
        {
            var box = GetComponent<BoxCollider2D>();
            box.isTrigger = true;
            if (basketJuice == null) basketJuice = GetComponentInParent<BasketJuice>();
        }

        public void ClearTrackedFruits()
        {
            _fruitsInside.Clear();
            NotifyBasketCount();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            var fruit = other.GetComponent<FruitItem>();
            if (fruit == null || fruit.HasBeenHandled) return;

            var gm = GameManager.Instance;
            if (gm == null || gm.CurrentState != GameState.Playing) return;

            if (fruit.IsHazard)
            {
                HandleBombHit(fruit);
                return;
            }

            fruit.IsInBasketZone = true;
            _fruitsInside.Add(fruit);

            var em = EventManager.Instance;
            if (em != null && !fruit.IsHeartPickup)
            {
                // GOLD: stamp isGoldBuffed directly onto this fruit upon entering the basket during GOLD
                if (em.ActiveEvent == EventType.Gold && !fruit.IsGoldBuffed)
                {
                    fruit.ApplyGoldBuff(em.CurrentGoldFruitMultiplier, em.CurrentGoldBonusCoinsPerFruit);
                }

                // CLONE: spawn 1 pooled clone on first entry (strictly guarded by IsCloned & HasTriggeredClone)
                if (em.ActiveEvent == EventType.Clone && !fruit.IsCloned && !fruit.HasTriggeredClone)
                {
                    fruit.HasTriggeredClone = true;
                    if (Random.value <= em.CurrentCloneChance)
                    {
                        SpawnFruitClone(fruit, em);
                    }
                }
            }

            NotifyBasketCount();
        }

        private void SpawnFruitClone(FruitItem source, EventManager em)
        {
            if (source == null || ObjectPooler.Instance == null || string.IsNullOrEmpty(source.PoolKey))
                return;

            float sideSign = Random.value < 0.5f ? -1f : 1f;
            Vector3 spawnPos = source.transform.position + new Vector3(sideSign * 0.16f, 0.24f, 0f);
            GameObject cloneObj = ObjectPooler.Instance.Spawn(source.PoolKey, spawnPos, Quaternion.identity);
            if (cloneObj == null) return;

            var clone = cloneObj.GetComponent<FruitItem>();
            if (clone == null) return;

            float sideVel = sideSign * em.CloneHopSideSpeed * Random.Range(0.7f, 1.2f);
            float hopVel = em.CloneHopUpSpeed * Random.Range(0.88f, 1.15f);
            clone.ResetForSpawn(spawnPos, Random.Range(-240f, 240f), sideVel);
            clone.ConfigureAsClone(
                source.CurrentSprite,
                source.BasePoints,
                source.JuiceColor,
                source.IsGoldBuffed,
                source.GoldBuffMultiplier,
                source.GoldBonusCoins
            );

            if (clone.Body != null)
            {
                clone.Body.linearVelocity = new Vector2(sideVel, hopVel);
            }

            if (DifficultyDirector.Instance != null)
            {
                clone.ApplyDDAGravityMultiplier(DifficultyDirector.Instance.GravityMultiplier);
            }

            if (JuiceVFXManager.Instance != null)
            {
                JuiceVFXManager.Instance.SpawnJuiceSplash(spawnPos, EventManager.GetEventAccentColor(EventType.Clone), 8);
                JuiceVFXManager.Instance.SpawnCoinSparkle(spawnPos, 6);
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            var fruit = other.GetComponent<FruitItem>();
            if (fruit == null) return;

            fruit.IsInBasketZone = false;
            if (_fruitsInside.Remove(fruit))
            {
                NotifyBasketCount();
            }
        }

        private void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.CurrentState != GameState.Playing) return;

            _iterationBuffer.Clear();
            foreach (var f in _fruitsInside)
            {
                _iterationBuffer.Add(f);
            }

            bool removedAny = false;
            float dt = Time.deltaTime;
            for (int i = 0; i < _iterationBuffer.Count; i++)
            {
                FruitItem fruit = _iterationBuffer[i];
                if (fruit == null || !fruit.gameObject.activeInHierarchy || fruit.HasBeenHandled)
                {
                    _fruitsInside.Remove(fruit);
                    removedAny = true;
                    continue;
                }

                if (fruit.IsCounted) continue;

                fruit.SettleTimer += dt;
                if (fruit.SettleTimer >= settleDuration)
                {
                    HandleFruitSettled(fruit);
                }
            }

            if (removedAny) NotifyBasketCount();
        }

        private void HandleFruitSettled(FruitItem fruit)
        {
            fruit.IsCounted = true;
            fruit.WasScatteredByBomb = false;
            fruit.ApplyCompactScale();

            if (basketJuice != null)
            {
                basketJuice.TriggerCatchImpulse(fruit.Mass);
            }

            if (AudioManager.Instance != null)
            {
                int stack = Mathf.Max(1, CountInside);
                float pitch = Mathf.Clamp(Mathf.Pow(2f, Mathf.Min(stack - 1, 12) / 14f), 1.0f, 1.82f);
                AudioManager.Instance.PlayCatchPop(pitch);
            }

            var vfx = JuiceVFXManager.Instance;
            if (vfx != null)
            {
                if (fruit.IsHeartPickup)
                {
                    vfx.SpawnHealBurst(fruit.transform.position, 12);
                }
                else
                {
                    vfx.SpawnJuiceSplash(fruit.transform.position, fruit.JuiceColor, 10);
                    if (fruit.IsGoldenStarfruit)
                    {
                        vfx.SpawnCoinSparkle(fruit.transform.position, 10);
                    }
                }
            }

            if (CameraShake.Instance != null)
            {
                CameraShake.Instance.Shake(0.042f, 0.08f);
            }

            NotifyBasketCount();
        }

        public void HandleExternalBombTouch(FruitItem bomb)
        {
            if (bomb == null || bomb.HasBeenHandled || !bomb.IsHazard) return;
            var gm = GameManager.Instance;
            if (gm == null || gm.CurrentState != GameState.Playing) return;
            HandleBombHit(bomb);
        }

        private void HandleBombHit(FruitItem bomb)
        {
            if (bomb == null || bomb.HasBeenHandled) return;
            Vector3 bombPos = bomb.transform.position;

            // Safe shield pop during post-revive invulnerability
            if (GameManager.Instance != null && GameManager.Instance.IsReviveInvulnerable)
            {
                if (JuiceVFXManager.Instance != null)
                {
                    JuiceVFXManager.Instance.SpawnJuiceSplash(bombPos, new Color(0.20f, 0.92f, 1.00f, 1f), 16);
                    JuiceVFXManager.Instance.SpawnFloatingText(bombPos + Vector3.up * 0.35f, "SHIELDED!", new Color(0.32f, 0.96f, 1f, 1f), 1.15f);
                }
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlayCatchPop(1.35f);
                }
                bomb.RecycleSilent();
                return;
            }

            // Mark bomb handled first so no duplicate collision/trigger fires in the same frame
            bomb.RecycleSilent();

            ScatterFruits(bombPos, bomb);

            if (basketJuice != null)
            {
                basketJuice.TriggerBombRecoil();
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.RegisterBombCaught(bombPos);
            }
        }

        public List<FruitItem> GetAllFruitsInside(FruitItem exclude)
        {
            var result = new List<FruitItem>();
            foreach (var f in _fruitsInside)
            {
                if (f != null && f != exclude && f.gameObject.activeInHierarchy && !f.HasBeenHandled && !f.IsHazard)
                {
                    result.Add(f);
                }
            }

            var controller = GetComponentInParent<BasketController>();
            float widthMult = controller != null ? controller.CurrentWidthMultiplier : 1f;
            float cavityRadius = 1.65f * Mathf.Max(1f, widthMult);

            Collider2D[] nearby = Physics2D.OverlapCircleAll(transform.position + Vector3.up * 0.25f, cavityRadius);
            for (int i = 0; i < nearby.Length; i++)
            {
                var f = nearby[i].GetComponent<FruitItem>();
                if (f != null && f != exclude && !f.HasBeenHandled && !f.IsHazard && !result.Contains(f))
                {
                    if (f.transform.position.y <= transform.position.y + 1.45f)
                    {
                        result.Add(f);
                    }
                }
            }

            return result;
        }

        private List<FruitItem> GetFruitsInExplosionBlast(Vector3 bombPos, FruitItem exclude)
        {
            var result = GetAllFruitsInside(exclude);

            var controller = GetComponentInParent<BasketController>();
            float widthMult = controller != null ? controller.CurrentWidthMultiplier : 1f;
            float blastRadius = explosionRadius * Mathf.Max(1f, widthMult * 0.85f);
            float blastRadiusSq = blastRadius * blastRadius;

            List<FruitItem> activeFruits = FruitItem.ActiveFruits;
            for (int i = 0; i < activeFruits.Count; i++)
            {
                FruitItem f = activeFruits[i];
                if (f == null || f == exclude || f.HasBeenHandled || f.IsHazard || !f.gameObject.activeInHierarchy)
                    continue;
                if (result.Contains(f)) continue;

                float distSq = (f.transform.position - bombPos).sqrMagnitude;
                if (distSq <= blastRadiusSq)
                {
                    result.Add(f);
                }
            }

            return result;
        }

        private void ScatterFruits(Vector3 bombPos, FruitItem bomb)
        {
            var toScatter = GetFruitsInExplosionBlast(bombPos, bomb);
            int count = toScatter.Count;

            for (int i = 0; i < count; i++)
            {
                FruitItem f = toScatter[i];
                Vector2 radial = (Vector2)(f.transform.position - bombPos);
                float dist = radial.magnitude;

                // Chaotic radial + upward scatter so fruits arc wildly across the screen and ricochet off bounce walls
                float sideSign = Mathf.Abs(radial.x) < 0.08f
                    ? (i % 2 == 0 ? 1f : -1f) * (Random.value > 0.25f ? 1f : -1f)
                    : Mathf.Sign(radial.x);

                float baseAngleDeg = sideSign * Random.Range(14f, explosionMaxScatterAngleDeg);
                float radialNudgeDeg = Mathf.Clamp(radial.x * 16f, -22f, 22f);
                float finalAngleRad = Mathf.Clamp(baseAngleDeg + radialNudgeDeg, -66f, 66f) * Mathf.Deg2Rad;

                // Upward-biased unit vector at finalAngleRad from +Y
                Vector2 launchDir = new Vector2(Mathf.Sin(finalAngleRad), Mathf.Cos(finalAngleRad)).normalized;

                // Closer fruits get full blast power; nearby airborne fruits get strong radial kick too
                float falloff = Mathf.Lerp(1.08f, 0.78f, Mathf.Clamp01(dist / Mathf.Max(0.5f, explosionRadius)));
                float speed = Random.Range(explosionMinBurstSpeed, explosionMaxBurstSpeed) * falloff;

                // Slight variation by mass so strawberries zip faster while watermelons still launch dramatically
                float massZip = Mathf.Lerp(1.10f, 0.88f, Mathf.Clamp01((f.Mass - 0.6f) / 1.4f));
                Vector2 velocityBurst = launchDir * (speed * massZip);

                // Guarantee strong upward lift so players have a fair window to scramble & re-catch!
                velocityBurst.y = Mathf.Max(velocityBurst.y, 9.2f);

                f.LaunchExplosion(velocityBurst);
            }

            ClearTrackedFruits();
        }

        private void NotifyBasketCount()
        {
            int count = CountInside;
            if (count != _lastReportedCount)
            {
                _lastReportedCount = count;
                GameManager.Instance?.NotifyBasketCountChanged(count);
            }
        }
    }
}
