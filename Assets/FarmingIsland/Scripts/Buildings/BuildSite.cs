using System.Collections;
using TMPro;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public class BuildSite : MonoBehaviour
    {
        [Header("Identity")]
        [SerializeField] private string siteId;
        [SerializeField] private string displayName;
        [SerializeField] private LocalizedString localizedDisplayName;
        [SerializeField] private string requiredBlueprintId;

        [Header("Cost")]
        [SerializeField] private ItemData woodItem;
        [SerializeField] private ItemData stoneItem;
        [SerializeField, Min(0)] private int woodCost;
        [SerializeField, Min(0)] private int stoneCost;

        [Header("Build")]
        [SerializeField] private float maxBuildTime = 5f;
        [SerializeField] private GameObject previewRoot;
        [SerializeField] private GameObject builtRoot;
        [SerializeField] private ParticleSystem buildCompleteParticlePrefab;

        [Header("UI")]
        [SerializeField] private TMP_Text infoText;
        [SerializeField] private string missingBlueprintText = "\u041d\u0443\u0436\u0435\u043d \u0447\u0435\u0440\u0442\u0435\u0436";

        private Collider trigger;
        private PlayerController currentPlayer;
        private BuildingSiteProgressData progress;
        private bool isBuilt;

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
            LoadProgress();
            ApplyBuiltState(isBuilt);
            RefreshDisplay();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (isBuilt || !other.CompareTag("Player")) return;

            currentPlayer = other.GetComponent<PlayerController>();
            if (currentPlayer == null) return;

            RefreshDisplay();

            if (!HasBlueprint())
            {
                if (UIManager.Instance != null)
                    UIManager.Instance.ShowMissingBlueprintMessage();

                return;
            }

            StartCoroutine(BeginBuild());
        }

        private void OnTriggerExit(Collider other)
        {
            if (!other.CompareTag("Player")) return;

            StopAllCoroutines();
            currentPlayer = null;
            RefreshDisplay();
        }

        private void LoadProgress()
        {
            if (BuildingManager.Instance == null)
            {
                Debug.LogWarning("BuildingManager is missing in the scene.");
                return;
            }

            progress = BuildingManager.Instance.GetSiteProgress(siteId, woodCost, stoneCost);
            isBuilt = progress != null && (progress.IsBuilt || BuildingManager.Instance.IsSiteBuilt(siteId));

            if (isBuilt && progress != null)
            {
                progress.IsBuilt = true;
                progress.RemainingWood = 0;
                progress.RemainingStone = 0;
            }
        }

        private IEnumerator BeginBuild()
        {
            if (progress == null || currentPlayer == null) yield break;

            Inventory inventory = currentPlayer.Inventory;
            if (inventory == null) yield break;

            float buildDuration = Mathf.Max(0.05f, maxBuildTime);
            float elapsedTime = 0f;
            float initialPitch = 1f;
            float finalPitch = 3f;

            while (HasRemainingCost() && elapsedTime < buildDuration)
            {
                int remainingCost = progress.RemainingWood + progress.RemainingStone;
                float timeRatio = Mathf.Clamp01(elapsedTime / buildDuration);
                int targetDeduction = Mathf.Max(1, Mathf.RoundToInt((remainingCost * (1 - timeRatio)) / Mathf.Max(0.01f, buildDuration - elapsedTime)));

                int actualDeduction = DeductResources(inventory, targetDeduction);
                if (actualDeduction <= 0)
                {
                    if (UIManager.Instance != null)
                        UIManager.Instance.ShowNotEnoughResourcesMessage();

                    yield break;
                }

                RefreshDisplay();

                if (AudioManager.Instance != null)
                {
                    float currentPitch = Mathf.Lerp(initialPitch, finalPitch, timeRatio);
                    AudioManager.Instance.PlaySFX(AudioID.Pop, pitch: currentPitch);
                }

                yield return new WaitForEndOfFrame();
                elapsedTime += Time.deltaTime;
            }

            if (HasRemainingCost())
                yield break;

            CompleteBuild();
        }

        private int DeductResources(Inventory inventory, int targetDeduction)
        {
            int deducted = 0;

            deducted += DeductResource(inventory, woodItem, ref progress.RemainingWood, targetDeduction - deducted);
            deducted += DeductResource(inventory, stoneItem, ref progress.RemainingStone, targetDeduction - deducted);

            return deducted;
        }

        private int DeductResource(Inventory inventory, ItemData item, ref int remainingAmount, int maxDeduction)
        {
            if (item == null || remainingAmount <= 0 || maxDeduction <= 0)
                return 0;

            int available = inventory.CountItem(item.ItemId);
            int amount = Mathf.Min(Mathf.Min(available, remainingAmount), maxDeduction);
            if (amount <= 0) return 0;

            inventory.SubtractItem(item.ItemId, amount);
            remainingAmount -= amount;
            return amount;
        }

        private void CompleteBuild()
        {
            isBuilt = true;

            if (BuildingManager.Instance != null)
                BuildingManager.Instance.MarkSiteBuilt(siteId);

            ApplyBuiltState(true);

            if (buildCompleteParticlePrefab != null)
                Instantiate(buildCompleteParticlePrefab, transform.position, Quaternion.identity);

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlaySFX(AudioID.Cash);
        }

        private void ApplyBuiltState(bool built)
        {
            if (previewRoot != null)
                previewRoot.SetActive(!built);

            if (builtRoot != null)
                builtRoot.SetActive(built);

            if (trigger != null)
                trigger.enabled = !built;

            if (infoText != null)
                infoText.gameObject.SetActive(!built);
        }

        private void RefreshDisplay()
        {
            if (infoText == null || isBuilt) return;

            if (!HasBlueprint())
            {
                infoText.text = LocalizationManager.Tr("ui.build.missing_blueprint", missingBlueprintText);
                return;
            }

            string title = localizedDisplayName.Get(string.IsNullOrEmpty(displayName) ? siteId : displayName);
            int ownedWood = currentPlayer != null && woodItem != null ? currentPlayer.Inventory.CountItem(woodItem.ItemId) : 0;
            int ownedStone = currentPlayer != null && stoneItem != null ? currentPlayer.Inventory.CountItem(stoneItem.ItemId) : 0;

            infoText.text =
                $"{title}\n" +
                $"{GetResourceName(woodItem)}: {ownedWood}/{GetRemainingWood()}\n" +
                $"{GetResourceName(stoneItem)}: {ownedStone}/{GetRemainingStone()}";
        }

        private bool HasBlueprint()
        {
            return BuildingManager.Instance != null &&
                   BuildingManager.Instance.IsBlueprintOwned(requiredBlueprintId);
        }

        private bool HasRemainingCost()
        {
            return GetRemainingWood() > 0 || GetRemainingStone() > 0;
        }

        private int GetRemainingWood()
        {
            return progress != null ? progress.RemainingWood : woodCost;
        }

        private int GetRemainingStone()
        {
            return progress != null ? progress.RemainingStone : stoneCost;
        }

        private string GetResourceName(ItemData item)
        {
            if (item == null || string.IsNullOrEmpty(item.ItemId))
                return LocalizationManager.Tr("ui.resource.generic", "\u0420\u0435\u0441\u0443\u0440\u0441");

            return item.DisplayName;
        }
    }
}
