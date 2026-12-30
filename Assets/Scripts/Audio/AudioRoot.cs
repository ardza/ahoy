using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ahoy.Audio
{
    /// <summary>
    /// Everything you hear. Plugs itself into Sfx, owns the one pair of ears, a pool of positioned sources, the weather and hull beds,
    /// the band and the voices, and turns each down to make room for the others.
    /// </summary>
    [DefaultExecutionOrder(6000)]
    public sealed class AudioRoot : MonoBehaviour
    {
        const int Voices = 26, UiVoices = 5;

        sealed class Voice { public AudioSource Src; public AudioLowPassFilter Muffle; public Transform T; public float Vol, Started; public int Priority; public bool Hold; }

        static AudioRoot _instance;

        SoundBank _bank; Beds _beds; Band _band; SharkSound _shark; RodSound _rod; CaveSound _cave; Speech _speech; Transform _ear; AudioLowPassFilter _water;
        readonly Voice[] _pool = new Voice[Voices]; readonly AudioSource[] _ui = new AudioSource[UiVoices]; readonly float[] _uiVol = new float[UiVoices];
        int _nextUi; float _hush, _under, _bellAt = -99f, _was; bool _rang;

        /// 0 .. 1: how far the captain's head is under water.
        public float Under => _under;
        /// True when the captain is below deck.
        public bool Below { get; private set; }
        public SoundBank Bank => _bank;
        /// 0 .. 1: how far the sea has dropped back because of what is under it.
        public float Still => _shark.Still;
        /// 0 .. 1: under the hill.
        public float InCave => _cave.In;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (_instance != null) return;
            var go = new GameObject("Ahoy Audio");
            DontDestroyOnLoad(go);
            go.AddComponent<AudioRoot>();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() { _instance = null; AudioListener.pause = false; }

        void Awake()
        {
            _instance = this;
            _ear = Child("Ears"); _ear.gameObject.AddComponent<AudioListener>();
            _water = _ear.gameObject.AddComponent<AudioLowPassFilter>(); _water.cutoffFrequency = 22000f; _water.lowpassResonanceQ = 1f; _water.enabled = false;
            _ear.gameObject.AddComponent<Ceiling>();

            _bank = new SoundBank();
            for (int i = 0; i < Voices; i++)
            {
                var t = Child("Voice"); var s = t.gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false; s.spatialBlend = 1f; s.rolloffMode = AudioRolloffMode.Logarithmic; s.dopplerLevel = 0f; s.maxDistance = 140f; s.spread = 35f;
                var m = t.gameObject.AddComponent<AudioLowPassFilter>(); m.enabled = false;
                _pool[i] = new Voice { Src = s, Muffle = m, T = t };
            }
            for (int i = 0; i < UiVoices; i++) { _ui[i] = Child("Flat").gameObject.AddComponent<AudioSource>(); Flat(_ui[i]); }
            _shark = new SharkSound(this); _rod = new RodSound(this); _cave = new CaveSound(this, _ear); _beds = new Beds(this); _band = new Band(this); _speech = new Speech(this);

            Sfx.PlayAt += PlayAt; Sfx.PlayUi += PlayUi; Sfx.Bark += _speech.Bark;
            Run.StateChanged += OnState; Run.HazardFired += OnHazard; Run.Restarting += OnRestarting;
            SceneManager.sceneLoaded += OnScene;
            OnState(Run.State);
        }

        void OnDestroy()
        {
            Sfx.PlayAt -= PlayAt; Sfx.PlayUi -= PlayUi; if (_speech != null) { Sfx.Bark -= _speech.Bark; _speech.Dispose(); }
            Run.StateChanged -= OnState; Run.HazardFired -= OnHazard; Run.Restarting -= OnRestarting;
            SceneManager.sceneLoaded -= OnScene;
            if (_instance == this) { _instance = null; AudioListener.pause = false; }
        }

        internal Transform Child(string name) { var t = new GameObject(name).transform; t.SetParent(transform, false); return t; }

        /// Menu sounds: no position, and not silenced by the pause.
        static void Flat(AudioSource s) { s.playOnAwake = false; s.spatialBlend = 0f; s.ignoreListenerPause = true; s.priority = 0; s.reverbZoneMix = 0f; }

        /// A looping or scheduled source that is part of the background.
        internal AudioSource Bed(string name, string path, bool loop)
        {
            var clip = Resources.Load<AudioClip>(path);
            if (clip == null) Debug.LogWarning("Ahoy audio: missing " + path);
            var s = Child(name).gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false; s.clip = clip; s.loop = loop; s.spatialBlend = 0f; s.volume = 0f; s.priority = 1; s.reverbZoneMix = 0f;
            return s;
        }

        /// Only one pair of ears, whatever the scene came with.
        void OnScene(Scene s, LoadSceneMode m)
        {
            foreach (var l in FindObjectsByType<AudioListener>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (l.transform != _ear) l.enabled = false;
        }

        // ------------------------------------------------------------------ one-shots

        void PlayAt(string id, Vector3 at, float volume)
        {
            _speech.Heard(id, at);
            Shot(id, at, volume, 1f);
        }

        internal void Shot(string id, Vector3 at, float volume, float pitch)
        {
            if (volume <= 0.01f) return;
            var clip = _bank.Pick(id, out var mix);
            if (clip == null) return;
            var v = Free(mix.Priority);
            if (v == null) return;
            v.T.position = at; v.Vol = Mathf.Clamp01(volume) * mix.Gain; v.Started = Time.unscaledTime; v.Priority = mix.Priority; v.Hold = ShipMotion.InsideHold(at);
            var s = v.Src; s.clip = clip; s.priority = mix.Priority; s.minDistance = mix.Near; s.pitch = pitch * (1f + Random.Range(-mix.Wobble, mix.Wobble));
            Place(v);
            s.Play();
            if (id == "mast_fall") Hush(0.75f); else if (id == "bell_toll") Hush(1f);
        }

        /// A silent source, or failing that the least important one, oldest first.
        Voice Free(int priority)
        {
            Voice worst = null;
            foreach (var v in _pool)
            {
                if (!v.Src.isPlaying) return v;
                if (v.Priority < priority) continue;
                if (worst == null || v.Priority > worst.Priority || v.Priority == worst.Priority && v.Started < worst.Started) worst = v;
            }
            return worst;
        }

        /// A deck between you and it takes the edge off.
        void Place(Voice v)
        {
            bool through = v.Hold != Below;
            if (v.Muffle.enabled != through) v.Muffle.enabled = through;
            if (through) v.Muffle.cutoffFrequency = 1300f;
            v.Src.volume = v.Vol * (through ? 0.75f : 1f) * GameSettings.Gain(GameSettings.Effects) * GameSettings.Gain(GameSettings.Master);
        }

        void PlayUi(string id, float volume)
        {
            if (id == "bell_toll")
            {
                // The ship rings it for the drowned, the clock rings it at zero. It never rings twice at once.
                if (Time.unscaledTime - _bellAt < 4f) return;
                _bellAt = Time.unscaledTime; Hush(1f);
            }
            var clip = _bank.Pick(id, out var mix);
            if (clip == null) return;
            int i = _nextUi; _nextUi = (_nextUi + 1) % UiVoices;
            var s = _ui[i]; _uiVol[i] = Mathf.Clamp01(volume) * mix.Gain;
            s.clip = clip; s.pitch = 1f + Random.Range(-mix.Wobble, mix.Wobble); s.volume = UiGain(i); s.Play();
        }

        float UiGain(int i) => _uiVol[i] * GameSettings.Gain(GameSettings.Effects) * GameSettings.Gain(GameSettings.Master);

        /// Pull the band and the weather back for something that matters.
        internal void Hush(float amount) => _hush = Mathf.Max(_hush, amount);

        // ------------------------------------------------------------------ following the run

        void OnState(RunState s) { if (s != RunState.Sea) { _shark.Clear(); _rod.Clear(); _cave.Clear(); } _band.OnState(s); _speech.OnState(s); if (s == RunState.Prelude) _rang = false; }

        void OnHazard(Hazard h)
        {
            if (h == Hazard.MastWarning) Shot("mast_groan", ShipLayout.MastBase + Vector3.up * 3f, 1f, 1f);
            _speech.OnHazard(h);
        }

        /// Whose ears these are: the captain's, or once lost, the friend's.
        internal IPlayer Who => Net.Duo.Watching ? Net.Duo.Friend : Links.Player;

        void OnRestarting()
        {
            foreach (var v in _pool) v.Src.Stop();
            foreach (var u in _ui) if (u.clip != null && u.clip.name.StartsWith("bell")) u.Stop();
            _hush = 0f; _bellAt = -99f; _speech.Clear(); _shark.Clear(); _rod.Clear(); _cave.Clear();
        }

        void LateUpdate()
        {
            if (AudioListener.pause != Run.Paused) AudioListener.pause = Run.Paused;
            for (int i = 0; i < UiVoices; i++) if (_ui[i].isPlaying) _ui[i].volume = UiGain(i);
            if (Run.Paused) { _band.Tick(0f, 1f); return; }

            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            var cam = Links.Camera; var who = Who?.Transform;
            if (cam != null) _ear.SetPositionAndRotation(cam.transform.position, cam.transform.rotation);

            bool film = Run.State == RunState.Title || Run.State == RunState.Haul;
            var head = !film && who != null ? who.position + Vector3.up * 1.45f : _ear.position;
            Below = !film && ShipMotion.InsideHold(head);
            float depth = Below ? ShipMotion.HoldDepth(head) : film ? -1f : ShipMotion.SeaDepth(head);
            bool wet = Run.State == RunState.Drowned && !Net.Duo.Watching || depth > 0.05f && (Below || Who != null && Who.InWater);
            _under = Mathf.MoveTowards(_under, wet ? 1f : 0f, dt * (wet ? 7f : 4f));
            bool filter = _under > 0.01f;
            if (_water.enabled != filter) _water.enabled = filter;
            if (filter) _water.cutoffFrequency = Mathf.Lerp(19000f, 620f, Mathf.Sqrt(_under));

            foreach (var v in _pool) if (v.Src.isPlaying) Place(v);

            // The band's last chord lands on the Bell, so ring it on the dot.
            if (!_rang && Run.Elapsed >= RunClock.Length && _was < RunClock.Length && (Run.State == RunState.Scramble || Run.State == RunState.Leap || Run.State == RunState.Aboard))
            {
                _rang = true; PlayUi("bell_toll", 1f);
            }
            _was = Run.Elapsed;

            _hush = Mathf.MoveTowards(_hush, 0f, dt * 0.45f);
            _speech.Tick(dt);
            float master = GameSettings.Gain(GameSettings.Master), talk = _speech.Talking;
            float quiet = Mathf.Clamp01(_hush * 1.4f);
            float effects = master * GameSettings.Gain(GameSettings.Effects); _shark.Tick(Time.unscaledDeltaTime, effects); _rod.Tick(dt, effects); _cave.Tick(dt, effects, _ear.position);
            _beds.Tick(dt, master * GameSettings.Gain(GameSettings.Effects) * (1f - 0.28f * talk) * (1f - 0.35f * quiet));
            _band.Tick(dt, master * GameSettings.Gain(GameSettings.Music) * (1f - 0.42f * talk) * (1f - 0.5f * quiet));
        }
    }

    /// <summary>Last thing before the speakers: when everything goes off at once, turn down for a moment instead of crackling.</summary>
    public sealed class Ceiling : MonoBehaviour
    {
        const float Top = 0.92f;
        float _gain = 1f; volatile int _rate = 48000;

        void Awake() => _rate = Mathf.Max(8000, AudioSettings.outputSampleRate);

        void OnAudioFilterRead(float[] data, int channels)
        {
            float back = 1f / (0.22f * _rate), down = 1f / (0.0012f * _rate);
            for (int i = 0; i < data.Length; i += channels)
            {
                float peak = 0f;
                for (int c = 0; c < channels; c++) { float a = data[i + c]; if (a < 0f) a = -a; if (a > peak) peak = a; }
                float want = peak > 0.8f ? 0.8f / peak : 1f;
                _gain += (want - _gain) * (want < _gain ? down : back);
                for (int c = 0; c < channels; c++)
                {
                    float x = data[i + c] * _gain, a = x < 0f ? -x : x;
                    if (a > 0.8f) { a = 0.8f + (Top - 0.8f) * (1f - 1f / (1f + (a - 0.8f) / (Top - 0.8f))); x = x < 0f ? -a : a; } // the first instant of a crack, rounded off
                    data[i + c] = x;
                }
            }
        }
    }
}
