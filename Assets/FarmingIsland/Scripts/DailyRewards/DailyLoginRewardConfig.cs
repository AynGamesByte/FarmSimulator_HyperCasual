using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    [CreateAssetMenu(menuName = "Farming Island/Daily Login Reward Config")]
    public class DailyLoginRewardConfig : ScriptableObject
    {
        [SerializeField] private List<DailyLoginRewardDay> days = new List<DailyLoginRewardDay>();

        public int DayCount => days != null ? days.Count : 0;

        public DailyLoginRewardDay GetDay(int dayIndex)
        {
            if (days == null || days.Count == 0) return null;

            int clampedIndex = Mathf.Clamp(dayIndex, 0, days.Count - 1);
            return days[clampedIndex];
        }
    }
}
