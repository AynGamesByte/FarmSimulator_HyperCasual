using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public class CustomizationManager : MonoBehaviour
    {
        public static CustomizationManager Instance { get; private set; }

        public event System.Action OnChanged;

        [SerializeField] private CustomizationDatabase database;
        [SerializeField] private CustomizationWindow windowPrefab;
        [SerializeField] private CustomizationWindow existingWindow;
        [SerializeField] private PlayerCustomizationView playerView;
        [SerializeField] private CustomizationPreviewController previewController;

        private readonly HashSet<string> ownedItems = new HashSet<string>();
        private readonly Dictionary<string, string> equippedItemsByGroup = new Dictionary<string, string>();
        private readonly List<CustomizationItem> equippedItemsBuffer = new List<CustomizationItem>();
        private readonly List<CustomizationItem> rewardCandidates = new List<CustomizationItem>();

        private CustomizationWindow activeWindow;
        private CustomizationProgressData progressData;
        private PlayerController currentPlayer;
        private string previewedItemId;
        private System.Action windowClosedCallback;
        private bool progressLoaded;

        public CustomizationDatabase Database => database;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void Start()
        {
            LoadProgress();
            ApplyEquippedItems();
        }

        public void OpenWindow()
        {
            OpenWindow(null);
        }

        public void OpenWindow(PlayerController player)
        {
            OpenWindow(player, null);
        }

        public void OpenWindow(PlayerController player, System.Action onClosed)
        {
            currentPlayer = player;
            previewedItemId = null;
            windowClosedCallback = onClosed;
            if (currentPlayer != null)
                currentPlayer.IsControllable = false;

            if (UIManager.Instance != null)
            {
                UIManager.Instance.ReleaseJoystick();
                UIManager.Instance.ToggleHUD(false);
                UIManager.Instance.SetActiveJoystick(false);
            }

            LoadProgress();
            ApplyEquippedItems();

            activeWindow = GetWindow();
            if (activeWindow == null)
            {
                CloseWindow();
                return;
            }

            if (previewController != null)
                previewController.Begin(currentPlayer);

            activeWindow.Initialize(this);
            activeWindow.Show();
        }

        public void CloseWindow()
        {
            System.Action onClosed = windowClosedCallback;
            windowClosedCallback = null;
            previewedItemId = null;
            ApplyEquippedItems();

            if (activeWindow != null)
                activeWindow.Hide();

            if (previewController != null)
                previewController.End();

            if (currentPlayer != null)
            {
                currentPlayer.IsControllable = true;
                currentPlayer = null;
            }

            if (UIManager.Instance != null)
            {
                UIManager.Instance.ToggleHUD(true);
                UIManager.Instance.SetActiveJoystick(true);
            }

            onClosed?.Invoke();
        }

        public bool IsOwned(string id)
        {
            LoadProgress();
            return !string.IsNullOrEmpty(id) && ownedItems.Contains(id);
        }

        public bool IsOwned(CustomizationItem item)
        {
            return item != null && (item.unlockedByDefault || IsOwned(item.id));
        }

        public bool IsEquipped(CustomizationItem item)
        {
            if (item == null) return false;

            string groupId = CustomizationDatabase.GetEquipGroup(item);
            return equippedItemsByGroup.TryGetValue(groupId, out string equippedItemId)
                && equippedItemId == item.id;
        }

        public bool IsPreviewed(CustomizationItem item)
        {
            return item != null && !string.IsNullOrEmpty(item.id) && previewedItemId == item.id;
        }

        public bool CanAfford(CustomizationItem item)
        {
            if (item == null) return false;
            return IslandManager.Instance != null && IslandManager.Instance.Coin >= item.price;
        }

        public CustomizationItem GetItem(string itemId)
        {
            return database != null ? database.GetItemById(itemId) : null;
        }

        public bool GrantItem(string itemId)
        {
            LoadProgress();

            CustomizationItem item = GetItem(itemId);
            if (item == null || IsOwned(item))
                return false;

            ownedItems.Add(item.id);
            SyncOwnedItemsToProgress();

            OnChanged?.Invoke();
            return true;
        }

        public bool TryGrantRandomItem(out CustomizationItem grantedItem)
        {
            grantedItem = null;
            LoadProgress();
            if (database == null || database.items == null) return false;

            rewardCandidates.Clear();
            for (int i = 0; i < database.items.Count; i++)
            {
                CustomizationItem item = database.items[i];
                if (!CustomizationDatabase.IsValidCategory(item)
                    || string.IsNullOrWhiteSpace(item.id)
                    || IsOwned(item))
                {
                    continue;
                }

                rewardCandidates.Add(item);
            }

            if (rewardCandidates.Count == 0) return false;

            grantedItem = rewardCandidates[
                Random.Range(0, rewardCandidates.Count)];
            return GrantItem(grantedItem.id);
        }

        public void Preview(CustomizationItem item)
        {
            if (item == null) return;

            FindPlayerView();

            if (playerView == null)
            {
                Debug.LogWarning("PlayerCustomizationView is not assigned. Preview is skipped.");
                return;
            }

            playerView.PreviewItem(item);
            previewedItemId = item.id;
            OnChanged?.Invoke();
        }

        public void RotatePreviewCamera(float yawDegrees)
        {
            if (previewController != null)
                previewController.RotateCamera(yawDegrees);
        }

        public bool TryPurchaseAndEquip(CustomizationItem item)
        {
            if (item == null) return false;

            if (!TryPurchase(item))
                return false;

            return Equip(item);
        }

        public bool Equip(CustomizationItem item)
        {
            if (item == null || !IsOwned(item)) return false;

            SetEquippedItem(item);
            SyncEquippedItemsToProgress();
            ApplyEquippedItems();

            PlaySfx(AudioID.UI_Accept);
            OnChanged?.Invoke();
            return true;
        }

        private bool TryPurchase(CustomizationItem item)
        {
            if (item == null) return false;
            LoadProgress();

            if (IsOwned(item))
                return true;

            if (!CanAfford(item))
            {
                if (UIManager.Instance != null)
                    UIManager.Instance.ShowNotEnoughCoinsMessage();

                PlaySfx(AudioID.UI_Decline);
                return false;
            }

            IslandManager.Instance.Coin -= item.price;
            ownedItems.Add(item.id);
            SyncOwnedItemsToProgress();

            PlaySfx(AudioID.Cash);
            OnChanged?.Invoke();
            return true;
        }

        private void PlaySfx(AudioID audioId)
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlaySFX(audioId);
        }

        private CustomizationWindow GetWindow()
        {
            if (existingWindow != null)
                return existingWindow;

            if (activeWindow != null)
                return activeWindow;

            if (UIManager.Instance != null)
            {
                existingWindow = UIManager.Instance.GetComponentInChildren<CustomizationWindow>(true);
                if (existingWindow != null)
                    return existingWindow;
            }

            existingWindow = FindFirstObjectByType<CustomizationWindow>(FindObjectsInactive.Include);
            if (existingWindow != null)
                return existingWindow;

            if (windowPrefab == null)
            {
                Debug.LogWarning("Customization window is not assigned.");
                return null;
            }

            Transform parent = UIManager.Instance != null
                ? UIManager.Instance.UiRoot
                : null;
            activeWindow = Instantiate(windowPrefab, parent);
            return activeWindow;
        }

        private void LoadProgress()
        {
            if (progressLoaded) return;
            if (IslandManager.Instance == null || database == null) return;

            progressData = IslandManager.Instance.LoadCustomizationProgressData();
            ownedItems.Clear();
            equippedItemsByGroup.Clear();

            for (int i = 0; i < progressData.OwnedItemIds.Count; i++)
            {
                if (!string.IsNullOrEmpty(progressData.OwnedItemIds[i]))
                    ownedItems.Add(progressData.OwnedItemIds[i]);
            }

            for (int i = 0; i < database.items.Count; i++)
            {
                CustomizationItem item = database.items[i];
                if (item != null && item.unlockedByDefault)
                    ownedItems.Add(item.id);
            }

            for (int i = 0; i < progressData.EquippedItems.Count; i++)
            {
                CustomizationEquippedItemData equippedItem = progressData.EquippedItems[i];
                if (equippedItem == null || string.IsNullOrEmpty(equippedItem.ItemId))
                    continue;

                CustomizationItem item = database.GetItemById(equippedItem.ItemId);
                string groupId = item != null
                    ? CustomizationDatabase.GetEquipGroup(item)
                    : equippedItem.GroupId;

                if (item != null)
                {
                    SetEquippedItem(item);
                }
                else if (!string.IsNullOrEmpty(groupId))
                {
                    equippedItemsByGroup[groupId] = equippedItem.ItemId;
                }
            }

            SyncOwnedItemsToProgress();
            SyncEquippedItemsToProgress();
            progressLoaded = true;
        }

        private void SetEquippedItem(CustomizationItem item)
        {
            string groupId = CustomizationDatabase.GetEquipGroup(item);
            if (string.IsNullOrEmpty(groupId)) return;

            string[] conflictingGroups = CustomizationDatabase.GetConflictingEquipGroups(groupId);
            for (int i = 0; i < conflictingGroups.Length; i++)
                equippedItemsByGroup.Remove(conflictingGroups[i]);

            equippedItemsByGroup[groupId] = item.id;
        }

        private void ApplyEquippedItems()
        {
            FindPlayerView();
            if (playerView == null) return;

            equippedItemsBuffer.Clear();

            foreach (var pair in equippedItemsByGroup)
            {
                CustomizationItem item = database != null ? database.GetItemById(pair.Value) : null;
                if (item != null)
                    equippedItemsBuffer.Add(item);
            }

            playerView.ApplyItems(equippedItemsBuffer);
        }

        private void FindPlayerView()
        {
            if (playerView != null) return;

            playerView = FindFirstObjectByType<PlayerCustomizationView>(FindObjectsInactive.Include);
        }

        private void SyncOwnedItemsToProgress()
        {
            if (progressData == null) return;

            progressData.OwnedItemIds.Clear();
            foreach (string itemId in ownedItems)
                progressData.OwnedItemIds.Add(itemId);
        }

        private void SyncEquippedItemsToProgress()
        {
            if (progressData == null) return;

            progressData.EquippedItems.Clear();
            foreach (var pair in equippedItemsByGroup)
                progressData.EquippedItems.Add(new CustomizationEquippedItemData(pair.Key, pair.Value));
        }
    }
}
