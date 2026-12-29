using UnityEngine;
using UnityEngine.Rendering;

namespace Ahoy
{
    /// <summary>
    /// The storm. Clouds are ray-marched into a half-octahedral map a strip at a time, and the sky, the sea's
    /// reflections, wet decks and ambient light all read that one map, so they always agree.
    /// </summary>
    sealed class SkySystem
    {
        const int Strips = 48;
        static readonly int SkyA = Shader.PropertyToID("_AhoySkyA"), SkyB = Shader.PropertyToID("_AhoySkyB"), Blend = Shader.PropertyToID("_AhoySkyBlend"),
            Size = Shader.PropertyToID("_AhoySkySize"), Sea = Shader.PropertyToID("_AhoySea"), SunSea = Shader.PropertyToID("_AhoySunSea");

        readonly Light _sun;
        readonly Material _sky, _bake;
        readonly CommandBuffer _cmd = new CommandBuffer { name = "Ahoy paint sky" };
        readonly MaterialPropertyBlock _props = new MaterialPropertyBlock();
        readonly RenderTexture[] _maps = new RenderTexture[3];   // showing, next, being painted
        int _size, _strip;
        Vector4 _seaThen; Vector3 _sunThen;

        public SkySystem(Transform parent)
        {
            var go = new GameObject("Sun");
            go.transform.SetParent(parent, false);
            _sun = go.AddComponent<Light>();
            _sun.type = LightType.Directional;
            _sun.shadows = LightShadows.Soft;
            _sun.shadowStrength = 0.92f;
            _sky = LookAssets.Make(LookAssets.Sky, "Sky");
            _bake = LookAssets.Make(LookAssets.SkyBake, "Sky painter");
            Resize();
        }

        public void ClaimRenderSettings()
        {
            RenderSettings.skybox = _sky;
            RenderSettings.sun = _sun;
            RenderSettings.fog = false;                    // our shaders do their own haze
            RenderSettings.ambientMode = AmbientMode.Trilight;    // only for materials that aren't ours
            RenderSettings.ambientSkyColor = new Color(0.32f, 0.52f, 0.56f);
            RenderSettings.ambientEquatorColor = new Color(0.36f, 0.42f, 0.40f);
            RenderSettings.ambientGroundColor = new Color(0.16f, 0.20f, 0.20f);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.reflectionIntensity = 0f;
        }

        public void Resize()
        {
            if (_bake == null || _size == LookSettings.SkySize) return;
            Release();
            _size = LookSettings.SkySize;
            for (int i = 0; i < 3; i++)
            {
                _maps[i] = new RenderTexture(_size, _size, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear)
                { name = "Storm sky " + i, useMipMap = true, autoGenerateMips = false, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, hideFlags = HideFlags.DontSave };
                _maps[i].Create();
            }
            _strip = -1;   // paint a whole one before the next frame
        }

        void Paint(RenderTexture to, int y, int height)
        {
            _props.SetVector(Size, new Vector4(_size, _size, 1f / _size, 1f / _size));
            _props.SetVector(Sea, _seaThen);
            _props.SetVector(SunSea, _sunThen);
            _cmd.Clear();
            _cmd.SetRenderTarget(to, 0);
            _cmd.SetViewport(new Rect(0, 0, _size, _size));
            _cmd.EnableScissorRect(new Rect(0, y, _size, height));
            _cmd.DrawProcedural(Matrix4x4.identity, _bake, 0, MeshTopology.Triangles, 3, 1, _props);
            _cmd.DisableScissorRect();
            Graphics.ExecuteCommandBuffer(_cmd);
        }

        // A map takes many strips to paint; freeze its moment so the strips join up.
        void Freeze(LookGlobals g) { _seaThen = new Vector4(0f, 0f, g.Storm, ShipMotion.SeaTime); _sunThen = g.SunDirSea; }

        public void Tick(LookGlobals g)
        {
            // Point the light itself: colour is linear in the shaders, gamma on the component.
            _sun.transform.rotation = Quaternion.LookRotation(-g.SunDirShip, Mathf.Abs(g.SunDirShip.y) > 0.98f ? Vector3.forward : Vector3.up);
            float peak = Mathf.Max(0.0001f, g.SunLinear.maxColorComponent);
            _sun.color = (g.SunLinear / peak).gamma;
            _sun.intensity = peak;
            if (_bake == null) return;
            // Graphics drivers can drop these when the window changes; paint afresh if so.
            for (int i = 0; i < 3; i++) if (!_maps[i].IsCreated()) { _maps[i].Create(); _strip = -1; }

            if (Look.Recut) { Look.Recut = false; _strip = -1; }
            if (_strip < 0)
            {
                Freeze(g);
                Paint(_maps[0], 0, _size);
                _maps[0].GenerateMips();
                Graphics.CopyTexture(_maps[0], _maps[1]);
                _strip = 0;
                Freeze(g);
            }
            int step = Mathf.CeilToInt(_size / (float)Strips);
            Paint(_maps[2], _strip * step, Mathf.Min(step, _size - _strip * step));
            _strip++;
            float blend = _strip / (float)Strips;
            if (_strip * step >= _size)
            {
                _maps[2].GenerateMips();
                var old = _maps[0];
                _maps[0] = _maps[1]; _maps[1] = _maps[2]; _maps[2] = old;
                _strip = 0; blend = 0f;
                Freeze(g);
            }
            Shader.SetGlobalTexture(SkyA, _maps[0]);
            Shader.SetGlobalTexture(SkyB, _maps[1]);
            Shader.SetGlobalVector(Blend, new Vector4(blend, Mathf.Log(_size, 2f), 0f, 0f));
        }

        void Release()
        {
            for (int i = 0; i < 3; i++) if (_maps[i] != null) { _maps[i].Release(); Object.Destroy(_maps[i]); _maps[i] = null; }
        }

        public void Dispose() { Release(); _cmd.Release(); _size = 0; }
    }
}
