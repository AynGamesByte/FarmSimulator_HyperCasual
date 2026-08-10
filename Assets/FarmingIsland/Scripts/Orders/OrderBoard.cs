using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public class OrderBoard : MonoBehaviour
    {
        [SerializeField, Min(1)] private int visibleOrderCount = 3;
        [SerializeField, Min(1f)] private float boardRefreshSeconds = 600f;
        [SerializeField, Min(1f)] private float orderCooldownSeconds = 600f;
        [SerializeField] private List<OrderBoardOrder> orders = new List<OrderBoardOrder>();

        private readonly List<OrderBoardOrder> activeOrders = new List<OrderBoardOrder>();
        private readonly List<OrderBoardOrder> candidateOrders = new List<OrderBoardOrder>();
        private readonly List<string> expiredCooldownKeys = new List<string>();
        private readonly HashSet<string> availableItemIds = new HashSet<string>();
        private readonly HashSet<string> activeOrderKeys = new HashSet<string>();
        private readonly Dictionary<string, float> orderCooldownUntil = new Dictionary<string, float>();

        private PlayerController currentPlayer;
        private OrderBoardWindow currentWindow;
        private float nextRefreshTime;

        public float SecondsUntilNextOrders => Mathf.Max(0f, nextRefreshTime - Time.unscaledTime);

        private void Awake()
        {
            ScheduleNextRefresh();
        }

        private void Update()
        {
            if (Time.unscaledTime < nextRefreshTime) return;

            RefreshActiveOrders(true);
            ScheduleNextRefreshForCurrentState();
            RefreshWindow();
        }

        public void FillVisibleOrders(List<OrderBoardOrder> results)
        {
            RefreshActiveOrders(false);

            results.Clear();
            results.AddRange(activeOrders);
        }

        public bool TryCompleteOrder(
            int orderIndex,
            OrderBoardOrder expectedOrder)
        {
            if (orderIndex < 0 || orderIndex >= activeOrders.Count) return false;

            OrderBoardOrder order = activeOrders[orderIndex];
            if (order == null
                || !ReferenceEquals(order, expectedOrder)
                || !order.IsValid
                || currentPlayer == null)
            {
                return false;
            }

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

            PutOrderOnCooldown(order);
            ReplaceActiveOrder(orderIndex);

            AudioManager.Instance.PlaySFX(AudioID.Cash);
            return true;
        }

        public bool TryReplaceOrder(
            int orderIndex,
            OrderBoardOrder expectedOrder)
        {
            if (orderIndex < 0 || orderIndex >= activeOrders.Count) return false;

            OrderBoardOrder order = activeOrders[orderIndex];
            if (order == null
                || !ReferenceEquals(order, expectedOrder)
                || !order.IsValid)
            {
                return false;
            }

            PutOrderOnCooldown(order);
            ReplaceActiveOrder(orderIndex);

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

            RefreshActiveOrders(false);
            if (activeOrders.Count == 0)
                ScheduleNextRefreshForCurrentState();

            currentWindow = UIManager.Instance.DisplayOrderBoard(this, activeOrders);

            if (currentWindow == null)
                Close();
        }

        private void ReplaceActiveOrder(int orderIndex)
        {
            activeOrders.RemoveAt(orderIndex);

            PurgeExpiredCooldowns();
            RebuildAvailableItemIds();

            OrderBoardOrder replacementOrder = GetRandomAvailableOrder();
            if (replacementOrder != null)
                activeOrders.Insert(Mathf.Min(orderIndex, activeOrders.Count), replacementOrder);

            if (activeOrders.Count == 0)
                ScheduleNextRefreshForCurrentState();

            RefreshWindow();
        }

        private void RefreshActiveOrders(bool rerollVisibleOrders)
        {
            PurgeExpiredCooldowns();
            RebuildAvailableItemIds();

            if (rerollVisibleOrders)
                activeOrders.Clear();
            else
                RemoveUnavailableActiveOrders();

            while (activeOrders.Count > visibleOrderCount)
                activeOrders.RemoveAt(activeOrders.Count - 1);

            while (activeOrders.Count < visibleOrderCount)
            {
                OrderBoardOrder order = GetRandomAvailableOrder();
                if (order == null) break;

                activeOrders.Add(order);
            }
        }

        private void RemoveUnavailableActiveOrders()
        {
            for (int i = activeOrders.Count - 1; i >= 0; i--)
            {
                OrderBoardOrder order = activeOrders[i];
                if (order == null || !IsOrderAvailable(order, false))
                    activeOrders.RemoveAt(i);
            }
        }

        private OrderBoardOrder GetRandomAvailableOrder()
        {
            candidateOrders.Clear();
            RebuildActiveOrderKeys();

            for (int i = 0; i < orders.Count; i++)
            {
                OrderBoardOrder order = orders[i];
                if (!IsOrderAvailable(order, true)) continue;

                string key = order.Key;
                if (activeOrderKeys.Contains(key)) continue;

                candidateOrders.Add(order);
            }

            if (candidateOrders.Count == 0) return null;

            return candidateOrders[Random.Range(0, candidateOrders.Count)];
        }

        private bool IsOrderAvailable(OrderBoardOrder order, bool checkCooldown)
        {
            if (order == null || !order.IsValid || order.Item == null) return false;
            if (!availableItemIds.Contains(order.Item.ItemId)) return false;

            return !checkCooldown || !IsOrderOnCooldown(order);
        }

        private bool IsOrderOnCooldown(OrderBoardOrder order)
        {
            string key = order.Key;
            return !string.IsNullOrEmpty(key) &&
                   orderCooldownUntil.TryGetValue(key, out float cooldownUntil) &&
                   cooldownUntil > Time.unscaledTime;
        }

        private void PutOrderOnCooldown(OrderBoardOrder order)
        {
            if (order == null || string.IsNullOrEmpty(order.Key)) return;

            orderCooldownUntil[order.Key] = Time.unscaledTime + orderCooldownSeconds;
        }

        private void PurgeExpiredCooldowns()
        {
            if (orderCooldownUntil.Count == 0) return;

            expiredCooldownKeys.Clear();

            foreach (KeyValuePair<string, float> cooldown in orderCooldownUntil)
            {
                if (cooldown.Value <= Time.unscaledTime)
                    expiredCooldownKeys.Add(cooldown.Key);
            }

            for (int i = 0; i < expiredCooldownKeys.Count; i++)
                orderCooldownUntil.Remove(expiredCooldownKeys[i]);
        }

        private void RebuildAvailableItemIds()
        {
            availableItemIds.Clear();

            Farm[] farms = FindObjectsByType<Farm>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < farms.Length; i++)
            {
                CropData crop = farms[i] != null ? farms[i].CropData : null;
                if (crop != null && !string.IsNullOrEmpty(crop.ItemId))
                    availableItemIds.Add(crop.ItemId);
            }

            Animal[] animals = FindObjectsByType<Animal>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < animals.Length; i++)
            {
                ItemData product = animals[i] != null ? animals[i].Product : null;
                if (product != null && !string.IsNullOrEmpty(product.ItemId))
                    availableItemIds.Add(product.ItemId);
            }
        }

        private void RebuildActiveOrderKeys()
        {
            activeOrderKeys.Clear();

            for (int i = 0; i < activeOrders.Count; i++)
            {
                OrderBoardOrder order = activeOrders[i];
                if (order != null && !string.IsNullOrEmpty(order.Key))
                    activeOrderKeys.Add(order.Key);
            }
        }

        private void RefreshWindow()
        {
            if (currentWindow != null)
                currentWindow.Show(this, activeOrders);
        }

        private void ScheduleNextRefresh()
        {
            nextRefreshTime = Time.unscaledTime + boardRefreshSeconds;
        }

        private void ScheduleNextRefreshForCurrentState()
        {
            if (activeOrders.Count == 0 && TryGetNextCooldownTime(out float nextCooldownTime))
            {
                nextRefreshTime = Mathf.Max(Time.unscaledTime + 0.1f, nextCooldownTime);
                return;
            }

            ScheduleNextRefresh();
        }

        private bool TryGetNextCooldownTime(out float nextCooldownTime)
        {
            nextCooldownTime = float.PositiveInfinity;
            bool found = false;

            foreach (KeyValuePair<string, float> cooldown in orderCooldownUntil)
            {
                if (cooldown.Value <= Time.unscaledTime) continue;

                if (cooldown.Value < nextCooldownTime)
                    nextCooldownTime = cooldown.Value;

                found = true;
            }

            return found;
        }
    }
}
