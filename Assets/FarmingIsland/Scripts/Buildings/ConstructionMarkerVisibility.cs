using System.Collections.Generic;
using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    /// <summary>Shared distance checks and animation updates for construction markers.</summary>
    [DefaultExecutionOrder(1100)]
    public sealed class ConstructionMarkerVisibility : MonoBehaviour
    {
        private const float CheckInterval = 0.25f;
        private static ConstructionMarkerVisibility instance;
        private readonly List<ConstructionSiteMarker> markers = new List<ConstructionSiteMarker>(64);
        private Transform player;
        private Camera viewCamera;
        private float nextCheck;
        private float nextPlayerSearch;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { instance = null; }

        internal static void Register(ConstructionSiteMarker marker)
        {
            if (instance == null)
            {
                instance = FindFirstObjectByType<ConstructionMarkerVisibility>();
                if (instance == null)
                {
                    var owner = new GameObject("Construction marker visibility");
                    instance = owner.AddComponent<ConstructionMarkerVisibility>();
                    DontDestroyOnLoad(owner);
                }
            }
            if (!instance.markers.Contains(marker)) instance.markers.Add(marker);
            instance.enabled = true;
            instance.ResolveTargets();
            marker.RefreshVisibility(instance.ObserverPosition);
        }

        internal static void Unregister(ConstructionSiteMarker marker)
        {
            if (instance == null) return;
            instance.markers.Remove(marker);
            if (instance.markers.Count == 0) instance.enabled = false;
        }

        private Vector3? ObserverPosition => player != null && player.gameObject.activeInHierarchy
            ? player.position : viewCamera != null ? viewCamera.transform.position : (Vector3?)null;

        private void ResolveTargets()
        {
            if (viewCamera == null || !viewCamera.isActiveAndEnabled) viewCamera = Camera.main;
            if ((player == null || !player.gameObject.activeInHierarchy) && Time.unscaledTime >= nextPlayerSearch)
            {
                nextPlayerSearch = Time.unscaledTime + 1f;
                var controller = FindFirstObjectByType<PlayerController>();
                player = controller != null ? controller.transform : null;
            }
        }

        private void LateUpdate()
        {
            bool check = Time.unscaledTime >= nextCheck;
            if (check)
            {
                nextCheck = Time.unscaledTime + CheckInterval;
                ResolveTargets();
            }
            Vector3? observer = ObserverPosition;
            for (int i = markers.Count - 1; i >= 0; i--)
            {
                var marker = markers[i];
                if (marker == null) { markers.RemoveAt(i); continue; }
                if (check) marker.RefreshVisibility(observer);
                if (marker.VisualsVisible) marker.Animate(viewCamera, Time.deltaTime);
            }
        }
    }
}
