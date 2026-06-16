using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CryingSnow.FarmingIsland
{
    public sealed class ResourceDiscoveryManager : MonoBehaviour
    {
        private const string AchievementPrefix = "DISCOVER_";
        private const string CoinItemId = "Coin";

        public static ResourceDiscoveryManager Instance { get; private set; }

        private readonly HashSet<string> discoveredItemIds = new HashSet<string>();
        private readonly HashSet<string> pendingAchievementTags = new HashSet<string>();

        private IslandManager loadedIslandManager;
        private Coroutine waitForGamePushServiceCoroutine;
        private bool subscribedToGamePushReady;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            if (Instance != null) return;

            var gameObject = new GameObject(nameof(ResourceDiscoveryManager));
            gameObject.AddComponent<ResourceDiscoveryManager>();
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
            TryFlushOrSubscribe();
        }

        private void OnDisable()
        {
            QuestEvents.OnItemCollected -= HandleItemCollected;
            SceneManager.sceneLoaded -= HandleSceneLoaded;

            if (GamePushService.Instance != null && subscribedToGamePushReady)
                GamePushService.Instance.Ready -= FlushPendingAchievements;

            if (waitForGamePushServiceCoroutine != null)
            {
                StopCoroutine(waitForGamePushServiceCoroutine);
                waitForGamePushServiceCoroutine = null;
            }

            subscribedToGamePushReady = false;
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            loadedIslandManager = null;
            discoveredItemIds.Clear();
        }

        private void HandleItemCollected(string itemId, int amount)
        {
            if (amount <= 0 || string.IsNullOrWhiteSpace(itemId)) return;
            if (itemId == CoinItemId) return;
            if (!EnsureLoaded()) return;
            if (discoveredItemIds.Contains(itemId)) return;

            if (ItemDatabase.GetItemDataById(itemId) == null) return;

            discoveredItemIds.Add(itemId);
            loadedIslandManager.LoadDiscoveredItemIds().Add(itemId);

            UnlockAchievement(BuildAchievementTag(itemId));
        }

        private bool EnsureLoaded()
        {
            if (IslandManager.Instance == null) return false;
            if (loadedIslandManager == IslandManager.Instance) return true;

            loadedIslandManager = IslandManager.Instance;
            discoveredItemIds.Clear();

            List<string> savedItemIds = loadedIslandManager.LoadDiscoveredItemIds();
            for (int i = 0; i < savedItemIds.Count; i++)
            {
                if (!string.IsNullOrWhiteSpace(savedItemIds[i]))
                    discoveredItemIds.Add(savedItemIds[i]);
            }

            return true;
        }

        private void UnlockAchievement(string tag)
        {
            if (string.IsNullOrWhiteSpace(tag)) return;

            GamePushService service = GamePushService.Instance;
            if (service != null && service.IsReady)
            {
                service.UnlockAchievement(tag);
                return;
            }

            pendingAchievementTags.Add(tag);
            TryFlushOrSubscribe();
        }

        private void TryFlushOrSubscribe()
        {
            GamePushService service = GamePushService.Instance;
            if (service == null)
            {
                if (waitForGamePushServiceCoroutine == null)
                    waitForGamePushServiceCoroutine = StartCoroutine(WaitForGamePushService());

                return;
            }

            if (service.IsReady)
            {
                FlushPendingAchievements();
                return;
            }

            if (subscribedToGamePushReady) return;

            service.Ready += FlushPendingAchievements;
            subscribedToGamePushReady = true;
        }

        private IEnumerator WaitForGamePushService()
        {
            while (GamePushService.Instance == null)
                yield return null;

            waitForGamePushServiceCoroutine = null;
            TryFlushOrSubscribe();
        }

        private void FlushPendingAchievements()
        {
            GamePushService service = GamePushService.Instance;
            if (service == null || !service.IsReady) return;

            foreach (string tag in pendingAchievementTags)
                service.UnlockAchievement(tag);

            pendingAchievementTags.Clear();
        }

        public static string BuildAchievementTag(string itemId)
        {
            if (string.IsNullOrWhiteSpace(itemId)) return string.Empty;

            var builder = new StringBuilder(AchievementPrefix.Length + itemId.Length + 4);
            builder.Append(AchievementPrefix);

            bool lastWasSeparator = true;
            bool previousWasLowerOrDigit = false;

            for (int i = 0; i < itemId.Length; i++)
            {
                char current = itemId[i];

                if (!char.IsLetterOrDigit(current))
                {
                    AppendSeparator(builder, ref lastWasSeparator);
                    previousWasLowerOrDigit = false;
                    continue;
                }

                if (char.IsUpper(current) && previousWasLowerOrDigit)
                    AppendSeparator(builder, ref lastWasSeparator);

                builder.Append(char.ToUpperInvariant(current));
                lastWasSeparator = false;
                previousWasLowerOrDigit = char.IsLower(current) || char.IsDigit(current);
            }

            return builder.ToString().TrimEnd('_');
        }

        private static void AppendSeparator(StringBuilder builder, ref bool lastWasSeparator)
        {
            if (lastWasSeparator) return;

            builder.Append('_');
            lastWasSeparator = true;
        }
    }
}
