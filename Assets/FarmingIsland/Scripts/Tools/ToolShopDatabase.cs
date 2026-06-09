using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    [System.Serializable]
    public class ToolShopItem
    {
        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [SerializeField] private LocalizedString localizedDisplayName;
        [SerializeField] private GatherToolType toolType;
        [SerializeField] private int price;
        [SerializeField] private Sprite icon;
        [SerializeField] private bool unlockedByDefault;

        public string Id => id;
        public string DisplayName => localizedDisplayName.Get(string.IsNullOrWhiteSpace(displayName) ? id : displayName);
        public GatherToolType ToolType => toolType;
        public int Price => price;
        public Sprite Icon => icon;
        public bool UnlockedByDefault => unlockedByDefault;
    }

    [CreateAssetMenu(fileName = "ToolShopDatabase", menuName = "FarmingIsland/Tool Shop Database")]
    public class ToolShopDatabase : ScriptableObject
    {
        [SerializeField] private List<ToolShopItem> items = new List<ToolShopItem>();

        public List<ToolShopItem> Items => items;

        public ToolShopItem GetItemById(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;

            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] != null && items[i].Id == id)
                    return items[i];
            }

            return null;
        }

        public ToolShopItem GetItemByToolType(GatherToolType toolType)
        {
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] != null && items[i].ToolType == toolType)
                    return items[i];
            }

            return null;
        }
    }
}
