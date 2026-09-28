using System.Collections.Generic;
using DG.Tweening;
using SimpleInputNamespace;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    // Sample before player/resource Update so all consumers see the same Down/Hold/Up.
    [DefaultExecutionOrder(-200)]
    public sealed class MobileControlsUI : MonoBehaviour, ICanvasRaycastFilter
    {
        public enum ActionKind { Axe, Pickaxe, Scythe, WateringCan, Seed }

        [Header("Prefab UI")]
        [SerializeField] private RectTransform safeArea;
        [SerializeField] private Image actionFace;
        [SerializeField] private Image jumpFace;
        [SerializeField] private Image actionIcon;
        [SerializeField] private Button zoomInButton;
        [SerializeField] private Button zoomOutButton;

        [Header("Action Pulse")]
        [SerializeField, Range(1f, 1.15f)] private float actionPulseScale = 1.045f;
        [SerializeField, Min(0.05f)] private float actionPulseHalfDuration = 0.42f;

        [Header("Action Sprites")]
        [SerializeField] private Sprite axeIcon;
        [SerializeField] private Sprite pickaxeIcon;
        [SerializeField] private Sprite scytheIcon;
        [SerializeField] private Sprite wateringCanIcon;
        [SerializeField] private Sprite seedIcon;

        internal static MobileControlsUI Instance { get; private set; }
        public bool ActionHeld { get; private set; }
        public bool ActionDown { get; private set; }
        public bool ActionUp { get; private set; }
        public bool JumpDown { get; private set; }
        public Vector2 LookDelta { get; private set; }

        private const int NoFinger = int.MinValue;
        private readonly List<RaycastResult> raycastResults = new List<RaycastResult>(16);
        private PointerEventData raycastPointer;
        private EventSystem raycastEventSystem;
        private PlayerController player;
        private Joystick joystick;
        private int actionFinger = NoFinger;
        private int lookFinger = NoFinger;
        private Rect previousSafeArea;
        private Vector2 previousScreenSize;
        private bool joystickConfigured;
        private bool hadControl;
        private bool pendingActionUp;
        private ThirdPersonVirtualCameraProfile cameraProfile;
        private Tween actionPulseTween;
        private Vector3 actionBaseScale;

        private void Awake()
        {
            actionBaseScale = actionFace.rectTransform.localScale;
            zoomInButton.onClick.AddListener(ZoomIn);
            zoomOutButton.onClick.AddListener(ZoomOut);
        }

        private bool CanAcceptInput => GameplayInput.UsesMobileControls
            && player != null && player.isActiveAndEnabled
            && joystick != null && joystick.isActiveAndEnabled
            && Time.timeScale > 0f && Application.isFocused
            && (GamePushService.Instance == null
                || (!GamePushService.Instance.IsPausedByGamePush
                    && !GamePushService.Instance.HasBlockingGameplayUi));

        internal bool CanUseControls => CanAcceptInput && player.IsControllable;
        internal bool CanUseJoystick => CanAcceptInput && (player.IsControllable || player.IsShakingTree);

        public static void Create(MobileControlsUI prefab, Transform parent, Joystick movementJoystick)
        {
            if (prefab == null)
            {
                Debug.LogWarning("Mobile controls prefab is not assigned in UIManager.");
                return;
            }
            MobileControlsUI view = Instantiate(prefab, parent, false);
            view.transform.SetAsFirstSibling();
            Instance = view;
            view.joystick = movementJoystick;
            view.safeArea.gameObject.SetActive(false);
        }

        private void Update()
        {
            ActionDown = JumpDown = false;
            ActionUp = pendingActionUp;
            pendingActionUp = false;
            LookDelta = Vector2.zero;
            if (player == null)
            {
                GameObject target = GameObject.FindGameObjectWithTag("Player");
                if (target != null) player = target.GetComponent<PlayerController>();
            }

            bool mobile = GameplayInput.UsesMobileControls;
            if (joystick != null && joystickConfigured != mobile)
            {
                joystick.ReleasePointer();
                joystick.ConfigureMobileMovementArea(mobile);
                if (mobile && joystick.DynamicMovementArea != null
                    && joystick.DynamicMovementArea.GetComponent<MobileJoystickArea>() == null)
                    joystick.DynamicMovementArea.gameObject.AddComponent<MobileJoystickArea>();
                joystickConfigured = mobile;
            }

            bool canControl = CanUseControls;
            safeArea.gameObject.SetActive(canControl);
            if (!canControl)
            {
                SetActionPulse(false);
                ReleaseTouches();
                if (hadControl) joystick.ReleasePointer();
                if (hadControl && !mobile && player != null) player.StopFarmAction();
                hadControl = false;
                return;
            }
            hadControl = true;
            ApplyLayout();

            bool available = player.TryGetActionIcon(out ActionKind context);
            actionFace.gameObject.SetActive(available);
            SetActionPulse(available);
            if (available)
            {
                Sprite sprite = GetActionSprite(context);
                if (sprite != null && actionIcon.sprite != sprite) actionIcon.sprite = sprite;
            }

            bool foundAction = false;
            bool foundLook = false;
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                bool ended = touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled;
                if (touch.phase == TouchPhase.Began)
                {
                    GameObject hit = GetTouchTarget(touch);
                    if (hit == actionFace.gameObject && available && actionFinger == NoFinger)
                    {
                        actionFinger = touch.fingerId;
                        ActionHeld = ActionDown = true;
                        // This finger keeps both commands even after dragging off the button.
                        lookFinger = touch.fingerId;
                    }
                    else if (hit == jumpFace.gameObject)
                    {
                        JumpDown = true;
                    }
                    else if (hit == null && touch.position.x >= Screen.width * 0.5f
                        && lookFinger == NoFinger)
                    {
                        lookFinger = touch.fingerId;
                        if (actionFinger == NoFinger)
                        {
                            actionFinger = touch.fingerId;
                            ActionHeld = ActionDown = true;
                        }
                    }
                }

                if (touch.fingerId == actionFinger)
                {
                    foundAction = true;
                    if (ended)
                    {
                        actionFinger = NoFinger;
                        ActionHeld = false;
                        ActionUp = true;
                    }
                }
                if (touch.fingerId == lookFinger)
                {
                    foundLook = true;
                    if (ended) lookFinger = NoFinger;
                    else if (touch.phase == TouchPhase.Moved)
                        // Match touch sensitivity across screen resolutions.
                        LookDelta = touch.deltaPosition * (1080f / Mathf.Max(1, Screen.height));
                }
            }

            if (!foundAction && actionFinger != NoFinger)
            {
                actionFinger = NoFinger;
                ActionHeld = false;
                ActionUp = true;
            }
            if (!foundLook) lookFinger = NoFinger;
        }

        private Sprite GetActionSprite(ActionKind context)
        {
            switch (context)
            {
                case ActionKind.Axe: return axeIcon;
                case ActionKind.Pickaxe: return pickaxeIcon;
                case ActionKind.Scythe: return scytheIcon;
                case ActionKind.WateringCan: return wateringCanIcon;
                default: return seedIcon;
            }
        }

        private void SetActionPulse(bool shouldPulse)
        {
            if (!shouldPulse)
            {
                if (actionPulseTween == null) return;

                actionPulseTween.Kill();
                actionPulseTween = null;
                actionFace.rectTransform.localScale = actionBaseScale;
                return;
            }

            if (actionPulseTween != null && actionPulseTween.IsActive())
                return;

            RectTransform target = actionFace.rectTransform;
            target.localScale = actionBaseScale;
            actionPulseTween = target
                .DOScale(actionBaseScale * actionPulseScale, actionPulseHalfDuration)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo)
                .SetUpdate(true);
        }

        private GameObject GetTouchTarget(Touch touch)
        {
            EventSystem events = EventSystem.current;
            if (events == null) return null;
            if (raycastPointer == null || raycastEventSystem != events)
            {
                raycastPointer = new PointerEventData(events);
                raycastEventSystem = events;
            }
            raycastPointer.Reset();
            raycastPointer.pointerId = touch.fingerId;
            raycastPointer.position = touch.position;
            raycastResults.Clear();
            events.RaycastAll(raycastPointer, raycastResults);
            // Only UI raycasts block camera look, not physics raycasters in the world.
            for (int i = 0; i < raycastResults.Count; i++)
                if (raycastResults[i].module is UnityEngine.UI.GraphicRaycaster)
                    return raycastResults[i].gameObject;
            return null;
        }

        private void ApplyLayout()
        {
            Vector2 size = new Vector2(Screen.width, Screen.height);
            if (size.x <= 0f || size.y <= 0f) return;
            if (previousSafeArea == Screen.safeArea && previousScreenSize == size) return;
            previousSafeArea = Screen.safeArea;
            previousScreenSize = size;
            safeArea.anchorMin = new Vector2(previousSafeArea.xMin / size.x, previousSafeArea.yMin / size.y);
            safeArea.anchorMax = new Vector2(previousSafeArea.xMax / size.x, previousSafeArea.yMax / size.y);
        }

        private void ZoomIn()
        {
            if (CanUseControls) GetCameraProfile()?.ZoomIn();
        }

        private void ZoomOut()
        {
            if (CanUseControls) GetCameraProfile()?.ZoomOut();
        }

        private ThirdPersonVirtualCameraProfile GetCameraProfile()
        {
            if (cameraProfile == null)
                cameraProfile = FindFirstObjectByType<ThirdPersonVirtualCameraProfile>();
            return cameraProfile;
        }

        public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera) => CanUseControls;

        private void ReleaseTouches()
        {
            ActionUp |= ActionHeld;
            ActionHeld = ActionDown = JumpDown = false;
            actionFinger = lookFinger = NoFinger;
            LookDelta = Vector2.zero;
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused)
            {
                pendingActionUp |= ActionHeld;
                ReleaseTouches();
                if (joystick != null && GameplayInput.UsesMobileControls) joystick.ReleasePointer();
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) OnApplicationFocus(false);
        }

        private void OnDisable()
        {
            SetActionPulse(false);
            pendingActionUp |= ActionHeld;
            ReleaseTouches();
            if (joystick != null && GameplayInput.UsesMobileControls) joystick.ReleasePointer();
            if (Instance == this) Instance = null;
        }

        private void OnDestroy()
        {
            zoomInButton.onClick.RemoveListener(ZoomIn);
            zoomOutButton.onClick.RemoveListener(ZoomOut);
        }

        private void OnEnable() { Instance = this; }
    }
}
