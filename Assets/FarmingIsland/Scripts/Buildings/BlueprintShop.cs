using System;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    [Obsolete("Blueprint shops are no longer used. Build sites now use direct resource costs.")]
    public class BlueprintShop : MonoBehaviour
    {
        private void Awake()
        {
            Debug.LogWarning($"{nameof(BlueprintShop)} on {name} is obsolete and can be removed.");
        }
    }
}
