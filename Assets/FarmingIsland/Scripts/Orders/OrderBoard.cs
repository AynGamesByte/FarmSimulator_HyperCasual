using System;
using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public class OrderBoard : MonoBehaviour
    {
        private static readonly HashSet<string> ExcludedItemIds =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "Coin",
                "Wood",
                "Stone"
            };

        [SerializeField, Min(1)] private int visibleOrderCount = 3;
        [SerializeField, Min(1f)] private float orderCooldownSeconds = 600f;
        [SerializeField, Range(1f, 2f)] private float minimumRewardMultiplier = 1.25f;
        [SerializeField, Range(1f, 2f)] private float maximumRewardMultiplier = 1.4f;
        [SerializeField, Min(0f)] private float amountScalePerLevel = 0.025f;
        [SerializeField, Range(0f, 1f)] private float maximumAmountScale = 0.35f;

        [Tooltip("Legacy values are used as the base quantities for familiar resources. New resources are added automatically.")]
        [SerializeField] private List<OrderBoardOrder> orders =
            new List<OrderBoardOrder>();

        [Header("Interaction")]
        [SerializeField] private string interactionLabelOverride;
        [SerializeField] private Transform interactionPoint;

        private readonly List<OrderBoardOrder> activeOrders =
            new List<OrderBoardOrder>();
        private readonly List<ItemData> catalogItems = new List<ItemData>();
        private readonly List<ItemData> candidateItems = new List<ItemData>();
        private readonly HashSet<string> catalogItemIds =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> availableItemIds =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> activeItemIds =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> productionOutputItemIds =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, float> orderCooldownUntil =
            new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
        private readonly List<string> expiredCooldownKeys = new List<string>();

        private PlayerController currentPlayer;
        private OrderBoardWindow currentWindow;
        private OrderBoardProgressData progress;
        private bool catalogBuilt;
        private bool progressLoaded;

        private void Awake()
        {
            BuildCatalog();
        }

        private void OnDisable()
        {
            PlayerInteraction.Unregister(this);
            Close();
        }

        public void FillVisibleOrders(List<OrderBoardOrder> results)
        {
            RefreshActiveOrders();

            results.Clear();
            results.AddRange(activeOrders);
        }

        public bool TryCompleteOrder(
            int orderIndex,
            OrderBoardOrder expectedOrder)
        {
            if (!TryGetExpectedOrder(orderIndex, expectedOrder, out OrderBoardOrder order)
                || currentPlayer == null)
            {
                return false;
            }

            Inventory inventory = currentPlayer.Inventory;
            string itemId = order.Item.ItemId;
            if (inventory == null || inventory.CountItem(itemId) < order.Amount)
                return false;

            int reward = EconomyModifiers.GetOrderCoinReward(
                order.Reward);

            inventory.SubtractItem(itemId, order.Amount);
            IslandManager.Instance.Coin += reward;
            QuestEvents.ReportPlayerItemProgress(
                QuestType.SellItem,
                itemId,
                order.Amount);
            QuestEvents.ReportPlayerAction(QuestType.SellItem, order.Amount);
            QuestEvents.ReportPlayerAction(QuestType.CompleteOrder);
            QuestEvents.ReportPlayerAction(QuestType.EarnCoins, reward);

            PutOrderOnCooldown(order);
            ReplaceActiveOrder(orderIndex);

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlaySFX(AudioID.Cash);

            return true;
        }

        public bool TryReplaceOrder(
            int orderIndex,
            OrderBoardOrder expectedOrder)
        {
            if (!TryGetExpectedOrder(orderIndex, expectedOrder, out OrderBoardOrder order))
                return false;

            PutOrderOnCooldown(order);
            ReplaceActiveOrder(orderIndex);

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlaySFX(AudioID.UI_Select);

            return true;
        }

        public int CountPlayerItems(OrderBoardOrder order)
        {
            if (order == null || order.Item == null || currentPlayer == null)
                return 0;

            return currentPlayer.Inventory != null
                ? currentPlayer.Inventory.CountItem(order.Item.ItemId)
                : 0;
        }

        public void Close()
        {
            bool wasOpen = currentWindow != null
                && currentWindow.gameObject.activeSelf;

            if (currentWindow != null)
            {
                currentWindow.Hide();
                currentWindow = null;
            }

            if (wasOpen && currentPlayer != null)
            {
                currentPlayer.IsControllable = true;
            }
            currentPlayer = null;

            if (wasOpen && UIManager.Instance != null)
            {
                UIManager.Instance.ToggleHUD(true);
                UIManager.Instance.SetActiveJoystick(true);
            }

            PlayerInteraction.Resume(this);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;

            currentPlayer = other.GetComponent<PlayerController>();
            if (currentPlayer == null) return;

            RegisterInteraction(currentPlayer);
        }

        private void OnTriggerExit(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            PlayerInteraction.Unregister(this);
            Close();
        }

        private void RegisterInteraction(PlayerController player)
        {
            PlayerInteraction.Register(
                this,
                player,
                interactionPoint,
                () => PlayerInteraction.ResolveLabel(
                    interactionLabelOverride,
                    LocalizationManager.Tr(
                        "ui.order_board.title",
                        "Доска заказов")),
                () =>
                {
                    currentPlayer = player;
                    Open();
                });
        }

        private void Open()
        {
            if (currentWindow != null || currentPlayer == null) return;

            currentPlayer.IsControllable = false;
            UIManager.Instance.ReleaseJoystick();
            UIManager.Instance.ToggleHUD(false);
            UIManager.Instance.SetActiveJoystick(false);

            RefreshActiveOrders();
            currentWindow = UIManager.Instance.DisplayOrderBoard(this, activeOrders);

            if (currentWindow == null)
                Close();
        }

        private bool TryGetExpectedOrder(
            int orderIndex,
            OrderBoardOrder expectedOrder,
            out OrderBoardOrder order)
        {
            order = null;
            if (orderIndex < 0 || orderIndex >= activeOrders.Count)
                return false;

            order = activeOrders[orderIndex];
            return order != null
                && ReferenceEquals(order, expectedOrder)
                && order.IsValid;
        }

        private void ReplaceActiveOrder(int orderIndex)
        {
            if (orderIndex < 0 || orderIndex >= activeOrders.Count)
                return;

            activeOrders[orderIndex] = null;
            PurgeExpiredCooldowns();
            RebuildAvailableItemIds();
            activeOrders[orderIndex] = GenerateOrder();

            SaveProgress();
            RefreshWindow();
        }

        private void RefreshActiveOrders()
        {
            BuildCatalog();
            if (!TryLoadProgress())
                return;

            PurgeExpiredCooldowns();
            RebuildAvailableItemIds();
            EnsureSlotCount();

            bool changed = false;
            for (int i = 0; i < activeOrders.Count; i++)
            {
                OrderBoardOrder order = activeOrders[i];
                if (order != null && order.IsValid)
                    continue;

                activeOrders[i] = GenerateOrder();
                changed |= activeOrders[i] != null;
            }

            if (changed)
                SaveProgress();
        }

        private bool TryLoadProgress()
        {
            if (progressLoaded)
                return true;

            if (IslandManager.Instance == null)
                return false;

            progress = IslandManager.Instance.LoadOrderBoardProgressData();
            progressLoaded = true;
            activeOrders.Clear();

            if (progress != null && progress.ActiveOrders != null)
            {
                for (int i = 0;
                     i < progress.ActiveOrders.Count && activeOrders.Count < visibleOrderCount;
                     i++)
                {
                    OrderBoardOrderSaveData savedOrder = progress.ActiveOrders[i];
                    if (savedOrder == null || !savedOrder.IsValid)
                        continue;

                    ItemData item = ItemDatabase.GetItemDataById(savedOrder.ItemId);
                    if (item == null || !IsCatalogItem(item))
                        continue;

                    activeOrders.Add(new OrderBoardOrder(
                        item,
                        savedOrder.Amount,
                        savedOrder.Reward));
                }
            }

            return true;
        }

        private void EnsureSlotCount()
        {
            while (activeOrders.Count > visibleOrderCount)
                activeOrders.RemoveAt(activeOrders.Count - 1);

            while (activeOrders.Count < visibleOrderCount)
                activeOrders.Add(null);
        }

        private OrderBoardOrder GenerateOrder()
        {
            ItemData item = ChooseCandidate(
                allowCooldown: false,
                allowActiveDuplicate: false);

            if (item == null)
            {
                item = ChooseCandidate(
                    allowCooldown: true,
                    allowActiveDuplicate: false);
            }

            if (item == null)
            {
                item = ChooseCandidate(
                    allowCooldown: false,
                    allowActiveDuplicate: true);
            }

            if (item == null)
            {
                item = ChooseCandidate(
                    allowCooldown: true,
                    allowActiveDuplicate: true);
            }

            if (item == null)
                return null;

            int amount = RollAmount(item);
            int reward = RollReward(item, amount);
            return new OrderBoardOrder(item, amount, reward);
        }

        private ItemData ChooseCandidate(
            bool allowCooldown,
            bool allowActiveDuplicate)
        {
            candidateItems.Clear();
            RebuildActiveItemIds();

            for (int i = 0; i < catalogItems.Count; i++)
            {
                ItemData item = catalogItems[i];
                if (item == null || !availableItemIds.Contains(item.ItemId))
                    continue;

                if (!allowActiveDuplicate && activeItemIds.Contains(item.ItemId))
                    continue;

                if (!allowCooldown && IsItemOnCooldown(item.ItemId))
                    continue;

                candidateItems.Add(item);
            }

            return candidateItems.Count > 0
                ? candidateItems[UnityEngine.Random.Range(0, candidateItems.Count)]
                : null;
        }

        private int RollAmount(ItemData item)
        {
            int baseAmount = GetLegacyBaseAmount(item.ItemId);
            if (baseAmount <= 0)
                baseAmount = CalculateDefaultBaseAmount(item.Price);

            int playerLevel = ExperienceManager.Instance != null
                ? Mathf.Max(1, ExperienceManager.Instance.Level)
                : 1;
            float levelScale = 1f + Mathf.Min(
                maximumAmountScale,
                (playerLevel - 1) * amountScalePerLevel);
            float variation = UnityEngine.Random.Range(0.85f, 1.16f);

            int rolledAmount = Mathf.Max(
                1,
                Mathf.RoundToInt(baseAmount * levelScale * variation));
            return RoundAmount(rolledAmount);
        }

        private int RollReward(ItemData item, int amount)
        {
            int marketValue = Mathf.Max(1, item.Price) * Mathf.Max(1, amount);
            float minimum = Mathf.Max(
                1.05f,
                Mathf.Min(minimumRewardMultiplier, maximumRewardMultiplier));
            float maximum = Mathf.Max(
                minimum,
                Mathf.Max(minimumRewardMultiplier, maximumRewardMultiplier));
            int rawReward = Mathf.CeilToInt(
                marketValue * UnityEngine.Random.Range(minimum, maximum));

            int roundingStep = rawReward >= 1000
                ? 50
                : rawReward >= 100
                    ? 10
                    : 5;
            return Mathf.Max(
                roundingStep,
                Mathf.CeilToInt(rawReward / (float)roundingStep) * roundingStep);
        }

        private int GetLegacyBaseAmount(string itemId)
        {
            if (orders == null || string.IsNullOrWhiteSpace(itemId))
                return 0;

            for (int i = 0; i < orders.Count; i++)
            {
                OrderBoardOrder template = orders[i];
                if (template != null
                    && template.Item != null
                    && string.Equals(
                        template.Item.ItemId,
                        itemId,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return Mathf.Max(1, template.Amount);
                }
            }

            return 0;
        }

        private static int CalculateDefaultBaseAmount(int price)
        {
            if (price <= 6) return 20;
            if (price <= 12) return 18;
            if (price <= 20) return 15;
            if (price <= 50) return 10;
            if (price <= 100) return 6;
            if (price <= 400) return 4;
            return 3;
        }

        private static int RoundAmount(int amount)
        {
            if (amount >= 20)
                return Mathf.Max(5, Mathf.RoundToInt(amount / 5f) * 5);

            if (amount >= 10)
                return Mathf.Max(2, Mathf.RoundToInt(amount / 2f) * 2);

            return Mathf.Max(1, amount);
        }

        private void BuildCatalog()
        {
            if (catalogBuilt) return;

            catalogBuilt = true;
            catalogItems.Clear();
            catalogItemIds.Clear();
            productionOutputItemIds.Clear();

            ProductionRecipeData[] recipes =
                Resources.LoadAll<ProductionRecipeData>("ProductionRecipes");
            for (int i = 0; i < recipes.Length; i++)
            {
                IReadOnlyList<ProductionItemStack> outputs = recipes[i] != null
                    ? recipes[i].Outputs
                    : null;
                if (outputs == null) continue;

                for (int j = 0; j < outputs.Count; j++)
                {
                    ProductionItemStack output = outputs[j];
                    if (output != null && output.IsValid)
                        productionOutputItemIds.Add(output.Item.ItemId);
                }
            }

            ItemData[] items = Resources.LoadAll<ItemData>("Items");
            for (int i = 0; i < items.Length; i++)
            {
                ItemData item = items[i];
                if (!IsCatalogItem(item)) continue;
                if (!catalogItemIds.Add(item.ItemId)) continue;

                catalogItems.Add(item);
            }

            catalogItems.Sort((left, right) => string.Compare(
                left != null ? left.ItemId : string.Empty,
                right != null ? right.ItemId : string.Empty,
                StringComparison.OrdinalIgnoreCase));
        }

        private bool IsCatalogItem(ItemData item)
        {
            return item != null
                && !string.IsNullOrWhiteSpace(item.ItemId)
                && item.CanBeSold
                && item.Price > 0
                && !ExcludedItemIds.Contains(item.ItemId)
                && !productionOutputItemIds.Contains(item.ItemId);
        }

        private void RebuildAvailableItemIds()
        {
            availableItemIds.Clear();

            if (IslandManager.Instance != null)
            {
                List<string> discoveredIds =
                    IslandManager.Instance.LoadDiscoveredItemIds();
                for (int i = 0; i < discoveredIds.Count; i++)
                {
                    if (!string.IsNullOrWhiteSpace(discoveredIds[i]))
                        availableItemIds.Add(discoveredIds[i]);
                }
            }

            Inventory inventory = currentPlayer != null
                ? currentPlayer.Inventory
                : null;
            if (inventory != null && inventory.Items != null)
            {
                for (int i = 0; i < inventory.Items.Count; i++)
                {
                    Item stack = inventory.Items[i];
                    if (stack != null && !string.IsNullOrWhiteSpace(stack.ItemId))
                        availableItemIds.Add(stack.ItemId);
                }
            }

            Farm[] farms = FindObjectsByType<Farm>(
                FindObjectsInactive.Exclude,
                FindObjectsSortMode.None);
            for (int i = 0; i < farms.Length; i++)
            {
                CropData crop = farms[i] != null ? farms[i].CropData : null;
                if (crop != null && !string.IsNullOrWhiteSpace(crop.ItemId))
                    availableItemIds.Add(crop.ItemId);
            }

            Animal[] animals = FindObjectsByType<Animal>(
                FindObjectsInactive.Exclude,
                FindObjectsSortMode.None);
            for (int i = 0; i < animals.Length; i++)
            {
                ItemData product = animals[i] != null ? animals[i].Product : null;
                if (product != null && !string.IsNullOrWhiteSpace(product.ItemId))
                    availableItemIds.Add(product.ItemId);
            }
        }

        private void RebuildActiveItemIds()
        {
            activeItemIds.Clear();
            for (int i = 0; i < activeOrders.Count; i++)
            {
                OrderBoardOrder order = activeOrders[i];
                if (order != null && order.Item != null)
                    activeItemIds.Add(order.Item.ItemId);
            }
        }

        private bool IsItemOnCooldown(string itemId)
        {
            return !string.IsNullOrWhiteSpace(itemId)
                && orderCooldownUntil.TryGetValue(itemId, out float cooldownUntil)
                && cooldownUntil > Time.unscaledTime;
        }

        private void PutOrderOnCooldown(OrderBoardOrder order)
        {
            if (order == null || order.Item == null) return;

            orderCooldownUntil[order.Item.ItemId] =
                Time.unscaledTime + orderCooldownSeconds;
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

        private void SaveProgress()
        {
            if (progress == null) return;

            progress.ActiveOrders.Clear();
            for (int i = 0; i < activeOrders.Count; i++)
            {
                OrderBoardOrder order = activeOrders[i];
                if (order == null || !order.IsValid) continue;

                progress.ActiveOrders.Add(new OrderBoardOrderSaveData(
                    order.Item.ItemId,
                    order.Amount,
                    order.Reward));
            }
        }

        private void RefreshWindow()
        {
            if (currentWindow != null)
                currentWindow.Show(this, activeOrders);
        }
    }
}
