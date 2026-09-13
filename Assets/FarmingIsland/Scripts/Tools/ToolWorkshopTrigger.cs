using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    [RequireComponent(typeof(Collider))]
    public class ToolWorkshopTrigger : MonoBehaviour
    {
        private const string WorkshopSiteId = "tool_workshop_01";
        private const string WorkbenchWindowResourcePath = "UI/WorkbenchWindow";

        [SerializeField] private BuildSite requiredBuildSite;

        [Header("Interaction")]
        [SerializeField] private string interactionLabelOverride;
        [SerializeField] private Transform interactionPoint;

        private Collider interactionTrigger;
        private PlayerController currentPlayer;
        private WorkbenchWindow activeWindow;
        private bool lastAvailability;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureWorkshopTrigger()
        {
            BuildSite[] buildSites = FindObjectsByType<BuildSite>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);

            for (int i = 0; i < buildSites.Length; i++)
            {
                BuildSite site = buildSites[i];
                if (site == null || site.SiteId != WorkshopSiteId)
                    continue;

                if (site.GetComponentInChildren<ToolWorkshopTrigger>(true) != null)
                    return;

                GameObject triggerObject = new GameObject("WorkbenchTrigger");
                triggerObject.transform.SetParent(site.transform, false);
                triggerObject.transform.localPosition = Vector3.up;

                BoxCollider trigger = triggerObject.AddComponent<BoxCollider>();
                trigger.isTrigger = true;
                trigger.size = new Vector3(5f, 2f, 5f);

                ToolWorkshopTrigger workshop = triggerObject.AddComponent<ToolWorkshopTrigger>();
                workshop.requiredBuildSite = site;
                return;
            }
        }

        private void Awake()
        {
            interactionTrigger = GetComponent<Collider>();
            interactionTrigger.isTrigger = true;
        }

        private void Start()
        {
            RefreshAvailability(force: true);
        }

        private void Update()
        {
            RefreshAvailability(force: false);
        }

        private void OnDisable()
        {
            PlayerInteraction.Unregister(this);
            CloseWindow();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!CanUseWorkshop() || !other.CompareTag("Player")) return;

            currentPlayer = other.GetComponent<PlayerController>();
            if (currentPlayer == null) return;

            RegisterInteraction(currentPlayer);
        }

        private void OnTriggerExit(Collider other)
        {
            if (!other.CompareTag("Player")) return;

            PlayerInteraction.Unregister(this);
            CloseWindow();
        }

        public void CloseWindow()
        {
            bool wasOpen = activeWindow != null
                && activeWindow.gameObject.activeSelf;

            if (activeWindow != null)
                activeWindow.Hide();

            if (wasOpen && currentPlayer != null)
            {
                currentPlayer.IsControllable = true;
            }
            currentPlayer = null;

            if (wasOpen && UIManager.Instance != null)
            {
                UIManager.Instance.ToggleHUD(true);
                UIManager.Instance.SetActiveJoystick(true);
            }

            PlayerInteraction.Resume(this);
        }

        private void RegisterInteraction(PlayerController player)
        {
            PlayerInteraction.Register(
                this,
                player,
                interactionPoint,
                () => PlayerInteraction.ResolveLabel(
                    interactionLabelOverride,
                    LocalizationManager.Tr(
                        "ui.workbench.title",
                        "Верстак")),
                () =>
                {
                    currentPlayer = player;
                    OpenWindow();
                });
        }

        private void OpenWindow()
        {
            activeWindow = GetWindow();
            if (activeWindow == null)
            {
                CloseWindow();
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
            activeWindow.Show(this, currentPlayer);
        }

        private WorkbenchWindow GetWindow()
        {
            if (activeWindow != null)
                return activeWindow;

            if (UIManager.Instance != null)
            {
                activeWindow = UIManager.Instance.GetComponentInChildren<WorkbenchWindow>(true);
                if (activeWindow != null)
                    return activeWindow;
            }

            activeWindow = FindFirstObjectByType<WorkbenchWindow>(FindObjectsInactive.Include);
            if (activeWindow != null)
                return activeWindow;

            GameObject prefabObject = Resources.Load<GameObject>(WorkbenchWindowResourcePath);
            WorkbenchWindow prefab = prefabObject != null
                ? prefabObject.GetComponent<WorkbenchWindow>()
                : null;
            if (prefab != null)
            {
                Transform parent = UIManager.Instance != null
                    ? UIManager.Instance.UiRoot
                    : null;

                activeWindow = Instantiate(prefab, parent);
                return activeWindow;
            }

            return WorkbenchWindow.CreateRuntime();
        }

        private void RefreshAvailability(bool force)
        {
            bool available = CanUseWorkshop();
            if (!force && available == lastAvailability) return;

            lastAvailability = available;
            if (interactionTrigger != null)
                interactionTrigger.enabled = available;

            if (!available)
            {
                PlayerInteraction.Unregister(this);
                CloseWindow();
            }
        }

        private bool CanUseWorkshop()
        {
            if (requiredBuildSite == null) return true;
            if (requiredBuildSite.IsBuilt) return true;

            return BuildingManager.Instance != null
                && BuildingManager.Instance.IsSiteBuilt(requiredBuildSite.SiteId);
        }
    }
}
