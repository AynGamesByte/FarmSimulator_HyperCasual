using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace CryingSnow.FarmingIsland
{
    public class OrderBoardSlotUI : MonoBehaviour
    {
        [SerializeField] private Image iconImage;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text amountText;
        [SerializeField] private TMP_Text rewardText;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private Button sellButton;
        [SerializeField] private Button deleteButton;
        [SerializeField] private TMP_Text sellButtonText;

        private OrderBoard orderBoard;
        private OrderBoardOrder order;
        private int orderIndex;

        private void OnEnable()
        {
            LocalizationManager.LanguageChanged += OnLanguageChanged;
            RefreshStaticText();
        }

        private void OnDisable()
        {
            LocalizationManager.LanguageChanged -= OnLanguageChanged;
        }

        public void Initialize(OrderBoard orderBoard, int orderIndex, OrderBoardOrder order)
        {
            this.orderBoard = orderBoard;
            this.orderIndex = orderIndex;

            CacheButtonReferences();
            SetOrder(order);

            if (sellButton != null)
            {
                sellButton.onClick.RemoveAllListeners();
                sellButton.onClick.AddListener(CompleteOrder);
            }

            if (deleteButton != null)
            {
                deleteButton.transform.SetAsLastSibling();
                deleteButton.interactable = true;
                deleteButton.onClick.RemoveAllListeners();
                deleteButton.onClick.AddListener(ReplaceOrder);
            }
        }

        private void OnDestroy()
        {
            if (sellButton != null)
                sellButton.onClick.RemoveListener(CompleteOrder);

            if (deleteButton != null)
                deleteButton.onClick.RemoveListener(ReplaceOrder);
        }

        private void CompleteOrder()
        {
            if (orderBoard.TryCompleteOrder(orderIndex, out OrderBoardOrder replacementOrder))
            {
                SetOrder(replacementOrder);
                return;
            }

            AudioManager.Instance.PlaySFX(AudioID.UI_Decline);
            RefreshState();
        }

        private void ReplaceOrder()
        {
            if (orderBoard.TryReplaceOrder(orderIndex, out OrderBoardOrder replacementOrder))
            {
                SetOrder(replacementOrder);
                return;
            }

            AudioManager.Instance.PlaySFX(AudioID.UI_Decline);
        }

        private void CacheButtonReferences()
        {
            if (sellButton != null && sellButtonText == null)
                sellButtonText = sellButton.GetComponentInChildren<TMP_Text>(true);

            if (sellButton != null && deleteButton != null && sellButton != deleteButton) return;

            Button[] buttons = GetComponentsInChildren<Button>(true);

            for (int i = 0; i < buttons.Length; i++)
            {
                Button button = buttons[i];
                if (button.name == "SellButton")
                    sellButton = button;
                else if (button.name == "DeleteButton")
                    deleteButton = button;
            }

            if (sellButton != null && sellButtonText == null)
                sellButtonText = sellButton.GetComponentInChildren<TMP_Text>(true);
        }

        private void SetOrder(OrderBoardOrder order)
        {
            this.order = order;
            if (order == null)
            {
                gameObject.SetActive(false);
                return;
            }

            gameObject.SetActive(true);

            if (iconImage != null) iconImage.sprite = order.Item.Icon;
            if (nameText != null) nameText.text = order.DisplayName;
            if (amountText != null) amountText.text = order.Amount.ToAbbreviatedString();
            RefreshReward();

            RefreshState();
        }

        private void RefreshState()
        {
            if (order == null)
            {
                if (sellButton != null) sellButton.interactable = false;
                if (deleteButton != null) deleteButton.interactable = false;
                return;
            }

            int currentAmount = orderBoard.CountPlayerItems(order);
            bool canComplete = currentAmount >= order.Amount;

            if (sellButton != null)
                sellButton.interactable = canComplete;

            if (deleteButton != null)
                deleteButton.interactable = true;

            RefreshReward();

            if (statusText != null)
                statusText.text = $"{currentAmount.ToAbbreviatedString()}/{order.Amount.ToAbbreviatedString()}";
        }

        private void RefreshReward()
        {
            if (rewardText == null || order == null) return;

            int reward = BoosterManager.Instance != null
                ? BoosterManager.Instance.ApplyOrderRewardMultiplier(order.Reward)
                : order.Reward;

            rewardText.text = reward.ToAbbreviatedString();
        }

        private void OnLanguageChanged(GameLanguage _)
        {
            RefreshStaticText();
        }

        private void RefreshStaticText()
        {
            CacheButtonReferences();

            if (sellButtonText != null)
                sellButtonText.text = LocalizationManager.Tr("ui.button.sell", "Sell");
        }
    }
}
