using UnityEngine;

namespace Ahoy
{
    /// <summary>
    /// The player's own settings, kept between sessions. The pause menu reads and writes these directly;
    /// each change is remembered and takes effect at once.
    /// </summary>
    public static class ControlSettings
    {
        static float _mouse, _stick, _rumble, _shake, _fov, _assist;
        static bool _invert, _loaded;

        /// 0.1 .. 3, 1 is normal.
        public static float MouseSensitivity { get { Load(); return _mouse; } set => Set("mouse", ref _mouse, Mathf.Clamp(value, 0.1f, 3f)); }
        /// 0.1 .. 3, 1 is normal.
        public static float StickSensitivity { get { Load(); return _stick; } set => Set("stick", ref _stick, Mathf.Clamp(value, 0.1f, 3f)); }
        public static bool InvertY { get { Load(); return _invert; } set { Load(); _invert = value; PlayerPrefs.SetInt(Key("invert"), value ? 1 : 0); } }
        /// 0 off .. 1 full.
        public static float RumbleStrength { get { Load(); return _rumble; } set => Set("rumble", ref _rumble, Mathf.Clamp01(value)); }
        /// 0 off .. 1 full. For anyone who gets queasy.
        public static float CameraShake { get { Load(); return _shake; } set => Set("shake", ref _shake, Mathf.Clamp01(value)); }
        /// Vertical, degrees. 50 .. 85.
        public static float FieldOfView { get { Load(); return _fov; } set => Set("fov", ref _fov, Mathf.Clamp(value, 50f, 85f)); }
        /// 0 off .. 1 full. How much throws are drawn to the raft.
        public static float AimAssistStrength { get { Load(); return _assist; } set => Set("assist", ref _assist, Mathf.Clamp01(value)); }

        public static void Save() => PlayerPrefs.Save();

        public static void ResetToDefaults()
        {
            foreach (var k in new[] { "mouse", "stick", "invert", "rumble", "shake", "fov", "assist" }) PlayerPrefs.DeleteKey(Key(k));
            _loaded = false;
        }

        static string Key(string k) => "ahoy.controls." + k;

        static void Load()
        {
            if (_loaded) return;
            _loaded = true;
            _mouse = PlayerPrefs.GetFloat(Key("mouse"), 1f);
            _stick = PlayerPrefs.GetFloat(Key("stick"), 1f);
            _invert = PlayerPrefs.GetInt(Key("invert"), 0) != 0;
            _rumble = PlayerPrefs.GetFloat(Key("rumble"), 0.8f);
            _shake = PlayerPrefs.GetFloat(Key("shake"), 1f);
            _fov = PlayerPrefs.GetFloat(Key("fov"), 60f);
            _assist = PlayerPrefs.GetFloat(Key("assist"), 0.75f);
        }

        static void Set(string key, ref float field, float value)
        {
            Load();
            field = value;
            PlayerPrefs.SetFloat(Key(key), value);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() => _loaded = false;
    }
}
