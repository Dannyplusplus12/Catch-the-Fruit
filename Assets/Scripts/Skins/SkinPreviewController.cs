using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatchTheFruit
{
    /// <summary>
    /// Compact Neo-Pop Skin Preview popup when players tap any item inside a Theme Pack card.
    /// Allows inspecting the real sprite up close and equipping or triggering purchase confirmation.
    /// </summary>
    public class SkinPreviewController : MonoBehaviour
    {
        [SerializeField] private GameObject previewModalRoot;
        [SerializeField] private Image previewImage;
        [SerializeField] private Image rarityBadgeBg;
        [SerializeField] private TMP_Text rarityText;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text typeText;
        [SerializeField] private Button actionButton;
        [SerializeField] private Image actionButtonBg;
        [SerializeField] private TMP_Text actionLabel;
        [SerializeField] private Button closeButton;

        private SkinItemDefinition _currentItem;
        private System.Action<SkinItemDefinition> _onBuyRequested;

        private void Awake()
        {
            if (closeButton != null)
            {
                closeButton.onClick.AddListener(Close);
            }
            if (actionButton != null)
            {
                actionButton.onClick.AddListener(OnActionClicked);
            }
            if (previewModalRoot != null)
            {
                previewModalRoot.SetActive(false);
            }
        }

        public void Show(SkinItemDefinition item, System.Action<SkinItemDefinition> onBuyRequested)
        {
            if (item == null || previewModalRoot == null) return;
            _currentItem = item;
            _onBuyRequested = onBuyRequested;

            if (previewImage != null)
            {
                previewImage.sprite = item.previewIcon;
                previewImage.preserveAspect = true;
                previewImage.enabled = item.previewIcon != null;
            }

            if (titleText != null) titleText.text = item.displayName;
            if (typeText != null) typeText.text = GetTypeLabel(item.itemType);

            Color rCol = GachaRevealAnimator.GetRarityColor(item.rarity, false);
            if (rarityBadgeBg != null) rarityBadgeBg.color = rCol;
            if (rarityText != null) rarityText.text = item.rarity.ToString().ToUpperInvariant();

            RefreshActionState();

            previewModalRoot.SetActive(true);
            previewModalRoot.transform.SetAsLastSibling();
            AudioManager.Instance?.PlayStickerTap();
        }

        public void Close()
        {
            if (previewModalRoot != null) previewModalRoot.SetActive(false);
            _currentItem = null;
            AudioManager.Instance?.PlayButtonClick();
        }

        private void RefreshActionState()
        {
            if (_currentItem == null || actionButton == null) return;
            var skinMgr = SkinManager.Instance;
            bool owned = skinMgr != null && skinMgr.IsItemOwned(_currentItem.itemId);
            bool equipped = owned && skinMgr.GetEquippedItemId(_currentItem.itemType) == _currentItem.itemId;

            if (equipped)
            {
                actionButton.interactable = false;
                if (actionButtonBg != null) actionButtonBg.color = new Color(1.00f, 0.80f, 0.12f, 1f);
                if (actionLabel != null) actionLabel.text = "EQUIPPED";
            }
            else if (owned)
            {
                actionButton.interactable = true;
                if (actionButtonBg != null) actionButtonBg.color = new Color(0.11f, 0.78f, 0.38f, 1f);
                if (actionLabel != null) actionLabel.text = "EQUIP";
            }
            else if (_currentItem.source == SkinSource.GachaOnly)
            {
                actionButton.interactable = false;
                if (actionButtonBg != null) actionButtonBg.color = new Color(0.36f, 0.39f, 0.45f, 1f);
                if (actionLabel != null) actionLabel.text = "GACHA ONLY";
            }
            else
            {
                actionButton.interactable = true;
                if (actionButtonBg != null) actionButtonBg.color = new Color(0.00f, 0.72f, 0.92f, 1f);
                if (actionLabel != null) actionLabel.text = _currentItem.GetEffectiveSinglePriceLabel();
            }
        }

        private void OnActionClicked()
        {
            if (_currentItem == null) return;
            var skinMgr = SkinManager.Instance;
            bool owned = skinMgr != null && skinMgr.IsItemOwned(_currentItem.itemId);

            if (owned)
            {
                skinMgr.EquipItem(_currentItem);
                AudioManager.Instance?.PlayEventUnlock();
                RefreshActionState();
            }
            else
            {
                SkinItemDefinition itemToBuy = _currentItem;
                if (previewModalRoot != null) previewModalRoot.SetActive(false);
                _onBuyRequested?.Invoke(itemToBuy);
            }
        }

        private static string GetTypeLabel(SkinItemType type)
        {
            switch (type)
            {
                case SkinItemType.Basket: return "BASKET SKIN";
                case SkinItemType.FruitSet: return "FRUIT SET";
                case SkinItemType.Background: return "BACKGROUND";
                case SkinItemType.CashOutFX: return "CASH-OUT FX";
                default: return "SKIN";
            }
        }
    }
}
