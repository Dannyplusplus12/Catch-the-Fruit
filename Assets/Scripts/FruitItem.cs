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
        private SpriteRenderer _spriteRenderer;
        private TrailRenderer _trail;
        private Sprite _defaultSprite;
        private Color _defaultSpriteColor = Color.white;
        private int _defaultBasePoints;
        private Color _defaultJuiceColor;
        private int _runtimeBasePoints;
        private Color _runtimeJuiceColor;
        private Vector3 _targetScale;
        private Vector3 _smoothedBaseScale;
        private bool _hasImpactedBasket;
        private float _heartPulsePhase;
        private float _heartSparkleTimer;
        private float _goldPulsePhase;
        private float _goldSparkleTimer;
        private float _feastPulsePhase;
        private float _feastSparkleTimer;
        private Gradient _defaultTrailGradient;
        private bool _hasCachedDefaults;
        private float _defaultMass = 1f;
        private float _defaultGravityScale = 1.2f;
        private float _defaultTrailTime = 0.20f;
        private float _defaultTrailStartWidth = 0.22f;
        private float _activeEventScaleMult = 1f;
        private float _activeEventGravityMult = 1f;
        private float _activeDDAGravityMult = 1f;
        private float _activeProgressionGravityMult = 1f;

        private static readonly Color GoldTintA = new Color(1.00f, 0.90f, 0.26f, 1f);
        private static readonly Color GoldTintB = new Color(1.00f, 0.72f, 0.08f, 1f);
        private static readonly Color FeastTintA = new Color(1.00f, 0.95f, 0.86f, 1f);
        private static readonly Color FeastTintB = new Color(1.00f, 0.72f, 0.82f, 1f);
        private static Gradient _feastTrailGradient;

        private static Gradient GetFeastTrailGradient()
        {
            if (_feastTrailGradient == null)
            {
                _feastTrailGradient = new Gradient();
                _feastTrailGradient.SetKeys(
                    new[]
                    {
                        new GradientColorKey(new Color(1.00f, 0.96f, 0.84f, 1f), 0.0f),
                        new GradientColorKey(new Color(1.00f, 0.60f, 0.76f, 1f), 0.48f),
                        new GradientColorKey(new Color(1.00f, 0.32f, 0.48f, 1f), 1.0f)
                    },
                    new[]
                    {
                        new GradientAlphaKey(0.84f, 0.0f),
                        new GradientAlphaKey(0.42f, 0.55f),
                        new GradientAlphaKey(0.0f, 1.0f)
                    }
                );
            }
            return _feastTrailGradient;
        }

        public FruitType Type => fruitType;
        public string PoolKey => poolKey;
        public int BasePoints => _runtimeBasePoints;
        public Color JuiceColor => _runtimeJuiceColor;
        public Sprite CurrentSprite => _spriteRenderer != null ? _spriteRenderer.sprite : null;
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

        // Per-fruit skill states (always cleared on bomb scatter / kill zone / pool recycle)
        public bool IsGoldBuffed { get; private set; }
        public float GoldBuffMultiplier { get; private set; } = 1f;
        public int GoldBonusCoins { get; private set; }
        public bool IsFeastFruit { get; private set; }

        // Per-fruit Craving fairness states
        public FruitType CravingTargetAtSpawn { get; private set; }
        public bool HasCravingSpawnTarget { get; private set; }
        public bool IsCravingGraceSafe { get; private set; }
        public bool IsCravingApprovedInBasket { get; set; }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _spriteRenderer = GetComponent<SpriteRenderer>();
            if (_spriteRenderer == null) _spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            _trail = GetComponentInChildren<TrailRenderer>();
            if (_spriteRenderer != null)
            {
                _defaultSprite = _spriteRenderer.sprite;
                _defaultSpriteColor = _spriteRenderer.color;
            }
            _defaultBasePoints = basePoints;
            _defaultJuiceColor = juiceColor;
            _runtimeBasePoints = basePoints;
            _runtimeJuiceColor = juiceColor;
            if (_rb != null)
            {
                _defaultMass = _rb.mass;
                _defaultGravityScale = _rb.gravityScale;
            }
            if (_trail != null)
            {
                _defaultTrailTime = _trail.time;
                _defaultTrailStartWidth = _trail.startWidth;
                _defaultTrailGradient = _trail.colorGradient;
            }
            _targetScale = Vector3.one * baseScale;
            _smoothedBaseScale = _targetScale;
            _hasCachedDefaults = true;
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
            if (_hasCachedDefaults && IsFeastFruit) ClearFeastFruit();
        }

        public void ResetForSpawn(Vector3 spawnPos, float initialAngularVelocity, float initialHorizontalVelocity)
        {
            HasBeenHandled = false;
            IsCounted = false;
            IsInBasketZone = false;
            SettleTimer = 0f;
            AwardedPoints = 0;
            WasScatteredByBomb = false;
            ClearGoldBuff();
            ClearFeastFruit();
            ClearCravingFlags();

            _runtimeBasePoints = _defaultBasePoints;
            _runtimeJuiceColor = _defaultJuiceColor;
            if (_spriteRenderer != null && _defaultSprite != null)
            {
                _spriteRenderer.sprite = _defaultSprite;
                _spriteRenderer.color = _defaultSpriteColor;
            }
            ApplyThemeSprite(ThemeManager.Instance != null ? ThemeManager.Instance.CurrentTheme : null);

            _hasImpactedBasket = false;
            _heartPulsePhase = Random.Range(0f, Mathf.PI * 2f);
            _heartSparkleTimer = 0.05f;
            _goldPulsePhase = Random.Range(0f, Mathf.PI * 2f);
            _goldSparkleTimer = 0.12f;
            _feastPulsePhase = Random.Range(0f, Mathf.PI * 2f);
            _feastSparkleTimer = Random.Range(0.22f, 0.48f);
            _activeEventScaleMult = 1f;
            _activeEventGravityMult = 1f;
            _activeDDAGravityMult = 1f;
            _activeProgressionGravityMult = 1f;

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
                if (_defaultTrailGradient != null) _trail.colorGradient = _defaultTrailGradient;
                _trail.Clear();
                _trail.emitting = true;
            }
        }

        public void ApplyThemeSprite(ThemeDefinition theme)
        {
            if (_spriteRenderer == null) return;
            Sprite themed = theme != null ? theme.GetFruitSprite(fruitType) : null;
            if (themed != null)
            {
                _spriteRenderer.sprite = themed;
            }
            else if (_defaultSprite != null)
            {
                _spriteRenderer.sprite = _defaultSprite;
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
                UpdateEffectiveGravity();
            }
        }

        public void ApplyProgressionGravityMultiplier(float progressionGravityMult)
        {
            _activeProgressionGravityMult = Mathf.Clamp(progressionGravityMult, 0.5f, 2.0f);
            UpdateEffectiveGravity();
        }

        public void ApplyDDAGravityMultiplier(float ddaGravityMult)
        {
            _activeDDAGravityMult = Mathf.Clamp(ddaGravityMult, 0.75f, 1.35f);
            UpdateEffectiveGravity();
        }

        public void RestoreDefaultGravity()
        {
            _activeEventGravityMult = 1f;
            UpdateEffectiveGravity();
        }

        private void UpdateEffectiveGravity()
        {
            if (_rb != null)
            {
                _rb.gravityScale = _defaultGravityScale * _activeProgressionGravityMult * _activeEventGravityMult * _activeDDAGravityMult;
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

        public void ApplyGoldBuff(float multiplier, int bonusCoins)
        {
            if (isHazard || isHeartPickup || HasBeenHandled) return;

            IsGoldBuffed = true;
            GoldBuffMultiplier = Mathf.Max(GoldBuffMultiplier, Mathf.Max(1.0f, multiplier));
            GoldBonusCoins = Mathf.Max(GoldBonusCoins, Mathf.Max(0, bonusCoins));

            if (_spriteRenderer != null)
            {
                _spriteRenderer.color = Color.Lerp(_defaultSpriteColor, GoldTintA, 0.72f);
            }

            if (JuiceVFXManager.Instance != null)
            {
                JuiceVFXManager.Instance.SpawnCoinSparkle(transform.position, 6);
            }
        }

        public void ClearGoldBuff()
        {
            IsGoldBuffed = false;
            GoldBuffMultiplier = 1f;
            GoldBonusCoins = 0;
            if (_spriteRenderer != null)
            {
                _spriteRenderer.color = _defaultSpriteColor;
            }
        }

        public void MarkAsFeastFruit()
        {
            if (HasBeenHandled) return;

            IsFeastFruit = true;
            _feastPulsePhase = Random.Range(0f, Mathf.PI * 2f);
            _feastSparkleTimer = Random.Range(0.18f, 0.42f);

            if (!isHazard && !isHeartPickup)
            {
                if (_spriteRenderer != null && !IsGoldBuffed)
                {
                    _spriteRenderer.color = Color.Lerp(_defaultSpriteColor, FeastTintA, 0.30f);
                }

                if (_trail != null)
                {
                    _trail.colorGradient = GetFeastTrailGradient();
                    _trail.time = Mathf.Max(_defaultTrailTime, 0.30f);
                    _trail.startWidth = _defaultTrailStartWidth * 1.28f;
                    _trail.emitting = true;
                }
            }
        }

        public void ClearFeastFruit()
        {
            IsFeastFruit = false;

            if (_spriteRenderer != null && !IsGoldBuffed)
            {
                _spriteRenderer.color = _defaultSpriteColor;
            }

            if (_trail != null)
            {
                if (_defaultTrailGradient != null) _trail.colorGradient = _defaultTrailGradient;
                _trail.time = _defaultTrailTime;
                _trail.startWidth = _defaultTrailStartWidth;
            }
        }

        public void StampCravingSpawnTarget(FruitType activeTarget)
        {
            CravingTargetAtSpawn = activeTarget;
            HasCravingSpawnTarget = true;
        }

        public void MarkCravingSwitchGraceSafe()
        {
            IsCravingGraceSafe = true;
        }

        private void ClearCravingFlags()
        {
            HasCravingSpawnTarget = false;
            IsCravingGraceSafe = false;
            IsCravingApprovedInBasket = false;
        }

        public void LaunchExplosion(Vector2 velocityBurst)
        {
            if (IsCravingApprovedInBasket)
            {
                // Keep previously earned basket fruit safe from exploding if re-caught after a target switch
                IsCravingGraceSafe = true;
                IsCravingApprovedInBasket = false;
            }
            WasScatteredByBomb = true;
            IsCounted = false;
            IsInBasketZone = false;
            SettleTimer = 0f;
            _hasImpactedBasket = false;
            ClearGoldBuff();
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

            // Shimmering gold visual feedback while fruit carries isGoldBuffed
            if (IsGoldBuffed && !isHazard && !isHeartPickup && _spriteRenderer != null)
            {
                _goldPulsePhase += Time.deltaTime * 6.5f;
                float shimmer = 0.5f + 0.5f * Mathf.Sin(_goldPulsePhase);
                Color goldCol = Color.Lerp(GoldTintB, GoldTintA, shimmer);
                _spriteRenderer.color = Color.Lerp(_defaultSpriteColor, goldCol, 0.72f + shimmer * 0.22f);

                _goldSparkleTimer -= Time.deltaTime;
                if (_goldSparkleTimer <= 0f)
                {
                    _goldSparkleTimer = Random.Range(0.28f, 0.52f);
                    if (JuiceVFXManager.Instance != null)
                    {
                        Vector3 jitter = new Vector3(Random.Range(-0.12f, 0.12f), Random.Range(-0.12f, 0.12f), 0f);
                        JuiceVFXManager.Instance.SpawnCoinSparkle(transform.position + jitter, 2);
                    }
                }
            }
            else if (IsFeastFruit && !isHazard && !isHeartPickup && _spriteRenderer != null)
            {
                _feastPulsePhase += Time.deltaTime * 7.5f;
                float shimmer = 0.5f + 0.5f * Mathf.Sin(_feastPulsePhase);
                Color feastCol = Color.Lerp(FeastTintB, FeastTintA, shimmer);
                _spriteRenderer.color = Color.Lerp(_defaultSpriteColor, feastCol, 0.18f + shimmer * 0.28f);

                if (!IsCounted)
                {
                    _feastSparkleTimer -= Time.deltaTime;
                    if (_feastSparkleTimer <= 0f)
                    {
                        _feastSparkleTimer = Random.Range(0.45f, 0.72f);
                        if (JuiceVFXManager.Instance != null)
                        {
                            Vector3 jitter = new Vector3(Random.Range(-0.12f, 0.12f), Random.Range(-0.12f, 0.12f), 0f);
                            JuiceVFXManager.Instance.SpawnFeastSparkle(transform.position + jitter, 1);
                        }
                    }
                }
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
                else if (gm.CurrentMode == GameMode.Craving)
                {
                    // In Craving, wrong fruits MUST be dodged (0 HP loss); ONLY dropped/spilled target fruits cost 1 life!
                    bool wasSpilled = IsCounted || WasScatteredByBomb;
                    bool feastNoPenalty = IsFeastFruit || (EventManager.Instance != null && EventManager.Instance.IsFeastNoPenaltyActive);
                    if (!feastNoPenalty
                        && !gm.IsReviveInvulnerable
                        && CravingModeController.Instance != null
                        && CravingModeController.Instance.ShouldDeductLifeOnKillZone(this, wasSpilled))
                    {
                        gm.RegisterMarketFruitLost(this, wasSpilled);
                    }
                }
                else // DoubleTapSell, Hardcore, DailyOrder
                {
                    // Missed or spilled regular fruits (including unrecovered bomb-scattered fruits) cost 1 life;
                    // bonus Heart pickups, post-revive invulnerability, and FEAST fruits (even after FEAST ends) never deduct a life.
                    bool wasSpilled = IsCounted || WasScatteredByBomb;
                    bool feastNoPenalty = IsFeastFruit || (EventManager.Instance != null && EventManager.Instance.IsFeastNoPenaltyActive);
                    if (!feastNoPenalty && !gm.IsReviveInvulnerable && !isHeartPickup && (!isGoldenStarfruit || wasSpilled))
                    {
                        gm.RegisterMarketFruitLost(this, wasSpilled);
                    }
                }
            }

            ReturnToPool();
        }

        private void ReturnToPool()
        {
            ClearGoldBuff();
            ClearFeastFruit();
            ClearCravingFlags();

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
