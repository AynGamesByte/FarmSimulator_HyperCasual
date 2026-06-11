using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public class ToolShopManager : MonoBehaviour
    {
        public static ToolShopManager Instance { get; private set; }

        public event System.Action OnChanged;

        [SerializeField] private ToolShopDatabase database;
        [SerializeField] private ToolShopWindow windowPrefab;
        [SerializeField] private ToolShopWindow existingWindow;

        private readonly HashSet<string> ownedToolIds = new HashSet<string>();
        private ToolShopWindow activeWindow;
        private ToolProgressData progressData;
        private PlayerController currentPlayer;
        private bool progressLoaded;

        public ToolShopDatabase Database => database;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        private void Start()
        {
            LoadProgress();
        }

        public void OpenWindow(PlayerController player)
        {
            currentPlayer = player;
            if (currentPlayer != null)
                currentPlayer.IsControllable = false;

            if (UIManager.Instance != null)
            {
                UIManager.Instance.ReleaseJoystick();
                UIManager.Instance.ToggleHUD(false);
                UIManager.Instance.SetActiveJoystick(false);
            }

            LoadProgress();

            activeWindow = GetWindow();
            if (activeWindow == null)
            {
                CloseWindow();
                return;
            }

            activeWindow.Initialize(this);
            activeWindow.Show();
        }

        public void CloseWindow()
        {
            if (activeWindow != null)
                activeWindow.Hide();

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
        }

        public bool IsOwned(ToolShopItem item)
        {
            if (item == null) return false;
            LoadProgress();
            return item.UnlockedByDefault || ownedToolIds.Contains(item.Id);
        }

        public bool IsOwned(GatherToolType toolType)
        {
            LoadProgress();

            if (database == null) return false;

            bool hasConfiguredTool = false;

            for (int i = 0; i < database.Items.Count; i++)
            {
                ToolShopItem item = database.Items[i];
                if (item == null || item.ToolType != toolType) continue;

                hasConfiguredTool = true;
                if (IsOwned(item))
                    return true;
            }

            if (!hasConfiguredTool)
                Debug.LogWarning($"ToolShopDatabase has no item configured for tool type: {toolType}");

            return false;
        }

        public Sprite GetToolIcon(GatherToolType toolType)
        {
            ToolShopItem item = database != null ? database.GetItemByToolType(toolType) : null;
            return item != null ? item.Icon : null;
        }

        public bool HasToolConfigured(GatherToolType toolType)
        {
            if (database == null) return false;

            for (int i = 0; i < database.Items.Count; i++)
            {
                ToolShopItem item = database.Items[i];
                if (item != null && item.ToolType == toolType)
                    return true;
            }

            return false;
        }

        public bool CanAfford(ToolShopItem item)
        {
            if (item == null) return false;
            return IslandManager.Instance != null && IslandManager.Instance.Coin >= item.Price;
        }

        public bool TryPurchase(ToolShopItem item)
        {
            if (item == null) return false;
            if (string.IsNullOrEmpty(item.Id))
            {
                Debug.LogWarning("Tool shop item has no id.");
                return false;
            }

            LoadProgress();

            if (IsOwned(item))
                return true;

            if (!CanAfford(item))
            {
                if (UIManager.Instance != null)
                    UIManager.Instance.ShowNotEnoughCoinsMessage();

                if (AudioManager.Instance != null)
                    AudioManager.Instance.PlaySFX(AudioID.UI_Decline);

                return false;
            }

            IslandManager.Instance.Coin -= item.Price;
            ownedToolIds.Add(item.Id);
            SyncOwnedToolsToProgress();

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlaySFX(AudioID.Cash);

            OnChanged?.Invoke();
            return true;
        }

        private ToolShopWindow GetWindow()
        {
            if (existingWindow != null)
                return existingWindow;

            if (activeWindow != null)
                return activeWindow;

            if (UIManager.Instance != null)
            {
                existingWindow = UIManager.Instance.GetComponentInChildren<ToolShopWindow>(true);
                if (existingWindow != null)
                    return existingWindow;
            }

            existingWindow = FindFirstObjectByType<ToolShopWindow>(FindObjectsInactive.Include);
            if (existingWindow != null)
                return existingWindow;

            if (windowPrefab == null)
            {
                Debug.LogWarning("Tool shop window is not assigned.");
                return null;
            }

            Transform parent = UIManager.Instance != null ? UIManager.Instance.transform : null;
            activeWindow = Instantiate(windowPrefab, parent);
            return activeWindow;
        }

        private void LoadProgress()
        {
            if (progressLoaded) return;
            if (IslandManager.Instance == null || database == null) return;

            progressData = IslandManager.Instance.LoadToolProgressData();
            ownedToolIds.Clear();

            for (int i = 0; i < progressData.OwnedToolIds.Count; i++)
            {
                if (!string.IsNullOrEmpty(progressData.OwnedToolIds[i]))
                    ownedToolIds.Add(progressData.OwnedToolIds[i]);
            }

            for (int i = 0; i < database.Items.Count; i++)
            {
                ToolShopItem item = database.Items[i];
                if (item != null && item.UnlockedByDefault)
                    ownedToolIds.Add(item.Id);
            }

            SyncOwnedToolsToProgress();
            progressLoaded = true;
        }

        private void SyncOwnedToolsToProgress()
        {
            if (progressData == null) return;

            progressData.OwnedToolIds.Clear();
            foreach (string toolId in ownedToolIds)
                progressData.OwnedToolIds.Add(toolId);
        }
    }
}
