using System.Collections;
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

        [Header("Target Punch")]
        [SerializeField, Min(0f)] private float targetPunchSeconds = 0.18f;
        [SerializeField, Min(0f)] private float targetPunchScale = 0.12f;

        private Vector3 rewardCenterPosition;
        private void Awake()
        {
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

            rewardItem.Set(reward);
            rewardItem.SetAlpha(1f);
            rewardItem.RectTransform.position = source != null ? source.position : rewardCenterPosition;
        }

        private void HideReward()
        {
            if (rewardItem != null)
                rewardItem.SetActive(false);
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
                rewardCenterPosition = rewardItem.RectTransform.position;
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
