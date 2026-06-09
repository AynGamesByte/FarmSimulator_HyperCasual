using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    [System.Serializable]
    public class BlueprintItem
    {
        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [SerializeField] private LocalizedString localizedDisplayName;
        [SerializeField] private int price;
        [SerializeField] private Sprite icon;
        [SerializeField] private bool unlockedByDefault;

        public string Id => id;
        public string DisplayName => localizedDisplayName.Get(string.IsNullOrWhiteSpace(displayName) ? id : displayName);
        public int Price => price;
        public Sprite Icon => icon;
        public bool UnlockedByDefault => unlockedByDefault;
    }

    [CreateAssetMenu(fileName = "BlueprintDatabase", menuName = "FarmingIsland/Blueprint Database")]
    public class BlueprintDatabase : ScriptableObject
    {
        [SerializeField] private List<BlueprintItem> items = new List<BlueprintItem>();

        public List<BlueprintItem> Items => items;

        public BlueprintItem GetItemById(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;

            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] != null && items[i].Id == id)
                    return items[i];
            }

            return null;
        }
    }
}
