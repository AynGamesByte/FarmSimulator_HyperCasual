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

        private Collider trigger;
        private PlayerController currentPlayer;
        private bool isBuilt;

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

        private void Start()
        {
            LoadState();
            ApplyBuiltState(isBuilt, playFeedback: false);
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

            BuildingManager.Instance.OpenBuildWindow(this, currentPlayer);
        }

        private void OnTriggerExit(Collider other)
        {
            if (!other.CompareTag("Player")) return;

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

        private void LoadState()
        {
            isBuilt = BuildingManager.Instance != null && BuildingManager.Instance.IsSiteBuilt(SiteId);
        }

        private void ApplyBuiltState(bool built, bool playFeedback)
        {
            isBuilt = built;

            if (previewRoot != null)
                previewRoot.SetActive(!built);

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
