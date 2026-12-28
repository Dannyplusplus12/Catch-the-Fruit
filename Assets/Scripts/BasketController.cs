using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace CatchTheFruit
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class BasketController : MonoBehaviour
    {
        [Header("Movement Bounds")]
        [SerializeField] private float minX = -2.05f;
        [SerializeField] private float maxX = 2.05f;
        [SerializeField] private float basketY = -3.3f;
        [SerializeField] private float baseBasketHalfWidth = 0.96f;

        [Header("SmoothDamp Feel")]
        [SerializeField] private float smoothTime = 0.055f;
        [SerializeField] private float maxMoveSpeed = 28f;
        [SerializeField] private float keyboardMoveSpeed = 7.5f;

        [Header("Mobile Landscape Balance")]
        [Tooltip("Maximum horizontal basket bound in landscape so ultra-wide phones remain comfortable for one-thumb play.")]
        [SerializeField] private float landscapeMaxHalfWidth = 5.8f;
        [SerializeField] private float landscapeSmoothTimeMultiplier = 0.85f;
        [SerializeField] private float landscapeSpeedMultiplier = 1.35f;
        [Tooltip("Drag sensitivity for relative touch/pointer movement in landscape mode (2 = basket moves 2x finger delta, tuned for right-thumb play).")]
        [Range(1f, 3.5f)]
        [SerializeField] private float landscapeDragSensitivity = 2.0f;

        [Header("References")]
        [SerializeField] private Camera mainCamera;
        [SerializeField] private BasketScoringZone scoringZone;

        private Rigidbody2D _rb;
        private BasketJuice _basketJuice;
        private BoxCollider2D _bottomFloorCollider;
        private Transform _leftWallTransform;
        private Transform _rightWallTransform;
        private BoxCollider2D _scoringZoneBox;
        private Collider2D[] _allColliders;

        private Vector2 _baseBottomFloorSize = new Vector2(1.42f, 0.16f);
        private float _baseSideWallAbsX = 0.79f;
        private Vector2 _baseScoringZoneSize = new Vector2(1.40f, 0.88f);

        private float _targetX;
        private float _smoothVel;
        private float _prevX;
        private float _prevHorizVel;
        private bool _isDragging;
        private float _dragStartPointerWorldX;
        private float _dragStartBasketX;

        public float BasketY => basketY;
        public Vector2 GameplayStartPosition => new Vector2(0f, basketY);
        public float CurrentWidthMultiplier { get; private set; } = 1f;
        public float HorizontalVelocity { get; private set; }
        public float HorizontalAcceleration { get; private set; }
        public BasketScoringZone ScoringZone => scoringZone;
        public BasketJuice Juice => _basketJuice;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _rb.bodyType = RigidbodyType2D.Kinematic;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            if (mainCamera == null) mainCamera = Camera.main;
            if (scoringZone == null) scoringZone = GetComponentInChildren<BasketScoringZone>();
            _basketJuice = GetComponent<BasketJuice>();
            _allColliders = GetComponentsInChildren<Collider2D>(true);

            CacheColliderGeometry();

            _targetX = transform.position.x;
            _prevX = transform.position.x;
        }

        private void CacheColliderGeometry()
        {
            Transform walls = transform.Find("Walls");
            if (walls != null)
            {
                Transform bottom = walls.Find("BottomFloor");
                if (bottom != null)
                {
                    _bottomFloorCollider = bottom.GetComponent<BoxCollider2D>();
                    if (_bottomFloorCollider != null) _baseBottomFloorSize = _bottomFloorCollider.size;
                }

                _leftWallTransform = walls.Find("LeftWall");
                _rightWallTransform = walls.Find("RightWall");
                if (_leftWallTransform != null)
                {
                    _baseSideWallAbsX = Mathf.Abs(_leftWallTransform.localPosition.x);
                }
            }

            if (scoringZone != null)
            {
                _scoringZoneBox = scoringZone.GetComponent<BoxCollider2D>();
                if (_scoringZoneBox != null) _baseScoringZoneSize = _scoringZoneBox.size;
            }
        }

        /// <summary>
        /// Cleanly widens or restores basket colliders, visual width, and movement bounds
        /// without non-uniformly shearing rotated side wall BoxCollider2Ds.
        /// </summary>
        public void SetWidthMultiplier(float widthMultiplier)
        {
            CurrentWidthMultiplier = Mathf.Clamp(widthMultiplier, 0.6f, 2.2f);

            if (_bottomFloorCollider != null)
            {
                _bottomFloorCollider.size = new Vector2(_baseBottomFloorSize.x * CurrentWidthMultiplier, _baseBottomFloorSize.y);
            }
            if (_leftWallTransform != null)
            {
                Vector3 lp = _leftWallTransform.localPosition;
                lp.x = -_baseSideWallAbsX * CurrentWidthMultiplier;
                _leftWallTransform.localPosition = lp;
            }
            if (_rightWallTransform != null)
            {
                Vector3 rp = _rightWallTransform.localPosition;
                rp.x = _baseSideWallAbsX * CurrentWidthMultiplier;
                _rightWallTransform.localPosition = rp;
            }
            if (_scoringZoneBox != null)
            {
                _scoringZoneBox.size = new Vector2(_baseScoringZoneSize.x * CurrentWidthMultiplier, _baseScoringZoneSize.y);
            }
            if (_basketJuice != null)
            {
                _basketJuice.SetEventWidthScale(CurrentWidthMultiplier);
            }

            // Immediately re-clamp target and current position so widened basket stays inside ScreenBoundaryWalls
            GetEffectiveHorizontalBounds(out float effMinX, out float effMaxX);
            _targetX = Mathf.Clamp(_targetX, effMinX, effMaxX);
            if (_rb != null)
            {
                float clampedX = Mathf.Clamp(_rb.position.x, effMinX, effMaxX);
                if (!Mathf.Approximately(clampedX, _rb.position.x))
                {
                    _rb.position = new Vector2(clampedX, basketY);
                    transform.position = new Vector3(clampedX, basketY, transform.position.z);
                    _prevX = clampedX;
                }
            }
        }

        public void GetEffectiveHorizontalBounds(out float effMinX, out float effMaxX)
        {
            float halfW = baseBasketHalfWidth * CurrentWidthMultiplier;
            float wallHalf = ScreenWallBounds.Instance != null
                ? ScreenWallBounds.Instance.InnerBounceHalfWidth - 0.04f
                : (mainCamera != null ? mainCamera.orthographicSize * mainCamera.aspect : 2.8125f);

            float dynamicLimit = Mathf.Max(0.20f, wallHalf - halfW);
            bool isLandscape = mainCamera != null ? mainCamera.aspect >= 1.0f : Screen.width >= Screen.height;
            if (isLandscape)
            {
                float balancedLimit = Mathf.Min(dynamicLimit, landscapeMaxHalfWidth);
                effMinX = -balancedLimit;
                effMaxX = balancedLimit;
            }
            else
            {
                effMinX = Mathf.Max(minX, -dynamicLimit);
                effMaxX = Mathf.Min(maxX, dynamicLimit);
            }

            if (effMinX > effMaxX)
            {
                effMinX = 0f;
                effMaxX = 0f;
            }
        }

        public void SetCollidersEnabled(bool enabled)
        {
            if (_allColliders == null || _allColliders.Length == 0)
            {
                _allColliders = GetComponentsInChildren<Collider2D>(true);
            }
            for (int i = 0; i < _allColliders.Length; i++)
            {
                if (_allColliders[i] != null)
                    _allColliders[i].enabled = enabled;
            }
        }

        public void EnterMenuShowcase(Vector3 worldPosition)
        {
            SetWidthMultiplier(1f);

            _targetX = 0f;
            _smoothVel = 0f;
            HorizontalVelocity = 0f;
            HorizontalAcceleration = 0f;
            _prevHorizVel = 0f;
            _prevX = worldPosition.x;
            _isDragging = false;

            SetCollidersEnabled(false);

            Vector3 target = new Vector3(worldPosition.x, worldPosition.y, 0f);
            transform.position = target;
            if (_rb != null)
            {
                _rb.position = new Vector2(target.x, target.y);
                _rb.linearVelocity = Vector2.zero;
            }

            if (scoringZone != null)
            {
                scoringZone.ClearTrackedFruits();
            }

            if (_basketJuice != null)
            {
                _basketJuice.SetInvulnerabilityBlink(false);
                _basketJuice.ClearMorphOverride();
                _basketJuice.SetRenderersVisible(true);
                _basketJuice.SetMenuShowcaseMode(true);
            }
        }

        public void UpdateMenuShowcasePosition(Vector3 worldPosition)
        {
            Vector3 target = new Vector3(worldPosition.x, worldPosition.y, 0f);
            transform.position = target;
            if (_rb != null)
            {
                _rb.position = new Vector2(target.x, target.y);
                _rb.linearVelocity = Vector2.zero;
            }
            _prevX = target.x;
        }

        public void BeginStartTransition()
        {
            SetCollidersEnabled(false);
            _isDragging = false;
            _smoothVel = 0f;
            HorizontalVelocity = 0f;
            HorizontalAcceleration = 0f;
            _prevHorizVel = 0f;

            if (_basketJuice != null)
            {
                _basketJuice.SetMenuShowcaseMode(false);
                _basketJuice.SetTransitionOverride(true);
            }
        }

        public void SetTransitionPosition(Vector2 worldPos)
        {
            transform.position = new Vector3(worldPos.x, worldPos.y, 0f);
            if (_rb != null)
            {
                _rb.position = worldPos;
                _rb.linearVelocity = Vector2.zero;
            }
            _prevX = worldPos.x;
        }

        public void CompleteStartTransition()
        {
            ResetBasket();
            SetCollidersEnabled(true);
            if (_basketJuice != null)
            {
                _basketJuice.SetTransitionOverride(false);
                _basketJuice.SetRenderersVisible(true);
                _basketJuice.ResetVisualJuiceState();
                _basketJuice.TriggerCatchImpulse(1.6f);
            }
        }

        public void ResetBasket()
        {
            SetWidthMultiplier(1f);

            _targetX = 0f;
            _smoothVel = 0f;
            HorizontalVelocity = 0f;
            HorizontalAcceleration = 0f;
            _prevHorizVel = 0f;
            _prevX = 0f;
            _isDragging = false;

            SetCollidersEnabled(true);

            Vector2 startPos = new Vector2(0f, basketY);
            transform.position = startPos;
            if (_rb != null)
            {
                _rb.position = startPos;
                _rb.linearVelocity = Vector2.zero;
            }

            if (scoringZone != null)
            {
                scoringZone.ClearTrackedFruits();
            }

            if (_basketJuice != null)
            {
                _basketJuice.SetMenuShowcaseMode(false);
                _basketJuice.SetTransitionOverride(false);
                _basketJuice.SetRenderersVisible(true);
                _basketJuice.SetInvulnerabilityBlink(false);
                _basketJuice.ClearMorphOverride();
                _basketJuice.ResetVisualJuiceState();
            }
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
            {
                _isDragging = false;
                return;
            }

            ReadPointerInput();
            ReadKeyboardFallback();
        }

        private void ReadPointerInput()
        {
            if (mainCamera == null) mainCamera = Camera.main;
            if (mainCamera == null) return;

            bool pressed = false;
            bool justPressed = false;
            Vector2 screenPos = Vector2.zero;
            int pointerId = -1;

            // Touch input takes precedence on mobile
            var touch = Touchscreen.current;
            if (touch != null && touch.primaryTouch.press.isPressed)
            {
                pressed = true;
                justPressed = touch.primaryTouch.press.wasPressedThisFrame;
                screenPos = touch.primaryTouch.position.ReadValue();
                pointerId = touch.primaryTouch.touchId.ReadValue();
            }
            else
            {
                var pointer = Pointer.current;
                if (pointer != null && pointer.press.isPressed)
                {
                    pressed = true;
                    justPressed = pointer.press.wasPressedThisFrame;
                    screenPos = pointer.position.ReadValue();
                }
            }

            if (justPressed)
            {
                // Avoid grabbing the basket when tapping Pause or other UI buttons
                if (IsPointerOverUI(pointerId))
                {
                    _isDragging = false;
                    return;
                }

                float startWorldX = mainCamera.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -mainCamera.transform.position.z)).x;
                _isDragging = true;
                _dragStartPointerWorldX = startWorldX;
                _dragStartBasketX = _rb != null ? _rb.position.x : transform.position.x;

                bool isLandscapeOnPress = mainCamera.aspect >= 1.0f;
                if (isLandscapeOnPress)
                {
                    // Treat the initial touch point as the anchor center so the basket doesn't snap on tap
                    _targetX = _dragStartBasketX;
                }
            }

            if (pressed && _isDragging)
            {
                Vector3 world = mainCamera.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -mainCamera.transform.position.z));
                GetEffectiveHorizontalBounds(out float effMinX, out float effMaxX);

                bool isLandscape = mainCamera.aspect >= 1.0f;
                if (isLandscape)
                {
                    float sensitivity = Mathf.Max(0.1f, landscapeDragSensitivity);
                    float desiredX = _dragStartBasketX + (world.x - _dragStartPointerWorldX) * sensitivity;
                    float clampedX = Mathf.Clamp(desiredX, effMinX, effMaxX);
                    if (!Mathf.Approximately(desiredX, clampedX))
                    {
                        // Shift anchor on boundary contact so reversing direction responds immediately without a dead zone
                        _dragStartPointerWorldX += (desiredX - clampedX) / sensitivity;
                    }
                    _targetX = clampedX;
                }
                else
                {
                    _targetX = Mathf.Clamp(world.x, effMinX, effMaxX);
                }
            }
            else if (!pressed)
            {
                _isDragging = false;
            }
        }

        private void ReadKeyboardFallback()
        {
            if (_isDragging) return;
            var kb = Keyboard.current;
            if (kb == null) return;

            float axis = 0f;
            if (kb.leftArrowKey.isPressed || kb.aKey.isPressed) axis -= 1f;
            if (kb.rightArrowKey.isPressed || kb.dKey.isPressed) axis += 1f;

            if (Mathf.Abs(axis) > 0.01f)
            {
                GetEffectiveHorizontalBounds(out float effMinX, out float effMaxX);
                _targetX = Mathf.Clamp(_targetX + axis * keyboardMoveSpeed * Time.deltaTime, effMinX, effMaxX);
            }
        }

        private static bool IsPointerOverUI(int touchId)
        {
            if (EventSystem.current == null) return false;
            return touchId >= 0
                ? EventSystem.current.IsPointerOverGameObject(touchId)
                : EventSystem.current.IsPointerOverGameObject();
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            if (dt <= 0f) return;

            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
            {
                HorizontalVelocity = Mathf.Lerp(HorizontalVelocity, 0f, dt * 12f);
                HorizontalAcceleration = 0f;
                return;
            }

            GetEffectiveHorizontalBounds(out float effMinX, out float effMaxX);
            _targetX = Mathf.Clamp(_targetX, effMinX, effMaxX);

            float currentX = _rb.position.x;
            bool isLandscape = mainCamera != null ? mainCamera.aspect >= 1.0f : Screen.width >= Screen.height;
            float effSmooth = isLandscape ? smoothTime * landscapeSmoothTimeMultiplier : smoothTime;
            float effMaxSpeed = isLandscape ? maxMoveSpeed * landscapeSpeedMultiplier : maxMoveSpeed;
            float nextX = Mathf.SmoothDamp(currentX, _targetX, ref _smoothVel, effSmooth, effMaxSpeed, dt);
            nextX = Mathf.Clamp(nextX, effMinX, effMaxX);

            // Move via Rigidbody2D.MovePosition so velocity & friction transfer physically to fruits inside
            _rb.MovePosition(new Vector2(nextX, basketY));

            float newHorizVel = (nextX - _prevX) / dt;
            HorizontalAcceleration = (newHorizVel - _prevHorizVel) / dt;
            HorizontalVelocity = newHorizVel;

            _prevX = nextX;
            _prevHorizVel = newHorizVel;
        }
    }
}
