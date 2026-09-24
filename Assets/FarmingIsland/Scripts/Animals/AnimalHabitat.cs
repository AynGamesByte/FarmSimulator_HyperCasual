using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    [RequireComponent(typeof(Collider))]
    public class AnimalHabitat : MonoBehaviour
    {
        private const string ConfigResourcePath = "AnimalHabitats";
        private const string WindowResourcePath = "UI/AnimalHabitatWindow";

        private static readonly Vector3[] DefaultSpawnOffsets =
        {
            new Vector3(-2.8f, 0f, 2.6f),
            new Vector3(0f, 0f, 4f),
            new Vector3(2.8f, 0f, 2.6f)
        };

        [Header("Configuration")]
        [SerializeField] private AnimalHabitatConfig config;
        [SerializeField] private BuildSite requiredBuildSite;

        [Header("Residents")]
        [SerializeField] private Transform residentRoot;
        [SerializeField] private List<Transform> spawnPoints = new List<Transform>();
        [SerializeField, Min(0.5f)] private float residentWanderRadius = 2.5f;

        [Header("UI")]
        [SerializeField] private AnimalHabitatWindow windowPrefab;
        [SerializeField] private AnimalHabitatWindow existingWindow;

        [Header("Interaction")]
        [SerializeField] private string interactionLabelOverride;
        [SerializeField] private Transform interactionPoint;

        public event System.Action Changed;

        private readonly Dictionary<string, Animal> spawnedResidents =
            new Dictionary<string, Animal>();

        private AnimalHabitatWindow activeWindow;
        private AnimalHabitatProgressData progressData;
        private PlayerController currentPlayer;
        private bool progressLoaded;
        private bool lastAvailability;

        public AnimalHabitatConfig Config => config;
        public IReadOnlyList<AnimalDefinition> Animals =>
            config != null ? config.Animals : System.Array.Empty<AnimalDefinition>();
        public int Level => progressData != null ? progressData.Level : 1;
        public int MaxLevel => config != null ? config.MaxLevel : 1;
        public bool IsAvailable => CanUseHabitat();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureRuntimeHabitats()
        {
            AnimalHabitatConfig[] configs =
                Resources.LoadAll<AnimalHabitatConfig>(ConfigResourcePath);

            if (configs == null || configs.Length == 0)
                return;

            BuildSite[] sites = FindObjectsByType<BuildSite>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);

            for (int configIndex = 0; configIndex < configs.Length; configIndex++)
            {
                AnimalHabitatConfig habitatConfig = configs[configIndex];
                if (habitatConfig == null
                    || string.IsNullOrWhiteSpace(habitatConfig.BuildSiteId))
                {
                    continue;
                }

                BuildSite site = FindSite(sites, habitatConfig.BuildSiteId);
                if (site == null) continue;

                AnimalHabitat habitat =
                    site.GetComponentInChildren<AnimalHabitat>(true);

                if (habitat == null)
                {
                    GameObject triggerObject =
                        new GameObject("AnimalHabitatTrigger");
                    triggerObject.transform.SetParent(site.transform, false);
                    triggerObject.transform.localPosition =
                        new Vector3(0f, 1f, 3.2f);

                    BoxCollider trigger =
                        triggerObject.AddComponent<BoxCollider>();
                    trigger.isTrigger = true;
                    trigger.size = new Vector3(5f, 2f, 3.5f);

                    habitat = triggerObject.AddComponent<AnimalHabitat>();
                }

                habitat.Configure(site, habitatConfig);
            }
        }

        private static BuildSite FindSite(BuildSite[] sites, string siteId)
        {
            for (int i = 0; i < sites.Length; i++)
            {
                BuildSite site = sites[i];
                if (site != null && site.SiteId == siteId)
                    return site;
            }

            return null;
        }

        private void Awake()
        {
            Collider trigger = GetComponent<Collider>();
            trigger.isTrigger = true;

            if (requiredBuildSite == null)
                requiredBuildSite = GetComponentInParent<BuildSite>();

            if (config == null && requiredBuildSite != null)
                config = FindConfig(requiredBuildSite.SiteId);
        }

        private void Start()
        {
            LoadProgress();
            RefreshAvailability(force: true);

            if (BuildingManager.Instance != null)
                BuildingManager.Instance.OnChanged += HandleBuildingChanged;
        }

        private void OnDestroy()
        {
            if (BuildingManager.Instance != null)
                BuildingManager.Instance.OnChanged -= HandleBuildingChanged;
        }

        private void OnDisable()
        {
            PlayerInteraction.Unregister(this);
            CloseWindow();
        }

        private void Update()
        {
            RefreshAvailability(force: false);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!CanUseHabitat()) return;

            PlayerController player =
                other.GetComponentInParent<PlayerController>();
            if (player == null || !player.CompareTag("Player")) return;

            currentPlayer = player;
            RegisterInteraction(player);
        }

        private void OnTriggerExit(Collider other)
        {
            PlayerController player =
                other.GetComponentInParent<PlayerController>();
            if (player == null || !player.CompareTag("Player")) return;

            PlayerInteraction.Unregister(this);
            CloseWindow();
        }

        public void Configure(
            BuildSite buildSite,
            AnimalHabitatConfig habitatConfig)
        {
            if (buildSite != null)
                requiredBuildSite = buildSite;

            if (habitatConfig != null)
                config = habitatConfig;
        }

        public bool IsAnimalUnlocked(AnimalDefinition definition)
        {
            return config != null
                && config.Contains(definition)
                && Level >= definition.RequiredHabitatLevel;
        }

        public bool IsAnimalOwned(AnimalDefinition definition)
        {
            AnimalSpeciesProgressData progress = GetAnimalProgress(definition);
            return progress != null && progress.Owned;
        }

        public int GetAnimalLevel(AnimalDefinition definition)
        {
            AnimalSpeciesProgressData progress = GetAnimalProgress(definition);
            return progress != null ? Mathf.Max(1, progress.Level) : 1;
        }

        public int GetAnimalUpgradeCost(AnimalDefinition definition)
        {
            return definition != null
                ? definition.CalculateUpgradeCost(GetAnimalLevel(definition))
                : 0;
        }

        public float GetProductionTime(AnimalDefinition definition)
        {
            return definition != null
                ? definition.CalculateProductionTime(GetAnimalLevel(definition))
                : 60f;
        }

        public AnimalHabitatUpgradeCost GetNextHabitatUpgradeCost()
        {
            return config != null && Level < MaxLevel
                ? config.GetUpgradeCost(Level + 1)
                : null;
        }

        public bool TryUpgradeHabitat(Inventory inventory)
        {
            LoadProgress();

            if (!CanUseHabitat() || config == null || Level >= MaxLevel)
                return false;

            AnimalHabitatUpgradeCost upgradeCost =
                config.GetUpgradeCost(Level + 1);

            if (upgradeCost != null && !upgradeCost.HasEnough(inventory))
            {
                ShowMissingCostMessage(upgradeCost, inventory);
                PlayDecline();
                return false;
            }

            upgradeCost?.Spend(inventory);
            progressData.Level++;
            PlaySuccess();
            Changed?.Invoke();
            IslandManager.Instance?.RequestSaveCheckpoint();
            return true;
        }

        public bool TryPurchaseAnimal(
            AnimalDefinition definition,
            Inventory inventory)
        {
            LoadProgress();

            if (!CanUseHabitat()
                || definition == null
                || config == null
                || !config.Contains(definition)
                || !IsAnimalUnlocked(definition)
                || IsAnimalOwned(definition))
            {
                return false;
            }

            if (IslandManager.Instance == null
                || IslandManager.Instance.Coin < definition.PurchasePrice)
            {
                UIManager.Instance?.ShowNotEnoughCoinsMessage();
                PlayDecline();
                return false;
            }

            IslandManager.Instance.Coin -= definition.PurchasePrice;

            AnimalSpeciesProgressData progress =
                GetAnimalProgress(definition);
            progress.Owned = true;
            progress.Level = 1;

            SpawnResident(definition);
            PlaySuccess();
            Changed?.Invoke();
            IslandManager.Instance.RequestSaveCheckpoint();
            return true;
        }

        public bool TryUpgradeAnimal(AnimalDefinition definition)
        {
            LoadProgress();

            if (definition == null
                || !IsAnimalOwned(definition)
                || GetAnimalLevel(definition) >= definition.MaxLevel)
            {
                return false;
            }

            int cost = definition.CalculateUpgradeCost(
                GetAnimalLevel(definition));

            if (IslandManager.Instance == null
                || IslandManager.Instance.Coin < cost)
            {
                UIManager.Instance?.ShowNotEnoughCoinsMessage();
                PlayDecline();
                return false;
            }

            IslandManager.Instance.Coin -= cost;
            GetAnimalProgress(definition).Level++;

            PlaySuccess();
            Changed?.Invoke();
            IslandManager.Instance.RequestSaveCheckpoint();
            return true;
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
                    config != null
                        ? config.DisplayName
                        : LocalizationManager.Tr(
                            "ui.animal_habitat.title",
                            "Животные")),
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
        }

        private AnimalHabitatWindow GetWindow()
        {
            if (existingWindow != null)
                return existingWindow;

            if (activeWindow != null)
                return activeWindow;

            if (UIManager.Instance != null)
            {
                existingWindow =
                    UIManager.Instance.GetComponentInChildren<AnimalHabitatWindow>(true);
                if (existingWindow != null)
                    return existingWindow;
            }

            existingWindow = FindFirstObjectByType<AnimalHabitatWindow>(
                FindObjectsInactive.Include);
            if (existingWindow != null)
                return existingWindow;

            AnimalHabitatWindow prefab = windowPrefab;
            if (prefab == null)
            {
                GameObject prefabObject =
                    Resources.Load<GameObject>(WindowResourcePath);
                prefab = prefabObject != null
                    ? prefabObject.GetComponent<AnimalHabitatWindow>()
                    : null;
            }

            if (prefab == null)
            {
                Debug.LogWarning("Animal habitat window prefab is not assigned.");
                return null;
            }

            Transform parent = UIManager.Instance != null
                ? UIManager.Instance.UiRoot
                : null;

            activeWindow = Instantiate(prefab, parent);
            return activeWindow;
        }

        private void RefreshAvailability(bool force)
        {
            bool available = CanUseHabitat();
            if (!force && available == lastAvailability) return;

            lastAvailability = available;

            Collider trigger = GetComponent<Collider>();
            if (trigger != null)
                trigger.enabled = available;

            if (available)
                SpawnOwnedResidents();
            else
            {
                PlayerInteraction.Unregister(this);
                CloseWindow();
            }
        }

        private bool CanUseHabitat()
        {
            if (config == null) return false;
            if (requiredBuildSite == null) return true;
            if (requiredBuildSite.IsBuilt) return true;

            return BuildingManager.Instance != null
                && BuildingManager.Instance.IsSiteBuilt(requiredBuildSite.SiteId);
        }

        private void LoadProgress()
        {
            if (progressLoaded) return;
            progressLoaded = true;

            if (config == null)
            {
                progressData = new AnimalHabitatProgressData(
                    requiredBuildSite != null
                        ? requiredBuildSite.SiteId
                        : gameObject.name);
                return;
            }

            if (IslandManager.Instance == null)
            {
                progressData =
                    new AnimalHabitatProgressData(config.HabitatId);
                EnsureConfiguredAnimals();
                return;
            }

            BuildingProgressData buildingProgress =
                IslandManager.Instance.LoadBuildingProgressData();

            for (int i = 0;
                 i < buildingProgress.AnimalHabitats.Count;
                 i++)
            {
                AnimalHabitatProgressData saved =
                    buildingProgress.AnimalHabitats[i];
                if (saved != null && saved.HabitatId == config.HabitatId)
                {
                    progressData = saved;
                    break;
                }
            }

            if (progressData == null)
            {
                progressData =
                    new AnimalHabitatProgressData(config.HabitatId);
                buildingProgress.AnimalHabitats.Add(progressData);
            }

            progressData.EnsureDefaults();
            progressData.Level =
                Mathf.Clamp(progressData.Level, 1, config.MaxLevel);
            EnsureConfiguredAnimals();
        }

        private void EnsureConfiguredAnimals()
        {
            if (config == null || progressData == null) return;

            IReadOnlyList<AnimalDefinition> definitions = config.Animals;
            for (int i = 0; i < definitions.Count; i++)
            {
                AnimalDefinition definition = definitions[i];
                if (definition != null)
                    progressData.GetOrCreateAnimal(definition.SpeciesId);
            }
        }

        private AnimalSpeciesProgressData GetAnimalProgress(
            AnimalDefinition definition)
        {
            if (definition == null) return null;

            LoadProgress();
            return progressData?.GetOrCreateAnimal(definition.SpeciesId);
        }

        private void SpawnOwnedResidents()
        {
            if (config == null) return;

            IReadOnlyList<AnimalDefinition> definitions = config.Animals;
            for (int i = 0; i < definitions.Count; i++)
            {
                AnimalDefinition definition = definitions[i];
                if (definition != null && IsAnimalOwned(definition))
                    SpawnResident(definition);
            }
        }

        private void SpawnResident(AnimalDefinition definition)
        {
            if (definition == null
                || definition.Prefab == null
                || spawnedResidents.ContainsKey(definition.SpeciesId))
            {
                return;
            }

            int definitionIndex = GetDefinitionIndex(definition);
            Vector3 spawnPosition = GetSpawnPosition(definitionIndex);
            Transform parent = residentRoot != null
                ? residentRoot
                : requiredBuildSite != null
                    ? requiredBuildSite.transform
                    : transform.parent;

            GameObject instance = Instantiate(
                definition.Prefab,
                spawnPosition,
                Quaternion.identity,
                parent);
            instance.name = $"Purchased_{definition.SpeciesId}";

            Animal animal = instance.GetComponentInChildren<Animal>(true);
            AnimalController controller =
                instance.GetComponentInChildren<AnimalController>(true);

            if (animal == null || controller == null)
            {
                Debug.LogWarning(
                    $"Animal prefab '{definition.Prefab.name}' is missing Animal or AnimalController.");
                Destroy(instance);
                return;
            }

            AnimalHabitatResident resident =
                animal.GetComponent<AnimalHabitatResident>();
            if (resident == null)
                resident = animal.gameObject.AddComponent<AnimalHabitatResident>();

            resident.Initialize(definition, this);
            spawnedResidents.Add(definition.SpeciesId, animal);

            controller.ActivateForHabitat(
                spawnPosition,
                residentWanderRadius,
                instant: false);
        }

        private int GetDefinitionIndex(AnimalDefinition definition)
        {
            if (config == null || definition == null)
                return 0;

            IReadOnlyList<AnimalDefinition> definitions = config.Animals;
            for (int i = 0; i < definitions.Count; i++)
            {
                if (definitions[i] == definition)
                    return i;
            }

            return 0;
        }

        private Vector3 GetSpawnPosition(int index)
        {
            if (spawnPoints != null
                && index >= 0
                && index < spawnPoints.Count
                && spawnPoints[index] != null)
            {
                return spawnPoints[index].position;
            }

            Transform origin = requiredBuildSite != null
                ? requiredBuildSite.transform
                : transform;
            Vector3 offset =
                DefaultSpawnOffsets[Mathf.Abs(index) % DefaultSpawnOffsets.Length];

            return origin.TransformPoint(offset);
        }

        private void HandleBuildingChanged()
        {
            RefreshAvailability(force: true);
        }

        private static AnimalHabitatConfig FindConfig(string buildSiteId)
        {
            AnimalHabitatConfig[] configs =
                Resources.LoadAll<AnimalHabitatConfig>(ConfigResourcePath);

            for (int i = 0; i < configs.Length; i++)
            {
                AnimalHabitatConfig candidate = configs[i];
                if (candidate != null
                    && candidate.BuildSiteId == buildSiteId)
                {
                    return candidate;
                }
            }

            return null;
        }

        private static void ShowMissingCostMessage(
            AnimalHabitatUpgradeCost cost,
            Inventory inventory)
        {
            if (UIManager.Instance == null) return;

            IReadOnlyList<BuildingCost> costs = cost.Costs;
            for (int i = 0; i < costs.Count; i++)
            {
                BuildingCost item = costs[i];
                if (UpgradeCostUtility.HasEnoughBuildingUpgrade(
                        item,
                        inventory))
                {
                    continue;
                }

                if (item.Type == BuildingCostType.Coins)
                {
                    UIManager.Instance.ShowNotEnoughCoinsMessage();
                    return;
                }
            }

            UIManager.Instance.ShowNotEnoughResourcesMessage();
        }

        private static void PlaySuccess()
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlaySFX(AudioID.Cash);
        }

        private static void PlayDecline()
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlaySFX(AudioID.UI_Decline);
        }
    }
}
