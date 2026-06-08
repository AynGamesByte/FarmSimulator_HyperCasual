using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public class ToolShop : MonoBehaviour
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
                Debug.LogWarning($"{name} needs a Collider configured as trigger for ToolShop.");
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;

            currentPlayer = other.GetComponent<PlayerController>();
            if (currentPlayer == null) return;

            if (ToolShopManager.Instance == null)
            {
                Debug.LogWarning("ToolShopManager is missing in the scene.");
                return;
            }

            ToolShopManager.Instance.OpenWindow(currentPlayer);
        }

        private void OnTriggerExit(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            if (currentPlayer == null) return;

            if (ToolShopManager.Instance != null)
                ToolShopManager.Instance.CloseWindow();

            currentPlayer = null;
        }
    }
}
