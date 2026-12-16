using UnityEngine;

namespace CatchTheFruit
{
    public class BasketJuice : MonoBehaviour
    {
        [Header("Target Visual Child")]
        [SerializeField] private Transform visualRoot;
        [SerializeField] private BasketController basketController;

        [Header("Velocity Tilt")]
        [SerializeField] private float maxTiltDegrees = 18f;
        [SerializeField] private float velocityForMaxTilt = 14f;
        [SerializeField] private float tiltSmoothSpeed = 14f;

        [Header("Spring Squash & Stretch")]
        [SerializeField] private float springStiffness = 220f;
        [SerializeField] private float springDamping = 14f;
        [SerializeField] private float reversalAccelThreshold = 65f;
        [SerializeField] private float catchSquashX = 1.15f;
        [SerializeField] private float catchSquashY = 0.85f;

        [Header("Rim Vertical Recoil Bounce")]
        [SerializeField] private float recoilStiffness = 260f;
        [SerializeField] private float recoilDamping = 16f;
        [SerializeField] private float maxRecoilDepth = 0.16f;

        private Rigidbody2D _rb;
        private SpriteRenderer _frontRenderer;
        private Color _baseFrontColor = Color.white;
        private Vector3 _baseLocalPos;
        private Vector3 _baseLocalScale;

        private float _currentTilt;
        private Vector2 _scaleOffset;
        private Vector2 _scaleVelocity;
        private float _recoilY;
        private float _recoilVelocity;
        private float _reversalCooldown;
        private float _shudderTimer;
        private float _sellGlowIntensity;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            if (basketController == null) basketController = GetComponent<BasketController>();
            if (visualRoot == null && transform.childCount > 0) visualRoot = transform.GetChild(0);

            if (visualRoot != null)
            {
                _baseLocalPos = visualRoot.localPosition;
                _baseLocalScale = visualRoot.localScale;
                _frontRenderer = visualRoot.GetComponent<SpriteRenderer>();
                if (_frontRenderer != null) _baseFrontColor = _frontRenderer.color;
            }
        }

        private void Update()
        {
            if (visualRoot == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            float horizVel = basketController != null
                ? basketController.HorizontalVelocity
                : (_rb != null ? _rb.linearVelocity.x : 0f);

            float horizAccel = basketController != null ? basketController.HorizontalAcceleration : 0f;

            // 1. Velocity Tilt (up to ±18 deg)
            float targetTilt = Mathf.Clamp(-horizVel / Mathf.Max(0.1f, velocityForMaxTilt), -1f, 1f) * maxTiltDegrees;
            _currentTilt = Mathf.Lerp(_currentTilt, targetTilt, 1f - Mathf.Exp(-tiltSmoothSpeed * dt));

            // 2. Acceleration Reversal Squash & Stretch
            if (_reversalCooldown > 0f) _reversalCooldown -= dt;
            if (Mathf.Abs(horizAccel) > reversalAccelThreshold && _reversalCooldown <= 0f)
            {
                float kick = Mathf.Clamp(Mathf.Abs(horizAccel) / 180f, 0.06f, 0.14f);
                _scaleOffset.x += kick;
                _scaleOffset.y -= kick * 0.85f;
                _reversalCooldown = 0.12f;
            }

            // Integrate spring-damper for squash & stretch
            Vector2 springForce = -_scaleOffset * springStiffness - _scaleVelocity * springDamping;
            _scaleVelocity += springForce * dt;
            _scaleOffset += _scaleVelocity * dt;
            _scaleOffset.x = Mathf.Clamp(_scaleOffset.x, -0.28f, 0.34f);
            _scaleOffset.y = Mathf.Clamp(_scaleOffset.y, -0.28f, 0.34f);

            // 3. Rim Bounce spring-damper
            float recoilForce = -_recoilY * recoilStiffness - _recoilVelocity * recoilDamping;
            _recoilVelocity += recoilForce * dt;
            _recoilY += _recoilVelocity * dt;
            _recoilY = Mathf.Clamp(_recoilY, -maxRecoilDepth, maxRecoilDepth * 0.85f);

            // 4. Optional horizontal empty-basket shudder
            float shudderX = 0f;
            if (_shudderTimer > 0f)
            {
                _shudderTimer = Mathf.Max(0f, _shudderTimer - dt);
                shudderX = Mathf.Sin(_shudderTimer * 75f) * 0.08f * (_shudderTimer / 0.18f);
            }

            // 5. Optional subtle warm rim pulse in MarketSell mode
            if (_frontRenderer != null)
            {
                if (_sellGlowIntensity > 0.01f)
                {
                    float pulse = (Mathf.Sin(Time.time * Mathf.Lerp(5f, 10f, _sellGlowIntensity)) * 0.5f + 0.5f) * _sellGlowIntensity;
                    Color tint = Color.Lerp(_baseFrontColor, new Color(1f, 0.95f, 0.68f, _baseFrontColor.a), pulse * 0.45f);
                    _frontRenderer.color = tint;
                }
                else if (_frontRenderer.color != _baseFrontColor)
                {
                    _frontRenderer.color = _baseFrontColor;
                }
            }

            // Apply procedural transforms strictly to visual child (keeps physics colliders rock solid)
            visualRoot.localRotation = Quaternion.Euler(0f, 0f, _currentTilt);
            visualRoot.localScale = new Vector3(
                _baseLocalScale.x * (1f + _scaleOffset.x),
                _baseLocalScale.y * (1f + _scaleOffset.y),
                _baseLocalScale.z
            );
            visualRoot.localPosition = _baseLocalPos + new Vector3(shudderX, _recoilY, 0f);
        }

        public void SetSellReadyGlow(float intensity01)
        {
            _sellGlowIntensity = Mathf.Clamp01(intensity01);
        }

        public void TriggerCatchImpulse(float fruitMass)
        {
            float massFactor = Mathf.Clamp(0.75f + fruitMass * 0.25f, 0.8f, 1.35f);
            _scaleOffset.x = Mathf.Max(_scaleOffset.x, (catchSquashX - 1f) * massFactor);
            _scaleOffset.y = Mathf.Min(_scaleOffset.y, (catchSquashY - 1f) * massFactor);
            _recoilVelocity -= 1.5f * massFactor;
        }

        public void TriggerImpactBounce(float fruitMass, float impactSpeed)
        {
            float strength = Mathf.Clamp((impactSpeed / 8f) * (0.6f + fruitMass * 0.4f), 0.35f, 1.35f);
            _recoilVelocity -= 1.3f * strength;
            _scaleOffset.x += 0.07f * strength;
            _scaleOffset.y -= 0.06f * strength;
        }

        public void TriggerCashOutBounce(float multiplier)
        {
            float strength = Mathf.Clamp(0.9f + multiplier * 0.18f, 1.0f, 1.6f);
            _scaleOffset = new Vector2(-0.14f * strength, 0.20f * strength);
            _recoilVelocity += 2.4f * strength;
        }

        public void TriggerEmptyThud()
        {
            _shudderTimer = 0.18f;
            _scaleOffset.x = 0.08f;
            _scaleOffset.y = -0.07f;
            _recoilVelocity -= 0.8f;
        }

        public void TriggerBombRecoil()
        {
            _scaleOffset = new Vector2(0.26f, -0.24f);
            _recoilVelocity -= 3.2f;
        }
    }
}
