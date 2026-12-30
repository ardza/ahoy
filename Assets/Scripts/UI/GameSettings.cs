using System;
using UnityEngine;

namespace Ahoy
{
    /// <summary>Volumes and subtitles, kept between sessions. Control settings live in the Player section.</summary>
    public static class GameSettings
    {
        static float _master, _music, _effects, _voice;
        static int _subtitles;
        static bool _hints;
        static string _name;
        static bool _loaded;

        public static event Action Changed;

        public static float Master { get { Load(); return _master; } set => Set("master", ref _master, value); }
        public static float Music { get { Load(); return _music; } set => Set("music", ref _music, value); }
        public static float Effects { get { Load(); return _effects; } set => Set("effects", ref _effects, value); }
        public static float Voice { get { Load(); return _voice; } set => Set("voice", ref _voice, value); }

        /// 0 off, 1 small, 2 medium, 3 large.
        public static int Subtitles
        {
            get { Load(); return _subtitles; }
            set { Load(); _subtitles = Mathf.Clamp(value, 0, 3); PlayerPrefs.SetInt(Key("subtitles"), _subtitles); Changed?.Invoke(); }
        }
        public static bool Hints { get { Load(); return _hints; } set { Load(); _hints = value; PlayerPrefs.SetInt(Key("hints"), value ? 1 : 0); Changed?.Invoke(); } }
        /// What friends see when playing online. Empty is fine.
        public static string PlayerName { get { Load(); return _name; } set { Load(); _name = Net.Names.Clean(value); PlayerPrefs.SetString(Key("name"), _name); Changed?.Invoke(); } }
        /// The question has been put to them, whatever they made of it.
        public static bool PlayerNameAsked => PlayerPrefs.HasKey(Key("name"));
        public static float SubtitleScale => Subtitles == 1 ? 0.82f : Subtitles == 3 ? 1.35f : 1f;

        /// Slider position to loudness: even steps by ear, silent at zero.
        public static float Gain(float slider) => slider <= 0.001f ? 0f : Mathf.Pow(slider, 1.8f);

        public static void Save() => PlayerPrefs.Save();

        static string Key(string k) => "ahoy.game." + k;

        static void Load()
        {
            if (_loaded) return;
            _loaded = true;
            _master = PlayerPrefs.GetFloat(Key("master"), 0.9f);
            _music = PlayerPrefs.GetFloat(Key("music"), 0.8f);
            _effects = PlayerPrefs.GetFloat(Key("effects"), 0.9f);
            _voice = PlayerPrefs.GetFloat(Key("voice"), 1f);
            _hints = PlayerPrefs.GetInt(Key("hints"), 1) == 1;
            _name = Net.Names.Clean(PlayerPrefs.GetString(Key("name"), ""));
            _subtitles = PlayerPrefs.GetInt(Key("subtitles"), 2);
        }

        static void Set(string key, ref float field, float value)
        {
            Load();
            field = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(Key(key), field);
            Changed?.Invoke();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() { _loaded = false; Changed = null; }
    }
}
