using UnityEngine;

namespace CatchTheFruit
{
    public class CameraShake : MonoBehaviour
    {
        public static CameraShake Instance { get; private set; }

        [SerializeField] private float frequency = 28f;
        [SerializeField] private float maxAngle = 2.2f;

        private Vector3 _basePosition;
        private float _shakeTimer;
        private float _shakeDuration;
        private float _shakeIntensity;
        private float _seedX;
        private float _seedY;
        private float _seedRot;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            _basePosition = transform.localPosition;
            _seedX = Random.Range(0f, 100f);
            _seedY = Random.Range(100f, 200f);
            _seedRot = Random.Range(200f, 300f);
        }

        public void Shake(float intensity, float duration)
        {
            if (intensity >= _shakeIntensity || _shakeTimer <= 0f)
            {
                _shakeIntensity = intensity;
                _shakeDuration = Mathf.Max(0.01f, duration);
                _shakeTimer = _shakeDuration;
            }
            else
            {
                _shakeTimer = Mathf.Max(_shakeTimer, duration * 0.7f);
            }
        }

        private void LateUpdate()
        {
            if (_shakeTimer > 0f)
            {
                _shakeTimer -= Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(_shakeTimer / _shakeDuration);
                float damper = progress * progress;
                float t = Time.unscaledTime * frequency;

                float offsetX = (Mathf.PerlinNoise(_seedX, t) * 2f - 1f) * _shakeIntensity * damper;
                float offsetY = (Mathf.PerlinNoise(_seedY, t) * 2f - 1f) * _shakeIntensity * damper;
                float angle = (Mathf.PerlinNoise(_seedRot, t) * 2f - 1f) * maxAngle * (_shakeIntensity * 3f) * damper;

                transform.localPosition = _basePosition + new Vector3(offsetX, offsetY, 0f);
                transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            }
            else
            {
                transform.localPosition = _basePosition;
                transform.localRotation = Quaternion.identity;
                _shakeIntensity = 0f;
            }
        }
    }
}
