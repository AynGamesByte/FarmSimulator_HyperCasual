using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    public sealed class PlayerInteraction : MonoBehaviour
    {
        private sealed class Entry
        {
            public UnityEngine.Object Owner;
            public PlayerController Player;
            public Transform InteractionPoint;
            public Func<string> LabelProvider;
            public Action Interaction;
            public bool Suspended;
        }

        [Header("Visual")]
        [SerializeField] private RectTransform promptRoot;
        [SerializeField] private CanvasGroup promptCanvasGroup;
        [SerializeField] private TMP_Text keyText;
        [SerializeField] private Image tapIcon;
        [SerializeField] private Button inputButton;
        [SerializeField] private RectTransform labelBackground;
        [SerializeField] private TMP_Text labelText;

        [Header("Position and animation")]
        [SerializeField, Min(0f)] private float playerVerticalOffset = 0.75f;
        [SerializeField, Min(0f)] private float showDuration = 0.24f;
        [SerializeField, Min(0f)] private float hideDuration = 0.14f;
        [SerializeField, Range(1f, 1.15f)] private float inputPulseScale = 1.06f;
        [SerializeField, Min(0.05f)] private float inputPulseHalfDuration = 0.55f;

        private static PlayerInteraction instance;

        private readonly Dictionary<int, Entry> entries =
            new Dictionary<int, Entry>();
        private readonly List<int> staleEntryIds = new List<int>();

        private RectTransform screenRoot;
        private PlayerController player;
        private Entry activeEntry;
        private Vector3 visibleScale = Vector3.one;
        private Vector3 inputBaseScale = Vector3.one;
        private Tween inputPulseTween;
        private int animationVersion;
        private bool visualShown;
        private bool attachedToUi;

        private static bool UsesTouchPrompt => GameplayInput.UsesMobileControls;

        public static string ResolveLabel(string customLabel, string fallback)
        {
            return string.IsNullOrWhiteSpace(customLabel)
                ? fallback
                : customLabel.Trim();
        }

        public static void Register(
            UnityEngine.Object owner,
            PlayerController targetPlayer,
            Transform interactionPoint,
            Func<string> labelProvider,
            Action interaction)
        {
            if (owner == null || targetPlayer == null || interaction == null)
                return;

            PlayerInteraction controller = Resolve(targetPlayer);
            if (controller == null)
            {
                Debug.LogWarning(
                    "PlayerInteraction prefab is missing on the player.",
                    targetPlayer);
                return;
            }

            int id = owner.GetInstanceID();
            if (!controller.entries.TryGetValue(id, out Entry entry))
            {
                entry = new Entry();
                controller.entries.Add(id, entry);
            }

            entry.Owner = owner;
            entry.Player = targetPlayer;
            entry.InteractionPoint = interactionPoint;
            entry.LabelProvider = labelProvider;
            entry.Interaction = interaction;
            controller.RefreshActiveEntry();
        }

        public static void Unregister(UnityEngine.Object owner)
        {
            if (instance == null || owner == null)
                return;

            instance.entries.Remove(owner.GetInstanceID());
            instance.RefreshActiveEntry();
        }

        public static void Resume(UnityEngine.Object owner)
        {
            if (instance == null || owner == null)
                return;

            if (instance.entries.TryGetValue(
                    owner.GetInstanceID(),
                    out Entry entry))
            {
                entry.Suspended = false;
                instance.RefreshActiveEntry();
            }
        }

        private static PlayerInteraction Resolve(PlayerController targetPlayer)
        {
            if (instance != null && instance.player == targetPlayer)
                return instance;

            PlayerInteraction controller = targetPlayer
                .GetComponentInChildren<PlayerInteraction>(true);
            if (controller != null)
                controller.BindPlayer(targetPlayer);

            return controller;
        }

        private void Awake()
        {
            screenRoot = transform as RectTransform;
            BindPlayer(GetComponentInParent<PlayerController>());

            if (promptRoot != null && promptRoot.localScale.sqrMagnitude > 0f)
                visibleScale = promptRoot.localScale;

            if (inputButton != null)
            {
                inputBaseScale = inputButton.transform.localScale;
                inputButton.onClick.AddListener(InvokeActiveInteraction);
            }

            RefreshPlatformVisual();
            HideVisual(immediate: true);
            TryAttachToUiRoot();
        }

        private void OnEnable()
        {
            LocalizationManager.LanguageChanged += HandleLanguageChanged;
        }

        private void OnDisable()
        {
            LocalizationManager.LanguageChanged -= HandleLanguageChanged;
            HideVisual(immediate: true);
        }

        private void OnDestroy()
        {
            if (inputButton != null)
                inputButton.onClick.RemoveListener(InvokeActiveInteraction);

            if (instance == this)
                instance = null;
        }

        private void Update()
        {
            if (player == null)
            {
                Destroy(gameObject);
                return;
            }

            if (!TryAttachToUiRoot())
                return;

            RefreshActiveEntry();
            RefreshPlatformVisual();
            if (activeEntry == null || !player.gameObject.activeInHierarchy)
            {
                HideVisual(immediate: false);
                return;
            }

            if (UpdatePromptPosition())
                ShowVisual();
            else
                HideVisual(immediate: false);

            if (!UsesTouchPrompt
                && visualShown
                && Input.GetKeyDown(KeyCode.E))
            {
                InvokeActiveInteraction();
            }
        }

        private void BindPlayer(PlayerController targetPlayer)
        {
            if (targetPlayer == null)
                return;

            player = targetPlayer;
            instance = this;
        }

        private bool TryAttachToUiRoot()
        {
            if (attachedToUi)
                return true;

            if (screenRoot == null
                || UIManager.Instance == null
                || UIManager.Instance.UiRoot == null)
            {
                return false;
            }

            screenRoot.SetParent(UIManager.Instance.UiRoot, false);
            screenRoot.anchorMin = Vector2.zero;
            screenRoot.anchorMax = Vector2.one;
            screenRoot.pivot = new Vector2(0.5f, 0.5f);
            screenRoot.offsetMin = Vector2.zero;
            screenRoot.offsetMax = Vector2.zero;
            screenRoot.localScale = Vector3.one;
            screenRoot.SetAsLastSibling();
            attachedToUi = true;
            return true;
        }

        private void RefreshActiveEntry()
        {
            if (WindowScaleAnimation.HasVisibleWindow)
            {
                activeEntry = null;
                HideVisual(immediate: true);
                return;
            }

            staleEntryIds.Clear();
            Entry nearest = null;
            float nearestSqrDistance = float.PositiveInfinity;

            foreach (KeyValuePair<int, Entry> pair in entries)
            {
                Entry entry = pair.Value;
                if (!IsEntryAlive(entry))
                {
                    staleEntryIds.Add(pair.Key);
                    continue;
                }

                if (entry.Suspended || !entry.Player.IsControllable)
                    continue;

                Vector3 targetPosition = GetInteractionWorldPosition(entry);
                float sqrDistance =
                    (entry.Player.transform.position - targetPosition)
                    .sqrMagnitude;
                if (sqrDistance >= nearestSqrDistance)
                    continue;

                nearestSqrDistance = sqrDistance;
                nearest = entry;
            }

            for (int i = 0; i < staleEntryIds.Count; i++)
                entries.Remove(staleEntryIds[i]);

            if (ReferenceEquals(activeEntry, nearest))
                return;

            activeEntry = nearest;
            if (activeEntry == null)
            {
                HideVisual(immediate: false);
                return;
            }

            RefreshPlatformVisual();
            RefreshLabel();
            visualShown = false;

            if (attachedToUi && UpdatePromptPosition())
                ShowVisual();
        }

        private static bool IsEntryAlive(Entry entry)
        {
            if (entry == null
                || entry.Owner == null
                || entry.Player == null
                || entry.Interaction == null)
            {
                return false;
            }

            if (entry.Owner is Behaviour behaviour)
                return behaviour.isActiveAndEnabled;

            if (entry.Owner is Component component)
                return component.gameObject.activeInHierarchy;

            return true;
        }

        private void InvokeActiveInteraction()
        {
            if (WindowScaleAnimation.HasVisibleWindow
                || activeEntry == null
                || activeEntry.Suspended)
                return;

            Entry invokedEntry = activeEntry;
            invokedEntry.Suspended = true;
            activeEntry = null;
            HideVisual(immediate: false);
            invokedEntry.Interaction?.Invoke();
        }

        private bool UpdatePromptPosition()
        {
            Camera worldCamera = Camera.main;
            if (worldCamera == null
                || screenRoot == null
                || promptRoot == null
                || player == null)
            {
                return false;
            }

            Vector3 screenPosition = worldCamera.WorldToScreenPoint(
                GetPlayerPromptWorldPosition());
            if (screenPosition.z <= 0f)
                return false;

            Canvas canvas = GetComponentInParent<Canvas>();
            Camera uiCamera = canvas != null
                && canvas.renderMode != RenderMode.ScreenSpaceOverlay
                    ? canvas.worldCamera
                    : null;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    screenRoot,
                    screenPosition,
                    uiCamera,
                    out Vector2 localPosition))
            {
                return false;
            }

            Rect bounds = screenRoot.rect;
            float width = Mathf.Abs(
                promptRoot.rect.width * visibleScale.x);
            float height = Mathf.Abs(
                promptRoot.rect.height * visibleScale.y);
            float leftExtent = width * promptRoot.pivot.x;
            float rightExtent = width * (1f - promptRoot.pivot.x);
            float bottomExtent = height * promptRoot.pivot.y;
            float topExtent = height * (1f - promptRoot.pivot.y);
            localPosition.x = Mathf.Clamp(
                localPosition.x,
                bounds.xMin + leftExtent,
                bounds.xMax - rightExtent);
            localPosition.y = Mathf.Clamp(
                localPosition.y,
                bounds.yMin + bottomExtent,
                bounds.yMax - topExtent);
            promptRoot.anchoredPosition = localPosition;
            return true;
        }

        private static Vector3 GetInteractionWorldPosition(Entry entry)
        {
            if (entry.InteractionPoint != null)
                return entry.InteractionPoint.position;

            if (entry.Owner is Component component)
            {
                Collider interactionCollider =
                    component.GetComponent<Collider>();
                if (interactionCollider != null)
                    return interactionCollider.bounds.center;

                return component.transform.position;
            }

            return entry.Player.transform.position;
        }

        private Vector3 GetPlayerPromptWorldPosition()
        {
            CharacterController characterController =
                player.GetComponent<CharacterController>();
            if (characterController != null)
            {
                Vector3 center = player.transform.TransformPoint(
                    characterController.center);
                float halfHeight = characterController.height
                    * 0.5f
                    * Mathf.Abs(player.transform.lossyScale.y);
                return center
                    + Vector3.up * (halfHeight + playerVerticalOffset);
            }

            Collider playerCollider = player.GetComponent<Collider>();
            if (playerCollider != null)
            {
                Bounds bounds = playerCollider.bounds;
                return new Vector3(
                    bounds.center.x,
                    bounds.max.y + playerVerticalOffset,
                    bounds.center.z);
            }

            return player.transform.position
                + Vector3.up * (2f + playerVerticalOffset);
        }

        private void RefreshPlatformVisual()
        {
            bool mobile = UsesTouchPrompt;
            if (keyText != null)
                keyText.gameObject.SetActive(!mobile);
            if (tapIcon != null)
                tapIcon.gameObject.SetActive(mobile);
        }

        private void RefreshLabel()
        {
            if (labelText == null
                || labelBackground == null
                || activeEntry == null)
            {
                return;
            }

            string label = activeEntry.LabelProvider != null
                ? activeEntry.LabelProvider.Invoke()
                : string.Empty;
            labelText.text = string.IsNullOrWhiteSpace(label)
                ? LocalizationManager.Tr(
                    "ui.interaction.use",
                    "Взаимодействовать")
                : label;
            LocalizationManager.ApplyCurrentFont(labelText);

            float preferredWidth = labelText.GetPreferredValues(
                labelText.text,
                330f,
                44f).x;
            labelBackground.SetSizeWithCurrentAnchors(
                RectTransform.Axis.Horizontal,
                Mathf.Clamp(preferredWidth + 38f, 150f, 350f));
        }

        private void HandleLanguageChanged(GameLanguage _)
        {
            RefreshLabel();
        }

        private void ShowVisual()
        {
            if (promptRoot == null
                || promptCanvasGroup == null
                || visualShown)
            {
                return;
            }

            visualShown = true;
            animationVersion++;
            screenRoot.SetAsLastSibling();
            promptRoot.gameObject.SetActive(true);
            StartInputPulse();
            promptRoot.DOKill();
            promptCanvasGroup.DOKill();
            promptRoot.localScale = Vector3.zero;
            promptCanvasGroup.alpha = 0f;
            promptRoot.DOScale(visibleScale, showDuration)
                .SetEase(Ease.OutBack)
                .SetUpdate(true);
            promptCanvasGroup.DOFade(1f, showDuration * 0.7f)
                .SetEase(Ease.OutQuad)
                .SetUpdate(true);
        }

        private void HideVisual(bool immediate)
        {
            if (promptRoot == null || promptCanvasGroup == null)
                return;

            if (!immediate && !visualShown)
                return;

            visualShown = false;
            int version = ++animationVersion;
            StopInputPulse();
            promptRoot.DOKill();
            promptCanvasGroup.DOKill();

            if (immediate || !promptRoot.gameObject.activeSelf)
            {
                promptRoot.localScale = Vector3.zero;
                promptCanvasGroup.alpha = 0f;
                promptRoot.gameObject.SetActive(false);
                return;
            }

            promptRoot.DOScale(Vector3.zero, hideDuration)
                .SetEase(Ease.InBack)
                .SetUpdate(true)
                .OnComplete(() =>
                {
                    if (animationVersion == version && promptRoot != null)
                        promptRoot.gameObject.SetActive(false);
                });
            promptCanvasGroup.DOFade(0f, hideDuration)
                .SetEase(Ease.InQuad)
                .SetUpdate(true);
        }

        private void StartInputPulse()
        {
            if (inputButton == null) return;

            StopInputPulse();
            inputPulseTween = inputButton.transform
                .DOScale(inputBaseScale * inputPulseScale, inputPulseHalfDuration)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo)
                .SetUpdate(true);
        }

        private void StopInputPulse()
        {
            inputPulseTween?.Kill();
            inputPulseTween = null;
            if (inputButton != null)
                inputButton.transform.localScale = inputBaseScale;
        }
    }
}
