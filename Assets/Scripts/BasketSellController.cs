using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace CatchTheFruit
{
    public class BasketSellController : MonoBehaviour
    {
        [Header("Full-Screen Double-Tap Detection")]
        [SerializeField] private float doubleTapWindow = 0.32f;
        [SerializeField] private float maxSingleTapDuration = 0.28f;
        [SerializeField] private float maxTapDragWorldDist = 0.65f;

        [Header("Visual Affordance")]
        [SerializeField] private TMPro.TextMeshPro sellPromptText;

        [Header("References")]
        [SerializeField] private Camera mainCamera;
        [SerializeField] private BasketScoringZone scoringZone;
        [SerializeField] private BasketJuice basketJuice;

        private bool _pointerDownValid;
        private float _pointerDownTime;
        private Vector3 _pointerDownWorldPos;
        private float _lastTapTime = -10f;
        private Vector3 _promptBaseScale = Vector3.one;

        public static float CalculateBatchMultiplier(int count)
        {
            if (count <= 0) return 0f;
            if (count == 1) return 1.0f;
            if (count == 2) return 1.2f;
            if (count == 3) return 1.5f;
            if (count == 4) return 2.0f;
            return 2.0f + 0.5f * (count - 4);
        }

        private void Awake()
        {
            if (mainCamera == null) mainCamera = Camera.main;
            if (scoringZone == null) scoringZone = GetComponentInChildren<BasketScoringZone>();
            if (basketJuice == null) basketJuice = GetComponent<BasketJuice>();
            if (sellPromptText != null)
            {
                _promptBaseScale = sellPromptText.transform.localScale;
                sellPromptText.gameObject.SetActive(false);
            }
        }

        private void Update()
        {
            var gm = GameManager.Instance;
            bool isSellModePlaying = gm != null
                && gm.CurrentState == GameState.Playing
                && gm.CurrentMode == GameMode.DoubleTapSell;

            UpdateVisualAffordance(isSellModePlaying);

            if (!isSellModePlaying)
            {
                _pointerDownValid = false;
                return;
            }

            DetectFullScreenDoubleTap();

            // Desktop keyboard shortcut (Space) for convenient testing
            var kb = Keyboard.current;
            if (kb != null && kb.spaceKey.wasPressedThisFrame)
            {
                TrySellBasketContents();
            }
        }

        private void DetectFullScreenDoubleTap()
        {
            if (mainCamera == null) mainCamera = Camera.main;
            if (mainCamera == null) return;

            bool justPressed = false;
            bool justReleased = false;
            Vector2 screenPos = Vector2.zero;
            int pointerId = -1;

            var touch = Touchscreen.current;
            if (touch != null && (touch.primaryTouch.press.wasPressedThisFrame || touch.primaryTouch.press.wasReleasedThisFrame))
            {
                justPressed = touch.primaryTouch.press.wasPressedThisFrame;
                justReleased = touch.primaryTouch.press.wasReleasedThisFrame;
                screenPos = touch.primaryTouch.position.ReadValue();
                pointerId = touch.primaryTouch.touchId.ReadValue();
            }
            else
            {
                var pointer = Pointer.current;
                if (pointer != null)
                {
                    justPressed = pointer.press.wasPressedThisFrame;
                    justReleased = pointer.press.wasReleasedThisFrame;
                    screenPos = pointer.position.ReadValue();
                }
            }

            if (justPressed)
            {
                // Ignore taps over UI controls (e.g., Pause button), allow tapping ANYWHERE else on gameplay screen!
                if (IsPointerOverUI(pointerId))
                {
                    _pointerDownValid = false;
                    return;
                }

                Vector3 world = mainCamera.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -mainCamera.transform.position.z));
                world.z = 0f;

                _pointerDownValid = true;
                _pointerDownTime = Time.unscaledTime;
                _pointerDownWorldPos = world;
            }

            if (justReleased && _pointerDownValid)
            {
                _pointerDownValid = false;
                float holdDuration = Time.unscaledTime - _pointerDownTime;
                Vector3 releaseWorld = mainCamera.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -mainCamera.transform.position.z));
                releaseWorld.z = 0f;

                float dragDist = Vector2.Distance(_pointerDownWorldPos, releaseWorld);

                // Qualify as a clean tap anywhere on screen without interfering with single-finger drag
                if (holdDuration <= maxSingleTapDuration && dragDist <= maxTapDragWorldDist)
                {
                    float now = Time.unscaledTime;
                    if (now - _lastTapTime <= doubleTapWindow)
                    {
                        _lastTapTime = -10f;
                        TrySellBasketContents();
                    }
                    else
                    {
                        _lastTapTime = now;
                    }
                }
            }
        }

        private static bool IsPointerOverUI(int touchId)
        {
            if (EventSystem.current == null) return false;
            return touchId >= 0
                ? EventSystem.current.IsPointerOverGameObject(touchId)
                : EventSystem.current.IsPointerOverGameObject();
        }

        public int TrySellBasketContents()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.CurrentState != GameState.Playing || gm.CurrentMode != GameMode.DoubleTapSell)
                return 0;

            List<FruitItem> fruits = scoringZone != null
                ? scoringZone.GetAllFruitsInside(null)
                : new List<FruitItem>();

            int count = fruits.Count;
            if (count <= 0)
            {
                if (basketJuice != null) basketJuice.TriggerEmptyThud();
                if (AudioManager.Instance != null) AudioManager.Instance.PlayEmptyThud();
                return 0;
            }

            int baseSum = 0;
            var vfx = JuiceVFXManager.Instance;

            for (int i = 0; i < count; i++)
            {
                FruitItem f = fruits[i];
                if (f == null || f.HasBeenHandled || f.IsHazard) continue;

                baseSum += f.BasePoints;

                if (vfx != null)
                {
                    vfx.SpawnCoinSparkle(f.transform.position, 10 + Mathf.Min(count * 2, 14));
                    vfx.SpawnJuiceSplash(f.transform.position, f.JuiceColor, 7);
                }

                f.RecycleSilent();
            }

            if (scoringZone != null) scoringZone.ClearTrackedFruits();

            float multiplier = CalculateBatchMultiplier(count);
            int finalBatchScore = Mathf.RoundToInt(baseSum * multiplier);
            DopamineTierStyle style = GameModeInfo.GetDopamineStyle(finalBatchScore, multiplier);

            gm.RegisterMarketBatchSold(finalBatchScore, count, multiplier, style.TierIndex);

            if (basketJuice != null) basketJuice.TriggerCashOutBounce(multiplier);

            if (CameraShake.Instance != null)
            {
                float shakeStrength = 0.10f + style.TierIndex * 0.065f;
                float shakeDur = 0.16f + style.TierIndex * 0.05f;
                CameraShake.Instance.Shake(shakeStrength, shakeDur);
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayCashOut(multiplier);
                if (style.TierIndex >= 3) AudioManager.Instance.PlayStarfruitFanfare();
            }

            if (vfx != null)
            {
                if (style.TierIndex >= 2)
                {
                    vfx.SpawnCoinSparkle(transform.position + Vector3.up * 0.5f, style.TierIndex >= 3 ? 32 : 18);
                }

                string multLabel = multiplier.ToString("0.0");
                string popupMsg = string.IsNullOrEmpty(style.Callout)
                    ? $"+{finalBatchScore} ({multLabel}x)"
                    : $"+{finalBatchScore}\n{multLabel}x {style.Callout}";

                vfx.SpawnFloatingText(
                    transform.position + Vector3.up * 1.05f,
                    popupMsg,
                    style.PrimaryColor,
                    style.PopupScale,
                    style.UseShimmer,
                    style.ShimmerColor
                );
            }

            return finalBatchScore;
        }

        private void UpdateVisualAffordance(bool isSellModePlaying)
        {
            int count = (isSellModePlaying && scoringZone != null) ? scoringZone.CountInside : 0;

            if (basketJuice != null)
            {
                float rimGlow = isSellModePlaying && count > 0 ? Mathf.Clamp01(count / 5f) : 0f;
                basketJuice.SetSellReadyGlow(rimGlow);
            }

            if (sellPromptText == null) return;

            bool show = isSellModePlaying && count > 0;
            if (sellPromptText.gameObject.activeSelf != show)
            {
                sellPromptText.gameObject.SetActive(show);
            }

            if (!show) return;

            float mult = CalculateBatchMultiplier(count);
            sellPromptText.text = $"2x TAP TO SELL ({count}) • {mult:0.0}x";

            DopamineTierStyle style = GameModeInfo.GetDopamineStyle(count * 25, mult);
            sellPromptText.color = style.UseShimmer
                ? Color.Lerp(style.PrimaryColor, style.ShimmerColor, Mathf.PingPong(Time.time * 6f, 1f))
                : style.PrimaryColor;

            float intensity = Mathf.Clamp01((count - 1) / 4f);
            float pulseSpeed = Mathf.Lerp(4.5f, 10.5f, intensity);
            float pulseAmp = Mathf.Lerp(0.05f, 0.14f, intensity);
            float scale = 1f + Mathf.Sin(Time.time * pulseSpeed) * pulseAmp + intensity * 0.14f;
            sellPromptText.transform.localScale = _promptBaseScale * scale;
        }
    }
}
