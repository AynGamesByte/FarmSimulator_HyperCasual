using System.Collections;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    [RequireComponent(typeof(SphereCollider))]
    [RequireComponent(typeof(AudioSource))]
    [RequireComponent(typeof(AnimalController))]
    public class Animal : MonoBehaviour, IQuestContentSource
    {
        private const float ProductionTimerRefreshSeconds = 0.25f;
        private static readonly WaitForSeconds ProductionTimerRefreshWait = new WaitForSeconds(ProductionTimerRefreshSeconds);

        [Tooltip("The product that this animal produces (e.g., egg, milk, wool).")]
        [SerializeField] private ItemData product;

        [Tooltip("The type of animal, which determines production time.")]
        [SerializeField] private AnimalType type;

        [Tooltip("The number of items awarded when the product is collected.")]
        [SerializeField] private int amount = 4;

        [Tooltip("Offset for the product info UI relative to the animal.")]
        [SerializeField] private Vector3 infoOffset;

        private AudioSource audioSource;        // The audio source used to play sounds related to the animal.
        private ProductInfo productInfo;        // Displays product type and indicates when it's ready for collection.
        private bool hasProduct;                // Flag indicating whether the animal has a product ready for collection.
        private int readyProductAmount;
        private float productionDuration;
        private float productionRemainingSeconds;

        public ItemData Product => product;
        public bool HasProduct => hasProduct;
        public float ProductionDuration => productionDuration;
        public float ProductionRemainingSeconds => hasProduct ? 0f : productionRemainingSeconds;
        protected virtual AnimalType DefaultAnimalType => AnimalType.Poultry;

        private AnimalType ProductionType => IsKnownAnimalType(type) ? type : DefaultAnimalType;

        protected virtual void Awake()
        {
            // Cache the required components.
            audioSource = GetComponent<AudioSource>();

            // Ensure the trigger is set correctly.
            GetComponent<SphereCollider>().isTrigger = true;
        }

        private IEnumerator Start()
        {
            // Wait for game data initialization.
            yield return new WaitForSeconds(1f);

            // Start the production cycle.
            StartCoroutine(Produce());
        }

        private void OnTriggerEnter(Collider other)
        {
            // Exit if product is not ready yet.
            if (!hasProduct) return;

            if (other.CompareTag("Player"))
            {
                var player = other.GetComponent<PlayerController>();

                // Exit if the player is busy or cannot be controlled (doing other activities).
                if (player == null || player.IsWorking || !player.IsControllable) return;

                int collectionAmount = GetReadyProductAmount();
                int addableAmount = player.Inventory.GetAddableAmount(
                    product.ItemId,
                    collectionAmount);
                if (addableAmount <= 0)
                {
                    UIManager.Instance.ShowInventoryFullMessage();
                    return;
                }

                Collect(player, addableAmount);
            }
        }

        protected virtual IEnumerator Produce()
        {
            productionDuration = CalculateProductionTime();
            float readyTime = Time.time + productionDuration;

            EnsureProductInfo();

            while (Time.time < readyTime)
            {
                productionRemainingSeconds = Mathf.Max(0f, readyTime - Time.time);
                productInfo?.SetCountdown(productionRemainingSeconds);

                yield return ProductionTimerRefreshWait;
            }

            productionRemainingSeconds = 0f;
            OnProductReady();

            // Mark the product as ready for collection.
            hasProduct = true;
            readyProductAmount = RollProductAmount();

            // Display the product info UI or reactivate it if already present.
            EnsureProductInfo();
            productInfo?.SetReady();
        }

        private float CalculateProductionTime()
        {
            AnimalHabitatResident resident =
                GetComponent<AnimalHabitatResident>();
            if (resident != null && resident.Definition != null)
                return resident.CalculateProductionTime();

            switch (ProductionType)
            {
                case AnimalType.Dairy:
                    return 120f;
                case AnimalType.Fiber:
                    return 180f;
                default:
                    return 60f;
            }
        }

        private void EnsureProductInfo()
        {
            if (productInfo == null && UIManager.Instance != null && product != null)
                productInfo = UIManager.Instance.DisplayProductInfo(transform, infoOffset, product.Icon);
            else if (productInfo != null)
                productInfo.gameObject.SetActive(true);
        }

        private static bool IsKnownAnimalType(AnimalType animalType)
        {
            return animalType == AnimalType.Poultry ||
                   animalType == AnimalType.Dairy ||
                   animalType == AnimalType.Fiber;
        }

        private void Collect(PlayerController player, int collectionAmount)
        {
            // Reserve the ready batch before inventory notifications can trigger
            // another interaction. A failed transfer leaves the batch available.
            if (!hasProduct) return;
            hasProduct = false;
            int collectedAmount = player.Inventory.AddItemUpTo(
                product.ItemId,
                Mathf.Min(collectionAmount, readyProductAmount));
            if (collectedAmount <= 0)
            {
                hasProduct = true;
                UIManager.Instance?.ShowInventoryFullMessage();
                return;
            }

            readyProductAmount = Mathf.Max(
                0,
                readyProductAmount - collectedAmount);
            bool fullyCollected = readyProductAmount == 0;
            hasProduct = !fullyCollected;

            if (fullyCollected)
            {
                if (productInfo != null)
                    productInfo.gameObject.SetActive(false);
                OnProductCollected();
            }
            else
            {
                productInfo?.SetReady();
                UIManager.Instance?.ShowInventoryFullMessage();
            }

            Vibration.Vibrate();
            audioSource.Play();

            if (fullyCollected)
                QuestEvents.ReportPlayerAction(QuestType.CollectAnimalProduct);
            QuestEvents.ReportPlayerItemProgress(
                QuestType.CollectItem,
                product.ItemId,
                collectedAmount);
            UIManager.Instance?.ShowHarvestPopup(
                product,
                collectedAmount,
                transform.position + Vector3.up * 1.75f);

            if (fullyCollected)
                StartCoroutine(Produce());
            IslandManager.Instance?.RequestSaveCheckpoint();
        }

        private int GetReadyProductAmount()
        {
            if (readyProductAmount <= 0)
                readyProductAmount = RollProductAmount();

            return readyProductAmount;
        }

        private int RollProductAmount()
        {
            int result = Mathf.Max(1, amount);
            if (PerkEffects.Roll(
                    PerkEffectType.AnimalExtraProductChance))
            {
                result++;
            }

            return result;
        }

        // Optional visual changes run synchronously with the production state.
        protected virtual void OnProductReady() { }
        protected virtual void OnProductCollected() { }

        public bool TryCreateQuestStep(out QuestStep questStep)
        {
            questStep = QuestStep.CreateCollectItem(product, Mathf.Max(1, amount), 175);
            return questStep != null;
        }
    }
}
