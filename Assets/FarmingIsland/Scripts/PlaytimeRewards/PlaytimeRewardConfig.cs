using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    [CreateAssetMenu(menuName = "Farming Island/Playtime Reward Config")]
    public class PlaytimeRewardConfig : ScriptableObject
    {
        [SerializeField] private List<PlaytimeRewardMilestone> milestones = new List<PlaytimeRewardMilestone>();

        public int MilestoneCount => milestones != null ? milestones.Count : 0;

        public PlaytimeRewardMilestone GetMilestone(int index)
        {
            if (milestones == null || index < 0 || index >= milestones.Count)
                return null;

            return milestones[index];
        }
    }
}
