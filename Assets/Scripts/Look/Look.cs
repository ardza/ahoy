using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Ahoy
{
    /// <summary>
    /// Entry point for everything you see that isn't a model: sea, sky, rain, light, effects, grading.
    /// Later chapters can move the sun or calm the storm by setting the overrides here.
    /// </summary>
    public static class Look
    {
        /// Direction to the sun with the world level (sea space). Null = the ship chapter's low port-side sun.
        public static Vector3? SunOverride;
        /// 0 calm .. 1 full storm. Null = follow ShipMotion.Violence.
        public static float? StormOverride;
        /// 0 dry .. 1 pouring. Null = the ship chapter's own rain.
        public static float? RainOverride;
        /// 0..1: a black storm at night, grey and nearly without colour, so that lamps and lightning do the lighting. Null = never.
        public static float? NightOverride;
        /// The scene has just been cut to another place: paint the whole sky afresh instead of easing into it.
        public static void Cut() => Recut = true;
        internal static bool Recut;
        /// Raised when lightning strikes: direction in ship space, strength.
        public static event Action<Vector3, float> Lightning;
        internal static void RaiseLightning(Vector3 dir, float strength) => Lightning?.Invoke(dir, strength);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { SunOverride = null; StormOverride = null; RainOverride = null; NightOverride = null; Lightning = null; Recut = false; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            LookAssets.Load();
            Art.Paint = LookAssets.Paint;
            var go = new GameObject("Look");
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.AddComponent<LookDriver>();
        }
    }

    /// <summary>Runs the look once a frame, after the game and the camera have moved.</summary>
    [DefaultExecutionOrder(5000)]
    sealed class LookDriver : MonoBehaviour
    {
        LookGlobals _globals;
        SkySystem _sky;
        SeaSystem _sea;
        WeatherSystem _weather;
        LampSystem _lamps;
        PostSystem _post;
        Camera _dressed;

        void Awake()
        {
            LookSettings.Load();
            _globals = new LookGlobals();
            _sky = new SkySystem(transform);
            _sea = new SeaSystem(transform);
            _weather = new WeatherSystem(transform);
            _lamps = new LampSystem(transform);
            _post = new PostSystem(transform);
            Fx.Begin(transform);
            Run.Restarting += Clear;
            Run.HazardFired += OnHazard;
            SceneManager.sceneLoaded += OnScene;
            LookSettings.Changed += OnSettings;
        }

        void OnDestroy()
        {
            Run.Restarting -= Clear;
            Run.HazardFired -= OnHazard;
            SceneManager.sceneLoaded -= OnScene;
            LookSettings.Changed -= OnSettings;
            _sky.Dispose(); _sea.Dispose(); _post.Dispose();
            Fx.End();
            Sfx.PlayAt -= Hear;
            LookSettings.Unload();
        }

        // Loading a scene brings its own render settings, so ours go on afterwards.
        void OnScene(Scene s, LoadSceneMode m) => _sky.ClaimRenderSettings();
        void Start() => _sky.ClaimRenderSettings();

        void OnSettings()
        {
            _sea.Rebuild();
            _sky.Resize();
            if (_dressed != null) LookSettings.Dress(_dressed);
        }

        void Clear() { _globals.Clear(); _weather.Clear(); _lamps.Clear(); Fx.Clear(); SharkWater.Forget(); }

        void OnHazard(Hazard h) { _globals.OnHazard(h); _lamps.OnHazard(h); _weather.OnHazard(h); }

        // Every knock and splash in the game already makes a sound, so effects follow the sounds: what you hear is what you see.
        System.Action<string, Vector3, float> _heard;
        void Listen()
        {
            if (ReferenceEquals(Sfx.PlayAt, _heard)) return;   // audio may plug itself in after us
            Sfx.PlayAt -= Hear;
            Sfx.PlayAt += Hear;
            _heard = Sfx.PlayAt;
        }

        static void Hear(string id, Vector3 at, float volume)
        {
            if (id.StartsWith("splash_", System.StringComparison.Ordinal) && SharkWater.Its(at)) return;   // the shark throws its own water
            switch (id)
            {
                case "splash_small": Fx.Splash(at, 0.35f * volume); break;
                case "splash_big": Fx.Splash(at, 1.3f * volume); break;
                case "wave_hit": Fx.WaveHit(at, ShipMotion.WorldUp, 1.5f * volume); break;
                case "step_wet": case "step_wood": AtSea.GroundLook.Step(at); break;
                case "land_raft": Fx.Splash(at, 0.3f * volume); break;
                case "land": Fx.Dust(at, 0.5f * volume); break;
                case "drop": Fx.Dust(at, 0.3f * volume); break;
                case "door_jam": Fx.Dust(at, 0.6f); break;
                case "wood_crack": Fx.Debris(at, 0.4f * volume); break;
                case "mast_fall": Fx.Dust(at, 2.2f); Fx.Debris(at, 1.4f); break;
            }
        }

        void LateUpdate()
        {
            Listen();
            var cam = Links.Camera != null ? Links.Camera : Camera.main;
            if (cam != null && cam != _dressed) { _dressed = cam; LookSettings.Dress(cam); }
            float dt = Time.deltaTime;
            _lamps.Tick(dt);
            _weather.TickLightning(dt);
            _globals.Tick(dt, cam, _lamps, _weather);
            _sky.Tick(_globals);
            SharkWater.Tick(dt); Crown.Tick(dt);
            _sea.Tick(cam);
            _weather.Tick(dt, cam, _globals);
            _post.Tick(dt, cam, _globals);
            Fx.Tick();
        }
    }
}
