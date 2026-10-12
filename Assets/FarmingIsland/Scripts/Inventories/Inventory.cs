using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public class Inventory : MonoBehaviour
    {
        private const int DefaultPlayerMaxSlots = 18;

        [SerializeField, Tooltip("Maximum number of item slots/stacks. 0 uses the player default for Player objects and unlimited for others.")]
        private int maxUniqueItems;

        public List<Item> Items { get; private set; } = new List<Item>();
        public int MaxSlots => maxUniqueItems > 0 ? maxUniqueItems : GetDefaultMaxSlots();
        public int MaxUniqueItems => MaxSlots;
        public bool HasSlotLimit => MaxSlots > 0;
        public bool HasUniqueItemLimit => HasSlotLimit;
        public bool IsFull => HasSlotLimit && Items.Count >= MaxSlots;

        // Calculate the total amount of all items in the inventory
        public int SumItems() => Items.Sum(i => i.Amount);

        // Retrieve the amount of a specific item by its ID
        public int CountItem(string itemId)
        {
            if (UsesCoreResourceWallet(itemId))
                return IslandManager.Instance.GetCoreResourceAmount(itemId);

            int amount = 0;

            for (int i = 0; i < Items.Count; i++)
            {
                if (Items[i].ItemId == itemId)
                    amount += Items[i].Amount;
            }

            return amount;
        }

        public bool CanAddItem(string itemId, int amount = 1)
        {
            if (string.IsNullOrEmpty(itemId)) return false;
            if (UsesCoreResourceWallet(itemId)) return true;
            if (amount <= 0) return FindItem(itemId) != null || !IsFull;

            return GetAddableAmount(itemId, amount) >= amount;
        }

        public bool CanAddItems(
            IReadOnlyDictionary<string, int> itemAmounts)
        {
            if (itemAmounts == null || itemAmounts.Count == 0) return true;
            if (!HasSlotLimit) return true;

            int freeSlots = Mathf.Max(0, MaxSlots - Items.Count);

            foreach (KeyValuePair<string, int> entry in itemAmounts)
            {
                if (string.IsNullOrEmpty(entry.Key) || entry.Value <= 0)
                    return false;

                if (UsesCoreResourceWallet(entry.Key))
                    continue;

                int remainingAmount = entry.Value;
                int maxStackSize = GetMaxStackSize(entry.Key);

                for (int i = 0; i < Items.Count && remainingAmount > 0; i++)
                {
                    if (Items[i].ItemId != entry.Key) continue;

                    int freeAmount = maxStackSize == int.MaxValue
                        ? remainingAmount
                        : Mathf.Max(0, maxStackSize - Items[i].Amount);
                    remainingAmount -= Mathf.Min(remainingAmount, freeAmount);
                }

                if (remainingAmount <= 0) continue;

                int requiredSlots = maxStackSize == int.MaxValue
                    ? 1
                    : Mathf.CeilToInt((float)remainingAmount / maxStackSize);
                freeSlots -= requiredSlots;

                if (freeSlots < 0)
                    return false;
            }

            return true;
        }

        public int GetAddableAmount(string itemId, int maxAmount = int.MaxValue)
        {
            if (string.IsNullOrEmpty(itemId) || maxAmount <= 0) return 0;
            if (UsesCoreResourceWallet(itemId)) return maxAmount;

            int maxStackSize = GetMaxStackSize(itemId);
            int addableAmount = 0;

            for (int i = 0; i < Items.Count; i++)
            {
                if (Items[i].ItemId != itemId) continue;

                int freeAmount = maxStackSize == int.MaxValue
                    ? int.MaxValue
                    : Mathf.Max(0, maxStackSize - Items[i].Amount);

                addableAmount = AddClamped(addableAmount, freeAmount, maxAmount);
                if (addableAmount >= maxAmount) return maxAmount;
            }

            int freeSlots = HasSlotLimit ? Mathf.Max(0, MaxSlots - Items.Count) : int.MaxValue;
            if (freeSlots <= 0) return addableAmount;
            if (!HasSlotLimit) return maxAmount;

            if (maxStackSize == int.MaxValue)
                return maxAmount;

            for (int i = 0; i < freeSlots && addableAmount < maxAmount; i++)
            {
                addableAmount = AddClamped(addableAmount, maxStackSize, maxAmount);
            }

            return addableAmount;
        }

        private string inventoryId;
        private IslandManager saveEventSource;

        public bool IsInitialized { get; private set; }

        private void OnEnable()
        {
            if (gameObject.CompareTag("Player"))
            {
                ToolProgression.Changed += HandleToolProgressionChanged;
                SpecialGoodsProgression.Changed += HandleSpecialGoodsChanged;
            }
        }

        private void OnDisable()
        {
            ToolProgression.Changed -= HandleToolProgressionChanged;
            SpecialGoodsProgression.Changed -= HandleSpecialGoodsChanged;
        }

        private System.Collections.IEnumerator Start()
        {
            while (IslandManager.Instance == null || !IslandManager.Instance.IsGameDataLoaded)
                yield return null;
            saveEventSource = IslandManager.Instance;

            // Generate a unique inventory ID based on the object's name and parent name
            inventoryId = $"{gameObject.name} {(transform.parent != null ? transform.parent.name : "")}";

            ApplyPlayerInventoryCapacity(updateUi: false);

            bool isPlayerInventory = gameObject.CompareTag("Player");

            // Load saved inventory data
            var loadedInventoryData = saveEventSource.LoadInventoryData(inventoryId);
            if (loadedInventoryData != null)
            {
                Items = loadedInventoryData.Items ?? new List<Item>();
            }

            if (isPlayerInventory)
                MigrateCoreResourcesFromPlayerInventory();

            NormalizeStacks();

            // Update UI if this inventory belongs to a player
            if (isPlayerInventory && UIManager.Instance != null)
                UIManager.Instance.UpdateInventory(this);

            saveEventSource.OnSaveGame += SaveProgress;

            IsInitialized = true;
        }

        private void OnDestroy()
        {
            if (saveEventSource != null)
                saveEventSource.OnSaveGame -= SaveProgress;
        }

        private void SaveProgress(GameData gameData)
        {
            var savedInventoryData = gameData.InventoryDatabase.FirstOrDefault(
                db => db.InventoryId == inventoryId);
            if (savedInventoryData != null)
            {
                savedInventoryData.Items = Items;
                return;
            }

            gameData.InventoryDatabase.Add(new InventoryData(inventoryId, Items));
        }

        /// <summary>
        /// Adds items to existing stacks first, then creates new stacks when stack limits require it.
        /// </summary>
        /// <param name="itemId">The unique identifier of the item to be added.</param>
        /// <param name="amount">The amount of the item to be added. Default is 1.</param>
        public bool AddItem(string itemId, int amount = 1)
        {
            return TryAddItem(itemId, amount);
        }

        public bool TryAddItem(string itemId, int amount = 1)
        {
            return TryAddItemInternal(
                itemId,
                amount,
                reportCollection: true,
                reportManualCollection: true);
        }

        public int AddItemUpTo(string itemId, int requestedAmount)
        {
            return AddItemUpToInternal(
                itemId,
                requestedAmount,
                reportCollection: true,
                reportManualCollection: true);
        }

        /// <summary>
        /// Adds production output while preserving item discovery and quest
        /// progress. Production experience is awarded by the producing system
        /// per completed batch instead of per output item.
        /// </summary>
        public bool TryAddProducedItem(string itemId, int amount = 1)
        {
            return TryAddItemInternal(
                itemId,
                amount,
                reportCollection: true,
                reportManualCollection: false);
        }

        public int AddProducedItemUpTo(string itemId, int requestedAmount)
        {
            return AddItemUpToInternal(
                itemId,
                requestedAmount,
                reportCollection: true,
                reportManualCollection: false);
        }

        /// <summary>
        /// Adds an item granted by a reward without counting it as gathered
        /// gameplay progress or granting collection experience.
        /// </summary>
        public bool TryAddRewardItem(string itemId, int amount = 1)
        {
            return TryAddItemInternal(
                itemId,
                amount,
                reportCollection: false,
                reportManualCollection: false);
        }

        private int AddItemUpToInternal(
            string itemId,
            int requestedAmount,
            bool reportCollection,
            bool reportManualCollection)
        {
            int amount = GetAddableAmount(itemId, requestedAmount);
            if (amount <= 0)
                return 0;

            return TryAddItemInternal(
                itemId,
                amount,
                reportCollection,
                reportManualCollection)
                ? amount
                : 0;
        }

        private bool TryAddItemInternal(
            string itemId,
            int amount,
            bool reportCollection,
            bool reportManualCollection)
        {
            if (string.IsNullOrEmpty(itemId)) return false;

            if (UsesCoreResourceWallet(itemId))
            {
                if (amount < 0) return false;

                bool added = amount == 0
                    || IslandManager.Instance.AddCoreResource(itemId, amount);
                if (!added) return false;

                NotifyPlayerInventoryChanged(
                    itemId,
                    reportCollection ? amount : 0,
                    reportManualCollection);
                return true;
            }

            if (!CanAddItem(itemId, amount))
            {
                ShowPlayerInventoryFullMessage();
                return false;
            }

            if (amount <= 0)
            {
                if (FindItem(itemId) == null)
                    Items.Add(new Item(itemId, 0));

                NotifyPlayerInventoryChanged(
                    itemId,
                    reportCollection ? amount : 0,
                    reportManualCollection);
                return true;
            }

            int remainingAmount = amount;
            int maxStackSize = GetMaxStackSize(itemId);

            FillExistingStacks(itemId, maxStackSize, ref remainingAmount);
            CreateNewStacks(itemId, maxStackSize, ref remainingAmount);

            NotifyPlayerInventoryChanged(
                itemId,
                reportCollection ? amount : 0,
                reportManualCollection);
            return true;
        }

        /// <summary>
        /// Removes a specified amount of an item from the inventory. If the item amount is reduced to zero or below, 
        /// it will be removed from the inventory if <paramref name="removeEmpty"/> is set to true. 
        /// </summary>
        /// <param name="itemId">The unique identifier of the item to be subtracted from the inventory.</param>
        /// <param name="amount">The amount of the item to be subtracted. Default is 1.</param>
        /// <param name="removeEmpty">Specifies whether to remove the item from the inventory if its amount reaches zero. Default is true.</param>
        public void SubtractItem(string itemId, int amount = 1, bool removeEmpty = true)
        {
            if (amount <= 0) return;

            if (UsesCoreResourceWallet(itemId))
            {
                if (!IslandManager.Instance.SpendCoreResource(itemId, amount))
                {
                    Debug.LogWarning(
                        $"Not enough core resource with ID: {itemId}.");
                }

                NotifyPlayerInventoryChanged(itemId, 0);
                return;
            }

            int remainingAmount = amount;

            for (int i = 0; i < Items.Count && remainingAmount > 0; i++)
            {
                var targetItem = Items[i];
                if (targetItem.ItemId != itemId) continue;

                int deductedAmount = Mathf.Min(targetItem.Amount, remainingAmount);
                targetItem.Amount -= deductedAmount;
                remainingAmount -= deductedAmount;

                if (removeEmpty && targetItem.Amount <= 0)
                {
                    Items.Remove(targetItem);
                    i--;
                }
            }

            if (remainingAmount == amount)
            {
                Debug.LogWarning($"Item with ID: {itemId} not found in inventory.");
            }

            if (remainingAmount != amount) SaveManager.Instance?.MarkDirty();
            // Update UI if this inventory belongs to a player
            if (gameObject.CompareTag("Player") && UIManager.Instance != null)
                UIManager.Instance.UpdateInventory(this);
        }

        public bool RemoveStack(Item stack)
        {
            if (stack == null) return false;

            int index = Items.IndexOf(stack);
            if (index < 0) return false;

            string itemId = stack.ItemId;
            Items.RemoveAt(index);
            NotifyPlayerInventoryChanged(itemId, 0);
            return true;
        }

        public void SetMaxSlots(int maxSlots)
        {
            maxUniqueItems = Mathf.Max(0, maxSlots);

            if (gameObject.CompareTag("Player") && UIManager.Instance != null)
                UIManager.Instance.UpdateInventory(this);
        }

        private void HandleToolProgressionChanged(ToolType toolType)
        {
            if (toolType == ToolType.Inventory)
                ApplyPlayerInventoryCapacity(updateUi: true);
        }

        private void ApplyPlayerInventoryCapacity(bool updateUi)
        {
            if (!gameObject.CompareTag("Player")) return;

            maxUniqueItems = ToolProgression
                .GetStats(ToolType.Inventory)
                .SafeInventorySlots;

            if (updateUi && UIManager.Instance != null)
                UIManager.Instance.UpdateInventory(this);
        }

        private void HandleSpecialGoodsChanged()
        {
            ApplyPlayerInventoryCapacity(updateUi: true);
        }

        private Item FindItem(string itemId)
        {
            for (int i = 0; i < Items.Count; i++)
            {
                if (Items[i].ItemId == itemId)
                    return Items[i];
            }

            return null;
        }

        private int GetDefaultMaxSlots()
        {
            return gameObject.CompareTag("Player") ? DefaultPlayerMaxSlots : 0;
        }

        private bool UsesCoreResourceWallet(string itemId)
        {
            return gameObject.CompareTag("Player")
                   && CoreResourceCatalog.Contains(itemId)
                   && IslandManager.Instance != null;
        }

        private void MigrateCoreResourcesFromPlayerInventory()
        {
            IslandManager islandManager = IslandManager.Instance;
            if (islandManager == null) return;

            bool importAmounts =
                !islandManager.CoreResourceInventoryMigrationCompleted;

            for (int i = Items.Count - 1; i >= 0; i--)
            {
                Item item = Items[i];
                if (item == null
                    || !CoreResourceCatalog.Contains(item.ItemId))
                {
                    continue;
                }

                if (importAmounts && item.Amount > 0)
                    islandManager.AddCoreResource(item.ItemId, item.Amount);

                Items.RemoveAt(i);
            }

            islandManager.CompleteCoreResourceInventoryMigration();
        }

        private int GetMaxStackSize(string itemId)
        {
            if (!UsesItemStackLimits()) return int.MaxValue;

            var itemData = ItemDatabase.GetItemDataById(itemId);
            return itemData != null ? itemData.MaxStackSize : int.MaxValue;
        }

        private bool UsesItemStackLimits()
        {
            return gameObject.CompareTag("Player");
        }

        private void FillExistingStacks(string itemId, int maxStackSize, ref int remainingAmount)
        {
            for (int i = 0; i < Items.Count && remainingAmount > 0; i++)
            {
                if (Items[i].ItemId != itemId) continue;

                int freeAmount = maxStackSize == int.MaxValue
                    ? remainingAmount
                    : Mathf.Max(0, maxStackSize - Items[i].Amount);

                int addedAmount = Mathf.Min(freeAmount, remainingAmount);
                Items[i].Amount += addedAmount;
                remainingAmount -= addedAmount;
            }
        }

        private void CreateNewStacks(string itemId, int maxStackSize, ref int remainingAmount)
        {
            while (remainingAmount > 0)
            {
                int stackAmount = maxStackSize == int.MaxValue
                    ? remainingAmount
                    : Mathf.Min(maxStackSize, remainingAmount);

                Items.Add(new Item(itemId, stackAmount));
                remainingAmount -= stackAmount;
            }
        }

        private void NormalizeStacks()
        {
            if (!UsesItemStackLimits()) return;

            var sourceItems = Items;
            var itemIds = new List<string>();
            var itemAmounts = new Dictionary<string, int>();

            for (int i = 0; i < sourceItems.Count; i++)
            {
                string itemId = sourceItems[i].ItemId;
                if (string.IsNullOrEmpty(itemId)) continue;

                if (!itemAmounts.ContainsKey(itemId))
                {
                    itemIds.Add(itemId);
                    itemAmounts[itemId] = 0;
                }

                itemAmounts[itemId] += sourceItems[i].Amount;
            }

            Items = new List<Item>(sourceItems.Count);

            for (int i = 0; i < itemIds.Count; i++)
            {
                string itemId = itemIds[i];
                int remainingAmount = itemAmounts[itemId];
                if (remainingAmount <= 0) continue;

                int maxStackSize = GetMaxStackSize(itemId);
                CreateNewStacks(itemId, maxStackSize, ref remainingAmount);
            }
        }

        private int AddClamped(int current, int amount, int maxAmount)
        {
            if (current >= maxAmount) return maxAmount;
            if (amount >= maxAmount - current) return maxAmount;

            return current + amount;
        }

        private void NotifyPlayerInventoryChanged(
            string itemId,
            int amountAdded,
            bool reportManualCollection = false)
        {
            SaveManager.Instance?.MarkDirty();
            if (!gameObject.CompareTag("Player")) return;

            if (UIManager.Instance != null)
                UIManager.Instance.UpdateInventory(this);

            if (amountAdded > 0)
            {
                QuestEvents.ReportItemCollected(itemId, amountAdded);

                if (reportManualCollection)
                {
                    QuestEvents.ReportManualItemCollected(
                        itemId,
                        amountAdded);
                }
            }
        }

        private void ShowPlayerInventoryFullMessage()
        {
            if (!gameObject.CompareTag("Player")) return;

            if (UIManager.Instance != null)
                UIManager.Instance.ShowInventoryFullMessage();
        }
    }
}
