using UnityEngine;
using TMPro;

namespace CryingSnow.FarmingIsland
{
    public class ProgressBar : MonoBehaviour
    {
        private TMP_Text progressTitle;
        private SlicedFilledImage progressFill;

        void Awake()
        {
            FindDisplayParts();

            gameObject.SetActive(false);
        }

        public void Toggle(string message)
        {
            FindDisplayParts();

            if (progressTitle != null)
                progressTitle.text = message;

            UpdateDisplay(0f);
            gameObject.SetActive(!string.IsNullOrEmpty(message)
                && (progressTitle != null || progressFill != null));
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
        }
    }
}
