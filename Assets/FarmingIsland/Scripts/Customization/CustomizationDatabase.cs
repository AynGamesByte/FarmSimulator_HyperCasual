using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    [System.Serializable]
    public class CustomizationItem
    {
        public string id;
        public string name;
        public int price;
        public string category;
        public GameObject prefab;
        public Sprite icon;
    }

    [CreateAssetMenu(fileName = "CustomizationDatabase", menuName = "FarmingIsland/Customization Database")]
    public class CustomizationDatabase : ScriptableObject
    {
        public List<CustomizationItem> items = new List<CustomizationItem>();

        public List<string> GetCategories()
        {
            List<string> categories = new List<string>();
            foreach (var item in items)
            {
                if (!categories.Contains(item.category))
                {
                    categories.Add(item.category);
                }
            }
            return categories;
        }

        public List<CustomizationItem> GetItemsByCategory(string category)
        {
            return items.FindAll(i => i.category == category);
        }
    }
}