using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public class CustomizationShop : MonoBehaviour
    {
        [Header("Interaction")]
        [SerializeField] private string interactionLabelOverride;
        [SerializeField] private Transform interactionPoint;

        private PlayerController currentPlayer;
        private bool windowOpen;

        private void OnDisable()
        {
            PlayerInteraction.Unregister(this);
            if (windowOpen && CustomizationManager.Instance != null)
                CustomizationManager.Instance.CloseWindow();

            windowOpen = false;
            currentPlayer = null;
        }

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

            RegisterInteraction(currentPlayer);
        }

        private void OnTriggerExit(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            if (currentPlayer == null) return;

            PlayerInteraction.Unregister(this);
            if (windowOpen && CustomizationManager.Instance != null)
                CustomizationManager.Instance.CloseWindow();

            windowOpen = false;
            currentPlayer = null;
        }

        private void RegisterInteraction(PlayerController player)
        {
            PlayerInteraction.Register(
                this,
                player,
                interactionPoint,
                () => PlayerInteraction.ResolveLabel(
                    interactionLabelOverride,
                    LocalizationManager.Tr(
                        "ui.customization.title",
                        "Кастомизация")),
                () => OpenCustomization(player));
        }

        private void OpenCustomization(PlayerController player)
        {
            if (player == null || CustomizationManager.Instance == null)
            {
                PlayerInteraction.Resume(this);
                return;
            }

            currentPlayer = player;
            windowOpen = true;
            CustomizationManager.Instance.OpenWindow(
                currentPlayer,
                HandleWindowClosed);
        }

        private void HandleWindowClosed()
        {
            windowOpen = false;
            PlayerInteraction.Resume(this);
        }
    }
}
