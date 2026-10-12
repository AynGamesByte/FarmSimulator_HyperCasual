using GamePush;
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

            if (SaveManager.Instance != null) SaveManager.Instance.Loaded += InitializeGraphics;
            GP_Init.OnReady += InitializeGraphics;
            InitializeGraphics();
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDestroy()
        {
            if (Instance != this)
                return;

            if (SaveManager.Instance != null) SaveManager.Instance.Loaded -= InitializeGraphics;
            GP_Init.OnReady -= InitializeGraphics;
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            Instance = null;
        }

        private void InitializeGraphics()
        {
            SaveManager saves = SaveManager.Instance;
            if (saves == null || !saves.IsDataLoaded) return;
            UserSettingsData settings = saves.Data.Settings;
            if (!settings.GraphicsChangedByPlayer && !GP_Init.isReady) return;

            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            string source;
            if (settings.GraphicsChangedByPlayer)
            {
                CurrentQualityPreset = settings.GraphicsQuality;
                source = "saved graphics settings";
            }
            else
            {
                bool mobile = GP_Device.IsMobile();
                CurrentQualityPreset = mobile ? GraphicsQualityPreset.High : GraphicsQualityPreset.Ultra;
                source = mobile ? "GamePush mobile default" : "GamePush desktop default";
            }
            ApplyQualityPreset(CurrentQualityPreset);
            if (settings.GraphicsChangedByPlayer)
            {
                CurrentRenderScale = settings.RenderScale;
                IsShadowsOn = settings.ShadowsEnabled;
                _currentShadowMode = IsShadowsOn ? GetPresetShadows(CurrentQualityPreset) : LightShadows.None;
                // A custom shadow toggle can enable shadows even on Low/Medium.
                if (IsShadowsOn && _currentShadowMode == LightShadows.None)
                    _currentShadowMode = LightShadows.Hard;
                ApplyRenderScale(CurrentRenderScale);
                ApplyShadows(_currentShadowMode);
            }
            else
            {
                bool changed = settings.GraphicsQuality != CurrentQualityPreset
                    || !Mathf.Approximately(settings.RenderScale, CurrentRenderScale)
                    || settings.ShadowsEnabled != IsShadowsOn;
                settings.GraphicsQuality = CurrentQualityPreset;
                settings.RenderScale = CurrentRenderScale;
                settings.ShadowsEnabled = IsShadowsOn;
                if (changed) saves.MarkDirty();
            }
            Debug.Log($"[Graphics] Applied: source={source}, preset={CurrentQualityPreset}, renderScale={CurrentRenderScale:F2}, shadows={_currentShadowMode}.");
        }

        public void SetQualityPreset(GraphicsQualityPreset preset)
        {
            SaveQualityPreference(preset);
            CurrentQualityPreset = SaveManager.Settings.GraphicsQuality;
            ApplyQualityPreset(CurrentQualityPreset);
        }

        internal static void SaveQualityPreference(GraphicsQualityPreset preset)
        {
            if (!System.Enum.IsDefined(typeof(GraphicsQualityPreset), preset))
                preset = GraphicsQualityPreset.High;
            UserSettingsData settings = SaveManager.Settings;
            settings.GraphicsChangedByPlayer = true;
            settings.GraphicsQuality = preset;
            settings.RenderScale = GetPresetRenderScale(preset);
            settings.ShadowsEnabled = GetPresetShadows(preset) != LightShadows.None;
            SaveManager.Instance?.MarkDirty();
        }

        private static float GetPresetRenderScale(GraphicsQualityPreset preset)
        {
            switch (preset)
            {
                case GraphicsQualityPreset.Low: return 0.8f;
                case GraphicsQualityPreset.Medium: return 0.85f;
                case GraphicsQualityPreset.Ultra: return 1f;
                default: return 0.9f;
            }
        }

        private static LightShadows GetPresetShadows(GraphicsQualityPreset preset)
        {
            switch (preset)
            {
                case GraphicsQualityPreset.High: return LightShadows.Hard;
                case GraphicsQualityPreset.Ultra: return LightShadows.Soft;
                default: return LightShadows.None;
            }
        }

        public void SetShadows(bool isOn)
        {
            IsShadowsOn = isOn;
            _currentShadowMode = isOn
                ? (CurrentQualityPreset == GraphicsQualityPreset.Ultra ? LightShadows.Soft : LightShadows.Hard)
                : LightShadows.None;
            SaveManager.Settings.GraphicsChangedByPlayer = true;
            SaveManager.Settings.ShadowsEnabled = isOn;
            SaveManager.Instance?.MarkDirty();
            ApplyShadows(_currentShadowMode);
        }

        public void SetRenderScale(float sliderValue)
        {
            // Map slider (0–1) to render scale (0.5–1.0)
            float renderScale = Mathf.Lerp(0.5f, 1.0f, sliderValue);

            CurrentRenderScale = renderScale;
            SaveManager.Settings.GraphicsChangedByPlayer = true;
            SaveManager.Settings.RenderScale = renderScale;
            SaveManager.Instance?.MarkDirty();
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

        private void ApplyQualityPreset(GraphicsQualityPreset preset)
        {
            float renderScale = GetPresetRenderScale(preset);
            float lodBias;
            LightShadows shadows = GetPresetShadows(preset);
            bool hdr;
            int msaaSamples;
            bool ambientOcclusion;
            int shadowResolution;
            float shadowDistance;
            int shadowCascades;

            switch (preset)
            {
                case GraphicsQualityPreset.Low:
                    lodBias = 0.6f;
                    hdr = false;
                    msaaSamples = 1;
                    ambientOcclusion = false;
                    shadowResolution = 512;
                    shadowDistance = 20f;
                    shadowCascades = 1;
                    break;
                case GraphicsQualityPreset.Medium:
                    lodBias = 0.8f;
                    hdr = false;
                    msaaSamples = 2;
                    ambientOcclusion = false;
                    shadowResolution = 512;
                    shadowDistance = 30f;
                    shadowCascades = 1;
                    break;
                case GraphicsQualityPreset.Ultra:
                    lodBias = 1.25f;
                    hdr = true;
                    msaaSamples = 4;
                    ambientOcclusion = true;
                    shadowResolution = 2048;
                    shadowDistance = 60f;
                    shadowCascades = 3;
                    break;
                default:
                    lodBias = 1f;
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
