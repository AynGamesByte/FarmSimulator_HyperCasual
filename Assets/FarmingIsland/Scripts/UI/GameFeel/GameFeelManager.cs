using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    public class GameFeelManager : MonoBehaviour
    {
        private sealed class FlyIconView
        {
            public RectTransform Rect;
            public CanvasGroup CanvasGroup;
            public Image Image;
            public Tween Animation;

            public bool IsPlaying =>
                Rect != null
                && Rect.gameObject.activeSelf
                && Animation != null
                && Animation.IsActive();

            public void Hide()
            {
                Animation?.Kill();
                Animation = null;

                if (Rect != null)
                    Rect.gameObject.SetActive(false);
            }
        }

        private const string ProfileResourcePath = "GameFeel/DefaultGameFeelProfile";

        private readonly List<HarvestPopupUI> worldPopups =
            new List<HarvestPopupUI>();
        private readonly List<FlyIconView> flyIcons =
            new List<FlyIconView>();
        private readonly Dictionary<int, Tween> targetPunches =
            new Dictionary<int, Tween>();

        private UIManager uiManager;
        private Canvas feedbackCanvas;
        private GameFeelProfile profile;

        public static GameFeelManager Instance { get; private set; }
        public GameFeelProfile Profile => profile;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
        }

        private void OnDestroy()
        {
            for (int i = 0; i < worldPopups.Count; i++)
            {
                if (worldPopups[i] != null)
                    worldPopups[i].HideImmediate();
            }

            for (int i = 0; i < flyIcons.Count; i++)
                flyIcons[i]?.Hide();

            foreach (Tween tween in targetPunches.Values)
                tween?.Kill();

            targetPunches.Clear();

            if (Instance == this)
                Instance = null;
        }

        public static GameFeelManager Ensure(UIManager owner)
        {
            if (owner == null)
                return Instance;

            GameFeelManager manager = owner.GetComponent<GameFeelManager>();
            if (manager == null)
                manager = owner.gameObject.AddComponent<GameFeelManager>();

            manager.Configure(owner);
            return manager;
        }

        public bool ShowWorldItemGain(
            ItemData item,
            int amount,
            Vector3 worldPosition)
        {
            if (item == null || amount <= 0 || uiManager == null)
                return false;

            Camera worldCamera = Camera.main;
            Vector3 screenPoint = worldCamera != null
                ? worldCamera.WorldToScreenPoint(worldPosition)
                : worldPosition;

            for (int i = 0; i < worldPopups.Count; i++)
            {
                HarvestPopupUI popup = worldPopups[i];
                if (popup != null
                    && popup.CanMerge(item.ItemId, screenPoint, profile))
                {
                    popup.Merge(amount, screenPoint, profile);
                    popup.transform.SetAsLastSibling();
                    return true;
                }
            }

            HarvestPopupUI availablePopup = GetWorldPopup();
            if (availablePopup == null)
                return false;

            availablePopup.transform.SetAsLastSibling();
            availablePopup.Show(
                item.ItemId,
                item.Icon,
                amount,
                screenPoint,
                profile);
            return true;
        }

        public bool FlyItemToInventory(
            ItemData item,
            int amount,
            RectTransform source = null)
        {
            if (item == null || item.Icon == null || amount <= 0)
                return false;

            RectTransform target = uiManager != null
                ? uiManager.InventoryFeedbackTarget
                : null;

            if (target == null)
                return false;

            Vector3 sourcePosition = source != null
                ? source.position
                : GetCanvasCenter();

            PlayIconBurst(item.Icon, amount, sourcePosition, target);
            return true;
        }

        public bool FlyItemToInventory(
            ItemData item,
            int amount,
            Vector3 worldPosition)
        {
            Camera worldCamera = Camera.main;
            Vector3 sourcePosition = worldCamera != null
                ? worldCamera.WorldToScreenPoint(worldPosition)
                : worldPosition;

            RectTransform target = uiManager != null
                ? uiManager.InventoryFeedbackTarget
                : null;

            if (item == null
                || item.Icon == null
                || amount <= 0
                || target == null)
            {
                return false;
            }

            PlayIconBurst(item.Icon, amount, sourcePosition, target);
            return true;
        }

        public bool FlyItemBetweenWorldPoints(
            ItemData item,
            int amount,
            Vector3 sourceWorldPosition,
            Vector3 targetWorldPosition,
            System.Action onComplete = null)
        {
            if (item == null || item.Icon == null || amount <= 0)
                return false;

            Camera worldCamera = Camera.main;
            Vector3 sourcePosition = worldCamera != null
                ? worldCamera.WorldToScreenPoint(sourceWorldPosition)
                : sourceWorldPosition;
            Vector3 targetPosition = worldCamera != null
                ? worldCamera.WorldToScreenPoint(targetWorldPosition)
                : targetWorldPosition;

            PlayIconBurst(
                item.Icon,
                amount,
                sourcePosition,
                targetPosition,
                null,
                onComplete,
                1);
            return true;
        }

        public bool FlyCoinsToCounter(int amount, Vector3 worldPosition)
        {
            ItemData coin = ItemDatabase.GetItemDataById("Coin");
            RectTransform target = uiManager != null
                ? uiManager.CoinFeedbackTarget
                : null;

            if (coin == null
                || coin.Icon == null
                || amount <= 0
                || target == null)
            {
                return false;
            }

            Camera worldCamera = Camera.main;
            Vector3 sourcePosition = worldCamera != null
                ? worldCamera.WorldToScreenPoint(worldPosition)
                : worldPosition;

            PlayIconBurst(
                coin.Icon,
                amount,
                sourcePosition,
                target.position,
                target,
                null,
                1);
            return true;
        }

        public bool FlyItemToUiTarget(
            ItemData item,
            int amount,
            Vector3 sourcePosition,
            RectTransform target)
        {
            if (item == null
                || item.Icon == null
                || amount <= 0
                || target == null)
            {
                return false;
            }

            PlayIconBurst(
                item.Icon,
                amount,
                sourcePosition,
                target.position,
                target,
                null,
                1);
            return true;
        }

        public Tween AnimateExistingIconToTarget(
            RectTransform icon,
            RectTransform target,
            float fallbackSeconds = 0.45f,
            float fallbackTargetScale = 0.25f)
        {
            if (icon == null)
                return null;

            float duration = profile != null
                ? profile.FlySeconds
                : Mathf.Max(0.01f, fallbackSeconds);
            float targetScale = profile != null
                ? profile.FlyTargetScale
                : Mathf.Max(0.01f, fallbackTargetScale);
            Ease ease = profile != null ? profile.FlyEase : Ease.InCubic;
            float arcHeight = profile != null ? profile.FlyArcHeight : 50f;

            Vector3 startPosition = icon.position;
            Vector3 destination = target != null
                ? target.position
                : startPosition + Vector3.up * 150f;
            Vector3 control = GetArcControlPoint(
                startPosition,
                destination,
                arcHeight);

            Sequence sequence = DOTween.Sequence()
                .SetUpdate(true);

            sequence.Append(CreateArcTween(
                icon,
                startPosition,
                control,
                destination,
                duration,
                ease));
            sequence.Join(icon
                .DOScale(Vector3.one * targetScale, duration)
                .SetEase(Ease.InQuad));

            if (target != null)
                sequence.OnComplete(() => PunchTarget(target));

            return sequence;
        }

        public Tween PunchTarget(RectTransform target)
        {
            if (target == null || profile == null)
                return null;

            int targetId = target.GetInstanceID();
            if (targetPunches.TryGetValue(targetId, out Tween activePunch)
                && activePunch != null
                && activePunch.IsActive())
            {
                activePunch.Complete();
            }

            // Finish hover first so the punch returns to the current hover scale.
            target.GetComponent<UIHoverScale>()?.CompleteAnimation();

            Tween punch = null;
            punch = target
                .DOPunchScale(
                    Vector3.one * profile.TargetPunchScale,
                    profile.TargetPunchSeconds,
                    profile.TargetPunchVibrato,
                    profile.TargetPunchElasticity)
                .SetUpdate(true)
                .OnComplete(() =>
                {
                    if (targetPunches.TryGetValue(targetId, out Tween registered)
                        && registered == punch)
                    {
                        targetPunches.Remove(targetId);
                    }
                });

            targetPunches[targetId] = punch;
            return punch;
        }

        internal void CompleteTargetPunch(RectTransform target)
        {
            if (target == null) return;
            if (targetPunches.TryGetValue(target.GetInstanceID(), out Tween punch)
                && punch != null && punch.IsActive())
                punch.Complete();
        }

        private void Configure(UIManager owner)
        {
            uiManager = owner;
            feedbackCanvas = owner.FeedbackCanvas;

            if (profile == null)
            {
                profile = Resources.Load<GameFeelProfile>(ProfileResourcePath);
                if (profile == null)
                    profile = GameFeelProfile.CreateRuntimeDefault();
            }
        }

        private HarvestPopupUI GetWorldPopup()
        {
            for (int i = worldPopups.Count - 1; i >= 0; i--)
            {
                if (worldPopups[i] == null)
                    worldPopups.RemoveAt(i);
            }

            for (int i = 0; i < worldPopups.Count; i++)
            {
                if (!worldPopups[i].IsPlaying)
                    return worldPopups[i];
            }

            int limit = profile != null ? profile.MaxWorldPopups : 8;
            if (uiManager != null)
                limit = Mathf.Min(limit, uiManager.MaxHarvestFeedbackPopups);

            if (worldPopups.Count < Mathf.Max(1, limit))
            {
                HarvestPopupUI prefab = uiManager != null
                    ? uiManager.HarvestPopupPrefab
                    : null;

                if (prefab == null)
                    return null;

                Transform parent = uiManager.HarvestFeedbackContainer;
                HarvestPopupUI popup = Instantiate(prefab, parent);
                worldPopups.Add(popup);
                return popup;
            }

            HarvestPopupUI reusedPopup = worldPopups[0];
            worldPopups.RemoveAt(0);
            worldPopups.Add(reusedPopup);
            reusedPopup.HideImmediate();
            return reusedPopup;
        }

        private void PlayIconBurst(
            Sprite icon,
            int amount,
            Vector3 sourcePosition,
            RectTransform target)
        {
            PlayIconBurst(
                icon,
                amount,
                sourcePosition,
                target.position,
                target,
                null,
                0);
        }

        private void PlayIconBurst(
            Sprite icon,
            int amount,
            Vector3 sourcePosition,
            Vector3 targetPosition,
            RectTransform punchTarget,
            System.Action onComplete,
            int maxIconCount)
        {
            int iconCount = profile != null
                ? profile.GetFlyIconCount(amount)
                : 1;

            if (maxIconCount > 0)
                iconCount = Mathf.Min(iconCount, maxIconCount);

            for (int i = 0; i < iconCount; i++)
            {
                FlyIconView view = GetFlyIcon();
                PlayFlyIcon(
                    view,
                    icon,
                    sourcePosition,
                    targetPosition,
                    punchTarget,
                    i,
                    iconCount,
                    onComplete);
            }
        }

        private FlyIconView GetFlyIcon()
        {
            for (int i = 0; i < flyIcons.Count; i++)
            {
                if (!flyIcons[i].IsPlaying)
                    return flyIcons[i];
            }

            Transform parent = feedbackCanvas != null
                ? feedbackCanvas.transform
                : transform;

            GameObject root = new GameObject(
                "GameFeelFlyIcon",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(CanvasGroup),
                typeof(Shadow));
            root.transform.SetParent(parent, false);

            int uiLayer = LayerMask.NameToLayer("UI");
            if (uiLayer >= 0)
                root.layer = uiLayer;

            RectTransform rect = root.GetComponent<RectTransform>();
            float size = profile != null ? profile.FlyIconSize : 64f;
            rect.sizeDelta = Vector2.one * size;

            Image image = root.GetComponent<Image>();
            image.preserveAspect = true;
            image.raycastTarget = false;

            CanvasGroup group = root.GetComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;

            Shadow shadow = root.GetComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.48f);
            shadow.effectDistance = new Vector2(3f, -3f);
            shadow.useGraphicAlpha = true;

            var view = new FlyIconView
            {
                Rect = rect,
                CanvasGroup = group,
                Image = image
            };

            root.SetActive(false);
            flyIcons.Add(view);
            return view;
        }

        private void PlayFlyIcon(
            FlyIconView view,
            Sprite icon,
            Vector3 sourcePosition,
            Vector3 targetPosition,
            RectTransform punchTarget,
            int index,
            int totalIcons,
            System.Action onComplete)
        {
            view.Animation?.Kill();
            view.Rect.gameObject.SetActive(true);
            view.Rect.SetAsLastSibling();
            view.Rect.position = sourcePosition;
            view.Rect.localScale = Vector3.one * profile.FlyStartScale;
            view.CanvasGroup.alpha = 1f;
            view.Image.sprite = icon;
            view.Image.enabled = icon != null;

            Vector2 direction = Random.insideUnitCircle;
            if (direction.sqrMagnitude < 0.05f)
                direction = Vector2.up;

            direction.Normalize();
            float radius = Random.Range(
                profile.FlyScatterRadius * 0.65f,
                profile.FlyScatterRadius);
            Vector3 scatterPosition =
                sourcePosition + (Vector3)(direction * radius);
            Vector3 control = GetArcControlPoint(
                scatterPosition,
                targetPosition,
                profile.FlyArcHeight);

            float delay = index * profile.FlyStaggerSeconds;
            float flightStart =
                delay + profile.FlyScatterSeconds + profile.FlyHoldSeconds;

            Sequence sequence = DOTween.Sequence()
                .SetUpdate(true);

            if (delay > 0f)
                sequence.AppendInterval(delay);

            sequence.Append(view.Rect
                .DOMove(scatterPosition, profile.FlyScatterSeconds)
                .SetEase(Ease.OutBack));
            sequence.Join(view.Rect
                .DOScale(
                    Vector3.one * profile.FlyPeakScale,
                    profile.FlyScatterSeconds)
                .SetEase(Ease.OutBack));

            if (profile.FlyHoldSeconds > 0f)
                sequence.AppendInterval(profile.FlyHoldSeconds);

            sequence.Append(CreateArcTween(
                view.Rect,
                scatterPosition,
                control,
                targetPosition,
                profile.FlySeconds,
                profile.FlyEase));
            sequence.Join(view.Rect
                .DOScale(
                    Vector3.one * profile.FlyTargetScale,
                    profile.FlySeconds)
                .SetEase(Ease.InQuad));

            if (profile.FlyFadeSeconds > 0f)
            {
                float fadeAt =
                    flightStart + profile.FlySeconds - profile.FlyFadeSeconds;
                sequence.Insert(
                    fadeAt,
                    view.CanvasGroup
                        .DOFade(0f, profile.FlyFadeSeconds)
                        .SetEase(Ease.InQuad));
            }

            sequence.OnComplete(() =>
            {
                view.Animation = null;
                view.Rect.gameObject.SetActive(false);

                if (index == totalIcons - 1)
                {
                    if (punchTarget != null)
                        PunchTarget(punchTarget);

                    onComplete?.Invoke();
                }
            });

            view.Animation = sequence;
        }

        private static Tween CreateArcTween(
            RectTransform rect,
            Vector3 start,
            Vector3 control,
            Vector3 end,
            float duration,
            Ease ease)
        {
            return DOVirtual
                .Float(0f, 1f, duration, value =>
                {
                    if (rect == null) return;

                    float inverse = 1f - value;
                    rect.position =
                        inverse * inverse * start
                        + 2f * inverse * value * control
                        + value * value * end;
                })
                .SetEase(ease);
        }

        private static Vector3 GetArcControlPoint(
            Vector3 start,
            Vector3 end,
            float arcHeight)
        {
            Vector3 midpoint = Vector3.Lerp(start, end, 0.46f);
            float horizontalNudge = Mathf.Clamp(
                (end.x - start.x) * -0.08f,
                -45f,
                45f);

            return midpoint
                + Vector3.up * arcHeight
                + Vector3.right * horizontalNudge;
        }

        private Vector3 GetCanvasCenter()
        {
            RectTransform canvasRect = feedbackCanvas != null
                ? feedbackCanvas.transform as RectTransform
                : null;

            return canvasRect != null
                ? canvasRect.TransformPoint(canvasRect.rect.center)
                : new Vector3(Screen.width * 0.5f, Screen.height * 0.5f);
        }
    }
}
