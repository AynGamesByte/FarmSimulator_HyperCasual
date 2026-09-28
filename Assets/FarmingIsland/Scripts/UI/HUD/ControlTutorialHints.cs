using TMPro;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    /// <summary>One-shot, non-interactive control illustration for a new save.</summary>
    public sealed class ControlTutorialHints : MonoBehaviour
    {
        [Header("Authored UI")]
        [SerializeField] private RectTransform safeArea;
        [SerializeField] private GameObject mobileGroup;
        [SerializeField] private GameObject desktopGroup;
        [SerializeField] private ScaleVisibility mobileMovementBlock;
        [SerializeField] private ScaleVisibility mobileLookBlock;
        [SerializeField] private ScaleVisibility desktopMovementBlock;
        [SerializeField] private ScaleVisibility desktopLookBlock;
        [SerializeField] private ScaleVisibility desktopJumpBlock;
        [SerializeField] private TMP_Text mobileMovementLabel;
        [SerializeField] private TMP_Text mobileLookLabel;
        [SerializeField] private TMP_Text desktopMovementLabel;
        [SerializeField] private TMP_Text desktopLookLabel;
        [SerializeField] private TMP_Text desktopJumpLabel;
        [SerializeField] private RectTransform joystickThumb;
        [SerializeField] private RectTransform cameraIcon;
        [SerializeField] private RectTransform mouseIcon;
        [SerializeField] private RectTransform wKey;
        [SerializeField] private RectTransform aKey;
        [SerializeField] private RectTransform sKey;
        [SerializeField] private RectTransform dKey;
        [SerializeField] private RectTransform spaceKey;

        [Header("Show")]
        [SerializeField, Min(0f)] private float showDelay;
        [SerializeField, Min(0.1f)] private float visibleDuration = 9f;
        [SerializeField, Min(0f)] private float lookInputThreshold = 0.05f;

#if UNITY_EDITOR
        [Header("Editor Testing")]
        [SerializeField, Tooltip("Show on every Play run without changing the save.")]
        private bool simulateFirstEntryInEditor;
#endif

        [Header("Joystick")]
        [SerializeField, Min(0f)] private float thumbAmplitude = 52f;
        [SerializeField, Min(0.1f)] private float thumbPeriod = 1.5f;

        [Header("Look")]
        [SerializeField, Min(0f)] private float lookStartDelay = 0.35f;
        [SerializeField, Min(0f)] private float lookAmplitude = 65f;
        [SerializeField, Min(0.1f)] private float lookMoveDuration = 2f;
        [SerializeField, Min(0f)] private float lookPauseDuration = 0.45f;
        [SerializeField, Range(0.5f, 1f)] private float mouseHeldScale = 0.92f;

        [Header("Keys")]
        [SerializeField, Min(0.1f)] private float keyInterval = 0.55f;
        [SerializeField, Min(0.05f)] private float keyPressDuration = 0.25f;
        [SerializeField, Range(0.5f, 1f)] private float keyPressedScale = 0.82f;
        [SerializeField, Min(0.1f)] private float spaceInterval = 2.2f;
        [SerializeField, Min(0f)] private float spaceStartDelay = 0.8f;
        [SerializeField, Min(0.05f)] private float spacePressDuration = 0.3f;

        private IslandManager islandManager;
        private PlayerController player;
        private Vector2 thumbHome;
        private Vector2 cameraHome;
        private Vector2 mouseHome;
        private Vector3 mouseScale;
        private Vector3 wScale;
        private Vector3 aScale;
        private Vector3 sScale;
        private Vector3 dScale;
        private Vector3 spaceScale;
        private Vector2 previousScreenSize;
        private Rect previousSafeArea;
        private float delayElapsed;
        private float shownAtRealtime;
        private float visibleElapsed;
        private bool started;
        private bool movementUsed;
        private bool lookUsed;
        private bool jumpUsed;
        private bool actionHintVisible;

        internal bool IsFirstEntrySession => started || EditorPreviewEnabled;

        private bool EditorPreviewEnabled
        {
            get
            {
#if UNITY_EDITOR
                return simulateFirstEntryInEditor;
#else
                return false;
#endif
            }
        }

        private void Awake()
        {
            thumbHome = joystickThumb.anchoredPosition;
            cameraHome = cameraIcon.anchoredPosition;
            mouseHome = mouseIcon.anchoredPosition;
            mouseScale = mouseIcon.localScale;
            wScale = wKey.localScale;
            aScale = aKey.localScale;
            sScale = sKey.localScale;
            dScale = dKey.localScale;
            spaceScale = spaceKey.localScale;
            mobileGroup.SetActive(false);
            desktopGroup.SetActive(false);
        }

        private void OnEnable()
        {
            LocalizationManager.LanguageChanged += OnLanguageChanged;
            RefreshLabels();
        }

        private void OnDisable()
        {
            LocalizationManager.LanguageChanged -= OnLanguageChanged;
        }

        private void OnLanguageChanged(GameLanguage _)
        {
            RefreshLabels();
        }

        private void RefreshLabels()
        {
            string movement = LocalizationManager.Tr("ui.control_hints.movement");
            string look = LocalizationManager.Tr("ui.control_hints.look");
            mobileMovementLabel.text = movement;
            desktopMovementLabel.text = movement;
            mobileLookLabel.text = look;
            desktopLookLabel.text = look;
            desktopJumpLabel.text = LocalizationManager.Tr("ui.control_hints.jump");

            LocalizationManager.ApplyCurrentFont(mobileMovementLabel);
            LocalizationManager.ApplyCurrentFont(mobileLookLabel);
            LocalizationManager.ApplyCurrentFont(desktopMovementLabel);
            LocalizationManager.ApplyCurrentFont(desktopLookLabel);
            LocalizationManager.ApplyCurrentFont(desktopJumpLabel);
        }

        private void Update()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            // IslandManager reconciles its local save with GamePush on Ready.
            if (GamePushService.Instance == null || !GamePushService.Instance.IsReady)
                return;
#endif
            if (UIManager.Instance == null || !UIManager.Instance.IsInitialized)
                return;

            if (islandManager == null)
                islandManager = IslandManager.Instance;
            if (islandManager == null || !islandManager.IsGameDataLoaded)
                return;

            if (!started && !EditorPreviewEnabled
                && !islandManager.HasPendingControlHints)
            {
                gameObject.SetActive(false);
                return;
            }

            if (started)
            {
                visibleElapsed = Time.realtimeSinceStartup - shownAtRealtime;
                if (visibleElapsed >= visibleDuration)
                {
                    gameObject.SetActive(false);
                    return;
                }
            }

            if (player == null)
                player = FindFirstObjectByType<PlayerController>();

            if (!CanDisplay())
            {
                ShowGroups(false, false);
                return;
            }

            if (!started)
            {
                delayElapsed += Time.unscaledDeltaTime;
                if (delayElapsed < showDelay)
                    return;

                started = true;
                shownAtRealtime = Time.realtimeSinceStartup;
                if (!EditorPreviewEnabled)
                    islandManager.CompleteControlHints();
            }

            ApplySafeArea();
            bool mobile = GameplayInput.UsesMobileControls;
            ShowGroups(mobile, !mobile);
            DetectUsedControls(mobile);
            if (mobile ? movementUsed && lookUsed
                : movementUsed && lookUsed && jumpUsed)
            {
                gameObject.SetActive(false);
                return;
            }

            if (!lookUsed)
                AnimateLook(mobile);
            if (mobile)
            {
                if (!movementUsed) AnimateJoystick();
            }
            else
            {
                if (!movementUsed || !jumpUsed) AnimateKeys();
            }
        }

        private void DetectUsedControls(bool mobile)
        {
            if (!movementUsed)
            {
                if (mobile)
                {
                    float horizontal = SimpleInput.GetAxis("Horizontal");
                    float vertical = SimpleInput.GetAxis("Vertical");
                    movementUsed = horizontal * horizontal + vertical * vertical > 0.01f;
                }
                else
                {
                    movementUsed = Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.A)
                        || Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.D);
                }

                if (movementUsed)
                {
                    mobileMovementBlock.SetVisible(false, true);
                    desktopMovementBlock.SetVisible(false, true);
                }
            }

            if (!lookUsed)
            {
                Vector2 delta = Vector2.zero;
                if (mobile)
                {
                    MobileControlsUI controls = MobileControlsUI.Instance;
                    if (controls != null) delta = controls.LookDelta;
                }
                else if (Input.GetMouseButton(1))
                {
                    delta = new Vector2(Input.GetAxisRaw("Mouse X"),
                        Input.GetAxisRaw("Mouse Y"));
                }
                lookUsed = delta.sqrMagnitude > lookInputThreshold * lookInputThreshold;
                if (lookUsed)
                {
                    mobileLookBlock.SetVisible(false, true);
                    desktopLookBlock.SetVisible(false, true);
                }
            }

            if (!mobile && !jumpUsed && Input.GetKeyDown(KeyCode.Space))
            {
                jumpUsed = true;
                desktopJumpBlock.SetVisible(false, true);
            }
        }

        private bool CanDisplay()
        {
            GamePushService service = GamePushService.Instance;
            return player != null && player.isActiveAndEnabled
                && player.IsControllable && Time.timeScale > 0f
                && Application.isFocused
                && !UIManager.Instance.IsScreenFaderActive
                && (service == null || (!service.IsPausedByGamePush
                    && !service.HasBlockingGameplayUi));
        }

        internal void SetActionHintVisible(bool visible)
        {
            if (actionHintVisible == visible) return;
            actionHintVisible = visible;
            if (!started || lookUsed || !isActiveAndEnabled
                || Time.realtimeSinceStartup - shownAtRealtime >= visibleDuration)
                return;

            if (mobileGroup.activeSelf)
                mobileLookBlock.SetVisible(!visible, visible);
            if (desktopGroup.activeSelf)
                desktopLookBlock.SetVisible(!visible, visible);
        }

        private void ShowGroups(bool mobile, bool desktop)
        {
            if (mobileGroup.activeSelf != mobile)
            {
                mobileGroup.SetActive(mobile);
                if (mobile)
                {
                    if (!movementUsed) mobileMovementBlock.SetVisible(true);
                    if (!lookUsed && !actionHintVisible) mobileLookBlock.SetVisible(true);
                }
            }

            if (desktopGroup.activeSelf != desktop)
            {
                desktopGroup.SetActive(desktop);
                if (desktop)
                {
                    if (!movementUsed) desktopMovementBlock.SetVisible(true);
                    if (!lookUsed && !actionHintVisible) desktopLookBlock.SetVisible(true);
                    if (!jumpUsed) desktopJumpBlock.SetVisible(true);
                }
            }
        }

        private void ApplySafeArea()
        {
            Vector2 screenSize = new Vector2(Screen.width, Screen.height);
            if (screenSize.x <= 0f || screenSize.y <= 0f) return;
            Rect area = Screen.safeArea;
            if (screenSize == previousScreenSize && area == previousSafeArea) return;

            previousScreenSize = screenSize;
            previousSafeArea = area;
            safeArea.anchorMin = new Vector2(area.xMin / screenSize.x, area.yMin / screenSize.y);
            safeArea.anchorMax = new Vector2(area.xMax / screenSize.x, area.yMax / screenSize.y);
        }

        private void AnimateJoystick()
        {
            RectTransform baseRect = joystickThumb.parent as RectTransform;
            float maxTravel = baseRect != null
                ? Mathf.Max(0f, (baseRect.rect.height - joystickThumb.rect.height) * 0.5f)
                : 0f;
            float amplitude = Mathf.Min(thumbAmplitude, maxTravel);
            float cycle = visibleElapsed / Mathf.Max(0.1f, thumbPeriod);
            joystickThumb.anchoredPosition = thumbHome + Vector2.up
                * (Mathf.Sin(cycle * Mathf.PI * 2f) * amplitude);
        }

        private void AnimateLook(bool mobile)
        {
            float time = visibleElapsed - lookStartDelay;
            float moveTime = Mathf.Max(0.1f, lookMoveDuration);
            float cycle = Mathf.Repeat(Mathf.Max(0f, time),
                moveTime + Mathf.Max(0f, lookPauseDuration));
            bool held = time >= 0f && cycle < moveTime;
            float offset = held
                ? Mathf.Sin(cycle / moveTime * Mathf.PI * 2f) * lookAmplitude
                : 0f;

            if (mobile)
                cameraIcon.anchoredPosition = cameraHome + Vector2.right * offset;
            else
            {
                mouseIcon.anchoredPosition = mouseHome + Vector2.right * offset;
                mouseIcon.localScale = mouseScale * (held ? mouseHeldScale : 1f);
            }
        }

        private void AnimateKeys()
        {
            if (!movementUsed)
            {
                float interval = Mathf.Max(0.1f, keyInterval);
                float cycle = Mathf.Repeat(visibleElapsed, interval * 4f);
                int activeKey = Mathf.FloorToInt(cycle / interval);
                float pulse = PressPulse(cycle - activeKey * interval,
                    Mathf.Min(keyPressDuration, interval));
                SetKeyScale(wKey, wScale, activeKey == 0 ? pulse : 0f);
                SetKeyScale(aKey, aScale, activeKey == 1 ? pulse : 0f);
                SetKeyScale(sKey, sScale, activeKey == 2 ? pulse : 0f);
                SetKeyScale(dKey, dScale, activeKey == 3 ? pulse : 0f);
            }

            if (!jumpUsed)
            {
                float spaceTime = visibleElapsed - spaceStartDelay;
                float spaceCycle = Mathf.Max(0.1f, spaceInterval);
                float spacePulse = spaceTime >= 0f
                    ? PressPulse(Mathf.Repeat(spaceTime, spaceCycle),
                        Mathf.Min(spacePressDuration, spaceCycle))
                    : 0f;
                SetKeyScale(spaceKey, spaceScale, spacePulse);
            }
        }

        private static float PressPulse(float time, float duration)
        {
            return time < duration
                ? Mathf.Sin(time / Mathf.Max(0.05f, duration) * Mathf.PI)
                : 0f;
        }

        private void SetKeyScale(RectTransform key, Vector3 original, float pulse)
        {
            key.localScale = original * Mathf.Lerp(1f, keyPressedScale, pulse);
        }
    }
}
