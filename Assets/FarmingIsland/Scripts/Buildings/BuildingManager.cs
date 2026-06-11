using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public class BuildingManager : MonoBehaviour
    {
        public static BuildingManager Instance { get; private set; }

        public event System.Action OnChanged;

        [SerializeField] private BlueprintDatabase blueprintDatabase;
        [SerializeField] private BlueprintShopWindow blueprintShopWindowPrefab;
        [SerializeField] private BlueprintShopWindow existingBlueprintShopWindow;

        private readonly HashSet<string> ownedBlueprintIds = new HashSet<string>();
        private readonly HashSet<string> builtSiteIds = new HashSet<string>();
        private readonly Dictionary<string, BuildingSiteProgressData> siteProgressById = new Dictionary<string, BuildingSiteProgressData>();

        private BuildingProgressData progressData;
        private BlueprintShopWindow activeBlueprintShopWindow;
        private PlayerController currentPlayer;
        private bool progressLoaded;

        public BlueprintDatabase BlueprintDatabase => blueprintDatabase;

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

        private void Start()
        {
            LoadProgress();
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void OpenBlueprintShop(PlayerController player)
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

            activeBlueprintShopWindow = GetBlueprintShopWindow();
            if (activeBlueprintShopWindow == null)
            {
                CloseBlueprintShop();
                return;
            }

            activeBlueprintShopWindow.Initialize(this);
            activeBlueprintShopWindow.Show();
        }

        public void CloseBlueprintShop()
        {
            if (activeBlueprintShopWindow != null)
                activeBlueprintShopWindow.Hide();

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

        public bool IsBlueprintOwned(string blueprintId)
        {
            if (string.IsNullOrEmpty(blueprintId)) return true;

            LoadProgress();
            return ownedBlueprintIds.Contains(blueprintId);
        }

        public bool IsBlueprintOwned(BlueprintItem blueprint)
        {
            if (blueprint == null) return false;
            if (blueprint.UnlockedByDefault) return true;
            if (string.IsNullOrEmpty(blueprint.Id)) return false;

            return IsBlueprintOwned(blueprint.Id);
        }

        public bool CanAfford(BlueprintItem blueprint)
        {
            if (blueprint == null) return false;
            return IslandManager.Instance != null && IslandManager.Instance.Coin >= blueprint.Price;
        }

        public bool TryPurchaseBlueprint(BlueprintItem blueprint)
        {
            if (blueprint == null) return false;
            if (string.IsNullOrEmpty(blueprint.Id))
            {
                Debug.LogWarning("Blueprint item has no id.");
                return false;
            }

            LoadProgress();

            if (IsBlueprintOwned(blueprint))
                return true;

            if (!CanAfford(blueprint))
            {
                if (UIManager.Instance != null)
                    UIManager.Instance.ShowNotEnoughCoinsMessage();

                if (AudioManager.Instance != null)
                    AudioManager.Instance.PlaySFX(AudioID.UI_Decline);

                return false;
            }

            IslandManager.Instance.Coin -= blueprint.Price;
            ownedBlueprintIds.Add(blueprint.Id);
            SyncOwnedBlueprintsToProgress();

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlaySFX(AudioID.Cash);

            OnChanged?.Invoke();
            return true;
        }

        public BuildingSiteProgressData GetSiteProgress(string siteId, int woodCost, int stoneCost)
        {
            if (string.IsNullOrEmpty(siteId))
            {
                Debug.LogWarning("Build site has no id.");
                return null;
            }

            LoadProgress();
            if (progressData == null) return null;

            if (siteProgressById.TryGetValue(siteId, out BuildingSiteProgressData siteProgress))
                return siteProgress;

            siteProgress = new BuildingSiteProgressData(siteId, woodCost, stoneCost, false);
            siteProgressById[siteId] = siteProgress;
            progressData.Sites.Add(siteProgress);
            return siteProgress;
        }

        public bool IsSiteBuilt(string siteId)
        {
            if (string.IsNullOrEmpty(siteId)) return false;

            LoadProgress();
            return builtSiteIds.Contains(siteId);
        }

        public void MarkSiteBuilt(string siteId)
        {
            if (string.IsNullOrEmpty(siteId)) return;

            LoadProgress();
            builtSiteIds.Add(siteId);

            if (siteProgressById.TryGetValue(siteId, out BuildingSiteProgressData siteProgress))
            {
                siteProgress.IsBuilt = true;
                siteProgress.RemainingWood = 0;
                siteProgress.RemainingStone = 0;
            }

            SyncBuiltSitesToProgress();
            OnChanged?.Invoke();
        }

        private BlueprintShopWindow GetBlueprintShopWindow()
        {
            if (existingBlueprintShopWindow != null)
                return existingBlueprintShopWindow;

            if (activeBlueprintShopWindow != null)
                return activeBlueprintShopWindow;

            if (UIManager.Instance != null)
            {
                existingBlueprintShopWindow = UIManager.Instance.GetComponentInChildren<BlueprintShopWindow>(true);
                if (existingBlueprintShopWindow != null)
                    return existingBlueprintShopWindow;
            }

            existingBlueprintShopWindow = FindFirstObjectByType<BlueprintShopWindow>(FindObjectsInactive.Include);
            if (existingBlueprintShopWindow != null)
                return existingBlueprintShopWindow;

            if (blueprintShopWindowPrefab == null)
            {
                Debug.LogWarning("Blueprint shop window is not assigned.");
                return null;
            }

            Transform parent = UIManager.Instance != null ? UIManager.Instance.transform : null;
            activeBlueprintShopWindow = Instantiate(blueprintShopWindowPrefab, parent);
            return activeBlueprintShopWindow;
        }

        private void LoadProgress()
        {
            if (progressLoaded) return;
            if (IslandManager.Instance == null) return;

            progressData = IslandManager.Instance.LoadBuildingProgressData();
            ownedBlueprintIds.Clear();
            builtSiteIds.Clear();
            siteProgressById.Clear();

            for (int i = 0; i < progressData.OwnedBlueprintIds.Count; i++)
            {
                string blueprintId = progressData.OwnedBlueprintIds[i];
                if (!string.IsNullOrEmpty(blueprintId))
                    ownedBlueprintIds.Add(blueprintId);
            }

            if (blueprintDatabase != null)
            {
                for (int i = 0; i < blueprintDatabase.Items.Count; i++)
                {
                    BlueprintItem blueprint = blueprintDatabase.Items[i];
                    if (blueprint != null && blueprint.UnlockedByDefault && !string.IsNullOrEmpty(blueprint.Id))
                        ownedBlueprintIds.Add(blueprint.Id);
                }
            }

            for (int i = 0; i < progressData.BuiltSiteIds.Count; i++)
            {
                string siteId = progressData.BuiltSiteIds[i];
                if (!string.IsNullOrEmpty(siteId))
                    builtSiteIds.Add(siteId);
            }

            for (int i = 0; i < progressData.Sites.Count; i++)
            {
                BuildingSiteProgressData siteProgress = progressData.Sites[i];
                if (siteProgress == null || string.IsNullOrEmpty(siteProgress.SiteId)) continue;

                siteProgressById[siteProgress.SiteId] = siteProgress;
                if (siteProgress.IsBuilt)
                    builtSiteIds.Add(siteProgress.SiteId);
            }

            SyncOwnedBlueprintsToProgress();
            SyncBuiltSitesToProgress();
            progressLoaded = true;
        }

        private void SyncOwnedBlueprintsToProgress()
        {
            if (progressData == null) return;

            progressData.OwnedBlueprintIds.Clear();
            foreach (string blueprintId in ownedBlueprintIds)
                progressData.OwnedBlueprintIds.Add(blueprintId);
        }

        private void SyncBuiltSitesToProgress()
        {
            if (progressData == null) return;

            progressData.BuiltSiteIds.Clear();
            foreach (string siteId in builtSiteIds)
                progressData.BuiltSiteIds.Add(siteId);
        }
    }
}
