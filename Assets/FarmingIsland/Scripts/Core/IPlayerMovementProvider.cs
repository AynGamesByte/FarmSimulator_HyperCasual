using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public interface IPlayerMovementProvider
    {
        Vector3 GetMovement();
    }
}
