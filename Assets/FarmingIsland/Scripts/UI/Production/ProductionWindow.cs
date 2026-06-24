using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    public class ProductionWindow : MonoBehaviour
    {
        [Header("Text")]
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text recipeText;
        [SerializeField] private TMP_Text progressText;
        [SerializeField] private TMP_Text queueText;
        [SerializeField] private TMP_Text completedText;
        [SerializeField] private TMP_Text addBatchButtonText;
        [SerializeField] private TMP_Text collectButtonText;

        [Header("Visuals")]
        [SerializeField] private Image inputIcon;
        [SerializeField] private Image outputIcon;
        [SerializeField] private Slider progressSlider;

        [Header("Buttons")]
        [SerializeField] private Button addBatchButton;
        [SerializeField] private Button collectButton;
        [SerializeField] private Button closeButton;

        private const float RefreshInterval = 0.2f;

        private ProductionBuilding productionBuilding;
        private PlayerController player;
        private float refreshTimer;

        private void Awake()
        {
            if (addBatchButton != null)
                addBatchButton.onClick.AddListener(AddBatch);

            if (collectButton != null)
                collectButton.onClick.AddListener(Collect);

            if (closeButton != null)
                closeButton.onClick.AddListener(Hide);
        }

        private void Start()
        {
            if (productionBuilding == null)
                Hide();
        }

        private void OnDestroy()
        {
            if (addBatchButton != null)
                addBatchButton.onClick.RemoveListener(AddBatch);

            if (collectButton != null)
                collectButton.onClick.RemoveListener(Collect);

            if (closeButton != null)
                closeButton.onClick.RemoveListener(Hide);
        }

        private void Update()
        {
            if (productionBuilding == null) return;

            refreshTimer -= Time.deltaTime;
            if (refreshTimer > 0f) return;

            refreshTimer = RefreshInterval;
            Refresh();
        }

        public void Show(ProductionBuilding productionBuilding, PlayerController player)
        {
            this.productionBuilding = productionBuilding;
            this.player = player;
            refreshTimer = 0f;

            gameObject.SetActive(true);
            Refresh();
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        public void Refresh()
        {
            ProductionRecipeData recipe = productionBuilding != null ? productionBuilding.Recipe : null;
            Inventory inventory = player != null ? player.Inventory : null;

            if (titleText != null)
                titleText.text = recipe != null ? recipe.DisplayName : LocalizationManager.Tr("ui.production.title", "Production");

            if (recipeText != null)
                recipeText.text = recipe != null ? recipe.GetRecipeText() : string.Empty;

            RefreshIcons(recipe);
            RefreshProgress(recipe);
            RefreshButtons(recipe, inventory);
        }

        private void RefreshIcons(ProductionRecipeData recipe)
        {
            SetIcon(inputIcon, recipe != null ? recipe.FirstInput : null);
            SetIcon(outputIcon, recipe != null ? recipe.FirstOutput : null);
        }

        private void RefreshProgress(ProductionRecipeData recipe)
        {
            if (productionBuilding == null) return;

            if (progressSlider != null)
                progressSlider.value = productionBuilding.Progress01;

            if (progressText != null)
            {
                progressText.text = productionBuilding.HasActiveBatch
                    ? LocalizationManager.TrFormat("ui.production.progress_format", Mathf.CeilToInt(productionBuilding.CurrentBatchRemainingSeconds))
                    : LocalizationManager.Tr("ui.production.idle", "Idle");
            }

            if (queueText != null)
                queueText.text = LocalizationManager.TrFormat("ui.production.queue_format", productionBuilding.QueuedBatches);

            if (completedText != null)
            {
                string readyText = productionBuilding.CompletedBatches > 0 && recipe != null
                    ? recipe.GetOutputsText(productionBuilding.CompletedBatches)
                    : "0";

                completedText.text = LocalizationManager.TrFormat("ui.production.ready_format", readyText);
            }
        }

        private void RefreshButtons(ProductionRecipeData recipe, Inventory inventory)
        {
            int availableBatches = productionBuilding != null
                ? productionBuilding.GetAvailableInputBatches(inventory)
                : 0;

            bool canAddBatch = recipe != null && recipe.IsValid && availableBatches > 0;
            bool canCollect = productionBuilding != null && productionBuilding.CompletedBatches > 0;

            if (addBatchButton != null)
                addBatchButton.interactable = canAddBatch;

            if (collectButton != null)
                collectButton.interactable = canCollect;

            if (addBatchButtonText != null)
            {
                ProductionItemStack input = recipe != null ? recipe.FirstInput : null;
                addBatchButtonText.text = input != null
                    ? LocalizationManager.TrFormat("ui.production.add_batch_format", input.Amount, input.Item.DisplayName)
                    : LocalizationManager.Tr("ui.production.add_batch", "Add");
            }

            if (collectButtonText != null)
                collectButtonText.text = LocalizationManager.Tr("ui.production.collect", "Collect");
        }

        private void SetIcon(Image image, ProductionItemStack stack)
        {
            if (image == null) return;

            Sprite icon = stack != null && stack.Item != null ? stack.Item.Icon : null;
            image.sprite = icon;
            image.enabled = icon != null;
        }

        private void AddBatch()
        {
            if (productionBuilding == null || player == null) return;

            productionBuilding.TryQueueBatch(player.Inventory);
            Refresh();
        }

        private void Collect()
        {
            if (productionBuilding == null || player == null) return;

            productionBuilding.TryCollect(player.Inventory);
            Refresh();
        }
    }
}
