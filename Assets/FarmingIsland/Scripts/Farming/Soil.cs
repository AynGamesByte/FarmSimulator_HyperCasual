using System.Collections;
using DG.Tweening;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    [RequireComponent(typeof(MeshRenderer))]
    public class Soil : MonoBehaviour
    {
        public event System.Action OnStateChanged;
        public enum State { None, Seed, Sprout, Ripe, Harvest, Dead }
        private State state;

        private MeshRenderer soilRenderer;
        private MaterialPropertyBlock propertyBlock;
        private Farm farm;
        private Color dryColor;
        private Color wetColor;
        private Color currentSoilColor;
        private FarmVisual farmVisual;
        private Renderer[] baseRenderers;
        private Renderer[] furrowRenderers;

        private Quaternion originalPlantRotation;

        private Transform farmer;

        private void Awake()
        {
            soilRenderer = GetComponent<MeshRenderer>();
            propertyBlock = new MaterialPropertyBlock();
            gameObject.layer = LayerMask.NameToLayer("Soil");
        }

        public void Initialize(Farm farm)
        {
            this.farm = farm;

            // An island can still have zero scale when its tiles initialize.
            // Use the farm's grid coordinates so unlock animation cannot flatten the checkerboard.
            int x = Mathf.FloorToInt(transform.localPosition.x);
            int z = Mathf.FloorToInt(transform.localPosition.z);

            // Calculate a grid index based on the sum of the X and Z coordinates.
            // Take the absolute value of the sum and then apply modulo 2 to create a checkerboard pattern.
            // The result will be either 0 or 1.
            int gridIndex = Mathf.Abs(x + z) % 2;

            // Retrieve the dry and wet soil colors based on the calculated grid index.
            // The index determines which color to use, creating a checkerboard effect.
            dryColor = farm.SoilDryColor(gridIndex);
            wetColor = farm.SoilWetColor(gridIndex);

            ApplySoilColor(dryColor);
        }

        public void DisableShadowCasting()
        {
            soilRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            SetVisualShadows(baseRenderers);
            SetVisualShadows(furrowRenderers);
        }

        internal void ConfigureVisuals(FarmVisual visual, Renderer[] basePieces, Renderer[] furrowPieces)
        {
            farmVisual = visual;
            baseRenderers = basePieces;
            furrowRenderers = furrowPieces;
            soilRenderer.enabled = visual == null;
            SetVisualShadows(baseRenderers);
            SetVisualShadows(furrowRenderers);
            ApplySoilColor(currentSoilColor);
        }

        private void SetVisualShadows(Renderer[] renderers)
        {
            if (renderers == null) return;
            foreach (Renderer renderer in renderers)
                if (renderer != null) renderer.shadowCastingMode = soilRenderer.shadowCastingMode;
        }

        void OnTriggerEnter(Collider other)
        {
            // Check if the collider belongs to a player or farmer and if the current state is Harvest.
            // This ensures that the following code only runs when an appropriate entity enters the trigger and the soil is in harvest mode.
            if ((other.CompareTag("Player") || other.CompareTag("Farmer")) && state == State.Harvest)
            {
                // Get the first child of the current soil transform, which is assumed to be the plant.
                var plant = transform.GetChild(0);

                // Calculate the direction vector from the other object to the plant's position.
                Vector3 direction = plant.position - other.transform.position;

                // Normalize the direction vector to have a magnitude of 1, making it a direction vector rather than a position vector.
                direction.Normalize();

                // Create a Quaternion that represents the rotation needed to look in the direction of the calculated vector.
                Quaternion targetRotation = Quaternion.LookRotation(direction);

                // Adjust the target rotation to add a slight tilt to make the effect more visually appealing.
                targetRotation *= Quaternion.Euler(20f, 0f, 0f);

                // Apply a smooth rotation animation to the plant to the target rotation over 1 second using DOTween.
                plant?.DORotateQuaternion(targetRotation, 1f);
            }
        }

        void OnTriggerExit(Collider other)
        {
            // Check if the collider belongs to a player or farmer and if the current state is Harvest.
            // This ensures that the following code only runs when an appropriate entity exits the trigger and the soil is in harvest mode.
            if ((other.CompareTag("Player") || other.CompareTag("Farmer")) && state == State.Harvest)
            {
                // Get the first child of the current transform, which is assumed to be the plant.
                var plant = transform.GetChild(0);

                // Apply a smooth rotation animation to the plant to return to its original rotation over 1 second using DOTween.
                plant?.DORotateQuaternion(originalPlantRotation, 1f);
            }
        }

        public State GetSoilState() => state;

        public void RestoreTutorialState(State restoredState)
        {
            state = restoredState;
            farmer = null;
            if (restoredState == State.Sprout)
            {
                GameObject sprout = Instantiate(farm.CropData.SproutPrefab, transform);
                sprout.transform.SetAsFirstSibling();
                sprout.transform.localScale = Vector3.one;
                ApplySoilColor(dryColor);
            }
            else if (restoredState == State.Harvest)
            {
                GameObject plant = Instantiate(farm.CropData.PlantPrefab, transform);
                plant.transform.SetAsFirstSibling();
                plant.transform.localScale = Vector3.one;
                originalPlantRotation = plant.transform.rotation;
                foreach (Transform crop in plant.transform)
                    crop.localScale = Vector3.one;
                ApplySoilColor(wetColor);
            }
            OnStateChanged?.Invoke();
        }

        public void SetSoilState(State state, Transform farmer)
        {
            this.state = state;
            OnStateChanged?.Invoke();

            this.farmer = farmer;

            if (state == State.Seed)
            {
                ReportPlayerQuestProgress(QuestType.PlantCrop);
                StartCoroutine(GrowSprout());
            }
            else if (state == State.Ripe)
            {
                ReportPlayerQuestProgress(QuestType.WaterCrop);
                StartCoroutine(GrowPlant());
            }
            else if (state == State.Dead)
            {
                StartCoroutine(HarvestPlant());
            }
        }

        IEnumerator GrowSprout()
        {
            // Get the time duration for the sprout to grow from the farm data.
            float growTime = farm.SproutGrowTime;

            // Instantiate a new sprout prefab at the position of this object (the soil).
            var sprout = Instantiate(farm.CropData.SproutPrefab, transform);
            sprout.transform.SetAsFirstSibling();

            // Set the initial scale of the sprout to zero (it starts invisible).
            sprout.transform.localScale = Vector3.zero;

            // Randomize the initial rotation of the sprout around the Y-axis.
            sprout.transform.rotation = Quaternion.Euler(Vector3.up * Random.Range(0, 360));

            // Wait for a short period before starting the scaling animation.
            yield return new WaitForSeconds(0.25f);

            // Animate the sprout's scale from zero to its final size (Vector3.one) over the specified grow time.
            yield return sprout.transform.DOScale(Vector3.one, growTime).WaitForCompletion();

            // Update the soil state to indicate that it now contains a sprout, and pass the farmer reference to use later.
            SetSoilState(State.Sprout, farmer);
        }

        IEnumerator GrowPlant()
        {
            float soilWetTime = farm.SoilWetTime;
            yield return AnimateSoilColor(wetColor, soilWetTime).WaitForCompletion();

            // Destroy the existing sprout (assumed to be the first child of this transform).
            Destroy(transform.GetChild(0).gameObject);

            // Get the time duration for the plant to grow from the farm data.
            float growTime = farm.PlantGrowTime;

            // Instantiate a new plant prefab at the position of this object (the soil).
            var plant = Instantiate(farm.CropData.PlantPrefab, transform);
            plant.transform.SetAsFirstSibling();

            // Set the initial scale of the plant to a smaller size.
            plant.transform.localScale = Vector3.one * 0.3f;

            // Randomize the initial rotation of the plant around the Y-axis and store the original rotation.
            plant.transform.rotation = Quaternion.Euler(Vector3.up * Random.Range(0, 360));
            originalPlantRotation = plant.transform.rotation;

            // Set the initial scale of all child transforms (crops) of the plant to zero.
            foreach (Transform crop in plant.transform)
            {
                crop.localScale = Vector3.zero;
            }

            // Animate the plant's scale from the initial size to full size over the specified grow time.
            yield return plant.transform.DOScale(Vector3.one, growTime).WaitForCompletion();

            // Animate each crop's scale from zero to full size over the crop grow time.
            foreach (Transform crop in plant.transform)
            {
                float time = farm.CropGrowTime;
                yield return crop.DOScale(Vector3.one, time).WaitForCompletion();
            }

            // Update the soil state to indicate that it is now ready for harvesting, and pass the farmer reference to use later.
            SetSoilState(State.Harvest, farmer);
        }

        IEnumerator HarvestPlant()
        {
            var targetInventory = farmer != null ? farmer.GetComponent<Inventory>() : null;

            if (targetInventory == null)
            {
                Debug.LogWarning($"Unable to harvest {name}: harvester has no Inventory.", this);
                SetSoilState(State.Harvest, farmer);
                yield break;
            }

            bool isPlayerHarvester = farmer.CompareTag("Player");
            int harvestAmount;

            if (isPlayerHarvester)
            {
                ToolStats scytheStats = ToolProgression.GetStats(ToolType.Scythe);
                harvestAmount = Random.Range(scytheStats.SafeMinYield, scytheStats.SafeMaxYield + 1);
            }
            else
            {
                Farmer farmWorker =
                    farmer.GetComponent<Farmer>();
                harvestAmount = farmWorker != null
                    ? farmWorker.RollHarvestAmount()
                    : Random.Range(2, 5);
            }

            if (isPlayerHarvester)
            {
                int addableYield = targetInventory.GetAddableAmount(farm.CropData.ItemId, harvestAmount);
                if (addableYield <= 0)
                {
                    UIManager.Instance.ShowInventoryFullMessage();
                    SetSoilState(State.Harvest, farmer);
                    yield break;
                }

                if (addableYield < harvestAmount)
                {
                    UIManager.Instance.ShowInventoryFullMessage();
                    harvestAmount = addableYield;
                }

                if (!targetInventory.AddItem(farm.CropData.ItemId, harvestAmount))
                {
                    SetSoilState(State.Harvest, farmer);
                    yield break;
                }
            }
            else if (!targetInventory.AddItem(farm.CropData.ItemId, harvestAmount))
            {
                SetSoilState(State.Harvest, farmer);
                yield break;
            }

            if (transform.childCount > 0)
            {
                Transform plant = transform.GetChild(0);
                DOTween.Kill(plant);
                Destroy(plant.gameObject);
            }

            AnimateSoilColor(dryColor, farm.SoilDryTime);
            SetSoilState(State.None, farmer);

            if (isPlayerHarvester)
            {
                QuestEvents.ReportPlayerAction(QuestType.HarvestCrop);
                QuestEvents.ReportPlayerItemProgress(
                    QuestType.CollectItem,
                    farm.CropData.ItemId,
                    harvestAmount);
                UIManager.Instance.ShowHarvestPopup(farm.CropData, harvestAmount, transform.position + Vector3.up * 1.5f);

                if (AudioManager.Instance != null)
                    AudioManager.Instance.PlaySFX(AudioID.Pop);

                yield break;
            }
        }

        private Tween AnimateSoilColor(Color targetColor, float duration)
        {
            return DOVirtual.Color(currentSoilColor, targetColor, duration, ApplySoilColor);
        }

        private void ApplySoilColor(Color color)
        {
            currentSoilColor = color;
            soilRenderer.GetPropertyBlock(propertyBlock);
            propertyBlock.SetColor("_Color", color);
            propertyBlock.SetColor("_BaseColor", color);
            soilRenderer.SetPropertyBlock(propertyBlock);
            if (farmVisual != null)
            {
                Vector3 dry = new Vector3(dryColor.r, dryColor.g, dryColor.b);
                Vector3 delta = new Vector3(wetColor.r, wetColor.g, wetColor.b) - dry;
                Vector3 current = new Vector3(color.r, color.g, color.b) - dry;
                float wetness = delta.sqrMagnitude > 0.000001f
                    ? Mathf.Clamp01(Vector3.Dot(current, delta) / delta.sqrMagnitude) : 0f;
                ApplyVisualColor(baseRenderers, farmVisual.BaseTint(color, wetness));
                ApplyVisualColor(furrowRenderers, farmVisual.FurrowTint(color, wetness));
            }
        }

        private void ApplyVisualColor(Renderer[] renderers, Color color)
        {
            if (renderers == null) return;
            foreach (Renderer renderer in renderers)
            {
                if (renderer == null) continue;
                renderer.GetPropertyBlock(propertyBlock);
                propertyBlock.SetColor("_Color", color);
                propertyBlock.SetColor("_BaseColor", color);
                renderer.SetPropertyBlock(propertyBlock);
            }
        }

        private void ReportPlayerQuestProgress(QuestType questType)
        {
            if (farmer != null && farmer.CompareTag("Player"))
                QuestEvents.ReportPlayerAction(questType);
        }
    }
}
