using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public class DailyQuestHud : MonoBehaviour
    {
        [SerializeField] private DailyQuestManager dailyQuestManager;
        [SerializeField] private GameObject root;
        [SerializeField] private ScaleVisibility rootVisibility;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI questsText;
        [SerializeField, Min(1)] private int maxVisibleQuests = 5;
        [SerializeField] private bool hideWhenUnavailable = true;
        [SerializeField, Min(0f)] private float initialShowDelay = 5f;

        private readonly StringBuilder builder = new StringBuilder(192);
        private bool subscribed;
        private bool delayElapsed;
        private bool rootRequestedVisible;
        private float showAtRealtime;
        private Coroutine showDelayCoroutine;

        private void Awake()
        {
            showAtRealtime = Time.realtimeSinceStartup + initialShowDelay;
            delayElapsed = initialShowDelay <= 0f;
        }

        private void OnEnable()
        {
            EnsureManager();
            Subscribe();
            LocalizationManager.LanguageChanged += OnLanguageChanged;
            Refresh();

            if (!delayElapsed)
                showDelayCoroutine = StartCoroutine(ShowAfterInitialDelay());
        }

        private void Start()
        {
            EnsureManager();
            Subscribe();
            Refresh();
        }

        private void OnDisable()
        {
            if (showDelayCoroutine != null)
            {
                StopCoroutine(showDelayCoroutine);
                showDelayCoroutine = null;
            }

            Unsubscribe();
            LocalizationManager.LanguageChanged -= OnLanguageChanged;
        }

        private void OnDestroy()
        {
            Unsubscribe();
        }

        public void Refresh()
        {
            EnsureManager();

            if (dailyQuestManager == null || !dailyQuestManager.IsInitialized || dailyQuestManager.ActiveQuestCount == 0)
            {
                SetRootVisible(!hideWhenUnavailable);
                SetText(titleText, LocalizationManager.Tr("ui.daily_quests.hud_title", "> DAILY QUESTS"));
                SetText(questsText, "");
                return;
            }

            SetText(titleText, LocalizationManager.Tr("ui.daily_quests.hud_title", "> DAILY QUESTS"));
            string questLines = GetQuestLines();

            if (string.IsNullOrEmpty(questLines))
            {
                SetRootVisible(!hideWhenUnavailable);
                SetText(questsText, "");
                return;
            }

            SetRootVisible(true);
            SetText(questsText, questLines);
        }

        private string GetQuestLines()
        {
            builder.Clear();

            int visibleCount = 0;
            for (int i = 0; i < dailyQuestManager.ActiveQuestCount && visibleCount < maxVisibleQuests; i++)
            {
                DailyQuestDefinition definition = dailyQuestManager.GetDefinition(i);
                DailyQuestSaveData questData = dailyQuestManager.GetQuestData(i);
                if (definition == null || questData == null) continue;
                if (dailyQuestManager.IsQuestComplete(i)) continue;

                int targetAmount = dailyQuestManager.GetTargetAmount(i);

                if (builder.Length > 0)
                    builder.AppendLine();

                builder.Append(GetQuestMarker(i, questData));
                builder.Append(' ');
                builder.Append(dailyQuestManager.GetQuestTitle(i));
                builder.Append(" (");
                builder.Append(Mathf.Min(questData.CurrentProgress, targetAmount));
                builder.Append('/');
                builder.Append(targetAmount);
                builder.Append(')');
                visibleCount++;
            }

            return builder.ToString();
        }

        private string GetQuestMarker(int index, DailyQuestSaveData questData)
        {
            if (questData.RewardClaimed)
                return "\u2713";

            if (dailyQuestManager.CanClaimQuestReward(index))
                return "!";

            return "\u2022";
        }

        private void EnsureManager()
        {
            if (dailyQuestManager == null)
                dailyQuestManager = FindFirstObjectByType<DailyQuestManager>();
        }

        private void Subscribe()
        {
            if (subscribed || dailyQuestManager == null) return;

            dailyQuestManager.OnStateChanged += Refresh;
            dailyQuestManager.OnQuestRewardClaimed += HandleQuestRewardClaimed;
            dailyQuestManager.OnCompletionRewardClaimed += Refresh;
            subscribed = true;
        }

        private void Unsubscribe()
        {
            if (!subscribed || dailyQuestManager == null) return;

            dailyQuestManager.OnStateChanged -= Refresh;
            dailyQuestManager.OnQuestRewardClaimed -= HandleQuestRewardClaimed;
            dailyQuestManager.OnCompletionRewardClaimed -= Refresh;
            subscribed = false;
        }

        private void HandleQuestRewardClaimed(int questIndex)
        {
            Refresh();
        }

        private void OnLanguageChanged(GameLanguage _)
        {
            Refresh();
        }

        private IEnumerator ShowAfterInitialDelay()
        {
            float remaining = showAtRealtime - Time.realtimeSinceStartup;
            if (remaining > 0f)
                yield return new WaitForSecondsRealtime(remaining);

            delayElapsed = true;
            showDelayCoroutine = null;
            SetRootVisible(rootRequestedVisible);
        }

        private void SetRootVisible(bool visible)
        {
            rootRequestedVisible = visible;

            if (rootVisibility != null)
            {
                rootVisibility.SetVisible(delayElapsed && visible, !delayElapsed || !visible);
            }
            else if (root != null && root != gameObject)
            {
                root.SetActive(delayElapsed && visible);
            }
        }

        private void SetText(TextMeshProUGUI text, string value)
        {
            if (text != null)
                text.text = value;
        }
    }
}
