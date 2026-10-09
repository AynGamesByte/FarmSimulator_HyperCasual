using UnityEngine;
using DG.Tweening;

namespace CryingSnow.FarmingIsland
{
    public class Dock : MonoBehaviour, IProp
    {
        [SerializeField] private Transform skipper;
        Location IProp.Location => Location.Dock;

        void Awake()
        {
            transform.localScale = Vector3.zero;
            skipper.localScale = Vector3.zero;
        }

        void IProp.Animate(bool instant, System.Action onFinished)
        {
            if (instant)
            {
                transform.localScale = Vector3.one;
                skipper.localScale = Vector3.one;
                return;
            }

            transform.DOScale(Vector3.one, 1f)
                .SetEase(Ease.OutBounce)
                .OnComplete(() =>
                {
                    skipper.DOScale(Vector3.one, 0.5f)
                        .SetEase(Ease.OutBounce);
                });
        }

    }
}
