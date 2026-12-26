using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CatchTheFruit
{
    /// <summary>
    /// Balatro-inspired Neo-Pop Hero Pack Showcase for the Shop PACKS tab.
    /// - Picks ONE deterministic random pack per day (zero on-screen browse arrows!).
    /// - Developer can cycle packs using Left / Right Arrow keys on the keyboard.
    /// - Tap pack -> 3 guaranteed item cards (Basket / Looping Fruits / BG) fan cleanly above,
    ///   each clickable to zoom in for a crisp closer look!
    /// - Purchase confirmed -> plays cap-tear celebration where starburst, title, pack,
    ///   3 reward cards, and looping fruits ALL stay alive & animated until dismissed.
    /// </summary>
    public class HeroPackShowcase : MonoBehaviour
    {
        [Serializable]
        public class PackVisualEntry
        {
            public string packId;
            public ThemePackDefinition pack;
            public Sprite bodySprite;
            public Sprite capSprite;
            public Sprite[] fruitCycleSprites;
            public Color haloColor = new Color(1f, 0.82f, 0.16f, 1f);
            public Color accentColor = new Color(1f, 0.23f, 0.31f, 1f);
            public Color cardBgColor = new Color(0.11f, 0.14f, 0.20f, 1f);
        }

        [Serializable]
        public class ItemFanCard
        {
            public RectTransform root;
            public Button button;
            public Image bg;
            public Image border;
            public Image icon;
            public TMP_Text typeLabel;
        }

        [Header("Daily Rotation & Keyboard Debug")]
        [SerializeField] private bool allowKeyboardDebugNav = true;
        [SerializeField] private float fruitCycleInterval = 0.80f;

        [Header("Pack Catalog (8 Themed Packs)")]
        [SerializeField] private PackVisualEntry[] packEntries;

        [Header("Hero Stage")]
        [SerializeField] private RectTransform stageRoot;
        [SerializeField] private RectTransform starburstRect;
        [SerializeField] private Image starburstImage;
        [SerializeField] private RectTransform heroPackPivot;
        [SerializeField] private Image packBodyImage;
        [SerializeField] private Image packCapImage;
        [SerializeField] private RectTransform packCapRect;
        [SerializeField] private Image shimmerMaskImage;
        [SerializeField] private Image shimmerOverlay;
        [SerializeField] private Button packTapButton;

        [Header("Header Tags")]
        [SerializeField] private TMP_Text dailyKickerText;
        [SerializeField] private TMP_Text packTitleText;
        [SerializeField] private TMP_Text packBadgeText;
        [SerializeField] private GameObject packBadgeRoot;

        [Header("3 Clickable Preview Cards (Basket, Looping Fruits, BG)")]
        [SerializeField] private ItemFanCard[] fanCards;

        [Header("Card Zoom Preview Overlay")]
        [SerializeField] private GameObject zoomOverlayRoot;
        [SerializeField] private RectTransform zoomCardRect;
        [SerializeField] private Image zoomBorder;
        [SerializeField] private Image zoomBg;
        [SerializeField] private Image zoomIcon;
        [SerializeField] private TMP_Text zoomTitleText;
        [SerializeField] private Button zoomCloseButton;

        [Header("Sprouting Bottom Action Tray")]
        [SerializeField] private RectTransform actionTrayRect;
        [SerializeField] private CanvasGroup actionTrayGroup;
        [SerializeField] private TMP_Text anchorPriceText;
        [SerializeField] private Button buyButton;
        [SerializeField] private Image buyButtonBg;
        [SerializeField] private TMP_Text buyButtonLabel;
        [SerializeField] private Button tryAdButton;
        [SerializeField] private TMP_Text tryAdLabel;
        [SerializeField] private TMP_Text tapHintText;

        [Header("Tear-Open Celebration Overlay")]
        [SerializeField] private GameObject tearOverlayRoot;
        [SerializeField] private Image tearBackdrop;
        [SerializeField] private RectTransform tearStarburstRect;
        [SerializeField] private Image tearStarburstImage;
        [SerializeField] private RectTransform tearPackPivot;
        [SerializeField] private Image tearBodyImage;
        [SerializeField] private RectTransform tearCapRect;
        [SerializeField] private Image tearCapImage;
        [SerializeField] private TMP_Text tearTitleText;
        [SerializeField] private Button tearCloseButton;
        [SerializeField] private ItemFanCard[] tearRewardCards;

        [Header("Optional References To Hide Legacy Receipt Layout")]
        [SerializeField] private GameObject[] legacyObjectsToHide;

        private int _currentIndex;
        private int _todayPackIndex;
        private bool _isExpanded;
        private bool _isAnimatingSwitch;
        private bool _isTearPlaying;
        private bool _tearOverlayOpen;
        private bool _showEquipDelayed;
        private bool _zoomOpen;
        private int _zoomCardIndex = -1;
        private SkinItemType _zoomItemType;
        private float _zoomOpenTimer;
        private float _expandLerp;
        private float _nextJiggleTime;
        private float _jiggleTimer;
        private float _tapPunchTimer;
        private float _shimmerPhase;
        private float _fruitCycleTimer;
        private int _fruitCycleIdx;
        private float _fruitPopTimer;
        private Vector2 _trayBasePos;
        private Vector2 _heroBasePos;
        private bool _subscribed;
        private Coroutine _equipDelayCoroutine;

        private static readonly Vector2[] FanTargetOffsets =
        {
            new Vector2(-245f, 415f),
            new Vector2(   0f, 465f),
            new Vector2( 245f, 415f),
        };

        private static readonly float[] FanTargetAngles = { 10f, 0f, -10f };

        private static readonly Vector2[] TearRewardOffsets =
        {
            new Vector2(-240f, 270f),
            new Vector2(   0f, 325f),
            new Vector2( 240f, 270f),
        };

        private void Awake()
        {
            if (heroPackPivot != null) _heroBasePos = heroPackPivot.anchoredPosition;
            if (actionTrayRect != null) _trayBasePos = actionTrayRect.anchoredPosition;
            if (tearOverlayRoot != null) tearOverlayRoot.SetActive(false);
            if (zoomOverlayRoot != null) zoomOverlayRoot.SetActive(false);

            HideLegacyObjects();
            WireButtons();
            _nextJiggleTime = Time.unscaledTime + 2.2f;
        }

        private void OnEnable()
        {
            HideLegacyObjects();
            TrySubscribe();
            _todayPackIndex = PickDailyRandomPackIndex();
            _currentIndex = _todayPackIndex;
            _tearOverlayOpen = false;
            _isTearPlaying = false;
            _showEquipDelayed = false;
            _zoomOpen = false;
            _fruitCycleIdx = 0;
            _fruitCycleTimer = 0f;
            if (_equipDelayCoroutine != null) { StopCoroutine(_equipDelayCoroutine); _equipDelayCoroutine = null; }
            if (zoomOverlayRoot != null) zoomOverlayRoot.SetActive(false);
            if (tearOverlayRoot != null) tearOverlayRoot.SetActive(false);

            bool owned = IsCurrentPackOwned();
            _isExpanded = owned;
            _expandLerp = owned ? 1f : 0f;
            RefreshCurrentPack();
            ApplyExpandVisuals(_expandLerp);
            _nextJiggleTime = Time.unscaledTime + 1.8f;
        }

        private bool IsCurrentPackOwned()
        {
            PackVisualEntry e = CurrentEntry;
            if (e == null || e.pack == null || SkinManager.Instance == null) return false;
            return SkinManager.Instance.IsPackPurchased(e.pack.packId)
                || SkinManager.Instance.AreAllItemsInPackOwned(e.pack);
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private int PickDailyRandomPackIndex()
        {
            if (packEntries == null || packEntries.Length == 0) return 0;
            DateTime d = DateTime.Now;
            int seed = d.Year * 10000 + d.Month * 100 + d.Day;
            unchecked
            {
                int h = seed * 397 ^ 0x5A17;
                h = (h ^ (h >> 15)) * 2246822519.GetHashCode();
                h = h ^ (h >> 13);
                return ((h % packEntries.Length) + packEntries.Length) % packEntries.Length;
            }
        }

        private void HideLegacyObjects()
        {
            if (legacyObjectsToHide == null) return;
            for (int i = 0; i < legacyObjectsToHide.Length; i++)
            {
                if (legacyObjectsToHide[i] != null && legacyObjectsToHide[i].activeSelf)
                    legacyObjectsToHide[i].SetActive(false);
            }
        }

        private void WireButtons()
        {
            if (packTapButton != null)
            {
                packTapButton.onClick.RemoveAllListeners();
                packTapButton.onClick.AddListener(OnHeroPackTapped);
            }
            if (buyButton != null)
            {
                buyButton.onClick.RemoveAllListeners();
                buyButton.onClick.AddListener(OnBuyOrEquipClicked);
            }
            if (tryAdButton != null)
            {
                tryAdButton.onClick.RemoveAllListeners();
                tryAdButton.onClick.AddListener(OnTryAdClicked);
            }
            if (tearCloseButton != null)
            {
                tearCloseButton.onClick.RemoveAllListeners();
                tearCloseButton.onClick.AddListener(CloseTearOverlay);
            }
            if (zoomCloseButton != null)
            {
                zoomCloseButton.onClick.RemoveAllListeners();
                zoomCloseButton.onClick.AddListener(CloseZoomPreview);
            }
            if (fanCards != null)
            {
                for (int i = 0; i < fanCards.Length; i++)
                {
                    int captured = i;
                    var btn = fanCards[i]?.button;
                    if (btn != null)
                    {
                        btn.onClick.RemoveAllListeners();
                        btn.onClick.AddListener(() => OpenZoomPreview(captured));
                    }
                }
            }
        }

        private void TrySubscribe()
        {
            if (_subscribed) return;
            if (IAPManager.Instance != null)
            {
                IAPManager.Instance.OnThemePackPurchased += HandlePackPurchased;
                IAPManager.Instance.OnPackTrialStarted += HandlePackTrialStarted;
                _subscribed = true;
            }
            if (SkinManager.Instance != null)
                SkinManager.Instance.OnSkinsChanged += RefreshCurrentPack;
            if (AdManager.Instance != null)
                AdManager.Instance.OnAdReadinessChanged += RefreshCurrentPack;
        }

        private void Unsubscribe()
        {
            if (IAPManager.Instance != null)
            {
                IAPManager.Instance.OnThemePackPurchased -= HandlePackPurchased;
                IAPManager.Instance.OnPackTrialStarted -= HandlePackTrialStarted;
            }
            if (SkinManager.Instance != null)
                SkinManager.Instance.OnSkinsChanged -= RefreshCurrentPack;
            if (AdManager.Instance != null)
                AdManager.Instance.OnAdReadinessChanged -= RefreshCurrentPack;
            _subscribed = false;
        }

        private void HandlePackTrialStarted(ThemePackDefinition pack) => RefreshCurrentPack();

        private void HandlePackPurchased(ThemePackDefinition pack)
        {
            if (pack == null) return;
            PackVisualEntry entry = FindEntryByPack(pack);
            CloseZoomPreview();
            if (entry != null && gameObject.activeInHierarchy)
            {
                // Make sure we rip the exact pack that was purchased right IN PLACE (no popup modal!)
                StartCoroutine(InPlaceTearRoutine(entry));
            }
            else
            {
                RefreshCurrentPack();
            }
        }

        private PackVisualEntry FindEntryByPack(ThemePackDefinition pack)
        {
            if (packEntries == null || pack == null) return null;
            for (int i = 0; i < packEntries.Length; i++)
            {
                var e = packEntries[i];
                if (e == null) continue;
                if (e.pack == pack || string.Equals(e.packId, pack.packId, StringComparison.OrdinalIgnoreCase))
                    return e;
            }
            return null;
        }

        private PackVisualEntry CurrentEntry
        {
            get
            {
                if (packEntries == null || packEntries.Length == 0) return null;
                _currentIndex = ((_currentIndex % packEntries.Length) + packEntries.Length) % packEntries.Length;
                return packEntries[_currentIndex];
            }
        }

        private void Update()
        {
            float t = Time.unscaledTime;
            float udt = Time.unscaledDeltaTime;

            // Keyboard-only debug navigation (Left / Right Arrow — zero buttons on screen!)
            if (allowKeyboardDebugNav && !_zoomOpen && !_tearOverlayOpen)
            {
                var kb = Keyboard.current;
                if (kb != null)
                {
                    if (kb.leftArrowKey.wasPressedThisFrame)
                        CyclePack(-1);
                    else if (kb.rightArrowKey.wasPressedThisFrame)
                        CyclePack(1);
                }
            }

            // Advance looping fruit sprite timer (shared by preview card, zoom card, AND tear reward card!)
            PackVisualEntry entry = CurrentEntry;
            bool needFruitLoop = entry != null && entry.fruitCycleSprites != null && entry.fruitCycleSprites.Length > 1
                && ((_isExpanded && _expandLerp > 0.7f) || _zoomOpen || _tearOverlayOpen);
            if (needFruitLoop)
            {
                _fruitCycleTimer += udt;
                if (_fruitCycleTimer >= fruitCycleInterval)
                {
                    _fruitCycleTimer = 0f;
                    _fruitCycleIdx = (_fruitCycleIdx + 1) % entry.fruitCycleSprites.Length;
                    _fruitPopTimer = 1f;
                    Sprite nextFruit = entry.fruitCycleSprites[_fruitCycleIdx];

                    if (fanCards != null && fanCards.Length > 1 && fanCards[1]?.icon != null)
                    {
                        fanCards[1].icon.sprite = nextFruit;
                        fanCards[1].icon.enabled = nextFruit != null;
                    }
                    if (_zoomOpen && _zoomItemType == SkinItemType.FruitSet && zoomIcon != null)
                    {
                        zoomIcon.sprite = nextFruit;
                        zoomIcon.enabled = nextFruit != null;
                    }
                    if (_tearOverlayOpen && tearRewardCards != null && tearRewardCards.Length > 1 && tearRewardCards[1]?.icon != null)
                    {
                        tearRewardCards[1].icon.sprite = nextFruit;
                        tearRewardCards[1].icon.enabled = nextFruit != null;
                    }
                }
            }

            if (_fruitPopTimer > 0f)
                _fruitPopTimer = Mathf.Max(0f, _fruitPopTimer - udt * 4.5f);
            float fruitPopScale = 1f + Mathf.Sin(_fruitPopTimer * Mathf.PI) * 0.22f;

            // Smooth expand/collapse for fan cards + sprouting bottom action tray
            float targetExpand = _isExpanded ? 1f : 0f;
            if (!Mathf.Approximately(_expandLerp, targetExpand))
            {
                _expandLerp = Mathf.MoveTowards(_expandLerp, targetExpand, udt * 4.8f);
                ApplyExpandVisuals(_expandLerp);
            }

            // Starburst slow continuous spin + breathing
            if (starburstRect != null)
            {
                starburstRect.Rotate(0f, 0f, -14f * udt);
                float haloPulse = (_isExpanded ? 1.06f : 1.0f) + Mathf.Sin(t * 2.2f) * 0.055f;
                starburstRect.localScale = Vector3.one * haloPulse;
            }

            // Living/breathing Hero Pack idle sway + periodic "alive" jiggle!
            if (heroPackPivot != null && !_isAnimatingSwitch && !_isTearPlaying)
            {
                if (t >= _nextJiggleTime)
                {
                    _jiggleTimer = 1f;
                    _nextJiggleTime = t + UnityEngine.Random.Range(3.0f, 4.6f);
                }

                float jiggleRot = 0f;
                float jiggleScale = 0f;
                float jiggleY = 0f;
                if (_jiggleTimer > 0f)
                {
                    _jiggleTimer = Mathf.Max(0f, _jiggleTimer - udt * 2.1f);
                    float env = Mathf.Sin(_jiggleTimer * Mathf.PI);
                    jiggleRot = Mathf.Sin(_jiggleTimer * Mathf.PI * 5f) * 7.2f * env;
                    jiggleScale = env * 0.07f;
                    jiggleY = Mathf.Abs(Mathf.Sin(_jiggleTimer * Mathf.PI * 2f)) * 16f * env;
                }

                float tapScale = 0f;
                if (_tapPunchTimer > 0f)
                {
                    _tapPunchTimer = Mathf.Max(0f, _tapPunchTimer - udt * 4.6f);
                    tapScale = Mathf.Sin(_tapPunchTimer * Mathf.PI) * 0.11f;
                }

                float swayRot = Mathf.Sin(t * 1.9f) * (_isExpanded ? 1.5f : 3.2f);
                float bobY = Mathf.Sin(t * 2.6f) * (_isExpanded ? 4f : 10f);
                float baseScale = _isExpanded ? 0.88f : 1.0f;
                float expandedShiftY = Mathf.Lerp(0f, -65f, _expandLerp);

                heroPackPivot.anchoredPosition = _heroBasePos + new Vector2(0f, bobY + jiggleY + expandedShiftY);
                heroPackPivot.localRotation = Quaternion.Euler(0f, 0f, swayRot + jiggleRot);
                heroPackPivot.localScale = Vector3.one * (baseScale + jiggleScale + tapScale);
            }

            // Crisp diagonal holo shimmer sweep clipped strictly INSIDE pack body silhouette
            if (shimmerOverlay != null)
            {
                _shimmerPhase += udt * 0.34f;
                if (_shimmerPhase > 1.25f) _shimmerPhase = 0f;
                float sweep = Mathf.Clamp01(_shimmerPhase / 0.42f);
                bool active = _shimmerPhase < 0.42f;
                shimmerOverlay.enabled = active;
                if (active)
                    shimmerOverlay.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(-320f, 320f, sweep), 0f);
            }

            // Gentle idle float on all 3 fanned-out preview cards
            if (_isExpanded && fanCards != null && _expandLerp > 0.7f)
            {
                for (int i = 0; i < fanCards.Length && i < FanTargetOffsets.Length; i++)
                {
                    if (fanCards[i]?.root == null || !fanCards[i].root.gameObject.activeSelf) continue;
                    float cardBob = Mathf.Sin(t * 3.0f + i * 1.15f) * 5.5f;
                    float cardTilt = Mathf.Sin(t * 2.1f + i * 1.5f) * 2.2f;
                    fanCards[i].root.anchoredPosition = FanTargetOffsets[i] + new Vector2(0f, cardBob);
                    fanCards[i].root.localRotation = Quaternion.Euler(0f, 0f, FanTargetAngles[i] + cardTilt);
                    if (i == 1 && fanCards[1].icon != null)
                        fanCards[1].icon.rectTransform.localScale = Vector3.one * fruitPopScale;
                }
            }

            // Zoom preview card gentle pop-in + float + looping fruit pop
            if (_zoomOpen && zoomCardRect != null)
            {
                _zoomOpenTimer = Mathf.Min(1f, _zoomOpenTimer + udt * 5.2f);
                float ze = EaseOutBack(_zoomOpenTimer);
                zoomCardRect.localScale = Vector3.one * Mathf.LerpUnclamped(0.35f, 1f, ze);
                zoomCardRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 2.0f) * 1.8f);
                zoomCardRect.anchoredPosition = new Vector2(0f, 60f + Mathf.Sin(t * 2.8f) * 7f);
                if (_zoomItemType == SkinItemType.FruitSet && zoomIcon != null)
                    zoomIcon.rectTransform.localScale = Vector3.one * fruitPopScale;
            }

            // Keep Tear-Open Celebration ALWAYS ALIVE (even after rip finishes!)
            if (_tearOverlayOpen)
            {
                if (tearStarburstRect != null)
                {
                    tearStarburstRect.Rotate(0f, 0f, -26f * udt);
                    if (!_isTearPlaying)
                    {
                        float p = 1.48f + Mathf.Sin(t * 2.8f) * 0.08f;
                        tearStarburstRect.localScale = Vector3.one * p;
                    }
                }

                if (!_isTearPlaying)
                {
                    if (tearPackPivot != null)
                    {
                        tearPackPivot.anchoredPosition = new Vector2(0f, -80f + Mathf.Sin(t * 2.4f) * 7f);
                        tearPackPivot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.8f) * 2.4f);
                        tearPackPivot.localScale = Vector3.one * (0.92f + Mathf.Sin(t * 3.1f) * 0.025f);
                    }

                    if (tearTitleText != null)
                    {
                        float tp = 1.0f + Mathf.Sin(t * 4.2f) * 0.055f;
                        tearTitleText.rectTransform.localScale = Vector3.one * tp;
                    }

                    if (tearRewardCards != null)
                    {
                        for (int i = 0; i < tearRewardCards.Length && i < TearRewardOffsets.Length; i++)
                        {
                            var card = tearRewardCards[i];
                            if (card?.root == null || !card.root.gameObject.activeSelf) continue;
                            float bob = Mathf.Sin(t * 3.1f + i * 1.25f) * 10f;
                            float tilt = Mathf.Sin(t * 2.2f + i * 1.6f) * 3.8f;
                            float sc = 1.05f + Mathf.Sin(t * 2.7f + i * 0.9f) * 0.04f;
                            card.root.anchoredPosition = TearRewardOffsets[i] + new Vector2(0f, bob);
                            card.root.localRotation = Quaternion.Euler(0f, 0f, FanTargetAngles[i] + tilt);
                            card.root.localScale = Vector3.one * sc;
                            if (i == 1 && card.icon != null)
                                card.icon.rectTransform.localScale = Vector3.one * fruitPopScale;
                        }
                    }
                }
            }
        }

        private void ApplyExpandVisuals(float raw)
        {
            float eased = raw <= 0f ? 0f : (raw >= 1f ? 1f : EaseOutBack(raw));
            float clamped = Mathf.Clamp01(raw);

            if (actionTrayRect != null)
            {
                Vector2 hiddenPos = _trayBasePos + new Vector2(0f, 110f);
                actionTrayRect.anchoredPosition = Vector2.LerpUnclamped(hiddenPos, _trayBasePos, eased);
                actionTrayRect.localScale = new Vector3(Mathf.Lerp(0.55f, 1f, eased), Mathf.Lerp(0.18f, 1f, eased), 1f);
                actionTrayRect.gameObject.SetActive(raw > 0.01f);
            }
            if (actionTrayGroup != null)
            {
                actionTrayGroup.alpha = clamped;
                actionTrayGroup.interactable = _isExpanded;
                actionTrayGroup.blocksRaycasts = _isExpanded;
            }

            if (fanCards != null)
            {
                for (int i = 0; i < fanCards.Length && i < FanTargetOffsets.Length; i++)
                {
                    var card = fanCards[i];
                    if (card?.root == null) continue;
                    bool hasItem = card.icon != null && card.icon.sprite != null;
                    card.root.gameObject.SetActive(raw > 0.02f && hasItem);
                    if (!card.root.gameObject.activeSelf) continue;

                    Vector2 origin = _heroBasePos + new Vector2(0f, 70f);
                    card.root.anchoredPosition = Vector2.LerpUnclamped(origin, FanTargetOffsets[i], eased);
                    card.root.localScale = Vector3.one * Mathf.LerpUnclamped(0.25f, 1.0f, eased);
                    card.root.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpUnclamped(0f, FanTargetAngles[i], eased));
                    if (card.button != null) card.button.interactable = _isExpanded && raw > 0.85f;
                }
            }

            if (tapHintText != null)
                tapHintText.gameObject.SetActive(!_isExpanded);
        }

        private static float EaseOutBack(float x)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
        }

        public void OnHeroPackTapped()
        {
            if (_isAnimatingSwitch || _isTearPlaying || _zoomOpen) return;
            // Once opened/owned, keep pack permanently open for the rest of the day!
            if (IsCurrentPackOwned())
            {
                _tapPunchTimer = 1f;
                AudioManager.Instance?.PlayStickerTap();
                return;
            }
            _isExpanded = !_isExpanded;
            _tapPunchTimer = 1f;
            if (_isExpanded) _fruitCycleTimer = 0f;
            AudioManager.Instance?.PlayStickerTap();
            RefreshCurrentPack();
        }

        public void OpenZoomPreview(int cardIndex)
        {
            PackVisualEntry entry = CurrentEntry;
            if (entry == null || entry.pack == null || zoomOverlayRoot == null) return;
            var items = GetDisplayableItems(entry.pack);
            if (cardIndex < 0 || cardIndex >= items.Count) return;

            SkinItemDefinition item = items[cardIndex];
            _zoomOpen = true;
            _zoomCardIndex = cardIndex;
            _zoomItemType = item.itemType;
            _zoomOpenTimer = 0f;

            Sprite sp = item.previewIcon;
            if (item.itemType == SkinItemType.FruitSet && entry.fruitCycleSprites != null && entry.fruitCycleSprites.Length > 0)
            {
                sp = entry.fruitCycleSprites[_fruitCycleIdx % entry.fruitCycleSprites.Length];
            }

            if (zoomBorder != null) zoomBorder.color = entry.accentColor;
            if (zoomBg != null) zoomBg.color = entry.cardBgColor;
            if (zoomIcon != null)
            {
                zoomIcon.sprite = sp;
                zoomIcon.preserveAspect = true;
                zoomIcon.enabled = sp != null;
                zoomIcon.rectTransform.localScale = Vector3.one;
            }
            if (zoomTitleText != null)
            {
                zoomTitleText.text = string.IsNullOrWhiteSpace(item.displayName)
                    ? ShortTypeLabel(item.itemType)
                    : item.displayName;
            }

            zoomOverlayRoot.SetActive(true);
            zoomOverlayRoot.transform.SetAsLastSibling();
            AudioManager.Instance?.PlayStickerTap();
        }

        public void CloseZoomPreview()
        {
            _zoomOpen = false;
            _zoomCardIndex = -1;
            if (zoomOverlayRoot != null) zoomOverlayRoot.SetActive(false);
        }

        public void CyclePack(int dir)
        {
            if (packEntries == null || packEntries.Length <= 1 || _isAnimatingSwitch || _isTearPlaying) return;
            _isExpanded = false;
            _expandLerp = 0f;
            _fruitCycleIdx = 0;
            _fruitCycleTimer = 0f;
            CloseZoomPreview();
            ApplyExpandVisuals(0f);
            AudioManager.Instance?.PlayButtonClick();
            StartCoroutine(SwitchPackSlideRoutine(dir));
        }

        private IEnumerator SwitchPackSlideRoutine(int dir)
        {
            _isAnimatingSwitch = true;
            Vector2 outPos = _heroBasePos + new Vector2(-dir * 380f, -18f);
            Vector2 inPos = _heroBasePos + new Vector2(dir * 380f, -18f);

            const float outDur = 0.11f;
            float e = 0f;
            while (e < outDur)
            {
                e += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(e / outDur);
                if (heroPackPivot != null)
                {
                    heroPackPivot.anchoredPosition = Vector2.Lerp(_heroBasePos, outPos, u * u);
                    heroPackPivot.localScale = Vector3.one * Mathf.Lerp(1f, 0.72f, u);
                    heroPackPivot.localRotation = Quaternion.Euler(0f, 0f, -dir * 12f * u);
                }
                yield return null;
            }

            _currentIndex = ((_currentIndex + dir) % packEntries.Length + packEntries.Length) % packEntries.Length;
            bool nextOwned = IsCurrentPackOwned();
            _isExpanded = nextOwned;
            _expandLerp = nextOwned ? 1f : 0f;
            _showEquipDelayed = false;
            RefreshCurrentPack();
            ApplyExpandVisuals(_expandLerp);

            const float inDur = 0.18f;
            e = 0f;
            while (e < inDur)
            {
                e += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(e / inDur);
                float ease = EaseOutBack(u);
                if (heroPackPivot != null)
                {
                    heroPackPivot.anchoredPosition = Vector2.LerpUnclamped(inPos, _heroBasePos, ease);
                    heroPackPivot.localScale = Vector3.one * Mathf.LerpUnclamped(0.75f, 1.0f, ease);
                    heroPackPivot.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpUnclamped(dir * 10f, 0f, ease));
                }
                yield return null;
            }

            if (heroPackPivot != null)
            {
                heroPackPivot.anchoredPosition = _heroBasePos;
                heroPackPivot.localScale = Vector3.one;
                heroPackPivot.localRotation = Quaternion.identity;
            }
            _isAnimatingSwitch = false;
            _nextJiggleTime = Time.unscaledTime + 2.4f;
        }

        private List<SkinItemDefinition> GetDisplayableItems(ThemePackDefinition pack)
        {
            var result = new List<SkinItemDefinition>(3);
            if (pack == null || pack.items == null) return result;
            for (int i = 0; i < pack.items.Length; i++)
            {
                var item = pack.items[i];
                if (item == null || item.itemType == SkinItemType.CashOutFX) continue;
                result.Add(item);
                if (result.Count >= 3) break;
            }
            return result;
        }

        public void RefreshCurrentPack()
        {
            if (_isTearPlaying) return;
            PackVisualEntry entry = CurrentEntry;
            if (entry == null) return;
            ThemePackDefinition pack = entry.pack;

            if (packBodyImage != null)
            {
                packBodyImage.sprite = entry.bodySprite;
                packBodyImage.enabled = entry.bodySprite != null;
            }
            if (shimmerMaskImage != null)
            {
                shimmerMaskImage.sprite = entry.bodySprite;
                shimmerMaskImage.enabled = entry.bodySprite != null;
            }
            bool allOwned = pack != null && SkinManager.Instance != null &&
                (SkinManager.Instance.IsPackPurchased(pack.packId) || SkinManager.Instance.AreAllItemsInPackOwned(pack));

            if (packCapImage != null)
            {
                packCapImage.sprite = entry.capSprite;
                // Keep cap OFF permanently once pack has been opened/owned!
                packCapImage.enabled = !allOwned && entry.capSprite != null;
            }
            if (packCapRect != null)
            {
                packCapRect.anchoredPosition = Vector2.zero;
                packCapRect.localRotation = Quaternion.identity;
            }
            if (allOwned)
            {
                _isExpanded = true;
            }
            if (starburstImage != null)
            {
                Color hc = entry.haloColor;
                hc.a = 0.85f;
                starburstImage.color = hc;
            }

            bool onTrial = pack != null && SkinManager.Instance != null && SkinManager.Instance.IsPackOnTrial(pack);
            bool adReady = AdManager.Instance != null && AdManager.Instance.IsRewardedAdReady();

            if (dailyKickerText != null)
            {
                dailyKickerText.text = "TODAY'S DROP";
                dailyKickerText.color = entry.haloColor;
            }

            if (packTitleText != null)
                packTitleText.text = pack != null ? pack.displayName : entry.packId.ToUpperInvariant();

            if (packBadgeRoot != null && packBadgeText != null)
            {
                string badge = allOwned ? "OWNED" : (pack != null ? pack.GetDisplayBadge() : string.Empty);
                bool showBadge = !string.IsNullOrEmpty(badge);
                packBadgeRoot.SetActive(showBadge);
                if (showBadge) packBadgeText.text = badge;
            }

            var displayItems = GetDisplayableItems(pack);
            if (fanCards != null)
            {
                for (int i = 0; i < fanCards.Length; i++)
                {
                    var card = fanCards[i];
                    if (card == null) continue;
                    SkinItemDefinition item = i < displayItems.Count ? displayItems[i] : null;
                    if (card.icon != null)
                    {
                        Sprite sp = item != null ? item.previewIcon : null;
                        if (item != null && item.itemType == SkinItemType.FruitSet && entry.fruitCycleSprites != null && entry.fruitCycleSprites.Length > 0)
                            sp = entry.fruitCycleSprites[_fruitCycleIdx % entry.fruitCycleSprites.Length];
                        card.icon.sprite = sp;
                        card.icon.preserveAspect = true;
                        card.icon.enabled = sp != null;
                    }
                    if (card.bg != null) card.bg.color = entry.cardBgColor;
                    if (card.border != null) card.border.color = entry.accentColor;
                    if (card.typeLabel != null) card.typeLabel.text = item != null ? ShortTypeLabel(item.itemType) : string.Empty;
                }
            }

            if (anchorPriceText != null && pack != null)
            {
                string anchor = pack.GetAnchorTotalLabel();
                bool showAnchor = !allOwned && !string.IsNullOrEmpty(anchor);
                anchorPriceText.gameObject.SetActive(showAnchor);
                if (showAnchor) anchorPriceText.text = $"<s>{anchor}</s>";
            }

            bool isEquipped = allOwned && pack != null && ThemeManager.Instance != null
                && ThemeManager.Instance.CurrentIndex == pack.GetPrimaryThemeIndex();

            if (buyButton != null)
            {
                bool showBuyOrEquip = !allOwned || !_showEquipDelayed;
                buyButton.gameObject.SetActive(showBuyOrEquip);
                buyButton.interactable = !isEquipped;

                // Center EQUIP button cleanly when TRY 1 RUN is hidden (owned state)!
                var brt = buyButton.GetComponent<RectTransform>();
                if (brt != null)
                {
                    if (allOwned)
                    {
                        brt.anchoredPosition = new Vector2(0f, 0f);
                        brt.sizeDelta = new Vector2(440f, 92f);
                    }
                    else
                    {
                        brt.anchoredPosition = new Vector2(142f, -14f);
                        brt.sizeDelta = new Vector2(350f, 88f);
                    }
                }
            }
            if (buyButtonLabel != null && pack != null)
                buyButtonLabel.text = allOwned ? (isEquipped ? "EQUIPPED" : "EQUIP") : pack.priceLabel;
            if (buyButtonBg != null)
            {
                if (isEquipped)
                    buyButtonBg.color = new Color(1.00f, 0.80f, 0.12f, 1f);
                else if (allOwned)
                    buyButtonBg.color = new Color(0.18f, 0.66f, 1.00f, 1f);
                else
                    buyButtonBg.color = new Color(0.11f, 0.78f, 0.38f, 1f);
            }

            if (tryAdButton != null && pack != null)
            {
                bool showTry = !allOwned && pack.allowAdTrial;
                tryAdButton.gameObject.SetActive(showTry);
                tryAdButton.interactable = showTry && !onTrial && adReady;
            }
            if (tryAdLabel != null)
                tryAdLabel.text = onTrial ? "ACTIVE" : "TRY 1 RUN";
        }

        private static string ShortTypeLabel(SkinItemType type)
        {
            switch (type)
            {
                case SkinItemType.Basket: return "BASKET";
                case SkinItemType.FruitSet: return "FRUITS";
                case SkinItemType.Background: return "BG";
                default: return type.ToString().ToUpperInvariant();
            }
        }

        private void OnBuyOrEquipClicked()
        {
            PackVisualEntry entry = CurrentEntry;
            if (entry == null || entry.pack == null) return;
            ThemePackDefinition pack = entry.pack;

            bool allOwned = SkinManager.Instance != null &&
                (SkinManager.Instance.IsPackPurchased(pack.packId) || SkinManager.Instance.AreAllItemsInPackOwned(pack));

            if (allOwned)
            {
                int themeIdx = pack.GetPrimaryThemeIndex();
                if (themeIdx >= 0 && ThemeManager.Instance != null)
                {
                    ThemeManager.Instance.ApplyTheme(themeIdx, save: true);
                    AudioManager.Instance?.PlayEventUnlock();
                }
                _tapPunchTimer = 1f;
                RefreshCurrentPack();
                return;
            }

            IAPManager.Instance?.PurchaseThemePack(pack);
        }

        private void OnTryAdClicked()
        {
            PackVisualEntry entry = CurrentEntry;
            if (entry == null || entry.pack == null || IAPManager.Instance == null) return;
            IAPManager.Instance.WatchAdForPackTrial(entry.pack, _ => RefreshCurrentPack());
        }

        /// <summary>
        /// Zero-popup IN-PLACE Balatro tear animation right on the Hero Pack stage!
        /// No dark overlay, no 2-second snap jump — cap rips off directly,
        /// starburst flares, 3 cards burst out & stay floating, and centered EQUIP pops in.
        /// </summary>
        private IEnumerator InPlaceTearRoutine(PackVisualEntry entry)
        {
            _isTearPlaying = true;
            _tearOverlayOpen = false;
            _showEquipDelayed = true;
            _fruitCycleTimer = 0f;
            if (tearOverlayRoot != null) tearOverlayRoot.SetActive(false);

            // Prepare cap & body visibly on the live stage before ripping
            if (packBodyImage != null) { packBodyImage.sprite = entry.bodySprite; packBodyImage.enabled = true; }
            if (shimmerMaskImage != null) { shimmerMaskImage.sprite = entry.bodySprite; shimmerMaskImage.enabled = true; }
            if (packCapImage != null)
            {
                packCapImage.sprite = entry.capSprite;
                packCapImage.enabled = entry.capSprite != null;
                Color cc = packCapImage.color; cc.a = 1f; packCapImage.color = cc;
            }
            if (packCapRect != null)
            {
                packCapRect.anchoredPosition = Vector2.zero;
                packCapRect.localRotation = Quaternion.identity;
            }
            if (buyButton != null) buyButton.gameObject.SetActive(false);
            if (tryAdButton != null) tryAdButton.gameObject.SetActive(false);
            if (anchorPriceText != null) anchorPriceText.gameObject.SetActive(false);

            // Phase 1: Live pack shakes excitedly in place!
            AudioManager.Instance?.PlayStickerTap();
            float e = 0f;
            const float shakeDur = 0.45f;
            while (e < shakeDur)
            {
                e += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(e / shakeDur);
                float amp = Mathf.Lerp(3f, 15f, u);
                if (heroPackPivot != null)
                {
                    heroPackPivot.localScale = Vector3.one * Mathf.Lerp(0.95f, 1.12f, u);
                    heroPackPivot.anchoredPosition = _heroBasePos + new Vector2(Mathf.Sin(u * 58f) * amp, 0f);
                    heroPackPivot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Cos(u * 46f) * amp * 0.65f);
                }
                if (starburstRect != null)
                    starburstRect.localScale = Vector3.one * Mathf.Lerp(1.0f, 1.38f, u);
                yield return null;
            }

            // Phase 2: Cap rips off diagonally right off the live pack + 3 cards burst out!
            AudioManager.Instance?.PlayEventUnlock();
            _isExpanded = true;
            e = 0f;
            const float ripDur = 0.48f;
            while (e < ripDur)
            {
                e += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(e / ripDur);
                float easeOut = 1f - Mathf.Pow(1f - u, 3f);

                if (packCapRect != null && packCapImage != null)
                {
                    packCapRect.anchoredPosition = new Vector2(360f * easeOut, 440f * easeOut - 120f * u * u);
                    packCapRect.localRotation = Quaternion.Euler(0f, 0f, -68f * easeOut);
                    Color cc = packCapImage.color;
                    cc.a = 1f - Mathf.Clamp01(u * 1.2f);
                    packCapImage.color = cc;
                }
                if (heroPackPivot != null)
                {
                    heroPackPivot.anchoredPosition = _heroBasePos + new Vector2(0f, Mathf.Lerp(0f, -65f, easeOut));
                    heroPackPivot.localScale = Vector3.one * Mathf.Lerp(1.12f, 0.88f, easeOut);
                    heroPackPivot.localRotation = Quaternion.identity;
                }
                if (starburstRect != null)
                    starburstRect.localScale = Vector3.one * Mathf.Lerp(1.38f, 1.06f, easeOut);

                _expandLerp = Mathf.Clamp01(u * 1.25f);
                ApplyExpandVisuals(_expandLerp);
                yield return null;
            }

            // Reset cap hidden & clean alpha for future reuse, then show centered EQUIP button smoothly!
            if (packCapImage != null)
            {
                Color cc = packCapImage.color; cc.a = 1f; packCapImage.color = cc;
                packCapImage.enabled = false;
            }
            if (packCapRect != null)
            {
                packCapRect.anchoredPosition = Vector2.zero;
                packCapRect.localRotation = Quaternion.identity;
            }

            _expandLerp = 1f;
            _showEquipDelayed = false;
            _isTearPlaying = false;
            RefreshCurrentPack();
            ApplyExpandVisuals(1f);
        }

        private IEnumerator TearOpenSequenceRoutine(PackVisualEntry entry)
        {
            yield return InPlaceTearRoutine(entry);
        }

        private IEnumerator ShowEquipAfterDelayRoutine(float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            _equipDelayCoroutine = null;
            CloseTearOverlay();
        }

        public void CloseTearOverlay()
        {
            if (_equipDelayCoroutine != null)
            {
                StopCoroutine(_equipDelayCoroutine);
                _equipDelayCoroutine = null;
            }
            _tearOverlayOpen = false;
            _isTearPlaying = false;
            _showEquipDelayed = false;
            if (tearOverlayRoot != null) tearOverlayRoot.SetActive(false);

            bool owned = IsCurrentPackOwned();
            _isExpanded = owned;
            _expandLerp = owned ? 1f : 0f;
            RefreshCurrentPack();
            ApplyExpandVisuals(_expandLerp);
        }
    }
}
