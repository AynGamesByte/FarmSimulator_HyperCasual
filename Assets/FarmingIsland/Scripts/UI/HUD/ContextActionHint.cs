using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    /// <summary>Shows the current primary action while the player can use it.</summary>
    public sealed class ContextActionHint : MonoBehaviour
    {
        [SerializeField] private RectTransform safeArea;
        [SerializeField] private ScaleVisibility hint;
        [SerializeField] private TMP_Text actionLabel;
        [SerializeField] private Image inputIcon;
        [SerializeField] private Sprite mouseLeftClickIcon;
        [SerializeField] private Sprite mobileTapIcon;

        [Header("Icon Pulse")]
        [SerializeField, Range(1f, 1.15f)] private float iconPulseScale = 1.06f;
        [SerializeField, Min(0.05f)] private float iconPulseHalfDuration = 0.55f;

        private PlayerController player;
        private ControlTutorialHints controlTutorialHints;
        private MobileControlsUI.ActionKind currentAction;
        private Vector2 previousScreenSize;
        private Rect previousSafeArea;
        private int completedActionMask;
        private bool actionAvailable;
        private bool dismissed;
        private bool shown;
        private Tween iconPulseTween;
        private Vector3 iconBaseScale;

        private void Awake()
        {
            iconBaseScale = inputIcon.rectTransform.localScale;
            hint.SetVisible(false, true);
        }

        private void OnEnable()
        {
            LocalizationManager.LanguageChanged += OnLanguageChanged;
            QuestEvents.OnPlayerProgress += OnPlayerProgress;
            ResourceNode.OnPlayerGatherHit += OnPlayerGatherHit;
            hint.VisibilitySettled += OnHintVisibilitySettled;
        }

        private void OnDisable()
        {
            LocalizationManager.LanguageChanged -= OnLanguageChanged;
            QuestEvents.OnPlayerProgress -= OnPlayerProgress;
            ResourceNode.OnPlayerGatherHit -= OnPlayerGatherHit;
            hint.VisibilitySettled -= OnHintVisibilitySettled;
            SetIconPulse(false);
            hint.SetVisible(false, true);
            controlTutorialHints?.SetActionHintVisible(false);
            shown = false;
            actionAvailable = false;
            dismissed = false;
        }

        private void Update()
        {
            if (controlTutorialHints == null)
            {
                gameObject.SetActive(false);
                return;
            }

            if (!controlTutorialHints.IsFirstEntrySession)
            {
                if (!controlTutorialHints.gameObject.activeSelf)
                    gameObject.SetActive(false);
                return;
            }

            if (player == null)
                player = FindFirstObjectByType<PlayerController>();

            if (!CanDisplay())
            {
                SetShown(false);
                return;
            }

            if (!player.TryGetActionIcon(out MobileControlsUI.ActionKind action))
            {
                actionAvailable = false;
                dismissed = false;
                SetShown(false);
                return;
            }

            if (!actionAvailable || currentAction != action)
            {
                actionAvailable = true;
                currentAction = action;
                if ((completedActionMask & (1 << (int)action)) == 0)
                    RefreshLabel();
            }

            dismissed = (completedActionMask & (1 << (int)action)) != 0;

            Sprite sprite = GameplayInput.UsesMobileControls
                ? mobileTapIcon
                : mouseLeftClickIcon;
            if (inputIcon.sprite != sprite)
                inputIcon.sprite = sprite;

            if (!dismissed)
                ApplySafeArea();
            SetShown(!dismissed);
        }

        internal void BindTutorial(ControlTutorialHints tutorial)
        {
            controlTutorialHints = tutorial;
        }

        private bool CanDisplay()
        {
            UIManager ui = UIManager.Instance;
            GamePushService service = GamePushService.Instance;
#if UNITY_WEBGL && !UNITY_EDITOR
            if (service == null || !service.IsReady)
                return false;
#endif
            return ui != null && ui.IsInitialized
                && !ui.IsScreenFaderActive
                && player != null && player.isActiveAndEnabled
                && player.IsControllable && Time.timeScale > 0f
                && Application.isFocused
                && (service == null || (!service.IsPausedByGamePush
                    && !service.HasBlockingGameplayUi));
        }

        private void SetShown(bool visible)
        {
            if (shown == visible) return;
            shown = visible;
            if (visible)
                controlTutorialHints?.SetActionHintVisible(true);
            hint.SetVisible(visible);
            SetIconPulse(visible);
        }

        private void OnHintVisibilitySettled(bool visible)
        {
            if (!visible)
                controlTutorialHints?.SetActionHintVisible(false);
        }

        private void OnPlayerProgress(QuestType type, int amount)
        {
            if (amount <= 0) return;

            switch (type)
            {
                case QuestType.PlantCrop:
                    CompleteAction(MobileControlsUI.ActionKind.Seed);
                    break;
                case QuestType.WaterCrop:
                    CompleteAction(MobileControlsUI.ActionKind.WateringCan);
                    break;
                case QuestType.HarvestCrop:
                    CompleteAction(MobileControlsUI.ActionKind.Scythe);
                    break;
            }
        }

        private void OnPlayerGatherHit(PlayerController actor, ToolType tool)
        {
            if (player == null)
                player = actor;
            if (actor != player) return;

            switch (tool)
            {
                case ToolType.Axe:
                    CompleteAction(MobileControlsUI.ActionKind.Axe);
                    break;
                case ToolType.Pickaxe:
                    CompleteAction(MobileControlsUI.ActionKind.Pickaxe);
                    break;
                case ToolType.Scythe:
                    CompleteAction(MobileControlsUI.ActionKind.Scythe);
                    break;
                case ToolType.WateringCan:
                    CompleteAction(MobileControlsUI.ActionKind.WateringCan);
                    break;
            }
        }

        private void CompleteAction(MobileControlsUI.ActionKind action)
        {
            completedActionMask |= 1 << (int)action;
        }

        private void SetIconPulse(bool visible)
        {
            RectTransform target = inputIcon.rectTransform;
            if (!visible)
            {
                iconPulseTween?.Kill();
                iconPulseTween = null;
                target.localScale = iconBaseScale;
                return;
            }

            if (iconPulseTween != null && iconPulseTween.IsActive())
                return;

            target.localScale = iconBaseScale;
            iconPulseTween = target
                .DOScale(iconBaseScale * iconPulseScale, iconPulseHalfDuration)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo)
                .SetUpdate(true);
        }

        private void RefreshLabel()
        {
            string key;
            switch (currentAction)
            {
                case MobileControlsUI.ActionKind.WateringCan:
                    key = "ui.action_hint.water";
                    break;
                case MobileControlsUI.ActionKind.Scythe:
                    key = "ui.action_hint.harvest";
                    break;
                case MobileControlsUI.ActionKind.Axe:
                    key = "ui.action_hint.chop";
                    break;
                case MobileControlsUI.ActionKind.Pickaxe:
                    key = "ui.action_hint.mine";
                    break;
                default:
                    key = "ui.action_hint.plant";
                    break;
            }

            actionLabel.text = LocalizationManager.Tr(key);
            LocalizationManager.ApplyCurrentFont(actionLabel);
        }

        private void OnLanguageChanged(GameLanguage _)
        {
            if (actionAvailable)
                RefreshLabel();
        }

        private void ApplySafeArea()
        {
            Vector2 screenSize = new Vector2(Screen.width, Screen.height);
            if (screenSize.x <= 0f || screenSize.y <= 0f) return;

            Rect area = Screen.safeArea;
            if (screenSize == previousScreenSize && area == previousSafeArea)
                return;

            previousScreenSize = screenSize;
            previousSafeArea = area;
            safeArea.anchorMin = new Vector2(area.xMin / screenSize.x,
                area.yMin / screenSize.y);
            safeArea.anchorMax = new Vector2(area.xMax / screenSize.x,
                area.yMax / screenSize.y);
        }
    }
}
