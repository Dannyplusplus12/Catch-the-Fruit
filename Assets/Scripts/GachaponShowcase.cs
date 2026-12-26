using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatchTheFruit
{
    /// <summary>
    /// Tactile Neo-Pop Gachapon Capsule Machine for the Shop GACHA tab.
    /// Features:
    /// - FEATURED POOL strip with 4 real reward thumbnails & rarity dots/borders.
    /// - POOL & ODDS popup showing all pool items, rarity % rates, pity rule, and DUPE -> COINS refunds.
    /// - Solid dark RARE+ IN 10 Pity Bar with enlarged glowing 10th star/capsule slot.
    /// - Rotating spotlight/sunburst stage behind the red Gacha machine.
    /// - Idle breathing & playful wobble on the gold rotary knob (show, don't tell).
    /// - Crisp arcade PULL • 500 button with WCAG auto-contrast.
    /// </summary>
    public class GachaponShowcase : MonoBehaviour
    {
        [Serializable]
        public class CapsuleSpriteSet
        {
            public Sprite fullSprite;
            public Sprite topSprite;
            public Sprite botSprite;
            public Color glowColor = Color.white;
        }

        [Serializable]
        public class FeaturedTileBinding
        {
            public GameObject root;
            public Image borderImage;
            public Image iconImage;
            public Image rarityDot;
            public TMP_Text nameText;
            public TMP_Text rarityText;
        }

        [Header("Machine Stage")]
        [SerializeField] private RectTransform stageSunburstRect;
        [SerializeField] private RectTransform machinePivot;
        [SerializeField] private RectTransform knobRect;
        [SerializeField] private Button knobButton;
        [SerializeField] private RectTransform[] domeCapsules;
        [SerializeField] private RectTransform dropCapsuleRect;
        [SerializeField] private Image dropCapsuleImage;

        [Header("Featured Pool Strip")]
        [SerializeField] private FeaturedTileBinding[] featuredTiles;

        [Header("Pity LED Bar (10 Pips, 10th Enlarged)")]
        [SerializeField] private Image[] pityLeds;
        [SerializeField] private Image pityFinalIcon;
        [SerializeField] private TMP_Text pityLabelText;

        [Header("Controls & Info")]
        [SerializeField] private Button pullButton;
        [SerializeField] private Image pullButtonBg;
        [SerializeField] private TMP_Text pullCostText;
        [SerializeField] private Button ratesButton;
        [SerializeField] private GameObject ratesPanel;
        [SerializeField] private TMP_Text ratesText;
        [SerializeField] private TMP_Text ratesDupeNoteText;
        [SerializeField] private Transform poolListContent;
        [SerializeField] private GameObject poolEntryTemplate;
        [SerializeField] private Sprite jackpotIconSprite;
        [SerializeField] private Button ratesCloseButton;
        [SerializeField] private Button ratesCardCloseButton;
        [SerializeField] private TMP_Text toastText;

        [Header("Capsule Sets")]
        [SerializeField] private CapsuleSpriteSet commonCapsule;
        [SerializeField] private CapsuleSpriteSet rareCapsule;
        [SerializeField] private CapsuleSpriteSet epicCapsule;
        [SerializeField] private CapsuleSpriteSet jackpotCapsule;

        [Header("Capsule Reveal Overlay")]
        [SerializeField] private GameObject revealOverlay;
        [SerializeField] private RectTransform revealStarburstRect;
        [SerializeField] private Image revealStarburstImage;
        [SerializeField] private RectTransform revealCapsulePivot;
        [SerializeField] private RectTransform revealTopRect;
        [SerializeField] private Image revealTopImage;
        [SerializeField] private RectTransform revealBotRect;
        [SerializeField] private Image revealBotImage;
        [SerializeField] private RectTransform revealRewardCard;
        [SerializeField] private Image revealRewardBorder;
        [SerializeField] private Image revealRewardIcon;
        [SerializeField] private TMP_Text revealTitleText;
        [SerializeField] private TMP_Text revealDetailText;
        [SerializeField] private Button revealEquipButton;
        [SerializeField] private Button revealCloseButton;

        [Header("Optional Legacy Objects To Hide")]
        [SerializeField] private GameObject[] legacyObjectsToHide;

        public static readonly Color RarityCommonColor = new Color(0.18f, 0.80f, 0.44f, 1f);  // #2ECC71
        public static readonly Color RarityRareColor = new Color(0.00f, 0.83f, 1.00f, 1f);    // #00D4FF
        public static readonly Color RarityEpicColor = new Color(1.00f, 0.18f, 0.58f, 1f);    // #FF2E93
        public static readonly Color RarityJackpotColor = new Color(1.00f, 0.84f, 0.12f, 1f); // #FFD720

        private bool _isPulling;
        private bool _revealOpen;
        private bool _revealAnimDone;
        private bool _subscribed;
        private SkinItemDefinition _lastNewItem;
        private Vector2 _machineBasePos;
        private Vector2[] _capsuleBasePos;
        private Coroutine _toastCoroutine;
        private readonly List<GameObject> _spawnedPoolRows = new List<GameObject>();

        private void Awake()
        {
            if (machinePivot != null) _machineBasePos = machinePivot.anchoredPosition;
            if (domeCapsules != null)
            {
                _capsuleBasePos = new Vector2[domeCapsules.Length];
                for (int i = 0; i < domeCapsules.Length; i++)
                {
                    if (domeCapsules[i] != null)
                        _capsuleBasePos[i] = domeCapsules[i].anchoredPosition;
                }
            }
            if (dropCapsuleRect != null) dropCapsuleRect.gameObject.SetActive(false);
            if (revealOverlay != null) revealOverlay.SetActive(false);
            if (ratesPanel != null) ratesPanel.SetActive(false);
            if (poolEntryTemplate != null) poolEntryTemplate.SetActive(false);
            if (toastText != null) toastText.gameObject.SetActive(false);

            HideLegacy();
            WireButtons();
        }

        private void OnEnable()
        {
            HideLegacy();
            TrySubscribe();
            _isPulling = false;
            _revealOpen = false;
            _revealAnimDone = false;
            if (revealOverlay != null) revealOverlay.SetActive(false);
            if (dropCapsuleRect != null) dropCapsuleRect.gameObject.SetActive(false);
            RefreshUI();
        }

        private void OnDisable()
        {
            if (_subscribed)
            {
                if (GachaManager.Instance != null)
                    GachaManager.Instance.OnPityChanged -= HandlePityChanged;
                if (SkinManager.Instance != null)
                    SkinManager.Instance.OnSkinsChanged -= RefreshUI;
            }
            _subscribed = false;
        }

        private void HideLegacy()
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
            if (pullButton != null)
            {
                pullButton.onClick.RemoveAllListeners();
                pullButton.onClick.AddListener(OnPullClicked);
            }
            if (knobButton != null)
            {
                knobButton.onClick.RemoveAllListeners();
                knobButton.onClick.AddListener(OnPullClicked);
            }
            if (ratesButton != null)
            {
                ratesButton.onClick.RemoveAllListeners();
                ratesButton.onClick.AddListener(OpenRates);
            }
            if (ratesCloseButton != null)
            {
                ratesCloseButton.onClick.RemoveAllListeners();
                ratesCloseButton.onClick.AddListener(CloseRates);
            }
            if (ratesCardCloseButton != null)
            {
                ratesCardCloseButton.onClick.RemoveAllListeners();
                ratesCardCloseButton.onClick.AddListener(CloseRates);
            }
            if (revealCloseButton != null)
            {
                revealCloseButton.onClick.RemoveAllListeners();
                revealCloseButton.onClick.AddListener(CloseReveal);
            }
            if (revealEquipButton != null)
            {
                revealEquipButton.onClick.RemoveAllListeners();
                revealEquipButton.onClick.AddListener(OnEquipPulledItem);
            }
        }

        private void TrySubscribe()
        {
            if (_subscribed) return;
            bool any = false;
            if (GachaManager.Instance != null)
            {
                GachaManager.Instance.OnPityChanged += HandlePityChanged;
                any = true;
            }
            if (SkinManager.Instance != null)
            {
                SkinManager.Instance.OnSkinsChanged += RefreshUI;
                any = true;
            }
            _subscribed = any;
        }

        private void HandlePityChanged(int cur, int max) => RefreshUI();

        private void Update()
        {
            float t = Time.unscaledTime;
            float udt = Time.unscaledDeltaTime;

            // Subtle slowly-rotating spotlight/sunburst behind the glass dome
            if (stageSunburstRect != null)
            {
                stageSunburstRect.Rotate(0f, 0f, -9f * udt);
                float sp = 1.0f + Mathf.Sin(t * 1.3f) * 0.035f;
                stageSunburstRect.localScale = Vector3.one * sp;
            }

            // Idle playful bob on capsules inside dome
            if (!_isPulling && domeCapsules != null && _capsuleBasePos != null)
            {
                for (int i = 0; i < domeCapsules.Length; i++)
                {
                    var rt = domeCapsules[i];
                    if (rt == null) continue;
                    float bob = Mathf.Sin(t * 2.2f + i * 1.1f) * 3.5f;
                    float tilt = Mathf.Sin(t * 1.6f + i * 1.7f) * 6f;
                    rt.anchoredPosition = _capsuleBasePos[i] + new Vector2(0f, bob);
                    rt.localRotation = Quaternion.Euler(0f, 0f, tilt);
                }
            }

            // Gentle breathing on machine when idle
            if (!_isPulling && machinePivot != null)
            {
                machinePivot.anchoredPosition = _machineBasePos + new Vector2(0f, Mathf.Sin(t * 2.0f) * 3.5f);
                machinePivot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.3f) * 0.7f);
            }

            // Show, don't tell: gentle breathing & periodic wobble on the gold rotary knob
            if (!_isPulling && !_revealOpen && knobRect != null)
            {
                float breath = 1.0f + (Mathf.Sin(t * 3.2f) * 0.5f + 0.5f) * 0.065f;
                knobRect.localScale = Vector3.one * breath;

                float cycle = Mathf.Repeat(t, 2.4f);
                float wobble = 0f;
                if (cycle < 0.55f)
                {
                    float w = cycle / 0.55f;
                    wobble = Mathf.Sin(w * Mathf.PI * 3f) * (1f - w) * 14f;
                }
                knobRect.localRotation = Quaternion.Euler(0f, 0f, wobble);
            }

            // Pulse the 10th pity slot
            if (pityLeds != null && pityLeds.Length > 0)
            {
                int last = pityLeds.Length - 1;
                if (pityLeds[last] != null)
                {
                    int pity = GachaManager.Instance != null ? GachaManager.Instance.PullsSinceRarePlus : 0;
                    bool hot = pity >= last;
                    float s = hot
                        ? 1.12f + Mathf.Sin(t * 8f) * 0.14f
                        : 1.00f + Mathf.Sin(t * 2.6f) * 0.05f;
                    pityLeds[last].rectTransform.localScale = Vector3.one * s;
                }
            }

            // Keep reveal screen ALIVE after capsule splits open!
            if (_revealOpen)
            {
                if (revealStarburstRect != null)
                {
                    revealStarburstRect.Rotate(0f, 0f, -28f * udt);
                    if (_revealAnimDone)
                    {
                        float p = 1.45f + Mathf.Sin(t * 2.8f) * 0.08f;
                        revealStarburstRect.localScale = Vector3.one * p;
                    }
                }

                if (_revealAnimDone)
                {
                    if (revealRewardCard != null)
                    {
                        revealRewardCard.anchoredPosition = new Vector2(0f, 95f + Mathf.Sin(t * 2.9f) * 10f);
                        revealRewardCard.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 2.1f) * 3.0f);
                        revealRewardCard.localScale = Vector3.one * (1.0f + Mathf.Sin(t * 3.3f) * 0.035f);
                    }
                    if (revealTitleText != null)
                    {
                        revealTitleText.rectTransform.localScale = Vector3.one * (1.0f + Mathf.Sin(t * 4.4f) * 0.055f);
                    }
                }
            }
        }

        public void RefreshUI()
        {
            var g = GachaManager.Instance;
            int pullCost = g != null ? g.PullCost : GachaManager.DefaultPullCost;
            int pity = g != null ? g.PullsSinceRarePlus : 0;
            int pityMax = g != null ? g.PityThreshold : GachaManager.DefaultPityThreshold;
            int remaining = Mathf.Max(0, pityMax - pity);

            // Arcade PULL • 500 button with WCAG auto-contrast
            if (pullCostText != null)
            {
                pullCostText.text = $"PULL • {pullCost:N0}";
                Color bg = pullButtonBg != null
                    ? pullButtonBg.color
                    : (pullButton != null && pullButton.image != null ? pullButton.image.color : new Color(0.11f, 0.78f, 0.38f, 1f));
                pullCostText.color = ThemeManager.GetReadableTextColor(bg, ThemeManager.DefaultDarkText, Color.white);
            }

            if (pityLabelText != null)
            {
                pityLabelText.text = remaining <= 1 ? "RARE+ NEXT!" : $"RARE+ IN {remaining}";
            }

            if (pityLeds != null)
            {
                for (int i = 0; i < pityLeds.Length; i++)
                {
                    if (pityLeds[i] == null) continue;
                    bool lit = i < pity;
                    bool isFinal = i == pityLeds.Length - 1;
                    if (isFinal)
                    {
                        pityLeds[i].color = lit || pity >= pityMax - 1
                            ? RarityEpicColor
                            : new Color(1f, 0.84f, 0.12f, 0.92f);
                    }
                    else
                    {
                        pityLeds[i].color = lit
                            ? RarityJackpotColor
                            : new Color(1f, 1f, 1f, 0.20f);
                        pityLeds[i].rectTransform.localScale = Vector3.one * (lit ? 1.10f : 0.94f);
                    }
                }
            }

            if (pityFinalIcon != null)
            {
                pityFinalIcon.color = (pity >= pityMax - 1) ? Color.white : new Color(1f, 1f, 1f, 0.96f);
            }

            if (pullButton != null) pullButton.interactable = !_isPulling;
            if (knobButton != null) knobButton.interactable = !_isPulling;

            RefreshFeaturedPool();
            if (ratesPanel != null && ratesPanel.activeSelf)
            {
                RefreshRatesAndPoolPopup();
            }
        }

        private List<SkinItemDefinition> GetAllGachaPoolItemsSorted()
        {
            var result = new List<SkinItemDefinition>();
            var sm = SkinManager.Instance;
            if (sm != null && sm.AllItems != null)
            {
                for (int i = 0; i < sm.AllItems.Count; i++)
                {
                    var item = sm.AllItems[i];
                    if (item != null && item.source == SkinSource.GachaOnly)
                        result.Add(item);
                }
            }
            else
            {
                // Fallback for Edit Mode previews
                var loaded = Resources.LoadAll<SkinItemDefinition>("Skins");
                if (loaded != null)
                {
                    for (int i = 0; i < loaded.Length; i++)
                    {
                        if (loaded[i] != null && loaded[i].source == SkinSource.GachaOnly)
                            result.Add(loaded[i]);
                    }
                }
            }

            result.Sort((a, b) =>
            {
                int cmp = ((int)b.rarity).CompareTo((int)a.rarity); // Epic -> Rare -> Common
                if (cmp != 0) return cmp;
                return string.Compare(a.displayName, b.displayName, StringComparison.OrdinalIgnoreCase);
            });
            return result;
        }

        private void RefreshFeaturedPool()
        {
            if (featuredTiles == null || featuredTiles.Length == 0) return;

            var all = GetAllGachaPoolItemsSorted();
            var picked = new List<SkinItemDefinition>(featuredTiles.Length);

            // Pick a visually diverse set across rarities & types (Basket, FruitSet, BG, etc.)
            TryPickFirst(all, picked, x => x.rarity == SkinRarity.Epic && x.itemType == SkinItemType.Basket);
            TryPickFirst(all, picked, x => x.rarity == SkinRarity.Rare && x.itemType == SkinItemType.FruitSet);
            TryPickFirst(all, picked, x => x.rarity == SkinRarity.Rare && x.itemType == SkinItemType.Background);
            TryPickFirst(all, picked, x => x.rarity == SkinRarity.Common && x.itemType == SkinItemType.Basket);

            for (int i = 0; i < all.Count && picked.Count < featuredTiles.Length; i++)
            {
                if (!picked.Contains(all[i]))
                    picked.Add(all[i]);
            }

            for (int i = 0; i < featuredTiles.Length; i++)
            {
                var tile = featuredTiles[i];
                if (tile == null) continue;
                bool hasItem = i < picked.Count && picked[i] != null;
                if (tile.root != null) tile.root.SetActive(hasItem);
                if (!hasItem) continue;

                var item = picked[i];
                Color rCol = GetRarityColor(item.rarity);
                if (tile.iconImage != null)
                {
                    tile.iconImage.sprite = item.previewIcon;
                    tile.iconImage.preserveAspect = true;
                    tile.iconImage.enabled = item.previewIcon != null;
                }
                if (tile.borderImage != null) tile.borderImage.color = rCol;
                if (tile.rarityDot != null) tile.rarityDot.color = rCol;
                if (tile.nameText != null) tile.nameText.text = item.displayName;
                if (tile.rarityText != null)
                {
                    tile.rarityText.text = item.rarity.ToString().ToUpperInvariant();
                    tile.rarityText.color = rCol;
                }
            }
        }

        private static void TryPickFirst(List<SkinItemDefinition> source, List<SkinItemDefinition> target, Predicate<SkinItemDefinition> match)
        {
            for (int i = 0; i < source.Count; i++)
            {
                var item = source[i];
                if (item != null && !target.Contains(item) && match(item))
                {
                    target.Add(item);
                    return;
                }
            }
        }

        public void OpenRates()
        {
            if (ratesPanel == null) return;
            AudioManager.Instance?.PlayButtonClick();
            ratesPanel.SetActive(true);
            ratesPanel.transform.SetAsLastSibling();
            RefreshRatesAndPoolPopup();
        }

        public void CloseRates()
        {
            if (ratesPanel == null) return;
            AudioManager.Instance?.PlayButtonClick();
            ratesPanel.SetActive(false);
        }

        private void RefreshRatesAndPoolPopup()
        {
            var g = GachaManager.Instance;
            int commonPct = Mathf.RoundToInt((g != null ? g.CommonRate : GachaManager.DefaultCommonRate) * 100f);
            int rarePct = Mathf.RoundToInt((g != null ? g.RareRate : GachaManager.DefaultRareRate) * 100f);
            int epicPct = Mathf.RoundToInt((g != null ? g.EpicRate : GachaManager.DefaultEpicRate) * 100f);
            int jackPct = Mathf.RoundToInt((g != null ? g.JackpotRate : GachaManager.DefaultJackpotRate) * 100f);
            int jackCoins = g != null ? g.JackpotCoinReward : GachaManager.DefaultJackpotCoins;
            int cRef = g != null ? g.CommonDuplicateRefund : GachaManager.DefaultCommonDuplicateRefund;
            int rRef = g != null ? g.RareDuplicateRefund : GachaManager.DefaultRareDuplicateRefund;
            int eRef = g != null ? g.EpicDuplicateRefund : GachaManager.DefaultEpicDuplicateRefund;
            int pityMax = g != null ? g.PityThreshold : GachaManager.DefaultPityThreshold;

            if (ratesText != null)
            {
                ratesText.text =
                    $"<color=#2ECC71>COMMON {commonPct}%</color>   •   " +
                    $"<color=#00D4FF>RARE {rarePct}%</color>   •   " +
                    $"<color=#FF2E93>EPIC {epicPct}%</color>   •   " +
                    $"<color=#FFD720>JACKPOT {jackPct}% (+{jackCoins:N0})</color>";
            }

            if (ratesDupeNoteText != null)
            {
                ratesDupeNoteText.text = $"PITY: RARE+ AT {pityMax}   •   DUPE → COINS  (+{cRef} / +{rRef} / +{eRef})";
            }

            if (poolListContent == null || poolEntryTemplate == null) return;

            for (int i = 0; i < _spawnedPoolRows.Count; i++)
            {
                if (_spawnedPoolRows[i] != null) Destroy(_spawnedPoolRows[i]);
            }
            _spawnedPoolRows.Clear();

            var sm = SkinManager.Instance;
            var allItems = GetAllGachaPoolItemsSorted();

            // Jackpot coins entry at the top
            SpawnPoolRow(
                icon: jackpotIconSprite,
                title: $"+{jackCoins:N0} COINS JACKPOT",
                typeLabel: "COINS",
                rarityLabel: $"JACKPOT {jackPct}%",
                rarityColor: RarityJackpotColor,
                ownedText: ""
            );

            for (int i = 0; i < allItems.Count; i++)
            {
                var item = allItems[i];
                if (item == null) continue;
                bool owned = sm != null && sm.IsItemOwned(item.itemId);
                int refund = g != null ? g.GetDuplicateRefund(item.rarity) : GachaManager.DefaultCommonDuplicateRefund;
                SpawnPoolRow(
                    icon: item.previewIcon,
                    title: item.displayName,
                    typeLabel: FormatItemType(item.itemType),
                    rarityLabel: item.rarity.ToString().ToUpperInvariant(),
                    rarityColor: GetRarityColor(item.rarity),
                    ownedText: owned ? $"OWNED • DUPE +{refund}" : ""
                );
            }
        }

        private void SpawnPoolRow(Sprite icon, string title, string typeLabel, string rarityLabel, Color rarityColor, string ownedText)
        {
            var go = Instantiate(poolEntryTemplate, poolListContent);
            go.name = $"PoolEntry_{title}";
            go.SetActive(true);
            _spawnedPoolRows.Add(go);

            var border = go.GetComponent<Image>();
            if (border != null) border.color = rarityColor;

            var iconImg = go.transform.Find("Inner/Thumb")?.GetComponent<Image>();
            if (iconImg != null)
            {
                iconImg.sprite = icon;
                iconImg.preserveAspect = true;
                iconImg.enabled = icon != null;
            }

            var nameTmp = go.transform.Find("Inner/Name")?.GetComponent<TMP_Text>();
            if (nameTmp != null) nameTmp.text = title;

            var typeTmp = go.transform.Find("Inner/TypeTag")?.GetComponent<TMP_Text>();
            if (typeTmp != null) typeTmp.text = string.IsNullOrEmpty(ownedText) ? typeLabel : $"{typeLabel}  •  {ownedText}";

            var badgeBg = go.transform.Find("Inner/RarityBadge")?.GetComponent<Image>();
            if (badgeBg != null) badgeBg.color = rarityColor;

            var badgeTmp = go.transform.Find("Inner/RarityBadge/Text")?.GetComponent<TMP_Text>();
            if (badgeTmp != null)
            {
                badgeTmp.text = rarityLabel;
                badgeTmp.color = ThemeManager.GetReadableTextColor(rarityColor, ThemeManager.DefaultDarkText, Color.white);
            }
        }

        private static string FormatItemType(SkinItemType type)
        {
            switch (type)
            {
                case SkinItemType.Basket: return "BASKET";
                case SkinItemType.FruitSet: return "FRUITS";
                case SkinItemType.Background: return "BG";
                case SkinItemType.CashOutFX: return "FX";
                default: return "SKIN";
            }
        }

        public static Color GetRarityColor(SkinRarity rarity)
        {
            switch (rarity)
            {
                case SkinRarity.Epic: return RarityEpicColor;
                case SkinRarity.Rare: return RarityRareColor;
                default: return RarityCommonColor;
            }
        }

        private void OnPullClicked()
        {
            if (_isPulling || _revealOpen) return;
            var g = GachaManager.Instance;
            if (g == null) return;

            if (!g.CanAffordPull())
            {
                AudioManager.Instance?.PlayEmptyThud();
                ShowToast($"NEED {g.PullCost:N0} COINS!");
                return;
            }

            if (!g.TryPull(out GachaResult result, out _))
            {
                AudioManager.Instance?.PlayEmptyThud();
                return;
            }

            _lastNewItem = (!result.isDuplicate && !result.isJackpot) ? result.item : null;
            StartCoroutine(PullSequenceRoutine(result));
        }

        private CapsuleSpriteSet GetCapsuleSet(GachaResult result)
        {
            if (result.isJackpot) return jackpotCapsule;
            switch (result.rarity)
            {
                case SkinRarity.Epic: return epicCapsule;
                case SkinRarity.Rare: return rareCapsule;
                default: return commonCapsule;
            }
        }

        private IEnumerator PullSequenceRoutine(GachaResult result)
        {
            _isPulling = true;
            if (knobRect != null) knobRect.localScale = Vector3.one;
            RefreshUI();
            CapsuleSpriteSet set = GetCapsuleSet(result);

            // Phase 1: Crank rotary knob 360° + machine shakes & dome capsules tumble wildly!
            AudioManager.Instance?.PlayStickerTap();
            float e = 0f;
            const float crankDur = 0.62f;
            while (e < crankDur)
            {
                e += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(e / crankDur);
                if (knobRect != null)
                {
                    float ease = 1f - Mathf.Pow(1f - u, 3f);
                    knobRect.localRotation = Quaternion.Euler(0f, 0f, -360f * ease);
                }
                if (machinePivot != null)
                {
                    float amp = Mathf.Sin(u * Mathf.PI) * 14f;
                    machinePivot.anchoredPosition = _machineBasePos + new Vector2(Mathf.Sin(u * 55f) * amp, Mathf.Abs(Mathf.Cos(u * 40f)) * amp * 0.4f);
                    machinePivot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(u * 48f) * 3.5f);
                }
                if (domeCapsules != null && _capsuleBasePos != null)
                {
                    for (int i = 0; i < domeCapsules.Length; i++)
                    {
                        if (domeCapsules[i] == null) continue;
                        domeCapsules[i].anchoredPosition = _capsuleBasePos[i] + new Vector2(Mathf.Sin(u * 38f + i * 2f) * 18f, Mathf.Abs(Mathf.Cos(u * 32f + i * 1.4f)) * 22f);
                        domeCapsules[i].Rotate(0f, 0f, (i % 2 == 0 ? 1f : -1f) * 420f * Time.unscaledDeltaTime);
                    }
                }
                yield return null;
            }

            if (knobRect != null) knobRect.localRotation = Quaternion.identity;
            if (machinePivot != null)
            {
                machinePivot.anchoredPosition = _machineBasePos;
                machinePivot.localRotation = Quaternion.identity;
            }

            // Phase 2: Rarity capsule drops out of the chute!
            AudioManager.Instance?.PlayButtonClick();
            if (dropCapsuleRect != null && dropCapsuleImage != null && set != null)
            {
                dropCapsuleImage.sprite = set.fullSprite;
                dropCapsuleRect.gameObject.SetActive(true);
                e = 0f;
                const float dropDur = 0.28f;
                Vector2 chuteStart = _machineBasePos + new Vector2(0f, -210f);
                Vector2 chuteEnd = _machineBasePos + new Vector2(0f, -310f);
                while (e < dropDur)
                {
                    e += Time.unscaledDeltaTime;
                    float u = Mathf.Clamp01(e / dropDur);
                    dropCapsuleRect.anchoredPosition = Vector2.Lerp(chuteStart, chuteEnd, u * u);
                    dropCapsuleRect.localScale = Vector3.one * Mathf.Lerp(0.45f, 1.05f, u);
                    yield return null;
                }
                dropCapsuleRect.gameObject.SetActive(false);
            }

            // Phase 3: Reveal Overlay — Capsule zooms in, shakes, SPLITS OPEN!
            _revealOpen = true;
            _revealAnimDone = false;
            if (revealOverlay != null)
            {
                revealOverlay.SetActive(true);
                revealOverlay.transform.SetAsLastSibling();
            }
            if (revealTopImage != null && set != null) revealTopImage.sprite = set.topSprite;
            if (revealBotImage != null && set != null) revealBotImage.sprite = set.botSprite;
            if (revealStarburstImage != null && set != null) revealStarburstImage.color = set.glowColor;
            if (revealRewardBorder != null && set != null) revealRewardBorder.color = set.glowColor;
            if (revealTopRect != null) { revealTopRect.anchoredPosition = Vector2.zero; revealTopRect.localRotation = Quaternion.identity; }
            if (revealBotRect != null) { revealBotRect.anchoredPosition = Vector2.zero; revealBotRect.localRotation = Quaternion.identity; }
            if (revealRewardCard != null) revealRewardCard.gameObject.SetActive(false);
            if (revealEquipButton != null) revealEquipButton.gameObject.SetActive(false);
            if (revealCloseButton != null) revealCloseButton.interactable = false;

            PopulateRevealText(result);
            if (revealTitleText != null) revealTitleText.gameObject.SetActive(false);
            if (revealDetailText != null) revealDetailText.gameObject.SetActive(false);

            e = 0f;
            const float shakeDur = 0.42f;
            while (e < shakeDur)
            {
                e += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(e / shakeDur);
                float amp = Mathf.Lerp(3f, 14f, u);
                if (revealCapsulePivot != null)
                {
                    revealCapsulePivot.localScale = Vector3.one * Mathf.LerpUnclamped(0.5f, 1.35f, EaseOutBack(Mathf.Clamp01(u * 1.4f)));
                    revealCapsulePivot.anchoredPosition = new Vector2(Mathf.Sin(u * 58f) * amp, 0f);
                }
                if (revealStarburstRect != null)
                    revealStarburstRect.localScale = Vector3.one * Mathf.Lerp(0f, 0.8f, u);
                yield return null;
            }

            // SPLIT!
            AudioManager.Instance?.PlayEventUnlock();
            if (revealRewardCard != null) revealRewardCard.gameObject.SetActive(true);
            if (revealTitleText != null) revealTitleText.gameObject.SetActive(true);
            if (revealDetailText != null) revealDetailText.gameObject.SetActive(true);

            e = 0f;
            const float splitDur = 0.42f;
            while (e < splitDur)
            {
                e += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(e / splitDur);
                float eo = 1f - Mathf.Pow(1f - u, 3f);
                if (revealTopRect != null)
                {
                    revealTopRect.anchoredPosition = new Vector2(-210f * eo, 340f * eo);
                    revealTopRect.localRotation = Quaternion.Euler(0f, 0f, 55f * eo);
                }
                if (revealBotRect != null)
                {
                    revealBotRect.anchoredPosition = new Vector2(210f * eo, -320f * eo);
                    revealBotRect.localRotation = Quaternion.Euler(0f, 0f, -45f * eo);
                }
                if (revealStarburstRect != null)
                    revealStarburstRect.localScale = Vector3.one * Mathf.Lerp(0.8f, 1.48f, eo);
                if (revealRewardCard != null)
                {
                    float ce = EaseOutBack(u);
                    revealRewardCard.anchoredPosition = Vector2.LerpUnclamped(Vector2.zero, new Vector2(0f, 95f), ce);
                    revealRewardCard.localScale = Vector3.one * Mathf.LerpUnclamped(0.25f, 1.0f, ce);
                }
                yield return null;
            }

            bool showEquip = !result.isJackpot && !result.isDuplicate && result.item != null;
            if (revealEquipButton != null) revealEquipButton.gameObject.SetActive(showEquip);
            if (revealCloseButton != null) revealCloseButton.interactable = true;
            _revealAnimDone = true;
            _isPulling = false;
            RefreshUI();
        }

        private void PopulateRevealText(GachaResult result)
        {
            if (revealRewardIcon != null)
            {
                revealRewardIcon.sprite = result.item != null ? result.item.previewIcon : jackpotIconSprite;
                revealRewardIcon.preserveAspect = true;
                revealRewardIcon.enabled = revealRewardIcon.sprite != null;
            }

            if (result.isJackpot)
            {
                if (revealTitleText != null) revealTitleText.text = "JACKPOT!";
                if (revealDetailText != null) revealDetailText.text = $"+{result.jackpotCoins:N0} COINS!";
                return;
            }

            string rarityTag = result.rarity.ToString().ToUpperInvariant();
            string itemName = result.item != null ? result.item.displayName : rarityTag;
            if (revealTitleText != null)
                revealTitleText.text = result.pityTriggered ? $"PITY {rarityTag}!" : $"{rarityTag}!";
            if (revealDetailText != null)
                revealDetailText.text = result.isDuplicate
                    ? $"{itemName}\nDUPE → +{result.coinsRefunded:N0} COINS"
                    : $"{itemName}\nNEW!";
        }

        private void OnEquipPulledItem()
        {
            if (_lastNewItem != null && SkinManager.Instance != null)
            {
                SkinManager.Instance.EquipItem(_lastNewItem);
                AudioManager.Instance?.PlayEventUnlock();
                ShowToast($"EQUIPPED {_lastNewItem.displayName}!");
            }
            CloseReveal();
        }

        public void CloseReveal()
        {
            _revealOpen = false;
            _revealAnimDone = false;
            if (revealOverlay != null) revealOverlay.SetActive(false);
            RefreshUI();
        }

        private void ShowToast(string msg)
        {
            if (toastText == null || !gameObject.activeInHierarchy) return;
            if (_toastCoroutine != null) StopCoroutine(_toastCoroutine);
            _toastCoroutine = StartCoroutine(ToastRoutine(msg));
        }

        private IEnumerator ToastRoutine(string msg)
        {
            toastText.text = msg;
            toastText.gameObject.SetActive(true);
            yield return new WaitForSecondsRealtime(1.5f);
            toastText.gameObject.SetActive(false);
            _toastCoroutine = null;
        }

        private static float EaseOutBack(float x)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
        }
    }
}
