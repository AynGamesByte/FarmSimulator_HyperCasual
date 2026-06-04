using System.Collections;
using TMPro;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public class InventoryFullMessageUI : MonoBehaviour
    {
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private float visibleSeconds = 1.2f;
        [SerializeField] private float fadeSeconds = 0.25f;

        private Coroutine routine;

        public void Show(string message)
        {
            if (messageText != null)
                messageText.text = message;

            gameObject.SetActive(true);

            if (routine != null)
                StopCoroutine(routine);

            routine = StartCoroutine(ShowRoutine());
        }

        public void HideImmediate()
        {
            if (routine != null)
            {
                StopCoroutine(routine);
                routine = null;
            }

            SetAlpha(0f);
            gameObject.SetActive(false);
        }

        private IEnumerator ShowRoutine()
        {
            SetAlpha(1f);

            float visibleTimer = 0f;
            while (visibleTimer < visibleSeconds)
            {
                visibleTimer += Time.unscaledDeltaTime;
                yield return null;
            }

            if (fadeSeconds <= 0f)
            {
                routine = null;
                HideImmediate();
                yield break;
            }

            float fadeTimer = 0f;
            while (fadeTimer < fadeSeconds)
            {
                fadeTimer += Time.unscaledDeltaTime;
                SetAlpha(1f - Mathf.Clamp01(fadeTimer / fadeSeconds));
                yield return null;
            }

            routine = null;
            HideImmediate();
        }

        private void SetAlpha(float alpha)
        {
            if (canvasGroup != null)
                canvasGroup.alpha = alpha;
        }
    }
}
