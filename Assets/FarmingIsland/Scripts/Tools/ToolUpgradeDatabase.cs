using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    [System.Serializable]
    public struct ToolStats
    {
        [Min(0)] public int MinYield;
        [Min(0)] public int MaxYield;
        [Min(1)] public int Damage;
        [Min(0.05f)] public float Speed;
        [Min(0.05f)] public float Radius;
        [Min(0.05f)] public float BiteSpeed;
        [Min(0.05f)] public float ReelSpeed;
        [Min(0.05f)] public float LineStrength;
        [Min(1)] public int InventorySlots;

        public int SafeMinYield => Mathf.Max(0, MinYield);
        public int SafeMaxYield => Mathf.Max(SafeMinYield, MaxYield);
        public int SafeDamage => Mathf.Max(1, Damage);
        public float SafeSpeed => Mathf.Max(0.05f, Speed);
        public float SafeRadius => Mathf.Max(0.05f, Radius);
        public float SafeBiteSpeed => Mathf.Max(0.05f, BiteSpeed);
        public float SafeReelSpeed => Mathf.Max(0.05f, ReelSpeed);
        public float SafeLineStrength => Mathf.Max(0.05f, LineStrength);
        public int SafeInventorySlots => Mathf.Max(1, InventorySlots);

        public static ToolStats CreateDefault(ToolType toolType)
        {
            ToolStats stats = new ToolStats
            {
                MinYield = 1,
                MaxYield = 3,
                Damage = 1,
                Speed = 1f,
                Radius = 1f,
                BiteSpeed = 1f,
                ReelSpeed = 1f,
                LineStrength = 1f,
                InventorySlots = 18
            };

            if (toolType == ToolType.Scythe)
            {
                stats.MinYield = 2;
                stats.MaxYield = 4;
                stats.Radius = 0.9f;
            }

            return stats;
        }
    }

    [System.Serializable]
    public class ToolUpgradeItemCost
    {
        [SerializeField] private ItemData item;
        [SerializeField, Min(1)] private int amount = 1;

        public ItemData Item => item;
        public int Amount => Mathf.Max(1, amount);
        public bool IsValid => item != null && !string.IsNullOrEmpty(item.ItemId) && amount > 0;
    }

    [System.Serializable]
    public class ToolLevelData
    {
        private static readonly IReadOnlyList<ToolUpgradeItemCost> EmptyItemCosts =
            new List<ToolUpgradeItemCost>(0);

        [SerializeField] private ToolStats stats;
        [SerializeField, Min(0)] private int coinCost;
        [SerializeField] private List<ToolUpgradeItemCost> itemCosts = new List<ToolUpgradeItemCost>();
        [SerializeField] private LocalizedString description;

        public ToolStats Stats => stats;
        public int CoinCost => Mathf.Max(0, coinCost);
        public IReadOnlyList<ToolUpgradeItemCost> ItemCosts => itemCosts ?? EmptyItemCosts;
        public string Description => description.Get(string.Empty);
    }

    [System.Serializable]
    public class ToolDefinition
    {
        [SerializeField] private ToolType toolType;
        [SerializeField] private LocalizedString displayName;
        [SerializeField] private Sprite icon;
        [SerializeField] private List<ToolLevelData> levels = new List<ToolLevelData>();

        public ToolType ToolType => toolType;
        public string DisplayName => displayName.Get(toolType.ToString());
        public Sprite Icon => icon;
        public IReadOnlyList<ToolLevelData> Levels => levels;
        public int MaxLevel => Mathf.Max(1, levels != null ? levels.Count : 0);

        public ToolLevelData GetLevelData(int level)
        {
            if (levels == null || levels.Count == 0)
                return null;

            int index = Mathf.Clamp(level - 1, 0, levels.Count - 1);
            return levels[index];
        }

        public ToolStats GetStats(int level)
        {
            ToolLevelData levelData = GetLevelData(level);
            return levelData != null ? levelData.Stats : ToolStats.CreateDefault(toolType);
        }
    }

    [CreateAssetMenu(fileName = "ToolUpgradeDatabase", menuName = "FarmingIsland/Tool Upgrade Database")]
    public class ToolUpgradeDatabase : ScriptableObject
    {
        [SerializeField] private List<ToolDefinition> tools = new List<ToolDefinition>();

        public IReadOnlyList<ToolDefinition> Tools => tools;

        public ToolDefinition GetDefinition(ToolType toolType)
        {
            if (tools == null) return null;

            for (int i = 0; i < tools.Count; i++)
            {
                ToolDefinition definition = tools[i];
                if (definition != null && definition.ToolType == toolType)
                    return definition;
            }

            return null;
        }
    }
}
