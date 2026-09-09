using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    /// <summary>
    /// Keeps UI authored against the former 1920-unit-high virtual canvas
    /// visually unchanged while the actual Canvas uses a landscape scaler.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Canvas), typeof(CanvasScaler))]
    public sealed class LandscapeCanvasAdapter : MonoBehaviour
    {
        public const float LegacyReferenceHeight = 1920f;

        [SerializeField]
        private RectTransform contentRoot;

        private RectTransform canvasRect;
        private bool isUpdating;
        private bool runtimeChildrenDirty;

        public RectTransform ContentRoot => contentRoot;

        public static Transform ResolveContentRoot(Canvas canvas)
        {
            if (canvas == null)
                return null;

            LandscapeCanvasAdapter adapter =
                canvas.GetComponent<LandscapeCanvasAdapter>();
            return adapter != null && adapter.contentRoot != null
                ? adapter.contentRoot
                : canvas.transform;
        }

        private void OnEnable()
        {
            CacheCanvasRect();
            RefreshLayout();
        }

        private void OnValidate()
        {
            CacheCanvasRect();
            RefreshLayout();
        }

        private void OnRectTransformDimensionsChange()
        {
            RefreshLayout();
        }

        private void OnTransformChildrenChanged()
        {
            if (Application.isPlaying)
                runtimeChildrenDirty = true;
        }

        private void LateUpdate()
        {
            if (runtimeChildrenDirty)
            {
                runtimeChildrenDirty = false;
                MoveRuntimeChildrenIntoContentRoot();
            }

#if UNITY_EDITOR
            if (!Application.isPlaying)
                RefreshLayout();
#endif
        }

        private void CacheCanvasRect()
        {
            if (canvasRect == null)
                canvasRect = transform as RectTransform;
        }

        private void RefreshLayout()
        {
            if (isUpdating || contentRoot == null)
                return;

            CacheCanvasRect();
            if (canvasRect == null)
                return;

            Rect rect = canvasRect.rect;
            if (rect.width <= 0f || rect.height <= 0f)
                return;

            isUpdating = true;
            float aspect = rect.width / rect.height;
            float scale = rect.height / LegacyReferenceHeight;

            contentRoot.anchorMin = new Vector2(0.5f, 0.5f);
            contentRoot.anchorMax = new Vector2(0.5f, 0.5f);
            contentRoot.pivot = new Vector2(0.5f, 0.5f);
            contentRoot.anchoredPosition = Vector2.zero;
            contentRoot.sizeDelta = new Vector2(
                LegacyReferenceHeight * aspect,
                LegacyReferenceHeight);
            contentRoot.localRotation = Quaternion.identity;
            contentRoot.localScale = Vector3.one * scale;
            isUpdating = false;
        }

        private void MoveRuntimeChildrenIntoContentRoot()
        {
            if (contentRoot == null)
                return;

            Transform canvasTransform = transform;
            for (int i = canvasTransform.childCount - 1; i >= 0; i--)
            {
                Transform child = canvasTransform.GetChild(i);
                if (child == contentRoot || !(child is RectTransform))
                    continue;

                child.SetParent(contentRoot, false);
            }
        }
    }
}
