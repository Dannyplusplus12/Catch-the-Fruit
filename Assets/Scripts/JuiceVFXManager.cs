using System.Collections;
using UnityEngine;

namespace CatchTheFruit
{
    public class JuiceVFXManager : MonoBehaviour
    {
        public static JuiceVFXManager Instance { get; private set; }

        [Header("Particle Systems")]
        [SerializeField] private ParticleSystem juiceSplashSystem;
        [SerializeField] private ParticleSystem bombExplosionSystem;
        [SerializeField] private SpriteRenderer bombShockwaveRing;

        [Header("Screen Flash Overlay")]
        [SerializeField] private UnityEngine.UI.Image damageFlashOverlay;
        [SerializeField] private float flashPeakAlpha = 0.52f;
        [SerializeField] private float flashFadeSpeed = 2.8f;

        [Header("Pool Keys")]
        [SerializeField] private string floatingTextPoolKey = "FloatingText";

        private float _flashAlpha;
        private Color _defaultFlashColor = new Color(1f, 0.14f, 0.10f, 1f);
        private Coroutine _bombShockwaveRoutine;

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
                _defaultFlashColor = damageFlashOverlay.color;
                Color c = _defaultFlashColor;
                c.a = 0f;
                damageFlashOverlay.color = c;
            }

            if (bombShockwaveRing != null)
            {
                Color c = bombShockwaveRing.color;
                c.a = 0f;
                bombShockwaveRing.color = c;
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
            if (bombExplosionSystem != null)
            {
                bombExplosionSystem.transform.position = worldPos;
                bombExplosionSystem.Emit(46);
            }

            // Extra fiery ember sparks for punchier chaos
            if (juiceSplashSystem != null)
            {
                juiceSplashSystem.transform.position = worldPos;
                var main = juiceSplashSystem.main;
                main.startColor = new ParticleSystem.MinMaxGradient(
                    new Color(1.00f, 0.56f, 0.08f, 1f),
                    new Color(1.00f, 0.94f, 0.42f, 1f)
                );
                juiceSplashSystem.Emit(22);
            }
        }

        public void TriggerBombShockwave(Vector3 worldPos)
        {
            if (bombShockwaveRing == null) return;
            if (_bombShockwaveRoutine != null) StopCoroutine(_bombShockwaveRoutine);
            _bombShockwaveRoutine = StartCoroutine(BombShockwaveRoutine(worldPos));
        }

        private IEnumerator BombShockwaveRoutine(Vector3 origin)
        {
            bombShockwaveRing.transform.position = new Vector3(origin.x, origin.y, 0f);
            const float duration = 0.36f;
            float elapsed = 0f;

            Color hotCore = new Color(1.00f, 0.95f, 0.62f, 1f);
            Color fieryOrange = new Color(1.00f, 0.36f, 0.06f, 1f);

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - Mathf.Pow(1f - u, 3f);

                float scale = Mathf.Lerp(0.30f, 5.40f, eased);
                bombShockwaveRing.transform.localScale = Vector3.one * scale;

                Color c = Color.Lerp(hotCore, fieryOrange, Mathf.Clamp01(u * 1.45f));
                c.a = Mathf.Clamp01((1f - u) * (1f - u * 0.3f));
                bombShockwaveRing.color = c;

                yield return null;
            }

            Color done = fieryOrange;
            done.a = 0f;
            bombShockwaveRing.color = done;
            _bombShockwaveRoutine = null;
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

        public void SpawnHealBurst(Vector3 worldPos, int count = 22)
        {
            if (juiceSplashSystem == null) return;

            juiceSplashSystem.transform.position = worldPos;
            var main = juiceSplashSystem.main;
            // Pink + bright mint-green healing burst particles
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1.00f, 0.34f, 0.62f, 1f),
                new Color(0.28f, 0.98f, 0.56f, 1f)
            );
            juiceSplashSystem.Emit(count);
        }

        public void SpawnHeartSparkle(Vector3 worldPos, int count = 2)
        {
            if (juiceSplashSystem == null) return;

            juiceSplashSystem.transform.position = worldPos;
            var main = juiceSplashSystem.main;
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1.00f, 0.42f, 0.62f, 0.95f),
                new Color(1.00f, 0.92f, 0.46f, 0.95f)
            );
            juiceSplashSystem.Emit(count);
        }

        public void SpawnFeastSparkle(Vector3 worldPos, int count = 1)
        {
            if (juiceSplashSystem == null) return;

            juiceSplashSystem.transform.position = worldPos;
            var main = juiceSplashSystem.main;
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1.00f, 0.96f, 0.80f, 0.95f),
                new Color(1.00f, 0.42f, 0.62f, 0.95f)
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
            TriggerFlash(_defaultFlashColor, flashPeakAlpha);
        }

        public void TriggerFieryFlash()
        {
            TriggerFlash(new Color(1.00f, 0.40f, 0.08f, 1f), Mathf.Max(flashPeakAlpha, 0.46f));
        }

        private void TriggerFlash(Color color, float peakAlpha)
        {
            _flashAlpha = peakAlpha;
            if (damageFlashOverlay != null)
            {
                color.a = _flashAlpha;
                damageFlashOverlay.color = color;
            }
        }
    }
}
