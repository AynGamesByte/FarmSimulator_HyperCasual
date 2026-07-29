using System.Collections;
using UnityEngine;
using DG.Tweening;

namespace CryingSnow.FarmingIsland
{
    [RequireComponent(typeof(Animator))]
    public class AnimalController : MonoBehaviour, IProp
    {
        [Tooltip("The speed at which the animal moves while wandering.")]
        [SerializeField] private float movingSpeed = 1f;

        [Tooltip("The rotation speed of the animal in degrees per second.")]
        [SerializeField] private float turningSpeed = 360f;

        [Tooltip("Vertical offset applied while the animal moves.")]
        [SerializeField] private float baseOffset = 0f;

        [Tooltip("The radius within which the animal will wander.")]
        [SerializeField] private float wanderRadius = 4f;

        [Tooltip("Local route used by this animal. Keep it near the animal's spawn island.")]
        [SerializeField] private WaypointPath waypointPath;

        [Tooltip("Possible animation triggers that the animal may randomly perform.")]
        [SerializeField] private string[] actionTriggers;

        public Location Location => Location.None; // Represents the location type; not used here.

        private Animator animator; // Animator component controlling the animal's animations.
        private Vector3 spawnPosition;
        private Vector3 originalScale;
        private int waypointIndex;
        private int waypointDirection = 1;
        private bool initialized;

        void Awake()
        {
            animator = GetComponent<Animator>();
            spawnPosition = transform.position;
            originalScale = transform.localScale;
            gameObject.SetActive(false);
        }

        void IProp.Animate(bool instant, System.Action onFinished)
        {
            Activate(instant, onFinished);
        }

        public void ActivateForHabitat(
            Vector3 position,
            float newWanderRadius,
            bool instant)
        {
            transform.position = position;
            spawnPosition = position;
            waypointPath = null;
            wanderRadius = Mathf.Max(0.5f, newWanderRadius);
            Activate(instant, null);
        }

        private void Activate(bool instant, System.Action onFinished)
        {
            gameObject.SetActive(true);

            if (initialized)
            {
                onFinished?.Invoke();
                return;
            }

            initialized = true;
            StartCoroutine(Initialize(instant, onFinished));
        }

        IEnumerator Initialize(bool instant, System.Action onFinished)
        {
            if (!instant)
            {
                // Scale in the animal smoothly using a bounce effect.
                transform.localScale = Vector3.zero;
                yield return transform.DOScale(originalScale, 1f)
                    .SetEase(Ease.OutBounce)
                    .WaitForCompletion();
            }
            else
            {
                transform.localScale = originalScale;
            }

            onFinished?.Invoke();

            // Start the wandering behavior after initialization.
            StartCoroutine(Wander());
        }

        IEnumerator Wander()
        {
            Vector3 destination = GetNextDestination();
            animator.SetBool("IsMoving", true);

            yield return MoveTo(destination);
            animator.SetBool("IsMoving", false);

            // Wait for a random amount of time before deciding the next action.
            yield return new WaitForSeconds(Random.Range(1f, 5f));
            DecideNextAction();
        }

        private Vector3 GetNextDestination()
        {
            if (waypointPath == null || !waypointPath.IsValid)
            {
                return spawnPosition + Random.insideUnitSphere.Flatten() * wanderRadius;
            }

            Vector3 destination = waypointPath.GetPoint(waypointIndex);

            if (waypointPath.Count > 1)
            {
                if (waypointIndex >= waypointPath.Count - 1) waypointDirection = -1;
                else if (waypointIndex <= 0) waypointDirection = 1;

                waypointIndex += waypointDirection;
            }

            return destination;
        }

        private IEnumerator MoveTo(Vector3 destination)
        {
            destination.y = transform.position.y + baseOffset;

            while ((destination - transform.position).Flatten().sqrMagnitude > 0.01f)
            {
                Vector3 direction = (destination - transform.position).Flatten();

                if (direction.sqrMagnitude > 0.001f)
                {
                    Quaternion targetRotation = Quaternion.LookRotation(direction);
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, turningSpeed * Time.deltaTime);
                    transform.position = Vector3.MoveTowards(transform.position, destination, movingSpeed * Time.deltaTime);
                }

                yield return null;
            }
        }

        IEnumerator DoRandomAction()
        {
            int randomIndex = Random.Range(0, actionTriggers.Length);
            string randomAction = actionTriggers[randomIndex];
            animator.SetTrigger(randomAction); // Trigger the random animation.

            yield return new WaitForSeconds(0.3f); // Wait for the animation transition.
            yield return new WaitForSeconds(animator.GetCurrentAnimatorStateInfo(0).length); // Wait for the animation to finish.

            DecideNextAction();
        }

        public void DecideNextAction()
        {
            int nextAction = actionTriggers != null && actionTriggers.Length > 0 ? Random.Range(0, 2) : 0;

            if (nextAction == 0) StartCoroutine(Wander()); // 50% chance to wander again.
            else StartCoroutine(DoRandomAction()); // 50% chance to perform a random action.
        }

        public void InteruptMovement()
        {
            StopAllCoroutines(); // Stop any current wandering or actions.
            animator.SetBool("IsMoving", false);
        }

        public void SetAnimatorBool(string parameter, bool value)
        {
            animator.SetBool(parameter, value);
        }
    }
}
