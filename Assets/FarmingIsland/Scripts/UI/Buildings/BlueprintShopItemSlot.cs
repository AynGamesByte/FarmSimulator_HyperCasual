using System;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    [Obsolete("BlueprintShopItemSlot is no longer used. Use BuildingBuildWindow for direct construction.")]
    public class BlueprintShopItemSlot : MonoBehaviour
    {
        public void Setup(BlueprintItem item, BuildingManager manager, BlueprintShopWindow window)
        {
        }
    }
}
