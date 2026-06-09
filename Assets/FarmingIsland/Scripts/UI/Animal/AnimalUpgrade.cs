using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    public class AnimalUpgrade : MonoBehaviour
    {
        [SerializeField] private Transform slotContainer;
        [SerializeField] private AnimalUpgradeSlot slotPrefab;
        [SerializeField] private Button closeButton;

        private readonly List<AnimalUpgradeSlot> activeSlots = new List<AnimalUpgradeSlot>();
        private System.Action onClose;

        private void Awake()
        {
            // Adjust the UI panel's position to be horizontally centered.
            var rect = GetComponent<RectTransform>();
            rect.anchoredPosition = new Vector2(0f, rect.anchoredPosition.y);

            if (closeButton != null)
                closeButton.onClick.AddListener(Close);

            Hide();
        }

        private void OnDestroy()
        {
            if (closeButton != null)
                closeButton.onClick.RemoveListener(Close);
        }

        public void RefreshUI()
        {
            foreach (var slot in activeSlots) Destroy(slot.gameObject);
            activeSlots.Clear();

            var allTypes = (AnimalType[])System.Enum.GetValues(typeof(AnimalType));

            foreach (var type in allTypes)
            {
                var config = Barn.Instance.GetConfig(type);
                if (config == null) continue;

                int level = IslandManager.Instance.AnimalLevels[(int)type];

                var newSlot = Instantiate(slotPrefab, slotContainer);
                newSlot.Setup(config, level, config.MaxLevel);
                activeSlots.Add(newSlot);
            }
        }

        public void Show(Barn barn)
        {
            Show(barn, null);
        }

        public void Show(Barn barn, System.Action onClose)
        {
            this.onClose = onClose;
            gameObject.SetActive(true);
            RefreshUI();
        }

        public void Hide()
        {
            onClose = null;
            gameObject.SetActive(false);
        }

        private void Close()
        {
            if (onClose != null)
            {
                onClose.Invoke();
                return;
            }

            Hide();
        }
    }
}
