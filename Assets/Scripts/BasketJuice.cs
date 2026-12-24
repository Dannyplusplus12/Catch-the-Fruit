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

        [Header("Menu Showcase Mode (Neo-Pop Hero Basket)")]
        [SerializeField] private Sprite defaultBasketSprite;
        [SerializeField] private Sprite[] menuSpinFrames;
        [SerializeField] private GameObject menuFruitsContainer;
        [SerializeField] private float menuTiltAngleDegrees = -5f;
        [SerializeField] private float menuSwayDegrees = 1.4f;
        [SerializeField] private float menuSwaySpeed = 1.35f;
        [SerializeField] private float menuWeaveLoopsPerSecond = 0.85f;
        [SerializeField] private float menuBobAmplitude = 0.06f;
        [SerializeField] private float menuBobSpeed = 2.0f;
        [SerializeField] private float menuScaleBreathAmplitude = 0.022f;
        [SerializeField] private float menuScaleBreathSpeed = 1.7f;
        [SerializeField] private float menuShowcaseScale = 2.25f;
        [SerializeField] private float menuShowcaseFrontAlpha = 0.80f;

        private Rigidbody2D _rb;
        private SpriteRenderer _frontRenderer;
        private SpriteRenderer _backRenderer;
        private Sprite _baseFrontSprite;
        private Color _baseFrontColor = Color.white;
        private Vector3 _baseLocalPos;
        private Vector3 _baseLocalScale = Vector3.one;

        private float _currentTilt;
        private Vector2 _scaleOffset;
        private Vector2 _scaleVelocity;
        private float _recoilY;
        private float _recoilVelocity;
        private float _reversalCooldown;
        private float _shudderTimer;
        private float _sellGlowIntensity;

        // Event width scaling, morph animation override, and revive blink state
        private float _eventWidthScale = 1f;
        private Vector2 _morphScaleMult = Vector2.one;
        private Color _morphFlashColor = Color.white;
        private float _morphFlashAmount;
        private bool _invulnerabilityBlink;

        // Menu showcase & transition state
        private bool _menuShowcaseActive;
        private bool _transitionOverrideActive;
        private float _menuWeavePhase;
        private float _menuAnimTime;
        private int _lastSpinFrameIndex = -1;
        private Transform[] _menuFruitTransforms;
        private Vector3[] _menuFruitBaseLocalPos;
        private float[] _menuFruitBaseRotZ;
        private SpriteRenderer[] _menuFruitRenderers;
        private Sprite[] _menuFruitDefaultSprites;
        private FruitType[] _menuFruitTypes;

        public bool IsMenuShowcaseActive => _menuShowcaseActive;
        public float MenuShowcaseScale => menuShowcaseScale;
        public float MenuShowcaseFrontAlpha => menuShowcaseFrontAlpha;
        public float MenuTiltAngleDegrees => menuTiltAngleDegrees;
        public float BaseFrontAlpha => _baseFrontColor.a;
        public float CurrentVisualAngleZ => visualRoot != null ? visualRoot.localEulerAngles.z : menuTiltAngleDegrees;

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
                if (_frontRenderer != null)
                {
                    _baseFrontColor = _frontRenderer.color;
                    _baseFrontSprite = _frontRenderer.sprite;
                    if (defaultBasketSprite == null) defaultBasketSprite = _baseFrontSprite;
                }
                Transform backT = visualRoot.Find("BackInterior");
                if (backT != null) _backRenderer = backT.GetComponent<SpriteRenderer>();

                if (menuFruitsContainer == null)
                {
                    Transform fruitsT = visualRoot.Find("MenuFruitsShowcase");
                    if (fruitsT != null) menuFruitsContainer = fruitsT.gameObject;
                }
                CacheMenuFruits();
            }
        }

        private void CacheMenuFruits()
        {
            if (menuFruitsContainer == null) return;
            int count = menuFruitsContainer.transform.childCount;
            _menuFruitTransforms = new Transform[count];
            _menuFruitBaseLocalPos = new Vector3[count];
            _menuFruitBaseRotZ = new float[count];
            _menuFruitRenderers = new SpriteRenderer[count];
            _menuFruitDefaultSprites = new Sprite[count];
            _menuFruitTypes = new FruitType[count];

            FruitType[] fallbackOrder =
            {
                FruitType.Watermelon,
                FruitType.Apple,
                FruitType.Orange,
                FruitType.Banana,
                FruitType.Strawberry
            };

            for (int i = 0; i < count; i++)
            {
                Transform child = menuFruitsContainer.transform.GetChild(i);
                _menuFruitTransforms[i] = child;
                _menuFruitBaseLocalPos[i] = child.localPosition;
                _menuFruitBaseRotZ[i] = child.localEulerAngles.z;

                var sr = child.GetComponent<SpriteRenderer>();
                _menuFruitRenderers[i] = sr;
                _menuFruitDefaultSprites[i] = sr != null ? sr.sprite : null;
                _menuFruitTypes[i] = InferMenuFruitType(sr != null ? sr.sprite : null, fallbackOrder[i % fallbackOrder.Length]);
            }
        }

        private static FruitType InferMenuFruitType(Sprite sprite, FruitType fallback)
        {
            if (sprite == null || string.IsNullOrEmpty(sprite.name)) return fallback;
            string n = sprite.name;
            if (n.IndexOf("Watermelon", System.StringComparison.OrdinalIgnoreCase) >= 0) return FruitType.Watermelon;
            if (n.IndexOf("Apple", System.StringComparison.OrdinalIgnoreCase) >= 0) return FruitType.Apple;
            if (n.IndexOf("Orange", System.StringComparison.OrdinalIgnoreCase) >= 0) return FruitType.Orange;
            if (n.IndexOf("Banana", System.StringComparison.OrdinalIgnoreCase) >= 0) return FruitType.Banana;
            if (n.IndexOf("Strawberry", System.StringComparison.OrdinalIgnoreCase) >= 0) return FruitType.Strawberry;
            if (n.IndexOf("Starfruit", System.StringComparison.OrdinalIgnoreCase) >= 0) return FruitType.GoldenStarfruit;
            if (n.IndexOf("Bomb", System.StringComparison.OrdinalIgnoreCase) >= 0) return FruitType.Bomb;
            if (n.IndexOf("Heart", System.StringComparison.OrdinalIgnoreCase) >= 0) return FruitType.Heart;
            return fallback;
        }

        public void ApplyThemeMenuFruits(ThemeDefinition theme)
        {
            if (_menuFruitRenderers == null) return;
            for (int i = 0; i < _menuFruitRenderers.Length; i++)
            {
                var sr = _menuFruitRenderers[i];
                if (sr == null) continue;
                Sprite themed = theme != null ? theme.GetFruitSprite(_menuFruitTypes[i]) : null;
                sr.sprite = themed != null ? themed : _menuFruitDefaultSprites[i];
            }
        }

        public void ApplyThemeBasket(Sprite frontSprite, Sprite[] optionalSpinFrames, Color backTint)
        {
            if (frontSprite != null)
            {
                defaultBasketSprite = frontSprite;
                _baseFrontSprite = frontSprite;
            }
            menuSpinFrames = optionalSpinFrames;
            _lastSpinFrameIndex = -1;

            bool eventActive = EventManager.Instance != null && EventManager.Instance.IsEventActive;
            if (!eventActive && _frontRenderer != null && defaultBasketSprite != null)
            {
                _frontRenderer.sprite = defaultBasketSprite;
            }
            if (!eventActive && _backRenderer != null)
            {
                Color c = backTint;
                c.a = _backRenderer.color.a;
                _backRenderer.color = c;
            }
        }

        private void Update()
        {
            if (visualRoot == null) return;

            if (_menuShowcaseActive)
            {
                float udt = Time.unscaledDeltaTime;
                _menuAnimTime += udt;
                _menuWeavePhase = Mathf.Repeat(_menuWeavePhase + menuWeaveLoopsPerSecond * udt, 1f);

                // Keep tilted gracefully at ~20 deg with gentle sway (no flat Z pinwheel spin, no Y-axis flattening)
                float swayZ = Mathf.Sin(_menuAnimTime * menuSwaySpeed) * menuSwayDegrees;
                float bobY = Mathf.Sin(_menuAnimTime * menuBobSpeed) * menuBobAmplitude;
                float breath = 1f + Mathf.Sin(_menuAnimTime * menuScaleBreathSpeed) * menuScaleBreathAmplitude;

                visualRoot.localRotation = Quaternion.Euler(0f, 0f, menuTiltAngleDegrees + swayZ);
                visualRoot.localScale = new Vector3(
                    _baseLocalScale.x * menuShowcaseScale * breath,
                    _baseLocalScale.y * menuShowcaseScale * breath,
                    _baseLocalScale.z
                );
                visualRoot.localPosition = _baseLocalPos + new Vector3(0f, bobY, 0f);

                ApplyMenuSpinFrame();
                AnimateMenuFruits();

                if (menuFruitsContainer != null && !menuFruitsContainer.activeSelf)
                {
                    menuFruitsContainer.SetActive(true);
                }

                if (_frontRenderer != null)
                {
                    _frontRenderer.enabled = true;
                    Color c = _baseFrontColor;
                    c.a = menuShowcaseFrontAlpha;
                    _frontRenderer.color = c;
                }
                if (_backRenderer != null)
                {
                    _backRenderer.enabled = true;
                    Color bc = _backRenderer.color;
                    bc.a = 1f;
                    _backRenderer.color = bc;
                }
                return;
            }

            if (_transitionOverrideActive)
            {
                visualRoot.localPosition = _baseLocalPos;
                return;
            }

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

            // 5. Optional subtle warm rim pulse + morph flash + post-revive invulnerability blink
            float blinkAlpha = _invulnerabilityBlink
                ? (Mathf.Sin(Time.unscaledTime * 28f) > 0f ? 1f : 0.25f)
                : 1f;

            if (_frontRenderer != null)
            {
                Color targetColor = _baseFrontColor;
                if (_sellGlowIntensity > 0.01f)
                {
                    float pulse = (Mathf.Sin(Time.time * Mathf.Lerp(5f, 10f, _sellGlowIntensity)) * 0.5f + 0.5f) * _sellGlowIntensity;
                    targetColor = Color.Lerp(targetColor, new Color(1f, 0.95f, 0.68f, _baseFrontColor.a), pulse * 0.45f);
                }
                if (_morphFlashAmount > 0.005f)
                {
                    targetColor = Color.Lerp(targetColor, new Color(_morphFlashColor.r, _morphFlashColor.g, _morphFlashColor.b, 1f), _morphFlashAmount);
                }
                targetColor.a *= blinkAlpha;
                _frontRenderer.color = targetColor;
            }

            if (_backRenderer != null)
            {
                Color bc = _backRenderer.color;
                bc.a = blinkAlpha;
                _backRenderer.color = bc;
            }

            // Apply procedural transforms strictly to visual child (keeps physics colliders rock solid)
            visualRoot.localRotation = Quaternion.Euler(0f, 0f, _currentTilt);
            visualRoot.localScale = new Vector3(
                _baseLocalScale.x * _eventWidthScale * (1f + _scaleOffset.x) * _morphScaleMult.x,
                _baseLocalScale.y * (1f + _scaleOffset.y) * _morphScaleMult.y,
                _baseLocalScale.z
            );
            visualRoot.localPosition = _baseLocalPos + new Vector3(shudderX, _recoilY, 0f);
        }

        public void SetRenderersVisible(bool visible)
        {
            if (_frontRenderer != null) _frontRenderer.enabled = visible;
            if (_backRenderer != null) _backRenderer.enabled = visible;
        }

        public void SetCrossfadeAlpha(float frontAlpha, float backAlpha)
        {
            if (_frontRenderer != null)
            {
                _frontRenderer.enabled = frontAlpha > 0.005f;
                Color c = _baseFrontColor;
                c.a = frontAlpha;
                _frontRenderer.color = c;
            }
            if (_backRenderer != null)
            {
                _backRenderer.enabled = backAlpha > 0.005f;
                Color bc = _backRenderer.color;
                bc.a = backAlpha;
                _backRenderer.color = bc;
            }
        }

        private void ApplyMenuSpinFrame()
        {
            if (_frontRenderer == null) return;
            if (menuSpinFrames == null || menuSpinFrames.Length == 0)
            {
                Sprite target = defaultBasketSprite != null ? defaultBasketSprite : _baseFrontSprite;
                if (target != null && _frontRenderer.sprite != target)
                {
                    _frontRenderer.sprite = target;
                }
                return;
            }

            int frameIdx = Mathf.FloorToInt(_menuWeavePhase * menuSpinFrames.Length) % menuSpinFrames.Length;
            if (frameIdx != _lastSpinFrameIndex)
            {
                Sprite sp = menuSpinFrames[frameIdx];
                if (sp != null)
                {
                    _frontRenderer.sprite = sp;
                }
                _lastSpinFrameIndex = frameIdx;
            }
        }

        private void AnimateMenuFruits()
        {
            if (_menuFruitTransforms == null || _menuFruitTransforms.Length == 0) return;
            for (int i = 0; i < _menuFruitTransforms.Length; i++)
            {
                Transform ft = _menuFruitTransforms[i];
                if (ft == null) continue;
                float phase = i * 1.15f;
                float bounce = Mathf.Abs(Mathf.Sin(_menuAnimTime * 2.4f + phase)) * 0.085f;
                float wobble = Mathf.Sin(_menuAnimTime * 1.9f + phase * 1.4f) * 6.5f;
                ft.localPosition = _menuFruitBaseLocalPos[i] + new Vector3(0f, bounce, 0f);
                ft.localRotation = Quaternion.Euler(0f, 0f, _menuFruitBaseRotZ[i] + wobble);
            }
        }

        private void RestoreDefaultBasketSprite()
        {
            _lastSpinFrameIndex = -1;
            if (_frontRenderer != null)
            {
                Sprite target = defaultBasketSprite != null ? defaultBasketSprite : _baseFrontSprite;
                if (target != null)
                {
                    _frontRenderer.sprite = target;
                }
            }
        }

        public void SetMenuShowcaseMode(bool active)
        {
            _menuShowcaseActive = active;
            if (active)
            {
                _transitionOverrideActive = false;
                _currentTilt = 0f;
                _scaleOffset = Vector2.zero;
                _scaleVelocity = Vector2.zero;
                _recoilY = 0f;
                _recoilVelocity = 0f;
                _shudderTimer = 0f;
                _sellGlowIntensity = 0f;
                _morphScaleMult = Vector2.one;
                _morphFlashAmount = 0f;
                _invulnerabilityBlink = false;
                _menuWeavePhase = 0f;
                _menuAnimTime = 0f;
                _lastSpinFrameIndex = -1;

                if (visualRoot != null)
                {
                    visualRoot.localPosition = _baseLocalPos;
                    visualRoot.localScale = new Vector3(
                        _baseLocalScale.x * menuShowcaseScale,
                        _baseLocalScale.y * menuShowcaseScale,
                        _baseLocalScale.z
                    );
                    visualRoot.localRotation = Quaternion.Euler(0f, 0f, menuTiltAngleDegrees);
                }

                ApplyMenuSpinFrame();
                if (menuFruitsContainer != null) menuFruitsContainer.SetActive(true);

                if (_frontRenderer != null)
                {
                    _frontRenderer.enabled = true;
                    Color c = _baseFrontColor;
                    c.a = menuShowcaseFrontAlpha;
                    _frontRenderer.color = c;
                }
                if (_backRenderer != null)
                {
                    _backRenderer.enabled = true;
                    Color bc = _backRenderer.color;
                    bc.a = 1f;
                    _backRenderer.color = bc;
                }
            }
            else
            {
                if (menuFruitsContainer != null) menuFruitsContainer.SetActive(false);
                RestoreDefaultBasketSprite();
            }
        }

        public void SetTransitionOverride(bool active)
        {
            _transitionOverrideActive = active;
            if (active)
            {
                _menuShowcaseActive = false;
                if (menuFruitsContainer != null) menuFruitsContainer.SetActive(false);
                _sellGlowIntensity = 0f;
                _shudderTimer = 0f;
                _currentTilt = 0f;
                RestoreDefaultBasketSprite();
                if (visualRoot != null)
                {
                    visualRoot.localPosition = _baseLocalPos;
                }
            }
        }

        public void SetTransitionVisualState(float zAngleDegrees, float scaleMult, float frontAlpha)
        {
            if (visualRoot != null)
            {
                visualRoot.localRotation = Quaternion.Euler(0f, 0f, zAngleDegrees);
                visualRoot.localScale = new Vector3(
                    _baseLocalScale.x * scaleMult,
                    _baseLocalScale.y * scaleMult,
                    _baseLocalScale.z
                );
                visualRoot.localPosition = _baseLocalPos;
            }
            if (_frontRenderer != null)
            {
                Color c = _baseFrontColor;
                c.a = frontAlpha;
                _frontRenderer.color = c;
            }
            if (_backRenderer != null)
            {
                Color bc = _backRenderer.color;
                bc.a = 1f;
                _backRenderer.color = bc;
            }
        }

        public void ResetVisualJuiceState()
        {
            _currentTilt = 0f;
            _scaleOffset = Vector2.zero;
            _scaleVelocity = Vector2.zero;
            _recoilY = 0f;
            _recoilVelocity = 0f;
            _shudderTimer = 0f;
            _sellGlowIntensity = 0f;
            _menuWeavePhase = 0f;
            _menuAnimTime = 0f;
            RestoreDefaultBasketSprite();

            if (visualRoot != null)
            {
                visualRoot.localRotation = Quaternion.identity;
                visualRoot.localScale = new Vector3(
                    _baseLocalScale.x * _eventWidthScale * _morphScaleMult.x,
                    _baseLocalScale.y * _morphScaleMult.y,
                    _baseLocalScale.z
                );
                visualRoot.localPosition = _baseLocalPos;
            }

            if (_frontRenderer != null)
            {
                _frontRenderer.color = _baseFrontColor;
            }
            if (_backRenderer != null)
            {
                Color bc = _backRenderer.color;
                bc.a = 1f;
                _backRenderer.color = bc;
            }
        }

        public void SetEventWidthScale(float widthScale)
        {
            _eventWidthScale = Mathf.Clamp(widthScale, 0.6f, 2.2f);
        }

        public void SetMorphOverride(Vector2 scaleMult, Color flashColor, float flashAmount)
        {
            _morphScaleMult = scaleMult;
            _morphFlashColor = flashColor;
            _morphFlashAmount = Mathf.Clamp01(flashAmount);
        }

        public void ClearMorphOverride()
        {
            _morphScaleMult = Vector2.one;
            _morphFlashAmount = 0f;
        }

        public void SetInvulnerabilityBlink(bool active)
        {
            _invulnerabilityBlink = active;
            if (!active && _backRenderer != null)
            {
                Color bc = _backRenderer.color;
                bc.a = 1f;
                _backRenderer.color = bc;
            }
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
