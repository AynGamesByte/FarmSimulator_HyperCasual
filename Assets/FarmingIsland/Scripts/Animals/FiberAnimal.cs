using UnityEngine;
using Cinemachine;

namespace CryingSnow.FarmingIsland
{
    public class FiberAnimal : Animal
    {
        // Existing prefabs may still contain the former shearing camera.
        [SerializeField, HideInInspector] private CinemachineVirtualCamera virtualCamera;
        private Wool wool;

        protected override AnimalType DefaultAnimalType => AnimalType.Fiber;

        protected override void Awake()
        {
            base.Awake();
            wool = GetComponentInChildren<Wool>(true);
            if (virtualCamera != null) virtualCamera.gameObject.SetActive(false);
        }

        protected override void OnProductReady()
        {
            if (wool != null) wool.GrowWool();
        }

        protected override void OnProductCollected()
        {
            if (wool != null) wool.RemoveWool();
        }
    }
}
