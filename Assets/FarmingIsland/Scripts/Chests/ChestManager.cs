using System;
using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public class ChestManager : MonoBehaviour
    {
        public static ChestManager Instance { get; private set; }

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
                OnChestOpened?.Invoke(chest, new List<RewardData>(resolvedRewardBuffer));

                if (AudioManager.Instance != null)
                    AudioManager.Instance.PlaySFX(AudioID.Cash);

                return true;
            }

            Debug.LogWarning("Chest reward presentation is not configured.");
            return false;
        }

        public void OpenChestFromButton(ChestData chest)
        {
            OpenChest(chest);
        }
    }
}
