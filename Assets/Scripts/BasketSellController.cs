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

        [Header("Visual Affordance (Flat Neo-Pop Tag)")]
        [SerializeField] private GameObject sellPromptRoot;
        [SerializeField] private SpriteRenderer sellPromptPlate;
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
        private readonly int[] _soldCountsByType = new int[8];

        public static float CalculateBatchMultiplier(int count)
        {
            if (count <= 0) return 0f;
            if (count == 1) return 1.0f;
            if (count == 2) return 1.2f;
            if (count == 3) return 1.5f;
            if (count == 4) return 2.0f;
            return 2.0f + 0.5f * (count - 4);
        }

        private Transform PromptRootTransform => sellPromptRoot != null
            ? sellPromptRoot.transform
            : (sellPromptText != null ? sellPromptText.transform : null);

        private void Awake()
        {
            if (mainCamera == null) mainCamera = Camera.main;
            if (scoringZone == null) scoringZone = GetComponentInChildren<BasketScoringZone>();
            if (basketJuice == null) basketJuice = GetComponent<BasketJuice>();
            Transform pt = PromptRootTransform;
            if (pt != null)
            {
                _promptBaseScale = pt.localScale;
                pt.gameObject.SetActive(false);
            }
        }

        private void Update()
        {
            var gm = GameManager.Instance;
            bool isSellModePlaying = gm != null
                && gm.CurrentState == GameState.Playing
                && GameModeInfo.UsesDoubleTapSell(gm.CurrentMode);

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
            if (gm == null || gm.CurrentState != GameState.Playing || !GameModeInfo.UsesDoubleTapSell(gm.CurrentMode))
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

            float weightedBaseSum = 0f;
            int fruitCount = 0;
            int goldFruitCount = 0;
            int totalGoldBonusCoins = 0;
            var heartPositions = new List<Vector3>();
            var vfx = JuiceVFXManager.Instance;

            EventManager em = EventManager.Instance;
            bool wasEventActive = em != null && em.IsEventActive;
            EventType activeEventType = wasEventActive ? em.ActiveEvent : EventType.None;
            float nonGoldEventBonusMult = (wasEventActive && activeEventType != EventType.Gold)
                ? em.ActiveEventSellBonusMultiplier
                : 1f;

            bool isCravingMode = gm.CurrentMode == GameMode.Craving && CravingModeController.Instance != null;
            FruitType cravingTarget = isCravingMode ? CravingModeController.Instance.CurrentTargetFruit : FruitType.Apple;
            float cravingTargetMult = isCravingMode ? CravingModeController.Instance.TargetScoreBonusMultiplier : 1f;

            System.Array.Clear(_soldCountsByType, 0, _soldCountsByType.Length);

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
                int typeIdx = (int)f.Type;
                if (typeIdx >= 0 && typeIdx < _soldCountsByType.Length)
                {
                    _soldCountsByType[typeIdx]++;
                }

                float modeFruitBonus = (isCravingMode && f.Type == cravingTarget) ? cravingTargetMult : 1f;

                // Per-fruit GOLD rule: gold-buffed fruits ALWAYS keep their multiplier even after GOLD ends!
                if (f.IsGoldBuffed)
                {
                    goldFruitCount++;
                    totalGoldBonusCoins += Mathf.Max(1, f.GoldBonusCoins);
                    weightedBaseSum += f.BasePoints * f.GoldBuffMultiplier * modeFruitBonus;
                }
                else
                {
                    weightedBaseSum += f.BasePoints * nonGoldEventBonusMult * modeFruitBonus;
                }

                if (vfx != null)
                {
                    vfx.SpawnCoinSparkle(f.transform.position, (f.IsGoldBuffed ? 16 : 10) + Mathf.Min(count * 2, 14));
                    vfx.SpawnJuiceSplash(f.transform.position, f.IsGoldBuffed ? new Color(1f, 0.84f, 0.14f, 1f) : f.JuiceColor, 7);
                }

                f.RecycleSilent();
            }

            if (scoringZone != null) scoringZone.ClearTrackedFruits();

            int totalAwardedScore = 0;
            int highestTier = 0;
            float highestMult = 1f;
            Vector3 sellOrigin = transform.position + Vector3.up * 0.45f;

            if (totalGoldBonusCoins > 0 && EconomyManager.Instance != null)
            {
                EconomyManager.Instance.AddCoins(totalGoldBonusCoins);
            }

            if (fruitCount > 0)
            {
                float multiplier = CalculateBatchMultiplier(fruitCount);
                int finalBatchScore = Mathf.RoundToInt(weightedBaseSum * multiplier);
                DopamineTierStyle style = GameModeInfo.GetDopamineStyle(finalBatchScore, multiplier);

                totalAwardedScore += finalBatchScore;
                highestTier = Mathf.Max(highestTier, style.TierIndex);
                highestMult = Mathf.Max(highestMult, multiplier);

                gm.RegisterMarketBatchSold(finalBatchScore, fruitCount, multiplier, style.TierIndex, sellOrigin);
                DailyOrderManager.Instance?.NotifyBatchSold(finalBatchScore, fruitCount, style.TierIndex, _soldCountsByType);

                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlayCashOut(multiplier);
                    if (style.TierIndex >= 3 || goldFruitCount > 0) AudioManager.Instance.PlayStarfruitFanfare();
                }

                if (vfx != null)
                {
                    if (style.TierIndex >= 2 || goldFruitCount > 0)
                    {
                        vfx.SpawnCoinSparkle(transform.position + Vector3.up * 0.5f, style.TierIndex >= 3 ? 32 : 20);
                    }

                    string multLabel = multiplier.ToString("0.0");
                    string goldTag = goldFruitCount > 0 ? $" • +{totalGoldBonusCoins} COIN" : string.Empty;
                    string eventTag = (wasEventActive && activeEventType != EventType.Gold)
                        ? $" • {EventManager.GetEventTitle(activeEventType)} x{nonGoldEventBonusMult:0.##}"
                        : string.Empty;
                    string popupMsg = string.IsNullOrEmpty(style.Callout)
                        ? $"+{finalBatchScore} ({multLabel}x{eventTag}{goldTag})"
                        : $"+{finalBatchScore}\n{multLabel}x {style.Callout}{eventTag}{goldTag}";

                    Color textCol = goldFruitCount > 0 ? new Color(1.00f, 0.88f, 0.16f, 1f) : style.PrimaryColor;
                    vfx.SpawnFloatingText(
                        transform.position + Vector3.up * 1.05f,
                        popupMsg,
                        textCol,
                        style.PopupScale,
                        style.UseShimmer || goldFruitCount > 0,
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

            // Roll Random Fever Events on Double-Tap Sell (does NOT end an active Timer-Based Fever event!)
            if (EventManager.Instance != null)
            {
                EventManager.Instance.HandleDoubleTapSellCompleted(totalAwardedScore, fruitCount);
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

            Transform pt = PromptRootTransform;
            if (pt == null || sellPromptText == null) return;

            bool show = isSellModePlaying && count > 0;
            if (pt.gameObject.activeSelf != show)
            {
                pt.gameObject.SetActive(show);
            }

            if (!show) return;

            float mult = CalculateBatchMultiplier(count);
            sellPromptText.text = $"2X TAP SELL ({count}) • {mult:0.0}x";

            var theme = ThemeManager.Instance != null ? ThemeManager.Instance.CurrentTheme : null;
            Color inkPlate = theme != null ? theme.inkAndSecondaryColor : new Color(0.094f, 0.133f, 0.180f, 1f);
            Color accentPlate = theme != null ? theme.accentColor : new Color(1.00f, 0.231f, 0.306f, 1f);
            Color plateColor = count >= 4 ? accentPlate : inkPlate;
            if (sellPromptPlate != null)
            {
                sellPromptPlate.color = plateColor;
            }
            Color preferredText = count >= 4 ? Color.white : (theme != null ? theme.textOnInkColor : Color.white);
            sellPromptText.color = ThemeManager.EnsureReadableTextColor(plateColor, preferredText, ThemeManager.DefaultDarkText, Color.white);

            float intensity = Mathf.Clamp01((count - 1) / 4f);
            float pulseSpeed = Mathf.Lerp(4.2f, 8.8f, intensity);
            float pulseAmp = Mathf.Lerp(0.03f, 0.08f, intensity);
            float scale = 1f + Mathf.Sin(Time.time * pulseSpeed) * pulseAmp;
            pt.localScale = _promptBaseScale * scale;
        }
    }
}
