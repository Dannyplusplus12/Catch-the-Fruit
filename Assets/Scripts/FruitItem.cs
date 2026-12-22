using System.Collections.Generic;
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
        Bomb,
        Heart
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
        [SerializeField] private bool isHeartPickup = false;

        [Header("Physics & Visual Scaling")]
        [SerializeField] private float baseScale = 0.34f;
        [SerializeField] private float compactScaleMultiplier = 0.75f;
        [SerializeField] private float scaleLerpSpeed = 10f;
        [SerializeField] private float killZoneY = -5.5f;

        public static readonly List<FruitItem> ActiveFruits = new List<FruitItem>(64);

        private Rigidbody2D _rb;
        private TrailRenderer _trail;
        private Vector3 _targetScale;
        private Vector3 _smoothedBaseScale;
        private bool _hasImpactedBasket;
        private float _heartPulsePhase;
        private float _heartSparkleTimer;
        private float _defaultMass = 1f;
        private float _defaultGravityScale = 1.2f;
        private float _defaultTrailTime = 0.20f;
        private float _defaultTrailStartWidth = 0.22f;
        private float _activeEventScaleMult = 1f;
        private float _activeEventGravityMult = 1f;
        private float _activeDDAGravityMult = 1f;

        public FruitType Type => fruitType;
        public string PoolKey => poolKey;
        public int BasePoints => basePoints;
        public Color JuiceColor => juiceColor;
        public bool IsHazard => isHazard;
        public bool IsGoldenStarfruit => isGoldenStarfruit;
        public bool IsHeartPickup => isHeartPickup;
        public float Mass => _rb != null ? _rb.mass : 1f;
        public Rigidbody2D Body => _rb;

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
            if (_rb != null)
            {
                _defaultMass = _rb.mass;
                _defaultGravityScale = _rb.gravityScale;
            }
            if (_trail != null)
            {
                _defaultTrailTime = _trail.time;
                _defaultTrailStartWidth = _trail.startWidth;
            }
            _targetScale = Vector3.one * baseScale;
            _smoothedBaseScale = _targetScale;
        }

        private void OnEnable()
        {
            if (!ActiveFruits.Contains(this))
            {
                ActiveFruits.Add(this);
            }
        }

        private void OnDisable()
        {
            ActiveFruits.Remove(this);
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
            _heartPulsePhase = Random.Range(0f, Mathf.PI * 2f);
            _heartSparkleTimer = 0.05f;
            _activeEventScaleMult = 1f;
            _activeEventGravityMult = 1f;
            _activeDDAGravityMult = 1f;

            transform.position = spawnPos;
            transform.rotation = Quaternion.Euler(0f, 0f, isHeartPickup ? Random.Range(-10f, 10f) : Random.Range(-25f, 25f));
            _targetScale = Vector3.one * baseScale;
            _smoothedBaseScale = _targetScale;
            transform.localScale = _targetScale;

            if (_rb != null)
            {
                _rb.simulated = true;
                _rb.mass = _defaultMass;
                _rb.gravityScale = _defaultGravityScale;
                _rb.linearVelocity = new Vector2(initialHorizontalVelocity, 0f);
                _rb.angularVelocity = initialAngularVelocity;
            }

            if (_trail != null)
            {
                _trail.time = _defaultTrailTime;
                _trail.startWidth = _defaultTrailStartWidth;
                _trail.Clear();
                _trail.emitting = true;
            }
        }

        public void ApplyEventModifiers(float scaleMult, float gravityMult)
        {
            if (!isHazard && scaleMult > 0.1f && !Mathf.Approximately(scaleMult, 1f))
            {
                _activeEventScaleMult = scaleMult;
                float effectiveFactor = IsCounted ? (compactScaleMultiplier * _activeEventScaleMult) : _activeEventScaleMult;
                _targetScale = Vector3.one * (baseScale * effectiveFactor);
                if (_rb != null)
                {
                    _rb.mass = Mathf.Max(0.25f, _defaultMass * scaleMult * scaleMult);
                }
                if (_trail != null)
                {
                    _trail.startWidth = _defaultTrailStartWidth * Mathf.Lerp(0.65f, 1f, scaleMult);
                }
            }

            if (_rb != null && gravityMult > 0.1f)
            {
                _activeEventGravityMult = gravityMult;
                _rb.gravityScale = _defaultGravityScale * _activeEventGravityMult * _activeDDAGravityMult;
            }
        }

        public void ApplyDDAGravityMultiplier(float ddaGravityMult)
        {
            _activeDDAGravityMult = Mathf.Clamp(ddaGravityMult, 0.75f, 1.35f);
            if (_rb != null)
            {
                _rb.gravityScale = _defaultGravityScale * _activeEventGravityMult * _activeDDAGravityMult;
            }
        }

        public void RestoreDefaultGravity()
        {
            _activeEventGravityMult = 1f;
            if (_rb != null)
            {
                _rb.gravityScale = _defaultGravityScale * _activeDDAGravityMult;
            }
        }

        public void BoostSpeedTrail()
        {
            if (_trail != null)
            {
                _trail.emitting = true;
                _trail.time = Mathf.Max(_defaultTrailTime, 0.32f);
            }
        }

        public void ApplyCompactScale()
        {
            _targetScale = Vector3.one * (baseScale * compactScaleMultiplier * _activeEventScaleMult);
            if (_trail != null)
            {
                _trail.emitting = false;
            }
        }

        public void LaunchExplosion(Vector2 velocityBurst)
        {
            WasScatteredByBomb = true;
            IsCounted = false;
            IsInBasketZone = false;
            SettleTimer = 0f;
            _hasImpactedBasket = false;
            _targetScale = Vector3.one * (baseScale * _activeEventScaleMult);

            if (_rb != null)
            {
                // Blend out downward fall momentum then deliver a strong, chaotic velocity impulse
                _rb.linearVelocity = new Vector2(_rb.linearVelocity.x * 0.15f, Mathf.Max(0f, _rb.linearVelocity.y * 0.15f));
                _rb.AddForce(velocityBurst * _rb.mass, ForceMode2D.Impulse);
                _rb.angularVelocity = Random.Range(-680f, 680f);
            }
            BoostSpeedTrail();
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
            if ((_smoothedBaseScale - _targetScale).sqrMagnitude > 0.00001f)
            {
                _smoothedBaseScale = Vector3.Lerp(_smoothedBaseScale, _targetScale, Time.deltaTime * scaleLerpSpeed);
            }

            if (isHeartPickup)
            {
                _heartPulsePhase += Time.deltaTime * (IsCounted ? 5.2f : 7.0f);
                float pulseAmp = IsCounted ? 0.055f : 0.105f;
                float pulse = 1f + Mathf.Sin(_heartPulsePhase) * pulseAmp;
                transform.localScale = _smoothedBaseScale * pulse;

                // Ambient sparkle trail while falling so Heart stands out immediately
                if (!IsCounted)
                {
                    _heartSparkleTimer -= Time.deltaTime;
                    if (_heartSparkleTimer <= 0f)
                    {
                        _heartSparkleTimer = 0.12f;
                        if (JuiceVFXManager.Instance != null)
                        {
                            Vector3 jitter = new Vector3(Random.Range(-0.14f, 0.14f), Random.Range(-0.14f, 0.14f), 0f);
                            JuiceVFXManager.Instance.SpawnHeartSparkle(transform.position + jitter, 2);
                        }
                    }
                }
            }
            else if ((transform.localScale - _smoothedBaseScale).sqrMagnitude > 0.00001f)
            {
                transform.localScale = _smoothedBaseScale;
            }

            // Kill-zone check below basket
            if (transform.position.y < killZoneY)
            {
                HandleKillZone();
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (HasBeenHandled) return;

            // Bombs detonate immediately upon touching ANY part of the basket (walls, rim, or floor)
            if (isHazard)
            {
                var basketController = collision.collider.GetComponentInParent<BasketController>();
                if (basketController != null && basketController.ScoringZone != null)
                {
                    basketController.ScoringZone.HandleExternalBombTouch(this);
                }
                return;
            }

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
                if (isHazard)
                {
                    // Bombs falling past the basket are safely avoided
                }
                else if (gm.CurrentMode == GameMode.Timed30s)
                {
                    // In 30s Harvest, dropped or spilled fruits are simply lost — no lives / no early Game Over
                }
                else // DoubleTapSell
                {
                    // In Double-Tap Sell, missed or spilled regular fruits (including unrecovered bomb-scattered fruits) cost 1 life;
                    // bonus Heart pickups and post-revive invulnerability never deduct a life.
                    bool wasSpilled = IsCounted || WasScatteredByBomb;
                    if (!gm.IsReviveInvulnerable && !isHeartPickup && (!isGoldenStarfruit || wasSpilled))
                    {
                        gm.RegisterMarketFruitLost(this, wasSpilled);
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
