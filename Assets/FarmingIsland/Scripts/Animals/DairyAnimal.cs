using UnityEngine;
using Cinemachine;

namespace CryingSnow.FarmingIsland
{
    public class DairyAnimal : Animal
    {
        // Keep existing prefab references so obsolete milking props stay hidden.
        [SerializeField, HideInInspector] private CinemachineVirtualCamera leftVirtualCamera;
        [SerializeField, HideInInspector] private CinemachineVirtualCamera rightVirtualCamera;
        [SerializeField, HideInInspector] private SkinnedMeshRenderer milkBucket;

        protected override AnimalType DefaultAnimalType => AnimalType.Dairy;

        protected override void Awake()
        {
            base.Awake();
            foreach (var teat in GetComponentsInChildren<Teat>(true))
                teat.gameObject.SetActive(false);

            if (milkBucket != null) milkBucket.gameObject.SetActive(false);
            if (leftVirtualCamera != null) leftVirtualCamera.gameObject.SetActive(false);
            if (rightVirtualCamera != null) rightVirtualCamera.gameObject.SetActive(false);
        }
    }
}
