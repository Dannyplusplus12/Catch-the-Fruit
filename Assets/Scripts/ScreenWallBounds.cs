using UnityEngine;

namespace CatchTheFruit
{
    /// <summary>
    /// Automatically positions tall invisible left/right bounce walls just outside
    /// Camera.main's orthographic horizontal edges so falling fruits, bombs, and hearts
    /// kiss the screen edge and ricochet back into play on any mobile aspect ratio.
    /// </summary>
    public class ScreenWallBounds : MonoBehaviour
    {
        public static ScreenWallBounds Instance { get; private set; }

        [Header("Camera & Wall References")]
        [SerializeField] private Camera targetCamera;
        [SerializeField] private BoxCollider2D leftWall;
        [SerializeField] private BoxCollider2D rightWall;
        [SerializeField] private PhysicsMaterial2D wallBounceMaterial;

        [Header("Wall Geometry")]
        [Tooltip("Offset outside the visible screen edge in world units (~0.15 lets fruits kiss the edge before bouncing).")]
        [SerializeField] private float edgeOffset = 0.15f;
        [SerializeField] private float wallThickness = 1.0f;
        [SerializeField] private float extraVerticalHeight = 12.0f;

        [Header("Layer Names")]
        [SerializeField] private string basketLayerName = "Basket";
        [SerializeField] private string wallsLayerName = "ScreenWalls";

        private float _lastAspect = -1f;
        private float _lastOrthoSize = -1f;
        private int _lastScreenW = -1;
        private int _lastScreenH = -1;
        private bool _zoomFrozen;

        public float VisibleHalfWidth { get; private set; } = 2.8125f;
        public float InnerBounceHalfWidth => VisibleHalfWidth + edgeOffset;

        public void SetZoomFreeze(bool frozen)
        {
            _zoomFrozen = frozen;
        }

        private void Awake()
        {
            Instance = this;
            ConfigureLayerIgnores();
            EnsureWallsExist();
            ApplyBounceMaterial();
            UpdateWallBounds(true);
        }

        private void Start()
        {
            UpdateWallBounds(true);
        }

        private void Update()
        {
            if (_zoomFrozen) return;
            if (targetCamera == null) targetCamera = Camera.main;
            if (targetCamera == null) return;

            if (!Mathf.Approximately(targetCamera.aspect, _lastAspect) ||
                !Mathf.Approximately(targetCamera.orthographicSize, _lastOrthoSize) ||
                Screen.width != _lastScreenW ||
                Screen.height != _lastScreenH)
            {
                UpdateWallBounds(false);
            }
        }

        public void ConfigureLayerIgnores()
        {
            int basketLayer = LayerMask.NameToLayer(basketLayerName);
            int wallsLayer = LayerMask.NameToLayer(wallsLayerName);

            if (basketLayer >= 0 && wallsLayer >= 0)
            {
                Physics2D.IgnoreLayerCollision(basketLayer, wallsLayer, true);
            }

            if (wallsLayer >= 0)
            {
                gameObject.layer = wallsLayer;
                if (leftWall != null) leftWall.gameObject.layer = wallsLayer;
                if (rightWall != null) rightWall.gameObject.layer = wallsLayer;
            }
        }

        private void EnsureWallsExist()
        {
            int wallsLayer = LayerMask.NameToLayer(wallsLayerName);

            if (leftWall == null)
            {
                Transform existing = transform.Find("LeftWall");
                GameObject go = existing != null ? existing.gameObject : new GameObject("LeftWall");
                go.transform.SetParent(transform, false);
                if (wallsLayer >= 0) go.layer = wallsLayer;
                leftWall = go.GetComponent<BoxCollider2D>();
                if (leftWall == null) leftWall = go.AddComponent<BoxCollider2D>();
            }

            if (rightWall == null)
            {
                Transform existing = transform.Find("RightWall");
                GameObject go = existing != null ? existing.gameObject : new GameObject("RightWall");
                go.transform.SetParent(transform, false);
                if (wallsLayer >= 0) go.layer = wallsLayer;
                rightWall = go.GetComponent<BoxCollider2D>();
                if (rightWall == null) rightWall = go.AddComponent<BoxCollider2D>();
            }
        }

        private void ApplyBounceMaterial()
        {
            if (wallBounceMaterial == null)
            {
                wallBounceMaterial = new PhysicsMaterial2D("WallBounceMat_Runtime")
                {
                    friction = 0.05f,
                    bounciness = 0.65f
                };
            }

            if (leftWall != null)
            {
                leftWall.isTrigger = false;
                leftWall.sharedMaterial = wallBounceMaterial;
            }

            if (rightWall != null)
            {
                rightWall.isTrigger = false;
                rightWall.sharedMaterial = wallBounceMaterial;
            }
        }

        public void UpdateWallBounds(bool force)
        {
            if (targetCamera == null) targetCamera = Camera.main;
            if (targetCamera == null) return;

            float aspect = targetCamera.aspect;
            float orthoSize = targetCamera.orthographicSize;

            if (!force &&
                Mathf.Approximately(aspect, _lastAspect) &&
                Mathf.Approximately(orthoSize, _lastOrthoSize) &&
                Screen.width == _lastScreenW &&
                Screen.height == _lastScreenH)
            {
                return;
            }

            _lastAspect = aspect;
            _lastOrthoSize = orthoSize;
            _lastScreenW = Screen.width;
            _lastScreenH = Screen.height;

            VisibleHalfWidth = orthoSize * aspect;
            float camCenterX = targetCamera.transform.position.x;
            float camCenterY = targetCamera.transform.position.y;
            float wallHeight = orthoSize * 2f + extraVerticalHeight;
            float wallCenterOffsetX = VisibleHalfWidth + edgeOffset + (wallThickness * 0.5f);

            if (leftWall != null)
            {
                leftWall.transform.position = new Vector3(camCenterX - wallCenterOffsetX, camCenterY + 1.5f, 0f);
                leftWall.size = new Vector2(wallThickness, wallHeight);
            }

            if (rightWall != null)
            {
                rightWall.transform.position = new Vector3(camCenterX + wallCenterOffsetX, camCenterY + 1.5f, 0f);
                rightWall.size = new Vector2(wallThickness, wallHeight);
            }
        }
    }
}
