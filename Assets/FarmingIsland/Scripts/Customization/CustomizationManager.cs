using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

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
        private IslandManager progressOwner;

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
                Instance.AdoptSceneReferences(this);
                Destroy(gameObject);
                return;
            }
        }

        private void OnEnable()
        {
            if (Instance != this) return;
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
        }

        private System.Collections.IEnumerator Start()
        {
            while (IslandManager.Instance == null || !IslandManager.Instance.IsGameDataLoaded)
                yield return null;
            LoadProgress();
            ApplyEquippedItems();
            GamePushService.Instance?.ApplyKnownPurchaseEntitlements();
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
                UIManager.Instance.ReleaseJoystick();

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
            if (currentPlayer != null)
                currentPlayer.IsControllable = false;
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

            LoadProgress();

            string groupId = CustomizationDatabase.GetEquipGroup(item);
            if (groupId != "Costume" && equippedItemsByGroup.ContainsKey("Costume"))
                return false;

            if ((groupId == "Hair" || groupId == "HeadAccessory")
                && HasVisibleEquippedItem("Hat"))
            {
                return false;
            }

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

            if (item.IsRealMoneyPurchase)
            {
                GamePushService service = GamePushService.Instance;
                if (service != null && service.IsPurchaseInProgress)
                {
                    return false;
                }

                if (UsesPaymentFallback(item))
                {
                    return IslandManager.Instance != null
                        && IslandManager.Instance.Diamonds
                            >= item.PaymentFallbackDiamondPrice;
                }

                if (service == null || string.IsNullOrWhiteSpace(item.gamePushProductTag))
                    return false;

                return service.HasVerifiedPermanentPurchase(item.gamePushProductTag)
                    || (service.ArePaymentsAvailable()
                        && service.TryGetPaymentProduct(item.gamePushProductTag, out _));
            }

            return IslandManager.Instance != null && IslandManager.Instance.Coin >= item.price;
        }

        public string GetPriceText(CustomizationItem item)
        {
            if (item == null) return string.Empty;
            if (!item.IsRealMoneyPurchase) return Mathf.Max(0, item.price).ToString();

            if (UsesPaymentFallback(item))
                return item.PaymentFallbackDiamondPrice.ToString();

            GamePushService service = GamePushService.Instance;
            if (service != null
                && service.TryGetPaymentProduct(
                    item.gamePushProductTag,
                    out GamePushService.PaymentProductInfo product))
            {
                return product.GetDisplayPrice();
            }

            return service == null || !service.IsReady || !service.IsPaymentCatalogReady
                ? LocalizationManager.Tr("ui.label.loading", "Загрузка")
                : LocalizationManager.Tr("ui.status.unavailable", "Пока недоступно");
        }

        public bool UsesPaymentFallback(CustomizationItem item)
        {
            GamePushService service = GamePushService.Instance;
            if (item == null || !item.IsRealMoneyPurchase)
                return false;

#if UNITY_WEBGL && !UNITY_EDITOR
            // Wait for the SDK to identify the platform before offering diamonds.
            return service != null && service.ShouldUseDiamondPaymentFallback();
#else
            // Local play can start without initializing the platform SDK.
            return service == null || !service.IsReady
                || service.ShouldUseDiamondPaymentFallback();
#endif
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
                    || item.IsRealMoneyPurchase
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

            equippedItemsBuffer.Clear();
            string previewGroup = CustomizationDatabase.GetEquipGroup(item);
            bool previewReplacesHat = previewGroup == "Hair" || previewGroup == "HeadAccessory";

            foreach (var pair in equippedItemsByGroup)
            {
                if (pair.Key == previewGroup
                    || (previewReplacesHat && pair.Key == "Hat")
                    || (previewGroup != "Costume" && pair.Key == "Costume"))
                {
                    continue;
                }

                CustomizationItem equippedItem = database != null
                    ? database.GetItemById(pair.Value)
                    : null;
                if (equippedItem != null)
                    equippedItemsBuffer.Add(equippedItem);
            }

            if (previewReplacesHat)
                AddUnequipItemToBuffer("Hat");

            equippedItemsBuffer.Add(item);
            playerView.ApplyItems(equippedItemsBuffer);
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

            if (item.IsRealMoneyPurchase)
            {
                if (UsesPaymentFallback(item))
                    return TryPurchasePremiumWithDiamondsAndEquip(item);

                return TryPurchaseRealMoneyAndEquip(item);
            }

            if (!TryPurchase(item))
                return false;

            return Equip(item);
        }

        private bool TryPurchasePremiumWithDiamondsAndEquip(
            CustomizationItem item)
        {
            LoadProgress();

            if (IsOwned(item))
                return Equip(item);

            IslandManager islandManager = IslandManager.Instance;
            if (islandManager == null
                || !islandManager.SpendDiamonds(
                    item.PaymentFallbackDiamondPrice))
            {
                PlaySfx(AudioID.UI_Decline);
                UIManager.Instance?.ShowMessage(LocalizationManager.Tr(
                    "ui.toast.not_enough_diamonds",
                    "Мало алмазов"));
                return false;
            }

            ownedItems.Add(item.id);
            SyncOwnedItemsToProgress();
            OnChanged?.Invoke();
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
            IslandManager.Instance?.RequestSaveCheckpoint();
            return true;
        }

        private bool TryPurchase(CustomizationItem item)
        {
            if (item == null || item.IsRealMoneyPurchase) return false;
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

            OnChanged?.Invoke();
            IslandManager.Instance.RequestSaveCheckpoint();
            return true;
        }

        private bool TryPurchaseRealMoneyAndEquip(CustomizationItem item)
        {
            LoadProgress();

            if (IsOwned(item))
                return Equip(item);

            GamePushService service = GamePushService.Instance;
            if (service == null
                || string.IsNullOrWhiteSpace(item.gamePushProductTag))
            {
                ShowPurchaseUnavailable();
                return false;
            }

            bool started = service.TryPurchasePermanent(
                item.gamePushProductTag,
                success => HandleRealMoneyPurchaseCompleted(item, success));
            if (!started)
            {
                ShowPurchaseUnavailable();
                return false;
            }

            OnChanged?.Invoke();
            return true;
        }

        private void HandleRealMoneyPurchaseCompleted(
            CustomizationItem item,
            bool success)
        {
            if (!success || item == null)
            {
                PlaySfx(AudioID.UI_Decline);
                OnChanged?.Invoke();
                return;
            }

            GrantItem(item.id);
            Equip(item);
            IslandManager.Instance?.SaveGameNow();
        }

        private void ShowPurchaseUnavailable()
        {
            PlaySfx(AudioID.UI_Decline);
            UIManager.Instance?.ShowMessage(LocalizationManager.Tr(
                "ui.toast.purchase_unavailable",
                "Покупки сейчас недоступны"));
            OnChanged?.Invoke();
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

        private System.Collections.IEnumerator RestoreAfterSceneLoad()
        {
            while (IslandManager.Instance == null || !IslandManager.Instance.IsGameDataLoaded)
                yield return null;
            LoadProgress();
            ApplyEquippedItems();
            OnChanged?.Invoke();
        }

        private void LoadProgress()
        {
            if (IslandManager.Instance == null || !IslandManager.Instance.IsGameDataLoaded) return;
            IslandManager islandManager = IslandManager.Instance;
            if (progressLoaded && progressOwner == islandManager) return;

            InvalidateProgress();
            if (islandManager == null || database == null) return;

            progressData = islandManager.LoadCustomizationProgressData();
            bool isNewCustomization = progressData.OwnedItemIds.Count == 0
                && progressData.EquippedItems.Count == 0;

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
                    equippedItemsByGroup[groupId] = item.id;
                }
                else if (!string.IsNullOrEmpty(groupId))
                {
                    equippedItemsByGroup[groupId] = equippedItem.ItemId;
                }
            }

            if (isNewCustomization && database.defaultEquippedItemIds != null)
            {
                for (int i = 0; i < database.defaultEquippedItemIds.Count; i++)
                {
                    CustomizationItem item = database.GetItemById(database.defaultEquippedItemIds[i]);
                    if (item == null) continue;

                    ownedItems.Add(item.id);
                    SetEquippedItem(item);
                }
            }

            SyncOwnedItemsToProgress();
            SyncEquippedItemsToProgress();
            progressOwner = islandManager;
            progressLoaded = true;
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            activeWindow = null;
            currentPlayer = null;
            previewedItemId = null;
            windowClosedCallback = null;

            StartCoroutine(RestoreAfterSceneLoad());
        }

        private void AdoptSceneReferences(CustomizationManager sceneManager)
        {
            if (sceneManager == null || sceneManager == this) return;

            if (sceneManager.database != null)
                database = sceneManager.database;
            if (sceneManager.windowPrefab != null)
                windowPrefab = sceneManager.windowPrefab;

            existingWindow = sceneManager.existingWindow;
            playerView = sceneManager.playerView;
            activeWindow = null;

            if (previewController == null)
                previewController = GetComponent<CustomizationPreviewController>();

            previewController?.RebindSceneReferences(
                sceneManager.previewController);
        }

        private void InvalidateProgress()
        {
            progressLoaded = false;
            progressOwner = null;
            progressData = null;
            ownedItems.Clear();
            equippedItemsByGroup.Clear();
        }

        private void SetEquippedItem(CustomizationItem item)
        {
            string groupId = CustomizationDatabase.GetEquipGroup(item);
            if (string.IsNullOrEmpty(groupId)) return;

            if (groupId != "Costume")
            {
                equippedItemsByGroup.Remove("Costume");

                if (!item.IsUnequipItem)
                {
                    string[] conflictingGroups = CustomizationDatabase.GetConflictingEquipGroups(groupId);
                    for (int i = 0; i < conflictingGroups.Length; i++)
                    {
                        string conflictingGroup = conflictingGroups[i];

                        // A hat only hides these choices. Keeping them equipped lets the
                        // previous hairstyle return as soon as the hat is removed.
                        if (groupId == "Hat"
                            && (conflictingGroup == "Hair" || conflictingGroup == "HeadAccessory"))
                        {
                            continue;
                        }

                        if (conflictingGroup == "Hat"
                            && (groupId == "Hair" || groupId == "HeadAccessory"))
                        {
                            SetUnequipItemForGroup("Hat");
                        }
                        else
                        {
                            equippedItemsByGroup.Remove(conflictingGroup);
                        }
                    }
                }
            }

            equippedItemsByGroup[groupId] = item.id;
        }

        private void SetUnequipItemForGroup(string groupId)
        {
            CustomizationItem unequipItem = database != null
                ? database.GetUnequipItemForGroup(groupId)
                : null;

            if (unequipItem != null)
                equippedItemsByGroup[groupId] = unequipItem.id;
            else
                equippedItemsByGroup.Remove(groupId);
        }

        private void AddUnequipItemToBuffer(string groupId)
        {
            CustomizationItem unequipItem = database != null
                ? database.GetUnequipItemForGroup(groupId)
                : null;

            if (unequipItem != null)
                equippedItemsBuffer.Add(unequipItem);
        }

        private bool HasVisibleEquippedItem(string groupId)
        {
            if (!equippedItemsByGroup.TryGetValue(groupId, out string itemId))
                return false;

            CustomizationItem item = database != null ? database.GetItemById(itemId) : null;
            return item != null && !item.IsUnequipItem;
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
