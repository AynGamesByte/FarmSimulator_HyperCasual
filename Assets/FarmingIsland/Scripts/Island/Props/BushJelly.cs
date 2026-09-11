using DG.Tweening;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    [DisallowMultipleComponent]
    public sealed class BushJelly : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float duration = 0.65f;
        [SerializeField, Range(0f, 0.3f)] private float squash = 0.1f;
        [SerializeField, Range(0f, 25f)] private float bendDegrees = 9f;
        [SerializeField, Min(0.1f)] private float retriggerDelay = 0.45f;
        [Header("Contact Area")]
        [SerializeField, Range(0.1f, 1f), Tooltip("Horizontal fraction of the plant occupied by the contact area. Lower values require the player to walk closer to the centre.")]
        private float triggerRadiusScale = 0.65f;
        [SerializeField, Min(0f)] private float triggerPadding = 0f;

        private Transform visual;
        private Tween wobble;
        private float nextWobbleTime;

        private void Awake()
        {
            // Keep the placed root and trigger still. Only the visual child deforms.
            var renderers = GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return;
            Bounds bounds = new Bounds(transform.InverseTransformPoint(renderers[0].bounds.center), Vector3.zero);
            foreach (var renderer in renderers)
            {
                Bounds meshBounds = renderer.localBounds;
                for (int corner = 0; corner < 8; corner++)
                {
                    Vector3 point = meshBounds.center + Vector3.Scale(meshBounds.extents,
                        new Vector3((corner & 1) == 0 ? -1 : 1,
                            (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1));
                    bounds.Encapsulate(transform.InverseTransformPoint(renderer.transform.TransformPoint(point)));
                }
            }

            visual = new GameObject("JellyVisual").transform;
            visual.SetParent(transform, false);
            // The FBX variant can have its mesh on the root itself.
            var rootRenderer = GetComponent<MeshRenderer>();
            var rootMesh = GetComponent<MeshFilter>();
            if (rootRenderer != null && rootMesh != null)
            {
                visual.gameObject.AddComponent<MeshFilter>().sharedMesh = rootMesh.sharedMesh;
                var copy = visual.gameObject.AddComponent<MeshRenderer>();
                copy.sharedMaterials = rootRenderer.sharedMaterials;
                copy.shadowCastingMode = rootRenderer.shadowCastingMode;
                copy.receiveShadows = rootRenderer.receiveShadows;
                copy.lightProbeUsage = rootRenderer.lightProbeUsage;
                copy.reflectionProbeUsage = rootRenderer.reflectionProbeUsage;
                rootRenderer.enabled = false;
            }
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Transform child = transform.GetChild(i);
                if (child != visual) child.SetParent(visual, false);
            }

            Vector3 up = transform.InverseTransformDirection(Vector3.up);
            Vector3 verticalAxes = new Vector3(up.x * up.x, up.y * up.y, up.z * up.z);
            Vector3 areaScale = Vector3.one * triggerRadiusScale + verticalAxes * (1f - triggerRadiusScale);
            var contactTrigger = gameObject.AddComponent<BoxCollider>();
            contactTrigger.isTrigger = true;
            contactTrigger.center = bounds.center;
            contactTrigger.size = Vector3.Scale(bounds.size, areaScale) + Vector3.one * triggerPadding * 2f;
        }

        private void OnTriggerEnter(Collider other)
        {
            var player = other.GetComponentInParent<PlayerController>();
            if (player != null) Wobble(player);
        }

        private void OnTriggerStay(Collider other)
        {
            var player = other.GetComponentInParent<PlayerController>();
            if (player == null) return;
            var body = player.GetComponent<CharacterController>();
            if (body != null && Vector3.ProjectOnPlane(body.velocity, Vector3.up).sqrMagnitude > 0.02f)
                Wobble(player);
        }

        private void Wobble(PlayerController player)
        {
            if (visual == null || Time.time < nextWobbleTime) return;
            // The reduced trigger already defines contact. Requiring the player's centre
            // to enter it rejects the initial overlap, especially for narrow flowers.
            nextWobbleTime = Time.time + retriggerDelay;
            wobble?.Kill();
            RestoreVisual();
            Vector3 direction = Vector3.ProjectOnPlane(player.transform.forward, Vector3.up).normalized;
            Vector3 axis = transform.InverseTransformDirection(Vector3.Cross(Vector3.up, direction));
            // Imported bushes are rotated 90 degrees: squash along world up,
            // expressed in their local axes, rather than assuming local Y is up.
            Vector3 up = transform.InverseTransformDirection(Vector3.up);
            Vector3 compression = Vector3.one - 3f * new Vector3(up.x * up.x, up.y * up.y, up.z * up.z);
            wobble = DOVirtual.Float(0f, 1f, duration, t =>
            {
                float spring = Mathf.Sin(t * Mathf.PI * 4f) * (1f - t) * (1f - t);
                visual.localScale = Vector3.one + compression * (spring * squash);
                visual.localRotation = Quaternion.AngleAxis(spring * bendDegrees, axis);
            }).SetEase(Ease.Linear).OnComplete(RestoreVisual);
        }

        private void RestoreVisual()
        {
            if (visual == null) return;
            visual.localScale = Vector3.one;
            visual.localRotation = Quaternion.identity;
        }

        private void OnDisable()
        {
            wobble?.Kill();
            wobble = null;
            nextWobbleTime = 0f;
            RestoreVisual();
        }
    }
}
