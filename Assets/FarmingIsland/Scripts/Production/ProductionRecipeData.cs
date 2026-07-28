using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    [System.Serializable]
    public class ProductionItemStack
    {
        [SerializeField] private ItemData item;
        [SerializeField, Min(1)] private int amount = 1;

        public ItemData Item => item;
        public int Amount => Mathf.Max(1, amount);
        public bool IsValid => item != null && !string.IsNullOrEmpty(item.ItemId) && amount > 0;

        public string GetDisplayText()
        {
            return IsValid ? $"{Amount} {item.DisplayName}" : string.Empty;
        }
    }

    [CreateAssetMenu(fileName = "ProductionRecipe", menuName = "FarmingIsland/Production Recipe")]
    public class ProductionRecipeData : ScriptableObject
    {
        [SerializeField] private string recipeId;
        [SerializeField] private string displayName;
        [SerializeField] private LocalizedString localizedDisplayName;
        [SerializeField] private int sortOrder;
        [SerializeField, Min(0.1f)] private float secondsPerBatch = 3f;
        [SerializeField] private List<ProductionItemStack> inputs = new List<ProductionItemStack>();
        [SerializeField] private List<ProductionItemStack> outputs = new List<ProductionItemStack>();

        public string RecipeId => string.IsNullOrWhiteSpace(recipeId) ? name : recipeId;
        public string DisplayName => localizedDisplayName.Get(string.IsNullOrWhiteSpace(displayName) ? RecipeId : displayName);
        public int SortOrder => sortOrder;
        public float SecondsPerBatch => Mathf.Max(0.1f, secondsPerBatch);
        public IReadOnlyList<ProductionItemStack> Inputs => inputs;
        public IReadOnlyList<ProductionItemStack> Outputs => outputs;
        public ProductionItemStack FirstInput => GetFirstValid(inputs);
        public ProductionItemStack FirstOutput => GetFirstValid(outputs);
        public bool IsValid => FirstInput != null && FirstOutput != null;

        public bool HasEnoughInputs(Inventory inventory, int batches)
        {
            if (inventory == null || batches <= 0 || !IsValid) return false;

            for (int i = 0; i < inputs.Count; i++)
            {
                ProductionItemStack input = inputs[i];
                if (input == null || !input.IsValid) continue;

                if (inventory.CountItem(input.Item.ItemId) < input.Amount * batches)
                    return false;
            }

            return true;
        }

        public void SpendInputs(Inventory inventory, int batches)
        {
            if (inventory == null || batches <= 0) return;

            for (int i = 0; i < inputs.Count; i++)
            {
                ProductionItemStack input = inputs[i];
                if (input == null || !input.IsValid) continue;

                inventory.SubtractItem(input.Item.ItemId, input.Amount * batches);
            }
        }

        public bool CanAddOutputs(Inventory inventory, int batches)
        {
            if (inventory == null || batches <= 0 || !IsValid) return false;

            for (int i = 0; i < outputs.Count; i++)
            {
                ProductionItemStack output = outputs[i];
                if (output == null || !output.IsValid) continue;

                if (!inventory.CanAddItem(output.Item.ItemId, output.Amount * batches))
                    return false;
            }

            return true;
        }

        public void AddOutputs(Inventory inventory, int batches)
        {
            if (inventory == null || batches <= 0) return;

            for (int i = 0; i < outputs.Count; i++)
            {
                ProductionItemStack output = outputs[i];
                if (output == null || !output.IsValid) continue;

                inventory.AddItem(output.Item.ItemId, output.Amount * batches);
            }
        }

        public string GetRecipeText()
        {
            return $"{GetStacksText(inputs)} -> {GetStacksText(outputs)}";
        }

        public string GetOutputsText(int batches)
        {
            return GetStacksText(outputs, Mathf.Max(1, batches));
        }

        private string GetStacksText(List<ProductionItemStack> stacks, int multiplier = 1)
        {
            if (stacks == null || stacks.Count == 0) return string.Empty;

            var builder = new StringBuilder(48);
            for (int i = 0; i < stacks.Count; i++)
            {
                ProductionItemStack stack = stacks[i];
                if (stack == null || !stack.IsValid) continue;

                if (builder.Length > 0)
                    builder.Append(", ");

                builder.Append(stack.Amount * multiplier);
                builder.Append(' ');
                builder.Append(stack.Item.DisplayName);
            }

            return builder.ToString();
        }

        private ProductionItemStack GetFirstValid(List<ProductionItemStack> stacks)
        {
            if (stacks == null) return null;

            for (int i = 0; i < stacks.Count; i++)
            {
                if (stacks[i] != null && stacks[i].IsValid)
                    return stacks[i];
            }

            return null;
        }
    }
}
