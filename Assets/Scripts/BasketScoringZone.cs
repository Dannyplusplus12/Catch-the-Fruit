using System.Collections.Generic;
using UnityEngine;

namespace CatchTheFruit
{
    [RequireComponent(typeof(BoxCollider2D))]
    public class BasketScoringZone : MonoBehaviour
    {
        [Header("Scoring & Physics Rules")]
        [SerializeField] private float settleDuration = 0.25f;
        [SerializeField] private float explosionRadius = 1.65f;
        [SerializeField] private float explosionUpwardForce = 9.5f;
        [SerializeField] private float explosionSideForce = 5.5f;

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
            NotifyBasketCount();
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
            fruit.ApplyCompactScale();

            if (basketJuice != null)
            {
                basketJuice.TriggerCatchImpulse(fruit.Mass);
            }

            if (AudioManager.Instance != null)
            {
                float pitch = 0.95f + Mathf.Min(CountInside, 10) * 0.045f;
                AudioManager.Instance.PlayCatchPop(pitch);
            }

            var vfx = JuiceVFXManager.Instance;
            if (vfx != null)
            {
                vfx.SpawnJuiceSplash(fruit.transform.position, fruit.JuiceColor, 10);
                if (fruit.IsGoldenStarfruit)
                {
                    vfx.SpawnCoinSparkle(fruit.transform.position, 10);
                }
            }

            if (CameraShake.Instance != null)
            {
                CameraShake.Instance.Shake(0.042f, 0.08f);
            }

            NotifyBasketCount();
        }

        private void HandleBombHit(FruitItem bomb)
        {
            Vector3 bombPos = bomb.transform.position;
            ScatterFruits(bombPos, bomb);

            if (basketJuice != null)
            {
                basketJuice.TriggerBombRecoil();
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.RegisterBombCaught(bombPos);
            }

            bomb.RecycleSilent();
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

            Collider2D[] nearby = Physics2D.OverlapCircleAll(transform.position + Vector3.up * 0.25f, explosionRadius);
            for (int i = 0; i < nearby.Length; i++)
            {
                var f = nearby[i].GetComponent<FruitItem>();
                if (f != null && f != exclude && !f.HasBeenHandled && !f.IsHazard && !result.Contains(f))
                {
                    if (f.transform.position.y <= transform.position.y + 1.35f)
                    {
                        result.Add(f);
                    }
                }
            }

            return result;
        }

        private void ScatterFruits(Vector3 bombPos, FruitItem bomb)
        {
            var toScatter = GetAllFruitsInside(bomb);
            for (int i = 0; i < toScatter.Count; i++)
            {
                FruitItem f = toScatter[i];
                Vector2 dir = (f.transform.position - bombPos);
                float side = Mathf.Abs(dir.x) < 0.05f ? Random.Range(-1f, 1f) : Mathf.Sign(dir.x);
                Vector2 impulse = new Vector2(
                    side * Random.Range(explosionSideForce * 0.55f, explosionSideForce),
                    Random.Range(explosionUpwardForce * 0.8f, explosionUpwardForce * 1.25f)
                ) * Mathf.Max(0.75f, f.Mass);

                f.LaunchExplosion(impulse);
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
