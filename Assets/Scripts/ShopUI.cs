using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatchTheFruit
{
    public class ShopUI : MonoBehaviour
    {
        [Serializable]
        public class UpgradeCardBinding
        {
            public UpgradeType upgradeType;
            public RectTransform cardRoot;
            public UnityEngine.UI.Image cardBackground;
            public TMP_Text titleText;
            public TMP_Text descriptionText;
            public UnityEngine.UI.Image levelBadgeBg;
            public GameObject lockIconObject;
            public TMP_Text levelText;
            public RectTransform[] pillSegments;
            public UnityEngine.UI.Image[] pillBorders;
            public UnityEngine.UI.Image[] pillFills;
            public UnityEngine.UI.Button buyButton;
            public UnityEngine.UI.Image buyButtonBg;
            public TMP_Text actionLabelText;
            public GameObject priceRowObject;
            public TMP_Text costText;
            public TMP_Text maxLabelText;
            public Color unlockedCardColor = Color.white;
            public Color accentColor = Color.white;
            public Color titleColor = Color.white;
        }

        [Header("Persistent Coin Counter Pill")]
        [SerializeField] private GameObject coinHudRoot;
        [SerializeField] private RectTransform coinPillRect;
        [SerializeField] private TMP_Text coinCountText;
        [SerializeField] private UnityEngine.UI.Button openTopUpButton;

        [Header("Upgrade Shop Modal")]
        [SerializeField] private GameObject shopModalPanel;
        [SerializeField] private UnityEngine.UI.Button closeShopButton;
        [SerializeField] private UnityEngine.UI.Button shopTopUpButton;
        [SerializeField] private RectTransform shopModalCoinPillRect;
        [SerializeField] private TMP_Text shopModalCoinText;
        [SerializeField] private UpgradeCardBinding[] upgradeCards;

        [Header("Debug Controls")]
        [SerializeField] private bool showDebugButtons = true;
        [SerializeField] private UnityEngine.UI.Button debugAddCoinsButton;
        [SerializeField] private int debugAddCoinsAmount = 1000;

        [Header("Coin Packs / IAP Mock Popup")]
        [SerializeField] private GameObject coinPacksModalPanel;
        [SerializeField] private UnityEngine.UI.Button closeCoinPacksButton;
        [SerializeField] private UnityEngine.UI.Button pack500Button;
        [SerializeField] private UnityEngine.UI.Button pack2000Button;
        [SerializeField] private UnityEngine.UI.Button pack5000Button;
        [SerializeField] private UnityEngine.UI.Button freeAdCoinsButton;
        [SerializeField] private TMP_Text iapToastText;

        private bool _subscribed;
        private bool _subscribedAds;
        private int _displayedCoins;
        private float _coinPunchTimer;
        private Coroutine _toastRoutine;

        private static readonly Color AffordableGreen = new Color(0.18f, 0.80f, 0.36f, 1f);
        private static readonly Color UnlockAffordableAmber = new Color(0.98f, 0.58f, 0.12f, 1f);
        private static readonly Color UnaffordableGray = new Color(0.46f, 0.48f, 0.54f, 1f);
        private static readonly Color MaxedGold = new Color(0.88f, 0.72f, 0.24f, 1f);

        private static readonly Color LockedCardBase = new Color(0.76f, 0.78f, 0.82f, 1f);
        private static readonly Color LockedBadgeBg = new Color(0.28f, 0.30f, 0.36f, 0.96f);
        private static readonly Color LockedTitleTint = new Color(0.42f, 0.44f, 0.50f, 1f);
        private static readonly Color LockedDescColor = new Color(0.36f, 0.36f, 0.42f, 0.82f);
        private static readonly Color UnlockedDescColor = new Color(0.22f, 0.18f, 0.20f, 1f);

        private static readonly Color EmptyPillFillUnlocked = new Color(0.26f, 0.24f, 0.30f, 0.32f);
        private static readonly Color EmptyPillBorderUnlocked = new Color(0.22f, 0.20f, 0.26f, 0.50f);
        private static readonly Color EmptyPillFillLocked = new Color(0.22f, 0.24f, 0.28f, 0.48f);
        private static readonly Color EmptyPillBorderLocked = new Color(0.18f, 0.20f, 0.24f, 0.65f);

        private void Awake()
        {
            WireButtons();
            SyncDebugVisibility();
            if (shopModalPanel != null) shopModalPanel.SetActive(false);
            if (coinPacksModalPanel != null) coinPacksModalPanel.SetActive(false);
            if (iapToastText != null) iapToastText.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            TrySubscribe();
            SyncDebugVisibility();
        }

        private void Start()
        {
            TrySubscribe();
            RefreshAll();
        }

        private void OnValidate()
        {
            SyncDebugVisibility();
        }

        private void OnDestroy()
        {
            if (_subscribedAds && AdManager.Instance != null)
            {
                AdManager.Instance.OnAdReadinessChanged -= RefreshFreeAdCoinsButton;
                _subscribedAds = false;
            }
            if (!_subscribed) return;
            if (EconomyManager.Instance != null)
            {
                EconomyManager.Instance.OnCoinsChanged -= HandleCoinsChanged;
                EconomyManager.Instance.OnUpgradesChanged -= HandleUpgradesChanged;
            }
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameStateChanged -= HandleGameStateChanged;
            }
            if (IAPManager.Instance != null)
            {
                IAPManager.Instance.OnCoinsGrantedCelebration -= HandleCoinsGranted;
            }
        }

        private void WireButtons()
        {
            if (openTopUpButton != null) openTopUpButton.onClick.AddListener(OpenCoinPacks);
            if (shopTopUpButton != null) shopTopUpButton.onClick.AddListener(OpenCoinPacks);
            if (closeShopButton != null) closeShopButton.onClick.AddListener(CloseUpgradeShop);
            if (closeCoinPacksButton != null) closeCoinPacksButton.onClick.AddListener(CloseCoinPacks);
            if (debugAddCoinsButton != null) debugAddCoinsButton.onClick.AddListener(OnDebugAddCoinsClicked);

            if (upgradeCards != null)
            {
                for (int i = 0; i < upgradeCards.Length; i++)
                {
                    int idx = i;
                    if (upgradeCards[idx] != null && upgradeCards[idx].buyButton != null)
                    {
                        upgradeCards[idx].buyButton.onClick.AddListener(() => OnUpgradeBuyClicked(idx));
                    }
                }
            }

            if (pack500Button != null) pack500Button.onClick.AddListener(() => OnCoinPackClicked(0));
            if (pack2000Button != null) pack2000Button.onClick.AddListener(() => OnCoinPackClicked(1));
            if (pack5000Button != null) pack5000Button.onClick.AddListener(() => OnCoinPackClicked(2));
            if (freeAdCoinsButton != null) freeAdCoinsButton.onClick.AddListener(OnFreeAdCoinsClicked);
        }

        private void SyncDebugVisibility()
        {
            if (debugAddCoinsButton != null)
            {
                debugAddCoinsButton.gameObject.SetActive(showDebugButtons);
            }
        }

        private void TrySubscribe()
        {
            if (!_subscribedAds && AdManager.Instance != null)
            {
                AdManager.Instance.OnAdReadinessChanged += RefreshFreeAdCoinsButton;
                _subscribedAds = true;
            }

            if (_subscribed) return;
            if (EconomyManager.Instance == null) return;

            EconomyManager.Instance.OnCoinsChanged += HandleCoinsChanged;
            EconomyManager.Instance.OnUpgradesChanged += HandleUpgradesChanged;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameStateChanged += HandleGameStateChanged;
            }
            if (IAPManager.Instance != null)
            {
                IAPManager.Instance.OnCoinsGrantedCelebration += HandleCoinsGranted;
            }

            _subscribed = true;
            _displayedCoins = EconomyManager.Instance.Coins;
        }

        private void Update()
        {
            if (_coinPunchTimer > 0f)
            {
                _coinPunchTimer = Mathf.Max(0f, _coinPunchTimer - Time.unscaledDeltaTime * 4.5f);
                float s = 1f + Mathf.Sin(_coinPunchTimer * Mathf.PI) * 0.20f;
                if (coinPillRect != null) coinPillRect.localScale = Vector3.one * s;
                if (shopModalCoinPillRect != null) shopModalCoinPillRect.localScale = Vector3.one * s;
            }
            else
            {
                if (coinPillRect != null && coinPillRect.localScale != Vector3.one)
                    coinPillRect.localScale = Vector3.one;
                if (shopModalCoinPillRect != null && shopModalCoinPillRect.localScale != Vector3.one)
                    shopModalCoinPillRect.localScale = Vector3.one;
            }
        }

        public void OpenUpgradeShop()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayButtonClick();
            if (shopModalPanel != null)
            {
                shopModalPanel.SetActive(true);
                shopModalPanel.transform.SetAsLastSibling();
            }
            RefreshAll();
        }

        public void CloseUpgradeShop()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayButtonClick();
            if (shopModalPanel != null) shopModalPanel.SetActive(false);
        }

        public void OpenCoinPacks()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayButtonClick();
            if (coinPacksModalPanel != null)
            {
                coinPacksModalPanel.SetActive(true);
                coinPacksModalPanel.transform.SetAsLastSibling();
            }
            RefreshCoinLabels();
            RefreshFreeAdCoinsButton();
        }

        public void CloseCoinPacks()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayButtonClick();
            if (coinPacksModalPanel != null) coinPacksModalPanel.SetActive(false);
        }

        public void CloseAllModals()
        {
            if (shopModalPanel != null) shopModalPanel.SetActive(false);
            if (coinPacksModalPanel != null) coinPacksModalPanel.SetActive(false);
        }

        private void HandleGameStateChanged(GameState state)
        {
            bool showCoinHud = (state == GameState.MainMenu || state == GameState.GameOver);
            if (coinHudRoot != null)
            {
                coinHudRoot.SetActive(showCoinHud);
            }

            if (state == GameState.Starting || state == GameState.Playing || state == GameState.RevivePrompt || state == GameState.ReviveCountdown)
            {
                CloseAllModals();
            }
            else
            {
                RefreshAll();
            }
        }

        private void HandleCoinsChanged(int newTotal, int delta)
        {
            _displayedCoins = newTotal;
            if (delta > 0)
            {
                _coinPunchTimer = 1f;
            }
            RefreshAll();
        }

        private void HandleUpgradesChanged()
        {
            RefreshAll();
        }

        private void HandleCoinsGranted(string productId, int coinsGranted)
        {
            if (iapToastText == null || !gameObject.activeInHierarchy) return;
            if (_toastRoutine != null) StopCoroutine(_toastRoutine);
            _toastRoutine = StartCoroutine(ShowToastRoutine($"+{coinsGranted:N0} COINS ADDED!"));
        }

        private IEnumerator ShowToastRoutine(string message)
        {
            iapToastText.gameObject.SetActive(true);
            iapToastText.text = message;
            iapToastText.rectTransform.localScale = Vector3.one * 0.7f;

            float t = 0f;
            while (t < 0.22f)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / 0.22f);
                iapToastText.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.7f, 1.12f, u);
                yield return null;
            }
            iapToastText.rectTransform.localScale = Vector3.one;

            yield return new WaitForSecondsRealtime(1.6f);
            iapToastText.gameObject.SetActive(false);
            _toastRoutine = null;
        }

        private void OnDebugAddCoinsClicked()
        {
            if (EconomyManager.Instance == null) return;

            EconomyManager.Instance.AddCoins(debugAddCoinsAmount);
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayCoinChime();
            }

            if (debugAddCoinsButton != null && gameObject.activeInHierarchy)
            {
                StartCoroutine(PunchRectRoutine(debugAddCoinsButton.GetComponent<RectTransform>(), 0.14f, 0.18f));
            }

            RefreshAll();
        }

        private void OnUpgradeBuyClicked(int cardIndex)
        {
            if (upgradeCards == null || cardIndex < 0 || cardIndex >= upgradeCards.Length) return;
            var eco = EconomyManager.Instance;
            if (eco == null) return;

            UpgradeCardBinding card = upgradeCards[cardIndex];
            if (card == null) return;

            if (eco.TryPurchaseUpgrade(card.upgradeType, out bool wasUnlock))
            {
                int newLevel = eco.GetUpgradeLevel(card.upgradeType);
                int newlyFilledPillIdx = newLevel - 1;

                RefreshAll();

                if (gameObject.activeInHierarchy)
                {
                    if (card.cardRoot != null)
                    {
                        StartCoroutine(PunchRectRoutine(card.cardRoot, wasUnlock ? 0.11f : 0.075f, wasUnlock ? 0.28f : 0.22f));
                    }
                    StartCoroutine(PopNewlyFilledPillRoutine(card, newlyFilledPillIdx, wasUnlock));
                }
            }
            else
            {
                if (AudioManager.Instance != null) AudioManager.Instance.PlayEmptyThud();
                if (!eco.IsUpgradeMaxed(card.upgradeType))
                {
                    OpenCoinPacks();
                }
            }
        }

        private IEnumerator PunchRectRoutine(RectTransform rt, float amplitude, float duration)
        {
            if (rt == null) yield break;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                float s = 1f + Mathf.Sin(u * Mathf.PI) * amplitude;
                rt.localScale = Vector3.one * s;
                yield return null;
            }
            rt.localScale = Vector3.one;
        }

        private IEnumerator PopNewlyFilledPillRoutine(UpgradeCardBinding card, int pillIndex, bool isUnlock)
        {
            if (card == null || card.pillSegments == null || pillIndex < 0 || pillIndex >= card.pillSegments.Length)
                yield break;

            RectTransform pillRt = card.pillSegments[pillIndex];
            UnityEngine.UI.Image pillFill = (card.pillFills != null && pillIndex < card.pillFills.Length)
                ? card.pillFills[pillIndex]
                : null;

            if (pillRt == null) yield break;

            Color targetFill = Color.Lerp(card.accentColor, Color.white, 0.10f);
            float duration = isUnlock ? 0.34f : 0.26f;
            float peakScale = isUnlock ? 1.46f : 1.36f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / duration);

                // Quick elastic punch scale: 1.0 -> peakScale -> slight settle -> 1.0
                float scale;
                if (u < 0.42f)
                {
                    float a = u / 0.42f;
                    scale = Mathf.Lerp(1f, peakScale, 1f - (1f - a) * (1f - a));
                }
                else
                {
                    float b = (u - 0.42f) / 0.58f;
                    float settle = Mathf.Sin(b * Mathf.PI) * 0.08f;
                    scale = Mathf.Lerp(peakScale, 1f, b) - settle;
                }
                pillRt.localScale = Vector3.one * Mathf.Max(0.92f, scale);

                if (pillFill != null)
                {
                    float flash = Mathf.Clamp01(1f - u * 1.6f);
                    pillFill.color = Color.Lerp(targetFill, Color.white, flash * 0.85f);
                }

                yield return null;
            }

            pillRt.localScale = Vector3.one;
            if (pillFill != null) pillFill.color = targetFill;
        }

        private void OnCoinPackClicked(int packIndex)
        {
            if (IAPManager.Instance == null) return;
            IAPManager.Instance.PurchaseCoinPack(packIndex);
        }

        private void OnFreeAdCoinsClicked()
        {
            if (IAPManager.Instance == null) return;
            if (AdManager.Instance == null || !AdManager.Instance.IsRewardedAdReady())
            {
                RefreshFreeAdCoinsButton();
                if (iapToastText != null && gameObject.activeInHierarchy)
                {
                    if (_toastRoutine != null) StopCoroutine(_toastRoutine);
                    _toastRoutine = StartCoroutine(ShowToastRoutine("AD LOADING... TRY AGAIN!"));
                }
                return;
            }
            IAPManager.Instance.WatchAdForFreeCoins((earned, _) => RefreshFreeAdCoinsButton());
        }

        private void RefreshFreeAdCoinsButton()
        {
            if (freeAdCoinsButton == null) return;
            freeAdCoinsButton.interactable = AdManager.Instance != null && AdManager.Instance.IsRewardedAdReady();
        }

        public void RefreshAll()
        {
            SyncDebugVisibility();
            RefreshCoinLabels();
            RefreshUpgradeCards();
            RefreshFreeAdCoinsButton();
        }

        private void RefreshCoinLabels()
        {
            int coins = EconomyManager.Instance != null ? EconomyManager.Instance.Coins : _displayedCoins;
            string formatted = coins.ToString("N0");
            if (coinCountText != null) coinCountText.text = formatted;
            if (shopModalCoinText != null) shopModalCoinText.text = formatted;
        }

        private void RefreshUpgradeCards()
        {
            var eco = EconomyManager.Instance;
            if (eco == null || upgradeCards == null) return;

            int maxLv = eco.MaxUpgradeLevel;

            for (int i = 0; i < upgradeCards.Length; i++)
            {
                UpgradeCardBinding card = upgradeCards[i];
                if (card == null) continue;

                int lv = eco.GetUpgradeLevel(card.upgradeType);
                bool locked = (lv <= 0);
                bool maxed = eco.IsUpgradeMaxed(card.upgradeType);
                bool canAfford = eco.CanAffordUpgrade(card.upgradeType);
                int cost = eco.GetUpgradeCost(card.upgradeType);

                // 1. Card Background, Title & Description (dimmed/desaturated when LOCKED)
                if (card.cardBackground != null)
                {
                    card.cardBackground.color = locked
                        ? Color.Lerp(card.unlockedCardColor, LockedCardBase, 0.78f)
                        : card.unlockedCardColor;
                }

                if (card.titleText != null)
                {
                    card.titleText.color = locked
                        ? Color.Lerp(card.titleColor, LockedTitleTint, 0.62f)
                        : card.titleColor;
                }

                if (card.descriptionText != null)
                {
                    card.descriptionText.color = locked ? LockedDescColor : UnlockedDescColor;
                }

                // 2. Level Badge ("LOCKED" with lock icon vs "LV X / 5")
                if (card.levelBadgeBg != null)
                {
                    card.levelBadgeBg.color = locked ? LockedBadgeBg : card.accentColor;
                }

                if (card.lockIconObject != null)
                {
                    card.lockIconObject.SetActive(locked);
                }

                if (card.levelText != null)
                {
                    card.levelText.text = locked ? "LOCKED" : $"LV {lv} / {maxLv}";
                    // Slight right shift when lock icon is visible on the left of the badge
                    card.levelText.rectTransform.offsetMin = locked ? new Vector2(36f, 0f) : Vector2.zero;
                    card.levelText.rectTransform.offsetMax = locked ? new Vector2(-8f, 0f) : Vector2.zero;
                }

                // 3. Five Segmented Pills (Filled = bright event color + crisp border; Empty = dimmed grey)
                if (card.pillFills != null)
                {
                    Color filledColor = Color.Lerp(card.accentColor, Color.white, 0.10f);
                    Color filledBorder = Color.Lerp(card.accentColor, new Color(0.10f, 0.08f, 0.14f, 1f), 0.50f);
                    Color emptyFill = locked ? EmptyPillFillLocked : EmptyPillFillUnlocked;
                    Color emptyBorder = locked ? EmptyPillBorderLocked : EmptyPillBorderUnlocked;

                    for (int p = 0; p < card.pillFills.Length; p++)
                    {
                        bool isFilled = (!locked && p < lv);
                        if (card.pillFills[p] != null)
                        {
                            card.pillFills[p].color = isFilled ? filledColor : emptyFill;
                        }
                        if (card.pillBorders != null && p < card.pillBorders.Length && card.pillBorders[p] != null)
                        {
                            card.pillBorders[p].color = isFilled ? filledBorder : emptyBorder;
                        }
                    }
                }

                // 4. Action Button ("UNLOCK" + price / "UPGRADE" + price / disabled "MAX")
                if (card.actionLabelText != null)
                {
                    card.actionLabelText.gameObject.SetActive(!maxed);
                    if (!maxed)
                    {
                        card.actionLabelText.text = locked ? "UNLOCK" : "UPGRADE";
                    }
                }

                if (card.priceRowObject != null)
                {
                    card.priceRowObject.SetActive(!maxed);
                }

                if (card.costText != null && !maxed)
                {
                    card.costText.text = cost.ToString("N0");
                }

                if (card.maxLabelText != null)
                {
                    card.maxLabelText.gameObject.SetActive(maxed);
                    card.maxLabelText.text = "MAX";
                }

                if (card.buyButton != null)
                {
                    card.buyButton.interactable = !maxed;
                }

                if (card.buyButtonBg != null)
                {
                    if (maxed)
                        card.buyButtonBg.color = MaxedGold;
                    else if (locked)
                        card.buyButtonBg.color = canAfford ? UnlockAffordableAmber : UnaffordableGray;
                    else
                        card.buyButtonBg.color = canAfford ? AffordableGreen : UnaffordableGray;
                }
            }
        }
    }
}
