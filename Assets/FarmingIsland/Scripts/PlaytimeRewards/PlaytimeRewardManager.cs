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
        private float activeSeconds;
        private float nextDateCheckTime;
        private int lastReportedSecond = -1;
        private bool initialized;

        public event Action OnStateChanged;
        public event Action<PlaytimeRewardMilestone> OnRewardClaimed;

        public bool IsInitialized => initialized;
        public float ActiveSeconds => activeSeconds;
        public int MilestoneCount => rewardConfig != null ? rewardConfig.MilestoneCount : 0;
        public int NextMilestoneIndex => GetNextUnclaimedMilestoneIndex();
        public int NextTimedMilestoneIndex => GetNextTimedMilestoneIndex();
        public PlaytimeRewardMilestone CurrentMilestone => rewardConfig != null ? rewardConfig.GetMilestone(NextMilestoneIndex) : null;
        public PlaytimeRewardMilestone CurrentTimedMilestone => rewardConfig != null ? rewardConfig.GetMilestone(NextTimedMilestoneIndex) : null;
        public bool AllRewardsClaimed => initialized && rewardConfig != null && rewardConfig.MilestoneCount > 0 && NextMilestoneIndex < 0;

        public bool CanClaimNext
        {
            get
            {
                return GetFirstClaimableMilestoneIndex() >= 0;
            }
        }

        private System.Collections.IEnumerator Start()
        {
            while (IslandManager.Instance == null || !IslandManager.Instance.IsGameDataLoaded)
                yield return null;
            if (IslandManager.Instance == null)
            {
                Debug.LogWarning("PlaytimeRewardManager requires IslandManager in the scene.");
                yield break;
            }

            progress = IslandManager.Instance.LoadPlaytimeRewardProgressData();
            EnsureProgressData();
            ResetSessionProgress();

            IslandManager.Instance.OnSaveGame += SaveProgress;
            initialized = true;
            lastReportedSecond = 0;
            OnStateChanged?.Invoke();
        }

        private void Update()
        {
            if (!initialized || rewardConfig == null || rewardConfig.MilestoneCount == 0) return;

            if (Time.unscaledTime >= nextDateCheckTime)
            {
                nextDateCheckTime = Time.unscaledTime + 1f;
                string previousDate = progress.CurrentDate;
                ResetIfNewDay();
                if (progress.CurrentDate != previousDate)
                    OnStateChanged?.Invoke();
            }

            GamePushService gamePush = GamePushService.Instance;
            if ((gamePush != null && gamePush.IsGameplayPaused)
                || !Application.isFocused)
                return;

            activeSeconds += Time.deltaTime;

            int currentSecond = Mathf.FloorToInt(activeSeconds);
            if (currentSecond == lastReportedSecond) return;

            lastReportedSecond = currentSecond;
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

            int milestoneIndex = GetFirstClaimableMilestoneIndex();
            return TryClaimMilestone(
                milestoneIndex,
                rewardMultiplier: 1,
                out claimedMilestone);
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

        public float GetSecondsUntilMilestone(int index)
        {
            PlaytimeRewardMilestone milestone = GetMilestone(index);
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

        private int GetNextTimedMilestoneIndex()
        {
            if (rewardConfig == null || progress == null || progress.ClaimedMilestoneIndexes == null)
                return -1;

            for (int i = 0; i < rewardConfig.MilestoneCount; i++)
            {
                if (progress.ClaimedMilestoneIndexes.Contains(i))
                    continue;

                PlaytimeRewardMilestone milestone = rewardConfig.GetMilestone(i);
                if (milestone != null && ActiveSeconds < milestone.RequiredSeconds)
                    return i;
            }

            return -1;
        }

        private int GetFirstClaimableMilestoneIndex()
        {
            if (rewardConfig == null || progress == null || progress.ClaimedMilestoneIndexes == null)
                return -1;

            for (int i = 0; i < rewardConfig.MilestoneCount; i++)
            {
                if (CanClaimMilestone(i))
                    return i;
            }

            return -1;
        }

        private void ResetIfNewDay()
        {
            string today = GetTodayKey();
            if (progress.CurrentDate == today) return;

            progress.CurrentDate = today;
            activeSeconds = 0f;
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

            progress.ActiveSeconds = 0f;

            if (string.IsNullOrEmpty(progress.CurrentDate))
                progress.CurrentDate = GetTodayKey();
        }

        private void ResetSessionProgress()
        {
            progress.CurrentDate = GetTodayKey();
            progress.ActiveSeconds = 0f;
            progress.ClaimedMilestoneIndexes.Clear();
            activeSeconds = 0f;
            lastReportedSecond = 0;
        }

        private string GetTodayKey()
        {
            return GamePushService.GetCurrentUtcTime().ToString(
                DateFormat, CultureInfo.InvariantCulture);
        }

        private void SaveProgress(GameData gameData)
        {
            if (gameData == null) return;

            gameData.PlaytimeRewardProgress = new PlaytimeRewardProgressData();
        }

        public PlaytimeRewardMilestone GetMilestone(int index)
        {
            return rewardConfig != null ? rewardConfig.GetMilestone(index) : null;
        }

        public bool IsMilestoneClaimed(int index)
        {
            return progress != null &&
                   progress.ClaimedMilestoneIndexes != null &&
                   progress.ClaimedMilestoneIndexes.Contains(index);
        }

        public bool IsMilestoneUnlocked(int index)
        {
            PlaytimeRewardMilestone milestone = GetMilestone(index);
            return initialized && milestone != null && ActiveSeconds >= milestone.RequiredSeconds;
        }

        public bool CanClaimMilestone(int index)
        {
            PlaytimeRewardMilestone milestone = GetMilestone(index);
            return initialized &&
                   milestone != null &&
                   milestone.HasRewards &&
                   !IsMilestoneClaimed(index) &&
                   ActiveSeconds >= milestone.RequiredSeconds;
        }

        public bool TryClaimMilestone(int index, out PlaytimeRewardMilestone claimedMilestone)
        {
            return TryClaimMilestone(
                index,
                rewardMultiplier: 1,
                out claimedMilestone);
        }

        public bool TryClaimMilestone(
            int index,
            int rewardMultiplier,
            out PlaytimeRewardMilestone claimedMilestone)
        {
            claimedMilestone = null;

            if (!CanClaimMilestone(index)) return false;

            PlaytimeRewardMilestone milestone = rewardConfig.GetMilestone(index);
            if (milestone == null) return false;
            if (!RewardService.CanGrant(
                    milestone.Rewards,
                    rewardMultiplier,
                    showInventoryFullMessage: true))
            {
                return false;
            }

            progress.ClaimedMilestoneIndexes.Add(index);
            GrantRewards(milestone.Rewards, rewardMultiplier);

            claimedMilestone = milestone;

            OnRewardClaimed?.Invoke(claimedMilestone);
            OnStateChanged?.Invoke();
            return true;
        }

        private static void GrantRewards(
            System.Collections.Generic.IReadOnlyList<RewardData> rewards,
            int rewardMultiplier)
        {
            RewardPresentationManager.GrantAndPresent(
                rewards,
                Mathf.Max(1, rewardMultiplier));
        }
    }
}
