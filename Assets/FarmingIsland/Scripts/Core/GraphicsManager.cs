using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace CryingSnow.FarmingIsland
{
    public enum GraphicsQualityPreset
    {
        Low,
        Medium,
        High,
        Ultra
    }

    public class GraphicsManager : MonoBehaviour
    {
        private const string QualityPresetPrefsKey =
            "Graphics Quality Preset";

        public static GraphicsManager Instance { get; private set; }

        [Header("Pipeline Settings")]
        [SerializeField, Tooltip("Reference to the URP Asset to control render scale.")]
        private UniversalRenderPipelineAsset _URPAsset;

        public bool IsShadowsOn { get; private set; }
        public float CurrentRenderScale { get; private set; }
        public GraphicsQualityPreset CurrentQualityPreset { get; private set; }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
                return;
            }

            InitializeGraphics();
        }

        private void InitializeGraphics()
        {
            // 1. Frame Rate Settings
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;

            if (PlayerPrefs.HasKey(QualityPresetPrefsKey))
            {
                CurrentQualityPreset = LoadQualityPreset();
                ApplyQualityPreset(CurrentQualityPreset, true);
                return;
            }

            if (PlayerPrefs.HasKey("Render Scale")
                || PlayerPrefs.HasKey("Shadow ON"))
            {
                CurrentRenderScale = Mathf.Clamp(
                    PlayerPrefs.GetFloat("Render Scale", 0.75f),
                    0.5f,
                    1f);
                IsShadowsOn = PlayerPrefs.GetInt("Shadow ON", 1) > 0;
                CurrentQualityPreset = InferQualityPreset(CurrentRenderScale);
                ApplyRenderScale(CurrentRenderScale);
                ApplyShadows(IsShadowsOn);
                return;
            }

            CurrentQualityPreset = GraphicsQualityPreset.High;
            ApplyQualityPreset(CurrentQualityPreset, true);
        }

        public void SetQualityPreset(GraphicsQualityPreset preset)
        {
            if (!System.Enum.IsDefined(typeof(GraphicsQualityPreset), preset))
                preset = GraphicsQualityPreset.High;

            CurrentQualityPreset = preset;
            PlayerPrefs.SetInt(QualityPresetPrefsKey, (int)preset);
            ApplyQualityPreset(preset, true);
        }

        public void SetShadows(bool isOn)
        {
            IsShadowsOn = isOn;
            PlayerPrefs.SetInt("Shadow ON", isOn ? 1 : 0);
            ApplyShadows(isOn);
        }

        public void SetRenderScale(float sliderValue)
        {
            // Map slider (0–1) to render scale (0.5–1.0)
            float renderScale = Mathf.Lerp(0.5f, 1.0f, sliderValue);

            CurrentRenderScale = renderScale;
            PlayerPrefs.SetFloat("Render Scale", renderScale);
            ApplyRenderScale(renderScale);
        }

        private void ApplyShadows(bool isOn)
        {
            Light sun = RenderSettings.sun;
            if (sun != null)
            {
                sun.shadows = isOn ? LightShadows.Hard : LightShadows.None;
            }
        }

        private void ApplyRenderScale(float scale)
        {
            if (_URPAsset != null)
            {
                _URPAsset.renderScale = scale;
            }
        }

        private GraphicsQualityPreset LoadQualityPreset()
        {
            int saved = Mathf.Clamp(
                PlayerPrefs.GetInt(
                    QualityPresetPrefsKey,
                    (int)GraphicsQualityPreset.High),
                (int)GraphicsQualityPreset.Low,
                (int)GraphicsQualityPreset.Ultra);
            return (GraphicsQualityPreset)saved;
        }

        private static GraphicsQualityPreset InferQualityPreset(float scale)
        {
            if (scale <= 0.65f)
                return GraphicsQualityPreset.Low;
            if (scale <= 0.82f)
                return GraphicsQualityPreset.Medium;
            if (scale < 0.98f)
                return GraphicsQualityPreset.High;
            return GraphicsQualityPreset.Ultra;
        }

        private void ApplyQualityPreset(
            GraphicsQualityPreset preset,
            bool saveLegacyValues)
        {
            float renderScale;
            float lodBias;
            LightShadows shadows;

            switch (preset)
            {
                case GraphicsQualityPreset.Low:
                    renderScale = 0.6f;
                    lodBias = 0.6f;
                    shadows = LightShadows.None;
                    break;
                case GraphicsQualityPreset.Medium:
                    renderScale = 0.75f;
                    lodBias = 0.8f;
                    shadows = LightShadows.None;
                    break;
                case GraphicsQualityPreset.Ultra:
                    renderScale = 1f;
                    lodBias = 1.25f;
                    shadows = LightShadows.Soft;
                    break;
                default:
                    renderScale = 0.9f;
                    lodBias = 1f;
                    shadows = LightShadows.Hard;
                    break;
            }

            CurrentRenderScale = renderScale;
            IsShadowsOn = shadows != LightShadows.None;
            QualitySettings.lodBias = lodBias;
            ApplyRenderScale(renderScale);

            Light sun = RenderSettings.sun;
            if (sun != null)
                sun.shadows = shadows;

            if (!saveLegacyValues)
                return;

            PlayerPrefs.SetFloat("Render Scale", renderScale);
            PlayerPrefs.SetInt("Shadow ON", IsShadowsOn ? 1 : 0);
        }
    }
}
