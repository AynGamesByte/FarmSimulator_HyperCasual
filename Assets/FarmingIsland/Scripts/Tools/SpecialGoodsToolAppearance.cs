using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    /// <summary>Recolours only this player's tool renderers, including inactive tools.</summary>
    internal sealed class SpecialGoodsToolAppearance
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly Color RareTint = new Color(0.40f, 0.76f, 1f, 1f);
        private static readonly Color PremiumTint = new Color(1f, 0.72f, 0.22f, 1f);

        private sealed class Binding
        {
            public Renderer Renderer;
            public int MaterialIndex;
            public int ColorProperty;
            public Color OriginalColor;
            public MaterialPropertyBlock OriginalBlock;
        }

        private readonly List<Binding> bindings = new List<Binding>();
        private readonly HashSet<Renderer> renderers = new HashSet<Renderer>();
        private readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        private SpecialGoodsToolStyle appliedStyle;

        public void AddTool(GameObject tool)
        {
            if (tool == null) return;

            foreach (Renderer renderer in tool.GetComponentsInChildren<Renderer>(true))
            {
                if (!renderers.Add(renderer)) continue;
                Material[] materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    Material material = materials[i];
                    if (material == null) continue;
                    int property = material.HasProperty(BaseColorId) ? BaseColorId : ColorId;
                    if (!material.HasProperty(property)) continue;

                    var original = new MaterialPropertyBlock();
                    renderer.GetPropertyBlock(original, i);
                    bindings.Add(new Binding
                    {
                        Renderer = renderer,
                        MaterialIndex = i,
                        ColorProperty = property,
                        OriginalColor = original.HasColor(property)
                            ? original.GetColor(property) : material.GetColor(property),
                        OriginalBlock = original
                    });
                }
            }
        }

        public void Apply(SpecialGoodsToolStyle style)
        {
            if (style == appliedStyle) return;

            foreach (Binding binding in bindings)
            {
                if (binding.Renderer == null) continue;
                if (style == SpecialGoodsToolStyle.Default)
                {
                    binding.Renderer.SetPropertyBlock(binding.OriginalBlock, binding.MaterialIndex);
                    continue;
                }

                binding.Renderer.GetPropertyBlock(block, binding.MaterialIndex);
                Color tint = style == SpecialGoodsToolStyle.Premium ? PremiumTint : RareTint;
                block.SetColor(binding.ColorProperty, binding.OriginalColor * tint);
                binding.Renderer.SetPropertyBlock(block, binding.MaterialIndex);
            }

            appliedStyle = style;
        }
    }
}
