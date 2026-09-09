using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    public enum BuildingType
    {
        Generic,
        Sawmill,
        StoneCutter,
        Kitchen,
        WorkerHouse,
        ToolWorkshop,
        ResourceStorage,
        MarketBoard,
        ChickenCoop,
        CowBarn,
        LlamaPen,
        WaterSource,
        Windmill,
        Apiary,
        CrabTrap,
        FishTrap
    }

    [CreateAssetMenu(fileName = "BuildingData", menuName = "FarmingIsland/Building Data")]
    public class BuildingData : ScriptableObject
    {
        [SerializeField] private string buildingId;
        [SerializeField] private string displayName;
        [SerializeField] private LocalizedString localizedDisplayName;
        [SerializeField, TextArea] private string description;
        [SerializeField] private LocalizedString localizedDescription;
        [SerializeField] private BuildingType type;
        [SerializeField] private Sprite icon;
        [SerializeField] private bool canUpgrade;
        [SerializeField] private List<BuildingCost> buildCosts = new List<BuildingCost>();

        public string BuildingId => string.IsNullOrWhiteSpace(buildingId) ? name : buildingId;
        public string DisplayName => localizedDisplayName.Get(string.IsNullOrWhiteSpace(displayName) ? BuildingId : displayName);
        public string Description => localizedDescription.Get(description);
        public BuildingType Type => type;
        public Sprite Icon => icon;
        public bool CanUpgrade => canUpgrade;
        public IReadOnlyList<BuildingCost> BuildCosts => buildCosts;

        public bool HasBuildCosts
        {
            get
            {
                if (buildCosts == null) return false;

                for (int i = 0; i < buildCosts.Count; i++)
                {
                    if (buildCosts[i] != null && buildCosts[i].IsValid)
                        return true;
                }

                return false;
            }
        }
    }
}
