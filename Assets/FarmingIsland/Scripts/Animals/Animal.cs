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
        protected PlayerController player;      // Reference to the player interacting with the animal.
        protected AnimalController controller;  // Controller managing the animal's behavior.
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
            controller = GetComponent<AnimalController>();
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
                // Cache the player reference if it hasn't been set.
                if (player == null)
                    player = other.GetComponent<PlayerController>();

                // Exit if the player is busy or cannot be controlled (doing other activities).
                if (player.IsWorking || !player.IsControllable) return;

                int collectionAmount = GetReadyProductAmount();
                if (!player.Inventory.CanAddItem(product.ItemId, collectionAmount))
                {
                    UIManager.Instance.ShowInventoryFullMessage();
                    return;
                }

                // Disable farming and activity buttons during the collection process.
                UIManager.Instance.DisableFarmingButton();
                UIManager.Instance.ToggleActivityButton(null, null);

                // Start the collection process.
                StartCoroutine(Collect(collectionAmount));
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

        private IEnumerator Collect(int collectionAmount)
        {
            // Mark the product as collected.
            hasProduct = false;

            // Hide the product info UI.
            if (productInfo != null) productInfo.gameObject.SetActive(false);

            // Start any additional minigame interaction.
            yield return MiniGame();

            Vibration.Vibrate();

            // Play the collection sound (this animal sound).
            audioSource.Play();
            if (!player.Inventory.AddItem(product.ItemId, collectionAmount))
            {
                hasProduct = true;
                EnsureProductInfo();
                productInfo?.SetReady();
                yield break;
            }

            QuestEvents.ReportPlayerAction(QuestType.CollectAnimalProduct);
            QuestEvents.ReportPlayerItemProgress(
                QuestType.CollectItem,
                product.ItemId,
                collectionAmount);
            UIManager.Instance?.ShowHarvestPopup(
                product,
                collectionAmount,
                transform.position + Vector3.up * 1.75f);

            // Restart the production cycle.
            readyProductAmount = 0;
            StartCoroutine(Produce());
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

        // Virtual coroutine to handle any additional minigame logic.
        protected virtual IEnumerator MiniGame()
        {
            yield return null;
        }

        public bool TryCreateQuestStep(out QuestStep questStep)
        {
            questStep = QuestStep.CreateCollectItem(product, Mathf.Max(1, amount), 175);
            return questStep != null;
        }
    }
}
