using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using DG.Tweening;

namespace CryingSnow.FarmingIsland
{
    /// <summary>
    /// Manages a farm, including soil tiles, planting, watering, and harvesting.
    /// </summary>
    public class Farm : MonoBehaviour, IProp, IQuestContentSource
    {
        [SerializeField, Range(2, 6)]
        [Tooltip("Length of the farm grid (number of tiles in the X direction)")]
        private int length = 6;

        [SerializeField, Range(2, 6)]
        [Tooltip("Width of the farm grid (number of tiles in the Z direction)")]
        private int width = 5;

        [SerializeField] private Soil soilPrefab;
        [SerializeField] private CropData cropData;

#if UNITY_EDITOR
        [SerializeField]
        [Tooltip("Toggle to draw farm tiles in the editor (for debugging)")]
        private bool drawFarmTiles = true;
#endif

        [Header("Plant Settings")]

        [Tooltip("Forward offset of the planting area, capped at half its radius to include soil under the farmer")]
        [SerializeField, Min(0f)] private float plantingDistance = 0.6f;

        [Tooltip("Base planting radius for the player before perks and for legacy farmers. Worker-house farmers use Worker House Config")]
        [SerializeField] private float plantingRadius = 1.2f;

        [Tooltip("Forward offset of the watering area, capped at half its radius to include soil under the farmer")]
        [SerializeField, Min(0f)] private float wateringDistance = 0.5f;

        [Tooltip("Watering radius for legacy farmers. The player uses Watering Can upgrades and worker-house farmers use Worker House Config")]
        [SerializeField] private float wateringRadius = 1f;

        [Tooltip("Forward offset of the harvesting area, capped at half its radius to include soil under the farmer")]
        [SerializeField, Min(0f)] private float harvestingDistance = 0.45f;

        [Tooltip("Harvest radius for legacy farmers. The player uses Scythe upgrades and worker-house farmers use Worker House Config")]
        [SerializeField] private float harvestingRadius = 0.9f;


        [Header("Soil Settings")]

        [Tooltip("Color for dry soil (first variant)")]
        [SerializeField] private Color soilDryColor1 = new Color(0.7725f, 0.5647f, 0.3176f, 1.0f);

        [Tooltip("Color for wet soil (first variant)")]
        [SerializeField] private Color soilWetColor1 = new Color(0.6031f, 0.4109f, 0.2737f, 1.0f);

        [Tooltip("Color for dry soil (second variant)")]
        [SerializeField] private Color soilDryColor2 = new Color(0.7300f, 0.5465f, 0.3285f, 1.0f);

        [Tooltip("Color for wet soil (second variant)")]
        [SerializeField] private Color soilWetColor2 = new Color(0.5600f, 0.3934f, 0.2744f, 1.0f);

        [Tooltip("Time duration for soil to remain wet")]
        [SerializeField] private float soilWetTime = 1f;

        [Tooltip("Time duration for soil to dry")]
        [SerializeField] private float soilDryTime = 0.5f;


        [Header("Growth Times")]

        [Tooltip("Time required for a sprout to grow")]
        [SerializeField] private float sproutGrowTime = 1f;

        [Tooltip("Time required for a plant to grow")]
        [SerializeField] private float plantGrowTime = 1f;

        [Tooltip("Time required for a crop to grow")]
        [SerializeField] private float cropGrowTime = 0.5f;

        #region Public Getters
        public CropData CropData => cropData;
        public int SoilCount => soils.Count;

        public int CountSoilsInState(Soil.State targetState)
        {
            int count = 0;
            for (int i = 0; i < soils.Count; i++)
                if (soils[i].GetSoilState() == targetState)
                    count++;
            return count;
        }

        public int CountPlantedSoils()
        {
            return SoilCount - CountSoilsInState(Soil.State.None);
        }

        public int CountWateredSoils()
        {
            int count = 0;
            for (int i = 0; i < soils.Count; i++)
            {
                Soil.State soilState = soils[i].GetSoilState();
                if (soilState == Soil.State.Ripe || soilState == Soil.State.Harvest || soilState == Soil.State.Dead)
                    count++;
            }
            return count;
        }
        public int GridLength => length;
        public int GridWidth => width;

        public float PlantingDistance => plantingDistance;
        public float PlantingRadius => plantingRadius;
        public float WateringDistance => wateringDistance;
        public float WateringRadius => wateringRadius;
        public float HarvestingDistance => harvestingDistance;
        public float HarvestingRadius => harvestingRadius;

        public Color SoilDryColor(int index) => (index == 0) ? soilDryColor1 : soilDryColor2;
        public Color SoilWetColor(int index) => (index == 0) ? soilWetColor1 : soilWetColor2;
        public float SoilWetTime => soilWetTime;
        public float SoilDryTime => soilDryTime;

        public float SproutGrowTime => sproutGrowTime;
        public float PlantGrowTime => plantGrowTime;
        public float CropGrowTime => cropGrowTime;

        public State GetState() => state;

        public bool IsReady => farmTrigger != null && farmTrigger.enabled;

        public Location Location => Location.Farm;
        #endregion

        public enum State { None, Planted, Grown }  // Different states the farm can be in
        private State state;  // Current state of the farm
        private bool restoringTutorialField;

        private BoxCollider farmTrigger;  // Collider for farm interaction

        private int soilLayer;  // Layer mask for soil

        private List<Soil> soils = new List<Soil>();  // List of soil tiles in the farm

        private Collider[] nearbySoilBuffer;

        private PlayerController player;  // Reference to the player or farmer interacting with the farm

        public void RestoreTutorialField(QuestType step, int completedCells)
        {
            if ((step != QuestType.PlantCrop && step != QuestType.WaterCrop &&
                 step != QuestType.HarvestCrop)
                || !IsReady || soils.Count == 0 || CountPlantedSoils() != 0)
                return;

            restoringTutorialField = true;
            state = step == QuestType.HarvestCrop ? State.Grown :
                step == QuestType.WaterCrop ? State.Planted : State.None;
            int count = Mathf.Clamp(completedCells, 0, soils.Count);
            for (int i = 0; i < soils.Count; i++)
            {
                Soil.State soilState = step == QuestType.PlantCrop
                    ? (i < count ? Soil.State.Sprout : Soil.State.None)
                    : step == QuestType.WaterCrop
                        ? (i < count ? Soil.State.Harvest : Soil.State.Sprout)
                        : (i < count ? Soil.State.None : Soil.State.Harvest);
                soils[i].RestoreTutorialState(soilState);
            }
            restoringTutorialField = false;
            UpdateFarmState();
            if (player != null && player.IsControllable)
                player.SetFarmContext(this);
        }

        void Awake()
        {
            // Initialize soil layer and create farm trigger and soil tiles
            soilLayer = 1 << LayerMask.NameToLayer("Soil");
            CreateTrigger();
            CreateSoils();
        }

        void CreateTrigger()
        {
            // Create and configure the collider for farm interaction
            farmTrigger = gameObject.AddComponent<BoxCollider>();
            farmTrigger.isTrigger = true;
            farmTrigger.size = new Vector3(length, 2f, width);
            farmTrigger.center = (farmTrigger.size / 2f);
            farmTrigger.enabled = false;
        }

        void CreateSoils()
        {
            FarmVisual farmVisual = GetComponent<FarmVisual>();
            // Create and initialize soil tiles in the farm grid
            for (int x = 0; x < length; x++)
            {
                for (int z = 0; z < width; z++)
                {
                    Vector3 position = new Vector3(x + 0.5f, 0f, z + 0.5f);
                    var soil = Instantiate(soilPrefab, transform);
                    soil.transform.localPosition = position;
                    soil.Initialize(this);
                    farmVisual?.Attach(soil, x, z, length, width);
                    soil.OnStateChanged += UpdateFarmState;
                    soils.Add(soil);
                    soil.gameObject.SetActive(false);
                }
            }

            nearbySoilBuffer = new Collider[soils.Count];
        }

        void IProp.Animate(bool instant, System.Action onFinished)
        {
            if (instant)
            {
                soils.ForEach(soil =>
                {
                    soil.gameObject.SetActive(true);
                    soil.DisableShadowCasting();
                });

                farmTrigger.enabled = true;
            }
            else
            {
                StartCoroutine(AnimateSoils());
            }
        }

        IEnumerator AnimateSoils()
        {
            // Animate soil tiles with a tweening effect
            foreach (var soil in soils)
            {
                soil.gameObject.SetActive(true);

                soil.transform.localScale = Vector3.zero;
                soil.transform.localPosition += Vector3.up * 2f;

                var sequence = DOTween.Sequence();
                float duration = 0.5f;
                sequence.Append(soil.transform.DOScale(Vector3.one, duration));
                sequence.Join(soil.transform.DOLocalMoveY(0f, duration));
                sequence.OnComplete(() => soil.DisableShadowCasting());

                yield return new WaitForSeconds(0.05f);
            }

            farmTrigger.enabled = true;
        }

        void UpdateFarmState()
        {
            if (restoringTutorialField) return;
            // Update the state of the farm based on the states of the soil tiles
            switch (state)
            {
                case State.None:
                    HandleStateTransition(
                        () => soils.All(soil => soil.GetSoilState() != Soil.State.None),
                        () => soils.All(soil => soil.GetSoilState() == Soil.State.Sprout),
                        State.Planted
                    );
                    break;

                case State.Planted:
                    HandleStateTransition(
                        () => soils.All(soil => soil.GetSoilState() != Soil.State.Sprout),
                        () => soils.All(soil => soil.GetSoilState() == Soil.State.Harvest),
                        State.Grown
                    );
                    break;

                case State.Grown:
                    HandleStateTransition(
                        () => soils.All(soil => soil.GetSoilState() != Soil.State.Harvest),
                        () => soils.All(soil => soil.GetSoilState() == Soil.State.None),
                        State.None
                    );
                    break;
            }
        }

        void HandleStateTransition(System.Func<bool> stopWorkingCondition, System.Func<bool> transitionCondition, State nextFarmState)
        {
            // Handle the transition between farm states.
            if (stopWorkingCondition())
            {
                player?.StopFarmAction();
            }

            if (transitionCondition())
            {
                state = nextFarmState;

                if (player != null && player.IsControllable)
                    player.SetFarmContext(this);
            }
        }

        void OnTriggerEnter(Collider other)
        {
            // Handle player entering the farm trigger zone
            if (other.CompareTag("Player"))
            {
                player = other.GetComponent<PlayerController>();

                player.SetFarmContext(this);

                UpdateFarmState();
            }
        }

        void OnTriggerExit(Collider other)
        {
            // Handle player exiting the farm trigger zone
            if (other.CompareTag("Player"))
            {
                player.ClearFarmContext(this);
                player = null;
            }
        }

        public void PlantSeeds(Transform farmer)
        {
            float workRadius = IsPlayer(farmer)
                ? plantingRadius * PerkEffects.GetMultiplier(
                    PerkEffectType.PlayerPlantingRadiusMultiplier)
                : plantingRadius;
            PlantSeeds(farmer, workRadius);
        }

        public void PlantSeeds(
            Transform farmer,
            float workRadius)
        {
            WorkOnNearbySoils(
                farmer,
                Soil.State.None,
                Soil.State.Seed,
                plantingDistance,
                Mathf.Max(0.1f, workRadius)
            );
        }

        public void WaterPlants(Transform farmer)
        {
            float workRadius = IsPlayer(farmer)
                ? ToolProgression.GetStats(ToolType.WateringCan).SafeRadius
                : wateringRadius;

            WaterPlants(farmer, workRadius);
        }

        public void WaterPlants(
            Transform farmer,
            float workRadius)
        {
            WorkOnNearbySoils(
                farmer,
                Soil.State.Sprout,
                Soil.State.Ripe,
                wateringDistance,
                Mathf.Max(0.1f, workRadius)
            );
        }

        public int HarvestPlants(Transform farmer)
        {
            float workRadius = IsPlayer(farmer)
                ? ToolProgression.GetStats(ToolType.Scythe).SafeRadius
                : harvestingRadius;

            return HarvestPlants(farmer, workRadius);
        }

        public int HarvestPlants(
            Transform farmer,
            float workRadius)
        {
            return WorkOnNearbySoils(
                farmer,
                Soil.State.Harvest,
                Soil.State.Dead,
                harvestingDistance,
                Mathf.Max(0.1f, workRadius)
            );
        }

        internal bool CanPerformAction(Transform farmer)
        {
            if (nearbySoilBuffer == null || nearbySoilBuffer.Length == 0) return false;
            Soil.State targetState;
            float distance;
            float radius;
            switch (state)
            {
                case State.Planted:
                    targetState = Soil.State.Sprout;
                    distance = wateringDistance;
                    radius = ToolProgression.GetStats(ToolType.WateringCan).SafeRadius;
                    break;
                case State.Grown:
                    if (cropData == null) return false;
                    Inventory inventory = farmer.GetComponent<Inventory>();
                    if (inventory != null && !inventory.CanAddItem(cropData.ItemId)) return false;
                    targetState = Soil.State.Harvest;
                    distance = harvestingDistance;
                    radius = ToolProgression.GetStats(ToolType.Scythe).SafeRadius;
                    break;
                default:
                    targetState = Soil.State.None;
                    distance = plantingDistance;
                    radius = plantingRadius * PerkEffects.GetMultiplier(
                        PerkEffectType.PlayerPlantingRadiusMultiplier);
                    break;
            }
            radius = Mathf.Max(0.1f, radius);
            int count = Physics.OverlapSphereNonAlloc(
                GetWorkCenter(farmer, distance, radius), radius,
                nearbySoilBuffer, soilLayer, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                Soil soil = nearbySoilBuffer[i].GetComponent<Soil>();
                if (soil != null && soil.GetSoilState() == targetState) return true;
            }
            return false;
        }

        private int WorkOnNearbySoils(Transform farmer, Soil.State currentState, Soil.State newState, float workDistance, float workRadius)
        {
            if (currentState == Soil.State.Harvest && !CanReceiveHarvestedCrop(farmer))
                return 0;

            // Work on nearby soil tiles based on their state and update their state
            Vector3 workPosition = GetWorkCenter(farmer, workDistance, workRadius);

            int nearbySoilCount = Physics.OverlapSphereNonAlloc(
                workPosition,
                workRadius,
                nearbySoilBuffer,
                soilLayer,
                QueryTriggerInteraction.Collide
            );

            int validSoils = 0;
            for (int i = 0; i < nearbySoilCount; i++)
            {
                var soil = nearbySoilBuffer[i].GetComponent<Soil>();
                if (soil.GetSoilState() == currentState)
                {
                    soil.SetSoilState(newState, farmer);
                    validSoils++;
                }
            }

            return validSoils;
        }

        private static Vector3 GetWorkCenter(Transform farmer, float distance, float radius)
        {
            return farmer.TransformPoint(Vector3.forward * Mathf.Clamp(distance, 0f, radius * 0.5f));
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (Application.isPlaying && player != null)
            {
                DrawWorkAreas(
                    player.transform,
                    plantingRadius * PerkEffects.GetMultiplier(PerkEffectType.PlayerPlantingRadiusMultiplier),
                    ToolProgression.GetStats(ToolType.WateringCan).SafeRadius,
                    ToolProgression.GetStats(ToolType.Scythe).SafeRadius);
                return;
            }

            Vector3 origin = transform.TransformPoint(new Vector3(length * 0.5f, 0f, width * 0.5f));
            DrawWorkAreas(origin, transform.forward, plantingRadius, wateringRadius, harvestingRadius);
        }

        internal void DrawWorkAreas(Transform farmer, float planting, float watering, float harvesting)
        {
            DrawWorkAreas(farmer.position, farmer.TransformVector(Vector3.forward), planting, watering, harvesting);
        }

        private void DrawWorkAreas(Vector3 origin, Vector3 forward, float planting, float watering, float harvesting)
        {
            Color previousColor = Gizmos.color;
            DrawWorkArea(origin, forward, plantingDistance, planting, Color.green);
            DrawWorkArea(origin, forward, wateringDistance, watering, Color.cyan);
            DrawWorkArea(origin, forward, harvestingDistance, harvesting, Color.yellow);
            Gizmos.color = previousColor;
            UnityEditor.Handles.Label(origin + Vector3.up * 2f, "Plant: green  Water: cyan  Harvest: yellow");
        }

        private static void DrawWorkArea(Vector3 origin, Vector3 forward, float distance, float radius, Color color)
        {
            radius = Mathf.Max(0.1f, radius);
            Gizmos.color = color;
            Gizmos.DrawWireSphere(origin + forward * Mathf.Clamp(distance, 0f, radius * 0.5f), radius);
        }
#endif

        private bool CanReceiveHarvestedCrop(Transform farmer)
        {
            var inventory = farmer.GetComponent<Inventory>();
            if (inventory == null) return true;
            if (inventory.CanAddItem(cropData.ItemId)) return true;

            if (farmer.CompareTag("Player") && UIManager.Instance != null)
                UIManager.Instance.ShowInventoryFullMessage();

            return false;
        }

        private bool IsPlayer(Transform farmer)
        {
            return farmer != null && farmer.CompareTag("Player");
        }

        public Vector3 GetTargetSoilPosition()
        {
            // Get a random position of a soil tile based on the current farm state
            Soil targetSoil = soils[Random.Range(0, soils.Count)];
            Vector3 defaultPos = targetSoil.transform.position;

            Soil.State targetSoilState;
            switch (state)
            {
                case State.None:
                    targetSoilState = Soil.State.None;
                    break;
                case State.Planted:
                    targetSoilState = Soil.State.Sprout;
                    break;
                case State.Grown:
                    targetSoilState = Soil.State.Harvest;
                    break;
                default:
                    targetSoilState = Soil.State.None;
                    break;
            }

            targetSoil = GetRandomSoilWithState(targetSoilState);

            return targetSoil != null ? targetSoil.transform.position : defaultPos;
        }

        private Soil GetRandomSoilWithState(Soil.State targetSoilState)
        {
            Soil selectedSoil = null;
            int matchingSoils = 0;

            foreach (var soil in soils)
            {
                if (soil.GetSoilState() != targetSoilState) continue;

                matchingSoils++;
                if (Random.Range(0, matchingSoils) == 0)
                    selectedSoil = soil;
            }

            return selectedSoil;
        }

        void OnDestroy()
        {
            // Unsubscribe from soil state change events
            soils.ForEach(soil => soil.OnStateChanged -= UpdateFarmState);
        }

        public bool TryCreateQuestStep(out QuestStep questStep)
        {
            questStep = QuestStep.CreateCollectItem(cropData, Mathf.Max(5, length), 150);
            return questStep != null;
        }

#if UNITY_EDITOR
        void OnDrawGizmos()
        {
            // Draw gizmos for farm tiles in the editor for debugging
            if (!drawFarmTiles) return;

            Gizmos.color = Color.yellow;

            for (int x = 0; x < length; x++)
            {
                for (int z = 0; z < width; z++)
                {
                    Vector3 position = transform.position + new Vector3(x + 0.5f, 0f, z + 0.5f);
                    Gizmos.DrawWireCube(position, new Vector3(1f, 0.2f, 1f));
                }
            }
        }
#endif
    }
}
