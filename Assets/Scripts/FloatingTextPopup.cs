using TMPro;
using UnityEngine;

namespace CatchTheFruit
{
    [RequireComponent(typeof(TMPro.TextMeshPro))]
    public class FloatingTextPopup : MonoBehaviour
    {
        [SerializeField] private string poolKey = "FloatingText";
        [SerializeField] private float baseLifetime = 0.92f;
        [SerializeField] private float floatDistance = 1.45f;

        private TMPro.TextMeshPro _tmp;
        private Vector3 _startPos;
        private Color _baseColor;
        private Color _shimmerColor;
        private bool _useShimmer;
        private float _baseScale;
        private float _lifetime;
        private float _startAngle;
        private float _elapsed;
        private bool _active;

        private void Awake()
        {
            _tmp = GetComponent<TMPro.TextMeshPro>();
        }

        public void Show(
            Vector3 worldPos,
            string message,
            Color color,
            float scale = 1f,
            bool useShimmer = false,
            Color? shimmerColor = null)
        {
            if (_tmp == null) _tmp = GetComponent<TMPro.TextMeshPro>();

            _startPos = worldPos;
            _baseColor = color;
            _useShimmer = useShimmer;
            _shimmerColor = shimmerColor ?? Color.white;
            _baseScale = scale;
            _lifetime = scale >= 1.35f ? baseLifetime * 1.25f : baseLifetime;
            _startAngle = Random.Range(-9f, 9f);
            _elapsed = 0f;
            _active = true;

            transform.position = worldPos;
            transform.localScale = Vector3.one * (scale * 0.35f);
            transform.localRotation = Quaternion.Euler(0f, 0f, _startAngle);

            _tmp.text = message;
            _tmp.color = color;
        }

        private void Update()
        {
            if (!_active) return;

            _elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_elapsed / Mathf.Max(0.05f, _lifetime));

            // Ease-out upward float
            float easeOut = 1f - Mathf.Pow(1f - t, 3f);
            transform.position = _startPos + new Vector3(0f, floatDistance * easeOut, 0f);

            // Elastic punch-in overshoot scale curve
            float scaleMult;
            if (t < 0.18f)
            {
                float p = t / 0.18f;
                scaleMult = Mathf.Lerp(0.35f, 1.36f, 1f - Mathf.Pow(1f - p, 2f));
            }
            else if (t < 0.34f)
            {
                float p = (t - 0.18f) / 0.16f;
                scaleMult = Mathf.Lerp(1.36f, 0.96f, p);
            }
            else if (t < 0.46f)
            {
                float p = (t - 0.34f) / 0.12f;
                scaleMult = Mathf.Lerp(0.96f, 1.04f, p);
            }
            else
            {
                scaleMult = Mathf.Lerp(1.04f, 0.90f, (t - 0.46f) / 0.54f);
            }
            transform.localScale = Vector3.one * (_baseScale * scaleMult);

            // Settle playful tilt back toward upright
            float angle = Mathf.Lerp(_startAngle, 0f, Mathf.Clamp01(t * 2.5f));
            transform.localRotation = Quaternion.Euler(0f, 0f, angle);

            // Optional dopamine shimmer for big/jackpot cash-outs
            Color c = _useShimmer
                ? Color.Lerp(_baseColor, _shimmerColor, Mathf.PingPong(_elapsed * 11f, 1f))
                : _baseColor;

            float alpha = t < 0.62f ? 1f : Mathf.Lerp(1f, 0f, (t - 0.62f) / 0.38f);
            c.a = alpha;
            _tmp.color = c;

            if (t >= 1f)
            {
                _active = false;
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
}
