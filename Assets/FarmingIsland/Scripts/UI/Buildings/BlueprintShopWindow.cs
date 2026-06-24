using System;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    [Obsolete("BlueprintShopWindow is no longer used. Use BuildingBuildWindow for direct construction.")]
    public class BlueprintShopWindow : MonoBehaviour
    {
        private void Awake()
        {
            gameObject.SetActive(false);
        }

        public void Initialize(BuildingManager manager)
        {
        }

        public void Show()
        {
            gameObject.SetActive(false);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }
    }
}
