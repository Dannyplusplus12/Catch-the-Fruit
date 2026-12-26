using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace CatchTheFruit
{
    /// <summary>
    /// Handles the tactile Gacha crate anticipation, rarity flash, lid burst, and card reveal animation.
    /// Pure visual/UX component — completely decoupled from coin spending and RNG logic.
    /// </summary>
    public class GachaRevealAnimator : MonoBehaviour
    {
        [Header("Crate Visuals")]
        [SerializeField] private RectTransform crateRoot;
        [SerializeField] private RectTransform lidRect;
        [SerializeField] private RectTransform starburstRect;
        [SerializeField] private Image starburstImage;

        [Header("Flash & Reveal Overlay")]
        [SerializeField] private Image rarityFlashOverlay;
        [SerializeField] private GameObject resultOverlayRoot;
        [SerializeField] private RectTransform resultCardRect;
        [SerializeField] private Image resultRarityBorder;
        [SerializeField] private Button skipOrDismissOverlayButton;

        [Header("Timings (Unscaled)")]
        [SerializeField] private float shakeDuration = 0.48f;
        [SerializeField] private float flashDuration = 0.24f;
        [SerializeField] private float revealPopDuration = 0.30f;

        private Coroutine _sequenceRoutine;
        private bool _skipRequested;
        private bool _isPlaying;
        private Vector2 _crateBasePos;
        private Vector2 _lidBasePos;
        private bool _basesCached;

        public bool IsPlaying => _isPlaying;

        private void Awake()
        {
            CacheBaseTransforms();
            if (rarityFlashOverlay != null)
            {
                Color c = rarityFlashOverlay.color;
                c.a = 0f;
                rarityFlashOverlay.color = c;
                rarityFlashOverlay.raycastTarget = false;
                rarityFlashOverlay.gameObject.SetActive(false);
            }
            if (skipOrDismissOverlayButton != null)
            {
                skipOrDismissOverlayButton.onClick.AddListener(RequestSkip);
            }
        }

        private void CacheBaseTransforms()
        {
            if (_basesCached) return;
            if (crateRoot != null) _crateBasePos = crateRoot.anchoredPosition;
            if (lidRect != null) _lidBasePos = lidRect.anchoredPosition;
            _basesCached = true;
        }

        private void Update()
        {
            if (starburstRect != null && starburstRect.gameObject.activeInHierarchy)
            {
                float speed = _isPlaying ? 120f : 18f;
                starburstRect.Rotate(0f, 0f, -speed * Time.unscaledDeltaTime);
            }
        }

        public void RequestSkip()
        {
            if (_isPlaying)
            {
                _skipRequested = true;
            }
        }

        public void ResetCrateVisuals()
        {
            CacheBaseTransforms();
            if (crateRoot != null)
            {
                crateRoot.anchoredPosition = _crateBasePos;
                crateRoot.localRotation = Quaternion.identity;
                crateRoot.localScale = Vector3.one;
            }
            if (lidRect != null)
            {
                lidRect.anchoredPosition = _lidBasePos;
                lidRect.localRotation = Quaternion.identity;
                lidRect.localScale = Vector3.one;
            }
            if (rarityFlashOverlay != null)
            {
                rarityFlashOverlay.gameObject.SetActive(false);
            }
        }

        public void PlayRevealSequence(GachaResult result, Action onShowResultContent, Action onSequenceFinished = null)
        {
            CacheBaseTransforms();
            if (_sequenceRoutine != null)
            {
                StopCoroutine(_sequenceRoutine);
            }
            _skipRequested = false;
            _isPlaying = true;
            _sequenceRoutine = StartCoroutine(RevealSequenceRoutine(result, onShowResultContent, onSequenceFinished));
        }

        private IEnumerator RevealSequenceRoutine(GachaResult result, Action onShowResultContent, Action onSequenceFinished)
        {
            Color rarityCol = GetRarityColor(result.rarity, result.isJackpot);

            if (starburstImage != null)
            {
                starburstImage.color = Color.Lerp(Color.white, rarityCol, 0.45f);
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayStickerTap();
            }

            // Phase 1: Anticipation — escalating shake & squash/stretch
            float t = 0f;
            while (t < shakeDuration && !_skipRequested)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / shakeDuration);
                float amp = Mathf.Lerp(6f, 24f, u * u);
                float freq = Mathf.Lerp(26f, 52f, u);
                float shakeX = Mathf.Sin(t * freq) * amp;
                float shakeY = Mathf.Abs(Mathf.Cos(t * freq * 0.7f)) * amp * 0.25f;
                float tilt = Mathf.Sin(t * freq * 0.85f) * Mathf.Lerp(3f, 11f, u);
                float squash = 1f - Mathf.Sin(u * Mathf.PI) * 0.10f;

                if (crateRoot != null)
                {
                    crateRoot.anchoredPosition = _crateBasePos + new Vector2(shakeX, shakeY);
                    crateRoot.localRotation = Quaternion.Euler(0f, 0f, tilt);
                    crateRoot.localScale = new Vector3(1f + (1f - squash) * 0.8f, squash, 1f);
                }
                if (lidRect != null)
                {
                    lidRect.anchoredPosition = _lidBasePos + new Vector2(0f, Mathf.Abs(Mathf.Sin(t * freq)) * (10f * u));
                    lidRect.localRotation = Quaternion.Euler(0f, 0f, -tilt * 0.8f);
                }
                yield return null;
            }

            // Phase 2: Rarity Flash & Lid Burst
            if (crateRoot != null)
            {
                crateRoot.anchoredPosition = _crateBasePos;
                crateRoot.localRotation = Quaternion.identity;
                crateRoot.localScale = Vector3.one * 1.14f;
            }
            if (lidRect != null)
            {
                lidRect.anchoredPosition = _lidBasePos + new Vector2(46f, 150f);
                lidRect.localRotation = Quaternion.Euler(0f, 0f, -26f);
            }

            if (rarityFlashOverlay != null && !_skipRequested)
            {
                rarityFlashOverlay.gameObject.SetActive(true);
                rarityFlashOverlay.color = new Color(rarityCol.r, rarityCol.g, rarityCol.b, 0.78f);
                float ft = 0f;
                while (ft < flashDuration && !_skipRequested)
                {
                    ft += Time.unscaledDeltaTime;
                    float fu = Mathf.Clamp01(ft / flashDuration);
                    rarityFlashOverlay.color = new Color(rarityCol.r, rarityCol.g, rarityCol.b, Mathf.Lerp(0.78f, 0f, fu));
                    yield return null;
                }
                rarityFlashOverlay.gameObject.SetActive(false);
            }

            // Phase 3: Show & Pop Result Card
            if (resultRarityBorder != null)
            {
                resultRarityBorder.color = rarityCol;
            }

            onShowResultContent?.Invoke();

            if (resultOverlayRoot != null)
            {
                resultOverlayRoot.SetActive(true);
                resultOverlayRoot.transform.SetAsLastSibling();
            }

            if (resultCardRect != null && !_skipRequested)
            {
                resultCardRect.localScale = Vector3.one * 0.35f;
                resultCardRect.localRotation = Quaternion.Euler(0f, 0f, -10f);
                float rt = 0f;
                while (rt < revealPopDuration && !_skipRequested)
                {
                    rt += Time.unscaledDeltaTime;
                    float ru = Mathf.Clamp01(rt / revealPopDuration);
                    float ease = EaseOutBack(ru);
                    resultCardRect.localScale = Vector3.one * Mathf.LerpUnclamped(0.35f, 1f, ease);
                    resultCardRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-10f, -1.5f, ru));
                    yield return null;
                }
            }

            if (resultCardRect != null)
            {
                resultCardRect.localScale = Vector3.one;
                resultCardRect.localRotation = Quaternion.Euler(0f, 0f, -1.5f);
            }

            ResetCrateVisuals();
            _isPlaying = false;
            _sequenceRoutine = null;
            onSequenceFinished?.Invoke();
        }

        private static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float p = t - 1f;
            return 1f + c3 * p * p * p + c1 * p * p;
        }

        public static Color GetRarityColor(SkinRarity rarity, bool isJackpot)
        {
            if (isJackpot) return new Color(1.00f, 0.84f, 0.14f, 1f);
            switch (rarity)
            {
                case SkinRarity.Common: return new Color(0.18f, 0.80f, 0.44f, 1f);
                case SkinRarity.Rare: return new Color(0.00f, 0.72f, 0.92f, 1f);
                case SkinRarity.Epic: return new Color(0.78f, 0.24f, 1.00f, 1f);
                default: return Color.white;
            }
        }
    }
}
