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
            int fruitCount = 0;
            var heartPositions = new List<Vector3>();
            var vfx = JuiceVFXManager.Instance;

            for (int i = 0; i < count; i++)
            {
                FruitItem f = fruits[i];
                if (f == null || f.HasBeenHandled || f.IsHazard) continue;

                if (f.IsHeartPickup)
                {
                    heartPositions.Add(f.transform.position);
                    f.RecycleSilent();
                    continue;
                }

                fruitCount++;
                baseSum += f.BasePoints;

                if (vfx != null)
                {
                    vfx.SpawnCoinSparkle(f.transform.position, 10 + Mathf.Min(count * 2, 14));
                    vfx.SpawnJuiceSplash(f.transform.position, f.JuiceColor, 7);
                }

                f.RecycleSilent();
            }

            if (scoringZone != null) scoringZone.ClearTrackedFruits();

            int totalAwardedScore = 0;
            int highestTier = 0;
            float highestMult = 1f;
            Vector3 sellOrigin = transform.position + Vector3.up * 0.45f;

            // 1. Sell regular & golden fruits with preserved stack multiplier, event bonus & tiers
            bool wasEventActive = EventManager.Instance != null && EventManager.Instance.IsEventActive;
            float eventBonusMult = wasEventActive ? EventManager.Instance.ActiveEventSellBonusMultiplier : 1f;

            if (fruitCount > 0)
            {
                float multiplier = CalculateBatchMultiplier(fruitCount);
                int finalBatchScore = Mathf.RoundToInt(baseSum * multiplier * eventBonusMult);
                DopamineTierStyle style = GameModeInfo.GetDopamineStyle(finalBatchScore, multiplier);

                totalAwardedScore += finalBatchScore;
                highestTier = Mathf.Max(highestTier, style.TierIndex);
                highestMult = Mathf.Max(highestMult, multiplier);

                gm.RegisterMarketBatchSold(finalBatchScore, fruitCount, multiplier, style.TierIndex, sellOrigin);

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
                    string eventTag = wasEventActive ? $" • EVENT x{eventBonusMult:0.##}" : string.Empty;
                    string popupMsg = string.IsNullOrEmpty(style.Callout)
                        ? $"+{finalBatchScore} ({multLabel}x{eventTag})"
                        : $"+{finalBatchScore}\n{multLabel}x {style.Callout}{eventTag}";

                    vfx.SpawnFloatingText(
                        transform.position + Vector3.up * 1.05f,
                        popupMsg,
                        style.PrimaryColor,
                        style.PopupScale,
                        style.UseShimmer,
                        style.ShimmerColor
                    );
                }
            }
            else
            {
                gm.NotifyBasketCountChanged(0);
            }

            // 2. Process any caught Heart pickups (Heal +1 Life, or +150 FULL HP BONUS!)
            for (int h = 0; h < heartPositions.Count; h++)
            {
                Vector3 hPos = heartPositions[h];
                bool healed = gm.RegisterHeartPickupSold(hPos);
                if (!healed)
                {
                    totalAwardedScore += 150;
                    highestTier = Mathf.Max(highestTier, 2);
                }
                else
                {
                    highestTier = Mathf.Max(highestTier, 2);
                }

                if (vfx != null)
                {
                    float yOffset = (fruitCount > 0 ? 1.85f : 1.15f) + h * 0.55f;
                    Vector3 popupPos = new Vector3(transform.position.x, transform.position.y + yOffset, 0f);
                    if (healed)
                    {
                        vfx.SpawnFloatingText(
                            popupPos,
                            "+1 HEART!",
                            new Color(1.00f, 0.34f, 0.62f, 1f),
                            1.42f,
                            true,
                            new Color(0.36f, 1.00f, 0.64f, 1f)
                        );
                    }
                    else
                    {
                        vfx.SpawnFloatingText(
                            popupPos,
                            "+150\nFULL HP BONUS!",
                            new Color(1.00f, 0.88f, 0.16f, 1f),
                            1.46f,
                            true,
                            new Color(1.00f, 0.42f, 0.72f, 1f)
                        );
                    }
                }
            }

            if (basketJuice != null) basketJuice.TriggerCashOutBounce(Mathf.Max(highestMult, heartPositions.Count > 0 ? 1.6f : 1f));

            if (CameraShake.Instance != null)
            {
                float shakeStrength = 0.10f + highestTier * 0.065f;
                float shakeDur = 0.16f + highestTier * 0.05f;
                CameraShake.Instance.Shake(shakeStrength, shakeDur);
            }

            // Trigger or end Random Events on Double-Tap Sell
            if (EventManager.Instance != null)
            {
                EventManager.Instance.HandleDoubleTapSellCompleted(totalAwardedScore);
            }

            return totalAwardedScore;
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
