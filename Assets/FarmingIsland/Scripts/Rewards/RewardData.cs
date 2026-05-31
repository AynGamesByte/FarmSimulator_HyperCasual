using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    [System.Serializable]
    public class RewardData
    {
        [SerializeField] private RewardType type;
        [SerializeField, Min(1)] private int amount = 1;

        public RewardType Type => type;
        public int Amount => amount;
        public bool IsValid => amount > 0;

        public RewardData()
        {
        }

        public RewardData(RewardType type, int amount)
        {
            this.type = type;
            this.amount = Mathf.Max(1, amount);
        }
    }
}
