using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public class PoolManager : MonoBehaviour
    {
        // Lazy initialization singleton instance for global access
        private static PoolManager _instance;
        public static PoolManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindFirstObjectByType<PoolManager>();

                    if (_instance == null)
                    {
                        Debug.LogError("No PoolManager found in the scene!");
                    }
                }

                return _instance;
            }
        }

        private void Awake()
        {
            // Ensure this is the only instance (Singleton pattern)
            if (_instance == null)
            {
                _instance = this;
            }
            else if (_instance != this)
            {
                Destroy(gameObject);
            }

            // Set capacity for DOTween tweens to optimize performance
            DG.Tweening.DOTween.SetTweensCapacity(200, 150);

            // Physical item drops are no longer used by gameplay systems.
            // Keep this legacy component dormant so existing scenes stay valid.
        }
    }
}
