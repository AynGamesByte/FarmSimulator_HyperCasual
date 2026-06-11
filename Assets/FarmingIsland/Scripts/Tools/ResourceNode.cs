using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

namespace CryingSnow.FarmingIsland
{
    public class ResourceNode : MonoBehaviour, IQuestContentSource
    {
        [SerializeField] private ItemData resourceItem;
        [SerializeField] private GatherToolType requiredTool;
        [SerializeField, Min(1)] private int minAmount = 1;
        [SerializeField, Min(1)] private int maxAmount = 3;
        [SerializeField, Min(0.05f)] private float gatherDuration = 0.65f;
        [SerializeField, Min(0f)] private float cooldownSeconds = 0.4f;
        [SerializeField] private Vector3 popupOffset = new Vector3(0f, 1.5f, 0f);

        private PlayerController currentPlayer;
        private bool isGathering;
        private bool isPointerHeld;
        private float nextMissingToolFeedbackTime;

        private void Awake()
        {
            Collider trigger = GetComponent<Collider>();
            if (trigger != null)
            {
                trigger.isTrigger = true;
            }
            else
            {
                Debug.LogWarning($"{name} needs a Collider configured as trigger for ResourceNode.");
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;

            currentPlayer = other.GetComponent<PlayerController>();
            if (currentPlayer == null) return;

            if (HasRequiredTool())
                currentPlayer.SetResourceToolContext(requiredTool);
        }

        private void OnTriggerExit(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            if (currentPlayer == null) return;

            currentPlayer.ClearResourceToolContext(requiredTool);
            isPointerHeld = false;
            currentPlayer = null;
        }

        private void Update()
        {
            if (currentPlayer == null || !currentPlayer.IsControllable)
                return;

            if (IsPointerOverUI())
            {
                if (!Input.GetMouseButton(0))
                    isPointerHeld = false;

                return;
            }

            if (Input.GetMouseButtonDown(0))
            {
                isPointerHeld = true;
                TryStartGathering();
            }

            if (Input.GetMouseButtonUp(0))
                isPointerHeld = false;

            if (isPointerHeld && !isGathering)
                TryStartGathering();
        }

        private void TryStartGathering()
        {
            if (currentPlayer == null || isGathering || currentPlayer.IsWorking)
                return;

            if (!HasRequiredTool())
            {
                ShowMissingToolFeedback();
                return;
            }

            if (resourceItem == null)
            {
                Debug.LogWarning($"{name} has no resource item assigned.");
                return;
            }

            int amount = Random.Range(minAmount, Mathf.Max(minAmount, maxAmount) + 1);
            if (!currentPlayer.Inventory.CanAddItem(resourceItem.ItemId, amount))
            {
                UIManager.Instance.ShowInventoryFullMessage();
                return;
            }

            StartCoroutine(GatherRoutine(amount));
        }

        private IEnumerator GatherRoutine(int amount)
        {
            PlayerController player = currentPlayer;
            if (player == null) yield break;

            isGathering = true;

            yield return player.PlayResourceGatherAction(requiredTool, gatherDuration);

            player.Inventory.AddItem(resourceItem.ItemId, amount);

            if (UIManager.Instance != null)
                UIManager.Instance.ShowHarvestPopup(resourceItem, amount, transform.TransformPoint(popupOffset));

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlaySFX(AudioID.Pop);

            Vibration.Vibrate();

            if (cooldownSeconds > 0f)
                yield return new WaitForSeconds(cooldownSeconds);

            isGathering = false;
        }

        private bool HasRequiredTool()
        {
            return ToolShopManager.Instance != null && ToolShopManager.Instance.IsOwned(requiredTool);
        }

        private void ShowMissingToolFeedback()
        {
            if (Time.time < nextMissingToolFeedbackTime) return;

            nextMissingToolFeedbackTime = Time.time + 0.5f;

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlaySFX(AudioID.UI_Decline);

            if (UIManager.Instance != null)
                UIManager.Instance.ShowMissingToolMessage(requiredTool);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            else
                Debug.Log($"Required tool is not owned: {requiredTool}");
#endif
        }

        private bool IsPointerOverUI()
        {
            if (EventSystem.current == null) return false;
            if (EventSystem.current.IsPointerOverGameObject()) return true;

            for (int i = 0; i < Input.touchCount; i++)
            {
                if (EventSystem.current.IsPointerOverGameObject(Input.GetTouch(i).fingerId))
                    return true;
            }

            return false;
        }

        public bool TryCreateQuestStep(out QuestStep questStep)
        {
            int targetAmount = Mathf.Max(1, maxAmount);
            questStep = QuestStep.CreateCollectItem(resourceItem, targetAmount, 150);
            return questStep != null;
        }
    }
}
