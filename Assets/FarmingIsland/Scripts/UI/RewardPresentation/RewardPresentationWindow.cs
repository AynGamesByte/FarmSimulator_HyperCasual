using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    public class RewardPresentationWindow : MonoBehaviour
    {
        [SerializeField] private CanvasGroup overlayGroup;
        [SerializeField] private RectTransform chestRoot;
        [SerializeField] private Image chestImage;
        [SerializeField] private RewardRevealItemUI rewardItem;
        [SerializeField] private RewardCardView rewardCard;
        [SerializeField] private Button openButton;
        [SerializeField] private Button collectButton;
        [SerializeField] private CanvasGroup flashGroup;

        [Header("Timing")]
        [SerializeField, Min(0.01f)] private float overlayFadeSeconds = 0.15f;
        [SerializeField, Min(0.01f)] private float rewardPopSeconds = 0.2f;
        [SerializeField, Min(0.01f)] private float flySeconds = 0.45f;
        [SerializeField, Min(0f)] private float centerHoldSeconds = 0.2f;
        [SerializeField, Min(0.01f)] private float chestPopSeconds = 0.25f;
        [SerializeField, Min(0.01f)] private float chestCollapseSeconds = 0.18f;
        [SerializeField, Min(0f)] private float autoOpenDelaySeconds = 0.2f;
        [SerializeField, Min(0f)] private float autoCollectDelaySeconds = 0.45f;

        [Header("Chest Reveal")]
        [SerializeField, Min(0.01f)] private float chestShakeSeconds = 1.1f;
        [SerializeField, Min(0.1f)] private float chestShakeFrequency = 14f;
        [SerializeField, Min(0f)] private float chestShakePosition = 18f;
        [SerializeField, Min(0f)] private float chestShakeRotation = 10f;
        [SerializeField, Min(0f)] private float chestPunchScale = 0.08f;
        [SerializeField, Min(0f)] private float flashSeconds = 0.18f;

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

        public IEnumerator PlayChestRewards(Sprite chestSprite, List<RewardPresentationViewData> visualPool, List<RewardPresentationViewData> rewards, System.Func<RewardPresentationViewData, RectTransform> targetResolver)
        {
            if (rewards == null || rewards.Count == 0 || rewardItem == null) yield break;

            yield return ShowOverlay();
            yield return PlayChestIntro(chestSprite);

            for (int i = 0; i < rewards.Count; i++)
            {
                RewardPresentationViewData reward = rewards[i];
                RectTransform target = targetResolver != null ? targetResolver(reward) : null;

                yield return RevealReward(reward);
                yield return WaitForButton(collectButton, autoCollectDelaySeconds);
                yield return CollectRevealedReward(reward, target);
            }

            yield return HideOverlay();
        }

        private IEnumerator PlayChestIntro(Sprite chestSprite)
        {
            HideReward();
            HideRewardCard();

            if (chestRoot == null)
            {
                Debug.LogWarning("RewardPresentationWindow has no Chest Root assigned.");
                yield break;
            }

            if (chestImage != null)
            {
                chestImage.sprite = chestSprite;
                chestImage.enabled = chestSprite != null;
            }

            chestRoot.gameObject.SetActive(true);
            chestRoot.localScale = Vector3.zero;
            chestRoot.localRotation = Quaternion.identity;

            yield return AnimateScale(chestRoot, Vector3.zero, Vector3.one, chestPopSeconds, EaseOutBack);
            yield return WaitForButton(openButton, autoOpenDelaySeconds);
            yield return ShakeChest();
            yield return PlayFlash();
            yield return CollapseChest();
        }

        private IEnumerator ShakeChest()
        {
            if (chestRoot == null) yield break;

            Vector2 startPosition = chestRoot.anchoredPosition;
            Quaternion startRotation = chestRoot.localRotation;
            Vector3 startScale = Vector3.one;

            float elapsed = 0f;
            while (elapsed < chestShakeSeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                float normalized = Mathf.Clamp01(elapsed / chestShakeSeconds);
                float wave = Mathf.Sin(elapsed * chestShakeFrequency * Mathf.PI * 2f);
                float secondaryWave = Mathf.Sin(elapsed * chestShakeFrequency * Mathf.PI * 3.1f);
                float fade = 1f - normalized * 0.25f;

                chestRoot.anchoredPosition = startPosition + new Vector2(wave * chestShakePosition, secondaryWave * chestShakePosition * 0.25f) * fade;
                chestRoot.localRotation = Quaternion.Euler(0f, 0f, wave * chestShakeRotation * fade);
                chestRoot.localScale = startScale * (1f + Mathf.Abs(wave) * chestPunchScale);

                yield return null;
            }

            chestRoot.anchoredPosition = startPosition;
            chestRoot.localRotation = startRotation;
            chestRoot.localScale = startScale;
        }

        private IEnumerator PlayFlash()
        {
            if (flashGroup == null || flashSeconds <= 0f) yield break;

            flashGroup.gameObject.SetActive(true);
            flashGroup.alpha = 0f;

            yield return FadeCanvasGroup(flashGroup, 0f, 1f, flashSeconds * 0.5f);
            yield return FadeCanvasGroup(flashGroup, 1f, 0f, flashSeconds * 0.5f);

            flashGroup.gameObject.SetActive(false);
        }

        private IEnumerator CollapseChest()
        {
            if (chestRoot == null) yield break;

            yield return AnimateScale(chestRoot, Vector3.one, new Vector3(1.25f, 0.12f, 1f), chestCollapseSeconds, EaseInBack);

            chestRoot.gameObject.SetActive(false);
            chestRoot.localScale = Vector3.one;
            chestRoot.localRotation = Quaternion.identity;
        }

        private IEnumerator RevealReward(RewardPresentationViewData reward)
        {
            if (rewardCard != null)
            {
                rewardCard.Setup(reward);
                yield return rewardCard.PlayAppearAnimation();
                yield break;
            }

            PrepareReward(reward, null);
            yield return PopRewardItem();

            if (centerHoldSeconds > 0f)
                yield return WaitRealtime(centerHoldSeconds);
        }

        private IEnumerator CollectRevealedReward(RewardPresentationViewData reward, RectTransform target)
        {
            if (rewardCard != null)
            {
                PrepareReward(reward, rewardCard.FlySource);
                rewardItem.RectTransform.localScale = Vector3.one;
                HideRewardCard();
            }

            yield return FlyRewardToTarget(target);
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
            HideRewardCard();
            SetButtonVisible(openButton, false);
            SetButtonVisible(collectButton, false);

            if (overlayGroup == null) yield break;

            overlayGroup.interactable = true;
            overlayGroup.blocksRaycasts = true;
            yield return FadeCanvasGroup(overlayGroup, overlayGroup.alpha, 1f, overlayFadeSeconds);
        }

        private void ShowWithoutOverlay()
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            HideRewardCard();
            SetButtonVisible(openButton, false);
            SetButtonVisible(collectButton, false);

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
            HideRewardCard();
            SetButtonVisible(openButton, false);
            SetButtonVisible(collectButton, false);

            if (chestRoot != null)
                chestRoot.gameObject.SetActive(false);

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
            HideRewardCard();
            SetButtonVisible(openButton, false);
            SetButtonVisible(collectButton, false);

            if (chestRoot != null)
                chestRoot.gameObject.SetActive(false);

            if (overlayGroup != null)
            {
                overlayGroup.alpha = 0f;
                overlayGroup.blocksRaycasts = false;
                overlayGroup.interactable = false;
            }
        }

        private IEnumerator WaitForButton(Button button, float autoDelaySeconds)
        {
            if (button == null)
            {
                if (autoDelaySeconds > 0f)
                    yield return WaitRealtime(autoDelaySeconds);

                yield break;
            }

            bool clicked = false;
            UnityAction clickHandler = () => clicked = true;

            button.onClick.AddListener(clickHandler);
            SetButtonVisible(button, true);
            button.interactable = true;

            while (!clicked)
                yield return null;

            button.onClick.RemoveListener(clickHandler);
            button.interactable = false;
            SetButtonVisible(button, false);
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

        private void HideRewardCard()
        {
            if (rewardCard != null)
                rewardCard.HideImmediate();
        }

        private void HideImmediate()
        {
            if (overlayGroup != null)
            {
                overlayGroup.alpha = 0f;
                overlayGroup.interactable = false;
                overlayGroup.blocksRaycasts = false;
            }

            if (chestRoot != null)
                chestRoot.gameObject.SetActive(false);

            if (flashGroup != null)
            {
                flashGroup.alpha = 0f;
                flashGroup.gameObject.SetActive(false);
            }

            SetButtonVisible(openButton, false);
            SetButtonVisible(collectButton, false);
            HideReward();
            HideRewardCard();
        }

        private void CacheRewardCenterPosition()
        {
            if (rewardItem != null)
                rewardCenterPosition = rewardItem.RectTransform.position;
        }

        private void SetButtonVisible(Button button, bool visible)
        {
            if (button != null)
                button.gameObject.SetActive(visible);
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
