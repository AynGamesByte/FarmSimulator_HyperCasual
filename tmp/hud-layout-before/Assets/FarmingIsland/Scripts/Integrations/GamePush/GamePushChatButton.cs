using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    [RequireComponent(typeof(Button))]
    public class GamePushChatButton : MonoBehaviour
    {
        [SerializeField] private Button button;

        private GamePushService boundService;

        private void Awake()
        {
            if (button == null)
                button = GetComponent<Button>();

            // Keep the Ready subscription while the button is hidden.
            boundService = GamePushService.Instance;
            if (boundService != null)
                boundService.Ready += RefreshVisibility;
        }

        private void OnEnable()
        {
            if (button != null)
                button.onClick.AddListener(OpenChat);

            RefreshVisibility();
        }

        private void OnDisable()
        {
            if (button != null)
                button.onClick.RemoveListener(OpenChat);
        }

        private void OnDestroy()
        {
            if (boundService != null)
                boundService.Ready -= RefreshVisibility;
        }

        private void RefreshVisibility()
        {
            gameObject.SetActive(boundService != null && boundService.IsMainChatEnabled());
            UIManager.Instance?.RefreshHudNavigationLayout();
        }

        public void OpenChat()
        {
            if (GamePushService.Instance == null) return;

            GamePushService.Instance.OpenMainChat();
        }
    }
}
