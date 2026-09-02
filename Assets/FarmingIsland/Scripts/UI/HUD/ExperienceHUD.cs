using System.Collections;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    public class ExperienceHUD : MonoBehaviour
    {
        [SerializeField] private Slider experienceSlider;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private TMP_Text progressText;
        [SerializeField] private TMP_Text gainPopupText;
        [SerializeField] private RectTransform gainPopupRoot;
        [SerializeField, Min(0f)] private float popupMoveUpPixels = 48f;
        [SerializeField, Min(0.05f)] private float popupDuration = 0.85f;

        [Header("Perks")]
        [SerializeField] private Button perkOpenAreaButton;
        [SerializeField] private GameObject perkPointsIndicator;
        [SerializeField] private TMP_Text perkPointsText;

        private ExperienceManager manager;
        private Coroutine subscribeCoroutine;
        private PerkManager perkManager;
        private Coroutine perkSubscribeCoroutine;
        private PerkWindow perkWindow;
        private Tween popupTween;
        private Vector2 popupStartPosition;
        private bool hasPopupStartPosition;

        private void Awake()
        {
            if (gainPopupRoot == null && gainPopupText != null)
                gainPopupRoot = gainPopupText.GetComponent<RectTransform>();

            ResolvePerkReferences();

            CachePopupStartPosition();
            HideGainPopup();
            RefreshPerkPoints();
        }

        private void OnEnable()
        {
            LocalizationManager.LanguageChanged += HandleLanguageChanged;
            if (perkOpenAreaButton != null)
                perkOpenAreaButton.onClick.AddListener(OpenPerkWindow);

            StartSubscribing();
            StartPerkSubscribing();
        }

        private void OnDisable()
        {
            LocalizationManager.LanguageChanged -= HandleLanguageChanged;
            if (perkOpenAreaButton != null)
                perkOpenAreaButton.onClick.RemoveListener(OpenPerkWindow);

            Unsubscribe();
            UnsubscribeFromPerks();

            if (subscribeCoroutine != null)
            {
                StopCoroutine(subscribeCoroutine);
                subscribeCoroutine = null;
            }

            if (perkSubscribeCoroutine != null)
            {
                StopCoroutine(perkSubscribeCoroutine);
                perkSubscribeCoroutine = null;
            }

            popupTween?.Kill();
        }

        private void StartSubscribing()
        {
            if (subscribeCoroutine != null) return;
            subscribeCoroutine = StartCoroutine(SubscribeWhenReady());
        }

        private IEnumerator SubscribeWhenReady()
        {
            while (ExperienceManager.Instance == null)
                yield return null;

            subscribeCoroutine = null;
            Subscribe(ExperienceManager.Instance);
        }

        private void Subscribe(ExperienceManager targetManager)
        {
            if (targetManager == null || manager == targetManager) return;

            Unsubscribe();
            manager = targetManager;
            manager.ProgressChanged += HandleProgressChanged;
            manager.ExperienceGainReady += ShowGainPopup;
            UpdateDisplay(manager.Level, manager.CurrentExperience, manager.ExperienceToNextLevel);
        }

        private void Unsubscribe()
        {
            if (manager == null) return;

            manager.ProgressChanged -= HandleProgressChanged;
            manager.ExperienceGainReady -= ShowGainPopup;
            manager = null;
        }

        private void ResolvePerkReferences()
        {
            if (perkOpenAreaButton == null)
            {
                Transform openArea = transform.Find("PerkClickArea");
                if (openArea != null)
                    perkOpenAreaButton = openArea.GetComponent<Button>();
            }

            if (perkPointsIndicator == null)
            {
                Transform indicator = transform.Find("PerkPointsIndicator");
                if (indicator != null)
                    perkPointsIndicator = indicator.gameObject;
            }

            if (perkPointsText == null && perkPointsIndicator != null)
            {
                Transform value = perkPointsIndicator.transform.Find("Value");
                if (value != null)
                    perkPointsText = value.GetComponent<TMP_Text>();
            }
        }

        private void StartPerkSubscribing()
        {
            if (perkSubscribeCoroutine != null)
                return;

            perkSubscribeCoroutine = StartCoroutine(SubscribeToPerksWhenReady());
        }

        private IEnumerator SubscribeToPerksWhenReady()
        {
            while (PerkManager.Instance == null
                   || !PerkManager.Instance.IsInitialized)
            {
                yield return null;
            }

            perkSubscribeCoroutine = null;
            SubscribeToPerks(PerkManager.Instance);
        }

        private void SubscribeToPerks(PerkManager targetManager)
        {
            if (targetManager == null || perkManager == targetManager)
                return;

            UnsubscribeFromPerks();
            perkManager = targetManager;
            perkManager.PerkPointsChanged += HandlePerkPointsChanged;
            RefreshPerkPoints();
        }

        private void UnsubscribeFromPerks()
        {
            if (perkManager != null)
                perkManager.PerkPointsChanged -= HandlePerkPointsChanged;

            perkManager = null;
        }

        private void HandlePerkPointsChanged(int _)
        {
            RefreshPerkPoints();
        }

        private void RefreshPerkPoints()
        {
            int availablePoints = PerkManager.Instance != null
                && PerkManager.Instance.IsInitialized
                    ? PerkManager.Instance.AvailablePoints
                    : 0;

            if (perkPointsText != null)
                perkPointsText.text = availablePoints.ToString();
            if (perkPointsIndicator != null)
                perkPointsIndicator.SetActive(availablePoints > 0);
        }

        private void OpenPerkWindow()
        {
            if (perkWindow == null)
            {
                perkWindow = FindFirstObjectByType<PerkWindow>(
                    FindObjectsInactive.Include);
            }

            if (perkWindow != null)
                perkWindow.Show();
        }

        private void HandleProgressChanged(int level, int currentExperience, int experienceToNextLevel)
        {
            UpdateDisplay(level, currentExperience, experienceToNextLevel);
        }

        private void HandleLanguageChanged(GameLanguage language)
        {
            if (manager != null)
                UpdateDisplay(manager.Level, manager.CurrentExperience, manager.ExperienceToNextLevel);
        }

        private void UpdateDisplay(int level, int currentExperience, int experienceToNextLevel)
        {
            int requiredExperience = Mathf.Max(1, experienceToNextLevel);

            if (experienceSlider != null)
            {
                experienceSlider.wholeNumbers = true;
                experienceSlider.interactable = false;
                experienceSlider.minValue = 0;
                experienceSlider.maxValue = requiredExperience;
                experienceSlider.value = Mathf.Clamp(currentExperience, 0, requiredExperience);
            }

            if (levelText != null)
                levelText.text = LocalizationManager.TrFormat("ui.experience.level_format", level);

            if (progressText != null)
                progressText.text = LocalizationManager.TrFormat(
                    "ui.experience.progress_format",
                    currentExperience.ToAbbreviatedString(),
                    requiredExperience.ToAbbreviatedString());
        }

        private void ShowGainPopup(int amount)
        {
            if (amount <= 0 || gainPopupText == null) return;

            CachePopupStartPosition();
            popupTween?.Kill();

            if (gainPopupRoot != null)
            {
                gainPopupRoot.gameObject.SetActive(true);
                gainPopupRoot.anchoredPosition = popupStartPosition;
                gainPopupRoot.localScale = Vector3.one;
            }
            else
            {
                gainPopupText.gameObject.SetActive(true);
            }

            gainPopupText.text = LocalizationManager.TrFormat("ui.experience.gain_format", amount.ToAbbreviatedString());
            SetPopupAlpha(1f);

            var sequence = DOTween.Sequence().SetUpdate(true);

            if (gainPopupRoot != null)
            {
                sequence.Insert(0f, gainPopupRoot.DOAnchorPos(popupStartPosition + Vector2.up * popupMoveUpPixels, popupDuration).SetEase(Ease.OutQuad));
                sequence.Insert(0f, gainPopupRoot.DOScale(1.12f, 0.12f).SetEase(Ease.OutBack));
                sequence.Insert(0.12f, gainPopupRoot.DOScale(1f, 0.1f));
            }

            sequence.Insert(popupDuration * 0.4f, DOTween.To(GetPopupAlpha, SetPopupAlpha, 0f, popupDuration * 0.6f));
            sequence.OnComplete(HideGainPopup);
            popupTween = sequence;
        }

        private void HideGainPopup()
        {
            popupTween?.Kill();
            popupTween = null;
            SetPopupAlpha(0f);

            if (gainPopupRoot != null)
            {
                gainPopupRoot.anchoredPosition = popupStartPosition;
                gainPopupRoot.gameObject.SetActive(false);
            }
            else if (gainPopupText != null)
            {
                gainPopupText.gameObject.SetActive(false);
            }
        }

        private void CachePopupStartPosition()
        {
            if (hasPopupStartPosition || gainPopupRoot == null) return;

            popupStartPosition = gainPopupRoot.anchoredPosition;
            hasPopupStartPosition = true;
        }

        private float GetPopupAlpha()
        {
            return gainPopupText != null ? gainPopupText.color.a : 0f;
        }

        private void SetPopupAlpha(float alpha)
        {
            if (gainPopupText == null) return;

            Color color = gainPopupText.color;
            color.a = Mathf.Clamp01(alpha);
            gainPopupText.color = color;
        }
    }
}
