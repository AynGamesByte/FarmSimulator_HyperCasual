using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    [CreateAssetMenu(
        fileName = "PerkDatabase",
        menuName = "FarmingIsland/Perks/Perk Database")]
    public class PerkDatabase : ScriptableObject
    {
        private static readonly IReadOnlyList<PerkDefinition> EmptyPerks =
            new List<PerkDefinition>(0);

        [SerializeField] private List<PerkDefinition> perks =
            new List<PerkDefinition>();

        public IReadOnlyList<PerkDefinition> Perks => perks ?? EmptyPerks;

        public PerkDefinition GetDefinition(PerkId perkId)
        {
            if (perks == null) return null;

            for (int i = 0; i < perks.Count; i++)
            {
                PerkDefinition definition = perks[i];
                if (definition != null && definition.Id == perkId)
                    return definition;
            }

            return null;
        }
    }
}
