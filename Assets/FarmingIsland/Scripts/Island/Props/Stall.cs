using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public class Stall : MonoBehaviour, IProp
    {
        private const string MerchantWindowResourcePath =
            "UI/MerchantWindow";

        [Tooltip("Transform representing the merchant character at the stall.")]
        [SerializeField] private Transform merchant;

        [Tooltip("Legacy list used by the old merchant hint UI.")]
        [SerializeField] private List<ItemData> acceptedItems;

        [Header("Interaction")]
        [SerializeField] private string interactionLabelOverride;
        [SerializeField] private Transform interactionPoint;

        private PlayerController currentPlayer;
        private MerchantWindow activeWindow;

        public List<ItemData> AcceptedItems => acceptedItems;
        public Location Location => Location.Stall;

        private void Awake()
        {
            transform.localScale = Vector3.zero;
            if (merchant != null)
                merchant.localScale = Vector3.zero;
        }

        public void Animate(bool instant, System.Action onFinished)
        {
            if (instant)
            {
                transform.localScale = Vector3.one;
                if (merchant != null)
                    merchant.localScale = Vector3.one;

                onFinished?.Invoke();
                return;
            }

            transform.DOScale(Vector3.one, 1f)
                .SetEase(Ease.OutBounce)
                .OnComplete(() =>
                {
                    if (merchant != null)
                    {
                        merchant.DOScale(Vector3.one, 0.5f)
                            .SetEase(Ease.OutBounce);
                    }

                    onFinished?.Invoke();
                });
        }

        private void OnDisable()
        {
            PlayerInteraction.Unregister(this);
            CloseTradeWindow();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;

            PlayerController player = other.GetComponent<PlayerController>();
            if (player == null) return;
            if (player == currentPlayer
                && activeWindow != null
                && activeWindow.gameObject.activeSelf)
            {
                return;
            }

            currentPlayer = player;
            RegisterInteraction(player);
        }

        private void OnTriggerExit(Collider other)
        {
            if (!other.CompareTag("Player")) return;

            PlayerController player = other.GetComponent<PlayerController>();
            if (player == null) return;

            PlayerInteraction.Unregister(this);
            CloseTradeWindow();
        }

        public void CloseTradeWindow()
        {
            bool wasOpen = activeWindow != null
                && activeWindow.gameObject.activeSelf;

            if (activeWindow != null)
                activeWindow.Hide();

            if (wasOpen && currentPlayer != null)
            {
                currentPlayer.IsControllable = true;
            }
            currentPlayer = null;

            if (wasOpen && UIManager.Instance != null)
            {
                UIManager.Instance.ToggleHUD(true);
                UIManager.Instance.SetActiveJoystick(true);
            }

            PlayerInteraction.Resume(this);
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
                        "ui.merchant.title",
                        "Торговец")),
                () =>
                {
                    currentPlayer = player;
                    OpenTradeWindow();
                });
        }

        private void OpenTradeWindow()
        {
            activeWindow = GetWindow();
            if (activeWindow == null)
            {
                CloseTradeWindow();
                return;
            }

            currentPlayer.IsControllable = false;

            if (UIManager.Instance != null)
            {
                UIManager.Instance.ReleaseJoystick();
                UIManager.Instance.ToggleHUD(false);
                UIManager.Instance.SetActiveJoystick(false);
            }

            activeWindow.transform.SetAsLastSibling();
            activeWindow.Show(this, currentPlayer);
        }

        private MerchantWindow GetWindow()
        {
            if (activeWindow != null)
                return activeWindow;

            if (UIManager.Instance != null)
            {
                activeWindow = UIManager.Instance
                    .GetComponentInChildren<MerchantWindow>(true);
                if (activeWindow != null)
                    return activeWindow;
            }

            activeWindow = FindFirstObjectByType<MerchantWindow>(
                FindObjectsInactive.Include);
            if (activeWindow != null)
                return activeWindow;

            GameObject prefabObject =
                Resources.Load<GameObject>(MerchantWindowResourcePath);
            MerchantWindow prefab = prefabObject != null
                ? prefabObject.GetComponent<MerchantWindow>()
                : null;
            if (prefab != null)
            {
                Transform parent = UIManager.Instance != null
                    ? UIManager.Instance.UiRoot
                    : null;
                activeWindow = Instantiate(prefab, parent);
                return activeWindow;
            }

            return MerchantWindow.CreateRuntime();
        }
    }
}
