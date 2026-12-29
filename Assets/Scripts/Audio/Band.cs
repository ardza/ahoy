using UnityEngine;

namespace Ahoy.Audio
{
    /// <summary>
    /// The music. The sixty second tune is five recordings of the same performance, started together and held to the run's clock,
    /// so bar 42 is always the mast and the last chord is always the Bell. How loud each player is depends on how you are doing.
    /// </summary>
    sealed class Band
    {
        const int Bed = 0, Low = 1, Drums = 2, Fiddle = 3, Peril = 4;
        const float Lead = 0.25f;

        readonly AudioSource[] _run = new AudioSource[5]; readonly float[] _mix = new float[5]; readonly AudioSource _title, _good, _poor;
        float _stingVol = 1f, _titleVol = 0f, _runVol, _titleIn, _fiddle; bool _rolling; AudioSource _sting;

        public Band(AudioRoot root)
        {
            string[] names = { "bed", "low", "drums", "fiddle", "peril" };
            for (int i = 0; i < 5; i++) _run[i] = root.Bed("Band " + names[i], "Audio/Music/run_" + names[i], false);
            _title = root.Bed("Band title", "Audio/Music/title", true); _good = root.Bed("Band good", "Audio/Music/haul_good", false); _poor = root.Bed("Band poor", "Audio/Music/haul_poor", false);
        }

        public void OnState(RunState s)
        {
            switch (s)
            {
                case RunState.Title: Stop(); _titleIn = 0.4f; if (_sting != null) _sting.Stop(); break;
                case RunState.Prelude: Stop(); _titleIn = 0.4f; if (_sting != null) _sting.Stop(); break;
                case RunState.Haul:
                    _titleIn = 4f;
                    if (!HaulResult.Survived) break; // nothing to play for
                    _stingVol = 1f; _sting = HaulResult.Score >= Speech.GoodHaul ? _good : _poor;
                    _titleIn = _sting.clip != null ? _sting.clip.length - 0.6f : 0f;
                    if (_sting.clip != null) _sting.Play();
                    break;
            }
        }

        void Stop() { _rolling = false; foreach (var s in _run) s.Stop(); }

        void Roll()
        {
            _rolling = true; _runVol = 1f; _fiddle = 0.35f;
            double at = AudioSettings.dspTime + Mathf.Max(0.02f, -Run.Elapsed);
            float skip = Mathf.Max(0f, Run.Elapsed);
            foreach (var s in _run) { if (s.clip == null) continue; s.time = Mathf.Min(skip, s.clip.length - 0.1f); s.PlayScheduled(at); }
        }

        public void Tick(float dt, float gain)
        {
            if (dt <= 0f) return; // paused: every source is frozen with the listener
            var s = Run.State;
            bool clock = s == RunState.Scramble || s == RunState.Leap || s == RunState.Aboard || s == RunState.Prelude && !Practice.Active;
            if (!_rolling && clock && Run.Elapsed > -Lead && Run.Elapsed < 58f) Roll();

            // A stall can put the clock and the players apart. Pull them back together before anyone notices.
            if (_rolling && Run.Elapsed > 0.5f && Run.Elapsed < 64f)
            {
                var lead = _run[Low];
                if (lead.clip != null && lead.isPlaying && Mathf.Abs(lead.time - Run.Elapsed) > 0.11f)
                    foreach (var r in _run) if (r.clip != null) r.time = Mathf.Min(Run.Elapsed, r.clip.length - 0.1f);
            }

            // Safe early: the band puts its instruments down. Drowned: it stops.
            bool on = s == RunState.Scramble || s == RunState.Leap || s == RunState.Prelude || s == RunState.Aboard && Run.Elapsed > 56f;
            _runVol = Mathf.MoveTowards(_runVol, on ? 1f : 0f, dt * (s == RunState.Drowned ? 3f : 0.5f));
            float cargo = Links.Raft != null ? Mathf.Clamp01(Links.Raft.Load / 9f) : 0f; // the fiddle likes a full raft
            _fiddle = Mathf.MoveTowards(_fiddle, Mathf.Lerp(0.35f, 1f, cargo), dt * 0.35f);
            _mix[Bed] = 1f; _mix[Low] = 1f; _mix[Drums] = 1f; _mix[Fiddle] = _fiddle; _mix[Peril] = Mathf.InverseLerp(42.5f, 49f, Run.Elapsed);
            for (int i = 0; i < 5; i++) _run[i].volume = gain * _runVol * _mix[i] * 0.78f;

            bool calm = s == RunState.Title || s == RunState.Haul || Practice.Active;
            if (calm && _titleIn > 0f) _titleIn -= dt;
            _titleVol = Mathf.MoveTowards(_titleVol, calm && _titleIn <= 0f ? 1f : 0f, dt * (calm ? 0.4f : 1.4f));
            if (_title.clip != null)
            {
                if (_titleVol > 0f && !_title.isPlaying) { _title.time = 0f; _title.Play(); }
                else if (_titleVol <= 0f && _title.isPlaying) _title.Stop();
            }
            _title.volume = gain * _titleVol * (s == RunState.Haul ? 0.6f : 0.9f);
            _stingVol = Mathf.MoveTowards(_stingVol, s == RunState.Sea ? 0f : 1f, dt * 0.45f); // the tune ends as she draws away
            if (_sting != null) { _sting.volume = gain * 0.9f * _stingVol; if (_stingVol <= 0f && _sting.isPlaying) _sting.Stop(); }
        }
    }
}
