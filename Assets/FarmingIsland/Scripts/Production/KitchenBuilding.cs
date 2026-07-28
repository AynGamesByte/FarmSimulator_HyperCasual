using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    [RequireComponent(typeof(Collider))]
    public class KitchenBuilding : MonoBehaviour
    {
        private const string KitchenSiteId = "kitchen_01";
        private const string DefaultProductionId = "kitchen_01_production";
        private const string RecipeResourcePath = "ProductionRecipes/Kitchen";
        private const string WindowResourcePath = "UI/KitchenWindow";

        [Header("Identity")]
        [SerializeField] private string productionId = DefaultProductionId;
        [SerializeField] private BuildSite requiredBuildSite;
        [SerializeField] private List<ProductionRecipeData> recipes = new List<ProductionRecipeData>();

        [Header("UI")]
        [SerializeField] private KitchenWindow windowPrefab;
        [SerializeField] private KitchenWindow existingWindow;

        private KitchenWindow activeWindow;
        private PlayerController currentPlayer;
        private ProductionBuildingProgressData progressData;
        private string resolvedProductionId;
        private bool progressLoaded;
        private bool lastAvailability;

        public IReadOnlyList<ProductionRecipeData> Recipes => recipes;
        public bool HasActiveRecipe => progressData != null && progressData.HasActiveBatch;
        public bool HasCompletedRecipe => progressData != null && progressData.CompletedBatches > 0;
        public float RemainingSeconds => progressData != null ? progressData.CurrentBatchRemainingSeconds : 0f;
        public ProductionRecipeData ActiveRecipe => GetRecipeById(
            progressData != null ? progressData.ActiveRecipeId : string.Empty);
        public ProductionRecipeData CompletedRecipe => GetRecipeById(
            progressData != null ? progressData.CompletedRecipeId : string.Empty);
        public float Progress01 => GetProgress01();
        public string ProductionId => GetProductionId();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureKitchenTrigger()
        {
            BuildSite[] buildSites = FindObjectsByType<BuildSite>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);

            for (int i = 0; i < buildSites.Length; i++)
            {
                BuildSite site = buildSites[i];
                if (site == null || site.SiteId != KitchenSiteId)
                    continue;

                if (site.GetComponentInChildren<KitchenBuilding>(true) != null)
                    return;

                GameObject triggerObject = new GameObject("KitchenTrigger");
                triggerObject.transform.SetParent(site.transform, false);
                triggerObject.transform.localPosition = Vector3.up;

                BoxCollider trigger = triggerObject.AddComponent<BoxCollider>();
                trigger.isTrigger = true;
                trigger.size = new Vector3(5f, 2f, 5f);

                KitchenBuilding kitchen = triggerObject.AddComponent<KitchenBuilding>();
                kitchen.requiredBuildSite = site;
                return;
            }
        }

        private void Awake()
        {
            Collider trigger = GetComponent<Collider>();
            trigger.isTrigger = true;

            LoadRecipesFromResources();
        }

        private void Start()
        {
            LoadProgress();
            RefreshAvailability(force: true);

            if (IslandManager.Instance != null)
                IslandManager.Instance.OnSaveGame += SaveProgress;
        }

        private void OnDestroy()
        {
            if (IslandManager.Instance != null)
                IslandManager.Instance.OnSaveGame -= SaveProgress;
        }

        private void OnDisable()
        {
            CloseWindow();
        }

        private void Update()
        {
            RefreshAvailability(force: false);

            if (!CanUseKitchen() || progressData == null || !progressData.HasActiveBatch)
                return;

            TickProduction(Time.deltaTime);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!CanUseKitchen()) return;

            PlayerController player = other.GetComponentInParent<PlayerController>();
            if (player == null || !player.CompareTag("Player")) return;

            currentPlayer = player;
            OpenWindow();
        }

        private void OnTriggerExit(Collider other)
        {
            PlayerController player = other.GetComponentInParent<PlayerController>();
            if (player == null || player != currentPlayer) return;

            CloseWindow();
        }

        public bool CanCook(ProductionRecipeData recipe, Inventory inventory)
        {
            LoadProgress();

            return CanUseKitchen()
                && ContainsRecipe(recipe)
                && recipe.IsValid
                && !HasActiveRecipe
                && !HasCompletedRecipe
                && recipe.HasEnoughInputs(inventory, 1);
        }

        public bool TryCook(ProductionRecipeData recipe, Inventory inventory)
        {
            if (!CanCook(recipe, inventory))
            {
                if (recipe != null
                    && !HasActiveRecipe
                    && !HasCompletedRecipe
                    && UIManager.Instance != null)
                {
                    UIManager.Instance.ShowNotEnoughResourcesMessage();
                }

                return false;
            }

            recipe.SpendInputs(inventory, 1);
            progressData.ActiveRecipeId = recipe.RecipeId;
            progressData.CompletedRecipeId = string.Empty;
            progressData.CompletedBatches = 0;
            progressData.HasActiveBatch = true;
            progressData.CurrentBatchRemainingSeconds = recipe.SecondsPerBatch;
            RefreshWindow();
            return true;
        }

        public bool TryCollect(Inventory inventory)
        {
            LoadProgress();

            ProductionRecipeData recipe = CompletedRecipe;
            if (!CanUseKitchen() || recipe == null || !HasCompletedRecipe)
                return false;

            if (!recipe.CanAddOutputs(inventory, 1))
            {
                if (UIManager.Instance != null)
                    UIManager.Instance.ShowInventoryFullMessage();

                return false;
            }

            recipe.AddOutputs(inventory, 1);
            progressData.CompletedBatches = 0;
            progressData.CompletedRecipeId = string.Empty;
            RefreshWindow();
            return true;
        }

        public void CloseWindow()
        {
            bool wasOpen = currentPlayer != null
                || (activeWindow != null && activeWindow.gameObject.activeSelf);

            if (activeWindow != null)
                activeWindow.Hide();

            if (currentPlayer != null)
            {
                currentPlayer.IsControllable = true;
                currentPlayer = null;
            }

            if (wasOpen && UIManager.Instance != null)
            {
                UIManager.Instance.ToggleHUD(true);
                UIManager.Instance.SetActiveJoystick(true);
            }
        }

        private void OpenWindow()
        {
            activeWindow = GetWindow();
            if (activeWindow == null)
            {
                CloseWindow();
                return;
            }

            currentPlayer.IsControllable = false;

            if (UIManager.Instance != null)
            {
                UIManager.Instance.ReleaseJoystick();
                UIManager.Instance.ToggleHUD(false);
                UIManager.Instance.SetActiveJoystick(false);
            }

            activeWindow.transform.SetAsLastSibling();
            activeWindow.Show(this, currentPlayer);
        }

        private KitchenWindow GetWindow()
        {
            if (existingWindow != null)
                return existingWindow;

            if (activeWindow != null)
                return activeWindow;

            if (UIManager.Instance != null)
            {
                existingWindow = UIManager.Instance.GetComponentInChildren<KitchenWindow>(true);
                if (existingWindow != null)
                    return existingWindow;
            }

            existingWindow = FindFirstObjectByType<KitchenWindow>(FindObjectsInactive.Include);
            if (existingWindow != null)
                return existingWindow;

            KitchenWindow prefab = windowPrefab;
            if (prefab == null)
            {
                GameObject prefabObject = Resources.Load<GameObject>(WindowResourcePath);
                prefab = prefabObject != null
                    ? prefabObject.GetComponent<KitchenWindow>()
                    : null;
            }

            if (prefab == null)
            {
                Debug.LogWarning("Kitchen window prefab is not assigned.");
                return null;
            }

            Transform parent = UIManager.Instance != null
                ? UIManager.Instance.GetComponentInChildren<Canvas>(true)?.transform
                : null;

            activeWindow = Instantiate(prefab, parent);
            return activeWindow;
        }

        private void TickProduction(float deltaTime)
        {
            ProductionRecipeData recipe = ActiveRecipe;
            if (recipe == null)
            {
                progressData.HasActiveBatch = false;
                progressData.ActiveRecipeId = string.Empty;
                progressData.CurrentBatchRemainingSeconds = 0f;
                RefreshWindow();
                return;
            }

            progressData.CurrentBatchRemainingSeconds -= deltaTime;
            if (progressData.CurrentBatchRemainingSeconds > 0f)
                return;

            progressData.HasActiveBatch = false;
            progressData.CurrentBatchRemainingSeconds = 0f;
            progressData.CompletedBatches = 1;
            progressData.CompletedRecipeId = recipe.RecipeId;
            progressData.ActiveRecipeId = string.Empty;
            RefreshWindow();
        }

        private void RefreshWindow()
        {
            if (activeWindow != null && activeWindow.gameObject.activeInHierarchy)
                activeWindow.Refresh();
        }

        private void RefreshAvailability(bool force)
        {
            bool available = CanUseKitchen();
            if (!force && available == lastAvailability) return;

            lastAvailability = available;

            Collider trigger = GetComponent<Collider>();
            if (trigger != null)
                trigger.enabled = available;

            if (!available)
                CloseWindow();
        }

        private bool CanUseKitchen()
        {
            if (requiredBuildSite == null) return true;
            if (requiredBuildSite.IsBuilt) return true;

            return BuildingManager.Instance != null
                && BuildingManager.Instance.IsSiteBuilt(requiredBuildSite.SiteId);
        }

        private bool ContainsRecipe(ProductionRecipeData recipe)
        {
            if (recipe == null || recipes == null) return false;

            for (int i = 0; i < recipes.Count; i++)
            {
                if (recipes[i] == recipe)
                    return true;
            }

            return false;
        }

        private ProductionRecipeData GetRecipeById(string recipeId)
        {
            if (string.IsNullOrWhiteSpace(recipeId) || recipes == null)
                return null;

            for (int i = 0; i < recipes.Count; i++)
            {
                ProductionRecipeData recipe = recipes[i];
                if (recipe != null && recipe.RecipeId == recipeId)
                    return recipe;
            }

            return null;
        }

        private float GetProgress01()
        {
            ProductionRecipeData recipe = ActiveRecipe;
            if (progressData == null || recipe == null || !progressData.HasActiveBatch)
                return 0f;

            return Mathf.Clamp01(
                1f - progressData.CurrentBatchRemainingSeconds / recipe.SecondsPerBatch);
        }

        private void LoadRecipesFromResources()
        {
            if (recipes == null)
                recipes = new List<ProductionRecipeData>();

            ProductionRecipeData[] resourceRecipes =
                Resources.LoadAll<ProductionRecipeData>(RecipeResourcePath);

            for (int i = 0; i < resourceRecipes.Length; i++)
            {
                ProductionRecipeData recipe = resourceRecipes[i];
                if (recipe != null && !recipes.Contains(recipe))
                    recipes.Add(recipe);
            }

            recipes.Sort(CompareRecipes);
        }

        private static int CompareRecipes(
            ProductionRecipeData left,
            ProductionRecipeData right)
        {
            if (ReferenceEquals(left, right)) return 0;
            if (left == null) return 1;
            if (right == null) return -1;

            int orderComparison = left.SortOrder.CompareTo(right.SortOrder);
            if (orderComparison != 0)
                return orderComparison;

            return string.Compare(
                left.DisplayName,
                right.DisplayName,
                System.StringComparison.CurrentCulture);
        }

        private void LoadProgress()
        {
            if (progressLoaded) return;
            progressLoaded = true;

            if (IslandManager.Instance == null)
            {
                progressData = new ProductionBuildingProgressData(ProductionId);
                return;
            }

            BuildingProgressData buildingProgress = IslandManager.Instance.LoadBuildingProgressData();
            progressData = FindProgressData(buildingProgress);
            if (progressData == null)
            {
                progressData = new ProductionBuildingProgressData(ProductionId);
                buildingProgress.ProductionBuildings.Add(progressData);
            }

            progressData.EnsureDefaults();
        }

        private ProductionBuildingProgressData FindProgressData(BuildingProgressData buildingProgress)
        {
            if (buildingProgress == null || buildingProgress.ProductionBuildings == null)
                return null;

            string id = ProductionId;
            for (int i = 0; i < buildingProgress.ProductionBuildings.Count; i++)
            {
                ProductionBuildingProgressData data = buildingProgress.ProductionBuildings[i];
                if (data != null && data.ProductionId == id)
                    return data;
            }

            return null;
        }

        private void SaveProgress(GameData gameData)
        {
            if (gameData == null || progressData == null) return;

            gameData.EnsureDefaults(System.Enum.GetValues(typeof(AnimalType)).Length);

            BuildingProgressData buildingProgress = gameData.BuildingProgress;
            ProductionBuildingProgressData savedData = FindProgressData(buildingProgress);
            if (savedData == null)
            {
                buildingProgress.ProductionBuildings.Add(progressData);
                return;
            }

            savedData.QueuedBatches = 0;
            savedData.CompletedBatches = progressData.CompletedBatches;
            savedData.HasActiveBatch = progressData.HasActiveBatch;
            savedData.CurrentBatchRemainingSeconds = progressData.CurrentBatchRemainingSeconds;
            savedData.ActiveRecipeId = progressData.ActiveRecipeId;
            savedData.CompletedRecipeId = progressData.CompletedRecipeId;
        }

        private string GetProductionId()
        {
            if (!string.IsNullOrWhiteSpace(resolvedProductionId))
                return resolvedProductionId;

            if (!string.IsNullOrWhiteSpace(productionId))
                resolvedProductionId = productionId;
            else if (requiredBuildSite != null)
                resolvedProductionId = requiredBuildSite.SiteId;
            else
                resolvedProductionId = gameObject.name;

            return resolvedProductionId;
        }
    }
}
