using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    public class OrderBoardWindow : MonoBehaviour
    {
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text emptyStateText;
        [SerializeField] private Button closeButton;
        [SerializeField] private OrderBoardSlotUI[] orderSlots;

        private const float EmptyStateRefreshInterval = 0.5f;

        private OrderBoard orderBoard;
        private bool showingEmptyState;
        private float nextEmptyStateRefreshTime;
        private int lastDisplayedSeconds = -1;

        private void Update()
        {
            if (!showingEmptyState || orderBoard == null || Time.unscaledTime < nextEmptyStateRefreshTime) return;

            nextEmptyStateRefreshTime = Time.unscaledTime + EmptyStateRefreshInterval;
            RefreshEmptyStateText();
        }

        public void Show(OrderBoard orderBoard, List<OrderBoardOrder> orders)
        {
            gameObject.SetActive(true);
            this.orderBoard = orderBoard;

            if (titleText != null)
                titleText.text = LocalizationManager.Tr("ui.order_board.title", "\u0414\u043e\u0441\u043a\u0430 \u0437\u0430\u043a\u0430\u0437\u043e\u0432");

            bool hasAnyOrder = false;

            if (orderSlots != null)
            {
                for (int i = 0; i < orderSlots.Length; i++)
                {
                    if (orderSlots[i] == null) continue;

                    bool hasOrder = orders != null && i < orders.Count && orders[i] != null;
                    orderSlots[i].gameObject.SetActive(hasOrder);
                    hasAnyOrder |= hasOrder;

                    if (hasOrder)
                        orderSlots[i].Initialize(orderBoard, i, orders[i]);
                }
            }

            SetEmptyStateVisible(!hasAnyOrder);

            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(Close);
            }
        }

        public void Hide()
        {
            gameObject.SetActive(false);
            orderBoard = null;
            showingEmptyState = false;
            lastDisplayedSeconds = -1;
        }

        private void OnDestroy()
        {
            if (closeButton != null)
                closeButton.onClick.RemoveListener(Close);
        }

        private void Close()
        {
            if (orderBoard != null)
                orderBoard.Close();
        }

        private void SetEmptyStateVisible(bool visible)
        {
            showingEmptyState = visible;
            lastDisplayedSeconds = -1;

            if (emptyStateText != null)
                emptyStateText.gameObject.SetActive(visible);

            if (visible)
                RefreshEmptyStateText();
        }

        private void RefreshEmptyStateText()
        {
            if (emptyStateText == null || orderBoard == null) return;

            int seconds = Mathf.CeilToInt(orderBoard.SecondsUntilNextOrders);
            if (seconds == lastDisplayedSeconds) return;

            lastDisplayedSeconds = seconds;
            emptyStateText.text = LocalizationManager.TrFormat("ui.order_board.next_orders_format", FormatTime(seconds));
        }

        private string FormatTime(int totalSeconds)
        {
            totalSeconds = Mathf.Max(0, totalSeconds);

            int minutes = totalSeconds / 60;
            int seconds = totalSeconds % 60;

            return $"{minutes:00}:{seconds:00}";
        }
    }
}
