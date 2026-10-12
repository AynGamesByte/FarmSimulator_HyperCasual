#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using Debug = UnityEngine.Debug;

namespace CryingSnow.FarmingIsland
{
    /// <summary>
    /// Records economy data during Editor and Development Build play sessions.
    /// Reports are written outside Assets so Unity does not import them.
    /// </summary>
    public sealed class EconomyTelemetryRecorder : MonoBehaviour
    {
        private const float SnapshotIntervalSeconds = 60f;
        private const float SummaryIntervalSeconds = 10f;
        private const string OutputFolderName = "EconomyLogs";

        private static EconomyTelemetryRecorder instance;

        private readonly Dictionary<string, SourceTotals> totalsBySource =
            new Dictionary<string, SourceTotals>(StringComparer.Ordinal);

        private IslandManager boundIslandManager;
        private StreamWriter eventWriter;
        private StreamWriter snapshotWriter;
        private string sessionId;
        private string outputDirectory;
        private string eventPath;
        private string snapshotPath;
        private string summaryPath;
        private DateTime sessionStartedUtc;
        private float sessionStartedRealtime;
        private float nextSnapshotTime;
        private float nextSummaryTime;
        private int initialCoins;
        private int lastCoinBalance;
        private long grossIncome;
        private long totalSpending;
        private long intervalIncome;
        private long intervalSpending;
        private float lastSnapshotElapsed;
        private int snapshotCount;
        private ProgressSnapshot latestProgress;
        private bool sessionStarted;
        private bool finalized;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            if (instance != null) return;

            GameObject recorderObject = new GameObject(nameof(EconomyTelemetryRecorder));
            recorderObject.hideFlags = HideFlags.DontSave;
            recorderObject.AddComponent<EconomyTelemetryRecorder>();
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Update()
        {
            TryBindIslandManager();
            if (!sessionStarted) return;

            float elapsed = GetElapsedSeconds();
            if (elapsed >= nextSnapshotTime)
            {
                CaptureSnapshot();
                nextSnapshotTime = elapsed + SnapshotIntervalSeconds;
            }

            if (elapsed >= nextSummaryTime)
            {
                WriteSummary();
                nextSummaryTime = elapsed + SummaryIntervalSeconds;
            }
        }

        private void OnApplicationQuit()
        {
            FinalizeSession();
        }

        private void OnDisable()
        {
            FinalizeSession();
        }

        private void OnDestroy()
        {
            if (instance == this)
                instance = null;
        }

        private void TryBindIslandManager()
        {
            IslandManager currentManager = IslandManager.Instance;
            if (currentManager == null || !currentManager.IsGameDataLoaded || currentManager == boundIslandManager)
                return;

            UnbindIslandManager();
            boundIslandManager = currentManager;
            boundIslandManager.OnCoinChanged += HandleCoinChanged;

            if (!sessionStarted)
            {
                StartSession(boundIslandManager.Coin);
                return;
            }

            lastCoinBalance = boundIslandManager.Coin;
            WriteCoinEvent(0, lastCoinBalance, "BalanceSync", "sync");
            CaptureSnapshot();
        }

        private void UnbindIslandManager()
        {
            if (boundIslandManager != null)
                boundIslandManager.OnCoinChanged -= HandleCoinChanged;

            boundIslandManager = null;
        }

        private void StartSession(int startingCoins)
        {
            sessionStartedUtc = DateTime.UtcNow;
            sessionStartedRealtime = Time.realtimeSinceStartup;
            sessionId = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff", CultureInfo.InvariantCulture);
            initialCoins = startingCoins;
            lastCoinBalance = startingCoins;

            try
            {
                outputDirectory = GetOutputDirectory();
                Directory.CreateDirectory(outputDirectory);

                eventPath = Path.Combine(outputDirectory, $"{sessionId}_coin_events.csv");
                snapshotPath = Path.Combine(outputDirectory, $"{sessionId}_snapshots.csv");
                summaryPath = Path.Combine(outputDirectory, $"{sessionId}_summary.json");

                eventWriter = CreateWriter(eventPath);
                snapshotWriter = CreateWriter(snapshotPath);
                WriteCsvHeaders();

                sessionStarted = true;
                nextSnapshotTime = SnapshotIntervalSeconds;
                nextSummaryTime = SummaryIntervalSeconds;
                CaptureSnapshot();
                WriteSummary();
                WriteLatestSessionPointer();

                Debug.Log($"[EconomyTelemetry] Recording economy session to: {outputDirectory}");
            }
            catch (Exception exception)
            {
                Debug.LogError($"[EconomyTelemetry] Could not start recording: {exception.Message}");
                DisposeWriters();
                enabled = false;
            }
        }

        private void HandleCoinChanged(int newBalance)
        {
            long delta = (long)newBalance - lastCoinBalance;
            lastCoinBalance = newBalance;
            if (delta == 0) return;

            string source = ResolveCoinSource();
            string direction;

            SourceTotals sourceTotals = GetOrCreateSourceTotals(source);
            if (delta > 0)
            {
                grossIncome += delta;
                intervalIncome += delta;
                sourceTotals.Income += delta;
                direction = "income";
            }
            else
            {
                long spent = -delta;
                totalSpending += spent;
                intervalSpending += spent;
                sourceTotals.Spending += spent;
                direction = "spending";
            }

            sourceTotals.Transactions++;
            WriteCoinEvent(delta, newBalance, source, direction);
        }

        private void CaptureSnapshot()
        {
            if (!sessionStarted) return;

            float elapsed = GetElapsedSeconds();
            float intervalDuration = Mathf.Max(0f, elapsed - lastSnapshotElapsed);
            float incomePerMinute = intervalDuration > 0.01f
                ? (float)(intervalIncome * 60d / intervalDuration)
                : 0f;

            latestProgress = BuildProgressSnapshot(elapsed);

            snapshotWriter?.WriteLine(string.Join(",",
                FormatNumber(elapsed),
                Csv(DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture)),
                latestProgress.CoinBalance.ToString(CultureInfo.InvariantCulture),
                grossIncome.ToString(CultureInfo.InvariantCulture),
                totalSpending.ToString(CultureInfo.InvariantCulture),
                (grossIncome - totalSpending).ToString(CultureInfo.InvariantCulture),
                intervalIncome.ToString(CultureInfo.InvariantCulture),
                intervalSpending.ToString(CultureInfo.InvariantCulture),
                FormatNumber(incomePerMinute),
                latestProgress.ExperienceLevel.ToString(CultureInfo.InvariantCulture),
                latestProgress.CurrentExperience.ToString(CultureInfo.InvariantCulture),
                latestProgress.TotalExperience.ToString(CultureInfo.InvariantCulture),
                latestProgress.UnlockedIslands.ToString(CultureInfo.InvariantCulture),
                latestProgress.UnlockedBridges.ToString(CultureInfo.InvariantCulture),
                latestProgress.BuiltBuildings.ToString(CultureInfo.InvariantCulture),
                latestProgress.HiredWorkers.ToString(CultureInfo.InvariantCulture),
                latestProgress.ActiveProductionBuildings.ToString(CultureInfo.InvariantCulture),
                latestProgress.AnimalUpgradeLevels.ToString(CultureInfo.InvariantCulture),
                latestProgress.InventoryItemAmount.ToString(CultureInfo.InvariantCulture),
                latestProgress.InventoryUniqueItems.ToString(CultureInfo.InvariantCulture),
                latestProgress.AxeLevel.ToString(CultureInfo.InvariantCulture),
                latestProgress.PickaxeLevel.ToString(CultureInfo.InvariantCulture),
                latestProgress.ScytheLevel.ToString(CultureInfo.InvariantCulture),
                latestProgress.WateringCanLevel.ToString(CultureInfo.InvariantCulture),
                latestProgress.FishingRodLevel.ToString(CultureInfo.InvariantCulture),
                Csv(SceneManager.GetActiveScene().name)));

            snapshotCount++;
            intervalIncome = 0;
            intervalSpending = 0;
            lastSnapshotElapsed = elapsed;
        }

        private ProgressSnapshot BuildProgressSnapshot(float elapsed)
        {
            IslandManager manager = boundIslandManager != null
                ? boundIslandManager
                : IslandManager.Instance;

            ProgressSnapshot snapshot = new ProgressSnapshot
            {
                ElapsedSeconds = elapsed,
                CoinBalance = manager != null ? manager.Coin : lastCoinBalance,
                AxeLevel = ToolProgression.GetLevel(ToolType.Axe),
                PickaxeLevel = ToolProgression.GetLevel(ToolType.Pickaxe),
                ScytheLevel = ToolProgression.GetLevel(ToolType.Scythe),
                WateringCanLevel = ToolProgression.GetLevel(ToolType.WateringCan),
                FishingRodLevel = ToolProgression.GetLevel(ToolType.FishingRod)
            };

            if (ExperienceManager.Instance != null)
            {
                snapshot.ExperienceLevel = ExperienceManager.Instance.Level;
                snapshot.CurrentExperience = ExperienceManager.Instance.CurrentExperience;
                snapshot.TotalExperience = ExperienceManager.Instance.TotalExperience;
            }

            if (manager != null)
            {
                CountUnlockedIslands(manager, out snapshot.UnlockedIslands, out snapshot.UnlockedBridges);
                snapshot.BuiltBuildings = CountBuiltBuildings(manager);

                BuildingProgressData buildingProgress =
                    manager.LoadBuildingProgressData();
                if (buildingProgress?.AnimalHabitats != null)
                {
                    for (int i = 0;
                        i < buildingProgress.AnimalHabitats.Count;
                        i++)
                    {
                        AnimalHabitatProgressData habitat =
                            buildingProgress.AnimalHabitats[i];
                        if (habitat?.Animals == null) continue;

                        for (int j = 0; j < habitat.Animals.Count; j++)
                        {
                            AnimalSpeciesProgressData animal =
                                habitat.Animals[j];
                            if (animal != null && animal.Owned)
                            {
                                snapshot.AnimalUpgradeLevels +=
                                    Mathf.Max(1, animal.Level);
                            }
                        }
                    }
                }
            }

            snapshot.HiredWorkers = FindObjectsByType<Farmer>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None).Length;

            ProductionBuilding[] productionBuildings = FindObjectsByType<ProductionBuilding>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);

            for (int i = 0; i < productionBuildings.Length; i++)
            {
                if (productionBuildings[i] != null && productionBuildings[i].gameObject.activeInHierarchy)
                    snapshot.ActiveProductionBuildings++;
            }

            PlayerController player = FindFirstObjectByType<PlayerController>(FindObjectsInactive.Include);
            if (player != null && player.Inventory != null)
            {
                snapshot.InventoryItemAmount = player.Inventory.SumItems();
                snapshot.InventoryUniqueItems = player.Inventory.Items.Count;
            }

            return snapshot;
        }

        private void CountUnlockedIslands(
            IslandManager manager,
            out int unlockedIslands,
            out int unlockedBridges)
        {
            unlockedIslands = 0;
            unlockedBridges = 0;

            if (manager.UnlockedIslands == null) return;

            for (int i = 0; i < manager.UnlockedIslands.Count; i++)
            {
                Island island = manager.UnlockedIslands[i];
                if (island == null) continue;

                if (island.IsBridge)
                    unlockedBridges++;
                else
                    unlockedIslands++;
            }
        }

        private int CountBuiltBuildings(IslandManager manager)
        {
            BuildingProgressData progress = manager.LoadBuildingProgressData();
            if (progress == null) return 0;

            HashSet<string> builtSiteIds = new HashSet<string>(StringComparer.Ordinal);

            if (progress.BuiltSiteIds != null)
            {
                for (int i = 0; i < progress.BuiltSiteIds.Count; i++)
                {
                    string siteId = progress.BuiltSiteIds[i];
                    if (!string.IsNullOrWhiteSpace(siteId))
                        builtSiteIds.Add(siteId);
                }
            }

            if (progress.Sites != null)
            {
                for (int i = 0; i < progress.Sites.Count; i++)
                {
                    BuildingSiteProgressData site = progress.Sites[i];
                    if (site != null && site.IsBuilt && !string.IsNullOrWhiteSpace(site.SiteId))
                        builtSiteIds.Add(site.SiteId);
                }
            }

            return builtSiteIds.Count;
        }

        private void WriteCoinEvent(long delta, int balance, string source, string direction)
        {
            if (eventWriter == null) return;

            eventWriter.WriteLine(string.Join(",",
                FormatNumber(GetElapsedSeconds()),
                Csv(DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture)),
                delta.ToString(CultureInfo.InvariantCulture),
                balance.ToString(CultureInfo.InvariantCulture),
                Csv(direction),
                Csv(source),
                Csv(SceneManager.GetActiveScene().name)));
        }

        private void WriteSummary()
        {
            if (!sessionStarted || string.IsNullOrEmpty(summaryPath)) return;

            float elapsed = GetElapsedSeconds();
            ProgressSnapshot progress = BuildProgressSnapshot(elapsed);
            EconomySessionSummary summary = new EconomySessionSummary
            {
                SessionId = sessionId,
                StartedUtc = sessionStartedUtc.ToString("O", CultureInfo.InvariantCulture),
                UpdatedUtc = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture),
                DurationSeconds = elapsed,
                InitialCoins = initialCoins,
                FinalCoins = progress.CoinBalance,
                GrossIncome = grossIncome,
                TotalSpending = totalSpending,
                NetChange = grossIncome - totalSpending,
                AverageGrossCoinsPerMinute = elapsed > 0.01f
                    ? (float)(grossIncome * 60d / elapsed)
                    : 0f,
                SnapshotCount = snapshotCount,
                Progress = progress,
                Sources = BuildSourceSummary()
            };

            string json = JsonUtility.ToJson(summary, true);

            try
            {
                File.WriteAllText(summaryPath, json, new UTF8Encoding(false));
                File.WriteAllText(
                    Path.Combine(outputDirectory, "latest_summary.json"),
                    json,
                    new UTF8Encoding(false));
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[EconomyTelemetry] Could not update summary: {exception.Message}");
            }
        }

        private List<SourceTotals> BuildSourceSummary()
        {
            List<SourceTotals> sources = new List<SourceTotals>(totalsBySource.Values);
            sources.Sort((left, right) =>
                (right.Income + right.Spending).CompareTo(left.Income + left.Spending));
            return sources;
        }

        private SourceTotals GetOrCreateSourceTotals(string source)
        {
            if (!totalsBySource.TryGetValue(source, out SourceTotals totals))
            {
                totals = new SourceTotals { Source = source };
                totalsBySource.Add(source, totals);
            }

            return totals;
        }

        private string ResolveCoinSource()
        {
            try
            {
                StackTrace trace = new StackTrace(1, false);
                StackFrame[] frames = trace.GetFrames();
                if (frames == null) return "Unknown";

                for (int i = 0; i < frames.Length; i++)
                {
                    MethodBase method = frames[i].GetMethod();
                    Type declaringType = method?.DeclaringType;
                    if (declaringType == null) continue;
                    if (declaringType == typeof(EconomyTelemetryRecorder)) continue;
                    if (declaringType == typeof(IslandManager) && method.Name == "set_Coin") continue;
                    if (IsFrameworkType(declaringType)) continue;

                    Type rootType = declaringType;
                    while (rootType.DeclaringType != null)
                        rootType = rootType.DeclaringType;

                    string typeName = rootType.Name;
                    string methodName = method.Name;
                    return methodName == "MoveNext"
                        ? typeName
                        : $"{typeName}.{methodName}";
                }
            }
            catch
            {
                // A readable source is useful, but recording the transaction is more important.
            }

            return "Unknown";
        }

        private bool IsFrameworkType(Type type)
        {
            string typeNamespace = type.Namespace ?? string.Empty;
            return typeNamespace.StartsWith("System", StringComparison.Ordinal)
                || typeNamespace.StartsWith("UnityEngine", StringComparison.Ordinal)
                || typeNamespace.StartsWith("UnityEditor", StringComparison.Ordinal);
        }

        private void WriteCsvHeaders()
        {
            eventWriter.WriteLine(
                "elapsed_seconds,utc_time,delta,balance,direction,source,scene");

            snapshotWriter.WriteLine(
                "elapsed_seconds,utc_time,balance,gross_income,total_spending,net_change,"
                + "interval_income,interval_spending,interval_income_per_minute,"
                + "experience_level,current_experience,total_experience,"
                + "unlocked_islands,unlocked_bridges,built_buildings,hired_workers,"
                + "active_production_buildings,animal_upgrade_levels,"
                + "inventory_item_amount,inventory_unique_items,"
                + "axe_level,pickaxe_level,scythe_level,watering_can_level,fishing_rod_level,scene");
        }

        private void WriteLatestSessionPointer()
        {
            StringBuilder pointer = new StringBuilder();
            pointer.AppendLine($"SessionId={sessionId}");
            pointer.AppendLine($"CoinEvents={Path.GetFileName(eventPath)}");
            pointer.AppendLine($"Snapshots={Path.GetFileName(snapshotPath)}");
            pointer.AppendLine($"Summary={Path.GetFileName(summaryPath)}");

            File.WriteAllText(
                Path.Combine(outputDirectory, "latest_session.txt"),
                pointer.ToString(),
                new UTF8Encoding(false));
        }

        private StreamWriter CreateWriter(string path)
        {
            FileStream stream = new FileStream(
                path,
                FileMode.Create,
                FileAccess.Write,
                FileShare.ReadWrite);

            return new StreamWriter(stream, new UTF8Encoding(false))
            {
                AutoFlush = true
            };
        }

        private string GetOutputDirectory()
        {
#if UNITY_EDITOR
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            return Path.Combine(projectRoot, OutputFolderName);
#else
            return Path.Combine(Application.persistentDataPath, OutputFolderName);
#endif
        }

        private float GetElapsedSeconds()
        {
            return sessionStarted
                ? Mathf.Max(0f, Time.realtimeSinceStartup - sessionStartedRealtime)
                : 0f;
        }

        private static string FormatNumber(float value)
        {
            return value.ToString("0.###", CultureInfo.InvariantCulture);
        }

        private static string Csv(string value)
        {
            if (string.IsNullOrEmpty(value))
                return string.Empty;

            return $"\"{value.Replace("\"", "\"\"")}\"";
        }

        private void FinalizeSession()
        {
            if (finalized) return;
            finalized = true;

            UnbindIslandManager();

            if (sessionStarted)
            {
                CaptureSnapshot();
                WriteSummary();
                Debug.Log($"[EconomyTelemetry] Session {sessionId} saved to: {outputDirectory}");
            }

            DisposeWriters();
        }

        private void DisposeWriters()
        {
            eventWriter?.Dispose();
            snapshotWriter?.Dispose();
            eventWriter = null;
            snapshotWriter = null;
        }

        [Serializable]
        private sealed class EconomySessionSummary
        {
            public string SessionId;
            public string StartedUtc;
            public string UpdatedUtc;
            public float DurationSeconds;
            public int InitialCoins;
            public int FinalCoins;
            public long GrossIncome;
            public long TotalSpending;
            public long NetChange;
            public float AverageGrossCoinsPerMinute;
            public int SnapshotCount;
            public ProgressSnapshot Progress;
            public List<SourceTotals> Sources;
        }

        [Serializable]
        private sealed class SourceTotals
        {
            public string Source;
            public long Income;
            public long Spending;
            public int Transactions;
        }

        [Serializable]
        private sealed class ProgressSnapshot
        {
            public float ElapsedSeconds;
            public int CoinBalance;
            public int ExperienceLevel;
            public int CurrentExperience;
            public int TotalExperience;
            public int UnlockedIslands;
            public int UnlockedBridges;
            public int BuiltBuildings;
            public int HiredWorkers;
            public int ActiveProductionBuildings;
            public int AnimalUpgradeLevels;
            public int InventoryItemAmount;
            public int InventoryUniqueItems;
            public int AxeLevel;
            public int PickaxeLevel;
            public int ScytheLevel;
            public int WateringCanLevel;
            public int FishingRodLevel;
        }
    }
}
#endif
