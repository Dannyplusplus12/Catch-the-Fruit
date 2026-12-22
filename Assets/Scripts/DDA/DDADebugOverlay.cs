using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CatchTheFruit
{
    /// <summary>
    /// Lightweight, toggleable live DDA & Player Telemetry Debug HUD.
    /// Controlled via serialized showDebugOverlay, an on-screen [DDA] toggle button, or the F3 key.
    /// Auto-builds its UI inside the active UICanvas if references are not pre-wired in the scene.
    /// </summary>
    public class DDADebugOverlay : MonoBehaviour
    {
        [Header("Debug Visibility")]
        [SerializeField] private bool showDebugOverlay = false;
        [SerializeField] private bool showToggleButton = false;
        [SerializeField] private Key toggleHotkey = Key.F3;
        [SerializeField] private float refreshIntervalSeconds = 0.12f;

        [Header("Optional Pre-Wired UI References")]
        [SerializeField] private Button toggleButton;
        [SerializeField] private TMP_Text toggleButtonText;
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Image stateBadgeImage;
        [SerializeField] private TMP_Text stateBadgeText;
        [SerializeField] private Image tensionFillImage;
        [SerializeField] private TMP_Text metricsText;

        private readonly StringBuilder _sb = new StringBuilder(320);
        private float _refreshTimer;
        private bool _uiBuilt;

        private static readonly Color StateFlowColor = new Color(0.16f, 0.62f, 0.94f, 0.96f);
        private static readonly Color StateMercyColor = new Color(0.14f, 0.78f, 0.56f, 0.96f);
        private static readonly Color StateClimaxColor = new Color(0.96f, 0.26f, 0.42f, 0.96f);
        private static readonly Color StatePostReviveColor = new Color(0.98f, 0.74f, 0.12f, 0.96f);

        private void Awake()
        {
            EnsureUI();
            ApplyVisibility();
        }

        private void OnValidate()
        {
            if (Application.isPlaying && _uiBuilt)
            {
                ApplyVisibility();
            }
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb[toggleHotkey].wasPressedThisFrame)
            {
                ToggleOverlay();
            }

            if (!showDebugOverlay || metricsText == null) return;

            _refreshTimer -= Time.unscaledDeltaTime;
            if (_refreshTimer <= 0f)
            {
                _refreshTimer = Mathf.Max(0.05f, refreshIntervalSeconds);
                RefreshDisplay();
            }
        }

        public void ToggleOverlay()
        {
            showDebugOverlay = !showDebugOverlay;
            ApplyVisibility();
            if (showDebugOverlay)
            {
                RefreshDisplay();
            }
        }

        public void SetOverlayVisible(bool visible)
        {
            showDebugOverlay = visible;
            ApplyVisibility();
            if (showDebugOverlay)
            {
                RefreshDisplay();
            }
        }

        private void ApplyVisibility()
        {
            if (toggleButton != null)
            {
                toggleButton.gameObject.SetActive(showToggleButton);
            }
            if (panelRoot != null)
            {
                panelRoot.SetActive(showDebugOverlay);
            }
            if (toggleButtonText != null)
            {
                toggleButtonText.text = showDebugOverlay ? "[DDA: ON]" : "[DDA]";
            }
        }

        private void RefreshDisplay()
        {
            var dir = DifficultyDirector.Instance;
            var prof = PlayerProfileManager.Instance;
            var gm = GameManager.Instance;

            DirectorState state = dir != null ? dir.CurrentState : DirectorState.FLOW;
            float tension = dir != null ? dir.Tension : 0f;

            if (stateBadgeImage != null)
            {
                stateBadgeImage.color = GetStateColor(state);
            }
            if (stateBadgeText != null)
            {
                stateBadgeText.text = $"DIRECTOR: {state}";
            }
            if (tensionFillImage != null)
            {
                float clamped = Mathf.Clamp01(tension);
                if (tensionFillImage.sprite != null && tensionFillImage.type == Image.Type.Filled)
                {
                    tensionFillImage.fillAmount = clamped;
                }
                else
                {
                    RectTransform fillRt = tensionFillImage.rectTransform;
                    fillRt.anchorMin = Vector2.zero;
                    fillRt.anchorMax = new Vector2(clamped, 1f);
                    fillRt.offsetMin = Vector2.zero;
                    fillRt.offsetMax = Vector2.zero;
                }
                tensionFillImage.color = Color.Lerp(
                    new Color(0.24f, 0.86f, 0.56f, 1f),
                    new Color(1.00f, 0.24f, 0.34f, 1f),
                    clamped
                );
            }

            _sb.Clear();

            string skillLabel = prof != null ? prof.SkillTierLabel : "NOVICE";
            float skillNorm = prof != null ? prof.SkillScoreNormalized : 0f;
            int frust = prof != null ? prof.ConsecutiveShortOrFailedRuns : 0;

            _sb.Append("Skill: ").Append(skillLabel)
               .Append(" (").Append(skillNorm.ToString("0.00")).Append(")")
               .Append("  |  Frust: ").Append(frust)
               .Append("\nTension: ").Append(tension.ToString("0.00"));

            if (dir != null && dir.PostReviveTimeRemaining > 0.01f)
            {
                _sb.Append("  |  Hero: ").Append(dir.PostReviveTimeRemaining.ToString("0.0")).Append("s");
            }

            if (dir != null)
            {
                _sb.Append("\nSpawnMult: ").Append(dir.SpawnRateMultiplier.ToString("0.00")).Append("x")
                   .Append("  |  Grav: ").Append(dir.GravityMultiplier.ToString("0.00")).Append("x")
                   .Append("\nBombMult:  ").Append(dir.BombChanceMultiplier.ToString("0.00")).Append("x")
                   .Append("  |  Heart: ").Append(dir.HeartChanceMultiplier.ToString("0.00")).Append("x")
                   .Append("\nEvLuck:    ").Append(dir.EventLuckMultiplier.ToString("0.00")).Append("x")
                   .Append("  |  Ramp: ").Append(dir.EffectiveRampRateMultiplier.ToString("0.00")).Append("x");
            }

            if (prof != null)
            {
                float sinceAd = prof.TimeSinceLastAdSeconds;
                string adStr = sinceAd > 5000f ? "never" : $"{Mathf.RoundToInt(sinceAd)}s";
                _sb.Append("\nRuns: ").Append(prof.TotalRunsPlayed)
                   .Append(" | Avg: ").Append(Mathf.RoundToInt(prof.RollingAverageScore))
                   .Append(" | Rev: ").Append(Mathf.RoundToInt(prof.ReviveAcceptanceRate * 100f)).Append("%")
                   .Append("\nAds: ").Append(prof.TotalAdsWatched)
                   .Append(" (Last: ").Append(adStr).Append(")")
                   .Append(" | Int: ").Append(dir != null ? dir.LastInterstitialDecision : "-");
            }

            if (gm != null && gm.HighScore > 0)
            {
                float pbPct = (float)gm.Score / Mathf.Max(1, gm.HighScore) * 100f;
                _sb.Append("\nPB%: ").Append(Mathf.RoundToInt(pbPct)).Append("%")
                   .Append(" | Stack: ").Append(gm.BasketFruitCount)
                   .Append(" | Coins: ").Append(prof != null ? prof.CurrentCoins : 0);
            }

            metricsText.text = _sb.ToString();
        }

        private static Color GetStateColor(DirectorState state)
        {
            switch (state)
            {
                case DirectorState.MERCY: return StateMercyColor;
                case DirectorState.CLIMAX_PB: return StateClimaxColor;
                case DirectorState.POST_REVIVE: return StatePostReviveColor;
                default: return StateFlowColor;
            }
        }

        private void EnsureUI()
        {
            if (toggleButton != null && panelRoot != null && metricsText != null)
            {
                toggleButton.onClick.RemoveListener(ToggleOverlay);
                toggleButton.onClick.AddListener(ToggleOverlay);
                _uiBuilt = true;
                return;
            }

            // Locate root UICanvas so Debug HUD renders cleanly above Menu, Gameplay, Shop, and Game Over
            Transform parent = null;
            var uiManager = FindFirstObjectByType<UIManager>();
            if (uiManager != null)
            {
                parent = uiManager.transform;
            }
            else
            {
                var canvas = FindFirstObjectByType<Canvas>();
                if (canvas != null) parent = canvas.transform;
            }

            if (parent == null) return;

            // Avoid duplicate creation if already present in hierarchy
            Transform existingRoot = parent.Find("DDADebugRoot");
            if (existingRoot != null)
            {
                toggleButton = existingRoot.Find("DDAToggleButton")?.GetComponent<Button>();
                toggleButtonText = toggleButton != null ? toggleButton.GetComponentInChildren<TMP_Text>() : null;
                panelRoot = existingRoot.Find("DDADebugPanel")?.gameObject;
                if (panelRoot != null)
                {
                    Transform panelTr = panelRoot.transform;
                    stateBadgeImage = panelTr.Find("StateBadge")?.GetComponent<Image>();
                    stateBadgeText = stateBadgeImage != null ? stateBadgeImage.GetComponentInChildren<TMP_Text>() : null;
                    tensionFillImage = panelTr.Find("TensionBarBg/TensionBarFill")?.GetComponent<Image>();
                    metricsText = panelTr.Find("MetricsText")?.GetComponent<TMP_Text>();
                }
                if (toggleButton != null)
                {
                    toggleButton.onClick.RemoveListener(ToggleOverlay);
                    toggleButton.onClick.AddListener(ToggleOverlay);
                }
                _uiBuilt = true;
                return;
            }

            TMP_FontAsset font = TMP_Settings.defaultFontAsset;

            GameObject rootGo = new GameObject("DDADebugRoot", typeof(RectTransform));
            rootGo.transform.SetParent(parent, false);
            RectTransform rootRt = rootGo.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;
            rootGo.AddComponent<SafeAreaFitter>();

            // 1. Compact [DDA] toggle pill on upper-left below ScoreCard (clear of TopBar, ActiveEventPill, and Basket)
            GameObject btnGo = new GameObject("DDAToggleButton", typeof(RectTransform));
            btnGo.transform.SetParent(rootGo.transform, false);
            RectTransform btnRt = btnGo.GetComponent<RectTransform>();
            btnRt.anchorMin = new Vector2(0f, 1f);
            btnRt.anchorMax = new Vector2(0f, 1f);
            btnRt.pivot = new Vector2(0f, 1f);
            btnRt.anchoredPosition = new Vector2(18f, -264f);
            btnRt.sizeDelta = new Vector2(148f, 52f);

            var btnImg = btnGo.AddComponent<Image>();
            btnImg.color = new Color(0.10f, 0.14f, 0.24f, 0.84f);

            toggleButton = btnGo.AddComponent<Button>();
            toggleButton.targetGraphic = btnImg;
            toggleButton.onClick.AddListener(ToggleOverlay);

            GameObject btnTxtGo = new GameObject("Label", typeof(RectTransform));
            btnTxtGo.transform.SetParent(btnGo.transform, false);
            RectTransform btnTxtRt = btnTxtGo.GetComponent<RectTransform>();
            btnTxtRt.anchorMin = Vector2.zero;
            btnTxtRt.anchorMax = Vector2.one;
            btnTxtRt.offsetMin = Vector2.zero;
            btnTxtRt.offsetMax = Vector2.zero;

            toggleButtonText = btnTxtGo.AddComponent<TextMeshProUGUI>();
            if (font != null) toggleButtonText.font = font;
            toggleButtonText.text = "[DDA]";
            toggleButtonText.fontSize = 24f;
            toggleButtonText.fontStyle = FontStyles.Bold;
            toggleButtonText.color = new Color(0.58f, 0.94f, 1.00f, 1f);
            toggleButtonText.alignment = TextAlignmentOptions.Center;
            toggleButtonText.raycastTarget = false;

            // 2. Non-blocking Live Telemetry Card right under [DDA] toggle button
            panelRoot = new GameObject("DDADebugPanel", typeof(RectTransform));
            panelRoot.transform.SetParent(rootGo.transform, false);
            RectTransform panelRt = panelRoot.GetComponent<RectTransform>();
            panelRt.anchorMin = new Vector2(0f, 1f);
            panelRt.anchorMax = new Vector2(0f, 1f);
            panelRt.pivot = new Vector2(0f, 1f);
            panelRt.anchoredPosition = new Vector2(24f, -326f);
            panelRt.sizeDelta = new Vector2(468f, 294f);

            var panelBg = panelRoot.AddComponent<Image>();
            panelBg.color = new Color(0.06f, 0.08f, 0.14f, 0.82f);
            panelBg.raycastTarget = false;

            // State Badge header
            GameObject badgeGo = new GameObject("StateBadge", typeof(RectTransform));
            badgeGo.transform.SetParent(panelRoot.transform, false);
            RectTransform badgeRt = badgeGo.GetComponent<RectTransform>();
            badgeRt.anchorMin = new Vector2(0f, 1f);
            badgeRt.anchorMax = new Vector2(1f, 1f);
            badgeRt.pivot = new Vector2(0.5f, 1f);
            badgeRt.anchoredPosition = new Vector2(0f, -8f);
            badgeRt.sizeDelta = new Vector2(-16f, 40f);

            stateBadgeImage = badgeGo.AddComponent<Image>();
            stateBadgeImage.color = StateFlowColor;
            stateBadgeImage.raycastTarget = false;

            GameObject badgeTxtGo = new GameObject("StateText", typeof(RectTransform));
            badgeTxtGo.transform.SetParent(badgeGo.transform, false);
            RectTransform badgeTxtRt = badgeTxtGo.GetComponent<RectTransform>();
            badgeTxtRt.anchorMin = Vector2.zero;
            badgeTxtRt.anchorMax = Vector2.one;
            badgeTxtRt.offsetMin = Vector2.zero;
            badgeTxtRt.offsetMax = Vector2.zero;

            stateBadgeText = badgeTxtGo.AddComponent<TextMeshProUGUI>();
            if (font != null) stateBadgeText.font = font;
            stateBadgeText.text = "DIRECTOR: FLOW";
            stateBadgeText.fontSize = 24f;
            stateBadgeText.fontStyle = FontStyles.Bold;
            stateBadgeText.color = Color.white;
            stateBadgeText.alignment = TextAlignmentOptions.Center;
            stateBadgeText.raycastTarget = false;

            // Tension Bar
            GameObject barBgGo = new GameObject("TensionBarBg", typeof(RectTransform));
            barBgGo.transform.SetParent(panelRoot.transform, false);
            RectTransform barBgRt = barBgGo.GetComponent<RectTransform>();
            barBgRt.anchorMin = new Vector2(0f, 1f);
            barBgRt.anchorMax = new Vector2(1f, 1f);
            barBgRt.pivot = new Vector2(0.5f, 1f);
            barBgRt.anchoredPosition = new Vector2(0f, -54f);
            barBgRt.sizeDelta = new Vector2(-16f, 12f);

            var barBgImg = barBgGo.AddComponent<Image>();
            barBgImg.color = new Color(0.20f, 0.24f, 0.34f, 0.90f);
            barBgImg.raycastTarget = false;

            GameObject barFillGo = new GameObject("TensionBarFill", typeof(RectTransform));
            barFillGo.transform.SetParent(barBgGo.transform, false);
            RectTransform barFillRt = barFillGo.GetComponent<RectTransform>();
            barFillRt.anchorMin = Vector2.zero;
            barFillRt.anchorMax = new Vector2(0.5f, 1f);
            barFillRt.offsetMin = Vector2.zero;
            barFillRt.offsetMax = Vector2.zero;

            tensionFillImage = barFillGo.AddComponent<Image>();
            tensionFillImage.color = new Color(0.24f, 0.86f, 0.56f, 1f);
            tensionFillImage.raycastTarget = false;

            // Metrics Body Text
            GameObject metricsGo = new GameObject("MetricsText", typeof(RectTransform));
            metricsGo.transform.SetParent(panelRoot.transform, false);
            RectTransform metricsRt = metricsGo.GetComponent<RectTransform>();
            metricsRt.anchorMin = new Vector2(0f, 0f);
            metricsRt.anchorMax = new Vector2(1f, 1f);
            metricsRt.offsetMin = new Vector2(12f, 8f);
            metricsRt.offsetMax = new Vector2(-12f, -72f);

            metricsText = metricsGo.AddComponent<TextMeshProUGUI>();
            if (font != null) metricsText.font = font;
            metricsText.fontSize = 21f;
            metricsText.color = new Color(0.92f, 0.96f, 1.00f, 1f);
            metricsText.alignment = TextAlignmentOptions.TopLeft;
            metricsText.lineSpacing = 4f;
            metricsText.raycastTarget = false;

            _uiBuilt = true;
        }
    }
}
