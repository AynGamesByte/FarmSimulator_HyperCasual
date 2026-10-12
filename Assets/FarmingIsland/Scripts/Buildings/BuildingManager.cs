using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public class BuildingManager : MonoBehaviour
    {
        private const string BuildWindowResourcePath =
            "UI/BuildingBuildWindow";

        public static BuildingManager Instance { get; private set; }

        public event System.Action OnChanged;

        [SerializeField] private BuildingBuildWindow buildWindowPrefab;
        [SerializeField] private BuildingBuildWindow existingBuildWindow;

        private readonly HashSet<string> builtSiteIds = new HashSet<string>();

        private BuildingProgressData progressData;
        private BuildingBuildWindow activeBuildWindow;
        private BuildSite activeSite;
        private bool progressLoaded;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private System.Collections.IEnumerator Start()
        {
            while (IslandManager.Instance == null || !IslandManager.Instance.IsGameDataLoaded)
                yield return null;
            LoadProgress();
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void OpenBuildWindow(BuildSite site, PlayerController player)
        {
            if (activeBuildWindow != null && activeBuildWindow.IsPurchasePending)
                return;
            if (site == null || player == null || site.IsBuilt) return;

            activeSite = site;

            activeBuildWindow = GetBuildWindow();
            if (activeBuildWindow == null)
            {
                activeSite = null;
                site.HandleBuildWindowClosed();
                return;
            }

            activeBuildWindow.transform.SetAsLastSibling();
            activeBuildWindow.Show(this, site, player);
        }

        public void CloseBuildWindow(BuildSite site = null)
        {
            if (activeBuildWindow != null && activeBuildWindow.IsPurchasePending)
                return;
            if (site != null && activeSite != site) return;

            BuildSite closedSite = activeSite;

            if (activeBuildWindow != null)
                activeBuildWindow.Hide();

            activeSite = null;
            if (closedSite != null)
                closedSite.HandleBuildWindowClosed();
        }

        public bool IsSiteBuilt(string siteId)
        {
            if (string.IsNullOrEmpty(siteId)) return false;

            LoadProgress();
            return builtSiteIds.Contains(siteId);
        }

        public bool CanBuild(BuildSite site, PlayerController player)
        {
            if (site == null || player == null || site.BuildingData == null) return false;
            if (IsSiteBuilt(site.SiteId)) return false;

            return HasEnoughCosts(site.BuildingData, player.Inventory);
        }

        public bool TryBuild(BuildSite site, PlayerController player)
        {
            if (site == null || player == null || site.BuildingData == null) return false;
            if (IsSiteBuilt(site.SiteId)) return false;

            Inventory inventory = player.Inventory;
            if (!HasEnoughCosts(site.BuildingData, inventory))
            {
                ShowMissingCostMessage(site.BuildingData, inventory);

                if (AudioManager.Instance != null)
                    AudioManager.Instance.PlaySFX(AudioID.UI_Decline);

                return false;
            }

            SpendCosts(site.BuildingData, inventory);
            MarkSiteBuilt(site.SiteId);
            site.ApplyBuiltState(true);
            QuestEvents.ReportPlayerItemProgress(
                QuestType.BuildBuilding,
                site.SiteId);

            CloseBuildWindow(site);
            SaveManager.Instance?.SaveNow(reason: $"construction: {site.SiteId}");
            return true;
        }

        public string GetCostStatusText(BuildingData buildingData, Inventory inventory)
        {
            if (buildingData == null || buildingData.BuildCosts == null || buildingData.BuildCosts.Count == 0)
                return LocalizationManager.Tr("ui.build.free", "\u0411\u0435\u0441\u043f\u043b\u0430\u0442\u043d\u043e");

            var builder = new System.Text.StringBuilder(96);

            for (int i = 0; i < buildingData.BuildCosts.Count; i++)
            {
                BuildingCost cost = buildingData.BuildCosts[i];
                if (cost == null || !cost.IsValid) continue;

                if (builder.Length > 0)
                    builder.AppendLine();

                builder.Append(cost.GetStatusText(inventory));
            }

            return builder.Length > 0
                ? builder.ToString()
                : LocalizationManager.Tr("ui.build.free", "\u0411\u0435\u0441\u043f\u043b\u0430\u0442\u043d\u043e");
        }

        private bool HasEnoughCosts(BuildingData buildingData, Inventory inventory)
        {
            if (buildingData == null || buildingData.BuildCosts == null) return false;

            for (int i = 0; i < buildingData.BuildCosts.Count; i++)
            {
                BuildingCost cost = buildingData.BuildCosts[i];
                if (cost != null && !cost.HasEnough(inventory))
                    return false;
            }

            return true;
        }

        private void ShowMissingCostMessage(BuildingData buildingData, Inventory inventory)
        {
            if (UIManager.Instance == null) return;

            if (buildingData != null && buildingData.BuildCosts != null)
            {
                for (int i = 0; i < buildingData.BuildCosts.Count; i++)
                {
                    BuildingCost cost = buildingData.BuildCosts[i];
                    if (cost == null || cost.HasEnough(inventory)) continue;

                    if (cost.Type == BuildingCostType.Coins)
                    {
                        UIManager.Instance.ShowNotEnoughCoinsMessage();
                        return;
                    }
                }
            }

            UIManager.Instance.ShowNotEnoughResourcesMessage();
        }

        private void SpendCosts(BuildingData buildingData, Inventory inventory)
        {
            if (buildingData == null || buildingData.BuildCosts == null) return;

            for (int i = 0; i < buildingData.BuildCosts.Count; i++)
            {
                BuildingCost cost = buildingData.BuildCosts[i];
                if (cost != null)
                    cost.Spend(inventory);
            }
        }

        private void MarkSiteBuilt(string siteId)
        {
            if (string.IsNullOrEmpty(siteId)) return;

            LoadProgress();
            builtSiteIds.Add(siteId);
            SyncBuiltSitesToProgress();

            OnChanged?.Invoke();
        }

        private BuildingBuildWindow GetBuildWindow()
        {
            if (activeBuildWindow != null)
                return activeBuildWindow;

            BuildingBuildWindow prefab = buildWindowPrefab;
            if (prefab == null)
            {
                GameObject prefabObject =
                    Resources.Load<GameObject>(
                        BuildWindowResourcePath);
                prefab = prefabObject != null
                    ? prefabObject.GetComponent<BuildingBuildWindow>()
                    : null;
            }

            if (prefab != null)
            {
                if (existingBuildWindow != null)
                    existingBuildWindow.Hide();

                Transform parent = null;
                if (UIManager.Instance != null)
                {
                    parent = UIManager.Instance.UiRoot;
                }
                activeBuildWindow = Instantiate(prefab, parent);
                return activeBuildWindow;
            }

            if (existingBuildWindow != null)
                return existingBuildWindow;

            if (UIManager.Instance != null)
            {
                existingBuildWindow = UIManager.Instance.GetComponentInChildren<BuildingBuildWindow>(true);
                if (existingBuildWindow != null)
                    return existingBuildWindow;
            }

            existingBuildWindow = FindFirstObjectByType<BuildingBuildWindow>(FindObjectsInactive.Include);
            if (existingBuildWindow != null)
                return existingBuildWindow;

            Debug.LogWarning("Building build window is not assigned.");
            return null;
        }

        private void LoadProgress()
        {
            if (IslandManager.Instance == null || !IslandManager.Instance.IsGameDataLoaded) return;
            if (progressLoaded) return;
            if (IslandManager.Instance == null) return;

            progressData = IslandManager.Instance.LoadBuildingProgressData();
            builtSiteIds.Clear();

            if (progressData.BuiltSiteIds != null)
            {
                for (int i = 0; i < progressData.BuiltSiteIds.Count; i++)
                {
                    string siteId = progressData.BuiltSiteIds[i];
                    if (!string.IsNullOrEmpty(siteId))
                        builtSiteIds.Add(siteId);
                }
            }

            if (progressData.Sites != null)
            {
                for (int i = 0; i < progressData.Sites.Count; i++)
                {
                    BuildingSiteProgressData siteProgress = progressData.Sites[i];
                    if (siteProgress != null && siteProgress.IsBuilt && !string.IsNullOrEmpty(siteProgress.SiteId))
                        builtSiteIds.Add(siteProgress.SiteId);
                }
            }

            SyncBuiltSitesToProgress();
            progressLoaded = true;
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
