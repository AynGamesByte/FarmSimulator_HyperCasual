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

        private void Start()
        {
            if (IslandManager.Instance == null)
            {
                Debug.LogWarning("DailyLoginManager requires IslandManager in the scene.");
                return;
            }

            progress = IslandManager.Instance.LoadDailyLoginProgressData();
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
            claimedDay = null;

            if (!CanClaimToday) return false;

            DailyLoginRewardDay rewardDay = CurrentRewardDay;
            if (rewardDay == null || !rewardDay.HasRewards) return false;

            RewardService.Grant(rewardDay.Rewards);

            claimedDay = rewardDay;
            progress.LastClaimDate = GetTodayKey();
            progress.CurrentDayIndex = GetNextDayIndex();

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlaySFX(AudioID.Cash);

            OnRewardClaimed?.Invoke(claimedDay);
            OnStateChanged?.Invoke();
            return true;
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
            return DateTime.Now.ToString(DateFormat, CultureInfo.InvariantCulture);
        }

        private void SaveProgress(GameData gameData)
        {
            if (gameData == null) return;

            if (progress == null)
                progress = new DailyLoginProgressData();

            gameData.DailyLoginProgress = progress;
        }
    }
}
