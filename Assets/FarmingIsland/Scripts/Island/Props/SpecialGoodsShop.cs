using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    /// <summary>
    /// Proximity shop for inventory-backed premium construction items. It
    /// deliberately does not switch cameras or move the player.
    /// </summary>
    public sealed class SpecialGoodsShop : MonoBehaviour
    {
        private const string CatalogResourcePath =
            "Data/SpecialGoodsCatalog";
        private const string WindowResourcePath =
            "UI/SpecialGoodsShopWindow";

        [SerializeField] private SpecialGoodsCatalog catalog;

        private PlayerController currentPlayer;
        private SpecialGoodsShopWindow activeWindow;

        private void Awake()
        {
            if (catalog == null)
            {
                catalog = Resources.Load<SpecialGoodsCatalog>(
                    CatalogResourcePath);
            }
        }

        private void OnDisable()
        {
            CloseShopWindow();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player"))
                return;

            PlayerController player = other.GetComponent<PlayerController>();
            if (player == null)
                player = other.GetComponentInParent<PlayerController>();
            if (player == null)
                return;

            if (currentPlayer == player
                && activeWindow != null
                && activeWindow.gameObject.activeSelf)
            {
                return;
            }

            currentPlayer = player;
            OpenShopWindow();
        }

        private void OnTriggerExit(Collider other)
        {
            if (!other.CompareTag("Player") || currentPlayer == null)
                return;

            PlayerController player = other.GetComponent<PlayerController>();
            if (player == null)
                player = other.GetComponentInParent<PlayerController>();
            if (player != currentPlayer)
                return;

            CloseShopWindow();
        }

        public void CloseShopWindow()
        {
            bool wasOpen = currentPlayer != null
                || (activeWindow != null
                    && activeWindow.gameObject.activeSelf);

            if (activeWindow != null)
                activeWindow.Hide();

            if (currentPlayer != null)
            {
                currentPlayer.IsControllable = true;
                currentPlayer = null;
            }

            if (wasOpen && UIManager.Instance != null)
            {
                UIManager.Instance.ToggleHUD(true);
                UIManager.Instance.SetActiveJoystick(true);
            }
        }

        private void OpenShopWindow()
        {
            if (catalog == null)
            {
                Debug.LogError(
                    "Special goods catalog is missing.",
                    this);
                CloseShopWindow();
                return;
            }

            activeWindow = GetWindow();
            if (activeWindow == null)
            {
                CloseShopWindow();
                return;
            }

            currentPlayer.IsControllable = false;
            if (UIManager.Instance != null)
            {
                UIManager.Instance.ReleaseJoystick();
                UIManager.Instance.ToggleHUD(false);
                UIManager.Instance.SetActiveJoystick(false);
            }

            activeWindow.transform.SetAsLastSibling();
            activeWindow.Show(this, currentPlayer, catalog);
        }

        private SpecialGoodsShopWindow GetWindow()
        {
            if (activeWindow != null)
                return activeWindow;

            if (UIManager.Instance != null)
            {
                activeWindow = UIManager.Instance
                    .GetComponentInChildren<SpecialGoodsShopWindow>(true);
                if (activeWindow != null)
                    return activeWindow;
            }

            activeWindow = FindFirstObjectByType<SpecialGoodsShopWindow>(
                FindObjectsInactive.Include);
            if (activeWindow != null)
                return activeWindow;

            GameObject prefab = Resources.Load<GameObject>(
                WindowResourcePath);
            if (prefab == null)
            {
                Debug.LogError(
                    "Missing Resources/UI/SpecialGoodsShopWindow prefab.",
                    this);
                return null;
            }

            Transform parent = UIManager.Instance != null
                ? UIManager.Instance.UiRoot
                : null;
            GameObject root = Instantiate(prefab, parent, false);
            root.name = nameof(SpecialGoodsShopWindow);
            activeWindow = root.GetComponent<SpecialGoodsShopWindow>();
            return activeWindow;
        }
    }
}
