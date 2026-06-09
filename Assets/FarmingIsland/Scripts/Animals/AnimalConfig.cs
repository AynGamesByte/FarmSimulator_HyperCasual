using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public enum AnimalType
    {
        Poultry,
        Dairy,
        Fiber
    }

    [CreateAssetMenu(fileName = "AnimalConfig_", menuName = "Animal Config")]
    public class AnimalConfig : ScriptableObject
    {
        [Header("Identity")]
        public AnimalType Type;
        public string DisplayName;
        public LocalizedString LocalizedDisplayName;
        public Sprite Icon;

        [Header("Production Stats")]
        public float BaseProductionTime = 60f;
        public float TimeReductionPerLevel = 0.05f;

        [Header("Upgrade Economics")]
        public int BaseUpgradePrice = 1500;
        public float PriceMultiplier = 1.1f;
        public int MaxLevel = 10;

        public string GetDisplayName()
        {
            string fallback = string.IsNullOrWhiteSpace(DisplayName) ? name : DisplayName;
            if (LocalizedDisplayName.HasValue())
                return LocalizedDisplayName.Get(fallback);

            string key = "animal." + LocalizationManager.NormalizeKey(fallback);
            return LocalizationManager.Tr(key, fallback);
        }
    }
}
