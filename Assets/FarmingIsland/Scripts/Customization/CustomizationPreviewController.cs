using Cinemachine;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public class CustomizationPreviewController : MonoBehaviour
    {
        [Header("Camera")]
        [SerializeField] private CinemachineVirtualCamera virtualCamera;
        [SerializeField] private Transform previewCameraPoint;

        [Tooltip("Legacy field. If Virtual Camera is empty, the script will try to get CinemachineVirtualCamera from this object.")]
        [SerializeField] private GameObject previewCameraObject;

        [Header("Player")]
        [SerializeField] private Transform previewPlayerPoint;
        [SerializeField] private Transform facingTarget;
        [SerializeField] private PlayerController fallbackPlayer;
        [SerializeField] private bool restorePlayerPositionOnClose;
        [SerializeField] private bool facePlayerToCamera = true;
        [SerializeField] private bool restorePlayerRotationOnClose = true;
        [SerializeField] private float facingYawOffset;

        private PlayerController activePlayer;
        private Vector3 previousCameraPosition;
        private Quaternion previousCameraRotation;
        private Vector3 previousPlayerPosition;
        private Quaternion previousPlayerRotation;
        private bool previousCameraActive;
        private bool hasCameraState;
        private bool hasPreviousPlayerPosition;
        private bool hasPreviousPlayerRotation;

        public void Begin(PlayerController player)
        {
            End();

            activePlayer = player != null ? player : fallbackPlayer;
            StorePlayerState();
            MovePlayerToPreviewPoint();
            ActivatePreviewCamera();
            FacePlayerToPreviewTarget();
        }

        public void End()
        {
            RestorePreviewCamera();
            RestorePlayerState();

            activePlayer = null;
            hasCameraState = false;
            hasPreviousPlayerPosition = false;
            hasPreviousPlayerRotation = false;
        }

        private void StorePlayerState()
        {
            if (activePlayer == null) return;

            if (restorePlayerPositionOnClose)
            {
                previousPlayerPosition = activePlayer.transform.position;
                hasPreviousPlayerPosition = true;
            }

            if (restorePlayerRotationOnClose)
            {
                previousPlayerRotation = activePlayer.transform.rotation;
                hasPreviousPlayerRotation = true;
            }
        }

        private void MovePlayerToPreviewPoint()
        {
            if (activePlayer == null || previewPlayerPoint == null) return;

            SetPlayerPosition(previewPlayerPoint.position);
        }

        private void ActivatePreviewCamera()
        {
            CinemachineVirtualCamera previewCamera = ResolveVirtualCamera();
            if (previewCamera == null)
            {
                Debug.LogWarning($"{nameof(CustomizationPreviewController)} needs a preview virtual camera.", this);
                return;
            }

            Transform cameraTransform = previewCamera.transform;
            previousCameraPosition = cameraTransform.position;
            previousCameraRotation = cameraTransform.rotation;
            previousCameraActive = previewCamera.gameObject.activeSelf;
            hasCameraState = true;

            if (previewCameraPoint != null)
                cameraTransform.SetPositionAndRotation(previewCameraPoint.position, previewCameraPoint.rotation);

            previewCamera.gameObject.SetActive(true);
        }

        private CinemachineVirtualCamera ResolveVirtualCamera()
        {
            if (virtualCamera != null) return virtualCamera;

            if (previewCameraObject != null)
                virtualCamera = previewCameraObject.GetComponent<CinemachineVirtualCamera>();

            return virtualCamera;
        }

        private void RestorePreviewCamera()
        {
            CinemachineVirtualCamera previewCamera = ResolveVirtualCamera();
            if (!hasCameraState || previewCamera == null) return;

            previewCamera.transform.SetPositionAndRotation(previousCameraPosition, previousCameraRotation);
            previewCamera.gameObject.SetActive(previousCameraActive);
        }

        private void FacePlayerToPreviewTarget()
        {
            if (!facePlayerToCamera || activePlayer == null) return;

            Transform target = facingTarget;

            if (target == null && previewCameraPoint != null)
                target = previewCameraPoint;

            CinemachineVirtualCamera previewCamera = ResolveVirtualCamera();
            if (target == null && previewCamera != null)
                target = previewCamera.transform;

            if (target == null)
            {
                Debug.LogWarning($"{nameof(CustomizationPreviewController)} needs a facing target or preview camera to rotate the player.", this);
                return;
            }

            Vector3 direction = target.position - activePlayer.transform.position;
            direction.y = 0f;

            if (direction.sqrMagnitude <= 0.0001f) return;

            Quaternion lookRotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
            activePlayer.transform.rotation = lookRotation * Quaternion.Euler(0f, facingYawOffset, 0f);
        }

        private void RestorePlayerState()
        {
            if (activePlayer == null) return;

            if (hasPreviousPlayerPosition)
                SetPlayerPosition(previousPlayerPosition);

            if (hasPreviousPlayerRotation)
                activePlayer.transform.rotation = previousPlayerRotation;
        }

        private void SetPlayerPosition(Vector3 position)
        {
            CharacterController controller = activePlayer.GetComponent<CharacterController>();
            bool controllerWasEnabled = controller != null && controller.enabled;

            if (controllerWasEnabled)
                controller.enabled = false;

            activePlayer.transform.position = position;

            if (controllerWasEnabled)
                controller.enabled = true;
        }
    }
}
