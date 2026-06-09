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
        private readonly List<RewardPresentationViewData> viewDataBuffer = new List<RewardPresentationViewData>(8);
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
                Instance.EnqueueGrant(reward, null, true);
                return;
            }

            RewardService.Grant(reward);
        }

        public static void GrantAndPresentFrom(RewardData reward, RectTransform source)
        {
            if (Instance != null && Instance.window != null)
            {
                Instance.EnqueueGrant(reward, source, false);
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

        private void EnqueueGrant(RewardData reward, RectTransform source, bool showOverlay)
        {
            if (reward == null || !reward.IsValid) return;

            if (reward.Type == RewardType.Chest)
            {
                EnqueueChest(reward.Chest);
                return;
            }

            RewardData resolvedReward = RewardService.GrantAndResolve(reward);
            if (resolvedReward != null)
                steps.Enqueue(RewardPresentationStep.Basic(resolvedReward, source, showOverlay));

            StartPlaying();
        }

        private void EnqueueGrant(IReadOnlyList<RewardData> rewards)
        {
            if (rewards == null) return;

            for (int i = 0; i < rewards.Count; i++)
                EnqueueGrant(rewards[i], null, true);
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

            steps.Enqueue(RewardPresentationStep.ForChest(resolvedRewards));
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
                    yield return PlayBasic(step.Reward, step.Source, step.ShowOverlay);
            }

            playRoutine = null;
        }

        private IEnumerator PlayBasic(RewardData reward, RectTransform source, bool showOverlay)
        {
            RewardPresentationViewData viewData = CreateViewData(reward);
            if (viewData == null) yield break;

            RectTransform target = GetTarget(viewData.TargetType);

            yield return window.PlayBasicReward(viewData, target, source, showOverlay);
        }

        private IEnumerator PlayChest(RewardPresentationStep step)
        {
            viewDataBuffer.Clear();

            for (int i = 0; i < step.Rewards.Count; i++)
            {
                RewardPresentationViewData viewData = CreateViewData(step.Rewards[i]);
                if (viewData != null)
                    viewDataBuffer.Add(viewData);
            }

            yield return window.PlayChestRewards(
                chestIcon,
                null,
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
                GetTitleText(reward),
                GetAmountText(reward),
                reward.Rarity,
                GetTargetType(reward)
            );
        }

        private string GetTitleText(RewardData reward)
        {
            switch (reward.Type)
            {
                case RewardType.Coins:
                    return LocalizationManager.Tr("reward.title.coins", "\u041c\u043e\u043d\u0435\u0442\u044b");

                case RewardType.Diamonds:
                    return LocalizationManager.Tr("reward.title.diamonds", "\u0410\u043b\u043c\u0430\u0437\u044b");

                case RewardType.Booster:
                    return BoosterText.GetName(reward.BoosterType);

                case RewardType.Chest:
                    return reward.Chest != null
                        ? reward.Chest.DisplayName
                        : LocalizationManager.Tr("reward.chest", "\u0421\u0443\u043d\u0434\u0443\u043a");

                case RewardType.CosmeticItem:
                    return GetCosmeticItemName(reward.CosmeticItemId);

                default:
                    return RewardText.Format(reward);
            }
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

        private string GetCosmeticItemName(string itemId)
        {
            CustomizationManager manager = CustomizationManager.Instance;
            if (manager == null) return itemId;

            CustomizationItem item = manager.GetItem(itemId);
            return item != null ? item.DisplayName : itemId;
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
            public RewardData Reward { get; private set; }
            public RectTransform Source { get; private set; }
            public bool ShowOverlay { get; private set; } = true;
            public List<RewardData> Rewards { get; private set; }

            public static RewardPresentationStep Basic(RewardData reward, RectTransform source, bool showOverlay)
            {
                return new RewardPresentationStep
                {
                    Reward = reward,
                    Source = source,
                    ShowOverlay = showOverlay,
                    Rewards = new List<RewardData>(0)
                };
            }

            public static RewardPresentationStep ForChest(List<RewardData> rewards)
            {
                return new RewardPresentationStep
                {
                    IsChest = true,
                    Rewards = rewards ?? new List<RewardData>(0)
                };
            }
        }
    }
}
