using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    public class QuestHUD : MonoBehaviour
    {
        private const float ShowDuration = 0.28f;
        private const float HideDuration = 0.18f;
        private const float PulseHalfDuration = 0.55f;
        private const float PulseScale = 1.09f;

        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text progressText;
        [SerializeField] private TMP_Text rewardText;
        [SerializeField] private Image progressFill;

        private Vector3 visibleScale;
        private Tween transitionTween;
        private Tween pulseTween;
        private QuestStep pendingQuest;
        private int pendingProgress;
        private bool pendingTutorialQuest;
        private string displayedQuestId;
        private bool exiting;
        private bool activatingSelf;

        private void Awake()
        {
            visibleScale = transform.localScale;
            transform.localScale = Vector3.zero;
        }

        private void OnEnable()
        {
            if (activatingSelf || visibleScale == Vector3.zero) return;
            if (pendingQuest == null)
            {
                gameObject.SetActive(false);
                return;
            }

            displayedQuestId = pendingQuest.Id;
            SetContent(pendingQuest, pendingProgress);
            transform.localScale = visibleScale;
            StartPulse();
        }

        private void OnDisable()
        {
            StopTweens();
            exiting = false;
            transform.localScale = visibleScale;
        }

        private void OnDestroy() => StopTweens();

        public RectTransform RewardFlySource
        {
            get
            {
                if (rewardText != null && rewardText.transform is RectTransform rewardRect)
                    return rewardRect;

                return transform as RectTransform;
            }
        }

        public void Show(QuestStep quest, int progress, bool isTutorialQuest)
        {
            if (quest == null)
            {
                Hide();
                return;
            }

            pendingQuest = quest;
            pendingProgress = progress;
            pendingTutorialQuest = isTutorialQuest;
            if (exiting) return;

            if (displayedQuestId == quest.Id)
            {
                SetContent(quest, progress);
                return;
            }

            if (!gameObject.activeInHierarchy && displayedQuestId != null)
            {
                displayedQuestId = quest.Id;
                SetContent(quest, progress);
                return;
            }

            if (displayedQuestId != null && transform.localScale.sqrMagnitude > 0.0001f)
                BeginExit();
            else
                BeginEnter();
        }

        private void SetContent(QuestStep quest, int progress)
        {
            if (titleText == null || progressText == null) return;

            titleText.text = quest.Title;
            progressText.text = $"{Mathf.Min(progress, quest.TargetAmount)} / {quest.TargetAmount}";

            if (rewardText != null)
                rewardText.text = quest.RewardCoins > 0 ? $"+{quest.RewardCoins}" : "";

            if (progressFill != null)
                progressFill.fillAmount = Mathf.Clamp01((float)progress / quest.TargetAmount);
        }

        public void Hide()
        {
            pendingQuest = null;
            if (exiting) return;
            if (!gameObject.activeInHierarchy)
            {
                StopTweens();
                displayedQuestId = null;
                gameObject.SetActive(false);
                return;
            }
            BeginExit();
        }

        private void BeginExit()
        {
            StopTweens();
            exiting = true;
            transitionTween = transform.DOScale(Vector3.zero, HideDuration)
                .SetEase(Ease.InBack)
                .SetUpdate(true)
                .OnComplete(() =>
                {
                    transitionTween = null;
                    exiting = false;
                    displayedQuestId = null;
                    if (pendingQuest != null)
                        BeginEnter();
                    else
                        gameObject.SetActive(false);
                });
        }

        private void BeginEnter()
        {
            if (pendingQuest == null) return;
            StopTweens();
            activatingSelf = true;
            gameObject.SetActive(true);
            activatingSelf = false;
            displayedQuestId = pendingQuest.Id;
            SetContent(pendingQuest, pendingProgress);
            if (pendingTutorialQuest)
                AudioManager.Instance?.PlaySFX(AudioID.TutorialQuestPopup, waitForCooldown: false);
            transform.localScale = Vector3.zero;
            transitionTween = transform.DOScale(visibleScale, ShowDuration)
                .SetEase(Ease.OutBack)
                .SetUpdate(true)
                .OnComplete(() =>
                {
                    transitionTween = null;
                    StartPulse();
                });
        }

        private void StartPulse()
        {
            pulseTween?.Kill();
            if (pendingQuest == null || !gameObject.activeInHierarchy) return;
            pulseTween = transform.DOScale(visibleScale * PulseScale, PulseHalfDuration)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo)
                .SetUpdate(true);
        }

        private void StopTweens()
        {
            transitionTween?.Kill();
            transitionTween = null;
            pulseTween?.Kill();
            pulseTween = null;
        }
    }
}
