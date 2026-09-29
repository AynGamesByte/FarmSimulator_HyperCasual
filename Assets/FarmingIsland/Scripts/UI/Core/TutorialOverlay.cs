using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    /// <summary>Restricts an open window to its current guided controls.</summary>
    public sealed class TutorialOverlay : MonoBehaviour
    {
        private const string PrefabPath = "UI/TutorialOverlay";
        private const int OverlayOrder = 5000;
        private static TutorialOverlay current;

        [SerializeField] private Image shade;

        private sealed class TargetHandle
        {
            public RectTransform Rect;
            public Canvas Canvas;
            public GraphicRaycaster Raycaster;
            public Outline Outline;
            public bool AddedOutline;
            public bool OriginalCanvasEnabled;
            public bool OriginalOverrideSorting;
            public int OriginalSortingOrder;
            public bool OriginalRaycasterEnabled;
            public bool OriginalOutlineEnabled;
            public Color OriginalOutlineColor;
            public Vector2 OriginalOutlineDistance;
            public bool OriginalUseGraphicAlpha;
        }

        private readonly List<TargetHandle> activeTargets = new List<TargetHandle>();

        public static void Show(RectTransform target)
        {
            if (target == null)
            {
                HideCurrent();
                return;
            }
            Show(new[] { target });
        }

        public static void Show(IList<RectTransform> targets)
        {
            if (targets == null || targets.Count == 0)
            {
                HideCurrent();
                return;
            }

            if (current == null)
            {
                Canvas canvas = UIManager.Instance != null
                    ? UIManager.Instance.GetComponentInChildren<Canvas>(true)
                    : null;
                TutorialOverlay prefab = Resources.Load<TutorialOverlay>(PrefabPath);
                if (canvas == null || prefab == null)
                {
                    Debug.LogWarning("Tutorial overlay prefab or UI canvas is missing.");
                    return;
                }
                current = Instantiate(prefab, canvas.transform, false);
            }

            current.SetTargets(targets);
        }

        public static void HideCurrent()
        {
            if (current == null) return;
            current.gameObject.SetActive(false);
            current.ClearTargets();
        }

        private void SetTargets(IList<RectTransform> targets)
        {
            if (shade == null) return;

            transform.SetAsLastSibling();
            gameObject.SetActive(true);
            var nextTargets = new List<TargetHandle>(targets.Count);
            for (int i = 0; i < targets.Count; i++)
            {
                RectTransform target = targets[i];
                if (target == null || !target.gameObject.activeInHierarchy) continue;

                TargetHandle existing = null;
                for (int j = 0; j < activeTargets.Count; j++)
                {
                    if (activeTargets[j].Rect == target)
                    {
                        existing = activeTargets[j];
                        break;
                    }
                }
                if (existing != null)
                {
                    if (!nextTargets.Contains(existing))
                        nextTargets.Add(existing);
                    continue;
                }

                Canvas canvas = target.GetComponent<Canvas>();
                bool addedCanvas = canvas == null;
                if (addedCanvas)
                    canvas = target.gameObject.AddComponent<Canvas>();

                GraphicRaycaster raycaster = target.GetComponent<GraphicRaycaster>();
                bool addedRaycaster = raycaster == null;
                if (addedRaycaster)
                    raycaster = target.gameObject.AddComponent<GraphicRaycaster>();

                Outline outline = target.GetComponent<Outline>();
                bool addedOutline = outline == null;
                if (addedOutline && target.GetComponent<Graphic>() != null)
                    outline = target.gameObject.AddComponent<Outline>();

                TargetHandle handle = new TargetHandle
                {
                    Rect = target,
                    Canvas = canvas,
                    Raycaster = raycaster,
                    Outline = outline,
                    AddedOutline = addedOutline,
                    OriginalCanvasEnabled = canvas.enabled,
                    OriginalOverrideSorting = canvas.overrideSorting,
                    OriginalSortingOrder = canvas.sortingOrder,
                    OriginalRaycasterEnabled = raycaster.enabled,
                    OriginalOutlineEnabled = outline != null && outline.enabled,
                    OriginalOutlineColor = outline != null ? outline.effectColor : Color.clear,
                    OriginalOutlineDistance = outline != null ? outline.effectDistance : Vector2.zero,
                    OriginalUseGraphicAlpha = outline != null && outline.useGraphicAlpha
                };
                canvas.enabled = true;
                canvas.overrideSorting = true;
                canvas.sortingOrder = OverlayOrder + 1;
                raycaster.enabled = true;
                if (outline != null)
                {
                    outline.enabled = true;
                    outline.effectDistance = new Vector2(5f, 5f);
                    outline.useGraphicAlpha = false;
                }
                nextTargets.Add(handle);
            }

            for (int i = 0; i < activeTargets.Count; i++)
                if (!nextTargets.Contains(activeTargets[i]))
                    RestoreTarget(activeTargets[i]);
            activeTargets.Clear();
            activeTargets.AddRange(nextTargets);
            if (activeTargets.Count == 0)
                gameObject.SetActive(false);
        }

        private void Update()
        {
            float alpha = 0.65f + 0.3f * Mathf.Sin(Time.unscaledTime * 4f);
            for (int i = 0; i < activeTargets.Count; i++)
            {
                Outline outline = activeTargets[i].Outline;
                if (outline != null)
                    outline.effectColor = new Color(1f, 0.84f, 0.28f, alpha);
            }
        }

        private void ClearTargets()
        {
            for (int i = 0; i < activeTargets.Count; i++)
                RestoreTarget(activeTargets[i]);
            activeTargets.Clear();
        }

        private static void RestoreTarget(TargetHandle handle)
        {
            if (handle.Rect == null) return;
            // Keep added UI components while the window is open. Destroying a
            // nested Canvas or Outline can leave its Graphic blank until reload.
            if (handle.Canvas != null)
            {
                handle.Canvas.overrideSorting = handle.OriginalOverrideSorting;
                handle.Canvas.sortingOrder = handle.OriginalSortingOrder;
                handle.Canvas.enabled = handle.OriginalCanvasEnabled;
            }
            if (handle.Raycaster != null)
                handle.Raycaster.enabled = handle.OriginalRaycasterEnabled;
            if (handle.Outline != null)
            {
                handle.Outline.effectColor = handle.OriginalOutlineColor;
                handle.Outline.effectDistance = handle.OriginalOutlineDistance;
                handle.Outline.useGraphicAlpha = handle.OriginalUseGraphicAlpha;
                handle.Outline.enabled = !handle.AddedOutline &&
                    handle.OriginalOutlineEnabled;
            }
        }

        private void OnDestroy()
        {
            ClearTargets();
            if (current == this)
                current = null;
        }
    }
}
