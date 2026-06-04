using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    [CreateAssetMenu()]
    public class ItemData : ScriptableObject
    {
        [SerializeField] private string itemId;
        [SerializeField] private int price;
        [SerializeField] private Sprite icon;
        [SerializeField] private GameObject drop;
        [SerializeField, Tooltip("Maximum amount in one inventory slot. 0 means unlimited.")]
        private int maxStackSize = 64;

        public string ItemId => itemId;
        public int Price => price;
        public Sprite Icon => icon;
        public GameObject Drop => drop;
        public int MaxStackSize => maxStackSize > 0 ? maxStackSize : int.MaxValue;
    }
}
