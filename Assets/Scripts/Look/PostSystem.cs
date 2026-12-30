using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Ahoy
{
    /// <summary>The lens and the grade: film curve, glow, teal shadows against amber light, a soft edge, focus on the title and haul.</summary>
    sealed class PostSystem
    {
        // our scene is lit for an exposure of 1.7 in front of the ACES curve
        const float BaseExposure = 0.75f;

        readonly VolumeProfile _profile;
        readonly Bloom _bloom;
        readonly ColorAdjustments _color;
        readonly Vignette _vignette;
        readonly SplitToning _split;
        readonly DepthOfField _lens;
        readonly SeaDepthPass _seaDepth = new SeaDepthPass();
        float _focus;

        public PostSystem(Transform parent)
        {
            _profile = ScriptableObject.CreateInstance<VolumeProfile>();
            _profile.name = "Ahoy grade";
            _profile.hideFlags = HideFlags.DontSave;

            var tone = _profile.Add<Tonemapping>(true);
            tone.mode.value = TonemappingMode.ACES;

            _bloom = _profile.Add<Bloom>(true);
            _bloom.threshold.value = 0.95f;
            _bloom.intensity.value = 0.55f;
            _bloom.scatter.value = 0.68f;
            _bloom.clamp.value = 40f;
            _bloom.tint.value = Color.white;

            _color = _profile.Add<ColorAdjustments>(true);

            _split = _profile.Add<SplitToning>(true);
            _split.highlights.value = new Color(0.56f, 0.51f, 0.44f);
            _split.balance.value = -10f;

            _vignette = _profile.Add<Vignette>(true);
            _vignette.smoothness.value = 0.5f;

            _lens = _profile.Add<DepthOfField>(true);
            _lens.mode.value = DepthOfFieldMode.Off;

            var go = new GameObject("Grade");
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<Volume>();
            v.isGlobal = true;
            v.priority = 10f;
            v.sharedProfile = _profile;
            RenderPipelineManager.beginCameraRendering += OnCamera;
        }

        void OnCamera(ScriptableRenderContext context, Camera cam)
        {
            if (_focus <= 0.01f || cam.cameraType != CameraType.Game) return;
            var data = cam.GetUniversalAdditionalCameraData();
            if (data.renderPostProcessing && data.scriptableRenderer != null) data.scriptableRenderer.EnqueuePass(_seaDepth);
        }

        public void Tick(float dt, Camera cam, LookGlobals g)
        {
            _bloom.highQualityFiltering.value = LookSettings.FancyBloom;
            _color.postExposure.value = BaseExposure + LookSettings.Brightness * 0.8f + 0.6f * AtSea.CaveLight.Eye;   // eyes grow used to the dark
            _color.colorFilter.value = Color.Lerp(Color.white, new Color(0.80f, 0.97f, 1f), g.Under);
            _vignette.intensity.value = Mathf.Lerp(Mathf.Lerp(0.26f, 0.42f, g.Under), 0.40f, g.Night);
            var mood = LookMood.Now;
            // The teal in the shadows belongs to the dusk. The black storm behind the menu has no colour but its lamps.
            _color.contrast.value = Mathf.Lerp(6f, 10f, g.Night);
            _color.saturation.value = Mathf.Lerp(mood.Saturation, 0f, g.Night);
            _split.shadows.value = Color.Lerp(new Color(0.5f, 0.5f, 0.5f), new Color(0.40f, 0.52f, 0.55f), mood.SplitTeal * (1f - g.Night));
            _vignette.color.value = Color.Lerp(new Color(0.008f, 0.009f, 0.010f), new Color(0.01f, 0.05f, 0.08f), mood.SplitTeal * (1f - g.Night));

            bool still = Run.State == RunState.Title || Run.State == RunState.Haul;
            bool can = LookSettings.DepthOfField && LookSettings.Quality >= LookQuality.Medium;
            _focus = Mathf.MoveTowards(_focus, still && can ? 1f : 0f, dt * 1.2f);
            var mode = _focus > 0.01f ? DepthOfFieldMode.Gaussian : DepthOfFieldMode.Off;
            if (_lens.mode.value != mode) _lens.mode.value = mode;
            if (mode == DepthOfFieldMode.Off || cam == null) return;
            var raft = Links.Raft != null ? Links.Raft.Transform : null;
            float subject = Run.State == RunState.Haul && raft != null ? Vector3.Distance(cam.transform.position, raft.position) + 4f : g.Night > 0.5f ? 45f : 26f;
            _lens.gaussianStart.value = subject;
            _lens.gaussianEnd.value = subject * 3.5f + 25f;
            _lens.gaussianMaxRadius.value = 0.9f * _focus;
            _lens.highQualitySampling.value = LookSettings.Quality >= LookQuality.High;
        }

        public void Dispose()
        {
            RenderPipelineManager.beginCameraRendering -= OnCamera;
            if (_profile == null) return;
            foreach (var c in _profile.components) if (c != null) Object.Destroy(c);
            Object.Destroy(_profile);
        }
    }
}
