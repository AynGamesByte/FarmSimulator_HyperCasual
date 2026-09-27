using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    /// <summary>Swaps this player's tool meshes, including inactive tools, without changing their attachments.</summary>
    internal sealed class SpecialGoodsToolAppearance
    {
        [System.Serializable]
        public sealed class MeshVariants
        {
            public Mesh baseMesh;
            public Mesh rareMesh;
            public Mesh premiumMesh;
        }

        private sealed class MeshBinding
        {
            public MeshFilter Filter;
            public Mesh Original;
            public MeshVariants Variants;
        }

        private readonly MeshVariants[] variants;
        private readonly List<MeshBinding> meshBindings = new List<MeshBinding>();
        private readonly HashSet<MeshFilter> meshFilters = new HashSet<MeshFilter>();

        public SpecialGoodsToolAppearance(MeshVariants[] variants)
        {
            this.variants = variants;
        }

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

            if (variants != null)
            {
                foreach (MeshFilter filter in tool.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (meshFilters.Contains(filter)) continue;
                    foreach (MeshVariants variant in variants)
                    {
                        if (variant == null || variant.baseMesh == null ||
                            variant.baseMesh != filter.sharedMesh ||
                            variant.rareMesh == null || variant.premiumMesh == null) continue;

                        meshFilters.Add(filter);
                        meshBindings.Add(new MeshBinding { Filter = filter, Original = filter.sharedMesh, Variants = variant });
                        // Authored palette colours must not receive the legacy multiplicative tint.
                        Renderer renderer = filter.GetComponent<Renderer>();
                        if (renderer != null) renderers.Add(renderer);
                        break;
                    }
                }
            }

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

            foreach (MeshBinding binding in meshBindings)
            {
                if (binding.Filter == null) continue;
                binding.Filter.sharedMesh = style == SpecialGoodsToolStyle.Premium
                    ? binding.Variants.premiumMesh
                    : style == SpecialGoodsToolStyle.Rare ? binding.Variants.rareMesh : binding.Original;
            }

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
