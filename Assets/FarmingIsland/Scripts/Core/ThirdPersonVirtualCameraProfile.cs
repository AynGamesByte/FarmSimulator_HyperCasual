using Cinemachine;
using UnityEngine;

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

        private void Awake()
        {
            Apply();
        }

        private void OnEnable()
        {
            Apply();
        }

        [ContextMenu("Apply Third Person Profile")]
        public void Apply()
        {
            CinemachineVirtualCamera vCam = GetComponent<CinemachineVirtualCamera>();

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

            vCam.DestroyCinemachineComponent<CinemachineFramingTransposer>();
            CinemachineTransposer transposer = vCam.GetCinemachineComponent<CinemachineTransposer>();
            if (transposer == null)
                transposer = vCam.AddCinemachineComponent<CinemachineTransposer>();

            transposer.m_BindingMode = CinemachineTransposer.BindingMode.LockToTargetNoRoll;
            transposer.m_FollowOffset = followOffset;
            transposer.m_XDamping = xDamping;
            transposer.m_YDamping = yDamping;
            transposer.m_ZDamping = zDamping;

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
    }
}
