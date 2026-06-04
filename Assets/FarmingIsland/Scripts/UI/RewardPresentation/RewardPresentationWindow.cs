using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    public class RewardPresentationWindow : MonoBehaviour
    {
        [SerializeField] private CanvasGroup overlayGroup;
        [SerializeField] private RectTransform chestRoot;
        [SerializeField] private Image chestImage;
        [SerializeField] private RewardRevealItemUI rewardItem;

        [Header("Timing")]
        [SerializeField, Min(0.01f)] private float overlayFadeSeconds = 0.15f;
        [SerializeField, Min(0.01f)] private float rewardPopSeconds = 0.2f;
        [SerializeField, Min(0.01f)] private float flySeconds = 0.45f;
        [SerializeField, Min(0f)] private float centerHoldSeconds = 0.2f;
        [SerializeField, Min(0.01f)] private float chestPopSeconds = 0.25f;
        [SerializeField, Min(0.01f)] private float chestCollapseSeconds = 0.18f;
        [SerializeField, Min(1)] private int rollTicks = 18;
        [SerializeField, Min(0.01f)] private float rollStartDelay = 0.035f;
        [SerializeField, Min(0.01f)] private float rollEndDelay = 0.13f;

        private Vector3 rewardCenterPosition;

        private void Awake()
        {
            CacheRewardCenterPosition();
            HideImmediate();
        }

        public IEnumerator PlayBasicReward(RewardPresentationViewData reward, RectTransform target)
        {
            if (reward == null || rewardItem == null) yield break;

            ShowOverlay();
            PrepareReward(reward);

            rewardItem.RectTransform.localScale = Vector3.zero;
            yield return rewardItem.RectTransform
                .DOScale(Vector3.one, rewardPopSeconds)
                .SetEase(Ease.OutBack)
                .SetUpdate(true)
                .WaitForCompletion();

            if (centerHoldSeconds > 0f)
                yield return new WaitForSecondsRealtime(centerHoldSeconds);

            yield return FlyRewardToTarget(target);
            yield return HideOverlay();
        }

        public IEnumerator PlayChestRewards(Sprite chestSprite, List<RewardPresentationViewData> visualPool, List<RewardPresentationViewData> rewards, System.Func<RewardPresentationViewData, RectTransform> targetResolver)
        {
            if (rewards == null || rewards.Count == 0 || rewardItem == null) yield break;

            ShowOverlay();
            yield return PlayChestIntro(chestSprite);

            for (int i = 0; i < rewards.Count; i++)
            {
                RewardPresentationViewData reward = rewards[i];
                RectTransform target = targetResolver != null ? targetResolver(reward) : null;

                yield return PlayRollToReward(visualPool, reward);
                yield return FlyRewardToTarget(target);
            }

            yield return HideOverlay();
        }

        private IEnumerator PlayChestIntro(Sprite chestSprite)
        {
            HideReward();

            if (chestRoot == null) yield break;

            if (chestImage != null)
            {
                chestImage.sprite = chestSprite;
                chestImage.enabled = chestSprite != null;
            }

            chestRoot.gameObject.SetActive(true);
            chestRoot.localScale = Vector3.zero;

            yield return chestRoot
                .DOScale(Vector3.one, chestPopSeconds)
                .SetEase(Ease.OutBack)
                .SetUpdate(true)
                .WaitForCompletion();

            yield return chestRoot
                .DOScale(new Vector3(1.25f, 0.15f, 1f), chestCollapseSeconds)
                .SetEase(Ease.InBack)
                .SetUpdate(true)
                .WaitForCompletion();

            chestRoot.gameObject.SetActive(false);
            chestRoot.localScale = Vector3.one;
        }

        private IEnumerator PlayRollToReward(List<RewardPresentationViewData> visualPool, RewardPresentationViewData finalReward)
        {
            if (finalReward == null) yield break;

            int poolCount = visualPool != null ? visualPool.Count : 0;
            PrepareReward(finalReward);
            rewardItem.RectTransform.localScale = Vector3.one;

            for (int i = 0; i < rollTicks; i++)
            {
                bool isLastTick = i == rollTicks - 1;
                RewardPresentationViewData tickReward = isLastTick || poolCount == 0
                    ? finalReward
                    : visualPool[Random.Range(0, poolCount)];

                rewardItem.Set(tickReward);

                float t = rollTicks <= 1 ? 1f : (float)i / (rollTicks - 1);
                float delay = Mathf.Lerp(rollStartDelay, rollEndDelay, t * t);
                yield return new WaitForSecondsRealtime(delay);
            }

            rewardItem.Set(finalReward);

            if (centerHoldSeconds > 0f)
                yield return new WaitForSecondsRealtime(centerHoldSeconds);
        }

        private IEnumerator FlyRewardToTarget(RectTransform target)
        {
            if (rewardItem == null) yield break;

            RectTransform rewardRect = rewardItem.RectTransform;
            Vector3 targetPosition = target != null
                ? target.position
                : rewardRect.position + Vector3.up * 150f;

            Sequence sequence = DOTween.Sequence().SetUpdate(true);
            sequence.Join(rewardRect.DOMove(targetPosition, flySeconds).SetEase(Ease.InBack));
            sequence.Join(rewardRect.DOScale(Vector3.one * 0.25f, flySeconds).SetEase(Ease.InBack));

            yield return sequence.WaitForCompletion();

            rewardItem.SetActive(false);
            rewardRect.position = rewardCenterPosition;
            rewardRect.localScale = Vector3.one;

            if (target != null)
            {
                target.DOKill();
                target.DOPunchScale(Vector3.one * 0.12f, 0.18f, 8, 0.5f).SetUpdate(true);
            }
        }

        private void ShowOverlay()
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();

            if (overlayGroup != null)
            {
                overlayGroup.DOKill();
                overlayGroup.alpha = 0f;
                overlayGroup.DOFade(1f, overlayFadeSeconds).SetUpdate(true);
                overlayGroup.interactable = true;
                overlayGroup.blocksRaycasts = true;
            }
        }

        private IEnumerator HideOverlay()
        {
            HideReward();

            if (chestRoot != null)
                chestRoot.gameObject.SetActive(false);

            if (overlayGroup != null)
            {
                overlayGroup.DOKill();
                yield return overlayGroup
                    .DOFade(0f, overlayFadeSeconds)
                    .SetUpdate(true)
                    .WaitForCompletion();

                overlayGroup.blocksRaycasts = false;
                overlayGroup.interactable = false;
                yield break;
            }
        }

        private void PrepareReward(RewardPresentationViewData reward)
        {
            CacheRewardCenterPosition();

            rewardItem.Set(reward);
            rewardItem.SetAlpha(1f);
            rewardItem.RectTransform.position = rewardCenterPosition;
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

            if (chestRoot != null)
                chestRoot.gameObject.SetActive(false);

            HideReward();
        }

        private void CacheRewardCenterPosition()
        {
            if (rewardItem != null)
                rewardCenterPosition = rewardItem.RectTransform.position;
        }
    }
}
