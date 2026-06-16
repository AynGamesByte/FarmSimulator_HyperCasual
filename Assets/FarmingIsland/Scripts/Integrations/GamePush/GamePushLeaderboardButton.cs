using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    [RequireComponent(typeof(Button))]
    public class GamePushLeaderboardButton : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private bool submitCurrentLevelBeforeOpen = true;
        [SerializeField] private string orderBy = "score";
        [SerializeField] private string order = "DESC";
        [SerializeField] private string withMe = "first";
        [SerializeField, Min(1)] private int limit = 10;
        [SerializeField, Min(0)] private int showNearest = 5;
        [SerializeField] private string includeFields = "";
        [SerializeField] private string displayFields = "";

        private void Awake()
        {
            if (button == null)
                button = GetComponent<Button>();
        }

        private void OnEnable()
        {
            if (button != null)
                button.onClick.AddListener(OpenLeaderboard);
        }

        private void OnDisable()
        {
            if (button != null)
                button.onClick.RemoveListener(OpenLeaderboard);
        }

        public void OpenLeaderboard()
        {
            if (submitCurrentLevelBeforeOpen && ExperienceManager.Instance != null)
                ExperienceManager.Instance.PublishLeaderboardLevel(true);

            if (GamePushService.Instance == null) return;

            GamePushService.Instance.OpenLeaderboard(
                orderBy,
                order,
                withMe,
                limit,
                showNearest,
                includeFields,
                displayFields);
        }
    }
}
