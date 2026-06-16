using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    [RequireComponent(typeof(Button))]
    public class GamePushChatButton : MonoBehaviour
    {
        [SerializeField] private Button button;

        private void Awake()
        {
            if (button == null)
                button = GetComponent<Button>();
        }

        private void OnEnable()
        {
            if (button != null)
                button.onClick.AddListener(OpenChat);
        }

        private void OnDisable()
        {
            if (button != null)
                button.onClick.RemoveListener(OpenChat);
        }

        public void OpenChat()
        {
            if (GamePushService.Instance == null) return;

            GamePushService.Instance.OpenMainChat();
        }
    }
}
