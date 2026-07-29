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
            OpenTradeWindow();
        }

        private void OnTriggerExit(Collider other)
        {
            if (!other.CompareTag("Player")) return;

            PlayerController player = other.GetComponent<PlayerController>();
            if (player == null || player != currentPlayer) return;

            CloseTradeWindow();
        }

        public void CloseTradeWindow()
        {
            bool wasOpen = currentPlayer != null
                || (activeWindow != null
                    && activeWindow.gameObject.activeSelf);

            if (activeWindow != null)
                activeWindow.Hide();

            if (currentPlayer != null)
            {
                currentPlayer.IsControllable = true;
                currentPlayer = null;
            }

            if (wasOpen && UIManager.Instance != null)
            {
                UIManager.Instance.ToggleHUD(true);
                UIManager.Instance.SetActiveJoystick(true);
            }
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
                    ? UIManager.Instance
                        .GetComponentInChildren<Canvas>(true)
                        ?.transform
                    : null;
                activeWindow = Instantiate(prefab, parent);
                return activeWindow;
            }

            return MerchantWindow.CreateRuntime();
        }
    }
}
