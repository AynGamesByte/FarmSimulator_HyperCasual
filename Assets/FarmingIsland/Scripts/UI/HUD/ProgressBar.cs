using UnityEngine;
using TMPro;

namespace CryingSnow.FarmingIsland
{
    public class ProgressBar : MonoBehaviour
    {
        private TMP_Text progressTitle;
        private SlicedFilledImage progressFill;
        private RectTransform desktopHint;
        private RectTransform mobileHint;
        private RectTransform joystickThumb;
        private Vector2 desktopHome;
        private Vector2 thumbHome;
        private float hintTime;
        private bool showingTreeShake;

        void Awake()
        {
            FindDisplayParts();

            gameObject.SetActive(false);
        }

        public void Toggle(string message)
        {
            FindDisplayParts();
            showingTreeShake = false;
            if (desktopHint != null)
                desktopHint.gameObject.SetActive(false);
            if (mobileHint != null)
                mobileHint.gameObject.SetActive(false);

            if (progressTitle != null)
                progressTitle.text = message;

            UpdateDisplay(0f);
            gameObject.SetActive(!string.IsNullOrEmpty(message)
                && (progressTitle != null || progressFill != null));
        }

        public void SetTreeShakeVisible(bool visible)
        {
            FindDisplayParts();
            showingTreeShake = visible;
            if (!visible)
            {
                gameObject.SetActive(false);
                return;
            }

            if (progressTitle != null)
                progressTitle.text = string.Empty;
            bool mobile = GameplayInput.UsesMobileControls;
            if (desktopHint != null)
                desktopHint.gameObject.SetActive(!mobile);
            if (mobileHint != null)
                mobileHint.gameObject.SetActive(mobile);
            if (desktopHint != null)
                desktopHint.anchoredPosition = desktopHome;
            if (joystickThumb != null)
                joystickThumb.anchoredPosition = thumbHome;
            hintTime = 0f;
            UpdateDisplay(0f);
            gameObject.SetActive(true);
        }

        private void Update()
        {
            if (!showingTreeShake || Time.deltaTime <= 0f)
                return;

            hintTime += Time.deltaTime;
            float sway = Mathf.Sin(hintTime * (Mathf.PI * 2f / 1.5f));
            if (desktopHint != null && desktopHint.gameObject.activeSelf)
                desktopHint.anchoredPosition = desktopHome + Vector2.right * (sway * 72f);
            if (joystickThumb != null && mobileHint != null && mobileHint.gameObject.activeSelf)
                joystickThumb.anchoredPosition = thumbHome + Vector2.right * (sway * 28f);
        }

        public void UpdateDisplay(float progress)
        {
            if (progressFill == null)
                FindDisplayParts();

            if (progressFill != null)
                progressFill.fillAmount = Mathf.Clamp01(progress);
        }

        private void FindDisplayParts()
        {
            if (progressTitle == null)
                progressTitle = GetComponentInChildren<TMP_Text>(true);

            if (progressFill == null)
                progressFill = GetComponentInChildren<SlicedFilledImage>(true);

            if (desktopHint == null)
            {
                desktopHint = transform.Find("DesktopHint") as RectTransform;
                if (desktopHint != null)
                    desktopHome = desktopHint.anchoredPosition;
            }
            if (mobileHint == null)
                mobileHint = transform.Find("MobileHint") as RectTransform;
            if (joystickThumb == null && mobileHint != null)
            {
                joystickThumb = mobileHint.Find("Thumb") as RectTransform;
                if (joystickThumb != null)
                    thumbHome = joystickThumb.anchoredPosition;
            }
        }
    }
}
