using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CryingSnow.FarmingIsland
{
    public sealed class PerkManager : MonoBehaviour
    {
        private const int CurrentDataVersion = 1;
        private const string DatabaseResourcePath = "Data/PerkDatabase";

        private static readonly IReadOnlyList<PerkDefinition> EmptyDefinitions =
            new List<PerkDefinition>(0);

        public static PerkManager Instance { get; private set; }

        public event Action<int> PerkPointsChanged;
        public event Action<PerkId, int> PerkUpgraded;
        public event Action<int, int> PerkPointsGranted;

        private readonly Dictionary<PerkEffectType, float> activeEffects =
            new Dictionary<PerkEffectType, float>();

        private PerkDatabase database;
        private PerkProgressData progress;
        private IslandManager boundIslandManager;
        private ExperienceManager boundExperienceManager;
        private Coroutine bindCoroutine;

        public PerkDatabase Database => database;
        public IReadOnlyList<PerkDefinition> Definitions =>
            database != null ? database.Perks : EmptyDefinitions;
        public int AvailablePoints =>
            progress != null ? Mathf.Max(0, progress.AvailablePoints) : 0;
        public bool IsInitialized => progress != null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            if (Instance != null) return;

            var gameObject = new GameObject(nameof(PerkManager));
            gameObject.AddComponent<PerkManager>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            database = Resources.Load<PerkDatabase>(DatabaseResourcePath);

            if (database == null)
            {
                Debug.LogError(
                    $"Perk database was not found at Resources/{DatabaseResourcePath}.",
                    this);
            }
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
            StartBinding();
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            UnbindManagers();

            if (bindCoroutine != null)
            {
                StopCoroutine(bindCoroutine);
                bindCoroutine = null;
            }
        }

        public PerkDefinition GetDefinition(PerkId perkId)
        {
            return database != null
                ? database.GetDefinition(perkId)
                : null;
        }

        public int GetCurrentLevel(PerkId perkId)
        {
            if (progress == null) return 0;

            PerkDefinition definition = GetDefinition(perkId);
            int maxLevel = definition != null
                ? definition.MaxLevel
                : 0;
            return Mathf.Clamp(progress.GetLevel(perkId), 0, maxLevel);
        }

        public int GetNextLevel(PerkId perkId)
        {
            PerkDefinition definition = GetDefinition(perkId);
            if (definition == null) return 0;

            int currentLevel = GetCurrentLevel(perkId);
            return currentLevel < definition.MaxLevel
                ? currentLevel + 1
                : 0;
        }

        public PerkLevelDefinition GetCurrentLevelData(PerkId perkId)
        {
            PerkDefinition definition = GetDefinition(perkId);
            return definition != null
                ? definition.GetLevel(GetCurrentLevel(perkId))
                : null;
        }

        public PerkLevelDefinition GetNextLevelData(PerkId perkId)
        {
            PerkDefinition definition = GetDefinition(perkId);
            return definition != null
                ? definition.GetLevel(GetNextLevel(perkId))
                : null;
        }

        public int GetNextLevelCost(PerkId perkId)
        {
            PerkLevelDefinition nextLevel = GetNextLevelData(perkId);
            return nextLevel != null ? nextLevel.Cost : 0;
        }

        public bool IsMaxed(PerkId perkId)
        {
            PerkDefinition definition = GetDefinition(perkId);
            return definition != null
                && GetCurrentLevel(perkId) >= definition.MaxLevel;
        }

        public bool CanUpgrade(PerkId perkId)
        {
            if (progress == null) return false;

            PerkLevelDefinition nextLevel = GetNextLevelData(perkId);
            return nextLevel != null
                && AvailablePoints >= nextLevel.Cost;
        }

        public bool TryUpgrade(PerkId perkId)
        {
            if (!CanUpgrade(perkId)) return false;

            int nextLevel = GetNextLevel(perkId);
            PerkLevelDefinition nextLevelData = GetNextLevelData(perkId);
            if (nextLevel <= 0 || nextLevelData == null)
                return false;

            progress.AvailablePoints = Mathf.Max(
                0,
                progress.AvailablePoints - nextLevelData.Cost);
            progress.SetLevel(perkId, nextLevel);
            RebuildEffectCache();

            PerkPointsChanged?.Invoke(AvailablePoints);
            PerkUpgraded?.Invoke(perkId, nextLevel);
            IslandManager.Instance?.RequestSaveCheckpoint();
            return true;
        }

        public float GetEffectValue(
            PerkEffectType effectType,
            float defaultValue = 0f)
        {
            return activeEffects.TryGetValue(effectType, out float value)
                ? value
                : defaultValue;
        }

        public float GetCurrentValue(
            PerkId perkId,
            PerkEffectType effectType,
            float defaultValue = 0f)
        {
            return GetLevelValue(
                perkId,
                GetCurrentLevel(perkId),
                effectType,
                defaultValue);
        }

        public float GetNextValue(
            PerkId perkId,
            PerkEffectType effectType,
            float defaultValue = 0f)
        {
            return GetLevelValue(
                perkId,
                GetNextLevel(perkId),
                effectType,
                defaultValue);
        }

        public float GetLevelValue(
            PerkId perkId,
            int level,
            PerkEffectType effectType,
            float defaultValue = 0f)
        {
            PerkDefinition definition = GetDefinition(perkId);
            return definition != null
                && definition.TryGetEffect(level, effectType, out float value)
                    ? value
                    : defaultValue;
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            StartBinding();
        }

        private void StartBinding()
        {
            if (bindCoroutine != null) return;
            bindCoroutine = StartCoroutine(BindWhenManagersReady());
        }

        private IEnumerator BindWhenManagersReady()
        {
            while (IslandManager.Instance == null
                   || ExperienceManager.Instance == null
                   || !ExperienceManager.Instance.IsBoundTo(
                       IslandManager.Instance))
            {
                yield return null;
            }

            bindCoroutine = null;
            BindManagers(
                IslandManager.Instance,
                ExperienceManager.Instance);
        }

        private void BindManagers(
            IslandManager islandManager,
            ExperienceManager experienceManager)
        {
            if (islandManager == null || experienceManager == null)
                return;

            if (boundIslandManager == islandManager
                && boundExperienceManager == experienceManager
                && progress != null)
            {
                ReconcileReachedPlayerLevel(experienceManager.Level);
                return;
            }

            UnbindManagers();
            boundIslandManager = islandManager;
            boundExperienceManager = experienceManager;
            boundIslandManager.OnSaveGame += SaveProgress;
            boundExperienceManager.LevelChanged += HandlePlayerLevelChanged;

            progress = boundIslandManager.LoadPerkProgressData();
            if (progress == null)
                progress = new PerkProgressData();

            progress.EnsureDefaults();
            NormalizeSavedLevels();
            ReconcileReachedPlayerLevel(boundExperienceManager.Level);
            RebuildEffectCache();
        }

        private void UnbindManagers()
        {
            if (boundIslandManager != null)
                boundIslandManager.OnSaveGame -= SaveProgress;

            if (boundExperienceManager != null)
                boundExperienceManager.LevelChanged -= HandlePlayerLevelChanged;

            boundIslandManager = null;
            boundExperienceManager = null;
        }

        private void HandlePlayerLevelChanged(
            int previousLevel,
            int newLevel)
        {
            ReconcileReachedPlayerLevel(newLevel);
        }

        private void ReconcileReachedPlayerLevel(int playerLevel)
        {
            if (progress == null) return;

            int reachedLevel = Mathf.Max(1, playerLevel);
            int previousPoints = progress.AvailablePoints;
            int grantedPoints = 0;

            if (progress.LastGrantedPlayerLevel <= 0)
            {
                int generatedPoints = Mathf.Max(0, reachedLevel - 1);
                int spentPoints = CalculateSpentPoints();
                progress.AvailablePoints = Mathf.Max(
                    0,
                    generatedPoints - spentPoints);
                progress.LastGrantedPlayerLevel = reachedLevel;
                grantedPoints = Mathf.Max(0, progress.AvailablePoints - previousPoints);
            }
            else if (reachedLevel > progress.LastGrantedPlayerLevel)
            {
                grantedPoints = reachedLevel - progress.LastGrantedPlayerLevel;
                long total = (long)progress.AvailablePoints + grantedPoints;
                progress.AvailablePoints = total >= int.MaxValue
                    ? int.MaxValue
                    : (int)total;
                progress.LastGrantedPlayerLevel = reachedLevel;
            }

            progress.DataVersion = CurrentDataVersion;

            if (progress.AvailablePoints != previousPoints)
                PerkPointsChanged?.Invoke(progress.AvailablePoints);

            if (grantedPoints > 0)
                PerkPointsGranted?.Invoke(grantedPoints, reachedLevel);
        }

        private int CalculateSpentPoints()
        {
            if (progress == null || database == null)
                return 0;

            long spentPoints = 0;
            IReadOnlyList<PerkDefinition> definitions = database.Perks;
            for (int i = 0; i < definitions.Count; i++)
            {
                PerkDefinition definition = definitions[i];
                if (definition == null) continue;

                int savedLevel = Mathf.Clamp(
                    progress.GetLevel(definition.Id),
                    0,
                    definition.MaxLevel);
                for (int level = 1; level <= savedLevel; level++)
                {
                    PerkLevelDefinition levelData = definition.GetLevel(level);
                    if (levelData != null)
                        spentPoints += levelData.Cost;
                }
            }

            return spentPoints >= int.MaxValue
                ? int.MaxValue
                : (int)spentPoints;
        }

        private void NormalizeSavedLevels()
        {
            if (progress == null || database == null) return;

            IReadOnlyList<PerkDefinition> definitions = database.Perks;
            for (int i = 0; i < definitions.Count; i++)
            {
                PerkDefinition definition = definitions[i];
                if (definition == null) continue;

                int savedLevel = progress.GetLevel(definition.Id);
                progress.SetLevel(
                    definition.Id,
                    Mathf.Clamp(savedLevel, 0, definition.MaxLevel));
            }
        }

        private void RebuildEffectCache()
        {
            activeEffects.Clear();
            if (progress == null || database == null) return;

            IReadOnlyList<PerkDefinition> definitions = database.Perks;
            for (int i = 0; i < definitions.Count; i++)
            {
                PerkDefinition definition = definitions[i];
                if (definition == null) continue;

                PerkLevelDefinition levelData = definition.GetLevel(
                    GetCurrentLevel(definition.Id));
                if (levelData == null) continue;

                IReadOnlyList<PerkEffectValue> effects = levelData.Effects;
                for (int j = 0; j < effects.Count; j++)
                {
                    PerkEffectValue effect = effects[j];
                    if (effect != null)
                        activeEffects[effect.Effect] = effect.Value;
                }
            }
        }

        private void SaveProgress(GameData gameData)
        {
            if (gameData == null || progress == null) return;

            progress.EnsureDefaults();
            progress.DataVersion = CurrentDataVersion;
            gameData.PerkProgress = progress;
        }
    }
}
