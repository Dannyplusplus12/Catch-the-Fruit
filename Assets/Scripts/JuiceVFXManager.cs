using UnityEngine;

namespace CatchTheFruit
{
    public class JuiceVFXManager : MonoBehaviour
    {
        public static JuiceVFXManager Instance { get; private set; }

        [Header("Particle Systems")]
        [SerializeField] private ParticleSystem juiceSplashSystem;
        [SerializeField] private ParticleSystem bombExplosionSystem;

        [Header("Red Vignette Flash")]
        [SerializeField] private UnityEngine.UI.Image damageFlashOverlay;
        [SerializeField] private float flashPeakAlpha = 0.52f;
        [SerializeField] private float flashFadeSpeed = 2.8f;

        [Header("Pool Keys")]
        [SerializeField] private string floatingTextPoolKey = "FloatingText";

        private float _flashAlpha;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (damageFlashOverlay != null)
            {
                Color c = damageFlashOverlay.color;
                c.a = 0f;
                damageFlashOverlay.color = c;
            }
        }

        private void Update()
        {
            if (_flashAlpha > 0f && damageFlashOverlay != null)
            {
                _flashAlpha = Mathf.MoveTowards(_flashAlpha, 0f, Time.unscaledDeltaTime * flashFadeSpeed);
                Color c = damageFlashOverlay.color;
                c.a = _flashAlpha;
                damageFlashOverlay.color = c;
            }
        }

        public void SpawnJuiceSplash(Vector3 worldPos, Color fruitColor, int count = 14)
        {
            if (juiceSplashSystem == null) return;

            juiceSplashSystem.transform.position = worldPos;
            var main = juiceSplashSystem.main;
            Color brightTint = Color.Lerp(fruitColor, Color.white, 0.25f);
            main.startColor = new ParticleSystem.MinMaxGradient(fruitColor, brightTint);
            juiceSplashSystem.Emit(count);
        }

        public void SpawnBombExplosion(Vector3 worldPos)
        {
            if (bombExplosionSystem == null) return;

            bombExplosionSystem.transform.position = worldPos;
            bombExplosionSystem.Emit(32);
        }

        public void SpawnCoinSparkle(Vector3 worldPos, int count = 10)
        {
            if (juiceSplashSystem == null) return;

            juiceSplashSystem.transform.position = worldPos;
            var main = juiceSplashSystem.main;
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1.00f, 0.84f, 0.12f, 1f),
                new Color(1.00f, 0.99f, 0.72f, 1f)
            );
            juiceSplashSystem.Emit(count);
        }

        public void SpawnFloatingText(
            Vector3 worldPos,
            string text,
            Color color,
            float scale = 1f,
            bool useShimmer = false,
            Color? shimmerColor = null)
        {
            if (ObjectPooler.Instance == null) return;

            GameObject obj = ObjectPooler.Instance.Spawn(floatingTextPoolKey, worldPos, Quaternion.identity);
            if (obj == null) return;

            var popup = obj.GetComponent<FloatingTextPopup>();
            if (popup != null)
            {
                popup.Show(worldPos, text, color, scale, useShimmer, shimmerColor);
            }
        }

        public void TriggerRedFlash()
        {
            _flashAlpha = flashPeakAlpha;
            if (damageFlashOverlay != null)
            {
                Color c = damageFlashOverlay.color;
                c.a = _flashAlpha;
                damageFlashOverlay.color = c;
            }
        }
    }
}
