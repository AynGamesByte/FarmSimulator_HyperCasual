using Cinemachine;
using UnityEngine;
using UnityEngine.EventSystems;

namespace CryingSnow.FarmingIsland
{
    [RequireComponent(typeof(CinemachineVirtualCamera))]
    public class ThirdPersonVirtualCameraProfile : MonoBehaviour
    {
        [Header("Targets")]
        [SerializeField] private Transform followTarget;
        [SerializeField] private Transform lookAtTarget;

        [Header("Body")]
        [SerializeField] private Vector3 followOffset = new Vector3(0f, 4.5f, -6.5f);
        [SerializeField] private float xDamping;
        [SerializeField] private float yDamping;
        [SerializeField] private float zDamping;
        [SerializeField, Tooltip("Removes lateral camera swing while strafing with A/D.")]
        private bool preventStrafeSideSwing = true;

        [Header("Aim")]
        [SerializeField] private Vector3 trackedObjectOffset = new Vector3(0f, 0.2f, 0f);
        [SerializeField] private float screenX = 0.5f;
        [SerializeField] private float screenY = 0.52f;
        [SerializeField] private float horizontalDamping;
        [SerializeField] private float verticalDamping;
        [SerializeField] private float softZoneWidth;
        [SerializeField] private float softZoneHeight;

        [Header("Lens")]
        [SerializeField] private float fieldOfView = 58f;
        [SerializeField] private int priority = 5;

        [Header("Zoom")]
        [SerializeField] private bool enableMouseWheelZoom = true;
        [SerializeField, Min(0.1f)] private float minZoomDistance = 5f;
        [SerializeField, Min(0.1f)] private float maxZoomDistance = 10f;
        [SerializeField, Min(0.1f)] private float mouseWheelZoomSpeed = 1.2f;
        [SerializeField, Min(0.1f)] private float buttonZoomStep = 1f;
        [SerializeField, Min(0f)] private float zoomSmoothTime = 0.12f;

        private CinemachineVirtualCamera vCam;
        private CinemachineTransposer transposer;
        private Vector3 followOffsetDirection;
        private float zoomDistance;
        private float targetZoomDistance;
        private float zoomVelocity;

        private void Awake()
        {
            Apply();
        }

        private void OnEnable()
        {
            Apply();
        }

        private void Update()
        {
            ReadMouseWheelZoom();
            UpdateSmoothZoom();
        }

        private void ReadMouseWheelZoom()
        {
            if (!enableMouseWheelZoom) return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

            float scrollDelta = Input.mouseScrollDelta.y;
            if (Mathf.Abs(scrollDelta) <= 0.001f) return;

            AddZoomDistance(-scrollDelta * mouseWheelZoomSpeed);
        }

        public void ZoomIn()
        {
            AddZoomDistance(-buttonZoomStep);
        }

        public void ZoomOut()
        {
            AddZoomDistance(buttonZoomStep);
        }

        public void AddZoomDistance(float distanceDelta)
        {
            EnsureZoomInitialized();
            targetZoomDistance = Mathf.Clamp(targetZoomDistance + distanceDelta, minZoomDistance, maxZoomDistance);
        }

        [ContextMenu("Apply Third Person Profile")]
        public void Apply()
        {
            vCam = GetComponent<CinemachineVirtualCamera>();

            if (followTarget == null)
                followTarget = FindFirstObjectByType<ThirdPersonCameraYawController>()?.transform;

            if (lookAtTarget == null)
                lookAtTarget = followTarget;

            if (followTarget == null)
            {
                Debug.LogWarning($"{nameof(ThirdPersonVirtualCameraProfile)} on {name} has no follow target.", this);
                return;
            }

            vCam.m_Follow = followTarget;
            vCam.m_LookAt = lookAtTarget;
            vCam.m_Priority = priority;
            vCam.m_Lens.FieldOfView = fieldOfView;
            vCam.m_Lens.Dutch = 0f;

            vCam.DestroyCinemachineComponent<CinemachineFramingTransposer>();
            transposer = vCam.GetCinemachineComponent<CinemachineTransposer>();
            if (transposer == null)
                transposer = vCam.AddCinemachineComponent<CinemachineTransposer>();

            EnsureZoomInitialized();

            transposer.m_BindingMode = CinemachineTransposer.BindingMode.LockToTargetNoRoll;
            transposer.m_XDamping = preventStrafeSideSwing ? 0f : xDamping;
            transposer.m_YDamping = yDamping;
            transposer.m_ZDamping = zDamping;
            ApplyFollowOffset(GetZoomedFollowOffset());

            CinemachineComposer composer = vCam.GetCinemachineComponent<CinemachineComposer>();
            if (composer == null)
                composer = vCam.AddCinemachineComponent<CinemachineComposer>();

            composer.m_TrackedObjectOffset = trackedObjectOffset;
            composer.m_ScreenX = screenX;
            composer.m_ScreenY = screenY;
            composer.m_HorizontalDamping = horizontalDamping;
            composer.m_VerticalDamping = verticalDamping;
            composer.m_DeadZoneWidth = 0f;
            composer.m_DeadZoneHeight = 0f;
            composer.m_SoftZoneWidth = softZoneWidth;
            composer.m_SoftZoneHeight = softZoneHeight;
        }

        private void EnsureZoomInitialized()
        {
            float followDistance = followOffset.magnitude;
            if (followDistance <= 0.001f)
            {
                followOffsetDirection = Vector3.back;
                InitializeZoomDistance(Mathf.Clamp(maxZoomDistance, minZoomDistance, maxZoomDistance));
                return;
            }

            followOffsetDirection = followOffset / followDistance;

            if (zoomDistance <= 0.001f)
                InitializeZoomDistance(Mathf.Clamp(followDistance, minZoomDistance, maxZoomDistance));
            else if (targetZoomDistance <= 0.001f)
                targetZoomDistance = zoomDistance;
        }

        private void InitializeZoomDistance(float distance)
        {
            zoomDistance = distance;
            targetZoomDistance = distance;
            zoomVelocity = 0f;
        }

        private void UpdateSmoothZoom()
        {
            if (transposer == null) return;

            EnsureZoomInitialized();
            targetZoomDistance = Mathf.Clamp(targetZoomDistance, minZoomDistance, maxZoomDistance);

            if (Mathf.Abs(zoomDistance - targetZoomDistance) <= 0.001f)
            {
                zoomDistance = targetZoomDistance;
                zoomVelocity = 0f;
                ApplyFollowOffset(GetZoomedFollowOffset());
                return;
            }

            if (zoomSmoothTime <= 0.001f)
            {
                zoomDistance = targetZoomDistance;
                zoomVelocity = 0f;
            }
            else
            {
                zoomDistance = Mathf.SmoothDamp(zoomDistance, targetZoomDistance, ref zoomVelocity, zoomSmoothTime);
            }

            ApplyFollowOffset(GetZoomedFollowOffset());
        }

        private Vector3 GetZoomedFollowOffset()
        {
            return followOffsetDirection * zoomDistance;
        }

        private void ApplyFollowOffset(Vector3 offset)
        {
            if (transposer != null)
                transposer.m_FollowOffset = offset;
        }
    }
}
