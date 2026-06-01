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

        private OrderBoard orderBoard;
        private OrderBoardOrder order;
        private int orderIndex;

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
            Debug.Log($"[OrderBoard] ReplaceOrder requested for slot {orderIndex}. Current order: {order?.DisplayName}");
            if (orderBoard.TryReplaceOrder(orderIndex, out OrderBoardOrder replacementOrder))
            {
                Debug.Log($"[OrderBoard] Successfully replaced with: {replacementOrder?.DisplayName}");
                SetOrder(replacementOrder);
                return;
            }

            Debug.LogWarning("[OrderBoard] ReplaceOrder failed in OrderBoard logic.");
            AudioManager.Instance.PlaySFX(AudioID.UI_Decline);
        }

        private void CacheButtonReferences()
        {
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
        }

        private void SetOrder(OrderBoardOrder order)
        {
            this.order = order;
            if (order == null) return;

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
    }
}
