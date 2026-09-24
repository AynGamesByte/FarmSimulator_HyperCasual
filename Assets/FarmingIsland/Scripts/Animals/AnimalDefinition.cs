using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    [CreateAssetMenu(
        fileName = "AnimalDefinition_",
        menuName = "FarmingIsland/Animals/Animal Definition")]
    public class AnimalDefinition : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string speciesId;
        [SerializeField] private string displayName;
        [SerializeField] private LocalizedString localizedDisplayName;
        [SerializeField] private Sprite portrait;

        [Header("Content")]
        [SerializeField] private GameObject prefab;
        [SerializeField] private ItemData product;
        [SerializeField] private AnimalType category;
        [SerializeField, Min(1)] private int requiredHabitatLevel = 1;

        [Header("Purchase")]
        [SerializeField, Min(0)] private int purchasePrice = 1000;

        [Header("Production")]
        [SerializeField, Min(1f)] private float baseProductionTime = 60f;
        [SerializeField, Range(0f, 0.25f), Tooltip(
            "Multiplicative production-time reduction applied per animal level.")]
        private float timeReductionPerLevel = 0.05f;

        [Header("Animal Upgrades")]
        [SerializeField, Min(1)] private int maxLevel = 10;
        [SerializeField, Min(0)] private int baseUpgradePrice = 1500;
        [SerializeField, Min(1f)] private float upgradePriceMultiplier = 1.1f;

        public string SpeciesId =>
            string.IsNullOrWhiteSpace(speciesId) ? name : speciesId;

        public string DisplayName
        {
            get
            {
                string fallback = string.IsNullOrWhiteSpace(displayName)
                    ? SpeciesId
                    : displayName;
                return localizedDisplayName.Get(fallback);
            }
        }

        public Sprite Portrait => portrait;
        public GameObject Prefab => prefab;
        public ItemData Product => product;
        public AnimalType Category => category;
        public int RequiredHabitatLevel => Mathf.Max(1, requiredHabitatLevel);
        public int PurchasePrice => Mathf.Max(0, purchasePrice);
        public int MaxLevel => Mathf.Max(1, maxLevel);

        public float CalculateProductionTime(int level)
        {
            int normalizedLevel = Mathf.Clamp(level, 1, MaxLevel);
            float timeMultiplier = Mathf.Pow(
                1f - timeReductionPerLevel,
                normalizedLevel - 1);

            return Mathf.Max(1f, baseProductionTime * timeMultiplier);
        }

        public int CalculateUpgradeCost(int currentLevel)
        {
            int normalizedLevel = Mathf.Clamp(currentLevel, 1, MaxLevel);
            float rawCost = baseUpgradePrice
                * Mathf.Pow(upgradePriceMultiplier, normalizedLevel - 1);

            return Mathf.RoundToInt(Mathf.Round(rawCost / 5f) * 5f);
        }
    }
}
