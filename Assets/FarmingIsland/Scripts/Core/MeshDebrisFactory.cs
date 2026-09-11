using UnityEngine;
using UnityEngine.Rendering;

namespace CryingSnow.FarmingIsland
{
    internal static class MeshDebrisFactory
    {
        public static ParticleSystem Create(Transform parent, Material material, string effectName, int capacity, out Mesh chipMesh)
        {
            var effect = new GameObject(effectName);
            effect.transform.SetParent(parent, false);
            var debris = effect.AddComponent<ParticleSystem>();
            debris.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = debris.main;
            main.playOnAwake = false;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Shape;
            main.maxParticles = capacity;
            main.startSize3D = true;
            main.startRotation3D = true;
            main.gravityModifier = 0.7f;

            var emission = debris.emission;
            emission.enabled = false;
            var shape = debris.shape;
            shape.enabled = false;

            var size = debris.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.65f), new Keyframe(0.12f, 1f),
                new Keyframe(0.45f, 0.85f), new Keyframe(1f, 0f)));

            var spin = debris.rotationOverLifetime;
            spin.enabled = true;
            spin.separateAxes = true;
            spin.x = new ParticleSystem.MinMaxCurve(-5f, 5f);
            spin.y = new ParticleSystem.MinMaxCurve(-3f, 3f);
            spin.z = new ParticleSystem.MinMaxCurve(-7f, 7f);

            chipMesh = new Mesh { name = "Low Poly Debris Chip" };
            chipMesh.vertices = new[]
            {
                new Vector3(-0.5f, -0.5f, -0.5f), new Vector3(0.5f, -0.5f, -0.5f),
                new Vector3(0.5f, 0.5f, -0.5f), new Vector3(-0.5f, 0.5f, -0.5f),
                new Vector3(-0.5f, -0.5f, 0.5f), new Vector3(0.5f, -0.5f, 0.5f),
                new Vector3(0.5f, 0.5f, 0.5f), new Vector3(-0.5f, 0.5f, 0.5f)
            };
            chipMesh.triangles = new[]
            {
                0, 2, 1, 0, 3, 2, 4, 5, 6, 4, 6, 7,
                0, 1, 5, 0, 5, 4, 3, 7, 6, 3, 6, 2,
                0, 4, 7, 0, 7, 3, 1, 2, 6, 1, 6, 5
            };
            chipMesh.RecalculateNormals();
            chipMesh.RecalculateBounds();

            var particleRenderer = debris.GetComponent<ParticleSystemRenderer>();
            particleRenderer.renderMode = ParticleSystemRenderMode.Mesh;
            particleRenderer.mesh = chipMesh;
            particleRenderer.sharedMaterial = material;
            particleRenderer.shadowCastingMode = ShadowCastingMode.Off;
            particleRenderer.receiveShadows = false;
            debris.Play();
            return debris;
        }

    }
}
