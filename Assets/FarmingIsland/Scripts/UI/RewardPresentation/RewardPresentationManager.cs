using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public class RewardPresentationManager : MonoBehaviour
    {
        public static RewardPresentationManager Instance { get; private set; }

        [SerializeField] private RewardPresentationWindow window;

        [Header("Icons")]
        [SerializeField] private Sprite coinsIcon;
        [SerializeField] private Sprite diamondsIcon;
        [SerializeField] private Sprite boosterIcon;
        [SerializeField] private Sprite chestIcon;
        [SerializeField] private Sprite cosmeticFallbackIcon;
        [SerializeField] private Sprite fallbackIcon;

        private readonly Queue<RewardPresentationStep> steps = new Queue<RewardPresentationStep>();
        private readonly List<RewardData> chestRollBuffer = new List<RewardData>(8);
        private readonly List<RewardData> chestResolvedBuffer = new List<RewardData>(8);
        private readonly List<RewardData> chestVisualPoolBuffer = new List<RewardData>(8);
        private readonly List<RewardPresentationViewData> viewDataBuffer = new List<RewardPresentationViewData>(8);
        private readonly List<RewardPresentationViewData> visualPoolViewDataBuffer = new List<RewardPresentationViewData>(8);
        private readonly Dictionary<RewardFlyTargetType, RewardFlyTarget> targets = new Dictionary<RewardFlyTargetType, RewardFlyTarget>();

        private Coroutine playRoutine;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private void Start()
        {
            RegisterExistingTargets();
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public static void GrantAndPresent(RewardData reward)
        {
            if (Instance != null && Instance.window != null)
            {
                Instance.EnqueueGrant(reward);
                return;
            }

            RewardService.Grant(reward);
        }

        public static void GrantAndPresent(IReadOnlyList<RewardData> rewards)
        {
            if (Instance != null && Instance.window != null)
            {
                Instance.EnqueueGrant(rewards);
                return;
            }

            RewardService.Grant(rewards);
        }

        public static bool PresentChestAndGrant(ChestData chest, List<RewardData> resolvedRewards = null)
        {
            if (Instance == null || Instance.window == null)
                return false;

            return Instance.EnqueueChest(chest, resolvedRewards);
        }

        public void RegisterTarget(RewardFlyTarget target)
        {
            if (target == null || target.TargetType == RewardFlyTargetType.None)
                return;

            targets[target.TargetType] = target;
        }

        public void UnregisterTarget(RewardFlyTarget target)
        {
            if (target == null || target.TargetType == RewardFlyTargetType.None)
                return;

            if (targets.TryGetValue(target.TargetType, out RewardFlyTarget registeredTarget) && registeredTarget == target)
                targets.Remove(target.TargetType);
        }

        private void EnqueueGrant(RewardData reward)
        {
            if (reward == null || !reward.IsValid) return;

            if (reward.Type == RewardType.Chest)
            {
                EnqueueChest(reward.Chest);
                return;
            }

            RewardData resolvedReward = RewardService.GrantAndResolve(reward);
            if (resolvedReward != null)
                steps.Enqueue(RewardPresentationStep.Basic(resolvedReward));

            StartPlaying();
        }

        private void EnqueueGrant(IReadOnlyList<RewardData> rewards)
        {
            if (rewards == null) return;

            for (int i = 0; i < rewards.Count; i++)
                EnqueueGrant(rewards[i]);
        }

        private bool EnqueueChest(ChestData chest, List<RewardData> resolvedRewardsOutput = null)
        {
            if (chest == null || !chest.HasRewards) return false;

            resolvedRewardsOutput?.Clear();

            chest.RollRewards(chestRollBuffer);
            if (chestRollBuffer.Count == 0) return false;

            RewardService.GrantNonChestAndResolve(chestRollBuffer, chestResolvedBuffer);
            if (chestResolvedBuffer.Count == 0) return false;

            List<RewardData> resolvedRewards = new List<RewardData>(chestResolvedBuffer);
            if (resolvedRewardsOutput != null)
                resolvedRewardsOutput.AddRange(resolvedRewards);

            List<RewardData> visualPool = new List<RewardData>();
            chest.GetVisualRewardPool(chestVisualPoolBuffer);

            for (int i = 0; i < chestVisualPoolBuffer.Count; i++)
            {
                RewardData reward = chestVisualPoolBuffer[i];
                if (reward != null && reward.Type != RewardType.Chest)
                    visualPool.Add(reward);
            }

            steps.Enqueue(RewardPresentationStep.ForChest(chest, resolvedRewards, visualPool));
            StartPlaying();
            return true;
        }

        private void StartPlaying()
        {
            if (playRoutine == null)
                playRoutine = StartCoroutine(PlayQueue());
        }

        private IEnumerator PlayQueue()
        {
            while (steps.Count > 0)
            {
                RewardPresentationStep step = steps.Dequeue();

                if (step.IsChest)
                    yield return PlayChest(step);
                else
                    yield return PlayBasic(step.Reward);
            }

            playRoutine = null;
        }

        private IEnumerator PlayBasic(RewardData reward)
        {
            RewardPresentationViewData viewData = CreateViewData(reward);
            if (viewData == null) yield break;

            RectTransform target = GetTarget(viewData.TargetType);

            yield return window.PlayBasicReward(viewData, target);
        }

        private IEnumerator PlayChest(RewardPresentationStep step)
        {
            viewDataBuffer.Clear();
            visualPoolViewDataBuffer.Clear();

            for (int i = 0; i < step.Rewards.Count; i++)
            {
                RewardPresentationViewData viewData = CreateViewData(step.Rewards[i]);
                if (viewData != null)
                    viewDataBuffer.Add(viewData);
            }

            for (int i = 0; i < step.VisualPool.Count; i++)
            {
                RewardPresentationViewData viewData = CreateViewData(step.VisualPool[i]);
                if (viewData != null)
                    visualPoolViewDataBuffer.Add(viewData);
            }

            yield return window.PlayChestRewards(
                chestIcon,
                visualPoolViewDataBuffer,
                viewDataBuffer,
                reward => GetTarget(reward.TargetType)
            );
        }

        private RewardPresentationViewData CreateViewData(RewardData reward)
        {
            if (reward == null || !reward.IsValid) return null;

            return new RewardPresentationViewData(
                reward,
                GetIcon(reward),
                GetAmountText(reward),
                GetTargetType(reward)
            );
        }

        private Sprite GetIcon(RewardData reward)
        {
            switch (reward.Type)
            {
                case RewardType.Coins:
                    return coinsIcon != null ? coinsIcon : fallbackIcon;

                case RewardType.Diamonds:
                    return diamondsIcon != null ? diamondsIcon : fallbackIcon;

                case RewardType.Booster:
                    return boosterIcon != null ? boosterIcon : fallbackIcon;

                case RewardType.Chest:
                    return chestIcon != null ? chestIcon : fallbackIcon;

                case RewardType.CosmeticItem:
                    return GetCosmeticIcon(reward) ?? cosmeticFallbackIcon ?? fallbackIcon;

                default:
                    return fallbackIcon;
            }
        }

        private Sprite GetCosmeticIcon(RewardData reward)
        {
            CustomizationManager manager = CustomizationManager.Instance;
            if (manager == null) return null;

            CustomizationItem item = manager.GetItem(reward.CosmeticItemId);
            return item != null ? item.icon : null;
        }

        private string GetAmountText(RewardData reward)
        {
            switch (reward.Type)
            {
                case RewardType.Coins:
                case RewardType.Diamonds:
                    return reward.Amount.ToAbbreviatedString();

                case RewardType.Booster:
                    return $"x{reward.BoosterMultiplier:0.#}";

                default:
                    return string.Empty;
            }
        }

        private RewardFlyTargetType GetTargetType(RewardData reward)
        {
            switch (reward.Type)
            {
                case RewardType.Coins:
                    return RewardFlyTargetType.Coins;

                case RewardType.Diamonds:
                    return RewardFlyTargetType.Diamonds;

                case RewardType.Booster:
                    return RewardFlyTargetType.Booster;

                case RewardType.CosmeticItem:
                    return RewardFlyTargetType.Customization;

                case RewardType.Chest:
                    return RewardFlyTargetType.RewardHub;

                default:
                    return RewardFlyTargetType.None;
            }
        }

        private RectTransform GetTarget(RewardFlyTargetType targetType)
        {
            if (targetType == RewardFlyTargetType.None)
                return null;

            if (targets.TryGetValue(targetType, out RewardFlyTarget target) && target != null)
                return target.TargetRect;

            return null;
        }

        private void RegisterExistingTargets()
        {
            RewardFlyTarget[] existingTargets = FindObjectsByType<RewardFlyTarget>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < existingTargets.Length; i++)
                RegisterTarget(existingTargets[i]);
        }

        private class RewardPresentationStep
        {
            public bool IsChest { get; private set; }
            public ChestData Chest { get; private set; }
            public RewardData Reward { get; private set; }
            public List<RewardData> Rewards { get; private set; }
            public List<RewardData> VisualPool { get; private set; }

            public static RewardPresentationStep Basic(RewardData reward)
            {
                return new RewardPresentationStep
                {
                    Reward = reward,
                    Rewards = new List<RewardData>(0),
                    VisualPool = new List<RewardData>(0)
                };
            }

            public static RewardPresentationStep ForChest(ChestData chest, List<RewardData> rewards, List<RewardData> visualPool)
            {
                return new RewardPresentationStep
                {
                    IsChest = true,
                    Chest = chest,
                    Rewards = rewards ?? new List<RewardData>(0),
                    VisualPool = visualPool ?? new List<RewardData>(0)
                };
            }
        }
    }
}
