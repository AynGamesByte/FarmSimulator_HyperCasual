using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    public sealed class ResourceDiscoveryToast : MonoBehaviour
    {
        public const string ResourcePath = "UI/ResourceDiscoveryToast";
        [SerializeField] private ScaleVisibility appearance;
        [SerializeField] private Image itemIcon;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text itemName;
        [SerializeField, Min(0f)] private float holdDuration = 2.2f;
        [SerializeField, Min(0f)] private float gapDuration = 0.15f;

        private ItemData currentItem;

        private void OnEnable() { LocalizationManager.LanguageChanged += RefreshLanguage; }
        private void OnDisable()
        {
            LocalizationManager.LanguageChanged -= RefreshLanguage;
            HideImmediate();
        }

        public IEnumerator Present(ItemData item)
        {
            if (item == null || appearance == null) yield break;
            currentItem = item;
            itemIcon.sprite = item.Icon;
            itemIcon.enabled = item.Icon != null;
            RefreshLanguage(LocalizationManager.CurrentLanguage);
            transform.SetAsLastSibling();
            appearance.SetVisible(true);
            while (appearance != null && appearance.IsAnimating) yield return null;
            yield return new WaitForSecondsRealtime(holdDuration);
            if (appearance == null) yield break;
            appearance.SetVisible(false);
            while (appearance != null && appearance.IsAnimating) yield return null;
            currentItem = null;
            yield return new WaitForSecondsRealtime(gapDuration);
        }

        public void HideImmediate()
        {
            if (appearance != null) appearance.SetVisible(false, true);
            currentItem = null;
        }

        private void RefreshLanguage(GameLanguage _)
        {
            if (title != null)
            {
                title.text = LocalizationManager.Tr("ui.discovery.title", "\u0418\u0437\u0443\u0447\u0435\u043d\u043e");
                LocalizationManager.ApplyCurrentFont(title);
            }
            if (itemName != null && currentItem != null)
            {
                itemName.text = currentItem.DisplayName;
                LocalizationManager.ApplyCurrentFont(itemName);
            }
        }
    }
}
