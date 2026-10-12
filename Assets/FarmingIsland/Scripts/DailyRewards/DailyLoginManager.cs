using System;
using System.Globalization;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public class DailyLoginManager : MonoBehaviour
    {
        [SerializeField] private DailyLoginRewardConfig rewardConfig;

        private const string DateFormat = "yyyy-MM-dd";

        private DailyLoginProgressData progress;
        private bool initialized;

        public event Action OnStateChanged;
        public event Action<DailyLoginRewardDay> OnRewardClaimed;

        public bool IsInitialized => initialized;
        public int DayCount => rewardConfig != null ? rewardConfig.DayCount : 0;
        public bool HasClaimedToday => IsClaimedToday();
        public bool CanClaimToday
        {
            get
            {
                DailyLoginRewardDay rewardDay = CurrentRewardDay;
                return initialized &&
                       rewardConfig != null &&
                       rewardConfig.DayCount > 0 &&
                       rewardDay != null &&
                       rewardDay.HasRewards &&
                       !IsClaimedToday();
            }
        }
        public int CurrentDayIndex => progress != null ? progress.CurrentDayIndex : 0;
        public int CurrentDayNumber => CurrentDayIndex + 1;
        public DailyLoginRewardDay CurrentRewardDay => rewardConfig != null ? rewardConfig.GetDay(CurrentDayIndex) : null;

        private System.Collections.IEnumerator Start()
        {
            while (IslandManager.Instance == null || !IslandManager.Instance.IsGameDataLoaded)
                yield return null;
            if (IslandManager.Instance == null)
            {
                Debug.LogWarning("DailyLoginManager requires IslandManager in the scene.");
                yield break;
            }

            progress = IslandManager.Instance.LoadDailyLoginProgressData();
            EnsureProgressData();
            ClampDayIndex();

            IslandManager.Instance.OnSaveGame += SaveProgress;
            initialized = true;
            OnStateChanged?.Invoke();
        }

        private void OnDestroy()
        {
            if (IslandManager.Instance != null)
                IslandManager.Instance.OnSaveGame -= SaveProgress;
        }

        public bool TryClaimToday(out DailyLoginRewardDay claimedDay)
        {
            return TryClaimToday(
                rewardMultiplier: 1,
                out claimedDay);
        }

        public bool TryClaimToday(
            int rewardMultiplier,
            out DailyLoginRewardDay claimedDay)
        {
            claimedDay = null;

            if (!CanClaimToday) return false;

            DailyLoginRewardDay rewardDay = CurrentRewardDay;
            if (rewardDay == null || !rewardDay.HasRewards) return false;
            if (!RewardService.CanGrant(
                    rewardDay.Rewards,
                    rewardMultiplier,
                    showInventoryFullMessage: true))
            {
                return false;
            }

            claimedDay = rewardDay;
            progress.LastClaimDate = GetTodayKey();
            progress.CurrentDayIndex = GetNextDayIndex();
            GrantRewards(rewardDay.Rewards, rewardMultiplier);

            OnRewardClaimed?.Invoke(claimedDay);
            OnStateChanged?.Invoke();
            return true;
        }

        public DailyLoginRewardDay GetDay(int dayIndex)
        {
            return rewardConfig != null ? rewardConfig.GetDay(dayIndex) : null;
        }

        public bool IsDayClaimed(int dayIndex)
        {
            return initialized &&
                   rewardConfig != null &&
                   dayIndex >= 0 &&
                   dayIndex < CurrentDayIndex;
        }

        public bool IsTimerDay(int dayIndex)
        {
            return initialized &&
                   rewardConfig != null &&
                   IsClaimedToday() &&
                   dayIndex == CurrentDayIndex;
        }

        public bool CanClaimDay(int dayIndex)
        {
            DailyLoginRewardDay rewardDay = GetDay(dayIndex);
            return initialized &&
                   rewardConfig != null &&
                   rewardDay != null &&
                   rewardDay.HasRewards &&
                   dayIndex == CurrentDayIndex &&
                   !IsClaimedToday();
        }

        public bool TryClaimDay(int dayIndex, out DailyLoginRewardDay claimedDay)
        {
            claimedDay = null;

            if (!CanClaimDay(dayIndex)) return false;

            return TryClaimToday(out claimedDay);
        }

        public bool TryClaimDay(
            int dayIndex,
            int rewardMultiplier,
            out DailyLoginRewardDay claimedDay)
        {
            claimedDay = null;

            if (!CanClaimDay(dayIndex)) return false;

            return TryClaimToday(rewardMultiplier, out claimedDay);
        }

        public float GetSecondsUntilDailyReset()
        {
            DateTime now = GamePushService.GetCurrentUtcTime();
            TimeSpan remaining = now.Date.AddDays(1d) - now;
            return Mathf.Max(0f, (float)remaining.TotalSeconds);
        }

        private bool IsClaimedToday()
        {
            return progress != null && progress.LastClaimDate == GetTodayKey();
        }

        private int GetNextDayIndex()
        {
            if (rewardConfig == null || rewardConfig.DayCount <= 0) return 0;
            return (progress.CurrentDayIndex + 1) % rewardConfig.DayCount;
        }

        private void EnsureProgressData()
        {
            if (progress == null)
                progress = new DailyLoginProgressData();

            if (string.IsNullOrEmpty(progress.LastClaimDate))
                progress.LastClaimDate = string.Empty;
        }

        private void ClampDayIndex()
        {
            if (progress == null) return;
            if (rewardConfig == null || rewardConfig.DayCount <= 0)
            {
                progress.CurrentDayIndex = 0;
                return;
            }

            if (progress.CurrentDayIndex < 0 || progress.CurrentDayIndex >= rewardConfig.DayCount)
                progress.CurrentDayIndex = 0;
        }

        private string GetTodayKey()
        {
            return GamePushService.GetCurrentUtcTime().ToString(
                DateFormat, CultureInfo.InvariantCulture);
        }

        private void SaveProgress(GameData gameData)
        {
            if (gameData == null) return;

            EnsureProgressData();
            gameData.DailyLoginProgress = progress;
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
