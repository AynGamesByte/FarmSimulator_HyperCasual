using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public class RewardFlyTarget : MonoBehaviour
    {
        [SerializeField] private RewardFlyTargetType targetType;
        [SerializeField] private RectTransform targetRect;

        public RewardFlyTargetType TargetType => targetType;
        public RectTransform TargetRect
        {
            get
            {
                if (targetRect == null)
                    targetRect = transform as RectTransform;

                return targetRect;
            }
        }

        private void OnEnable()
        {
            RewardPresentationManager.Instance?.RegisterTarget(this);
        }

        private void OnDisable()
        {
            RewardPresentationManager.Instance?.UnregisterTarget(this);
        }
    }
}
