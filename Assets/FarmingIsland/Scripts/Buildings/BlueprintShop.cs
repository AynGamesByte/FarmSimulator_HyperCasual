using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public class BlueprintShop : MonoBehaviour
    {
        private PlayerController currentPlayer;

        private void Awake()
        {
            Collider trigger = GetComponent<Collider>();
            if (trigger != null)
            {
                trigger.isTrigger = true;
            }
            else
            {
                Debug.LogWarning($"{name} needs a Collider configured as trigger for BlueprintShop.");
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;

            currentPlayer = other.GetComponent<PlayerController>();
            if (currentPlayer == null) return;

            if (BuildingManager.Instance == null)
            {
                Debug.LogWarning("BuildingManager is missing in the scene.");
                return;
            }

            BuildingManager.Instance.OpenBlueprintShop(currentPlayer);
        }

        private void OnTriggerExit(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            if (currentPlayer == null) return;

            if (BuildingManager.Instance != null)
                BuildingManager.Instance.CloseBlueprintShop();

            currentPlayer = null;
        }
    }
}
