using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CryingSnow.FarmingIsland
{
    public sealed class ExperienceManager : MonoBehaviour
    {
        public static ExperienceManager Instance { get; private set; }

        [SerializeField, Min(1), Tooltip("Global multiplier for manual collection experience.")]
        private int experiencePerCollectedItem = 1;
        [SerializeField, Min(1)] private int baseExperienceToNextLevel = 100;
        [SerializeField, Min(0)] private int experienceIncreasePerLevel = 50;
        [SerializeField, Min(0.05f)] private float gainPopupDelay = 0.65f;

        public event Action<int, int, int> ProgressChanged;
        public event Action<int> ExperienceGainReady;
        public event Action<int, int> LevelChanged;

        public int Level { get; private set; } = 1;
        public int CurrentExperience { get; private set; }
        public int TotalExperience { get; private set; }
        public int ExperienceToNextLevel => GetExperienceToNextLevel(Level);

        public bool IsBoundTo(IslandManager islandManager)
        {
            return islandManager != null
                && boundIslandManager == islandManager;
        }

        private IslandManager boundIslandManager;
        private Coroutine bindCoroutine;
        private Coroutine waitForGamePushServiceCoroutine;
        private int pendingPopupExperience;
        private float lastGainTime;
        private int lastSubmittedLeaderboardLevel = -1;
        private int lastSubmittedLeaderboardExperience = -1;
        private bool subscribedToGamePushReady;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            if (Instance != null) return;

            var gameObject = new GameObject(nameof(ExperienceManager));
            gameObject.AddComponent<ExperienceManager>();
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
        }

        private void OnEnable()
        {
            QuestEvents.OnManualItemCollected += HandleManualItemCollected;
            SceneManager.sceneLoaded += HandleSceneLoaded;
            StartBinding();
        }

        private void OnDisable()
        {
            QuestEvents.OnManualItemCollected -= HandleManualItemCollected;
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            UnbindIslandManager();

            if (bindCoroutine != null)
            {
                StopCoroutine(bindCoroutine);
                bindCoroutine = null;
            }

            if (waitForGamePushServiceCoroutine != null)
            {
                StopCoroutine(waitForGamePushServiceCoroutine);
                waitForGamePushServiceCoroutine = null;
            }

            UnsubscribeGamePushReady();
        }

        private void Update()
        {
            if (pendingPopupExperience <= 0) return;
            if (Time.unscaledTime - lastGainTime < gainPopupDelay) return;

            int amount = pendingPopupExperience;
            pendingPopupExperience = 0;
            ExperienceGainReady?.Invoke(amount);
        }

        public void AddExperience(int amount)
        {
            if (amount <= 0) return;

            int previousLevel = Level;
            CurrentExperience += amount;
            TotalExperience += amount;
            pendingPopupExperience += amount;
            lastGainTime = Time.unscaledTime;

            NormalizeLevel();

            if (Level != previousLevel)
                LevelChanged?.Invoke(previousLevel, Level);

            ProgressChanged?.Invoke(Level, CurrentExperience, ExperienceToNextLevel);

            if (Level != previousLevel)
                PublishLeaderboardLevel();
        }

        public void AddProductionExperience(
            ProductionRecipeData recipe,
            int completedBatches)
        {
            AddExperience(
                ExperienceRewardRules.GetProductionExperience(
                    recipe,
                    completedBatches));
        }

        public void AddCookingExperience(ProductionRecipeData recipe)
        {
            AddExperience(
                ExperienceRewardRules.GetCookingExperience(recipe));
        }

        public void PublishLeaderboardLevel(
            bool force = false,
            Action<bool> onCompleted = null)
        {
            GamePushService service = GamePushService.Instance;
            if (service == null)
            {
                WaitForGamePushService();
                onCompleted?.Invoke(false);
                return;
            }

            if (!service.IsReady)
            {
                SubscribeGamePushReady(service);
                onCompleted?.Invoke(false);
                return;
            }

            UnsubscribeGamePushReady();

            if (!force
                && lastSubmittedLeaderboardLevel == Level
                && lastSubmittedLeaderboardExperience == CurrentExperience)
            {
                onCompleted?.Invoke(true);
                return;
            }

            if (!force
                && service.IsLeaderboardProgressCurrent(
                    Level,
                    CurrentExperience))
            {
                lastSubmittedLeaderboardLevel = Level;
                lastSubmittedLeaderboardExperience = CurrentExperience;
                onCompleted?.Invoke(true);
                return;
            }

            int submittedLevel = Level;
            int submittedExperience = CurrentExperience;
            service.SetScore(submittedLevel);
            service.SetLeaderboardExperience(submittedExperience);
            service.SyncPlayer(onCompleted: success =>
            {
                if (success)
                {
                    lastSubmittedLeaderboardLevel = submittedLevel;
                    lastSubmittedLeaderboardExperience = submittedExperience;
                }

                onCompleted?.Invoke(success);
            });
        }

        private void HandleManualItemCollected(string itemId, int amount)
        {
            if (string.IsNullOrEmpty(itemId) || amount <= 0) return;

            AddExperience(
                ExperienceRewardRules.GetManualCollectionExperience(
                    itemId,
                    amount,
                    experiencePerCollectedItem));
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            pendingPopupExperience = 0;
            StartBinding();
        }

        private void StartBinding()
        {
            if (bindCoroutine != null) return;
            bindCoroutine = StartCoroutine(BindWhenIslandManagerReady());
        }

        private IEnumerator BindWhenIslandManagerReady()
        {
            while (IslandManager.Instance == null)
                yield return null;

            bindCoroutine = null;
            BindIslandManager(IslandManager.Instance);
        }

        private void BindIslandManager(IslandManager islandManager)
        {
            if (islandManager == null || boundIslandManager == islandManager) return;

            UnbindIslandManager();
            boundIslandManager = islandManager;
            boundIslandManager.OnSaveGame += SaveProgress;
            LoadProgress(boundIslandManager.LoadExperienceProgressData());
        }

        private void UnbindIslandManager()
        {
            if (boundIslandManager != null)
                boundIslandManager.OnSaveGame -= SaveProgress;

            boundIslandManager = null;
        }

        private void LoadProgress(ExperienceProgressData progress)
        {
            if (progress == null)
            {
                Level = 1;
                CurrentExperience = 0;
                TotalExperience = 0;
            }
            else
            {
                progress.EnsureDefaults();
                Level = progress.Level;
                CurrentExperience = progress.CurrentExperience;
                TotalExperience = progress.TotalExperience;
            }

            NormalizeLevel();
            ProgressChanged?.Invoke(Level, CurrentExperience, ExperienceToNextLevel);
            PublishLeaderboardLevel();
        }

        private void SaveProgress(GameData gameData)
        {
            if (gameData == null) return;

            if (gameData.ExperienceProgress == null)
                gameData.ExperienceProgress = new ExperienceProgressData();

            gameData.ExperienceProgress.Level = Level;
            gameData.ExperienceProgress.CurrentExperience = CurrentExperience;
            gameData.ExperienceProgress.TotalExperience = TotalExperience;

            // Publish the latest fields with the full checkpoint instead of
            // crossing the WebGL SDK bridge on every resource collection.
            GamePushService.Instance?.SetScore(Level);
            GamePushService.Instance?.SetLeaderboardExperience(CurrentExperience);
        }

        private void WaitForGamePushService()
        {
            if (waitForGamePushServiceCoroutine != null) return;
            waitForGamePushServiceCoroutine = StartCoroutine(WaitForGamePushServiceRoutine());
        }

        private IEnumerator WaitForGamePushServiceRoutine()
        {
            while (GamePushService.Instance == null)
                yield return null;

            waitForGamePushServiceCoroutine = null;
            PublishLeaderboardLevel();
        }

        private void SubscribeGamePushReady(GamePushService service)
        {
            if (subscribedToGamePushReady || service == null) return;

            service.Ready += HandleGamePushReady;
            subscribedToGamePushReady = true;
        }

        private void UnsubscribeGamePushReady()
        {
            if (!subscribedToGamePushReady) return;

            if (GamePushService.Instance != null)
                GamePushService.Instance.Ready -= HandleGamePushReady;

            subscribedToGamePushReady = false;
        }

        private void HandleGamePushReady()
        {
            PublishLeaderboardLevel();
        }

        private void NormalizeLevel()
        {
            if (Level <= 0)
                Level = 1;

            CurrentExperience = Mathf.Max(0, CurrentExperience);
            TotalExperience = Mathf.Max(0, TotalExperience);

            while (CurrentExperience >= ExperienceToNextLevel)
            {
                CurrentExperience -= ExperienceToNextLevel;
                Level++;
            }
        }

        private int GetExperienceToNextLevel(int level)
        {
            int normalizedLevel = Mathf.Max(1, level);
            return baseExperienceToNextLevel + (normalizedLevel - 1) * experienceIncreasePerLevel;
        }
    }

    internal static class ExperienceRewardRules
    {
        private const int MaxManualCollectionWeight = 5;

        public static int GetManualCollectionExperience(
            string itemId,
            int amount,
            int multiplier)
        {
            if (string.IsNullOrEmpty(itemId) || amount <= 0)
                return 0;

            ItemData item = ItemDatabase.GetItemDataById(itemId);
            int itemExperience = GetItemExperience(item);
            int actionWeight = GetManualCollectionWeight(amount);
            return SafeMultiply(
                itemExperience,
                actionWeight,
                Mathf.Max(1, multiplier));
        }

        public static int GetProductionExperience(
            ProductionRecipeData recipe,
            int completedBatches)
        {
            if (recipe == null || completedBatches <= 0)
                return 0;

            int experiencePerBatch;
            switch (recipe.RecipeId)
            {
                case "sawmill_planks":
                case "stone_cutter_bricks":
                    experiencePerBatch = 4;
                    break;

                case "windmill_flour":
                    experiencePerBatch = 6;
                    break;

                default:
                    experiencePerBatch = 5;
                    break;
            }

            return SafeMultiply(experiencePerBatch, completedBatches);
        }

        public static int GetCookingExperience(ProductionRecipeData recipe)
        {
            if (recipe == null || !recipe.IsValid)
                return 0;

            int ingredientKinds = 0;
            int extraIngredientUnits = 0;
            long ingredientValue = 0;

            for (int i = 0; i < recipe.Inputs.Count; i++)
            {
                ProductionItemStack input = recipe.Inputs[i];
                if (input == null || !input.IsValid) continue;

                ingredientKinds++;
                extraIngredientUnits += Mathf.Max(0, input.Amount - 1);
                ingredientValue +=
                    (long)Mathf.Max(0, input.Item.Price) * input.Amount;
            }

            int cookingMinutes = Mathf.Clamp(
                Mathf.CeilToInt(recipe.SecondsPerBatch / 60f),
                1,
                5);

            return 8
                + ingredientKinds * 2
                + Mathf.Clamp(extraIngredientUnits, 0, 4)
                + cookingMinutes * 2
                + GetIngredientValueBonus(ingredientValue);
        }

        private static int GetItemExperience(ItemData item)
        {
            int price = item != null ? Mathf.Max(0, item.Price) : 0;
            if (price >= 1000) return 8;
            if (price >= 500) return 5;
            if (price >= 100) return 3;
            if (price >= 25) return 2;
            return 1;
        }

        private static int GetManualCollectionWeight(int amount)
        {
            int weight = 1;
            int remaining = Mathf.Max(1, amount);

            while (remaining > 1 && weight < MaxManualCollectionWeight)
            {
                remaining = (remaining + 1) / 2;
                weight++;
            }

            return weight;
        }

        private static int GetIngredientValueBonus(long ingredientValue)
        {
            if (ingredientValue >= 2000) return 10;
            if (ingredientValue >= 1000) return 8;
            if (ingredientValue >= 500) return 5;
            if (ingredientValue >= 200) return 3;
            return 0;
        }

        private static int SafeMultiply(int first, int second)
        {
            if (first <= 0 || second <= 0) return 0;

            long result = (long)first * second;
            return result >= int.MaxValue
                ? int.MaxValue
                : (int)result;
        }

        private static int SafeMultiply(
            int first,
            int second,
            int third)
        {
            int firstResult = SafeMultiply(first, second);
            if (firstResult == int.MaxValue) return int.MaxValue;

            return SafeMultiply(firstResult, third);
        }
    }
}
