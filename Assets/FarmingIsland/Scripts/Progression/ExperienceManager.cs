using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CryingSnow.FarmingIsland
{
    public sealed class ExperienceManager : MonoBehaviour
    {
        public static ExperienceManager Instance { get; private set; }

        [SerializeField, Min(1)] private int experiencePerCollectedItem = 1;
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
            QuestEvents.OnItemCollected += HandleItemCollected;
            SceneManager.sceneLoaded += HandleSceneLoaded;
            StartBinding();
        }

        private void OnDisable()
        {
            QuestEvents.OnItemCollected -= HandleItemCollected;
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

        public void PublishLeaderboardLevel(bool force = false)
        {
            GamePushService service = GamePushService.Instance;
            if (service == null)
            {
                WaitForGamePushService();
                return;
            }

            if (!service.IsReady)
            {
                SubscribeGamePushReady(service);
                return;
            }

            UnsubscribeGamePushReady();

            if (!force && lastSubmittedLeaderboardLevel == Level) return;

            service.SetScore(Level);
            service.SyncPlayer();
            lastSubmittedLeaderboardLevel = Level;
        }

        private void HandleItemCollected(string itemId, int amount)
        {
            if (string.IsNullOrEmpty(itemId) || amount <= 0) return;

            AddExperience(amount * experiencePerCollectedItem);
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
}
