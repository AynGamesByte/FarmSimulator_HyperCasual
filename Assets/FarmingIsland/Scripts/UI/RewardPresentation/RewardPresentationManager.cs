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
        [SerializeField] private Sprite experienceIcon;
        [SerializeField] private Sprite cosmeticFallbackIcon;
        [SerializeField] private Sprite fallbackIcon;

        private readonly Queue<RewardPresentationStep> steps = new Queue<RewardPresentationStep>();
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
            GrantAndPresent(rewards, 1);
        }

        public static void GrantAndPresent(
            IReadOnlyList<RewardData> rewards,
            int grantCount)
        {
            if (Instance != null && Instance.window != null)
            {
                Instance.EnqueueGrant(rewards, grantCount);
                return;
            }

            GrantRewards(rewards, grantCount, null);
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

        /// <summary>
        /// Gets an icon explicitly configured for a reward type. Unlike the
        /// reward reveal, it deliberately does not substitute a generic icon
        /// when an icon is absent.
        /// </summary>
        public Sprite GetConfiguredIconForReward(RewardData reward)
        {
            if (reward == null)
                return null;

            switch (reward.Type)
            {
                case RewardType.Coins:
                    return coinsIcon;

                case RewardType.Diamonds:
                    return diamondsIcon;

                case RewardType.Item:
                    return reward.Item != null ? reward.Item.Icon : null;

                case RewardType.Experience:
                    return experienceIcon;

                case RewardType.CosmeticItem:
                    return GetCosmeticIcon(reward) ?? cosmeticFallbackIcon;

                default:
                    return null;
            }
        }

        private void EnqueueGrant(RewardData reward, RectTransform source, bool showOverlay)
        {
            if (reward == null || !reward.IsValid) return;

            RewardData resolvedReward = RewardService.GrantAndResolve(reward);
            if (resolvedReward != null)
                steps.Enqueue(RewardPresentationStep.Basic(resolvedReward, source, showOverlay));

            StartPlaying();
        }

        private void EnqueueGrant(
            IReadOnlyList<RewardData> rewards,
            int grantCount)
        {
            if (rewards == null) return;

            var resolvedRewards = new List<RewardData>();
            GrantRewards(rewards, grantCount, resolvedRewards);

            if (resolvedRewards.Count == 0)
                return;

            if (TryCreateCoreResourceBatch(
                    resolvedRewards,
                    out List<RewardPresentationViewData> batchRewards))
            {
                steps.Enqueue(RewardPresentationStep.Batch(batchRewards));
            }
            else
            {
                for (int i = 0; i < resolvedRewards.Count; i++)
                {
                    steps.Enqueue(RewardPresentationStep.Basic(
                        resolvedRewards[i],
                        null,
                        true));
                }
            }

            StartPlaying();
        }

        private static void GrantRewards(
            IReadOnlyList<RewardData> rewards,
            int grantCount,
            List<RewardData> resolvedRewards)
        {
            if (rewards == null) return;

            int safeGrantCount = Mathf.Max(1, grantCount);
            for (int pass = 0; pass < safeGrantCount; pass++)
            {
                for (int i = 0; i < rewards.Count; i++)
                {
                    RewardData reward = rewards[i];
                    if (reward == null) continue;

                    // Quantity rewards are granted and presented once at the
                    // multiplied amount. Cosmetic rewards remain separate:
                    // a second grant may become duplicate compensation.
                    bool quantityReward = reward.Type == RewardType.Coins
                        || reward.Type == RewardType.Diamonds
                        || reward.Type == RewardType.Item
                        || reward.Type == RewardType.Experience;
                    if (quantityReward && pass > 0) continue;

                    RewardData toGrant = quantityReward && safeGrantCount > 1
                        ? reward.WithMultipliedAmount(safeGrantCount)
                        : reward;
                    RewardData resolved = RewardService.GrantAndResolve(toGrant);
                    if (resolved != null)
                        resolvedRewards?.Add(resolved);
                }
            }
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

                if (step.BatchRewards != null)
                {
                    yield return PlayBatch(step.BatchRewards);
                }
                else
                {
                    yield return PlayBasic(
                        step.Reward,
                        step.Source,
                        step.ShowOverlay);
                }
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

        private IEnumerator PlayBatch(
            IReadOnlyList<RewardPresentationViewData> rewards)
        {
            if (rewards == null || rewards.Count == 0)
                yield break;

            var rewardTargets = new List<RectTransform>(rewards.Count);
            for (int i = 0; i < rewards.Count; i++)
                rewardTargets.Add(GetTarget(rewards[i].TargetType));

            yield return window.PlayRewardBatch(rewards, rewardTargets);
        }

        private RewardPresentationViewData CreateViewData(RewardData reward)
        {
            if (reward == null || !reward.IsValid) return null;

            return CreateViewData(reward, GetAmountText(reward));
        }

        private RewardPresentationViewData CreateViewData(
            RewardData reward,
            string amountText)
        {
            return new RewardPresentationViewData(
                reward,
                GetIcon(reward),
                GetTitleText(reward),
                amountText,
                reward.Rarity,
                GetTargetType(reward)
            );
        }

        private bool TryCreateCoreResourceBatch(
            IReadOnlyList<RewardData> rewards,
            out List<RewardPresentationViewData> batchRewards)
        {
            batchRewards = null;
            if (rewards == null || rewards.Count < 2)
                return false;

            var amountsByItemId = new Dictionary<string, int>();
            var rewardByItemId = new Dictionary<string, RewardData>();

            for (int i = 0; i < rewards.Count; i++)
            {
                RewardData reward = rewards[i];
                if (reward == null
                    || reward.Type != RewardType.Item
                    || reward.Item == null
                    || !CoreResourceCatalog.Contains(reward.Item.ItemId))
                {
                    return false;
                }

                string itemId = reward.Item.ItemId;
                long total = reward.Amount;
                if (amountsByItemId.TryGetValue(
                        itemId,
                        out int existingAmount))
                {
                    total += existingAmount;
                }

                amountsByItemId[itemId] = total >= int.MaxValue
                    ? int.MaxValue
                    : (int)total;
                rewardByItemId[itemId] = reward;
            }

            if (amountsByItemId.Count < 2)
                return false;

            batchRewards = new List<RewardPresentationViewData>(
                amountsByItemId.Count);

            IReadOnlyList<string> orderedItemIds =
                CoreResourceCatalog.OrderedItemIds;
            for (int i = 0; i < orderedItemIds.Count; i++)
            {
                string itemId = orderedItemIds[i];
                if (!amountsByItemId.TryGetValue(
                        itemId,
                        out int amount))
                {
                    continue;
                }

                batchRewards.Add(CreateViewData(
                    rewardByItemId[itemId],
                    amount.ToAbbreviatedString()));
            }

            return batchRewards.Count > 1;
        }

        private string GetTitleText(RewardData reward)
        {
            switch (reward.Type)
            {
                case RewardType.Coins:
                    return LocalizationManager.Tr("reward.title.coins", "\u041c\u043e\u043d\u0435\u0442\u044b");

                case RewardType.Diamonds:
                    return LocalizationManager.Tr("reward.title.diamonds", "\u0410\u043b\u043c\u0430\u0437\u044b");

                case RewardType.Item:
                    return reward.Item != null
                        ? reward.Item.DisplayName
                        : string.Empty;

                case RewardType.Experience:
                    return LocalizationManager.Tr(
                        "reward.title.experience",
                        "\u041e\u043f\u044b\u0442");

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

                case RewardType.Item:
                    return reward.Item != null && reward.Item.Icon != null
                        ? reward.Item.Icon
                        : fallbackIcon;

                case RewardType.Experience:
                    return experienceIcon != null ? experienceIcon : fallbackIcon;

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
                case RewardType.Item:
                case RewardType.Experience:
                    return reward.Amount.ToAbbreviatedString();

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

                case RewardType.Item:
                    return GetItemTargetType(reward.Item);

                case RewardType.Experience:
                    return RewardFlyTargetType.Experience;

                case RewardType.CosmeticItem:
                    return RewardFlyTargetType.Customization;

                default:
                    return RewardFlyTargetType.None;
            }
        }

        private static RewardFlyTargetType GetItemTargetType(ItemData item)
        {
            if (item == null)
                return RewardFlyTargetType.Inventory;

            switch (item.ItemId)
            {
                case CoreResourceCatalog.Wood:
                    return RewardFlyTargetType.Wood;

                case CoreResourceCatalog.Stone:
                    return RewardFlyTargetType.Stone;

                case CoreResourceCatalog.Plank:
                    return RewardFlyTargetType.Plank;

                case CoreResourceCatalog.Brick:
                    return RewardFlyTargetType.Brick;

                default:
                    return RewardFlyTargetType.Inventory;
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
            public RewardData Reward { get; private set; }
            public RectTransform Source { get; private set; }
            public bool ShowOverlay { get; private set; } = true;
            public IReadOnlyList<RewardPresentationViewData> BatchRewards
            {
                get;
                private set;
            }

            public static RewardPresentationStep Basic(RewardData reward, RectTransform source, bool showOverlay)
            {
                return new RewardPresentationStep
                {
                    Reward = reward,
                    Source = source,
                    ShowOverlay = showOverlay
                };
            }

            public static RewardPresentationStep Batch(
                IReadOnlyList<RewardPresentationViewData> rewards)
            {
                return new RewardPresentationStep
                {
                    BatchRewards = rewards,
                    ShowOverlay = true
                };
            }
        }
    }
}
