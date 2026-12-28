using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatchTheFruit
{
    /// <summary>
    /// Orchestrates juicy Normal <-> Event transitions:
    /// - Two-layer Background crossfade (0.65s) + cloud theme tinting
    /// - Full-screen color shockwave ring + confetti/spark particle burst
    /// - Camera orthographic zoom punch (5.0 -> 4.75 -> 5.0)
    /// - Basket squash-flash-swap-spring morph animation
    /// - Stylized arcade Event Banner slide-in + pulsing "ACTIVE UNTIL SELL" HUD pill
    /// </summary>
    public class EventTransitionController : MonoBehaviour
    {
        [Header("Background Crossfade Renderers")]
        [SerializeField] private SpriteRenderer baseBgRenderer;
        [SerializeField] private SpriteRenderer overlayBgRenderer;
        [SerializeField] private Sprite normalBgSprite;
        [SerializeField] private Sprite magnetBgSprite;
        [SerializeField] private Sprite frenzyBgSprite;
        [SerializeField] private Sprite miniBgSprite;
        [SerializeField] private Sprite goldBgSprite;
        [SerializeField] private Sprite feastBgSprite;
        [SerializeField] private Transform cloudsRoot;
        [SerializeField] private float bgCrossfadeDuration = 0.65f;

        [Header("Basket Morph Renderers & Sprites")]
        [SerializeField] private BasketController basketController;
        [SerializeField] private BasketJuice basketJuice;
        [SerializeField] private SpriteRenderer basketFrontRenderer;
        [SerializeField] private SpriteRenderer basketBackRenderer;
        [SerializeField] private Sprite normalBasketSprite;
        [SerializeField] private Sprite magnetBasketSprite;
        [SerializeField] private Sprite frenzyBasketSprite;
        [SerializeField] private Sprite miniBasketSprite;
        [SerializeField] private Sprite goldBasketSprite;
        [SerializeField] private Sprite feastBasketSprite;
        [SerializeField] private Sprite normalBasketBackSprite;
        [SerializeField] private Sprite magnetBasketBackSprite;
        [SerializeField] private Sprite frenzyBasketBackSprite;
        [SerializeField] private Sprite miniBasketBackSprite;
        [SerializeField] private Sprite goldBasketBackSprite;
        [SerializeField] private Sprite feastBasketBackSprite;

        [Header("Shockwave, Confetti & Camera Punch")]
        [SerializeField] private Camera mainCamera;
        [SerializeField] private float baseCameraOrthoSize = 5.0f;
        [SerializeField] private float zoomPunchOrthoSize = 4.75f;
        [SerializeField] private SpriteRenderer shockwaveRingRenderer;
        [SerializeField] private ParticleSystem eventConfettiSystem;

        [Header("Event Banner & Timer HUD Pill")]
        [SerializeField] private RectTransform eventBannerRoot;
        [SerializeField] private Image eventBannerBg;
        [SerializeField] private TMP_Text eventBannerTitleText;
        [SerializeField] private TMP_Text eventBannerSubText;
        [SerializeField] private GameObject activeEventPillRoot;
        [SerializeField] private Image activeEventPillBg;
        [SerializeField] private TMP_Text activeEventPillText;
        [SerializeField] private RectTransform activeEventTimerFillRect;
        [SerializeField] private Image activeEventTimerFillImage;

        private Coroutine _bgRoutine;
        private Coroutine _basketMorphRoutine;
        private Coroutine _shockwaveRoutine;
        private Coroutine _cameraZoomRoutine;
        private Coroutine _bannerRoutine;

        private SpriteRenderer[] _cloudRenderers;
        private float[] _cloudBaseAlphas;
        private Vector3 _overlayBaseScale = new Vector3(1.30f, 1.04f, 1f);
        private Color _normalBackTint = Color.white;
        private Color _defaultBannerSubColor = new Color(1.00f, 0.87f, 0.25f, 1f);
        private bool _hasDefaultBannerSubColor;
        private bool _isEventPillActive;
        private EventType _currentPillEventType = EventType.None;
        private Color _currentPillAccent = Color.white;

        public void SetOverlayBaseScale(Vector3 scale)
        {
            _overlayBaseScale = scale;
            if (overlayBgRenderer != null && overlayBgRenderer.color.a <= 0.01f)
            {
                overlayBgRenderer.transform.localScale = scale;
            }
        }

        private void Awake()
        {
            if (mainCamera == null) mainCamera = Camera.main;
            if (overlayBgRenderer != null)
            {
                _overlayBaseScale = overlayBgRenderer.transform.localScale;
                Color c = overlayBgRenderer.color;
                c.a = 0f;
                overlayBgRenderer.color = c;
            }

            if (shockwaveRingRenderer != null)
            {
                Color c = shockwaveRingRenderer.color;
                c.a = 0f;
                shockwaveRingRenderer.color = c;
            }

            if (basketBackRenderer != null)
            {
                if (normalBasketBackSprite == null) normalBasketBackSprite = basketBackRenderer.sprite;
                _normalBackTint = basketBackRenderer.color;
            }

            if (eventBannerSubText != null)
            {
                _defaultBannerSubColor = eventBannerSubText.color;
                _hasDefaultBannerSubColor = true;
            }

            if (cloudsRoot != null)
            {
                _cloudRenderers = cloudsRoot.GetComponentsInChildren<SpriteRenderer>(true);
                _cloudBaseAlphas = new float[_cloudRenderers.Length];
                for (int i = 0; i < _cloudRenderers.Length; i++)
                {
                    _cloudBaseAlphas[i] = _cloudRenderers[i].color.a;
                }
            }

            if (eventBannerRoot != null) eventBannerRoot.gameObject.SetActive(false);
            if (activeEventPillRoot != null)
            {
                EnsureTimerBarChild();
                activeEventPillRoot.SetActive(false);
            }
        }

        private void EnsureTimerBarChild()
        {
            if (activeEventPillRoot == null || activeEventTimerFillRect != null) return;

            Transform existing = activeEventPillRoot.transform.Find("EventTimerBarTrack");
            if (existing != null)
            {
                Transform fill = existing.Find("Fill");
                if (fill != null)
                {
                    activeEventTimerFillRect = fill.GetComponent<RectTransform>();
                    activeEventTimerFillImage = fill.GetComponent<Image>();
                    return;
                }
            }

            // Build a sleek, minimal thin progress track along the bottom edge of the top pill HUD
            // (never covers the basket mouth or gets blocked by player thumbs)
            GameObject trackGo = new GameObject("EventTimerBarTrack", typeof(RectTransform), typeof(Image));
            trackGo.transform.SetParent(activeEventPillRoot.transform, false);
            RectTransform trackRt = trackGo.GetComponent<RectTransform>();
            trackRt.anchorMin = new Vector2(0.06f, 0f);
            trackRt.anchorMax = new Vector2(0.94f, 0f);
            trackRt.pivot = new Vector2(0.5f, 0f);
            trackRt.anchoredPosition = new Vector2(0f, 4f);
            trackRt.sizeDelta = new Vector2(0f, 8f);
            Image trackImg = trackGo.GetComponent<Image>();
            trackImg.color = new Color(0f, 0f, 0f, 0.45f);
            trackImg.raycastTarget = false;

            GameObject fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(trackGo.transform, false);
            activeEventTimerFillRect = fillGo.GetComponent<RectTransform>();
            activeEventTimerFillRect.anchorMin = new Vector2(0f, 0f);
            activeEventTimerFillRect.anchorMax = new Vector2(1f, 1f);
            activeEventTimerFillRect.offsetMin = Vector2.zero;
            activeEventTimerFillRect.offsetMax = Vector2.zero;
            activeEventTimerFillImage = fillGo.GetComponent<Image>();
            activeEventTimerFillImage.color = Color.white;
            activeEventTimerFillImage.raycastTarget = false;

            if (activeEventPillText != null)
            {
                activeEventPillText.rectTransform.offsetMin = new Vector2(8f, 10f);
                activeEventPillText.rectTransform.offsetMax = new Vector2(-8f, 0f);
            }
        }

        private void Update()
        {
            if (!_isEventPillActive || activeEventPillRoot == null || !activeEventPillRoot.activeSelf)
                return;

            var em = EventManager.Instance;
            if (em != null && em.IsEventActive)
            {
                float rem = em.ActiveEventTimeRemaining;
                float norm = em.ActiveEventNormalizedRemaining;

                if (activeEventTimerFillRect != null)
                {
                    activeEventTimerFillRect.anchorMax = new Vector2(norm, 1f);
                }

                if (activeEventTimerFillImage != null)
                {
                    Color fillCol = Color.Lerp(_currentPillAccent, Color.white, 0.25f);
                    if (rem <= 1.25f)
                    {
                        float warn = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 22f);
                        fillCol = Color.Lerp(fillCol, Color.white, warn * 0.65f);
                    }
                    activeEventTimerFillImage.color = fillCol;
                }

                if (activeEventPillText != null)
                {
                    activeEventPillText.text = $"{EventManager.GetEventTitle(_currentPillEventType)}  •  {rem:0.0}s";
                }

                float pulseSpeed = rem <= 1.25f ? 14f : 6.0f;
                float pulseAmp = rem <= 1.25f ? 0.065f : 0.032f;
                float pulse = 1f + Mathf.Sin(Time.unscaledTime * pulseSpeed) * pulseAmp;
                activeEventPillRoot.transform.localScale = Vector3.one * pulse;
            }
        }

        public void SetNormalThemeSprites(Sprite bgSprite, Sprite basketSprite, Color backTint, Sprite basketBackSprite = null)
        {
            if (bgSprite != null) normalBgSprite = bgSprite;
            if (basketSprite != null) normalBasketSprite = basketSprite;
            if (basketBackSprite != null) normalBasketBackSprite = basketBackSprite;
            _normalBackTint = backTint;

            bool eventActive = EventManager.Instance != null && EventManager.Instance.IsEventActive;
            if (!eventActive)
            {
                if (baseBgRenderer != null && normalBgSprite != null)
                {
                    baseBgRenderer.sprite = normalBgSprite;
                }
                if (basketFrontRenderer != null && normalBasketSprite != null)
                {
                    basketFrontRenderer.sprite = normalBasketSprite;
                }
                if (basketBackRenderer != null)
                {
                    if (normalBasketBackSprite != null)
                    {
                        basketBackRenderer.sprite = normalBasketBackSprite;
                    }
                    basketBackRenderer.color = _normalBackTint;
                }
            }
        }

        public void TransitionToEvent(EventType eventType, float targetBasketWidth)
        {
            Color accent = EventManager.GetEventAccentColor(eventType);

            StartBgCrossfade(GetBgSprite(eventType), GetCloudTint(eventType));
            StartBasketMorph(GetBasketSprite(eventType), GetBasketBackSprite(eventType), GetBasketBackTint(eventType), targetBasketWidth, accent);
            TriggerShockwaveAndConfetti(accent, burstCount: 60);
            TriggerCameraZoomPunch();
            ShowEventBanner(eventType, accent);
            SetActiveEventPill(true, eventType, accent);

            if (CameraShake.Instance != null)
            {
                CameraShake.Instance.Shake(0.18f, 0.28f);
            }
        }

        public void TransitionToNormal()
        {
            Color calmGold = new Color(1.00f, 0.90f, 0.45f, 1f);
            StartBgCrossfade(normalBgSprite, Color.white);
            StartBasketMorph(normalBasketSprite, normalBasketBackSprite, _normalBackTint, 1f, calmGold);
            TriggerShockwaveAndConfetti(calmGold, burstCount: 28);
            TriggerCameraZoomPunch(dipAmount: 0.14f);
            SetActiveEventPill(false, EventType.None, Color.white);
        }

        public void ResetImmediateToNormal()
        {
            StopAllTransitionCoroutines();

            if (baseBgRenderer != null && normalBgSprite != null)
            {
                baseBgRenderer.sprite = normalBgSprite;
            }
            if (overlayBgRenderer != null)
            {
                Color c = overlayBgRenderer.color;
                c.a = 0f;
                overlayBgRenderer.color = c;
                overlayBgRenderer.transform.localScale = _overlayBaseScale;
            }

            ApplyCloudTintImmediate(Color.white);

            if (basketFrontRenderer != null && normalBasketSprite != null)
            {
                basketFrontRenderer.sprite = normalBasketSprite;
            }
            if (basketBackRenderer != null)
            {
                if (normalBasketBackSprite != null)
                {
                    basketBackRenderer.sprite = normalBasketBackSprite;
                }
                basketBackRenderer.color = _normalBackTint;
            }
            if (basketController != null)
            {
                basketController.SetWidthMultiplier(1f);
            }
            if (basketJuice != null)
            {
                basketJuice.ClearMorphOverride();
            }

            if (shockwaveRingRenderer != null)
            {
                Color c = shockwaveRingRenderer.color;
                c.a = 0f;
                shockwaveRingRenderer.color = c;
            }

            if (mainCamera != null)
            {
                mainCamera.orthographicSize = baseCameraOrthoSize;
            }
            if (ScreenWallBounds.Instance != null)
            {
                ScreenWallBounds.Instance.SetZoomFreeze(false);
            }

            if (eventBannerRoot != null) eventBannerRoot.gameObject.SetActive(false);
            SetActiveEventPill(false, EventType.None, Color.white);
        }

        private void StopAllTransitionCoroutines()
        {
            if (_bgRoutine != null) { StopCoroutine(_bgRoutine); _bgRoutine = null; }
            if (_basketMorphRoutine != null) { StopCoroutine(_basketMorphRoutine); _basketMorphRoutine = null; }
            if (_shockwaveRoutine != null) { StopCoroutine(_shockwaveRoutine); _shockwaveRoutine = null; }
            if (_cameraZoomRoutine != null) { StopCoroutine(_cameraZoomRoutine); _cameraZoomRoutine = null; }
            if (_bannerRoutine != null) { StopCoroutine(_bannerRoutine); _bannerRoutine = null; }
        }

        // ------------------------------------------------------------------
        // 1. Two-Layer Background Crossfade (0.65s)
        // ------------------------------------------------------------------
        private void StartBgCrossfade(Sprite targetSprite, Color targetCloudTint)
        {
            if (targetSprite == null || baseBgRenderer == null) return;
            if (_bgRoutine != null) StopCoroutine(_bgRoutine);
            _bgRoutine = StartCoroutine(BgCrossfadeRoutine(targetSprite, targetCloudTint));
        }

        private IEnumerator BgCrossfadeRoutine(Sprite targetSprite, Color targetCloudTint)
        {
            if (overlayBgRenderer == null)
            {
                baseBgRenderer.sprite = targetSprite;
                ApplyCloudTintImmediate(targetCloudTint);
                _bgRoutine = null;
                yield break;
            }

            // If a previous crossfade was mid-way, bake its look cleanly
            overlayBgRenderer.sprite = targetSprite;
            Color overlayCol = Color.white;
            overlayCol.a = 0f;
            overlayBgRenderer.color = overlayCol;

            Color startCloudTint = (_cloudRenderers != null && _cloudRenderers.Length > 0)
                ? new Color(_cloudRenderers[0].color.r, _cloudRenderers[0].color.g, _cloudRenderers[0].color.b, 1f)
                : Color.white;

            float duration = Mathf.Max(0.15f, bgCrossfadeDuration);
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = t * t * (3f - 2f * t);

                overlayCol.a = eased;
                overlayBgRenderer.color = overlayCol;

                // Subtle cinematic settle zoom on incoming background layer
                float scaleBoost = Mathf.Lerp(1.06f, 1.0f, eased);
                overlayBgRenderer.transform.localScale = _overlayBaseScale * scaleBoost;

                Color curCloud = Color.Lerp(startCloudTint, targetCloudTint, eased);
                ApplyCloudTintImmediate(curCloud);

                yield return null;
            }

            baseBgRenderer.sprite = targetSprite;
            overlayCol.a = 0f;
            overlayBgRenderer.color = overlayCol;
            overlayBgRenderer.transform.localScale = _overlayBaseScale;
            ApplyCloudTintImmediate(targetCloudTint);
            _bgRoutine = null;
        }

        private void ApplyCloudTintImmediate(Color tint)
        {
            if (_cloudRenderers == null) return;
            for (int i = 0; i < _cloudRenderers.Length; i++)
            {
                if (_cloudRenderers[i] == null) continue;
                Color c = tint;
                c.a = _cloudBaseAlphas[i];
                _cloudRenderers[i].color = c;
            }
        }

        // ------------------------------------------------------------------
        // 2. Basket Morph Transition (Squash -> Flash Swap -> Spring Pop)
        // ------------------------------------------------------------------
        private void StartBasketMorph(Sprite targetSprite, Sprite targetBackSprite, Color targetBackTint, float targetWidth, Color flashColor)
        {
            if (_basketMorphRoutine != null) StopCoroutine(_basketMorphRoutine);
            _basketMorphRoutine = StartCoroutine(BasketMorphRoutine(targetSprite, targetBackSprite, targetBackTint, targetWidth, flashColor));
        }

        private IEnumerator BasketMorphRoutine(Sprite targetSprite, Sprite targetBackSprite, Color targetBackTint, float targetWidth, Color flashColor)
        {
            float startWidth = basketController != null ? basketController.CurrentWidthMultiplier : 1f;

            // Phase 1: Squash flat (1.35x, 0.55x) + bright flash build-up over 0.14s
            const float squashDur = 0.14f;
            float elapsed = 0f;
            while (elapsed < squashDur)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / squashDur);
                float easeIn = u * u;
                Vector2 squashScale = new Vector2(
                    Mathf.Lerp(1.0f, 1.35f, easeIn),
                    Mathf.Lerp(1.0f, 0.55f, easeIn)
                );
                if (basketJuice != null)
                {
                    basketJuice.SetMorphOverride(squashScale, Color.Lerp(flashColor, Color.white, 0.65f), easeIn);
                }
                yield return null;
            }

            // Peak of flash: swap basket sprite, back interior sprite/tint & target width!
            if (basketFrontRenderer != null && targetSprite != null)
            {
                basketFrontRenderer.sprite = targetSprite;
            }
            if (basketBackRenderer != null)
            {
                if (targetBackSprite != null)
                {
                    basketBackRenderer.sprite = targetBackSprite;
                }
                basketBackRenderer.color = targetBackTint;
            }

            if (basketController != null)
            {
                Vector3 burstPos = basketController.transform.position + Vector3.up * 0.1f;
                if (JuiceVFXManager.Instance != null)
                {
                    JuiceVFXManager.Instance.SpawnJuiceSplash(burstPos, flashColor, 22);
                    JuiceVFXManager.Instance.SpawnCoinSparkle(burstPos, 16);
                }
            }

            // Phase 2: Spring-pop (0.85x, 1.25x -> 1.0x, 1.0x) while smoothly interpolating collider width
            const float popDur = 0.36f;
            elapsed = 0f;
            while (elapsed < popDur)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / popDur);

                // Smooth width transition so BasketController clamps safely inside ScreenBoundaryWalls
                if (basketController != null)
                {
                    float widthEase = 1f - Mathf.Pow(1f - u, 3f);
                    basketController.SetWidthMultiplier(Mathf.Lerp(startWidth, targetWidth, widthEase));
                }

                // Damped spring overshoot from (0.85, 1.25) -> (1.0, 1.0)
                float decay = Mathf.Exp(-u * 6.0f);
                float cosWave = Mathf.Cos(u * Mathf.PI * 2.5f);
                float sx = 1f - 0.15f * decay * cosWave;
                float sy = 1f + 0.25f * decay * cosWave;
                float flashFade = Mathf.Clamp01(1f - u * 2.4f);

                if (basketJuice != null)
                {
                    basketJuice.SetMorphOverride(new Vector2(sx, sy), Color.Lerp(flashColor, Color.white, 0.5f), flashFade);
                }
                yield return null;
            }

            if (basketController != null)
            {
                basketController.SetWidthMultiplier(targetWidth);
            }
            if (basketJuice != null)
            {
                basketJuice.ClearMorphOverride();
            }

            _basketMorphRoutine = null;
        }

        // ------------------------------------------------------------------
        // 3. Full-Screen Shockwave Ring + Confetti/Spark Burst
        // ------------------------------------------------------------------
        private void TriggerShockwaveAndConfetti(Color accentColor, int burstCount)
        {
            Vector3 origin = basketController != null
                ? basketController.transform.position + Vector3.up * 0.35f
                : Vector3.zero;

            if (shockwaveRingRenderer != null)
            {
                if (_shockwaveRoutine != null) StopCoroutine(_shockwaveRoutine);
                _shockwaveRoutine = StartCoroutine(ShockwaveRingRoutine(origin, accentColor));
            }

            if (eventConfettiSystem != null)
            {
                eventConfettiSystem.transform.position = new Vector3(0f, 0.5f, 0f);
                var main = eventConfettiSystem.main;
                main.startColor = new ParticleSystem.MinMaxGradient(
                    accentColor,
                    Color.Lerp(accentColor, Color.white, 0.65f)
                );
                eventConfettiSystem.Emit(burstCount);
            }
        }

        private IEnumerator ShockwaveRingRoutine(Vector3 origin, Color accentColor)
        {
            shockwaveRingRenderer.transform.position = new Vector3(origin.x, origin.y, 0f);
            const float duration = 0.56f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - Mathf.Pow(1f - u, 2.6f);

                float scale = Mathf.Lerp(0.25f, 7.6f, eased);
                shockwaveRingRenderer.transform.localScale = Vector3.one * scale;

                Color c = Color.Lerp(Color.white, accentColor, Mathf.Clamp01(u * 1.4f));
                c.a = Mathf.Clamp01((1f - u) * (1f - u * 0.4f));
                shockwaveRingRenderer.color = c;

                yield return null;
            }

            Color done = accentColor;
            done.a = 0f;
            shockwaveRingRenderer.color = done;
            _shockwaveRoutine = null;
        }

        // ------------------------------------------------------------------
        // 4. Camera Zoom Punch (5.0 -> 4.75 -> 5.0)
        // ------------------------------------------------------------------
        private void TriggerCameraZoomPunch(float dipAmount = 0.25f)
        {
            if (mainCamera == null) mainCamera = Camera.main;
            if (mainCamera == null) return;
            if (_cameraZoomRoutine != null) StopCoroutine(_cameraZoomRoutine);
            _cameraZoomRoutine = StartCoroutine(CameraZoomPunchRoutine(dipAmount));
        }

        private IEnumerator CameraZoomPunchRoutine(float dipAmount)
        {
            if (ScreenWallBounds.Instance != null) ScreenWallBounds.Instance.SetZoomFreeze(true);

            float targetMin = Mathf.Max(4.2f, Mathf.Min(zoomPunchOrthoSize, baseCameraOrthoSize - dipAmount));
            const float inDur = 0.14f;
            const float outDur = 0.40f;

            float elapsed = 0f;
            while (elapsed < inDur)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / inDur);
                mainCamera.orthographicSize = Mathf.Lerp(baseCameraOrthoSize, targetMin, u * u);
                yield return null;
            }

            elapsed = 0f;
            while (elapsed < outDur)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / outDur);
                float eased = 1f - Mathf.Pow(1f - u, 3f);
                mainCamera.orthographicSize = Mathf.Lerp(targetMin, baseCameraOrthoSize, eased);
                yield return null;
            }

            mainCamera.orthographicSize = baseCameraOrthoSize;
            if (ScreenWallBounds.Instance != null) ScreenWallBounds.Instance.SetZoomFreeze(false);
            _cameraZoomRoutine = null;
        }

        // ------------------------------------------------------------------
        // 5. Event Banner Slide-In & Active Pill HUD
        // ------------------------------------------------------------------
        private void ShowEventBanner(EventType eventType, Color accent)
        {
            if (eventBannerRoot == null) return;
            if (_bannerRoutine != null) StopCoroutine(_bannerRoutine);
            _bannerRoutine = StartCoroutine(EventBannerRoutine(eventType, accent));
        }

        private IEnumerator EventBannerRoutine(EventType eventType, Color accent)
        {
            eventBannerRoot.gameObject.SetActive(true);
            Color bannerColor = accent;
            if (eventBannerBg != null)
            {
                Color ink = ThemeManager.Instance != null && ThemeManager.Instance.CurrentTheme != null
                    ? ThemeManager.Instance.CurrentTheme.inkAndSecondaryColor
                    : new Color(0.094f, 0.133f, 0.180f, 1f);
                bannerColor = Color.Lerp(accent, ink, 0.18f);
                eventBannerBg.color = bannerColor;
            }
            Color readableBannerText = ThemeManager.GetReadableTextColor(bannerColor, ThemeManager.DefaultDarkText, Color.white);
            if (eventBannerTitleText != null)
            {
                eventBannerTitleText.text = EventManager.GetEventTitle(eventType);
                eventBannerTitleText.color = readableBannerText;
            }
            if (eventBannerSubText != null)
            {
                eventBannerSubText.text = EventManager.GetEventSubtitle(eventType);
                if (!_hasDefaultBannerSubColor)
                {
                    _defaultBannerSubColor = eventBannerSubText.color;
                    _hasDefaultBannerSubColor = true;
                }
                eventBannerSubText.color = readableBannerText;
            }

            float baseY = eventBannerRoot.anchoredPosition.y;
            const float startX = -1180f;
            const float endX = 1180f;

            // Elastic slide-in
            const float inDur = 0.34f;
            float elapsed = 0f;
            while (elapsed < inDur)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / inDur);
                float overshoot = 1f + 2.4f * Mathf.Pow(u - 1f, 3f) + 1.4f * Mathf.Pow(u - 1f, 2f);
                eventBannerRoot.anchoredPosition = new Vector2(Mathf.LerpUnclamped(startX, 0f, overshoot), baseY);
                yield return null;
            }
            eventBannerRoot.anchoredPosition = new Vector2(0f, baseY);

            // Hold with gentle celebratory pulse
            const float holdDur = 1.45f;
            elapsed = 0f;
            while (elapsed < holdDur)
            {
                elapsed += Time.unscaledDeltaTime;
                float pulse = 1f + Mathf.Sin(elapsed * 10f) * 0.035f;
                eventBannerRoot.localScale = Vector3.one * pulse;
                yield return null;
            }
            eventBannerRoot.localScale = Vector3.one;

            // Snappy slide-out right
            const float outDur = 0.26f;
            elapsed = 0f;
            while (elapsed < outDur)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / outDur);
                eventBannerRoot.anchoredPosition = new Vector2(Mathf.Lerp(0f, endX, u * u), baseY);
                yield return null;
            }

            eventBannerRoot.anchoredPosition = new Vector2(0f, baseY);
            eventBannerRoot.gameObject.SetActive(false);
            _bannerRoutine = null;
        }

        private void SetActiveEventPill(bool active, EventType eventType, Color accent)
        {
            _isEventPillActive = active;
            _currentPillEventType = eventType;
            _currentPillAccent = accent;
            if (activeEventPillRoot == null) return;

            if (active) EnsureTimerBarChild();

            activeEventPillRoot.SetActive(active);
            if (!active)
            {
                activeEventPillRoot.transform.localScale = Vector3.one;
                if (activeEventTimerFillRect != null)
                    activeEventTimerFillRect.anchorMax = new Vector2(0f, 1f);
                return;
            }

            if (activeEventPillBg != null)
            {
                activeEventPillBg.color = Color.Lerp(accent, new Color(0.10f, 0.08f, 0.18f, 1f), 0.34f);
            }

            if (activeEventTimerFillImage != null)
            {
                activeEventTimerFillImage.color = Color.Lerp(accent, Color.white, 0.25f);
            }
            if (activeEventTimerFillRect != null)
            {
                activeEventTimerFillRect.anchorMax = new Vector2(1f, 1f);
            }

            if (activeEventPillText != null)
            {
                float dur = EventManager.Instance != null ? EventManager.Instance.ActiveEventTimeRemaining : 4f;
                activeEventPillText.text = $"{EventManager.GetEventTitle(eventType)}  •  {dur:0.0}s";
            }
        }

        // ------------------------------------------------------------------
        // Theme Lookup Helpers
        // ------------------------------------------------------------------
        private Sprite GetBgSprite(EventType type)
        {
            switch (type)
            {
                case EventType.Magnet: return magnetBgSprite != null ? magnetBgSprite : normalBgSprite;
                case EventType.MegaBasket: return frenzyBgSprite != null ? frenzyBgSprite : normalBgSprite;
                case EventType.MiniFruit: return miniBgSprite != null ? miniBgSprite : normalBgSprite;
                case EventType.Gold: return goldBgSprite != null ? goldBgSprite : (frenzyBgSprite != null ? frenzyBgSprite : normalBgSprite);
                case EventType.Feast: return feastBgSprite != null ? feastBgSprite : (frenzyBgSprite != null ? frenzyBgSprite : normalBgSprite);
                default: return normalBgSprite;
            }
        }

        private Sprite GetBasketSprite(EventType type)
        {
            switch (type)
            {
                case EventType.Magnet: return magnetBasketSprite != null ? magnetBasketSprite : normalBasketSprite;
                case EventType.MegaBasket: return frenzyBasketSprite != null ? frenzyBasketSprite : normalBasketSprite;
                case EventType.MiniFruit: return miniBasketSprite != null ? miniBasketSprite : normalBasketSprite;
                case EventType.Gold: return goldBasketSprite != null ? goldBasketSprite : normalBasketSprite;
                case EventType.Feast: return feastBasketSprite != null ? feastBasketSprite : normalBasketSprite;
                default: return normalBasketSprite;
            }
        }

        private Sprite GetBasketBackSprite(EventType type)
        {
            switch (type)
            {
                case EventType.Magnet: return magnetBasketBackSprite != null ? magnetBasketBackSprite : normalBasketBackSprite;
                case EventType.MegaBasket: return frenzyBasketBackSprite != null ? frenzyBasketBackSprite : normalBasketBackSprite;
                case EventType.MiniFruit: return miniBasketBackSprite != null ? miniBasketBackSprite : normalBasketBackSprite;
                case EventType.Gold: return goldBasketBackSprite != null ? goldBasketBackSprite : normalBasketBackSprite;
                case EventType.Feast: return feastBasketBackSprite != null ? feastBasketBackSprite : normalBasketBackSprite;
                default: return normalBasketBackSprite;
            }
        }

        private Color GetCloudTint(EventType type)
        {
            switch (type)
            {
                case EventType.Magnet: return new Color(0.68f, 0.88f, 1.00f, 1f);
                case EventType.MegaBasket: return new Color(1.00f, 0.84f, 0.72f, 1f);
                case EventType.MiniFruit: return new Color(0.88f, 1.00f, 0.90f, 1f);
                case EventType.Gold: return new Color(1.00f, 0.93f, 0.62f, 1f);
                case EventType.Feast: return new Color(1.00f, 0.82f, 0.86f, 1f);
                default: return Color.white;
            }
        }

        private Color GetBasketBackTint(EventType type)
        {
            switch (type)
            {
                case EventType.Magnet: return new Color(0.45f, 0.36f, 0.82f, 1f);
                case EventType.MegaBasket: return new Color(0.85f, 0.34f, 0.24f, 1f);
                case EventType.MiniFruit: return new Color(0.32f, 0.78f, 0.54f, 1f);
                case EventType.Gold: return new Color(0.96f, 0.74f, 0.16f, 1f);
                case EventType.Feast: return new Color(0.98f, 0.30f, 0.44f, 1f);
                default: return _normalBackTint;
            }
        }
    }
}
