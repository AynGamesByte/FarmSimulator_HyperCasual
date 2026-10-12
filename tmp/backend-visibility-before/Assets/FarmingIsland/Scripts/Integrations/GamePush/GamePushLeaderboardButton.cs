using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    [RequireComponent(typeof(Button))]
    public class GamePushLeaderboardButton : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private bool submitCurrentLevelBeforeOpen = true;
        [SerializeField] private string orderBy = "score,experience";
        [SerializeField] private string order = "DESC";
        [SerializeField] private string withMe = "first";
        [SerializeField, Min(1)] private int limit = 10;
        [SerializeField, Min(0)] private int showNearest = 5;
        [SerializeField] private string includeFields = "";
        [SerializeField] private string displayFields = "score,experience";

        private bool opening;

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
            GamePushService service = GamePushService.Instance;
            if (opening || service == null || !service.IsReady) return;

            if (submitCurrentLevelBeforeOpen && ExperienceManager.Instance != null)
            {
                opening = true;
                ExperienceManager.Instance.PublishLeaderboardLevel(true, success =>
                {
                    opening = false;
                    if (!success)
                    {
                        Debug.LogWarning("Leaderboard progress sync failed.");
                        return;
                    }

                    if (this != null && isActiveAndEnabled)
                        OpenConfiguredLeaderboard(service);
                });
                return;
            }

            OpenConfiguredLeaderboard(service);
        }

        private void OpenConfiguredLeaderboard(GamePushService service)
        {
            service.OpenLeaderboard(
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
