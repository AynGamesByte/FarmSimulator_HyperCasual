using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public class OrderBoard : MonoBehaviour
    {
        [SerializeField, Min(1)] private int visibleOrderCount = 3;
        [SerializeField] private bool randomizeOrdersOnOpen;
        [SerializeField] private List<OrderBoardOrder> orders = new List<OrderBoardOrder>();

        private readonly List<OrderBoardOrder> activeOrders = new List<OrderBoardOrder>();
        private PlayerController currentPlayer;
        private OrderBoardWindow currentWindow;
        private int nextOrderIndex;

        public void FillVisibleOrders(List<OrderBoardOrder> results)
        {
            EnsureActiveOrders();

            results.Clear();
            results.AddRange(activeOrders);
        }

        public bool TryCompleteOrder(int orderIndex, out OrderBoardOrder replacementOrder)
        {
            replacementOrder = null;

            if (orderIndex < 0 || orderIndex >= activeOrders.Count) return false;

            OrderBoardOrder order = activeOrders[orderIndex];
            if (order == null || !order.IsValid || currentPlayer == null) return false;

            Inventory inventory = currentPlayer.Inventory;
            string itemId = order.Item.ItemId;

            if (inventory.CountItem(itemId) < order.Amount)
                return false;

            int reward = BoosterManager.Instance != null
                ? BoosterManager.Instance.ApplyOrderRewardMultiplier(order.Reward)
                : order.Reward;

            inventory.SubtractItem(itemId, order.Amount);
            IslandManager.Instance.Coin += reward;
            QuestEvents.Report(QuestType.SellItem, order.Amount);
            QuestEvents.Report(QuestType.CompleteOrder);
            QuestEvents.Report(QuestType.EarnCoins, reward);

            replacementOrder = GetNextValidOrder();
            activeOrders[orderIndex] = replacementOrder;

            AudioManager.Instance.PlaySFX(AudioID.Cash);
            return true;
        }

        public bool TryReplaceOrder(int orderIndex, out OrderBoardOrder replacementOrder)
        {
            replacementOrder = null;

            if (orderIndex < 0 || orderIndex >= activeOrders.Count) return false;

            replacementOrder = GetNextValidOrder();

            if (replacementOrder == null) return false;

            activeOrders[orderIndex] = replacementOrder;
            AudioManager.Instance.PlaySFX(AudioID.UI_Select);
            return true;
        }

        public int CountPlayerItems(OrderBoardOrder order)
        {
            if (order == null || order.Item == null || currentPlayer == null) return 0;
            return currentPlayer.Inventory.CountItem(order.Item.ItemId);
        }

        public void Close()
        {
            if (currentWindow != null)
            {
                currentWindow.Hide();
                currentWindow = null;
            }

            if (currentPlayer != null)
            {
                currentPlayer.IsControllable = true;
                currentPlayer = null;
            }

            UIManager.Instance.ToggleHUD(true);
            UIManager.Instance.SetActiveJoystick(true);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;

            currentPlayer = other.GetComponent<PlayerController>();
            if (currentPlayer == null) return;

            Open();
        }

        private void OnTriggerExit(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            Close();
        }

        private void Open()
        {
            if (currentWindow != null) return;

            currentPlayer.IsControllable = false;
            UIManager.Instance.ReleaseJoystick();
            UIManager.Instance.ToggleHUD(false);
            UIManager.Instance.SetActiveJoystick(false);

            EnsureActiveOrders();
            currentWindow = UIManager.Instance.DisplayOrderBoard(this, activeOrders);

            if (currentWindow == null)
                Close();
        }

        private void EnsureActiveOrders()
        {
            while (activeOrders.Count > visibleOrderCount)
                activeOrders.RemoveAt(activeOrders.Count - 1);

            while (activeOrders.Count < visibleOrderCount)
            {
                OrderBoardOrder order = GetNextValidOrder();
                if (order == null) break;

                activeOrders.Add(order);
            }
        }

        private OrderBoardOrder GetNextValidOrder()
        {
            if (orders.Count == 0) return null;

            int randomStartIndex = Random.Range(0, orders.Count);

            for (int i = 0; i < orders.Count; i++)
            {
                int index = randomizeOrdersOnOpen
                    ? (randomStartIndex + i) % orders.Count
                    : nextOrderIndex;

                if (!randomizeOrdersOnOpen)
                    nextOrderIndex = (nextOrderIndex + 1) % orders.Count;

                OrderBoardOrder order = orders[index];
                if (order != null && order.IsValid)
                    return order;
            }

            return null;
        }
    }
}
