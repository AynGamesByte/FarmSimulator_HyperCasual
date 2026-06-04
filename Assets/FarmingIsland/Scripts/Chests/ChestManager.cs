using System;
using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public class ChestManager : MonoBehaviour
    {
        public static ChestManager Instance { get; private set; }

        [SerializeField] private ChestOpenWindow chestOpenWindow;

        private readonly List<RewardData> rollBuffer = new List<RewardData>();
        private readonly List<RewardData> resolvedRewardBuffer = new List<RewardData>();

        public event Action<ChestData, IReadOnlyList<RewardData>> OnChestOpened;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public bool OpenChest(ChestData chest)
        {
            if (chest == null || !chest.HasRewards) return false;

            if (RewardPresentationManager.PresentChestAndGrant(chest, resolvedRewardBuffer))
            {
                List<RewardData> presentedRewards = new List<RewardData>(resolvedRewardBuffer);
                OnChestOpened?.Invoke(chest, presentedRewards);

                if (AudioManager.Instance != null)
                    AudioManager.Instance.PlaySFX(AudioID.Cash);

                return true;
            }

            chest.RollRewards(rollBuffer);
            if (rollBuffer.Count == 0) return false;

            RewardService.GrantAndResolve(rollBuffer, resolvedRewardBuffer);
            if (resolvedRewardBuffer.Count == 0) return false;

            List<RewardData> fallbackRewards = new List<RewardData>(resolvedRewardBuffer);

            chestOpenWindow?.Show(chest, fallbackRewards);
            OnChestOpened?.Invoke(chest, fallbackRewards);

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlaySFX(AudioID.Cash);

            return true;
        }

        public void OpenChestFromButton(ChestData chest)
        {
            OpenChest(chest);
        }
    }
}
