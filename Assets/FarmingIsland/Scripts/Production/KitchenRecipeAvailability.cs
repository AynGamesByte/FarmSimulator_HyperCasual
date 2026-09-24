using System;
using System.Collections.Generic;

namespace CryingSnow.FarmingIsland
{
    /// <summary>
    /// Temporary Level01 availability rules. Keep recipe assets intact and
    /// remove item IDs from this list as their regular sources are added.
    /// </summary>
    public static class KitchenRecipeAvailability
    {
        private static readonly HashSet<string> UnavailableIngredientIds =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "Coconut",
                "Dates",
                "Fig",
                "GreenApple",
                "Plum",
                "Lemon",
                "Catfish",
                "Grouper",
                "Butterflyfish",
                "Clownfish"
            };

        public static bool IsAvailable(ProductionRecipeData recipe)
        {
            if (recipe == null || !recipe.IsValid)
                return false;

            IReadOnlyList<ProductionItemStack> inputs = recipe.Inputs;
            if (inputs == null)
                return true;

            for (int i = 0; i < inputs.Count; i++)
            {
                ProductionItemStack input = inputs[i];
                if (input == null
                    || !input.IsValid
                    || input.Item == null)
                {
                    continue;
                }

                if (IsUnavailableIngredient(input.Item.ItemId))
                    return false;
            }

            return true;
        }

        public static bool IsUnavailableIngredient(string itemId)
        {
            return !string.IsNullOrWhiteSpace(itemId)
                && UnavailableIngredientIds.Contains(itemId);
        }
    }
}
