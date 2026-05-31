using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace CryingSnow.FarmingIsland
{
    public class OrderBoardWindow : MonoBehaviour
    {
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private Button closeButton;
        [SerializeField] private OrderBoardSlotUI[] orderSlots;

        private OrderBoard orderBoard;

        public void Show(OrderBoard orderBoard, List<OrderBoardOrder> orders)
        {
            gameObject.SetActive(true);
            this.orderBoard = orderBoard;

            if (titleText != null)
                titleText.text = "Доска заказов";

            if (orderSlots != null)
            {
                for (int i = 0; i < orderSlots.Length; i++)
                {
                    if (orderSlots[i] == null) continue;

                    bool hasOrder = i < orders.Count && orders[i] != null;
                    orderSlots[i].gameObject.SetActive(hasOrder);

                    if (hasOrder)
                        orderSlots[i].Initialize(orderBoard, i, orders[i]);
                }
            }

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
    }
}
