using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public class RewardPresentationWindow : MonoBehaviour
    {
        [SerializeField] private CanvasGroup overlayGroup;
        [SerializeField] private RewardRevealItemUI rewardItem;

        [Header("Timing")]
        [SerializeField, Min(0.01f)] private float overlayFadeSeconds = 0.15f;
        [SerializeField, Min(0.01f)] private float rewardPopSeconds = 0.2f;
        [SerializeField, Min(0.01f)] private float flySeconds = 0.45f;
        [SerializeField, Min(0f)] private float centerHoldSeconds = 0.2f;

        [Header("Batch Layout")]
        [SerializeField, Range(0.25f, 1f)] private float batchItemScale = 0.72f;
        [SerializeField, Min(1f)] private float batchHorizontalSpacing = 300f;
        [SerializeField, Min(1f)] private float batchVerticalSpacing = 270f;

        [Header("Target Punch")]
        [SerializeField, Min(0f)] private float targetPunchSeconds = 0.18f;
        [SerializeField, Min(0f)] private float targetPunchScale = 0.12f;

        private readonly List<RewardRevealItemUI> rewardItemPool =
            new List<RewardRevealItemUI>(4);
        private Vector3 rewardCenterPosition;
        private Vector2 rewardCenterAnchoredPosition;

        private void Awake()
        {
            EnsureRewardItemCount(1);
            CacheRewardCenterPosition();
            HideImmediate();
        }

        public IEnumerator PlayBasicReward(RewardPresentationViewData reward, RectTransform target)
        {
            yield return PlayBasicReward(reward, target, null, true);
        }

        public IEnumerator PlayBasicReward(RewardPresentationViewData reward, RectTransform target, RectTransform source, bool showOverlay)
        {
            if (reward == null || rewardItem == null) yield break;

            if (showOverlay)
                yield return ShowOverlay();
            else
                ShowWithoutOverlay();

            PrepareReward(reward, source);
            AudioManager.Instance?.PlaySFX(AudioID.ResourceDiscovery, waitForCooldown: false);

            if (source == null)
            {
                yield return PopRewardItem();

                if (centerHoldSeconds > 0f)
                    yield return WaitRealtime(centerHoldSeconds);
            }
            else
            {
                rewardItem.RectTransform.localScale = Vector3.one;
            }

            yield return FlyRewardToTarget(target);

            if (showOverlay)
                yield return HideOverlay();
            else
                HideWithoutOverlay();
        }

        public IEnumerator PlayRewardBatch(
            IReadOnlyList<RewardPresentationViewData> rewards,
            IReadOnlyList<RectTransform> targets)
        {
            if (rewards == null || rewards.Count == 0 || rewardItem == null)
                yield break;

            if (rewards.Count == 1)
            {
                RectTransform target = targets != null && targets.Count > 0
                    ? targets[0]
                    : null;
                yield return PlayBasicReward(rewards[0], target);
                yield break;
            }

            yield return ShowOverlay();
            PrepareRewardBatch(rewards);
            AudioManager.Instance?.PlaySFX(AudioID.ResourceDiscovery, waitForCooldown: false);
            yield return PopRewardBatch(rewards.Count);

            if (centerHoldSeconds > 0f)
                yield return WaitRealtime(centerHoldSeconds);

            yield return FlyRewardBatch(targets, rewards.Count);
            yield return HideOverlay();
        }

        private IEnumerator PopRewardItem()
        {
            RectTransform rect = rewardItem.RectTransform;
            rect.localScale = Vector3.zero;

            yield return AnimateScale(rect, Vector3.zero, Vector3.one, rewardPopSeconds, EaseOutBack);
        }

        private IEnumerator FlyRewardToTarget(RectTransform target)
        {
            if (rewardItem == null) yield break;

            RectTransform rewardRect = rewardItem.RectTransform;
            Vector3 startPosition = rewardRect.position;
            Vector3 startScale = rewardRect.localScale;
            Vector3 targetPosition = target != null
                ? target.position
                : rewardRect.position + Vector3.up * 150f;
            Vector3 targetScale = Vector3.one * 0.25f;

            GameFeelManager gameFeel = GameFeelManager.Instance;
            Tween sharedFlight = gameFeel != null
                ? gameFeel.AnimateExistingIconToTarget(
                    rewardRect,
                    target,
                    flySeconds,
                    targetScale.x)
                : null;

            if (sharedFlight != null)
            {
                yield return sharedFlight.WaitForCompletion();
            }
            else
            {
                float elapsed = 0f;
                while (elapsed < flySeconds)
                {
                    elapsed += Time.unscaledDeltaTime;
                    float t = Mathf.Clamp01(elapsed / flySeconds);
                    float eased = EaseInBack(t);

                    rewardRect.position = Vector3.LerpUnclamped(
                        startPosition,
                        targetPosition,
                        eased);
                    rewardRect.localScale = Vector3.LerpUnclamped(
                        startScale,
                        targetScale,
                        eased);

                    yield return null;
                }
            }

            rewardItem.SetActive(false);
            rewardRect.position = rewardCenterPosition;
            rewardRect.localScale = Vector3.one;

            if (target != null && sharedFlight == null)
                yield return PunchTarget(target);
        }

        private IEnumerator PopRewardBatch(int count)
        {
            int safeCount = Mathf.Min(count, rewardItemPool.Count);
            Vector3 targetScale = Vector3.one * Mathf.Clamp(
                batchItemScale,
                0.25f,
                1f);

            for (int i = 0; i < safeCount; i++)
                rewardItemPool[i].RectTransform.localScale = Vector3.zero;

            float duration = Mathf.Max(0.01f, rewardPopSeconds);
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float eased = EaseOutBack(Mathf.Clamp01(elapsed / duration));
                Vector3 scale = Vector3.LerpUnclamped(
                    Vector3.zero,
                    targetScale,
                    eased);

                for (int i = 0; i < safeCount; i++)
                    rewardItemPool[i].RectTransform.localScale = scale;

                yield return null;
            }

            for (int i = 0; i < safeCount; i++)
                rewardItemPool[i].RectTransform.localScale = targetScale;
        }

        private IEnumerator FlyRewardBatch(
            IReadOnlyList<RectTransform> targets,
            int count)
        {
            int safeCount = Mathf.Min(count, rewardItemPool.Count);
            if (safeCount <= 0)
                yield break;

            GameFeelManager gameFeel = GameFeelManager.Instance;
            if (gameFeel != null)
            {
                var flights = new List<Tween>(safeCount);
                for (int i = 0; i < safeCount; i++)
                {
                    RectTransform target = targets != null && i < targets.Count
                        ? targets[i]
                        : null;
                    Tween flight = gameFeel.AnimateExistingIconToTarget(
                        rewardItemPool[i].RectTransform,
                        target,
                        flySeconds,
                        0.25f);
                    if (flight != null)
                        flights.Add(flight);
                }

                for (int i = 0; i < flights.Count; i++)
                    yield return flights[i].WaitForCompletion();
            }
            else
            {
                yield return FlyRewardBatchFallback(targets, safeCount);
            }

            for (int i = 0; i < safeCount; i++)
            {
                RewardRevealItemUI item = rewardItemPool[i];
                item.SetActive(false);
                item.RectTransform.anchoredPosition =
                    rewardCenterAnchoredPosition;
                item.RectTransform.localScale = Vector3.one;
            }
        }

        private IEnumerator FlyRewardBatchFallback(
            IReadOnlyList<RectTransform> targets,
            int count)
        {
            var startPositions = new Vector3[count];
            var startScales = new Vector3[count];
            var targetPositions = new Vector3[count];

            for (int i = 0; i < count; i++)
            {
                RectTransform rect = rewardItemPool[i].RectTransform;
                RectTransform target = targets != null && i < targets.Count
                    ? targets[i]
                    : null;
                startPositions[i] = rect.position;
                startScales[i] = rect.localScale;
                targetPositions[i] = target != null
                    ? target.position
                    : rect.position + Vector3.up * 150f;
            }

            float duration = Mathf.Max(0.01f, flySeconds);
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float eased = EaseInBack(Mathf.Clamp01(elapsed / duration));

                for (int i = 0; i < count; i++)
                {
                    RectTransform rect = rewardItemPool[i].RectTransform;
                    rect.position = Vector3.LerpUnclamped(
                        startPositions[i],
                        targetPositions[i],
                        eased);
                    rect.localScale = Vector3.LerpUnclamped(
                        startScales[i],
                        Vector3.one * 0.25f,
                        eased);
                }

                yield return null;
            }

            for (int i = 0; i < count; i++)
            {
                RectTransform target = targets != null && i < targets.Count
                    ? targets[i]
                    : null;
                if (target != null)
                    yield return PunchTarget(target);
            }
        }

        private IEnumerator PunchTarget(RectTransform target)
        {
            if (target == null || targetPunchSeconds <= 0f || targetPunchScale <= 0f)
                yield break;

            Vector3 startScale = target.localScale;
            Vector3 punchScale = startScale + Vector3.one * targetPunchScale;
            float halfDuration = targetPunchSeconds * 0.5f;

            yield return AnimateScale(target, startScale, punchScale, halfDuration, EaseOutQuad);
            yield return AnimateScale(target, punchScale, startScale, halfDuration, EaseInQuad);
        }

        private IEnumerator ShowOverlay()
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            HideReward();

            if (overlayGroup == null) yield break;

            overlayGroup.interactable = true;
            overlayGroup.blocksRaycasts = true;
            yield return FadeCanvasGroup(overlayGroup, overlayGroup.alpha, 1f, overlayFadeSeconds);
        }

        private void ShowWithoutOverlay()
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();

            if (overlayGroup != null)
            {
                overlayGroup.alpha = 0f;
                overlayGroup.interactable = false;
                overlayGroup.blocksRaycasts = false;
            }
        }

        private IEnumerator HideOverlay()
        {
            HideReward();

            if (overlayGroup != null)
            {
                yield return FadeCanvasGroup(overlayGroup, overlayGroup.alpha, 0f, overlayFadeSeconds);
                overlayGroup.blocksRaycasts = false;
                overlayGroup.interactable = false;
            }
        }

        private void HideWithoutOverlay()
        {
            HideReward();

            if (overlayGroup != null)
            {
                overlayGroup.alpha = 0f;
                overlayGroup.blocksRaycasts = false;
                overlayGroup.interactable = false;
            }
        }

        private void PrepareReward(RewardPresentationViewData reward, RectTransform source = null)
        {
            CacheRewardCenterPosition();
            EnsureRewardItemCount(1);

            rewardItem.Set(reward);
            rewardItem.SetAlpha(1f);
            rewardItem.RectTransform.position = source != null ? source.position : rewardCenterPosition;
        }

        private void PrepareRewardBatch(
            IReadOnlyList<RewardPresentationViewData> rewards)
        {
            CacheRewardCenterPosition();
            EnsureRewardItemCount(rewards.Count);

            for (int i = 0; i < rewards.Count; i++)
            {
                RewardRevealItemUI item = rewardItemPool[i];
                item.Set(rewards[i]);
                item.SetAlpha(1f);
                item.RectTransform.anchoredPosition =
                    rewardCenterAnchoredPosition + GetBatchOffset(
                        i,
                        rewards.Count);
            }
        }

        private void EnsureRewardItemCount(int count)
        {
            if (rewardItem == null)
                return;

            if (rewardItemPool.Count == 0)
                rewardItemPool.Add(rewardItem);

            while (rewardItemPool.Count < count)
            {
                RewardRevealItemUI clone = Instantiate(
                    rewardItem,
                    rewardItem.transform.parent);
                clone.name = $"RewardRevealItem_{rewardItemPool.Count + 1}";
                rewardItemPool.Add(clone);
            }

            for (int i = 0; i < rewardItemPool.Count; i++)
                rewardItemPool[i].SetActive(i < count);
        }

        private Vector2 GetBatchOffset(int index, int count)
        {
            float horizontal = Mathf.Max(1f, batchHorizontalSpacing);
            float vertical = Mathf.Max(1f, batchVerticalSpacing);

            switch (count)
            {
                case 2:
                    return new Vector2(
                        (index - 0.5f) * horizontal,
                        0f);

                case 3:
                    return new Vector2(
                        (index - 1f) * horizontal,
                        0f);

                default:
                    int column = index % 2;
                    int row = index / 2;
                    return new Vector2(
                        (column - 0.5f) * horizontal,
                        (0.5f - row) * vertical);
            }
        }

        private void HideReward()
        {
            EnsureRewardItemCount(0);
        }

        private void HideImmediate()
        {
            if (overlayGroup != null)
            {
                overlayGroup.alpha = 0f;
                overlayGroup.interactable = false;
                overlayGroup.blocksRaycasts = false;
            }

            HideReward();
        }

        private void CacheRewardCenterPosition()
        {
            if (rewardItem != null)
            {
                rewardCenterPosition = rewardItem.RectTransform.position;
                rewardCenterAnchoredPosition =
                    rewardItem.RectTransform.anchoredPosition;
            }
        }

        private IEnumerator FadeCanvasGroup(CanvasGroup canvasGroup, float from, float to, float seconds)
        {
            if (canvasGroup == null) yield break;

            if (seconds <= 0f)
            {
                canvasGroup.alpha = to;
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < seconds)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / seconds);
                canvasGroup.alpha = Mathf.Lerp(from, to, EaseInOutQuad(t));
                yield return null;
            }

            canvasGroup.alpha = to;
        }

        private IEnumerator AnimateScale(RectTransform rect, Vector3 from, Vector3 to, float seconds, System.Func<float, float> easing)
        {
            if (rect == null) yield break;

            if (seconds <= 0f)
            {
                rect.localScale = to;
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < seconds)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / seconds);
                float eased = easing != null ? easing(t) : t;
                rect.localScale = Vector3.LerpUnclamped(from, to, eased);
                yield return null;
            }

            rect.localScale = to;
        }

        private IEnumerator WaitRealtime(float seconds)
        {
            float elapsed = 0f;
            while (elapsed < seconds)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        private static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float x = t - 1f;
            return 1f + c3 * x * x * x + c1 * x * x;
        }

        private static float EaseInBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            return c3 * t * t * t - c1 * t * t;
        }

        private static float EaseOutQuad(float t)
        {
            return 1f - (1f - t) * (1f - t);
        }

        private static float EaseInQuad(float t)
        {
            return t * t;
        }

        private static float EaseInOutQuad(float t)
        {
            return t < 0.5f
                ? 2f * t * t
                : 1f - Mathf.Pow(-2f * t + 2f, 2f) * 0.5f;
        }
    }
}
