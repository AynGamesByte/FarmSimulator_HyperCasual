using System.Collections.Generic;

namespace CryingSnow.FarmingIsland
{
    /// <summary>
    /// Single source of truth for items stored in the permanent player wallet
    /// instead of regular inventory slots.
    /// </summary>
    public static class CoreResourceCatalog
    {
        public const string Wood = "Wood";
        public const string Stone = "Stone";
        public const string Plank = "Plank";
        public const string Brick = "Brick";

        private static readonly string[] orderedItemIds =
        {
            Wood,
            Stone,
            Plank,
            Brick
        };

        public static IReadOnlyList<string> OrderedItemIds => orderedItemIds;

        public static bool Contains(string itemId)
        {
            return itemId == Wood
                   || itemId == Stone
                   || itemId == Plank
                   || itemId == Brick;
        }
    }
}
