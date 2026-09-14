using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public class CustomizationShop : MonoBehaviour
    {
        [Header("Interaction")]
        [SerializeField] private string interactionLabelOverride;
        [SerializeField] private Transform interactionPoint;

        private PlayerController currentPlayer;
        private Collider currentPlayerCollider;
        private Collider interactionTrigger;
        private bool windowOpen;

        private void Awake()
        {
            interactionTrigger = GetComponent<Collider>();
        }

        private void LateUpdate()
        {
            // Teleporting with the CharacterController disabled can skip OnTriggerExit.
            if (!windowOpen && currentPlayer != null && !IsPlayerInInteractionZone())
                ClearInteraction();
        }

        private void OnDisable()
        {
            ClearInteraction();
            if (windowOpen && CustomizationManager.Instance != null)
                CustomizationManager.Instance.CloseWindow();

            windowOpen = false;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!isActiveAndEnabled || windowOpen) return;
            if (!other.CompareTag("Player")) return;

            currentPlayer = other.GetComponent<PlayerController>();
            if (currentPlayer == null) return;
            currentPlayerCollider = other;

            if (CustomizationManager.Instance == null)
            {
                Debug.LogWarning("CustomizationManager is missing in the scene.");
                return;
            }

            RegisterInteraction(currentPlayer);
        }

        private void OnTriggerExit(Collider other)
        {
            if (other != currentPlayerCollider) return;
            // Preview deliberately moves the player outside the shop's trigger.
            // Check the final position when the window closes instead.
            if (windowOpen || IsPlayerInInteractionZone()) return;

            ClearInteraction();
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
            // Also validate at click time, before LateUpdate can clear a stale prompt.
            if (!IsPlayerInInteractionZone())
            {
                ClearInteraction();
                return;
            }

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
            if (IsPlayerInInteractionZone())
                PlayerInteraction.Resume(this);
            else
                ClearInteraction();
        }

        private bool IsPlayerInInteractionZone()
        {
            if (!isActiveAndEnabled
                || currentPlayer == null
                || currentPlayerCollider == null
                || !currentPlayerCollider.enabled
                || !currentPlayerCollider.gameObject.activeInHierarchy
                || interactionTrigger == null
                || !interactionTrigger.enabled)
            {
                return false;
            }

            // Use current transforms, including a position restored by preview.End().
            // This does not need Physics.SyncTransforms or wait for a physics tick.
            return Physics.ComputePenetration(
                interactionTrigger,
                interactionTrigger.transform.position,
                interactionTrigger.transform.rotation,
                currentPlayerCollider,
                currentPlayerCollider.transform.position,
                currentPlayerCollider.transform.rotation,
                out _,
                out _);
        }

        private void ClearInteraction()
        {
            PlayerInteraction.Unregister(this);
            currentPlayer = null;
            currentPlayerCollider = null;
        }
    }
}
