using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Cinemachine;
using DG.Tweening;

namespace CryingSnow.FarmingIsland
{
    [RequireComponent(typeof(AudioSource))]
    public class FishingSpot : MonoBehaviour, IProp, IQuestContentSource
    {
        [Header("Interaction")]
        [SerializeField] private Transform interactionPoint;

        [Tooltip("The virtual camera used to view the fishing spot.")]
        [SerializeField] private CinemachineVirtualCamera virtualCamera;

        [Tooltip("Prefab for the fishing bobber that appears on the water.")]
        [SerializeField] private GameObject bobberPrefab;

        [Tooltip("Minimum wait for a bite after casting.")]
        [SerializeField] private float minCatchTime = 3f;

        [Tooltip("Maximum wait for a bite after casting.")]
        [SerializeField] private float maxCatchTime = 7f;

        [Tooltip("Minimum time interval to spawn a fish.")]
        [SerializeField] private float minSpawnTime = 60f;

        [Tooltip("Maximum time interval to spawn a fish.")]
        [SerializeField] private float maxSpawnTime = 180f;

        [Tooltip("Radius within which fish will swim around their target position.")]
        [SerializeField] private float swimRadius = 2.0f;

        [Tooltip("Speed at which the fish swims.")]
        [SerializeField] private float swimSpeed = 1.5f;

        [Tooltip("Array of fish prefabs that can be used in the fishing mini game.")]
        [SerializeField] private FishController[] fishPrefabs;

        [Header("Sound Effects")]

        [Tooltip("Sound effect played when the fishing rod is used.")]
        [SerializeField] private AudioClip fishingRodSound;

        [Tooltip("Sound effect played when a fish is hooked.")]
        [SerializeField] private AudioClip fishHookedSound;

        [Tooltip("Sound effect played when a fish escapes.")]
        [SerializeField] private AudioClip fishEscapedSound;

        [Tooltip("Sound effect played when reeling in the fishing line.")]
        [SerializeField] private AudioClip reelingInSound;

        [Tooltip("Sound effect played when letting out the fishing line.")]
        [SerializeField] private AudioClip reelingOutSound;

        [Tooltip("Sound effect played when a fish is successfully caught.")]
        [SerializeField] private AudioClip fishCaughtSound;

        [Header("Timing Fishing")]
        [SerializeField, Min(1f), Tooltip("Passive catch duration after the bite, in seconds.")]
        private float passiveCatchSeconds = 120f;

        [SerializeField, Min(1f), Tooltip("Time for the cursor to cross the timing bar.")]
        private float sweepSeconds = 3.2f;

        [SerializeField, Range(0.01f, 1f), Tooltip("Progress awarded for a successful strike before rod upgrades.")]
        private float successfulStrikeGain = 0.12f;

        [SerializeField, Range(0f, 1f), Tooltip("Progress lost on a miss before line-strength upgrades.")]
        private float missedStrikeLoss = 0.08f;

        public Location Location => Location.Fish;

        private AudioSource audioSource;

        private List<FishController> fishList = new List<FishController>();
        private bool isPlayerFishing;
        private PlayerController nearbyPlayer;
        private PlayerController activePlayer;
        private FishingMinigameUI fishingUI;
        private Transform activeBobber;
        private FishController landedFish;
        private Tween playerTurn;
        private float reelFeedbackUntil;
        private readonly Dictionary<FishController, float> originalDepths = new Dictionary<FishController, float>();

        void Awake()
        {
            audioSource = GetComponent<AudioSource>();
        }

        public void Animate(bool instant, System.Action onFinished)
        {
            for (int i = 0; i < fishPrefabs.Length; i++)
            {
                float spawnDelay = instant ? 0f : (i + 1) * 0.1f;
                StartCoroutine(SpawnFish(i, spawnDelay));
            }
        }

        void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            nearbyPlayer = other.GetComponent<PlayerController>();
            RefreshInteraction();
        }

        void OnTriggerExit(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            nearbyPlayer = null;
            PlayerInteraction.Unregister(this);
        }

        private void RefreshInteraction()
        {
            if (isPlayerFishing
                || nearbyPlayer == null
                || fishList.Count <= 0)
            {
                PlayerInteraction.Unregister(this);
                return;
            }

            PlayerInteraction.Register(
                this,
                nearbyPlayer,
                interactionPoint,
                () => LocalizationManager.Tr(
                    "ui.interaction.fish",
                    "Рыбачить"),
                StartFishing);
        }

        private void StartFishing()
        {
            if (!isPlayerFishing && nearbyPlayer != null && fishList.Count > 0)
            {
                StartCoroutine(Fishing(nearbyPlayer));
                return;
            }

            PlayerInteraction.Resume(this);
        }

        IEnumerator Fishing(PlayerController player)
        {
            if (isPlayerFishing || player == null || fishList.Count == 0) yield break;
            isPlayerFishing = true;
            activePlayer = player;
            PlayerInteraction.Unregister(this);
            ToolStats rod = ToolProgression.GetStats(ToolType.FishingRod);
            var ui = UIManager.Instance;
            try
            {
                fishingUI = ui.FishingMinigame;
                fishingUI.Struck += OnStrike;
                fishingUI.ShowWaiting();
                ui.ReleaseJoystick();
                ui.SetActiveJoystick(false);
                ui.ToggleHUD(false);
                // Hide the legacy tension widget on scenes authored with the old fishing UI.
                if (ui.LineTension != null) ui.LineTension.Toggle(false);
                player.StopFarmAction();
                player.IsControllable = false;
                virtualCamera.gameObject.SetActive(true);

                Vector3 direction = (transform.position.Flatten() - player.transform.position.Flatten()).normalized;
                if (direction.sqrMagnitude < 0.001f) direction = player.transform.forward;
                playerTurn = player.transform.DORotateQuaternion(Quaternion.LookRotation(direction), 0.3f);
                yield return WaitForFishing(0.3f);
                if (ShouldCancel()) yield break;

                player.SetAnimatorInt("FishingIndex", 1);
                player.FishingRod.SetActive(true);
                AudioManager.Instance.PlaySFX(fishingRodSound);
                yield return WaitForFishing(0.5f);
                if (ShouldCancel()) yield break;

                Vector3 bobberSpawn = player.transform.TransformPoint(new Vector3(0.5f, 2.5f, -0.5f));
                activeBobber = Instantiate(bobberPrefab, bobberSpawn, Quaternion.identity).transform;
                Transform bobber = activeBobber;
                bobber.DOJump(transform.position, 5f, 1, 1f)
                    .SetEase(Ease.OutQuint)
                    .OnComplete(() =>
                    {
                        if (bobber != null)
                            bobber.DOMoveY(transform.position.y + 0.1f, 1f).SetLoops(-1, LoopType.Yoyo);
                    });
                yield return WaitForFishing(Random.Range(minCatchTime, maxCatchTime) / rod.SafeBiteSpeed);
                if (ShouldCancel() || fishList.Count == 0) yield break;
                DestroyBobber();

                FishController hookedFish = fishList[Random.Range(0, fishList.Count)];
                if (!player.Inventory.CanAddItem(hookedFish.FishItem.ItemId, 1))
                {
                    ui.ShowInventoryFullMessage();
                    yield break;
                }
                foreach (var fish in fishList)
                {
                    originalDepths[fish] = fish.SwimDepth;
                    fish.IsPanic = true;
                    fish.SwimDepth -= fish == hookedFish ? 1f : 3f;
                }
                AudioManager.Instance.PlaySFX(fishHookedSound);
                Vibration.Vibrate();
                player.SetAnimatorInt("FishingIndex", 2);
                var game = new FishingTimingGame(Random.Range(0, int.MaxValue),
                    passiveCatchSeconds, sweepSeconds,
                    successfulStrikeGain * rod.SafeReelSpeed,
                    missedStrikeLoss / rod.SafeLineStrength);
                fishingUI.BeginCatch(game);
                audioSource.loop = true;
                reelFeedbackUntil = 0f;

                while (!game.IsCaught && !ShouldCancel())
                {
                    AudioClip clip = Time.time < reelFeedbackUntil ? reelingInSound : reelingOutSound;
                    if (audioSource.clip != clip)
                    {
                        audioSource.clip = clip;
                        if (clip != null) audioSource.Play();
                    }
                    yield return null;
                }
                if (ShouldCancel()) yield break;
                RestoreFish();
                audioSource.Stop();
                player.SetAnimatorInt("FishingIndex", 3);

                int catchAmount = PerkEffects.Roll(PerkEffectType.FishExtraCatchChance) ? 2 : 1;
                int collectedAmount = player.Inventory.AddItemUpTo(
                    hookedFish.FishItem.ItemId,
                    catchAmount);
                if (collectedAmount <= 0)
                {
                    ui.ShowInventoryFullMessage();
                    yield break;
                }

                if (collectedAmount < catchAmount)
                    ui.ShowInventoryFullMessage();

                // Commit the reward once, before cosmetic animations that can be interrupted.
                QuestEvents.ReportPlayerAction(QuestType.CatchFish);
                QuestEvents.ReportPlayerItemProgress(QuestType.CollectItem, hookedFish.FishItem.ItemId, collectedAmount);
                ui.ShowHarvestPopup(hookedFish.FishItem, collectedAmount, player.transform.position + Vector3.up * 2f);
                fishList.Remove(hookedFish);
                float spawnDelay = Random.Range(minSpawnTime, maxSpawnTime)
                    / PerkEffects.GetMultiplier(PerkEffectType.FishRespawnSpeedMultiplier);
                StartCoroutine(SpawnFish(hookedFish.FishIndex, spawnDelay));
                landedFish = hookedFish;
                hookedFish.Catch();
                AudioManager.Instance.PlaySFX(fishCaughtSound);
                hookedFish.transform.DOJump(player.transform.TransformPoint(Vector3.right), 5f, 1, 1f)
                    .SetEase(Ease.InOutFlash);
                yield return WaitForFishing(1.3f);
            }
            finally
            {
                CleanupFishing();
            }
        }

        private bool ShouldCancel()
        {
            return activePlayer == null || fishingUI == null || fishingUI.CancelRequested;
        }

        private IEnumerator WaitForFishing(float seconds)
        {
            while (seconds > 0f && !ShouldCancel())
            {
                seconds -= Time.deltaTime;
                yield return null;
            }
        }

        private void OnStrike(FishingTimingGame.StrikeResult result)
        {
            bool hit = result == FishingTimingGame.StrikeResult.Hit;
            if (hit) reelFeedbackUntil = Time.time + 0.45f;
            AudioManager.Instance.PlaySFX(hit ? fishHookedSound : fishEscapedSound);
            if (hit) Vibration.Vibrate();
        }

        private void DestroyBobber()
        {
            if (activeBobber == null) return;
            activeBobber.DOKill();
            Destroy(activeBobber.gameObject);
            activeBobber = null;
        }

        private void RestoreFish()
        {
            foreach (var entry in originalDepths)
            {
                if (entry.Key == null) continue;
                entry.Key.SwimDepth = entry.Value;
                entry.Key.IsPanic = false;
            }
            originalDepths.Clear();
        }

        private void CleanupFishing()
        {
            if (!isPlayerFishing) return;
            playerTurn?.Kill();
            playerTurn = null;
            DestroyBobber();
            RestoreFish();
            if (landedFish != null)
            {
                landedFish.transform.DOKill();
                Destroy(landedFish.gameObject);
                landedFish = null;
            }
            if (fishingUI != null)
            {
                fishingUI.Struck -= OnStrike;
                fishingUI.Hide();
            }
            if (audioSource != null)
            {
                audioSource.Stop();
                audioSource.clip = null;
                audioSource.loop = false;
            }
            if (virtualCamera != null) virtualCamera.gameObject.SetActive(false);
            if (activePlayer != null)
            {
                activePlayer.StopFishing();
                activePlayer.IsControllable = true;
            }
            activePlayer = null;
            if (UIManager.Instance != null)
            {
                UIManager.Instance.SetActiveJoystick(true);
                UIManager.Instance.ToggleHUD(true);
            }
            isPlayerFishing = false;
            if (isActiveAndEnabled)
                RefreshInteraction();
        }

        private void OnDisable()
        {
            PlayerInteraction.Unregister(this);
            nearbyPlayer = null;
            StopAllCoroutines();
            CleanupFishing();
        }

        IEnumerator SpawnFish(int prefabIndex, float spawnDelay)
        {
            yield return new WaitForSeconds(spawnDelay);

            // Ensure that the player is not currently fishing before spawning the fish
            yield return new WaitWhile(() => isPlayerFishing);

            // Calculate a random position within the defined swim radius
            var randomPos = Random.insideUnitSphere.Flatten() * swimRadius;
            var spawnPos = transform.position + randomPos;

            // Keep the prefab's authored local scale. SetParent preserves world
            // scale by default, which can produce a huge local scale while an
            // island/bridge hierarchy is being activated or rescaled.
            FishController fishPrefab = fishPrefabs[prefabIndex];
            Vector3 targetLocalScale = fishPrefab.transform.localScale;
            var fish = Instantiate(fishPrefab, spawnPos, Quaternion.identity);
            fish.transform.SetParent(transform, true);
            fish.transform.localScale = targetLocalScale;
            fishList.Add(fish);

            // Initialize the fish with its specific settings
            fish.Initialize(prefabIndex, transform.position, swimRadius, swimSpeed);
            RefreshInteraction();

            // If there was a delay before spawning (which occurs when a fishing spot is activated for the first time after a bridge purchase),
            // animate the fish's scale from zero to its normal size.
            if (spawnDelay > 0f)
            {
                fish.transform.localScale = Vector3.zero;
                fish.transform.DOScale(targetLocalScale, 1f)
                    .SetEase(Ease.OutBounce);
            }
        }

#if UNITY_EDITOR
        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, swimRadius);
        }
#endif

        public bool TryCreateQuestStep(out QuestStep questStep)
        {
            questStep = null;

            if (fishPrefabs == null || fishPrefabs.Length == 0 || fishPrefabs[0] == null)
                return false;

            questStep = QuestStep.CreateCollectItem(fishPrefabs[0].FishItem, 1, 175);
            return questStep != null;
        }
    }
}
