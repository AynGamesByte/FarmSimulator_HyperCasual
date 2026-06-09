using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    [RequireComponent(typeof(CanvasGroup))]
    public class ProductInfo : MonoBehaviour
    {
        [SerializeField] private GameObject readyRoot;
        [SerializeField] private Image productIconImage;
        [SerializeField] private Image iconImage;
        [SerializeField] private TextMeshProUGUI timerText;

        private CanvasGroup canvasGroup;
        private Camera mainCamera;
        private Transform animal;
        private Vector3 offset;
        private Sprite productIcon;

        private void Awake()
        {
            canvasGroup = GetComponent<CanvasGroup>();
        }

        private void Start()
        {
            mainCamera = Camera.main;
        }

        public void Initialize(Transform animal, Vector3 offset, Sprite icon)
        {
            this.animal = animal;
            this.offset = offset;
            productIcon = icon;

            SetReady();
        }

        public void SetCountdown(float seconds)
        {
            gameObject.SetActive(true);

            SetReadyRootActive(false);
            SetTimerTextVisible(true);

            if (timerText != null)
                timerText.text = FormatTime(seconds);
        }

        public void SetReady()
        {
            gameObject.SetActive(true);
            SetReadyRootActive(true);

            Image targetIconImage = productIconImage != null ? productIconImage : iconImage;
            if (targetIconImage != null)
            {
                targetIconImage.sprite = productIcon;
                targetIconImage.enabled = productIcon != null;
            }

            if (timerText != null)
                timerText.text = string.Empty;

            SetTimerTextVisible(false);
        }

        private void LateUpdate()
        {
            if (mainCamera == null)
                mainCamera = Camera.main;

            if (animal == null || mainCamera == null)
            {
                SetVisible(false);
                return;
            }

            Vector3 worldPos = animal.TransformPoint(offset);
            Vector3 screenPos = mainCamera.WorldToScreenPoint(worldPos);

            if (screenPos.z <= 0f)
            {
                SetVisible(false);
                return;
            }

            bool offScreen =
                screenPos.x < 0f || screenPos.x > Screen.width ||
                screenPos.y < 0f || screenPos.y > Screen.height;

            SetVisible(!offScreen);
            transform.position = screenPos;
        }

        private void SetVisible(bool visible)
        {
            if (canvasGroup != null)
                canvasGroup.alpha = visible ? 1f : 0f;
        }

        private void SetReadyRootActive(bool active)
        {
            if (readyRoot != null)
            {
                readyRoot.SetActive(active);
                return;
            }

            if (iconImage != null)
                iconImage.enabled = active && productIcon != null;
        }

        private void SetTimerTextVisible(bool visible)
        {
            if (timerText != null && timerText.gameObject.activeSelf != visible)
                timerText.gameObject.SetActive(visible);
        }

        private string FormatTime(float seconds)
        {
            int totalSeconds = Mathf.Max(0, Mathf.CeilToInt(seconds));
            int hours = totalSeconds / 3600;
            int minutes = totalSeconds / 60 % 60;
            int remainingSeconds = totalSeconds % 60;

            if (hours > 0)
                return $"{hours}:{minutes:00}:{remainingSeconds:00}";

            return $"{minutes}:{remainingSeconds:00}";
        }
    }
}
