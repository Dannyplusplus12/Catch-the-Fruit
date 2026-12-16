using UnityEngine;

namespace CatchTheFruit
{
    public enum FruitType
    {
        Apple,
        Banana,
        Orange,
        Watermelon,
        Strawberry,
        GoldenStarfruit,
        Bomb
    }

    [RequireComponent(typeof(Rigidbody2D))]
    public class FruitItem : MonoBehaviour
    {
        [Header("Identity & Scoring")]
        [SerializeField] private FruitType fruitType = FruitType.Apple;
        [SerializeField] private string poolKey = "Apple";
        [SerializeField] private int basePoints = 10;
        [SerializeField] private Color juiceColor = Color.red;
        [SerializeField] private bool isHazard = false;
        [SerializeField] private bool isGoldenStarfruit = false;

        [Header("Physics & Visual Scaling")]
        [SerializeField] private float baseScale = 0.34f;
        [SerializeField] private float compactScaleMultiplier = 0.75f;
        [SerializeField] private float scaleLerpSpeed = 10f;
        [SerializeField] private float killZoneY = -5.5f;

        private Rigidbody2D _rb;
        private TrailRenderer _trail;
        private Vector3 _targetScale;
        private bool _hasImpactedBasket;

        public FruitType Type => fruitType;
        public string PoolKey => poolKey;
        public int BasePoints => basePoints;
        public Color JuiceColor => juiceColor;
        public bool IsHazard => isHazard;
        public bool IsGoldenStarfruit => isGoldenStarfruit;
        public float Mass => _rb != null ? _rb.mass : 1f;

        public bool IsCounted { get; set; }
        public bool IsInBasketZone { get; set; }
        public float SettleTimer { get; set; }
        public int AwardedPoints { get; set; }
        public bool WasScatteredByBomb { get; set; }
        public bool HasBeenHandled { get; private set; }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _trail = GetComponentInChildren<TrailRenderer>();
            _targetScale = Vector3.one * baseScale;
        }

        public void ResetForSpawn(Vector3 spawnPos, float initialAngularVelocity, float initialHorizontalVelocity)
        {
            HasBeenHandled = false;
            IsCounted = false;
            IsInBasketZone = false;
            SettleTimer = 0f;
            AwardedPoints = 0;
            WasScatteredByBomb = false;
            _hasImpactedBasket = false;

            transform.position = spawnPos;
            transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(-25f, 25f));
            _targetScale = Vector3.one * baseScale;
            transform.localScale = _targetScale;

            if (_rb != null)
            {
                _rb.simulated = true;
                _rb.linearVelocity = new Vector2(initialHorizontalVelocity, 0f);
                _rb.angularVelocity = initialAngularVelocity;
            }

            if (_trail != null)
            {
                _trail.Clear();
                _trail.emitting = true;
            }
        }

        public void ApplyCompactScale()
        {
            _targetScale = Vector3.one * (baseScale * compactScaleMultiplier);
            if (_trail != null)
            {
                _trail.emitting = false;
            }
        }

        public void LaunchExplosion(Vector2 impulse)
        {
            WasScatteredByBomb = true;
            if (_rb != null)
            {
                _rb.AddForce(impulse, ForceMode2D.Impulse);
                _rb.angularVelocity += Random.Range(-480f, 480f);
            }
            if (_trail != null)
            {
                _trail.emitting = true;
            }
        }

        public void FreezeForTally()
        {
            if (_rb != null)
            {
                _rb.linearVelocity = Vector2.zero;
                _rb.angularVelocity = 0f;
                _rb.simulated = false;
            }
            if (_trail != null)
            {
                _trail.emitting = false;
            }
        }

        public void RecycleSilent()
        {
            if (HasBeenHandled) return;
            HasBeenHandled = true;
            ReturnToPool();
        }

        private void Update()
        {
            if (HasBeenHandled) return;

            // Smooth compact scale interpolation
            if ((transform.localScale - _targetScale).sqrMagnitude > 0.00001f)
            {
                transform.localScale = Vector3.Lerp(transform.localScale, _targetScale, Time.deltaTime * scaleLerpSpeed);
            }

            // Kill-zone check below basket
            if (transform.position.y < killZoneY)
            {
                HandleKillZone();
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (HasBeenHandled || isHazard) return;

            // Trigger subtle basket rim bounce when fruit first lands on the basket
            if (!_hasImpactedBasket && collision.relativeVelocity.magnitude > 1.2f)
            {
                var basketJuice = collision.collider.GetComponentInParent<BasketJuice>();
                if (basketJuice != null)
                {
                    _hasImpactedBasket = true;
                    basketJuice.TriggerImpactBounce(Mass, collision.relativeVelocity.magnitude);
                }
            }
        }

        private void HandleKillZone()
        {
            HasBeenHandled = true;

            var gm = GameManager.Instance;
            if (gm != null && gm.CurrentState == GameState.Playing)
            {
                if (isHazard || WasScatteredByBomb)
                {
                    // Bombs falling past basket are avoided; bomb-scattered fruits already paid penalty
                }
                else if (gm.CurrentMode == GameMode.Timed30s)
                {
                    // In 30s Harvest, dropped or spilled fruits are simply lost — no lives / no early Game Over
                }
                else // DoubleTapSell
                {
                    // In Double-Tap Sell, missed or spilled fruits cost 1 life
                    if (!isGoldenStarfruit || IsCounted)
                    {
                        gm.RegisterMarketFruitLost(this, IsCounted);
                    }
                }
            }

            ReturnToPool();
        }

        private void ReturnToPool()
        {
            if (_rb != null)
            {
                _rb.simulated = true;
                _rb.linearVelocity = Vector2.zero;
                _rb.angularVelocity = 0f;
            }

            if (_trail != null)
            {
                _trail.Clear();
            }

            if (ObjectPooler.Instance != null)
            {
                ObjectPooler.Instance.Return(poolKey, gameObject);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }
    }
}
