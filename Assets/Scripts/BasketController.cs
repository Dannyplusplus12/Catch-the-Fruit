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
        [SerializeField] private float basketY = -3.55f;

        [Header("SmoothDamp Feel")]
        [SerializeField] private float smoothTime = 0.055f;
        [SerializeField] private float maxMoveSpeed = 28f;
        [SerializeField] private float keyboardMoveSpeed = 7.5f;

        [Header("References")]
        [SerializeField] private Camera mainCamera;
        [SerializeField] private BasketScoringZone scoringZone;

        private Rigidbody2D _rb;
        private float _targetX;
        private float _smoothVel;
        private float _prevX;
        private float _prevHorizVel;
        private bool _isDragging;

        public float HorizontalVelocity { get; private set; }
        public float HorizontalAcceleration { get; private set; }
        public BasketScoringZone ScoringZone => scoringZone;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _rb.bodyType = RigidbodyType2D.Kinematic;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            if (mainCamera == null) mainCamera = Camera.main;
            if (scoringZone == null) scoringZone = GetComponentInChildren<BasketScoringZone>();

            _targetX = transform.position.x;
            _prevX = transform.position.x;
        }

        public void ResetBasket()
        {
            _targetX = 0f;
            _smoothVel = 0f;
            HorizontalVelocity = 0f;
            HorizontalAcceleration = 0f;
            _prevHorizVel = 0f;
            _prevX = 0f;
            _isDragging = false;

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
                _isDragging = true;
            }

            if (pressed && _isDragging)
            {
                Vector3 world = mainCamera.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -mainCamera.transform.position.z));
                _targetX = Mathf.Clamp(world.x, minX, maxX);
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
                _targetX = Mathf.Clamp(_targetX + axis * keyboardMoveSpeed * Time.deltaTime, minX, maxX);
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

            float currentX = _rb.position.x;
            float nextX = Mathf.SmoothDamp(currentX, _targetX, ref _smoothVel, smoothTime, maxMoveSpeed, dt);
            nextX = Mathf.Clamp(nextX, minX, maxX);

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
