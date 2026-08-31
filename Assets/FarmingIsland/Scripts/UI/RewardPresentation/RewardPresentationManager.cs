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
            if (Instance != null && Instance.window != null)
            {
                Instance.EnqueueGrant(rewards);
                return;
            }

            RewardService.Grant(rewards);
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

        private void EnqueueGrant(IReadOnlyList<RewardData> rewards)
        {
            if (rewards == null) return;

            for (int i = 0; i < rewards.Count; i++)
                EnqueueGrant(rewards[i], null, true);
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

                yield return PlayBasic(
                    step.Reward,
                    step.Source,
                    step.ShowOverlay);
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
                    return RewardFlyTargetType.Inventory;

                case RewardType.Experience:
                    return RewardFlyTargetType.Experience;

                case RewardType.CosmeticItem:
                    return RewardFlyTargetType.Customization;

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
            public RewardData Reward { get; private set; }
            public RectTransform Source { get; private set; }
            public bool ShowOverlay { get; private set; } = true;

            public static RewardPresentationStep Basic(RewardData reward, RectTransform source, bool showOverlay)
            {
                return new RewardPresentationStep
                {
                    Reward = reward,
                    Source = source,
                    ShowOverlay = showOverlay
                };
            }
        }
    }
}
