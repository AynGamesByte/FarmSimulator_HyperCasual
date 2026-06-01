using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public class CustomizationShop : MonoBehaviour
    {
        private PlayerController currentPlayer;

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;

            currentPlayer = other.GetComponent<PlayerController>();
            if (currentPlayer == null) return;

            if (CustomizationManager.Instance == null)
            {
                Debug.LogWarning("CustomizationManager is missing in the scene.");
                return;
            }

            CustomizationManager.Instance.OpenWindow(currentPlayer);
        }

        private void OnTriggerExit(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            if (currentPlayer == null) return;

            if (CustomizationManager.Instance != null)
                CustomizationManager.Instance.CloseWindow();

            currentPlayer = null;
        }
    }
}
