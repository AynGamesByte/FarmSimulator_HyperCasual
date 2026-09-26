using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CryingSnow.FarmingIsland
{
    [RequireComponent(typeof(Image))]
    public class SettingsWindow : MonoBehaviour
    {
        private const float PreferencesSaveDelay = 0.25f;

        private static readonly Color OverlayColor =
            new Color(0.02f, 0.02f, 0.04f, 0.58f);
        private static readonly Color PanelColor =
            new Color32(31, 30, 40, 255);
        private static readonly Color SectionColor =
            new Color32(39, 38, 49, 255);
        private static readonly Color RowColor =
            new Color32(53, 51, 65, 255);
        private static readonly Color TrackColor =
            new Color32(42, 40, 53, 255);
        private static readonly Color ButtonColor =
            new Color32(63, 60, 74, 255);
        private static readonly Color AccentColor =
            new Color32(255, 148, 20, 255);
        private static readonly Color CloseColor =
            new Color32(207, 47, 50, 255);
        private static readonly Color BorderColor =
            new Color32(78, 75, 89, 255);
        private static readonly Color OutlineColor =
            new Color(0f, 0f, 0f, 0.72f);

        [Header("Style")]
        [SerializeField] private Sprite roundedSprite;
        [SerializeField] private TMP_FontAsset font;

        [Header("Text")]
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text soundSectionText;
        [SerializeField] private TMP_Text graphicsSectionText;
        [SerializeField] private TMP_Text sfxLabelText;
        [SerializeField] private TMP_Text bgmLabelText;
        [SerializeField] private TMP_Text sfxPercentText;
        [SerializeField] private TMP_Text bgmPercentText;
        [SerializeField] private TMP_Text[] qualityButtonLabels =
            new TMP_Text[4];

        [Header("Controls")]
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private Slider bgmSlider;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button[] qualityButtons =
            new Button[4];
        [SerializeField] private Image[] qualityButtonImages =
            new Image[4];

#if UNITY_EDITOR
        private bool isBuilt;
#endif
        private bool isReady;
        private bool preferencesDirty;
        private float preferencesSaveTime;
        private Color neutralButtonColor = ButtonColor;

        private void Awake()
        {
            isReady = HasRequiredReferences();
            if (!isReady)
            {
                Debug.LogError(
                    "SettingsWindow prefab is missing UI references.",
                    this);
                return;
            }

            for (int i = 0; i < qualityButtonImages.Length; i++)
            {
                if (qualityButtonImages[i] == null)
                    continue;

                neutralButtonColor = qualityButtonImages[i].color;
                break;
            }

            BindUiEvents();
        }

        private void OnEnable()
        {
            transform.SetAsLastSibling();
            WindowScaleAnimation.Show(gameObject, Hide);
            LocalizationManager.LanguageChanged += OnLanguageChanged;

            if (!isReady)
                return;

            RefreshText();
            RefreshValues();
        }

        private void OnDisable()
        {
            LocalizationManager.LanguageChanged -= OnLanguageChanged;
            FlushPreferences();
        }

        private void OnDestroy()
        {
            LocalizationManager.LanguageChanged -= OnLanguageChanged;
            FlushPreferences();
            UnbindUiEvents();
        }

        private void Update()
        {
            if (preferencesDirty
                && Time.unscaledTime >= preferencesSaveTime)
            {
                FlushPreferences();
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
                FlushPreferences();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
                FlushPreferences();
        }

        public void Hide()
        {
            WindowScaleAnimation.Hide(gameObject);
        }

#if UNITY_EDITOR
        private void BuildEditorUi()
        {
            if (isBuilt)
                return;

            isBuilt = true;
            ClearLegacyChildren(true);

            RectTransform root = GetComponent<RectTransform>();
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;
            root.localScale = Vector3.one;

            Image overlay = GetComponent<Image>();
            overlay.color = OverlayColor;
            overlay.raycastTarget = true;

            roundedSprite = Resources.Load<Sprite>("FishingRounded");
            font = ResolveFont();

            RectTransform panel = CreatePanel(
                "Panel",
                root,
                PanelColor,
                new Vector2(980f, 850f));
            AddOutline(panel.gameObject, OutlineColor, new Vector2(4f, -4f));

            RectTransform marker = CreateRect("SettingsLayoutV1", panel);
            marker.sizeDelta = Vector2.zero;

            titleText = CreateText(
                "Title",
                panel,
                "SETTINGS",
                62f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(0f, 363f),
                new Vector2(680f, 82f));
            titleText.enableAutoSizing = true;
            titleText.fontSizeMin = 38f;
            titleText.fontSizeMax = 62f;

            closeButton = CreateButton(
                "CloseButton",
                panel,
                new Vector2(418f, 360f),
                new Vector2(90f, 90f),
                CloseColor);
            TMP_Text closeLabel = CreateText(
                "Label",
                closeButton.transform as RectTransform,
                "X",
                54f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                Vector2.zero,
                new Vector2(78f, 76f));
            closeLabel.characterSpacing = -3f;

            RectTransform soundSection = CreatePanel(
                "SoundSection",
                panel,
                SectionColor,
                new Vector2(850f, 290f));
            soundSection.anchoredPosition = new Vector2(0f, 135f);
            AddOutline(soundSection.gameObject, BorderColor, Vector2.one);

            soundSectionText = CreateText(
                "Header",
                soundSection,
                "SOUND",
                35f,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                new Vector2(0f, 108f),
                new Vector2(770f, 48f));

            sfxSlider = CreateAudioRow(
                soundSection,
                "SfxRow",
                string.Empty,
                35f,
                out sfxLabelText,
                out sfxPercentText);
            bgmSlider = CreateAudioRow(
                soundSection,
                "BgmRow",
                "\u266b",
                -70f,
                out bgmLabelText,
                out bgmPercentText);
            sfxLabelText.text = "Sounds";
            bgmLabelText.text = "Music";

            RectTransform graphicsSection = CreatePanel(
                "GraphicsSection",
                panel,
                SectionColor,
                new Vector2(850f, 320f));
            graphicsSection.anchoredPosition = new Vector2(0f, -205f);
            AddOutline(graphicsSection.gameObject, BorderColor, Vector2.one);

            graphicsSectionText = CreateText(
                "Header",
                graphicsSection,
                "GRAPHICS",
                35f,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                new Vector2(0f, 123f),
                new Vector2(770f, 48f));

            CreateQualityButtons(graphicsSection);
        }

        private Slider CreateAudioRow(
            RectTransform parent,
            string objectName,
            string icon,
            float y,
            out TMP_Text label,
            out TMP_Text percent)
        {
            RectTransform row = CreatePanel(
                objectName,
                parent,
                RowColor,
                new Vector2(790f, 90f));
            row.anchoredPosition = new Vector2(0f, y);

            TMP_Text iconText = CreateText(
                "Icon",
                row,
                icon,
                48f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(-345f, 0f),
                new Vector2(70f, 64f));
            iconText.color = Color.white;

            label = CreateText(
                "Name",
                row,
                string.Empty,
                31f,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft,
                new Vector2(-210f, 0f),
                new Vector2(190f, 58f));
            label.enableAutoSizing = true;
            label.fontSizeMin = 20f;
            label.fontSizeMax = 31f;

            Slider slider = CreateSlider(
                row,
                new Vector2(95f, 0f),
                new Vector2(365f, 58f));

            percent = CreateText(
                "Percent",
                row,
                "0%",
                30f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Vector2(337f, 0f),
                new Vector2(92f, 58f));
            return slider;
        }

        private Slider CreateSlider(
            RectTransform parent,
            Vector2 position,
            Vector2 size)
        {
            GameObject sliderObject = new GameObject(
                "Slider",
                typeof(RectTransform),
                typeof(Slider));
            sliderObject.transform.SetParent(parent, false);
            RectTransform rect = sliderObject.GetComponent<RectTransform>();
            SetCenteredRect(rect, position, size);

            RectTransform background = CreatePanel(
                "Background",
                rect,
                TrackColor,
                new Vector2(size.x, 24f));
            background.GetComponent<Image>().raycastTarget = false;

            RectTransform fillArea = CreateRect("Fill Area", rect);
            fillArea.anchorMin = new Vector2(0f, 0.5f);
            fillArea.anchorMax = new Vector2(1f, 0.5f);
            fillArea.pivot = new Vector2(0.5f, 0.5f);
            fillArea.sizeDelta = new Vector2(-18f, 24f);

            RectTransform fill = CreatePanel(
                "Fill",
                fillArea,
                AccentColor,
                Vector2.zero);
            Stretch(fill);
            fill.GetComponent<Image>().raycastTarget = false;

            RectTransform handleArea = CreateRect("Handle Slide Area", rect);
            handleArea.anchorMin = new Vector2(0f, 0f);
            handleArea.anchorMax = new Vector2(1f, 1f);
            handleArea.offsetMin = new Vector2(14f, 0f);
            handleArea.offsetMax = new Vector2(-14f, 0f);

            RectTransform handle = CreatePanel(
                "Handle",
                handleArea,
                new Color32(245, 245, 247, 255),
                new Vector2(48f, 48f));
            AddOutline(
                handle.gameObject,
                new Color(0f, 0f, 0f, 0.25f),
                Vector2.one);

            Slider slider = sliderObject.GetComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.direction = Slider.Direction.LeftToRight;
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.navigation = new Navigation { mode = Navigation.Mode.None };
            return slider;
        }

        private void CreateQualityButtons(RectTransform parent)
        {
            Vector2[] positions =
            {
                new Vector2(-197f, 42f),
                new Vector2(197f, 42f),
                new Vector2(-197f, -75f),
                new Vector2(197f, -75f)
            };

            for (int i = 0; i < positions.Length; i++)
            {
                GraphicsQualityPreset preset = (GraphicsQualityPreset)i;
                Button button = CreateButton(
                    $"Quality{preset}",
                    parent,
                    positions[i],
                    new Vector2(378f, 92f),
                    ButtonColor);

                qualityButtons[i] = button;
                qualityButtonImages[i] = button.GetComponent<Image>();
                qualityButtonLabels[i] = CreateText(
                    "Label",
                    button.transform as RectTransform,
                    preset.ToString().ToUpperInvariant(),
                    31f,
                    FontStyles.Bold,
                    TextAlignmentOptions.Center,
                    Vector2.zero,
                    new Vector2(350f, 70f));
                qualityButtonLabels[i].enableAutoSizing = true;
                qualityButtonLabels[i].fontSizeMin = 21f;
                qualityButtonLabels[i].fontSizeMax = 31f;
            }
        }
#endif

        private bool HasRequiredReferences()
        {
            if (titleText == null
                || soundSectionText == null
                || graphicsSectionText == null
                || sfxLabelText == null
                || bgmLabelText == null
                || sfxPercentText == null
                || bgmPercentText == null
                || sfxSlider == null
                || bgmSlider == null
                || closeButton == null
                || qualityButtons == null
                || qualityButtonImages == null
                || qualityButtonLabels == null
                || qualityButtons.Length != 4
                || qualityButtonImages.Length != 4
                || qualityButtonLabels.Length != 4)
            {
                return false;
            }

            for (int i = 0; i < 4; i++)
            {
                if (qualityButtons[i] == null
                    || qualityButtonImages[i] == null
                    || qualityButtonLabels[i] == null)
                {
                    return false;
                }
            }

            return true;
        }

        private void BindUiEvents()
        {
            closeButton.onClick.AddListener(Hide);
            sfxSlider.onValueChanged.AddListener(OnSfxVolumeChanged);
            bgmSlider.onValueChanged.AddListener(OnBgmVolumeChanged);
            qualityButtons[0].onClick.AddListener(SelectLowQuality);
            qualityButtons[1].onClick.AddListener(SelectMediumQuality);
            qualityButtons[2].onClick.AddListener(SelectHighQuality);
            qualityButtons[3].onClick.AddListener(SelectUltraQuality);
        }

        private void UnbindUiEvents()
        {
            if (!isReady)
                return;

            closeButton.onClick.RemoveListener(Hide);
            sfxSlider.onValueChanged.RemoveListener(OnSfxVolumeChanged);
            bgmSlider.onValueChanged.RemoveListener(OnBgmVolumeChanged);
            qualityButtons[0].onClick.RemoveListener(SelectLowQuality);
            qualityButtons[1].onClick.RemoveListener(SelectMediumQuality);
            qualityButtons[2].onClick.RemoveListener(SelectHighQuality);
            qualityButtons[3].onClick.RemoveListener(SelectUltraQuality);
        }

        private void SelectLowQuality()
        {
            SelectQuality(GraphicsQualityPreset.Low);
        }

        private void SelectMediumQuality()
        {
            SelectQuality(GraphicsQualityPreset.Medium);
        }

        private void SelectHighQuality()
        {
            SelectQuality(GraphicsQualityPreset.High);
        }

        private void SelectUltraQuality()
        {
            SelectQuality(GraphicsQualityPreset.Ultra);
        }

        private void SelectQuality(GraphicsQualityPreset preset)
        {
            if (GraphicsManager.Instance != null)
                GraphicsManager.Instance.SetQualityPreset(preset);
            else
                PlayerPrefs.SetInt("Graphics Quality Preset", (int)preset);

            RefreshQualitySelection(preset);
            MarkPreferencesDirty();
        }

        private void OnSfxVolumeChanged(float value)
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.SetSFXVolume(value);
            else
            {
                PlayerPrefs.SetFloat("SFX Volume Value", value);
                PlayerPrefs.SetInt("SFX ON", value > 0.0001f ? 1 : 0);
            }

            SetPercent(sfxPercentText, value);
            MarkPreferencesDirty();
        }

        private void OnBgmVolumeChanged(float value)
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.SetBGMVolume(value);
            else
            {
                PlayerPrefs.SetFloat("BGM Volume Value", value);
                PlayerPrefs.SetInt("BGM ON", value > 0.0001f ? 1 : 0);
            }

            SetPercent(bgmPercentText, value);
            MarkPreferencesDirty();
        }

        private void MarkPreferencesDirty()
        {
            preferencesDirty = true;
            preferencesSaveTime = Time.unscaledTime + PreferencesSaveDelay;
        }

        private void FlushPreferences()
        {
            if (!preferencesDirty)
                return;

            PlayerPrefs.Save();
            preferencesDirty = false;
        }

        private void RefreshValues()
        {
            float sfxVolume;
            float bgmVolume;

            if (AudioManager.Instance != null)
            {
                sfxVolume = AudioManager.Instance.SFXVolume;
                bgmVolume = AudioManager.Instance.BGMVolume;
            }
            else
            {
                sfxVolume = PlayerPrefs.GetInt("SFX ON", 1) > 0
                    ? PlayerPrefs.GetFloat("SFX Volume Value", 0.8f)
                    : 0f;
                bgmVolume = PlayerPrefs.GetInt("BGM ON", 1) > 0
                    ? PlayerPrefs.GetFloat("BGM Volume Value", 0.6f)
                    : 0f;
            }

            sfxSlider.SetValueWithoutNotify(Mathf.Clamp01(sfxVolume));
            bgmSlider.SetValueWithoutNotify(Mathf.Clamp01(bgmVolume));
            SetPercent(sfxPercentText, sfxSlider.value);
            SetPercent(bgmPercentText, bgmSlider.value);

            GraphicsQualityPreset preset = GraphicsManager.Instance != null
                ? GraphicsManager.Instance.CurrentQualityPreset
                : (GraphicsQualityPreset)Mathf.Clamp(
                    PlayerPrefs.GetInt(
                        "Graphics Quality Preset",
                        (int)GraphicsQualityPreset.High),
                    (int)GraphicsQualityPreset.Low,
                    (int)GraphicsQualityPreset.Ultra);
            RefreshQualitySelection(preset);
        }

        private void RefreshQualitySelection(GraphicsQualityPreset selected)
        {
            for (int i = 0; i < qualityButtonImages.Length; i++)
            {
                if (qualityButtonImages[i] != null)
                {
                    qualityButtonImages[i].color = i == (int)selected
                        ? AccentColor
                        : neutralButtonColor;
                }
            }
        }

        private void RefreshText()
        {
            titleText.text = LocalizationManager.Tr(
                "ui.settings.title",
                "Settings");
            soundSectionText.text = LocalizationManager.Tr(
                "ui.settings.sound_section",
                "SOUND");
            graphicsSectionText.text = LocalizationManager.Tr(
                "ui.settings.graphics_section",
                "GRAPHICS");
            sfxLabelText.text = LocalizationManager.Tr(
                "ui.settings.sfx",
                "Sounds");
            bgmLabelText.text = LocalizationManager.Tr(
                "ui.settings.bgm",
                "Music");

            string[] qualityKeys =
            {
                "ui.settings.quality_low",
                "ui.settings.quality_medium",
                "ui.settings.quality_high",
                "ui.settings.quality_ultra"
            };
            string[] fallbacks = { "LOW", "MEDIUM", "HIGH", "ULTRA" };
            for (int i = 0; i < qualityButtonLabels.Length; i++)
            {
                qualityButtonLabels[i].text = LocalizationManager.Tr(
                    qualityKeys[i],
                    fallbacks[i]);
            }

            TMP_FontAsset currentFont = ResolveFont();
            TMP_Text[] labels = GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < labels.Length; i++)
                labels[i].font = currentFont;
        }

        private void OnLanguageChanged(GameLanguage _)
        {
            RefreshText();
        }

#if UNITY_EDITOR
        private RectTransform CreatePanel(
            string objectName,
            RectTransform parent,
            Color color,
            Vector2 size)
        {
            GameObject panelObject = new GameObject(
                objectName,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            panelObject.transform.SetParent(parent, false);

            RectTransform rect = panelObject.GetComponent<RectTransform>();
            SetCenteredRect(rect, Vector2.zero, size);

            Image image = panelObject.GetComponent<Image>();
            image.color = color;
            image.sprite = roundedSprite;
            image.type = roundedSprite != null
                ? Image.Type.Sliced
                : Image.Type.Simple;
            return rect;
        }

        private Button CreateButton(
            string objectName,
            RectTransform parent,
            Vector2 position,
            Vector2 size,
            Color color)
        {
            RectTransform rect = CreatePanel(
                objectName,
                parent,
                color,
                size);
            rect.anchoredPosition = position;

            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            button.navigation = new Navigation { mode = Navigation.Mode.None };

            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 1f, 1f, 0.94f);
            colors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 1f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            return button;
        }

        private TMP_Text CreateText(
            string objectName,
            RectTransform parent,
            string value,
            float fontSize,
            FontStyles fontStyle,
            TextAlignmentOptions alignment,
            Vector2 position,
            Vector2 size)
        {
            GameObject textObject = new GameObject(
                objectName,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(TextMeshProUGUI));
            textObject.transform.SetParent(parent, false);

            TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
            text.font = font;
            text.text = value;
            text.fontSize = fontSize;
            text.fontStyle = fontStyle;
            text.alignment = alignment;
            text.color = Color.white;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            SetCenteredRect(text.rectTransform, position, size);
            return text;
        }

        private static RectTransform CreateRect(
            string objectName,
            RectTransform parent)
        {
            GameObject rectObject = new GameObject(
                objectName,
                typeof(RectTransform));
            rectObject.transform.SetParent(parent, false);
            return rectObject.GetComponent<RectTransform>();
        }

        private static void SetCenteredRect(
            RectTransform rect,
            Vector2 position,
            Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot =
                new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static Outline AddOutline(
            GameObject target,
            Color color,
            Vector2 distance)
        {
            Outline outline = target.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = distance;
            outline.useGraphicAlpha = true;
            return outline;
        }
#endif

        private TMP_FontAsset ResolveFont()
        {
            if (LocalizationManager.Instance != null)
            {
                TMP_FontAsset localized =
                    LocalizationManager.Instance.GetCurrentTmpFont();
                if (localized != null)
                    return localized;
            }

            if (font != null)
                return font;

            if (UIManager.Instance != null)
            {
                TMP_Text existing = UIManager.Instance
                    .GetComponentInChildren<TMP_Text>(true);
                if (existing != null && existing.font != null)
                    return existing.font;
            }

            return TMP_Settings.defaultFontAsset;
        }

#if UNITY_EDITOR
        private void ClearLegacyChildren(bool immediate)
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                GameObject child = transform.GetChild(i).gameObject;
                child.SetActive(false);
                if (immediate)
                    DestroyImmediate(child);
                else
                    Destroy(child);
            }
        }

        public void SetEditorAssets(
            Sprite targetRoundedSprite,
            TMP_FontAsset targetFont)
        {
            roundedSprite = targetRoundedSprite;
            font = targetFont;
        }

        public void RebuildEditorLayout()
        {
            isBuilt = false;
            qualityButtons = new Button[4];
            qualityButtonImages = new Image[4];
            qualityButtonLabels = new TMP_Text[4];
            BuildEditorUi();
        }
#endif

        private static void SetPercent(TMP_Text label, float value)
        {
            if (label != null)
                label.text = $"{Mathf.RoundToInt(value * 100f)}%";
        }
    }
}
