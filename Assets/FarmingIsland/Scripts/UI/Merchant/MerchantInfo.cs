using TMPro;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public class MerchantInfo : MonoBehaviour
    {
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private ItemPriceInfo itemPriceInfoPrefab;
        [SerializeField] private Transform itemsParent;

        private Camera mainCamera;
        private Merchant merchant;

        private void Awake()
        {
            if (titleText == null)
                titleText = GetComponentInChildren<TMP_Text>(true);
        }

        private void OnEnable()
        {
            LocalizationManager.LanguageChanged += OnLanguageChanged;
            RefreshText();
        }

        private void OnDisable()
        {
            LocalizationManager.LanguageChanged -= OnLanguageChanged;
        }

        public void Initialize(Merchant merchant)
        {
            foreach (var item in merchant.Items)
            {
                var info = Instantiate(itemPriceInfoPrefab, itemsParent);
                info.Initialize(item);
            }

            mainCamera = Camera.main;
            this.merchant = merchant;
            RefreshText();
        }

        private void LateUpdate()
        {
            if (mainCamera == null || merchant == null) return;

            var targetPos = merchant.transform.TransformPoint(merchant.DisplayOffset);
            transform.position = mainCamera.WorldToScreenPoint(targetPos);
        }

        private void OnLanguageChanged(GameLanguage _)
        {
            RefreshText();
        }

        private void RefreshText()
        {
            if (titleText != null)
                titleText.text = LocalizationManager.Tr("ui.merchant.buying_items", "I'm buying these items:");
        }
    }
}
