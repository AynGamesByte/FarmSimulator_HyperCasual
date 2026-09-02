using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    /// <summary>
    /// Lightweight vector star used for perk points. It avoids coupling perk
    /// points to any economy item sprite and stays crisp at every UI scale.
    /// </summary>
    public sealed class PerkPointIcon : MaskableGraphic
    {
        [SerializeField, Range(0.2f, 0.8f)]
        private float innerRadius = 0.48f;

        protected override void OnPopulateMesh(VertexHelper vertexHelper)
        {
            vertexHelper.Clear();

            Rect rect = GetPixelAdjustedRect();
            Vector2 center = rect.center;
            float outer = Mathf.Min(rect.width, rect.height) * 0.5f;
            float inner = outer * innerRadius;

            UIVertex vertex = UIVertex.simpleVert;
            vertex.color = color;
            vertex.position = center;
            vertexHelper.AddVert(vertex);

            const int pointCount = 10;
            for (int i = 0; i < pointCount; i++)
            {
                float angle = Mathf.Deg2Rad * (90f + i * 36f);
                float radius = (i & 1) == 0 ? outer : inner;
                vertex.position = center + new Vector2(
                    Mathf.Cos(angle) * radius,
                    Mathf.Sin(angle) * radius);
                vertexHelper.AddVert(vertex);
            }

            for (int i = 0; i < pointCount; i++)
            {
                vertexHelper.AddTriangle(
                    0,
                    i + 1,
                    ((i + 1) % pointCount) + 1);
            }
        }
    }
}
