using System;
using System.Globalization;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public class PlaytimeRewardManager : MonoBehaviour
    {
        [SerializeField] private PlaytimeRewardConfig rewardConfig;

        private const string DateFormat = "yyyy-MM-dd";

        private PlaytimeRewardProgressData progress;
        private int lastReportedSecond = -1;
        private bool initialized;

        public event Action OnStateChanged;
        public event Action<PlaytimeRewardMilestone> OnRewardClaimed;

        public bool IsInitialized => initialized;
        public float ActiveSeconds => progress != null ? progress.ActiveSeconds : 0f;
        public int NextMilestoneIndex => GetNextUnclaimedMilestoneIndex();
        public PlaytimeRewardMilestone CurrentMilestone => rewardConfig != null ? rewardConfig.GetMilestone(NextMilestoneIndex) : null;
        public bool AllRewardsClaimed => initialized && rewardConfig != null && rewardConfig.MilestoneCount > 0 && NextMilestoneIndex < 0;

        public bool CanClaimNext
        {
            get
            {
                PlaytimeRewardMilestone milestone = CurrentMilestone;
                return initialized &&
                       milestone != null &&
                       milestone.HasRewards &&
                       ActiveSeconds >= milestone.RequiredSeconds;
            }
        }

        private void Start()
        {
            if (IslandManager.Instance == null)
            {
                Debug.LogWarning("PlaytimeRewardManager requires IslandManager in the scene.");
                return;
            }

            progress = IslandManager.Instance.LoadPlaytimeRewardProgressData();
            EnsureProgressData();
            ResetIfNewDay();

            IslandManager.Instance.OnSaveGame += SaveProgress;
            initialized = true;
            lastReportedSecond = Mathf.FloorToInt(progress.ActiveSeconds);
            OnStateChanged?.Invoke();
        }

        private void Update()
        {
            if (!initialized || rewardConfig == null || rewardConfig.MilestoneCount == 0) return;

            progress.ActiveSeconds += Time.unscaledDeltaTime;

            int currentSecond = Mathf.FloorToInt(progress.ActiveSeconds);
            if (currentSecond == lastReportedSecond) return;

            lastReportedSecond = currentSecond;
            ResetIfNewDay();
            OnStateChanged?.Invoke();
        }

        private void OnDestroy()
        {
            if (IslandManager.Instance != null)
                IslandManager.Instance.OnSaveGame -= SaveProgress;
        }

        public bool TryClaimNext(out PlaytimeRewardMilestone claimedMilestone)
        {
            claimedMilestone = null;

            if (!CanClaimNext) return false;

            int milestoneIndex = NextMilestoneIndex;
            PlaytimeRewardMilestone milestone = rewardConfig.GetMilestone(milestoneIndex);
            if (milestone == null) return false;

            RewardService.Grant(milestone.Rewards);
            progress.ClaimedMilestoneIndexes.Add(milestoneIndex);

            claimedMilestone = milestone;

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlaySFX(AudioID.Cash);

            OnRewardClaimed?.Invoke(claimedMilestone);
            OnStateChanged?.Invoke();
            return true;
        }

        public float GetProgress01()
        {
            PlaytimeRewardMilestone milestone = CurrentMilestone;
            if (milestone == null || milestone.RequiredSeconds <= 0) return 1f;

            return Mathf.Clamp01(ActiveSeconds / milestone.RequiredSeconds);
        }

        public float GetSecondsUntilCurrentMilestone()
        {
            PlaytimeRewardMilestone milestone = CurrentMilestone;
            if (milestone == null) return 0f;

            return Mathf.Max(0f, milestone.RequiredSeconds - ActiveSeconds);
        }

        private int GetNextUnclaimedMilestoneIndex()
        {
            if (rewardConfig == null || progress == null || progress.ClaimedMilestoneIndexes == null)
                return -1;

            for (int i = 0; i < rewardConfig.MilestoneCount; i++)
            {
                if (!progress.ClaimedMilestoneIndexes.Contains(i))
                    return i;
            }

            return -1;
        }

        private void ResetIfNewDay()
        {
            string today = GetTodayKey();
            if (progress.CurrentDate == today) return;

            progress.CurrentDate = today;
            progress.ActiveSeconds = 0f;
            progress.ClaimedMilestoneIndexes.Clear();
            lastReportedSecond = 0;
        }

        private void EnsureProgressData()
        {
            if (progress == null)
                progress = new PlaytimeRewardProgressData();

            if (progress.ClaimedMilestoneIndexes == null)
                progress.ClaimedMilestoneIndexes = new System.Collections.Generic.List<int>();

            if (string.IsNullOrEmpty(progress.CurrentDate))
                progress.CurrentDate = GetTodayKey();
        }

        private string GetTodayKey()
        {
            return DateTime.Now.ToString(DateFormat, CultureInfo.InvariantCulture);
        }

        private void SaveProgress(GameData gameData)
        {
            if (gameData == null) return;

            EnsureProgressData();
            gameData.PlaytimeRewardProgress = progress;
        }
    }
}
