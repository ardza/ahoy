using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Ahoy
{
    public enum LookQuality { Low, Medium, High, Ultra }

    /// <summary>
    /// Picture options for the options menu. Set a property and everything updates at once; choices are remembered.
    /// The render pipeline asset is only borrowed: its values go back when play stops.
    /// </summary>
    public static class LookSettings
    {
        public static event Action Changed;

        static LookQuality _quality = LookQuality.High;
        static float _brightness, _renderScale = 1f;
        static bool _vsync = true, _calmFlashes, _depthOfField = true;
        static UniversalRenderPipelineAsset _asset;
        static Kept _kept;

        struct Kept { public int Msaa, MainShadow, LampShadow, Cascades; public float Scale, Distance; public Vector3 Split; }

        /// The same thing as Unity's quality level, so the pause menu's Graphics row and this always agree.
        public static LookQuality Quality
        {
            get => _quality;
            set
            {
                int i = Array.IndexOf(QualitySettings.names, value.ToString());
                if (i >= 0 && i != QualitySettings.GetQualityLevel()) QualitySettings.SetQualityLevel(i, true);   // comes back through OnLevel
                else if (_quality != value) { _quality = value; Save(); }
            }
        }

        static void OnLevel(int from, int to)
        {
            var names = QualitySettings.names;
            if (to < 0 || to >= names.Length) return;
            // A project without our four levels still gets a sensible spread.
            _quality = Enum.TryParse(names[to], out LookQuality q) ? q : (LookQuality)Mathf.RoundToInt(3f * to / Mathf.Max(1, names.Length - 1));
            Save();
        }
        /// -1 darker .. 1 brighter.
        public static float Brightness { get => _brightness; set { _brightness = Mathf.Clamp(value, -1f, 1f); Save(); } }
        /// 0.5 .. 1 of the screen's resolution. Lower is faster and softer.
        public static float RenderScale { get => _renderScale; set { _renderScale = Mathf.Clamp(value, 0.5f, 1f); Save(); } }
        public static bool VSync { get => _vsync; set { _vsync = value; Save(); } }
        /// Softens lightning to a slow glow, for players sensitive to flashing.
        public static bool CalmFlashes { get => _calmFlashes; set { _calmFlashes = value; Save(); } }
        public static bool DepthOfField { get => _depthOfField; set { _depthOfField = value; Save(); } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { Changed = null; _asset = null; }

        // What each level costs. Sea grid is quads per side; sky is the size of the painted storm.
        internal static int SeaGrid => Pick(180, 240, 300, 360);
        internal static int SkySize => Pick(768, 1024, 1536, 2048);
        internal static float RainShare => Pick(0.4f, 0.7f, 1f, 1f);
        internal static float SprayShare => Pick(0.4f, 0.7f, 1f, 1.3f);
        internal static bool FancyBloom => _quality >= LookQuality.High;
        static T Pick<T>(T low, T medium, T high, T ultra) =>
            _quality == LookQuality.Low ? low : _quality == LookQuality.Medium ? medium : _quality == LookQuality.High ? high : ultra;

        internal static void Load()
        {
            _brightness = PlayerPrefs.GetFloat("look.brightness", 0f);
            _renderScale = PlayerPrefs.GetFloat("look.scale", 1f);
            _vsync = PlayerPrefs.GetInt("look.vsync", 1) == 1;
            _calmFlashes = PlayerPrefs.GetInt("look.calm", 0) == 1;
            _depthOfField = PlayerPrefs.GetInt("look.dof", 1) == 1;
            QualitySettings.activeQualityLevelChanged -= OnLevel;
            QualitySettings.activeQualityLevelChanged += OnLevel;
            Quality = (LookQuality)Mathf.Clamp(PlayerPrefs.GetInt("look.quality", (int)Guess()), 0, 3);
            Apply();
        }

        static LookQuality Guess()
        {
            int mb = SystemInfo.graphicsMemorySize;
            return mb >= 5500 ? LookQuality.High : mb >= 3500 ? LookQuality.Medium : LookQuality.Low;
        }

        static void Save()
        {
            PlayerPrefs.SetInt("look.quality", (int)_quality);
            PlayerPrefs.SetFloat("look.brightness", _brightness);
            PlayerPrefs.SetFloat("look.scale", _renderScale);
            PlayerPrefs.SetInt("look.vsync", _vsync ? 1 : 0);
            PlayerPrefs.SetInt("look.calm", _calmFlashes ? 1 : 0);
            PlayerPrefs.SetInt("look.dof", _depthOfField ? 1 : 0);
            Apply();
            Changed?.Invoke();
        }

        static void Apply()
        {
            QualitySettings.vSyncCount = _vsync ? 1 : 0;
            var a = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (a == null) { Debug.LogWarning("Look: no URP asset is active. Run the menu Ahoy > Set up project."); return; }
            if (_asset != a)
            {
                RestorePipeline();
                _asset = a;
                _kept = new Kept
                {
                    Msaa = a.msaaSampleCount, MainShadow = a.mainLightShadowmapResolution, LampShadow = a.additionalLightsShadowmapResolution,
                    Cascades = a.shadowCascadeCount, Scale = a.renderScale, Distance = a.shadowDistance, Split = a.cascade4Split
                };
            }
            a.renderScale = _renderScale;
            a.msaaSampleCount = Pick(1, 2, 4, 4);
            a.mainLightShadowmapResolution = Pick(1024, 2048, 2048, 4096);
            a.additionalLightsShadowmapResolution = Pick(1024, 1024, 2048, 2048);
            // never fewer than two: builds drop the shader variant for a single cascade
            a.shadowCascadeCount = Pick(2, 3, 4, 4);
            a.shadowDistance = Pick(30f, 40f, 50f, 60f);
            a.cascade4Split = new Vector3(0.10f, 0.24f, 0.5f);
        }

        internal static void Unload()
        {
            QualitySettings.activeQualityLevelChanged -= OnLevel;
            RestorePipeline();
        }

        static void RestorePipeline()
        {
            if (_asset == null) return;
            _asset.msaaSampleCount = _kept.Msaa; _asset.mainLightShadowmapResolution = _kept.MainShadow;
            _asset.additionalLightsShadowmapResolution = _kept.LampShadow; _asset.shadowCascadeCount = _kept.Cascades;
            _asset.renderScale = _kept.Scale; _asset.shadowDistance = _kept.Distance; _asset.cascade4Split = _kept.Split;
            _asset = null;
        }

        /// Camera options that belong to the picture, not to the camera's movement.
        internal static void Dress(Camera cam)
        {
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.allowHDR = true;
            cam.allowMSAA = true;
            cam.farClipPlane = Mathf.Max(cam.farClipPlane, 1500f);
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.dithering = true;
            data.requiresColorOption = CameraOverrideOption.On;
            data.requiresDepthOption = CameraOverrideOption.On;
            // Multisampling already smooths edges from Medium up; Low gets the cheap filter instead.
            data.antialiasing = _quality == LookQuality.Low ? AntialiasingMode.FastApproximateAntialiasing : _quality == LookQuality.Medium ? AntialiasingMode.SubpixelMorphologicalAntiAliasing : AntialiasingMode.None;
            // Renderer 0 has contact shading (SSAO), renderer 1 goes without.
            var a = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            int want = _quality == LookQuality.Low ? 1 : 0;
            if (a != null && want < a.rendererDataList.Length) data.SetRenderer(want);
        }
    }
}
