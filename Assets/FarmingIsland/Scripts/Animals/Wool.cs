using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    [RequireComponent(typeof(SkinnedMeshRenderer))]
    public class Wool : MonoBehaviour
    {
        private SkinnedMeshRenderer skinnedMeshRenderer;

        private void Awake()
        {
            // The old shearing collider and particles are no longer interactive.
            var woolCollider = GetComponent<MeshCollider>();
            if (woolCollider != null) woolCollider.enabled = false;
            foreach (var particle in GetComponentsInChildren<ParticleSystem>(true))
                particle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            RemoveWool();
        }

        public void GrowWool() => SetWoolLength(0f);
        public void RemoveWool() => SetWoolLength(100f);

        private void SetWoolLength(float weight)
        {
            if (skinnedMeshRenderer == null)
                skinnedMeshRenderer = GetComponent<SkinnedMeshRenderer>();
            if (skinnedMeshRenderer == null) return;

            if (skinnedMeshRenderer.sharedMesh != null && skinnedMeshRenderer.sharedMesh.blendShapeCount > 0)
                skinnedMeshRenderer.SetBlendShapeWeight(0, weight);
            skinnedMeshRenderer.enabled = true;
        }
    }
}
