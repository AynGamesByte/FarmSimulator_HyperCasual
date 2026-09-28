using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    [DefaultExecutionOrder(-100)]
    public class ThirdPersonCameraYawController : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField, Tooltip("Player transform followed by this camera target.")]
        private Transform target;

        [SerializeField, Tooltip("World-space offset from the player, usually around chest/head height.")]
        private Vector3 targetOffset = new Vector3(0f, 1.6f, 0f);

        [Header("Rotation")]
        [SerializeField] private float yaw;
        [SerializeField] private float pitch = -15f;
        [SerializeField] private float minPitch = -80f;
        [SerializeField] private float maxPitch = 80f;

        [Header("Desktop Look")]
        [SerializeField] private bool rotateOnlyWhileRightMouseHeld = true;
        [SerializeField] private float mouseSensitivity = 0.12f;
        [SerializeField] private bool invertY;
        [SerializeField] private bool lockAndHideCursorWhileLooking = true;

        [Header("Mobile Look")]
        [SerializeField] private bool enableTouchLook = true;
        [SerializeField, Range(0.3f, 0.9f)]
        private float touchLookAreaStart = 0.5f;
        [SerializeField] private float touchSensitivity = 0.16f;

        private int activeTouchId = -1;
        private bool cursorLockedByLook;

        public float Yaw => yaw;
        public Quaternion YawRotation => Quaternion.Euler(0f, yaw, 0f);

        private void Awake()
        {
            if (target == null)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null) target = player.transform;
            }

            if (target != null && Mathf.Approximately(yaw, 0f))
                yaw = target.eulerAngles.y;

            if (target != null) ApplyPose();
        }

        private void LateUpdate()
        {
            if (target == null) return;

            ReadLookInput();

            ApplyPose();
        }

        private void ApplyPose()
        {
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
            transform.SetPositionAndRotation(
                target.position + targetOffset,
                Quaternion.Euler(pitch, yaw, 0f)
            );
        }

        private void OnDisable()
        {
            ReleaseCursorLock();
        }

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
            if (target != null)
                yaw = target.eulerAngles.y;
        }

        private void ReadLookInput()
        {
            if (GameplayInput.UsesMobileControls)
            {
                ReleaseCursorLock();
                if (enableTouchLook && MobileControlsUI.Instance != null)
                    ApplyLook(MobileControlsUI.Instance.LookDelta, touchSensitivity);
                return;
            }

            if (enableTouchLook && TryReadTouchLook(out Vector2 touchDelta))
            {
                ApplyLook(touchDelta, touchSensitivity);
                return;
            }

            bool canRotate = !rotateOnlyWhileRightMouseHeld || Input.GetMouseButton(1);
            UpdateCursorLock(canRotate);
            if (!canRotate) return;

            Vector2 mouseDelta = new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * 10f;
            ApplyLook(mouseDelta, mouseSensitivity);
        }

        private void UpdateCursorLock(bool shouldLock)
        {
            if (!lockAndHideCursorWhileLooking || !rotateOnlyWhileRightMouseHeld)
                return;

            if (shouldLock)
            {
                if (cursorLockedByLook) return;

                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
                cursorLockedByLook = true;
                return;
            }

            ReleaseCursorLock();
        }

        private void ReleaseCursorLock()
        {
            if (!cursorLockedByLook) return;

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            cursorLockedByLook = false;
        }

        private void ApplyLook(Vector2 delta, float sensitivity)
        {
            yaw += delta.x * sensitivity;

            float ySign = invertY ? 1f : -1f;
            pitch += delta.y * sensitivity * ySign;
        }

        private bool TryReadTouchLook(out Vector2 delta)
        {
            delta = Vector2.zero;

            if (Input.touchCount == 0)
            {
                activeTouchId = -1;
                return false;
            }

            if (activeTouchId == -1)
            {
                for (int i = 0; i < Input.touchCount; i++)
                {
                    Touch touch = Input.GetTouch(i);
                    if (touch.phase != TouchPhase.Began) continue;
                    if (touch.position.x < Screen.width * touchLookAreaStart) continue;

                    activeTouchId = touch.fingerId;
                    return false;
                }

                return false;
            }

            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                if (touch.fingerId != activeTouchId) continue;

                if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                {
                    activeTouchId = -1;
                    return false;
                }

                delta = touch.deltaPosition;
                return delta.sqrMagnitude > 0.0001f;
            }

            activeTouchId = -1;
            return false;
        }
    }
}
