using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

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
        [SerializeField, Tooltip("URP Asset controlled by the graphics presets.")]
        private UniversalRenderPipelineAsset _URPAsset;

        public bool IsShadowsOn { get; private set; }
        public float CurrentRenderScale { get; private set; }
        public GraphicsQualityPreset CurrentQualityPreset { get; private set; }

        private LightShadows _currentShadowMode;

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
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDestroy()
        {
            if (Instance != this)
                return;

            SceneManager.sceneLoaded -= HandleSceneLoaded;
            Instance = null;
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

                // Apply the matching modern profile while preserving the
                // player's old render scale and shadow choice.
                ApplyQualityPreset(CurrentQualityPreset, false);
                CurrentRenderScale = Mathf.Clamp(
                    PlayerPrefs.GetFloat("Render Scale", 0.75f),
                    0.5f,
                    1f);
                IsShadowsOn = PlayerPrefs.GetInt("Shadow ON", 1) > 0;
                _currentShadowMode = IsShadowsOn
                    ? LightShadows.Hard
                    : LightShadows.None;
                ApplyRenderScale(CurrentRenderScale);
                ApplyShadows(_currentShadowMode);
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
            _currentShadowMode = isOn
                ? LightShadows.Hard
                : LightShadows.None;
            PlayerPrefs.SetInt("Shadow ON", isOn ? 1 : 0);
            ApplyShadows(_currentShadowMode);
        }

        public void SetRenderScale(float sliderValue)
        {
            // Map slider (0–1) to render scale (0.5–1.0)
            float renderScale = Mathf.Lerp(0.5f, 1.0f, sliderValue);

            CurrentRenderScale = renderScale;
            PlayerPrefs.SetFloat("Render Scale", renderScale);
            ApplyRenderScale(renderScale);
        }

        private void ApplyShadows(LightShadows shadowMode)
        {
            Light sun = RenderSettings.sun;
            if (sun != null)
                sun.shadows = shadowMode;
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
            bool hdr;
            int msaaSamples;
            bool ambientOcclusion;
            int shadowResolution;
            float shadowDistance;
            int shadowCascades;

            switch (preset)
            {
                case GraphicsQualityPreset.Low:
                    renderScale = 0.6f;
                    lodBias = 0.6f;
                    shadows = LightShadows.None;
                    hdr = false;
                    msaaSamples = 1;
                    ambientOcclusion = false;
                    shadowResolution = 512;
                    shadowDistance = 20f;
                    shadowCascades = 1;
                    break;
                case GraphicsQualityPreset.Medium:
                    renderScale = 0.75f;
                    lodBias = 0.8f;
                    shadows = LightShadows.None;
                    hdr = false;
                    msaaSamples = 2;
                    ambientOcclusion = false;
                    shadowResolution = 512;
                    shadowDistance = 30f;
                    shadowCascades = 1;
                    break;
                case GraphicsQualityPreset.Ultra:
                    renderScale = 1f;
                    lodBias = 1.25f;
                    shadows = LightShadows.Soft;
                    hdr = true;
                    msaaSamples = 4;
                    ambientOcclusion = true;
                    shadowResolution = 2048;
                    shadowDistance = 60f;
                    shadowCascades = 3;
                    break;
                default:
                    renderScale = 0.9f;
                    lodBias = 1f;
                    shadows = LightShadows.Hard;
                    hdr = false;
                    msaaSamples = 2;
                    ambientOcclusion = true;
                    shadowResolution = 1024;
                    shadowDistance = 40f;
                    shadowCascades = 2;
                    break;
            }

            CurrentRenderScale = renderScale;
            IsShadowsOn = shadows != LightShadows.None;
            _currentShadowMode = shadows;
            QualitySettings.lodBias = lodBias;
            ApplyPipelineSettings(
                renderScale,
                hdr,
                msaaSamples,
                shadowResolution,
                shadowDistance,
                shadowCascades,
                ambientOcclusion);
            ApplyShadows(shadows);

            if (!saveLegacyValues)
                return;

            PlayerPrefs.SetFloat("Render Scale", renderScale);
            PlayerPrefs.SetInt("Shadow ON", IsShadowsOn ? 1 : 0);
        }

        private void ApplyPipelineSettings(
            float renderScale,
            bool hdr,
            int msaaSamples,
            int shadowResolution,
            float shadowDistance,
            int shadowCascades,
            bool ambientOcclusion)
        {
            if (_URPAsset == null)
                return;

            _URPAsset.renderScale = renderScale;
            _URPAsset.supportsHDR = hdr;
            _URPAsset.msaaSampleCount = msaaSamples;
            QualitySettings.antiAliasing = msaaSamples > 1
                ? msaaSamples
                : 0;
            _URPAsset.mainLightShadowmapResolution = shadowResolution;
            _URPAsset.shadowDistance = shadowDistance;
            _URPAsset.shadowCascadeCount = shadowCascades;

            // The water shader samples Scene Color. Keep both textures on for
            // every preset until a dedicated visual A/B pass proves otherwise.
            _URPAsset.supportsCameraOpaqueTexture = true;
            _URPAsset.supportsCameraDepthTexture = true;

            SetAmbientOcclusionActive(ambientOcclusion);
        }

        private void SetAmbientOcclusionActive(bool isActive)
        {
            if (_URPAsset == null)
                return;

            var rendererDataList = _URPAsset.rendererDataList;
            for (int rendererIndex = 0;
                 rendererIndex < rendererDataList.Length;
                 rendererIndex++)
            {
                var rendererData = rendererDataList[rendererIndex];
                if (rendererData == null)
                    continue;

                var rendererFeatures = rendererData.rendererFeatures;
                for (int featureIndex = 0;
                     featureIndex < rendererFeatures.Count;
                     featureIndex++)
                {
                    if (rendererFeatures[featureIndex]
                        is ScreenSpaceAmbientOcclusion ambientOcclusion)
                    {
                        ambientOcclusion.SetActive(isActive);
                    }
                }
            }
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            ApplyShadows(_currentShadowMode);
        }
    }
}
