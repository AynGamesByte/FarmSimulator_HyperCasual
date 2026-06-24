using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    public class BuildingBuildWindow : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI descriptionText;
        [SerializeField] private TextMeshProUGUI costText;
        [SerializeField] private TextMeshProUGUI buildButtonText;
        [SerializeField] private Button buildButton;
        [SerializeField] private Button closeButton;

        private BuildingManager manager;
        private BuildSite site;
        private PlayerController player;

        private void Awake()
        {
            if (buildButton != null)
                buildButton.onClick.AddListener(Build);

            if (closeButton != null)
                closeButton.onClick.AddListener(Close);
        }

        private void Start()
        {
            if (site == null)
                Hide();
        }

        private void OnDestroy()
        {
            if (buildButton != null)
                buildButton.onClick.RemoveListener(Build);

            if (closeButton != null)
                closeButton.onClick.RemoveListener(Close);
        }

        public void Show(BuildingManager manager, BuildSite site, PlayerController player)
        {
            this.manager = manager;
            this.site = site;
            this.player = player;

            gameObject.SetActive(true);
            Refresh();
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        public void Refresh()
        {
            BuildingData data = site != null ? site.BuildingData : null;
            Inventory inventory = player != null ? player.Inventory : null;

            if (titleText != null)
                titleText.text = data != null ? data.DisplayName : LocalizationManager.Tr("ui.build.title", "\u041f\u043e\u0441\u0442\u0440\u043e\u0439\u043a\u0430");

            if (descriptionText != null)
            {
                string description = data != null ? data.Description : string.Empty;
                descriptionText.gameObject.SetActive(!string.IsNullOrWhiteSpace(description));
                descriptionText.text = description;
            }

            if (costText != null)
                costText.text = manager != null ? manager.GetCostStatusText(data, inventory) : string.Empty;

            bool canBuild = manager != null && manager.CanBuild(site, player);

            if (buildButton != null)
                buildButton.interactable = canBuild;

            if (buildButtonText != null)
            {
                buildButtonText.text = canBuild
                    ? LocalizationManager.Tr("ui.button.build", "\u041f\u043e\u0441\u0442\u0440\u043e\u0438\u0442\u044c")
                    : LocalizationManager.Tr("ui.toast.not_enough_resources", "\u041d\u0435 \u0445\u0432\u0430\u0442\u0430\u0435\u0442 \u0440\u0435\u0441\u0443\u0440\u0441\u043e\u0432");
            }
        }

        private void Build()
        {
            if (site == null) return;

            site.TryBuild();
            Refresh();
        }

        private void Close()
        {
            if (manager != null)
                manager.CloseBuildWindow(site);
            else
                Hide();
        }
    }
}
