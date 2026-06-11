using Cinemachine;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public class CustomizationPreviewController : MonoBehaviour
    {
        [Header("Camera")]
        [SerializeField] private CinemachineVirtualCamera virtualCamera;
        [SerializeField] private Transform previewCameraPoint;

        [Header("Player")]
        [SerializeField] private Transform previewPlayerPoint;
        [SerializeField] private Transform facingTarget;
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

            activePlayer = player;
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
            if (virtualCamera == null)
            {
                Debug.LogWarning($"{nameof(CustomizationPreviewController)} needs a preview virtual camera.", this);
                return;
            }

            Transform cameraTransform = virtualCamera.transform;
            previousCameraPosition = cameraTransform.position;
            previousCameraRotation = cameraTransform.rotation;
            previousCameraActive = virtualCamera.gameObject.activeSelf;
            hasCameraState = true;

            if (previewCameraPoint != null)
                cameraTransform.SetPositionAndRotation(previewCameraPoint.position, previewCameraPoint.rotation);

            virtualCamera.gameObject.SetActive(true);
        }

        private void RestorePreviewCamera()
        {
            if (!hasCameraState || virtualCamera == null) return;

            virtualCamera.transform.SetPositionAndRotation(previousCameraPosition, previousCameraRotation);
            virtualCamera.gameObject.SetActive(previousCameraActive);
        }

        private void FacePlayerToPreviewTarget()
        {
            if (!facePlayerToCamera || activePlayer == null) return;

            Transform target = facingTarget;

            if (target == null && previewCameraPoint != null)
                target = previewCameraPoint;

            if (target == null && virtualCamera != null)
                target = virtualCamera.transform;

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
