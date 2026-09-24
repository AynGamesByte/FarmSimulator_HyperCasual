using System;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    [RequireComponent(typeof(BoxCollider))]
    public sealed class PassiveResourceProducer : MonoBehaviour
    {
        [Header("Production")]
        [SerializeField] private string producerId;
        [SerializeField] private ItemData resourceItem;
        [SerializeField, Min(1)] private int amountPerCollection = 1;
        [SerializeField, Min(1f)] private float secondsPerCollection = 180f;
        [SerializeField, Min(1)] private int maxStoredCollections = 5;

        [Header("Interaction")]
        [SerializeField] private LocalizedString interactionLabel;
        [SerializeField] private Transform interactionPoint;
        [SerializeField] private Vector3 popupOffset = new Vector3(0f, 2f, 0f);

        private PlayerController currentPlayer;
        private PassiveResourceProgressData progress;
        private bool initialized;

        private string ProducerId => string.IsNullOrWhiteSpace(producerId)
            ? gameObject.name
            : producerId;

        private long CollectionIntervalTicks => Math.Max(
            1L,
            (long)(Mathf.Max(1f, secondsPerCollection) * TimeSpan.TicksPerSecond));

        private void Awake()
        {
            Collider trigger = GetComponent<Collider>();
            trigger.isTrigger = true;
        }

        private void Start()
        {
            LoadProgress();
            if (IslandManager.Instance != null)
                IslandManager.Instance.OnSaveGame += SaveProgress;
        }

        private void OnDisable()
        {
            CancelInvoke(nameof(RefreshInteraction));
            PlayerInteraction.Unregister(this);
            currentPlayer = null;
        }

        private void OnDestroy()
        {
            if (IslandManager.Instance != null)
                IslandManager.Instance.OnSaveGame -= SaveProgress;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player"))
                return;

            currentPlayer = other.GetComponent<PlayerController>();
            if (currentPlayer == null)
                return;

            RefreshInteraction();
            CancelInvoke(nameof(RefreshInteraction));
            InvokeRepeating(nameof(RefreshInteraction), 1f, 1f);
        }

        private void OnTriggerExit(Collider other)
        {
            if (!other.CompareTag("Player"))
                return;

            CancelInvoke(nameof(RefreshInteraction));
            PlayerInteraction.Unregister(this);
            currentPlayer = null;
        }

        private void RefreshInteraction()
        {
            if (currentPlayer == null || resourceItem == null || GetAvailableCollections() <= 0)
            {
                PlayerInteraction.Unregister(this);
                return;
            }

            PlayerInteraction.Register(
                this,
                currentPlayer,
                interactionPoint,
                () => interactionLabel.Get($"Собрать {resourceItem.DisplayName}"),
                Collect);
        }

        private void Collect()
        {
            if (currentPlayer == null || resourceItem == null)
                return;

            long collectionUtcTicks = DateTime.UtcNow.Ticks;
            int collections = GetAvailableCollections(collectionUtcTicks);
            int amountPerCycle = Mathf.Max(1, amountPerCollection);
            int amount = collections * amountPerCycle;
            if (amount <= 0)
            {
                PlayerInteraction.Resume(this);
                return;
            }

            Inventory inventory = currentPlayer.Inventory;
            int addableAmount = inventory != null
                ? inventory.GetAddableAmount(resourceItem.ItemId, amount)
                : 0;
            int collectedCycles = Mathf.Min(
                collections,
                addableAmount / amountPerCycle);
            int collectedAmount = collectedCycles * amountPerCycle;
            if (collectedAmount <= 0)
            {
                UIManager.Instance?.ShowInventoryFullMessage();
                PlayerInteraction.Resume(this);
                return;
            }

            if (!inventory.AddItem(resourceItem.ItemId, collectedAmount))
            {
                PlayerInteraction.Resume(this);
                return;
            }

            EnsureProgress();
            AdvanceCollectionTimestamp(
                collectionUtcTicks,
                collections,
                collectedCycles);

            QuestEvents.ReportPlayerItemProgress(
                QuestType.CollectItem,
                resourceItem.ItemId,
                collectedAmount);
            UIManager.Instance?.ShowHarvestPopup(
                resourceItem,
                collectedAmount,
                transform.TransformPoint(popupOffset));
            if (collectedAmount < amount)
                UIManager.Instance?.ShowInventoryFullMessage();
            AudioManager.Instance?.PlaySFX(AudioID.Pop);
            IslandManager.Instance?.RequestSaveCheckpoint();
            if (collectedCycles < collections)
                PlayerInteraction.Resume(this);
            else
                PlayerInteraction.Unregister(this);
        }

        private int GetAvailableCollections()
        {
            return GetAvailableCollections(DateTime.UtcNow.Ticks);
        }

        private int GetAvailableCollections(long utcNowTicks)
        {
            EnsureProgress();
            long elapsed = Math.Max(
                0L,
                utcNowTicks - progress.LastCollectionUtcTicks);
            long collections = elapsed / CollectionIntervalTicks;
            return Mathf.Clamp(
                collections > int.MaxValue ? int.MaxValue : (int)collections,
                0,
                Mathf.Max(1, maxStoredCollections));
        }

        private void AdvanceCollectionTimestamp(
            long collectionUtcTicks,
            int availableCycles,
            int collectedCycles)
        {
            int capacity = Mathf.Max(1, maxStoredCollections);
            if (availableCycles >= capacity)
            {
                // Production stops at capacity, so time spent while full is
                // intentionally not carried into the next collection cycle.
                int remainingCycles = Mathf.Max(
                    0,
                    capacity - collectedCycles);
                progress.LastCollectionUtcTicks = Math.Max(
                    0L,
                    collectionUtcTicks
                        - CollectionIntervalTicks * remainingCycles);
                return;
            }

            long consumedTicks = CollectionIntervalTicks
                * Math.Max(0, collectedCycles);
            progress.LastCollectionUtcTicks = Math.Min(
                collectionUtcTicks,
                progress.LastCollectionUtcTicks + consumedTicks);
        }

        private void LoadProgress()
        {
            if (initialized)
                return;

            initialized = true;
            EnsureProgress();
        }

        private void EnsureProgress()
        {
            if (progress != null)
                return;

            BuildingProgressData buildingProgress = IslandManager.Instance != null
                ? IslandManager.Instance.LoadBuildingProgressData()
                : null;
            if (buildingProgress != null)
            {
                buildingProgress.EnsureDefaults();
                for (int i = 0; i < buildingProgress.PassiveResources.Count; i++)
                {
                    PassiveResourceProgressData candidate =
                        buildingProgress.PassiveResources[i];
                    if (candidate != null && candidate.ProducerId == ProducerId)
                    {
                        progress = candidate;
                        break;
                    }
                }
            }

            if (progress == null)
            {
                progress = new PassiveResourceProgressData(
                    ProducerId,
                    DateTime.UtcNow.Ticks - CollectionIntervalTicks);
                buildingProgress?.PassiveResources.Add(progress);
            }

            progress.EnsureDefaults();
        }

        private void SaveProgress(GameData gameData)
        {
            if (gameData == null || progress == null)
                return;

            gameData.EnsureDefaults();
            BuildingProgressData buildingProgress = gameData.BuildingProgress;
            for (int i = 0; i < buildingProgress.PassiveResources.Count; i++)
            {
                PassiveResourceProgressData saved =
                    buildingProgress.PassiveResources[i];
                if (saved == null || saved.ProducerId != ProducerId)
                    continue;

                saved.LastCollectionUtcTicks = progress.LastCollectionUtcTicks;
                return;
            }

            buildingProgress.PassiveResources.Add(progress);
        }
    }
}
