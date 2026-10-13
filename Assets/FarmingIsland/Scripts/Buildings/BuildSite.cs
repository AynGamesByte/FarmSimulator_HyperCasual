using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public class BuildSite : MonoBehaviour
    {
        [Header("Identity")]
        [SerializeField] private string siteId;
        [SerializeField] private BuildingData buildingData;

        [Header("Visuals")]
        [SerializeField] private GameObject previewRoot;
        [SerializeField] private GameObject builtRoot;
        [SerializeField] private ParticleSystem buildCompleteParticlePrefab;

        [Header("Construction marker")]
        [Tooltip("Optional override. Otherwise uses Resources/VFX/ConstructionSiteMarker.")]
        [SerializeField] private ConstructionSiteMarker constructionMarkerPrefab;
        [Tooltip("Zero = fit the future building. Set both dimensions to outline a custom pad.")]
        [SerializeField] private Vector2 markerFootprintOverride;
        [SerializeField] private Vector3 markerCenterOffset;

        [Header("Interaction")]
        [SerializeField] private string interactionLabelOverride;
        [SerializeField] private Transform interactionPoint;

        private Collider trigger;
        private PlayerController currentPlayer;
        private bool isBuilt;
        private ConstructionSiteMarker constructionMarker;

        public string SiteId => GetSiteId();
        public BuildingData BuildingData => buildingData;
        public bool IsBuilt => isBuilt;

        private void Awake()
        {
            trigger = GetComponent<Collider>();
            if (trigger != null)
            {
                trigger.isTrigger = true;
            }
            else
            {
                Debug.LogWarning($"{name} needs a Collider configured as trigger for BuildSite.");
            }
        }

        private void OnEnable()
        {
            StartCoroutine(RestoreStateWhenReady());
        }

        private System.Collections.IEnumerator RestoreStateWhenReady()
        {
            // Locked islands can be disabled during loading and enabled after purchase.
            // Restore on each enable, once the saved building state can be read.
            while (IslandManager.Instance == null || !IslandManager.Instance.IsGameDataLoaded
                || BuildingManager.Instance == null)
                yield return null;

            LoadState();
            ApplyBuiltState(isBuilt, playFeedback: false);
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            PlayerInteraction.Unregister(this);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (isBuilt || !other.CompareTag("Player")) return;

            currentPlayer = other.GetComponent<PlayerController>();
            if (currentPlayer == null) return;

            if (BuildingManager.Instance == null)
            {
                Debug.LogWarning("BuildingManager is missing in the scene.");
                return;
            }

            RegisterInteraction(currentPlayer);
        }

        private void OnTriggerExit(Collider other)
        {
            if (!other.CompareTag("Player")) return;

            PlayerInteraction.Unregister(this);
            if (BuildingManager.Instance != null)
                BuildingManager.Instance.CloseBuildWindow(this);

            currentPlayer = null;
        }

        public void TryBuild()
        {
            if (currentPlayer == null || BuildingManager.Instance == null) return;

            BuildingManager.Instance.TryBuild(this, currentPlayer);
        }

        public void ApplyBuiltState(bool built)
        {
            ApplyBuiltState(built, playFeedback: true);
        }

        public void HandleBuildWindowClosed()
        {
            currentPlayer = null;
            if (!isBuilt)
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
                    buildingData != null
                        ? buildingData.DisplayName
                        : LocalizationManager.Tr(
                            "ui.build.title",
                            "Постройка")),
                () =>
                {
                    currentPlayer = player;
                    if (BuildingManager.Instance != null)
                        BuildingManager.Instance.OpenBuildWindow(this, player);
                    else
                        PlayerInteraction.Resume(this);
                });
        }

        private void LoadState()
        {
            isBuilt = BuildingManager.Instance != null && BuildingManager.Instance.IsSiteBuilt(SiteId);
        }

        private void ApplyBuiltState(bool built, bool playFeedback)
        {
            isBuilt = built;

            if (built)
                PlayerInteraction.Unregister(this);

            if (!built && constructionMarker == null)
            {
                var prefab = constructionMarkerPrefab != null
                    ? constructionMarkerPrefab
                    : Resources.Load<ConstructionSiteMarker>(ConstructionSiteMarker.ResourcePath);
                if (prefab != null)
                {
                    constructionMarker = Instantiate(prefab, transform, false);
                    constructionMarker.name = "ConstructionSiteMarker";
                    Bounds footprint = ConstructionSiteMarker.CalculateFootprint(
                        transform, builtRoot != null ? builtRoot.transform : null);
                    if (markerFootprintOverride.x > 0f && markerFootprintOverride.y > 0f)
                        footprint.size = new Vector3(markerFootprintOverride.x, 0f, markerFootprintOverride.y);
                    footprint.center += markerCenterOffset;
                    constructionMarker.FitTo(footprint);
                }
            }

            if (constructionMarker != null)
                constructionMarker.gameObject.SetActive(!built);

            if (previewRoot != null)
                previewRoot.SetActive(!built && constructionMarker == null);

            if (builtRoot != null)
                builtRoot.SetActive(built);

            if (trigger != null)
                trigger.enabled = !built;

            if (built && playFeedback && buildCompleteParticlePrefab != null)
                Instantiate(buildCompleteParticlePrefab, transform.position, Quaternion.identity);
        }

        private string GetSiteId()
        {
            if (!string.IsNullOrWhiteSpace(siteId))
                return siteId;

            if (buildingData != null && !string.IsNullOrWhiteSpace(buildingData.BuildingId))
                return buildingData.BuildingId;

            return gameObject.name;
        }
    }
}
