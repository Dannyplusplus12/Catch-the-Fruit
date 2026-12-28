using UnityEngine;

namespace CatchTheFruit
{
    [ExecuteAlways]
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
        [Tooltip("Extra top padding in Canvas reference pixels below the device notch / status bar.")]
        [SerializeField] private float topPadding = 12f;

        [Tooltip("Optional extra bottom padding in Canvas reference pixels above home indicator.")]
        [SerializeField] private float bottomPadding = 0f;

        [Tooltip("Optional extra horizontal padding in Canvas reference pixels on left/right edges (helps side notches in landscape).")]
        [SerializeField] private float landscapeHorizontalPadding = 24f;

        private RectTransform _rectTransform;
        private Rect _lastSafeArea = Rect.zero;
        private Vector2Int _lastScreenSize = Vector2Int.zero;
        private ScreenOrientation _lastOrientation = ScreenOrientation.AutoRotation;

        private void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();
            ApplySafeArea(true);
        }

        private void OnEnable()
        {
            if (_rectTransform == null) _rectTransform = GetComponent<RectTransform>();
            ApplySafeArea(true);
        }

        private void Update()
        {
            if (HasScreenChanged())
            {
                ApplySafeArea(false);
            }
        }

        private bool HasScreenChanged()
        {
            return _lastSafeArea != Screen.safeArea
                || _lastScreenSize.x != Screen.width
                || _lastScreenSize.y != Screen.height
                || _lastOrientation != Screen.orientation;
        }

        public void ApplySafeArea(bool force)
        {
            if (_rectTransform == null) _rectTransform = GetComponent<RectTransform>();
            if (_rectTransform == null) return;

            int screenW = Screen.width;
            int screenH = Screen.height;
            if (screenW <= 0 || screenH <= 0) return;

            Rect safeArea = Screen.safeArea;
            if (!force && safeArea == _lastSafeArea && screenW == _lastScreenSize.x && screenH == _lastScreenSize.y)
                return;

            _lastSafeArea = safeArea;
            _lastScreenSize = new Vector2Int(screenW, screenH);
            _lastOrientation = Screen.orientation;

            Vector2 anchorMin = safeArea.position;
            Vector2 anchorMax = safeArea.position + safeArea.size;

            anchorMin.x = Mathf.Clamp01(anchorMin.x / screenW);
            anchorMin.y = Mathf.Clamp01(anchorMin.y / screenH);
            anchorMax.x = Mathf.Clamp01(anchorMax.x / screenW);
            anchorMax.y = Mathf.Clamp01(anchorMax.y / screenH);

            bool isLandscape = screenW >= screenH;
            float sidePad = isLandscape ? landscapeHorizontalPadding : 0f;

            _rectTransform.anchorMin = anchorMin;
            _rectTransform.anchorMax = anchorMax;
            _rectTransform.offsetMin = new Vector2(sidePad, bottomPadding);
            _rectTransform.offsetMax = new Vector2(-sidePad, -topPadding);
        }
    }
}
