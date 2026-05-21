using UnityEngine;
using UnityEngine.Serialization;

namespace CryingSnow.FarmingIsland
{
    public class ThirdPersonMovementProvider : MonoBehaviour, IPlayerMovementProvider
    {
        [SerializeField, FormerlySerializedAs("cameraController"), Tooltip("Optional EscapeWave-style camera yaw source. If set, movement uses its yaw.")]
        private ThirdPersonCameraYawController cameraYawController;

        [SerializeField, Tooltip("Camera used to align movement. If empty, Camera.main is used.")]
        private Camera movementCamera;

        [SerializeField, Tooltip("Ignore vertical camera tilt so movement stays flat on the ground.")]
        private bool flattenCameraDirection = true;

        private Transform cameraTransform;

        private void Awake()
        {
            ResolveCamera();
            if (cameraYawController == null) cameraYawController = FindFirstObjectByType<ThirdPersonCameraYawController>();
        }

        public Vector3 GetMovement()
        {
            float horizontal = SimpleInput.GetAxis("Horizontal");
            float vertical = SimpleInput.GetAxis("Vertical");

            Vector3 input = new Vector3(horizontal, 0f, vertical);
            if (input.sqrMagnitude <= 0.0001f) return Vector3.zero;

            if (cameraYawController != null && cameraYawController.isActiveAndEnabled)
            {
                return Vector3.ClampMagnitude(cameraYawController.YawRotation * input, 1f);
            }

            ResolveCamera();
            if (cameraTransform == null) return Vector3.ClampMagnitude(input, 1f);
            Vector3 forward = cameraTransform.forward;
            Vector3 right = cameraTransform.right;

            if (flattenCameraDirection)
            {
                forward.y = 0f;
                right.y = 0f;
            }

            forward.Normalize();
            right.Normalize();

            Vector3 movement = forward * vertical + right * horizontal;
            movement.y = 0f;

            return Vector3.ClampMagnitude(movement, 1f);
        }

        private void ResolveCamera()
        {
            if (movementCamera == null) movementCamera = Camera.main;
            cameraTransform = movementCamera != null ? movementCamera.transform : null;
        }
    }
}
