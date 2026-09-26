using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace CryingSnow.FarmingIsland
{
    public class OrderBoardSlotUI : MonoBehaviour
    {
        [SerializeField] private Image iconImage;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text amountText;
        [SerializeField] private TMP_Text rewardText;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private Image progressFill;
        [SerializeField] private Button sellButton;
        [SerializeField] private Button deleteButton;
        [SerializeField] private TMP_Text sellButtonText;
        [SerializeField] private TMP_Text deleteButtonText;

        private const float RefreshInterval = 0.25f;
        private const float HideDuration = 0.14f;
        private const float ShowDuration = 0.24f;

        private OrderBoard orderBoard;
        private OrderBoardOrder order;
        private int orderIndex;
        private float refreshTimer;
        private Vector3 visibleScale;
        private Tween replacementTween;
        private bool isReplacing;

        private void Awake()
        {
            visibleScale = transform.localScale;
        }

        private void OnEnable()
        {
            LocalizationManager.LanguageChanged += OnLanguageChanged;
            RefreshStaticText();
        }

        private void OnDisable()
        {
            LocalizationManager.LanguageChanged -= OnLanguageChanged;
            CancelReplacementAnimation();
        }

        private void Update()
        {
            if (order == null || orderBoard == null)
                return;

            refreshTimer -= Time.unscaledDeltaTime;
            if (refreshTimer > 0f)
                return;

            refreshTimer = RefreshInterval;
            RefreshState();
        }

        public void SetUiReferences(
            Image icon,
            TMP_Text orderName,
            TMP_Text amount,
            TMP_Text reward,
            TMP_Text status,
            Image progress,
            Button sell,
            Button delete,
            TMP_Text sellLabel,
            TMP_Text deleteLabel)
        {
            iconImage = icon;
            nameText = orderName;
            amountText = amount;
            rewardText = reward;
            statusText = status;
            progressFill = progress;
            sellButton = sell;
            deleteButton = delete;
            sellButtonText = sellLabel;
            deleteButtonText = deleteLabel;
        }

        public void Initialize(OrderBoard orderBoard, int orderIndex, OrderBoardOrder order)
        {
            CancelReplacementAnimation();
            transform.localScale = visibleScale;
            BindOrder(orderBoard, orderIndex, order);
        }

        public void ReplaceAnimated(
            OrderBoard orderBoard,
            int orderIndex,
            OrderBoardOrder replacement)
        {
            if (replacement == null)
                return;

            CancelReplacementAnimation();
            isReplacing = true;
            if (sellButton != null)
                sellButton.interactable = false;
            if (deleteButton != null)
                deleteButton.interactable = false;

            Sequence sequence = DOTween.Sequence();
            replacementTween = sequence;
            sequence.SetUpdate(true);
            sequence.Append(transform
                .DOScale(Vector3.zero, HideDuration)
                .SetEase(Ease.InBack));
            sequence.AppendCallback(() =>
            {
                BindOrder(orderBoard, orderIndex, replacement);
                transform.localScale = Vector3.zero;
            });
            sequence.Append(transform
                .DOScale(visibleScale, ShowDuration)
                .SetEase(Ease.OutBack));
            sequence.OnComplete(() =>
            {
                replacementTween = null;
                isReplacing = false;
                RefreshState();
            });
        }

        private void OnDestroy()
        {
            CancelReplacementAnimation();

            if (sellButton != null)
                sellButton.onClick.RemoveListener(CompleteOrder);

            if (deleteButton != null)
                deleteButton.onClick.RemoveListener(ReplaceOrder);
        }

        private void CompleteOrder()
        {
            if (orderBoard.TryCompleteOrder(orderIndex, order))
                return;

            AudioManager.Instance.PlaySFX(AudioID.UI_Decline);
            RefreshState();
        }

        private void ReplaceOrder()
        {
            if (orderBoard.TryReplaceOrder(orderIndex, order))
                return;

            AudioManager.Instance.PlaySFX(AudioID.UI_Decline);
        }

        private void CacheButtonReferences()
        {
            if (sellButton != null && sellButtonText == null)
                sellButtonText = sellButton.GetComponentInChildren<TMP_Text>(true);

            if (deleteButton != null && deleteButtonText == null)
                deleteButtonText = deleteButton.GetComponentInChildren<TMP_Text>(true);

            if (sellButton != null && deleteButton != null && sellButton != deleteButton) return;

            Button[] buttons = GetComponentsInChildren<Button>(true);

            for (int i = 0; i < buttons.Length; i++)
            {
                Button button = buttons[i];
                if (button.name == "SellButton")
                    sellButton = button;
                else if (button.name == "DeleteButton")
                    deleteButton = button;
            }

            if (sellButton != null && sellButtonText == null)
                sellButtonText = sellButton.GetComponentInChildren<TMP_Text>(true);

            if (deleteButton != null && deleteButtonText == null)
                deleteButtonText = deleteButton.GetComponentInChildren<TMP_Text>(true);
        }

        private void BindOrder(
            OrderBoard orderBoard,
            int orderIndex,
            OrderBoardOrder order)
        {
            this.orderBoard = orderBoard;
            this.orderIndex = orderIndex;
            refreshTimer = 0f;

            CacheButtonReferences();
            SetOrder(order);

            if (sellButton != null)
            {
                sellButton.onClick.RemoveAllListeners();
                sellButton.onClick.AddListener(CompleteOrder);
            }

            if (deleteButton != null)
            {
                deleteButton.transform.SetAsLastSibling();
                deleteButton.interactable = !isReplacing;
                deleteButton.onClick.RemoveAllListeners();
                deleteButton.onClick.AddListener(ReplaceOrder);
            }
        }

        private void CancelReplacementAnimation()
        {
            replacementTween?.Kill();
            replacementTween = null;
            isReplacing = false;
        }

        private void SetOrder(OrderBoardOrder order)
        {
            this.order = order;
            if (order == null)
            {
                gameObject.SetActive(false);
                return;
            }

            gameObject.SetActive(true);

            if (iconImage != null) iconImage.sprite = order.Item.Icon;
            if (nameText != null) nameText.text = order.DisplayName;
            if (amountText != null) amountText.text = order.Amount.ToAbbreviatedString();
            RefreshReward();

            RefreshState();
        }

        private void RefreshState()
        {
            if (order == null)
            {
                if (sellButton != null) sellButton.interactable = false;
                if (deleteButton != null) deleteButton.interactable = false;
                return;
            }

            int currentAmount = orderBoard.CountPlayerItems(order);
            bool canComplete = currentAmount >= order.Amount;

            if (sellButton != null)
                sellButton.interactable = !isReplacing && canComplete;

            if (deleteButton != null)
                deleteButton.interactable = !isReplacing;

            RefreshReward();

            if (statusText != null)
                statusText.text = $"{currentAmount.ToAbbreviatedString()}/{order.Amount.ToAbbreviatedString()}";

            if (progressFill != null)
            {
                progressFill.fillAmount = order.Amount > 0
                    ? Mathf.Clamp01((float)currentAmount / order.Amount)
                    : 0f;
            }
        }

        private void RefreshReward()
        {
            if (rewardText == null || order == null) return;

            rewardText.text = EconomyModifiers
                .GetOrderCoinReward(order.Reward)
                .ToAbbreviatedString();
        }

        private void OnLanguageChanged(GameLanguage _)
        {
            RefreshStaticText();
        }

        private void RefreshStaticText()
        {
            CacheButtonReferences();

            if (nameText != null && order != null)
            {
                nameText.text = order.DisplayName;
                LocalizationManager.ApplyCurrentFont(nameText);
            }

            if (sellButtonText != null)
            {
                sellButtonText.text = LocalizationManager.Tr("ui.button.sell", "Sell");
                LocalizationManager.ApplyCurrentFont(sellButtonText);
            }

            if (deleteButtonText != null)
            {
                deleteButtonText.text = LocalizationManager.Tr(
                    "ui.button.remove",
                    "Remove");
                LocalizationManager.ApplyCurrentFont(deleteButtonText);
            }
        }
    }
}
