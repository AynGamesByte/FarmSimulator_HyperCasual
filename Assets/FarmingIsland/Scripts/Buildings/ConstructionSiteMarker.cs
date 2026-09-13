using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    /// <summary>World-space construction preview. All visual parts live in the editable prefab.</summary>
    [DisallowMultipleComponent]
    public sealed class ConstructionSiteMarker : MonoBehaviour
    {
        public const string ResourcePath = "VFX/ConstructionSiteMarker";

        [Header("Prefab parts")]
        [Tooltip("Contains every renderer and particle system. The controller stays awake when this child is culled.")]
        [SerializeField] private GameObject visualRoot;
        [SerializeField] private ScaleVisibility appearance;
        [SerializeField] private Transform floatingRoot;
        [SerializeField] private Transform toolsRoot;
        [SerializeField] private Transform halo;
        [SerializeField] private Transform[] orbits = System.Array.Empty<Transform>();
        [SerializeField] private LineRenderer[] outline = System.Array.Empty<LineRenderer>();

        [Header("Distance visibility (world units)")]
        [SerializeField] private bool cullByDistance = true;
        [SerializeField, Min(1f)] private float showDistance = 30f;
        [SerializeField, Min(1f)] private float hideDistance = 34f;

        [Header("Motion")]
        [SerializeField, Min(0f)] private float bobHeight = 0.12f;
        [SerializeField, Min(0.1f)] private float bobPeriod = 3.2f;
        [SerializeField] private float orbitSpeed = 32f;

        [Header("Footprint")]
        [SerializeField, Min(0f)] private float footprintPadding = 0.18f;
        [SerializeField, Min(0f)] private float groundClearance = 0.055f;

        private Vector3 floatingOrigin;
        private Quaternion toolsRotation;
        private Quaternion[] orbitRotations;
        private float elapsed;
        private bool visualsVisible = true;
        private bool visibilityInitialized;
        private ParticleSystem[] particles;

        internal bool VisualsVisible => visualRoot != null ? visualRoot.activeSelf : visualsVisible;

        private void Awake()
        {
            floatingOrigin = floatingRoot != null ? floatingRoot.localPosition : Vector3.zero;
            toolsRotation = toolsRoot != null ? toolsRoot.localRotation : Quaternion.identity;
            orbitRotations = new Quaternion[orbits.Length];
            for (int i = 0; i < orbits.Length; i++)
                orbitRotations[i] = orbits[i] != null ? orbits[i].localRotation : Quaternion.identity;

            particles = GetComponentsInChildren<ParticleSystem>(true);
            if (appearance == null) appearance = GetComponent<ScaleVisibility>();
            if (appearance != null) appearance.VisibilitySettled += HandleVisibilitySettled;
            // Different sites should not all bob in lockstep.
            elapsed = Mathf.Repeat(transform.position.x * 0.37f + transform.position.z * 0.19f, 10f);
        }

        private void OnEnable()
        {
            visibilityInitialized = false;
            if (Application.isPlaying) ConstructionMarkerVisibility.Register(this);
        }

        private void OnDisable()
        {
            ConstructionMarkerVisibility.Unregister(this);
            if (appearance != null) appearance.SetVisible(false, true);
            visualsVisible = false;
            visibilityInitialized = false;
        }

        private void OnDestroy()
        {
            if (appearance != null) appearance.VisibilitySettled -= HandleVisibilitySettled;
        }

        private void HandleVisibilitySettled(bool visible)
        {
            if (visible || particles == null) return;
            foreach (var particle in particles)
                if (particle != null) particle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private void OnValidate()
        {
            hideDistance = Mathf.Max(showDistance, hideDistance);
        }

        internal void RefreshVisibility(Vector3? observerPosition)
        {
            bool visible = true;
            if (cullByDistance && observerPosition.HasValue)
            {
                Vector3 delta = transform.position - observerPosition.Value;
                delta.y = 0f; // Jumping, swimming and camera height must not switch a ground marker off.
                float distance = visibilityInitialized && visualsVisible ? Mathf.Max(showDistance, hideDistance) : showDistance;
                visible = delta.sqrMagnitude <= distance * distance;
            }

            // Old/custom prefabs without the visual container remain visible.
            if (visualRoot == null || visualRoot == gameObject) visible = true;
            bool initial = !visibilityInitialized;
            visibilityInitialized = true;
            if (visualsVisible == visible && !initial) return;
            visualsVisible = visible;
            if (!visible)
                foreach (var particle in particles)
                    if (particle != null) particle.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (appearance != null)
                appearance.SetVisible(visible, initial && !visible);
            else if (visualRoot != null)
                visualRoot.SetActive(visible);
            if (visible)
                foreach (var particle in particles)
                    if (particle != null && particle.gameObject.activeInHierarchy) particle.Play(true);
        }

        /// <summary>Bounds are in the build site's local space, independent of its animated scale.</summary>
        public void FitTo(Bounds footprint)
        {
            transform.localPosition = new Vector3(footprint.center.x, footprint.center.y, footprint.center.z);
            float x = Mathf.Max(1f, footprint.size.x * 0.5f + footprintPadding);
            float z = Mathf.Max(1f, footprint.size.z * 0.5f + footprintPadding);
            // Outline objects lie in their XY plane, rotated onto the ground in the prefab.
            var corners = new[] {
                new Vector3(-x, -z, 0), new Vector3(-x, z, 0),
                new Vector3(x, z, 0), new Vector3(x, -z, 0)
            };
            foreach (var line in outline)
            {
                if (line == null) continue;
                line.transform.localPosition = Vector3.up * groundClearance;
                line.positionCount = corners.Length;
                line.SetPositions(corners);
            }
        }

        // One shared scheduler invokes this only for nearby markers, after the gameplay camera updates.
        internal void Animate(Camera viewCamera, float deltaTime)
        {
            elapsed += deltaTime;
            if (floatingRoot != null)
                floatingRoot.localPosition = floatingOrigin + Vector3.up *
                    (Mathf.Sin(elapsed * Mathf.PI * 2f / Mathf.Max(0.1f, bobPeriod)) * bobHeight);
            if (toolsRoot != null && viewCamera != null)
                toolsRoot.rotation = viewCamera.transform.rotation * toolsRotation;

            for (int i = 0; i < orbits.Length; i++)
                if (orbits[i] != null)
                    orbits[i].localRotation = Quaternion.AngleAxis(
                        elapsed * orbitSpeed * (i % 2 == 0 ? 1f : -0.75f), Vector3.up) * orbitRotations[i];

            if (halo != null && viewCamera != null) halo.rotation = viewCamera.transform.rotation;
        }

        public static Bounds CalculateFootprint(Transform site, Transform buildingRoot)
        {
            Bounds bounds = new Bounds(Vector3.zero, new Vector3(3f, 0f, 3f));
            bool found = false;
            if (buildingRoot == null) return bounds;

            foreach (var renderer in buildingRoot.GetComponentsInChildren<Renderer>(true))
            {
                if (!renderer.enabled || (!(renderer is MeshRenderer) && !(renderer is SkinnedMeshRenderer)))
                    continue;
                bool visible = true;
                // BuiltRoot itself is deliberately inactive before construction.
                for (Transform t = renderer.transform; t != null && t != buildingRoot; t = t.parent)
                    if (!t.gameObject.activeSelf) { visible = false; break; }
                if (!visible) continue;

                // Accumulate local matrices: worldToLocal fails when an island/house is scaled to zero on unlock.
                Matrix4x4 matrix = Matrix4x4.identity;
                for (Transform t = renderer.transform; t != null && t != site; t = t.parent)
                    matrix = Matrix4x4.TRS(t.localPosition, t.localRotation, t.localScale) * matrix;
                Bounds local = renderer.localBounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = local.center + Vector3.Scale(local.extents,
                        new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    Vector3 point = matrix.MultiplyPoint3x4(corner);
                    if (!found) { bounds = new Bounds(point, Vector3.zero); found = true; }
                    else bounds.Encapsulate(point);
                }
            }
            // Ground is the site plane, even for models with foundations or submerged traps.
            bounds.center = new Vector3(bounds.center.x, 0f, bounds.center.z);
            bounds.size = new Vector3(bounds.size.x, 0f, bounds.size.z);
            return bounds;
        }
    }
}
