using System;
using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    [RequireComponent(typeof(Collider))]
    public class KitchenBuilding : MonoBehaviour
    {
        private const string KitchenSiteId = "kitchen_01";
        private const string DefaultProductionId =
            "kitchen_01_production";
        private const string RecipeResourcePath =
            "ProductionRecipes/Kitchen";
        private const string WindowResourcePath =
            "UI/KitchenWindow";
        private const string ConfigResourcePath =
            "Kitchen/DefaultKitchen";
        [Header("Identity")]
        [SerializeField] private string productionId =
            DefaultProductionId;
        [SerializeField] private BuildSite requiredBuildSite;
        [SerializeField] private List<ProductionRecipeData> recipes =
            new List<ProductionRecipeData>();
        [SerializeField] private KitchenUpgradeConfig upgradeConfig;

        private readonly List<ProductionRecipeData> availableRecipes =
            new List<ProductionRecipeData>();

        [Header("UI")]
        [SerializeField] private KitchenWindow windowPrefab;
        [SerializeField] private KitchenWindow existingWindow;

        [Header("Interaction")]
        [SerializeField] private string interactionLabelOverride;
        [SerializeField] private Transform interactionPoint;

        public event Action Changed;

        private KitchenWindow activeWindow;
        private PlayerController currentPlayer;
        private ProductionBuildingProgressData progressData;
        private string resolvedProductionId;
        private bool progressLoaded;
        private bool lastAvailability;
        private int lastReadySlotCount = -1;
        private float nextCompletionCheck;
        private AudioSource ovenAudioSource;

        public IReadOnlyList<ProductionRecipeData> Recipes =>
            availableRecipes;
        public string ProductionId => GetProductionId();
        public int Level =>
            progressData != null
                ? Mathf.Clamp(progressData.KitchenLevel, 1, MaxLevel)
                : 1;
        public int MaxLevel =>
            upgradeConfig != null ? upgradeConfig.MaxLevel : 10;
        public int SlotCapacity
        {
            get
            {
                KitchenLevelDefinition definition =
                    CurrentLevelDefinition;
                return definition != null
                    ? definition.SlotCount
                    : GetFallbackSlotCount(Level);
            }
        }
        public int MaxSlotCount =>
            upgradeConfig != null
                ? upgradeConfig.MaxSlotCount
                : 4;
        public float SpeedMultiplier
        {
            get
            {
                KitchenLevelDefinition definition =
                    CurrentLevelDefinition;
                return definition != null
                    ? definition.SpeedMultiplier
                    : GetFallbackSpeedMultiplier(Level);
            }
        }
        public KitchenLevelDefinition CurrentLevelDefinition =>
            upgradeConfig != null
                ? upgradeConfig.GetLevel(Level)
                : null;
        public KitchenLevelDefinition NextLevelDefinition =>
            upgradeConfig != null
                ? upgradeConfig.GetNextLevel(Level)
                : null;
        public bool HasFreeSlot => FindFreeSlotIndex() >= 0;
        public int OccupiedSlotCount => CountSlots(readyOnly: false);
        public int ReadySlotCount => CountSlots(readyOnly: true);

        // Compatibility properties for the original single-slot kitchen.
        public bool HasActiveRecipe =>
            FindFirstSlot(ready: false, activeOnly: true) >= 0;
        public bool HasCompletedRecipe => ReadySlotCount > 0;
        public float RemainingSeconds
        {
            get
            {
                int index =
                    FindFirstSlot(ready: false, activeOnly: true);
                return index >= 0 ? GetSlotRemainingSeconds(index) : 0f;
            }
        }
        public ProductionRecipeData ActiveRecipe
        {
            get
            {
                int index =
                    FindFirstSlot(ready: false, activeOnly: true);
                return index >= 0 ? GetSlotRecipe(index) : null;
            }
        }
        public ProductionRecipeData CompletedRecipe
        {
            get
            {
                int index =
                    FindFirstSlot(ready: true, activeOnly: false);
                return index >= 0 ? GetSlotRecipe(index) : null;
            }
        }
        public float Progress01
        {
            get
            {
                int index =
                    FindFirstSlot(ready: false, activeOnly: true);
                return index >= 0 ? GetSlotProgress01(index) : 0f;
            }
        }

        [RuntimeInitializeOnLoadMethod(
            RuntimeInitializeLoadType.AfterSceneLoad)]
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

                if (site.GetComponentInChildren<KitchenBuilding>(true)
                    != null)
                {
                    return;
                }

                GameObject triggerObject =
                    new GameObject("KitchenTrigger");
                triggerObject.transform.SetParent(site.transform, false);
                triggerObject.transform.localPosition = Vector3.up;

                BoxCollider trigger =
                    triggerObject.AddComponent<BoxCollider>();
                trigger.isTrigger = true;
                trigger.size = new Vector3(5f, 2f, 5f);

                KitchenBuilding kitchen =
                    triggerObject.AddComponent<KitchenBuilding>();
                kitchen.requiredBuildSite = site;
                return;
            }
        }

        private void Awake()
        {
            Collider trigger = GetComponent<Collider>();
            trigger.isTrigger = true;

            if (upgradeConfig == null)
            {
                upgradeConfig =
                    Resources.Load<KitchenUpgradeConfig>(
                        ConfigResourcePath);
            }

            LoadRecipesFromResources();
        }

        private void Start()
        {
            LoadProgress();
            RefreshAvailability(force: true);
            lastReadySlotCount = ReadySlotCount;
            UpdateCookingAudio();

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

            if (ovenAudioSource != null)
                ovenAudioSource.Stop();
        }

        private void Update()
        {
            RefreshAvailability(force: false);
            UpdateCookingAudio();
            if (!CanUseKitchen() || progressData == null)
                return;

            if (Time.unscaledTime < nextCompletionCheck)
                return;

            nextCompletionCheck = Time.unscaledTime + 0.25f;
            int readyCount = ReadySlotCount;
            if (readyCount == lastReadySlotCount)
                return;

            lastReadySlotCount = readyCount;
            NotifyChanged();
        }

        private void UpdateCookingAudio()
        {
            bool shouldPlay = CanUseKitchen()
                && progressData != null
                && HasActiveRecipe;

            if (!shouldPlay)
            {
                if (ovenAudioSource != null && ovenAudioSource.isPlaying)
                    ovenAudioSource.Stop();

                return;
            }

            if (ovenAudioSource == null && AudioManager.Instance != null)
            {
                ovenAudioSource = AudioManager.Instance.CreateLoopingSFXSource(
                    gameObject,
                    AudioID.OvenFire,
                    0.45f,
                    spatial: true);
            }

            if (ovenAudioSource != null && !ovenAudioSource.isPlaying)
                ovenAudioSource.Play();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!CanUseKitchen()) return;

            PlayerController player =
                other.GetComponentInParent<PlayerController>();
            if (player == null || !player.CompareTag("Player"))
                return;

            currentPlayer = player;
            RegisterInteraction(player);
        }

        private void OnTriggerExit(Collider other)
        {
            PlayerController player =
                other.GetComponentInParent<PlayerController>();
            if (player == null || !player.CompareTag("Player"))
                return;

            PlayerInteraction.Unregister(this);
            CloseWindow();
        }

        public bool CanCook(
            ProductionRecipeData recipe,
            Inventory inventory)
        {
            LoadProgress();

            return CanUseKitchen()
                && ContainsRecipe(recipe)
                && recipe.IsValid
                && HasFreeSlot
                && recipe.HasEnoughInputs(inventory, 1);
        }

        public bool TryCook(
            ProductionRecipeData recipe,
            Inventory inventory)
        {
            LoadProgress();
            int slotIndex = FindFreeSlotIndex();

            if (!CanUseKitchen()
                || !ContainsRecipe(recipe)
                || recipe == null
                || !recipe.IsValid
                || slotIndex < 0)
            {
                return false;
            }

            if (!recipe.HasEnoughInputs(inventory, 1))
            {
                UIManager.Instance
                    ?.ShowNotEnoughResourcesMessage();
                return false;
            }

            recipe.SpendInputs(inventory, 1);

            float duration = GetEffectiveCookingSeconds(recipe);
            long nowTicks = DateTime.UtcNow.Ticks;
            KitchenCookingSlotProgressData slot =
                progressData.KitchenSlots[slotIndex];
            slot.RecipeId = recipe.RecipeId;
            slot.StartedUtcTicks = nowTicks;
            slot.FinishUtcTicks =
                SafeAddTicks(
                    nowTicks,
                    TimeSpan.FromSeconds(duration).Ticks);
            slot.CollectionBonusState = 0;

            AudioManager.Instance?.PlaySFX(AudioID.UI_Accept);
            NotifyChanged();
            return true;
        }

        public bool TryCollect(
            int slotIndex,
            Inventory inventory)
        {
            return TryCollect(
                slotIndex,
                inventory,
                out int _);
        }

        public bool TryCollect(
            int slotIndex,
            Inventory inventory,
            out int collectedAmount)
        {
            collectedAmount = 0;
            LoadProgress();
            if (!CanUseKitchen()
                || !IsSlotUnlocked(slotIndex)
                || !IsSlotReady(slotIndex))
            {
                return false;
            }

            ProductionRecipeData recipe =
                GetSlotRecipe(slotIndex);
            if (recipe == null)
            {
                ClearSlot(slotIndex);
                return false;
            }

            KitchenCookingSlotProgressData slot =
                GetSlotData(slotIndex);
            if (slot == null)
                return false;

            if (slot.CollectionBonusState <= 0)
            {
                slot.CollectionBonusState = PerkEffects.Roll(
                    PerkEffectType.KitchenExtraPortionChance)
                    ? 2
                    : 1;
            }

            int bonusPortions = slot.CollectionBonusState == 2 ? 1 : 0;
            if (!CanAddKitchenOutputs(recipe, inventory, bonusPortions))
            {
                UIManager.Instance?.ShowInventoryFullMessage();
                return false;
            }

            AddKitchenOutputs(recipe, inventory, bonusPortions);

            if (inventory != null && inventory.CompareTag("Player"))
            {
                ExperienceManager.Instance?.AddCookingExperience(recipe);

                for (int i = 0; i < recipe.Outputs.Count; i++)
                {
                    ProductionItemStack output = recipe.Outputs[i];
                    if (output == null || !output.IsValid) continue;

                    QuestEvents.ReportPlayerItemProgress(
                        QuestType.CookRecipe,
                        output.Item.ItemId,
                        GetKitchenOutputAmount(
                            recipe,
                            output,
                            bonusPortions));
                }
            }

            collectedAmount = GetKitchenOutputAmount(
                recipe,
                recipe.FirstOutput,
                bonusPortions);
            ClearSlot(slotIndex);
            AudioManager.Instance?.PlaySFX(AudioID.Pop);
            NotifyChanged();
            return true;
        }

        private static bool CanAddKitchenOutputs(
            ProductionRecipeData recipe,
            Inventory inventory,
            int bonusPortions)
        {
            if (recipe == null || inventory == null || !recipe.IsValid)
                return false;

            for (int i = 0; i < recipe.Outputs.Count; i++)
            {
                ProductionItemStack output = recipe.Outputs[i];
                if (output == null || !output.IsValid) continue;

                if (!inventory.CanAddItem(
                        output.Item.ItemId,
                        GetKitchenOutputAmount(
                            recipe,
                            output,
                            bonusPortions)))
                {
                    return false;
                }
            }

            return true;
        }

        private static void AddKitchenOutputs(
            ProductionRecipeData recipe,
            Inventory inventory,
            int bonusPortions)
        {
            if (recipe == null || inventory == null) return;

            for (int i = 0; i < recipe.Outputs.Count; i++)
            {
                ProductionItemStack output = recipe.Outputs[i];
                if (output == null || !output.IsValid) continue;

                inventory.TryAddProducedItem(
                    output.Item.ItemId,
                    GetKitchenOutputAmount(
                        recipe,
                        output,
                        bonusPortions));
            }
        }

        private static int GetKitchenOutputAmount(
            ProductionRecipeData recipe,
            ProductionItemStack output,
            int bonusPortions)
        {
            if (recipe == null || output == null || !output.IsValid)
                return 0;

            return recipe.GetOutputAmount(output, 1)
                + Mathf.Max(0, bonusPortions);
        }

        public bool TryCollect(Inventory inventory)
        {
            int slotIndex =
                FindFirstSlot(ready: true, activeOnly: false);
            return slotIndex >= 0
                && TryCollect(slotIndex, inventory);
        }

        public bool TryUpgrade(Inventory inventory)
        {
            LoadProgress();

            KitchenLevelDefinition next = NextLevelDefinition;
            if (next == null)
                return false;

            if (!next.HasEnough(inventory))
            {
                UIManager.Instance
                    ?.ShowNotEnoughResourcesMessage();
                AudioManager.Instance?.PlaySFX(
                    AudioID.UI_Decline);
                return false;
            }

            next.Spend(inventory);
            progressData.KitchenLevel =
                Mathf.Clamp(next.Level, 1, MaxLevel);
            EnsureSlotData();

            AudioManager.Instance?.PlaySFX(AudioID.Cash);
            NotifyChanged();
            return true;
        }

        public bool IsSlotUnlocked(int slotIndex)
        {
            return slotIndex >= 0 && slotIndex < SlotCapacity;
        }

        public bool IsSlotOccupied(int slotIndex)
        {
            KitchenCookingSlotProgressData slot =
                GetSlotData(slotIndex);
            return slot != null && slot.IsOccupied;
        }

        public bool IsSlotReady(int slotIndex)
        {
            KitchenCookingSlotProgressData slot =
                GetSlotData(slotIndex);
            return slot != null
                && slot.IsOccupied
                && slot.FinishUtcTicks > 0L
                && slot.FinishUtcTicks <= DateTime.UtcNow.Ticks;
        }

        public ProductionRecipeData GetSlotRecipe(int slotIndex)
        {
            KitchenCookingSlotProgressData slot =
                GetSlotData(slotIndex);
            return slot != null
                ? GetRecipeById(slot.RecipeId)
                : null;
        }

        public float GetSlotRemainingSeconds(int slotIndex)
        {
            KitchenCookingSlotProgressData slot =
                GetSlotData(slotIndex);
            if (slot == null
                || !slot.IsOccupied
                || slot.FinishUtcTicks <= 0L)
            {
                return 0f;
            }

            long remainingTicks =
                slot.FinishUtcTicks - DateTime.UtcNow.Ticks;
            return remainingTicks > 0L
                ? (float)TimeSpan
                    .FromTicks(remainingTicks)
                    .TotalSeconds
                : 0f;
        }

        public float GetSlotProgress01(int slotIndex)
        {
            KitchenCookingSlotProgressData slot =
                GetSlotData(slotIndex);
            if (slot == null
                || !slot.IsOccupied
                || slot.FinishUtcTicks <= slot.StartedUtcTicks)
            {
                return 0f;
            }

            long duration = slot.FinishUtcTicks
                - slot.StartedUtcTicks;
            long elapsed = DateTime.UtcNow.Ticks
                - slot.StartedUtcTicks;
            return Mathf.Clamp01((float)((double)elapsed / duration));
        }

        public float GetEffectiveCookingSeconds(
            ProductionRecipeData recipe)
        {
            return recipe != null
                ? recipe.SecondsPerBatch
                    / Mathf.Max(1f, SpeedMultiplier)
                : 0f;
        }

        public int GetSlotUnlockLevel(int slotIndex)
        {
            if (upgradeConfig != null)
            {
                return upgradeConfig.GetSlotUnlockLevel(
                    slotIndex);
            }

            switch (slotIndex)
            {
                case 0: return 1;
                case 1: return 3;
                case 2: return 6;
                default: return 9;
            }
        }

        public void CloseWindow()
        {
            bool wasOpen = activeWindow != null
                && activeWindow.gameObject.activeSelf;

            if (activeWindow != null)
                activeWindow.Hide();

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

        private void RegisterInteraction(PlayerController player)
        {
            PlayerInteraction.Register(
                this,
                player,
                interactionPoint,
                () => PlayerInteraction.ResolveLabel(
                    interactionLabelOverride,
                    LocalizationManager.Tr(
                        "ui.kitchen.title",
                        "Кухня")),
                () =>
                {
                    currentPlayer = player;
                    OpenWindow();
                });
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

            if (!activeWindow.gameObject.activeInHierarchy)
            {
                Debug.LogError(
                    "Kitchen window failed to open.",
                    this);
                CloseWindow();
            }
        }

        private KitchenWindow GetWindow()
        {
            if (existingWindow != null)
                return existingWindow;

            if (activeWindow != null)
                return activeWindow;

            if (UIManager.Instance != null)
            {
                existingWindow =
                    UIManager.Instance
                        .GetComponentInChildren<KitchenWindow>(
                            true);
                if (existingWindow != null)
                    return existingWindow;
            }

            existingWindow =
                FindFirstObjectByType<KitchenWindow>(
                    FindObjectsInactive.Include);
            if (existingWindow != null)
                return existingWindow;

            KitchenWindow prefab = windowPrefab;
            if (prefab == null)
            {
                GameObject prefabObject =
                    Resources.Load<GameObject>(
                        WindowResourcePath);
                prefab = prefabObject != null
                    ? prefabObject
                        .GetComponent<KitchenWindow>()
                    : null;
            }

            if (prefab == null)
            {
                Debug.LogWarning(
                    "Kitchen window prefab is not assigned.");
                return null;
            }

            Transform parent = UIManager.Instance != null
                ? UIManager.Instance.UiRoot
                : null;

            activeWindow = Instantiate(prefab, parent);
            return activeWindow;
        }

        private void NotifyChanged()
        {
            lastReadySlotCount = ReadySlotCount;
            Changed?.Invoke();

            if (activeWindow != null
                && activeWindow.gameObject.activeInHierarchy)
            {
                activeWindow.Refresh();
            }
        }

        private void RefreshAvailability(bool force)
        {
            bool available = CanUseKitchen();
            if (!force && available == lastAvailability)
                return;

            lastAvailability = available;

            Collider trigger = GetComponent<Collider>();
            if (trigger != null)
                trigger.enabled = available;

            if (!available)
            {
                PlayerInteraction.Unregister(this);
                CloseWindow();
            }
        }

        private bool CanUseKitchen()
        {
            if (requiredBuildSite == null) return true;
            if (requiredBuildSite.IsBuilt) return true;

            return BuildingManager.Instance != null
                && BuildingManager.Instance.IsSiteBuilt(
                    requiredBuildSite.SiteId);
        }

        private bool ContainsRecipe(ProductionRecipeData recipe)
        {
            if (!KitchenRecipeAvailability.IsAvailable(recipe)
                || recipes == null)
            {
                return false;
            }

            for (int i = 0; i < recipes.Count; i++)
            {
                if (recipes[i] == recipe)
                    return true;
            }

            return false;
        }

        private ProductionRecipeData GetRecipeById(
            string recipeId)
        {
            if (string.IsNullOrWhiteSpace(recipeId)
                || recipes == null)
            {
                return null;
            }

            for (int i = 0; i < recipes.Count; i++)
            {
                ProductionRecipeData recipe = recipes[i];
                if (recipe != null
                    && recipe.RecipeId == recipeId)
                {
                    return recipe;
                }
            }

            return null;
        }

        private void LoadRecipesFromResources()
        {
            if (recipes == null)
                recipes = new List<ProductionRecipeData>();

            ProductionRecipeData[] resourceRecipes =
                Resources.LoadAll<ProductionRecipeData>(
                    RecipeResourcePath);

            for (int i = 0; i < resourceRecipes.Length; i++)
            {
                ProductionRecipeData recipe = resourceRecipes[i];
                if (recipe != null
                    && !recipes.Contains(recipe))
                {
                    recipes.Add(recipe);
                }
            }

            recipes.Sort(CompareRecipes);
            availableRecipes.Clear();
            for (int i = 0; i < recipes.Count; i++)
            {
                ProductionRecipeData recipe = recipes[i];
                if (KitchenRecipeAvailability.IsAvailable(recipe))
                    availableRecipes.Add(recipe);
            }
        }

        private static int CompareRecipes(
            ProductionRecipeData left,
            ProductionRecipeData right)
        {
            if (ReferenceEquals(left, right)) return 0;
            if (left == null) return 1;
            if (right == null) return -1;

            int orderComparison =
                left.SortOrder.CompareTo(right.SortOrder);
            if (orderComparison != 0)
                return orderComparison;

            return string.Compare(
                left.DisplayName,
                right.DisplayName,
                StringComparison.CurrentCulture);
        }

        private void LoadProgress()
        {
            if (progressLoaded) return;
            progressLoaded = true;

            if (IslandManager.Instance == null)
            {
                progressData =
                    new ProductionBuildingProgressData(
                        ProductionId);
            }
            else
            {
                BuildingProgressData buildingProgress =
                    IslandManager.Instance
                        .LoadBuildingProgressData();
                progressData =
                    FindProgressData(buildingProgress);

                if (progressData == null)
                {
                    progressData =
                        new ProductionBuildingProgressData(
                            ProductionId);
                    buildingProgress.ProductionBuildings.Add(
                        progressData);
                }
            }

            progressData.EnsureDefaults();
            progressData.KitchenLevel = Mathf.Clamp(
                progressData.KitchenLevel,
                1,
                MaxLevel);
            EnsureSlotData();
            MigrateLegacyProgress();
        }

        private void EnsureSlotData()
        {
            if (progressData.KitchenSlots == null)
            {
                progressData.KitchenSlots =
                    new List<KitchenCookingSlotProgressData>();
            }

            int requiredCount = Mathf.Max(4, MaxSlotCount);
            while (progressData.KitchenSlots.Count
                < requiredCount)
            {
                progressData.KitchenSlots.Add(
                    new KitchenCookingSlotProgressData());
            }

            for (int i = 0;
                 i < progressData.KitchenSlots.Count;
                 i++)
            {
                if (progressData.KitchenSlots[i] == null)
                {
                    progressData.KitchenSlots[i] =
                        new KitchenCookingSlotProgressData();
                }

                progressData.KitchenSlots[i]
                    .EnsureDefaults();
            }
        }

        private void MigrateLegacyProgress()
        {
            bool alreadyMigrated = false;
            for (int i = 0;
                 i < progressData.KitchenSlots.Count;
                 i++)
            {
                if (progressData.KitchenSlots[i].IsOccupied)
                {
                    alreadyMigrated = true;
                    break;
                }
            }

            if (!alreadyMigrated)
            {
                string recipeId =
                    progressData.CompletedBatches > 0
                        ? progressData.CompletedRecipeId
                        : progressData.HasActiveBatch
                            ? progressData.ActiveRecipeId
                            : string.Empty;

                ProductionRecipeData recipe =
                    GetRecipeById(recipeId);
                if (recipe != null)
                {
                    long nowTicks = DateTime.UtcNow.Ticks;
                    float fullDuration =
                        GetEffectiveCookingSeconds(recipe);
                    KitchenCookingSlotProgressData slot =
                        progressData.KitchenSlots[0];
                    slot.RecipeId = recipe.RecipeId;

                    if (progressData.CompletedBatches > 0)
                    {
                        slot.StartedUtcTicks =
                            SafeAddTicks(
                                nowTicks,
                                -TimeSpan
                                    .FromSeconds(fullDuration)
                                    .Ticks);
                        slot.FinishUtcTicks = nowTicks - 1L;
                    }
                    else
                    {
                        float remaining = Mathf.Max(
                            0f,
                            progressData
                                .CurrentBatchRemainingSeconds);
                        float elapsed = Mathf.Max(
                            0f,
                            fullDuration - remaining);
                        slot.StartedUtcTicks =
                            SafeAddTicks(
                                nowTicks,
                                -TimeSpan
                                    .FromSeconds(elapsed)
                                    .Ticks);
                        slot.FinishUtcTicks =
                            SafeAddTicks(
                                nowTicks,
                                TimeSpan
                                    .FromSeconds(remaining)
                                    .Ticks);
                    }
                }
            }

            ClearLegacyProgress();
        }

        private void ClearLegacyProgress()
        {
            progressData.QueuedBatches = 0;
            progressData.CompletedBatches = 0;
            progressData.HasActiveBatch = false;
            progressData.CurrentBatchRemainingSeconds = 0f;
            progressData.ActiveRecipeId = string.Empty;
            progressData.CompletedRecipeId = string.Empty;
        }

        private ProductionBuildingProgressData FindProgressData(
            BuildingProgressData buildingProgress)
        {
            if (buildingProgress == null
                || buildingProgress.ProductionBuildings == null)
            {
                return null;
            }

            string id = ProductionId;
            for (int i = 0;
                 i < buildingProgress
                     .ProductionBuildings.Count;
                 i++)
            {
                ProductionBuildingProgressData data =
                    buildingProgress.ProductionBuildings[i];
                if (data != null && data.ProductionId == id)
                    return data;
            }

            return null;
        }

        private void SaveProgress(GameData gameData)
        {
            if (gameData == null || progressData == null)
                return;

            gameData.EnsureDefaults();

            BuildingProgressData buildingProgress =
                gameData.BuildingProgress;
            ProductionBuildingProgressData savedData =
                FindProgressData(buildingProgress);
            if (savedData == null)
            {
                buildingProgress.ProductionBuildings.Add(
                    progressData);
                return;
            }

            savedData.KitchenLevel =
                progressData.KitchenLevel;
            savedData.KitchenSlots =
                progressData.KitchenSlots;
            savedData.QueuedBatches = 0;
            savedData.CompletedBatches = 0;
            savedData.HasActiveBatch = false;
            savedData.CurrentBatchRemainingSeconds = 0f;
            savedData.ActiveRecipeId = string.Empty;
            savedData.CompletedRecipeId = string.Empty;
        }

        private KitchenCookingSlotProgressData GetSlotData(
            int slotIndex)
        {
            if (progressData == null
                || progressData.KitchenSlots == null
                || slotIndex < 0
                || slotIndex
                    >= progressData.KitchenSlots.Count)
            {
                return null;
            }

            return progressData.KitchenSlots[slotIndex];
        }

        private int FindFreeSlotIndex()
        {
            if (progressData == null)
                return -1;

            EnsureSlotData();
            for (int i = 0; i < SlotCapacity; i++)
            {
                if (!progressData.KitchenSlots[i].IsOccupied)
                    return i;
            }

            return -1;
        }

        private int FindFirstSlot(
            bool ready,
            bool activeOnly)
        {
            if (progressData == null)
                return -1;

            for (int i = 0; i < SlotCapacity; i++)
            {
                if (!IsSlotOccupied(i))
                    continue;

                bool isReady = IsSlotReady(i);
                if ((ready && isReady)
                    || (activeOnly && !isReady))
                {
                    return i;
                }
            }

            return -1;
        }

        private int CountSlots(bool readyOnly)
        {
            if (progressData == null)
                return 0;

            int count = 0;
            for (int i = 0; i < SlotCapacity; i++)
            {
                if (!IsSlotOccupied(i))
                    continue;

                if (!readyOnly || IsSlotReady(i))
                    count++;
            }

            return count;
        }

        private void ClearSlot(int slotIndex)
        {
            KitchenCookingSlotProgressData slot =
                GetSlotData(slotIndex);
            slot?.Clear();
        }

        private string GetProductionId()
        {
            if (!string.IsNullOrWhiteSpace(
                    resolvedProductionId))
            {
                return resolvedProductionId;
            }

            if (!string.IsNullOrWhiteSpace(productionId))
                resolvedProductionId = productionId;
            else if (requiredBuildSite != null)
                resolvedProductionId =
                    requiredBuildSite.SiteId;
            else
                resolvedProductionId = gameObject.name;

            return resolvedProductionId;
        }

        private static int GetFallbackSlotCount(int level)
        {
            if (level >= 9) return 4;
            if (level >= 6) return 3;
            if (level >= 3) return 2;
            return 1;
        }

        private static float GetFallbackSpeedMultiplier(
            int level)
        {
            switch (Mathf.Clamp(level, 1, 10))
            {
                case 1: return 1f;
                case 2:
                case 3: return 1.25f;
                case 4: return 1.5f;
                case 5:
                case 6: return 2f;
                case 7: return 2.5f;
                case 8:
                case 9: return 3f;
                default: return 4f;
            }
        }

        private static long SafeAddTicks(
            long value,
            long delta)
        {
            if (delta > 0L
                && value > DateTime.MaxValue.Ticks - delta)
            {
                return DateTime.MaxValue.Ticks;
            }

            if (delta < 0L
                && value < DateTime.MinValue.Ticks - delta)
            {
                return DateTime.MinValue.Ticks;
            }

            return value + delta;
        }
    }
}
