using UnityEngine;

namespace CryingSnow.FarmingIsland
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerController), typeof(CharacterController))]
    public sealed class PlayerRunDebris : MonoBehaviour
    {
        [SerializeField] private Material particleMaterial;
        [SerializeField, Tooltip("Run clip with the existing OnStep animation events.")]
        private AnimationClip runAnimation;
        [SerializeField, Min(0f)] private float minimumSpeed = 1.2f;
        [SerializeField, Range(1, 12)] private int particlesPerStep = 5;
        [SerializeField] private Vector2 particleSize = new Vector2(0.08f, 0.14f);
        [SerializeField, Range(0f, 1f)] private float grassChance = 0.2f;
        [SerializeField] private Color grassColor = new Color(0.36f, 0.76f, 0.12f);
        [SerializeField] private Color earthColor = new Color(0.48f, 0.28f, 0.10f);

        private PlayerController player;
        private CharacterController controller;
        private ParticleSystem debris;
        private Mesh chipMesh;
        private Vector3 previousPosition;
        private Transform leftFoot;
        private Transform rightFootBone;
        private float lastStepTime;
        private bool rightFoot;

        private void Awake()
        {
            player = GetComponent<PlayerController>();
            controller = GetComponent<CharacterController>();
            var animator = GetComponent<Animator>();
            if (animator != null && animator.isHuman)
            {
                leftFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
                rightFootBone = animator.GetBoneTransform(HumanBodyBones.RightFoot);
            }
        }

        private void OnEnable()
        {
            previousPosition = transform.position;
            lastStepTime = float.NegativeInfinity;
        }

        private void LateUpdate()
        {
            previousPosition = transform.position;
        }

        // Unity dispatches the same event to PlayerController for audio and this
        // component for debris. No timer or distance-based emission between steps.
        public void OnStep(AnimationEvent animationEvent)
        {
            if (!isActiveAndEnabled || !animationEvent.isFiredByAnimator
                || animationEvent.animatorClipInfo.clip != runAnimation
                || animationEvent.animatorClipInfo.weight < 0.5f
                || Time.time - lastStepTime < 0.08f) return;

            Vector3 displacement = transform.position - previousPosition;
            displacement.y = 0f;
            float distance = displacement.magnitude;

            // Measure actual movement: controller.velocity only contains the last Move
            // call, which the player uses for gravity separately from horizontal movement.
            if (Time.deltaTime <= 0f || !controller.isGrounded || player.IsSwimming
                || player.IsWorking || distance <= Mathf.Max(0.001f, minimumSpeed * Time.deltaTime)
                || distance > 2f || particleMaterial == null)
            {
                return;
            }

            lastStepTime = Time.time;
            if (debris == null) CreateParticles();
            EmitStep(displacement / distance);
        }

        private void CreateParticles()
        {
            debris = MeshDebrisFactory.Create(transform, particleMaterial,
                "Running Grass & Earth", 64, out chipMesh);
        }

        private void EmitStep(Vector3 direction)
        {
            rightFoot = !rightFoot;
            Vector3 side = Vector3.Cross(Vector3.up, direction);
            Vector3 origin = transform.position + side * (rightFoot ? 0.14f : -0.14f)
                - direction * 0.12f + Vector3.up * 0.07f;
            if (leftFoot != null && rightFootBone != null)
            {
                // The planted foot is lowest; use its XZ position and the grounded
                // character's sole height so ankle pivots don't emit above the shoe.
                Transform plantedFoot = leftFoot.position.y <= rightFootBone.position.y
                    ? leftFoot : rightFootBone;
                origin.x = plantedFoot.position.x;
                origin.z = plantedFoot.position.z;
            }

            for (int i = 0; i < particlesPerStep; i++)
            {
                bool grass = Random.value < grassChance;
                float size = Random.Range(particleSize.x, particleSize.y);
                Color tint = (grass ? grassColor : earthColor) * Random.Range(0.85f, 1.15f);
                tint.a = 1f;
                var particle = new ParticleSystem.EmitParams
                {
                    position = origin + side * Random.Range(-0.09f, 0.09f),
                    velocity = -direction * Random.Range(0.4f, 1.05f)
                        + side * Random.Range(-0.65f, 0.65f)
                        + Vector3.up * Random.Range(1.6f, 2f),
                    startLifetime = Random.Range(0.36f, 0.46f),
                    startSize3D = grass ? new Vector3(size * 0.55f, size * 0.18f, size)
                        : Vector3.one * size * 0.8f,
                    rotation3D = new Vector3(Random.Range(0f, 360f),
                        Random.Range(0f, 360f), Random.Range(0f, 360f)),
                    startColor = tint
                };
                debris.Emit(particle, 1);
            }
        }

        private void OnDisable()
        {
            if (debris != null) debris.Clear();
        }

        private void OnDestroy()
        {
            if (chipMesh != null) Destroy(chipMesh);
        }
    }
}
