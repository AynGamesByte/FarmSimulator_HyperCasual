using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    /// <summary>Assembles shared, authored modules without generating runtime meshes.</summary>
    [DisallowMultipleComponent]
    public sealed class FarmVisual : MonoBehaviour
    {
        [SerializeField] private bool enableVisuals = true;

        [Header("Base Pieces")]
        [SerializeField] private GameObject centerPrefab;
        [Tooltip("Unit module with its outer slope facing local +Z.")]
        [SerializeField] private GameObject edgePrefab;
        [Tooltip("Unit module with outer slopes facing local +X and +Z.")]
        [SerializeField] private GameObject cornerPrefab;

        [Header("Furrow Pieces")]
        [SerializeField] private bool enableFurrows = true;
        [Tooltip("Segment running along parent X with its authored prefab rotation applied.")]
        [SerializeField] private GameObject furrowPrefab;
        [Tooltip("Optional row end, tapering towards parent -X with its authored rotation applied. The opposite end is rotated 180 degrees.")]
        [SerializeField] private GameObject furrowEndPrefab;
        public enum RowDirection { AlongLength, AlongWidth }
        [SerializeField] private RowDirection furrowDirection;

        [Header("Geometry")]
        [SerializeField] private float baseHeightOffset;
        [SerializeField] private float furrowHeightOffset = 0.045f;
        [SerializeField] private float furrowWidthScale = 1f;

        [Header("Colors")]
        [Tooltip("Disable to use the farm's existing dry/wet soil color variants.")]
        [SerializeField] private bool useCustomColors = true;
        [SerializeField] private Color baseColor = new Color(0.70f, 0.39f, 0.18f, 1f);
        [SerializeField] private Color baseColorWet = new Color(0.53f, 0.285f, 0.135f, 1f);
        [SerializeField] private Color furrowColor = new Color(0.60f, 0.33f, 0.15f, 1f);
        [SerializeField] private Color furrowColorWet = new Color(0.42f, 0.225f, 0.105f, 1f);

        private sealed class Tile
        {
            public Soil soil;
            public int x, z, length, width;
            public GameObject basePiece, furrowPiece;
        }
        private readonly List<Tile> tiles = new List<Tile>();
        private bool warnedInvalidPrefabs;
        private GameObject measuredFurrowPrefab, measuredFurrowEndPrefab;
        private Bounds furrowBounds, furrowEndBounds;

        internal void Attach(Soil soil, int x, int z, int length, int width)
        {
            var tile = new Tile { soil = soil, x = x, z = z, length = length, width = width };
            tiles.Add(tile);
            Build(tile);
        }

        private void Build(Tile tile)
        {
            if (!enableVisuals) return;
            if (!ValidPiece(centerPrefab) || !ValidPiece(edgePrefab) || !ValidPiece(cornerPrefab)
                || (enableFurrows && (!ValidPiece(furrowPrefab)
                    || (furrowEndPrefab != null && !ValidPiece(furrowEndPrefab)))))
            {
                if (!warnedInvalidPrefabs)
                {
                    Debug.LogWarning("Farm Visual needs renderer-only module prefabs, without colliders.", this);
                    warnedInvalidPrefabs = true;
                }
                return;
            }

            bool left = tile.x == 0, right = tile.x == tile.length - 1;
            bool near = tile.z == 0, far = tile.z == tile.width - 1;
            GameObject prefab = centerPrefab;
            float rotation = 0f;
            if ((left || right) && (near || far))
            {
                prefab = cornerPrefab;
                rotation = right ? (far ? 0f : 90f) : (near ? 180f : 270f);
            }
            else if (left || right || near || far)
            {
                prefab = edgePrefab;
                rotation = far ? 0f : right ? 90f : near ? 180f : 270f;
            }
            tile.basePiece = Instantiate(prefab, tile.soil.transform, false);
            tile.basePiece.transform.localPosition = Vector3.up * baseHeightOffset;
            tile.basePiece.transform.localRotation = Quaternion.Euler(0f, rotation, 0f);
            Renderer[] baseRenderers = PrepareRenderers(tile.basePiece, tile.soil.gameObject.layer);
            Renderer[] furrowRenderers = null;
            if (enableFurrows)
            {
                bool alongLength = furrowDirection == RowDirection.AlongLength;
                int index = alongLength ? tile.x : tile.z;
                int count = alongLength ? tile.length : tile.width;
                bool endPiece = furrowEndPrefab != null && (index == 0 || index == count - 1);
                GameObject rowPrefab = endPiece ? furrowEndPrefab : furrowPrefab;
                Bounds bounds = MeasureFurrow(rowPrefab, endPiece);
                bool reverse = endPiece && index == count - 1;
                tile.furrowPiece = Instantiate(rowPrefab, tile.soil.transform, false);
                // Inset only the two row ends; all internal segments meet exactly.
                const float endInset = 0.18f;
                float start = index == 0 ? endInset : 0f;
                float end = index == count - 1 ? endInset : 0f;
                float lengthScale = (1f - start - end) / Mathf.Max(bounds.size.x, 0.0001f);
                Vector3 direction = alongLength ? Vector3.right : Vector3.forward;
                tile.furrowPiece.transform.localPosition = Vector3.up * (baseHeightOffset + furrowHeightOffset)
                    + direction * ((start - end) * 0.5f - bounds.center.x * lengthScale * (reverse ? -1f : 1f));
                tile.furrowPiece.transform.localRotation = Quaternion.Euler(0f, (alongLength ? 0f : -90f) + (reverse ? 180f : 0f), 0f)
                    * rowPrefab.transform.localRotation;
                // Scale in row axes even when the authored model needs an axis-conversion rotation.
                Vector3 rowScale = new Vector3(lengthScale, 1f, Mathf.Max(0f, furrowWidthScale));
                Quaternion authoredRotation = rowPrefab.transform.localRotation;
                Vector3 modelScale = new Vector3(
                    Vector3.Scale(authoredRotation * Vector3.right, rowScale).magnitude,
                    Vector3.Scale(authoredRotation * Vector3.up, rowScale).magnitude,
                    Vector3.Scale(authoredRotation * Vector3.forward, rowScale).magnitude);
                tile.furrowPiece.transform.localScale = Vector3.Scale(rowPrefab.transform.localScale, modelScale);
                furrowRenderers = PrepareRenderers(tile.furrowPiece, tile.soil.gameObject.layer);
            }
            tile.soil.ConfigureVisuals(this, baseRenderers, furrowRenderers);
        }

        private Bounds MeasureFurrow(GameObject prefab, bool endPiece)
        {
            if (prefab == (endPiece ? measuredFurrowEndPrefab : measuredFurrowPrefab))
                return endPiece ? furrowEndBounds : furrowBounds;

            Bounds bounds = new Bounds();
            bool hasBounds = false;
            Matrix4x4 root = Matrix4x4.TRS(Vector3.zero, prefab.transform.localRotation, prefab.transform.localScale);
            foreach (MeshFilter filter in prefab.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null) continue;
                Bounds meshBounds = filter.sharedMesh.bounds;
                Matrix4x4 matrix = root * prefab.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                for (int corner = 0; corner < 8; corner++)
                {
                    Vector3 point = matrix.MultiplyPoint3x4(meshBounds.center + Vector3.Scale(meshBounds.extents,
                        new Vector3((corner & 1) == 0 ? -1f : 1f, (corner & 2) == 0 ? -1f : 1f, (corner & 4) == 0 ? -1f : 1f)));
                    if (!hasBounds) { bounds = new Bounds(point, Vector3.zero); hasBounds = true; }
                    else bounds.Encapsulate(point);
                }
            }
            if (endPiece) { measuredFurrowEndPrefab = prefab; furrowEndBounds = bounds; }
            else { measuredFurrowPrefab = prefab; furrowBounds = bounds; }
            return bounds;
        }

        private static bool ValidPiece(GameObject prefab)
        {
            return prefab != null && prefab.GetComponentInChildren<Renderer>(true) != null
                && prefab.GetComponentInChildren<Collider>(true) == null;
        }

        private static Renderer[] PrepareRenderers(GameObject piece, int layer)
        {
            piece.layer = layer;
            Renderer[] renderers = piece.GetComponentsInChildren<Renderer>(true);
            foreach (Renderer renderer in renderers) renderer.gameObject.layer = layer;
            return renderers;
        }

        internal Color BaseTint(Color soilColor, float wetness)
        {
            return useCustomColors ? Color.Lerp(baseColor, baseColorWet, wetness) : soilColor;
        }

        internal Color FurrowTint(Color soilColor, float wetness)
        {
            if (useCustomColors) return Color.Lerp(furrowColor, furrowColorWet, wetness);
            return new Color(soilColor.r * 0.78f, soilColor.g * 0.78f, soilColor.b * 0.78f, soilColor.a);
        }

        private static void RemovePiece(GameObject piece)
        {
            if (piece == null) return;
            piece.SetActive(false);
            if (Application.isPlaying) Destroy(piece);
            else DestroyImmediate(piece);
        }

        private static void Clear(Tile tile)
        {
            if (tile.soil != null) tile.soil.ConfigureVisuals(null, null, null);
            RemovePiece(tile.basePiece);
            RemovePiece(tile.furrowPiece);
            tile.basePiece = tile.furrowPiece = null;
        }

        private void OnDestroy()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.delayCall -= RebuildInEditor;
#endif
            foreach (Tile tile in tiles) Clear(tile);
            tiles.Clear();
        }

#if UNITY_EDITOR
        private bool rebuildQueued;
        private void OnValidate()
        {
            if (rebuildQueued) return;
            rebuildQueued = true;
            UnityEditor.EditorApplication.delayCall += RebuildInEditor;
        }

        private void RebuildInEditor()
        {
            rebuildQueued = false;
            if (this == null || !Application.IsPlaying(gameObject)) return;
            warnedInvalidPrefabs = false;
            measuredFurrowPrefab = measuredFurrowEndPrefab = null;
            foreach (Tile tile in tiles)
            {
                Clear(tile);
                if (tile.soil != null) Build(tile);
            }
            UnityEditor.SceneView.RepaintAll();
        }
#endif
    }
}
