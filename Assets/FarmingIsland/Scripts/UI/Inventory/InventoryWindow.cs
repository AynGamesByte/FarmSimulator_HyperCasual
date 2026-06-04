using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    public class InventoryWindow : MonoBehaviour
    {
        [SerializeField] private Button closeButton;
        [SerializeField] private TMP_Text slotsText;
        [SerializeField] private Transform slotContainer;
        [SerializeField] private InventorySlotUI slotPrefab;
        [SerializeField] private InventorySlotUI[] slots;

        private readonly List<InventorySlotUI> activeSlots = new List<InventorySlotUI>();
        private bool slotsInitialized;

        private void OnEnable()
        {
            if (closeButton == null) return;

            closeButton.onClick.RemoveListener(Hide);
            closeButton.onClick.AddListener(Hide);
        }

        private void OnDisable()
        {
            if (closeButton != null)
                closeButton.onClick.RemoveListener(Hide);
        }

        public void Show(List<Item> items, int slotCount)
        {
            gameObject.SetActive(true);
            Refresh(items, slotCount);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        public void Refresh(List<Item> items, int slotCount)
        {
            int itemCount = items != null ? items.Count : 0;
            int visibleSlotCount = Mathf.Max(slotCount, itemCount);

            EnsureSlotCount(visibleSlotCount);

            if (slotsText != null)
                slotsText.text = $"{itemCount}/{slotCount}";

            for (int i = 0; i < activeSlots.Count; i++)
            {
                if (activeSlots[i] == null) continue;

                bool isVisible = i < visibleSlotCount;
                activeSlots[i].gameObject.SetActive(isVisible);

                if (!isVisible)
                    continue;

                if (items != null && i < itemCount)
                    activeSlots[i].SetItem(items[i]);
                else
                    activeSlots[i].SetEmpty();
            }
        }

        private void EnsureSlotCount(int slotCount)
        {
            InitializeSlots();

            if (slotPrefab == null || slotContainer == null)
                return;

            while (activeSlots.Count < slotCount)
            {
                var slot = Instantiate(slotPrefab, slotContainer);
                activeSlots.Add(slot);
            }
        }

        private void InitializeSlots()
        {
            if (slotsInitialized) return;

            activeSlots.Clear();

            if (slots != null)
            {
                for (int i = 0; i < slots.Length; i++)
                {
                    if (slots[i] == null) continue;

                    activeSlots.Add(slots[i]);

                    if (slotContainer == null)
                        slotContainer = slots[i].transform.parent;
                }
            }

            slotsInitialized = true;
        }
    }
}
