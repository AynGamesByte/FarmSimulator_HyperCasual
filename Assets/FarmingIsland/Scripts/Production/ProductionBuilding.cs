using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    [RequireComponent(typeof(Collider))]
    public class ProductionBuilding : MonoBehaviour
    {
        private const string UpgradeConfigResourcePath =
            "Production/DefaultProduction";
        private const string WindmillUpgradeConfigResourcePath =
            "Production/WindmillProduction";
        private const string WindmillRecipeId = "windmill_flour";

        [Header("Identity")]
        [SerializeField] private string productionId;
        [SerializeField] private BuildSite requiredBuildSite;
        [SerializeField] private ProductionRecipeData recipe;
        [SerializeField] private ProductionUpgradeConfig upgradeConfig;

        [Header("UI")]
        [SerializeField] private ProductionWindow windowPrefab;
        [SerializeField] private ProductionWindow existingWindow;

        [Header("Interaction")]
        [SerializeField] private string interactionLabelOverride;
        [SerializeField] private Transform interactionPoint;

        private ProductionWindow activeWindow;
        private PlayerController currentPlayer;
        private ProductionBuildingProgressData progressData;
        private string resolvedProductionId;
        private bool progressLoaded;
        private AudioSource productionAudioSource;

        public ProductionRecipeData Recipe => recipe;
        public int QueuedBatches => progressData != null ? progressData.QueuedBatches : 0;
        public int CompletedBatches => progressData != null ? progressData.CompletedBatches : 0;
        public bool HasActiveBatch => progressData != null && progressData.HasActiveBatch;
        public float CurrentBatchRemainingSeconds => progressData != null ? progressData.CurrentBatchRemainingSeconds : 0f;
        public int Level => progressData != null
            ? Mathf.Clamp(progressData.ProductionLevel, 1, MaxLevel)
            : 1;
        public int MaxLevel => upgradeConfig != null
            ? upgradeConfig.MaxLevel
            : 1;
        public ProductionLevelDefinition CurrentLevelDefinition =>
            upgradeConfig != null
                ? upgradeConfig.GetLevel(Level)
                : null;
        public ProductionLevelDefinition NextLevelDefinition =>
            upgradeConfig != null
                ? upgradeConfig.GetNextLevel(Level)
                : null;
        public float CurrentBatchDuration => CurrentLevelDefinition != null
            ? CurrentLevelDefinition.SecondsPerBatch
            : 60f;
        public int QueueCapacity => CurrentLevelDefinition != null
            ? CurrentLevelDefinition.QueueCapacity
            : 1;
        public float OutputMultiplier => CurrentLevelDefinition != null
            ? CurrentLevelDefinition.OutputMultiplier
            : 1f;
        public int LoadedBatchCount => QueuedBatches + (HasActiveBatch ? 1 : 0);
        public int FreeQueueSlots => Mathf.Max(0, QueueCapacity - LoadedBatchCount);
        public float Progress01 => GetProgress01();
        public string ProductionId => GetProductionId();
        public void EnsureProgressLoaded() => LoadProgress();

        private void Awake()
        {
            Collider trigger = GetComponent<Collider>();
            trigger.isTrigger = true;

            if (upgradeConfig == null)
            {
                string configPath = recipe != null
                    && recipe.RecipeId == WindmillRecipeId
                        ? WindmillUpgradeConfigResourcePath
                        : UpgradeConfigResourcePath;
                upgradeConfig =
                    Resources.Load<ProductionUpgradeConfig>(
                        configPath);

                if (upgradeConfig == null
                    && configPath != UpgradeConfigResourcePath)
                {
                    upgradeConfig =
                        Resources.Load<ProductionUpgradeConfig>(
                            UpgradeConfigResourcePath);
                }
            }
        }

        private System.Collections.IEnumerator Start()
        {
            while (IslandManager.Instance == null || !IslandManager.Instance.IsGameDataLoaded)
                yield return null;
            LoadProgress();
            UpdateProductionAudio();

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
            PlayerInteraction.Unregister(this);
            CloseWindow();

            if (productionAudioSource != null)
                productionAudioSource.Stop();
        }

        private void Update()
        {
            if (IslandManager.Instance == null || !IslandManager.Instance.IsGameDataLoaded) return;
            if (CanUseProduction() && progressData != null)
                TickProduction(Time.deltaTime);

            UpdateProductionAudio();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            if (!CanUseProduction()) return;

            currentPlayer = other.GetComponent<PlayerController>();
            if (currentPlayer == null) return;

            RegisterInteraction(currentPlayer);
        }

        private void OnTriggerExit(Collider other)
        {
            if (!other.CompareTag("Player")) return;

            PlayerInteraction.Unregister(this);
            CloseWindow();
            currentPlayer = null;
        }

        public bool TryQueueBatch(Inventory inventory, int batches = 1)
        {
            LoadProgress();

            batches = Mathf.Max(1, batches);
            if (!CanUseProduction() || recipe == null || !recipe.IsValid) return false;

            if (!CanQueueBatches(batches))
            {
                UIManager.Instance?.ShowMessage(
                    LocalizationManager.Tr(
                        "ui.production.queue_full",
                        "Production queue is full"));
                return false;
            }

            if (!recipe.HasEnoughInputs(inventory, batches))
            {
                if (UIManager.Instance != null)
                    UIManager.Instance.ShowNotEnoughResourcesMessage();

                return false;
            }

            recipe.SpendInputs(inventory, batches);
            progressData.QueuedBatches += batches;

            if (inventory != null && inventory.CompareTag("Player"))
            {
                QuestEvents.ReportPlayerItemProgress(
                    QuestType.QueueProduction,
                    resolvedProductionId,
                    batches);
            }

            StartNextBatchIfNeeded();
            RefreshWindow();
            IslandManager.Instance?.RequestSaveCheckpoint();
            return true;
        }

        public bool CanCollect(Inventory inventory, int rewardMultiplier = 1)
        {
            LoadProgress();

            if (!CanUseProduction()
                || recipe == null
                || !recipe.IsValid
                || progressData == null
                || inventory == null)
            {
                return false;
            }

            int multiplier = Mathf.Max(1, rewardMultiplier);
            if (multiplier > 1 && GetProjectedBonusAmount(multiplier) <= 0)
                return false;

            ProductionItemStack output = recipe.FirstOutput;
            int amount = GetCollectableOutputAmount(output, multiplier);
            return amount > 0
                && inventory.GetAddableAmount(output.Item.ItemId, amount) > 0;
        }

        public bool TryCollect(
            Inventory inventory,
            int rewardMultiplier = 1)
        {
            LoadProgress();

            if (!CanUseProduction()
                || recipe == null
                || !recipe.IsValid
                || progressData == null
                || inventory == null)
            {
                return false;
            }

            int multiplier = Mathf.Max(1, rewardMultiplier);
            if (multiplier > 1)
            {
                int bonusAmount = GetProjectedBonusAmount(multiplier);
                if (bonusAmount <= 0)
                    return false;

                progressData.PendingBonusOutputAmount = AddClamped(
                    progressData.PendingBonusOutputAmount,
                    bonusAmount);
                progressData.RewardedCompletedBatches =
                    progressData.CompletedBatches;
            }

            ProductionItemStack output = recipe.FirstOutput;
            int baseRemaining = GetRemainingBaseOutputAmount(output);
            int requestedAmount = AddClamped(
                baseRemaining,
                progressData.PendingBonusOutputAmount);
            int collectedAmount = inventory.AddProducedItemUpTo(
                output.Item.ItemId,
                requestedAmount);
            if (collectedAmount <= 0)
            {
                UIManager.Instance?.ShowInventoryFullMessage();
                RefreshWindow();
                return false;
            }

            int collectedFromBase = Mathf.Min(
                collectedAmount,
                baseRemaining);
            int baseOutputAmount = GetOutputAmount(
                output,
                progressData.CompletedBatches);
            progressData.CollectedOutputAmount = AddClamped(
                progressData.CollectedOutputAmount,
                collectedFromBase);
            progressData.PendingBonusOutputAmount = Mathf.Max(
                0,
                progressData.PendingBonusOutputAmount
                    - (collectedAmount - collectedFromBase));

            int experienceToGrant =
                CalculateNewProductionExperience(baseOutputAmount);
            RemoveFullyCollectedBatches(output);

            if (inventory != null && inventory.CompareTag("Player"))
            {
                if (experienceToGrant > 0)
                    ExperienceManager.Instance?.AddExperience(experienceToGrant);

                QuestEvents.ReportPlayerItemProgress(
                    QuestType.ProduceItem,
                    output.Item.ItemId,
                    collectedAmount);
            }

            if (GetCollectableOutputAmount(output) > 0)
                UIManager.Instance?.ShowInventoryFullMessage();

            RefreshWindow();
            IslandManager.Instance?.RequestSaveCheckpoint();
            return true;
        }

        public int GetAvailableInputBatches(Inventory inventory)
        {
            if (inventory == null || recipe == null || !recipe.IsValid) return 0;

            int batches = int.MaxValue;
            for (int i = 0; i < recipe.Inputs.Count; i++)
            {
                ProductionItemStack input = recipe.Inputs[i];
                if (input == null || !input.IsValid) continue;

                int itemBatches = inventory.CountItem(input.Item.ItemId) / input.Amount;
                if (itemBatches < batches)
                    batches = itemBatches;
            }

            return batches == int.MaxValue ? 0 : Mathf.Max(0, batches);
        }

        public bool CanQueueBatches(int batches = 1)
        {
            batches = Mathf.Max(1, batches);
            return LoadedBatchCount + batches <= QueueCapacity;
        }

        public int GetOutputAmount(
            ProductionItemStack output,
            int batches,
            int rewardMultiplier = 1)
        {
            if (recipe == null) return 0;

            return recipe.GetOutputAmount(
                output,
                Mathf.Max(0, batches) * Mathf.Max(1, rewardMultiplier),
                OutputMultiplier);
        }

        public int GetCollectableOutputAmount(
            ProductionItemStack output,
            int rewardMultiplier = 1)
        {
            LoadProgress();
            if (output == null
                || !output.IsValid
                || progressData == null)
            {
                return 0;
            }

            int amount = AddClamped(
                GetRemainingBaseOutputAmount(output),
                progressData.PendingBonusOutputAmount);
            return AddClamped(
                amount,
                GetProjectedBonusAmount(Mathf.Max(1, rewardMultiplier)));
        }

        private int GetRemainingBaseOutputAmount(
            ProductionItemStack output)
        {
            int total = GetOutputAmount(
                output,
                progressData != null ? progressData.CompletedBatches : 0);
            return Mathf.Max(
                0,
                total - (progressData != null
                    ? progressData.CollectedOutputAmount
                    : 0));
        }

        private int GetProjectedBonusAmount(int rewardMultiplier)
        {
            if (progressData == null
                || recipe == null
                || rewardMultiplier <= 1
                || progressData.CompletedBatches
                    <= progressData.RewardedCompletedBatches)
            {
                return 0;
            }

            ProductionItemStack output = recipe.FirstOutput;
            int allBatchBonus = GetOutputAmount(
                    output,
                    progressData.CompletedBatches,
                    rewardMultiplier)
                - GetOutputAmount(
                    output,
                    progressData.CompletedBatches);
            int alreadyRewardedBonus = GetOutputAmount(
                    output,
                    progressData.RewardedCompletedBatches,
                    rewardMultiplier)
                - GetOutputAmount(
                    output,
                    progressData.RewardedCompletedBatches);
            return Mathf.Max(0, allBatchBonus - alreadyRewardedBonus);
        }

        private int CalculateNewProductionExperience(
            int baseOutputAmount)
        {
            if (progressData == null
                || baseOutputAmount <= 0
                || progressData.CollectedOutputAmount <= 0)
            {
                return 0;
            }

            int totalExperience =
                ExperienceRewardRules.GetProductionExperience(
                    recipe,
                    progressData.CompletedBatches);
            long proportionalExperience =
                (long)progressData.CollectedOutputAmount
                * totalExperience
                / baseOutputAmount;
            int targetAwardedExperience =
                proportionalExperience >= totalExperience
                    ? totalExperience
                    : (int)proportionalExperience;
            int experience = Mathf.Max(
                0,
                targetAwardedExperience
                    - progressData.AwardedProductionExperience);
            progressData.AwardedProductionExperience = Mathf.Max(
                progressData.AwardedProductionExperience,
                targetAwardedExperience);
            return experience;
        }

        private int RemoveFullyCollectedBatches(
            ProductionItemStack output)
        {
            if (progressData == null
                || progressData.CompletedBatches <= 0
                || progressData.CollectedOutputAmount <= 0)
            {
                return 0;
            }

            int low = 0;
            int high = progressData.CompletedBatches;
            while (low < high)
            {
                int middle = low + (high - low + 1) / 2;
                if (GetOutputAmount(output, middle)
                    <= progressData.CollectedOutputAmount)
                {
                    low = middle;
                }
                else
                {
                    high = middle - 1;
                }
            }

            int completedBatches = low;
            if (completedBatches <= 0)
                return 0;

            progressData.CollectedOutputAmount -=
                GetOutputAmount(output, completedBatches);
            progressData.CompletedBatches -= completedBatches;
            progressData.RewardedCompletedBatches = Mathf.Max(
                0,
                progressData.RewardedCompletedBatches - completedBatches);
            progressData.AwardedProductionExperience = Mathf.Max(
                0,
                progressData.AwardedProductionExperience
                    - ExperienceRewardRules.GetProductionExperience(
                        recipe,
                        completedBatches));
            return completedBatches;
        }

        private static int AddClamped(int left, int right)
        {
            if (left >= int.MaxValue - right)
                return int.MaxValue;

            return left + right;
        }

        public bool TryUpgrade(Inventory inventory)
        {
            LoadProgress();

            ProductionLevelDefinition next = NextLevelDefinition;
            if (next == null)
                return false;

            if (!next.HasEnough(inventory))
            {
                UIManager.Instance?.ShowNotEnoughResourcesMessage();
                AudioManager.Instance?.PlaySFX(AudioID.UI_Decline);
                return false;
            }

            float oldDuration = CurrentBatchDuration;
            float remainingRatio = oldDuration > 0f
                ? Mathf.Clamp01(
                    progressData.CurrentBatchRemainingSeconds
                    / oldDuration)
                : 0f;

            next.Spend(inventory);
            progressData.ProductionLevel =
                Mathf.Clamp(next.Level, 1, MaxLevel);

            if (progressData.HasActiveBatch)
            {
                progressData.CurrentBatchRemainingSeconds =
                    CurrentBatchDuration * remainingRatio;
            }

            RefreshWindow();
            IslandManager.Instance?.RequestSaveCheckpoint();
            return true;
        }

        private void TickProduction(float deltaTime)
        {
            StartNextBatchIfNeeded();

            if (!progressData.HasActiveBatch) return;

            progressData.CurrentBatchRemainingSeconds -= deltaTime;
            if (deltaTime > 0f) SaveManager.Instance?.MarkDirty();

            while (progressData.HasActiveBatch && progressData.CurrentBatchRemainingSeconds <= 0f)
            {
                progressData.CompletedBatches++;

                if (progressData.QueuedBatches > 0)
                {
                    progressData.QueuedBatches--;
                    progressData.CurrentBatchRemainingSeconds +=
                        CurrentBatchDuration;
                }
                else
                {
                    progressData.HasActiveBatch = false;
                    progressData.CurrentBatchRemainingSeconds = 0f;
                }
            }
        }

        private void StartNextBatchIfNeeded()
        {
            if (progressData == null || recipe == null || progressData.HasActiveBatch) return;
            if (progressData.QueuedBatches <= 0) return;

            progressData.QueuedBatches--;
            progressData.HasActiveBatch = true;
            progressData.CurrentBatchRemainingSeconds =
                CurrentBatchDuration;
        }

        private void UpdateProductionAudio()
        {
            bool shouldPlay = CanUseProduction()
                && progressData != null
                && progressData.HasActiveBatch;

            if (!shouldPlay)
            {
                if (productionAudioSource != null && productionAudioSource.isPlaying)
                    productionAudioSource.Stop();

                return;
            }

            if (productionAudioSource == null && AudioManager.Instance != null)
            {
                AudioID? audioID = ResolveProductionAudioID();
                if (audioID.HasValue)
                {
                    productionAudioSource = AudioManager.Instance.CreateLoopingSFXSource(
                        gameObject,
                        audioID.Value,
                        0.55f,
                        spatial: true);
                }
            }

            if (productionAudioSource != null && !productionAudioSource.isPlaying)
                productionAudioSource.Play();
        }

        private AudioID? ResolveProductionAudioID()
        {
            string id = ProductionId.ToLowerInvariant();
            if (id.Contains("sawmill")) return AudioID.Sawmill;
            if (id.Contains("stone")) return AudioID.StoneCutter;
            if (id.Contains("windmill")) return AudioID.Windmill;
            return null;
        }

        private bool CanUseProduction()
        {
            if (requiredBuildSite == null) return true;
            if (requiredBuildSite.IsBuilt) return true;

            return BuildingManager.Instance != null && BuildingManager.Instance.IsSiteBuilt(requiredBuildSite.SiteId);
        }

        private void OpenWindow()
        {
            ProductionWindow window = GetWindow();
            if (window == null)
            {
                CloseWindow();
                return;
            }

            activeWindow = window;
            activeWindow.transform.SetAsLastSibling();
            activeWindow.Show(this, currentPlayer);
        }

        public void CloseWindow()
        {
            if (activeWindow != null)
                activeWindow.Hide();

            currentPlayer = null;
            PlayerInteraction.Resume(this);
        }

        private void RegisterInteraction(PlayerController player)
        {
            PlayerInteraction.Register(
                this,
                player,
                interactionPoint,
                () => PlayerInteraction.ResolveLabel(
                    interactionLabelOverride,
                    ProductionWindow.GetBuildingTitle(recipe)),
                () =>
                {
                    currentPlayer = player;
                    OpenWindow();
                });
        }

        private void RefreshWindow()
        {
            if (activeWindow != null && activeWindow.gameObject.activeInHierarchy)
                activeWindow.Refresh();
        }

        private ProductionWindow GetWindow()
        {
            if (existingWindow != null)
                return existingWindow;

            if (activeWindow != null)
                return activeWindow;

            if (UIManager.Instance != null)
            {
                existingWindow = UIManager.Instance.GetComponentInChildren<ProductionWindow>(true);
                if (existingWindow != null)
                    return existingWindow;
            }

            existingWindow = FindFirstObjectByType<ProductionWindow>(FindObjectsInactive.Include);
            if (existingWindow != null)
                return existingWindow;

            Transform parent = UIManager.Instance != null
                ? UIManager.Instance.UiRoot
                : null;
            ProductionWindow prefab = windowPrefab;
            if (prefab == null)
                prefab = Resources.Load<ProductionWindow>("UI/ProductionWindow");

            if (prefab == null)
            {
                Debug.LogWarning("Production window is not assigned and the shared UI prefab was not found.");
                return null;
            }

            activeWindow = Instantiate(prefab, parent);
            return activeWindow;
        }

        private float GetProgress01()
        {
            if (progressData == null || recipe == null || !progressData.HasActiveBatch)
                return 0f;

            float duration = CurrentBatchDuration;
            if (duration <= 0f) return 0f;

            return Mathf.Clamp01(1f - progressData.CurrentBatchRemainingSeconds / duration);
        }

        private void LoadProgress()
        {
            if (IslandManager.Instance == null || !IslandManager.Instance.IsGameDataLoaded) return;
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
            if (buildingProgress == null || buildingProgress.ProductionBuildings == null) return null;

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

            gameData.EnsureDefaults();

            BuildingProgressData buildingProgress = gameData.BuildingProgress;
            ProductionBuildingProgressData savedData = FindProgressData(buildingProgress);
            if (savedData == null)
            {
                buildingProgress.ProductionBuildings.Add(progressData);
                return;
            }

            savedData.QueuedBatches = progressData.QueuedBatches;
            savedData.CompletedBatches = progressData.CompletedBatches;
            savedData.CollectedOutputAmount =
                progressData.CollectedOutputAmount;
            savedData.RewardedCompletedBatches =
                progressData.RewardedCompletedBatches;
            savedData.PendingBonusOutputAmount =
                progressData.PendingBonusOutputAmount;
            savedData.AwardedProductionExperience =
                progressData.AwardedProductionExperience;
            savedData.HasActiveBatch = progressData.HasActiveBatch;
            savedData.CurrentBatchRemainingSeconds = progressData.CurrentBatchRemainingSeconds;
            savedData.ProductionLevel = progressData.ProductionLevel;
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
