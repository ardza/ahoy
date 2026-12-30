using UnityEngine;

namespace Ahoy.Audio
{
    /// What the shark is at. Swimmer: after somebody in the water. Dead: afloat, and quiet.
    public enum SharkPhase { None, Fin, Under, Rush, Hold, Swimmer, Dead }

    /// <summary>
    /// How the shark is heard. The sea says where it is, when it will bite and when it was hit; everything else is worked out here.
    /// The tail and the last roll are ordinary sounds: shark_tail and shark_roll through Sfx.PlayAt.
    /// </summary>
    public static class Shark
    {
        internal static SharkSound It;

        /// Every frame while there is one. at: the fin, or the bulge. k: how far through the phase, 0 to 1. Not told for half a second, it is gone.
        public static void Tell(SharkPhase phase, Vector3 at, float k) => It?.Tell(phase, at, k);

        /// Once, with the bump. onRaft: the edge it will come at, in the raft's own space, since she moves meanwhile.
        public static void Bites(Vector3 onRaft, float secondsUntil) => It?.Bites(onRaft, secondsUntil);

        /// Hit. Whatever Bites still had to come is dropped.
        public static void Struck(bool blade, Vector3 at) => It?.Struck(blade, at);

        /// It leaves without biting, and nobody hit it.
        public static void Off() => It?.Off();
    }

    sealed class SharkSound
    {
        /// Below this much warning the knock would be on top of the bite.
        const float KnockNeeds = 0.3f;
        /// How far off the bulge starts, in metres, and how fast the fin is going when it's at its loudest.
        const float RunUp = 6f, Fast = 5.5f;

        readonly AudioRoot _root; readonly AudioSource _fin, _rush, _bite;
        SharkPhase _phase; Vector3 _at, _was, _edge; float _k, _told = -9f, _left, _still, _back = 0.7f, _speed, _finVol, _rushVol, _biteVol, _biteEnds; bool _due, _seen, _creaked, _held;

        /// 0 to 1: how far the sea's own sounds have dropped back.
        public float Still => Mathf.SmoothStep(0f, 1f, _still);

        public SharkSound(AudioRoot root)
        {
            _root = root; Shark.It = this;
            _fin = root.Bed("Shark fin", "Audio/Loops/fin", true); _rush = root.Child("Shark rush").gameObject.AddComponent<AudioSource>(); _bite = root.Child("Shark bite").gameObject.AddComponent<AudioSource>();
            Place(_fin, 6f, 45f); Place(_rush, 9f, 60f); Place(_bite, 9f, 40f);
        }

        static void Place(AudioSource s, float near, float spread)
        {
            s.playOnAwake = false; s.spatialBlend = 1f; s.dopplerLevel = 0f; s.rolloffMode = AudioRolloffMode.Logarithmic; s.minDistance = near; s.maxDistance = 140f; s.spread = spread; s.priority = 4; s.volume = 0f;
        }

        public void Tell(SharkPhase phase, Vector3 at, float k)
        {
            if (phase != _phase) { if (phase == SharkPhase.Under) _creaked = false; _held |= phase == SharkPhase.Hold; }
            _phase = phase; _at = at; _k = Mathf.Clamp01(k); _told = Time.unscaledTime;
        }

        public void Bites(Vector3 onRaft, float secondsUntil)
        {
            _edge = onRaft; _left = secondsUntil; _due = secondsUntil > 0f; _held = false; _rushVol = 1f; _rush.Stop(); _rush.clip = _root.Bank.Pick("shark_rush", out _);
            if (secondsUntil >= KnockNeeds && OnRaft(onRaft, 0f, out var at)) _root.Shot("shark_knock", at, 1f, 1f);
        }

        public void Struck(bool blade, Vector3 at) { _root.Shot(blade ? "shark_blade" : "shark_wood", at, 1f, 1f); Drop(); _back = 6f; }
        public void Off() { Drop(); _back = 0.7f; }

        void Drop() { _due = false; _biteEnds = Mathf.Max(_biteEnds, 4f); }

        public void Clear() { _phase = SharkPhase.None; _due = _held = _seen = false; _still = _finVol = 0f; _fin.Stop(); _rush.Stop(); _bite.Stop(); }

        /// The edge as it is now, or so far out from it.
        static bool OnRaft(Vector3 edge, float outward, out Vector3 at)
        {
            var raft = Links.Raft?.Transform; at = edge; if (raft == null) return false;
            at = raft.TransformPoint(edge); var way = raft.TransformVector(new Vector3(edge.x, 0f, edge.z)); if (way.sqrMagnitude > 0.01f) at += way.normalized * outward;
            return true;
        }

        /// dt: the time that has really gone by. gain: the player's own settings.
        public void Tick(float dt, float gain)
        {
            if (Time.unscaledTime - _told > 0.5f) _phase = SharkPhase.None;

            // The rush is recorded to end on the bite, so whoever hears of it late begins further in.
            if (_due)
            {
                _left -= dt;
                if (_rush.clip != null && !_rush.isPlaying && _left > 0.03f && _left <= _rush.clip.length) { _rush.time = Mathf.Clamp(_rush.clip.length - _left, 0f, _rush.clip.length - 0.02f); _rush.Play(); }
                if (_left <= 0f)
                {
                    _due = false; _back = 6f; _biteVol = 1f; _biteEnds = 0f; _bite.clip = _root.Bank.Pick("shark_bite", out _);
                    if (_bite.clip != null) { _bite.pitch = Random.Range(0.96f, 1.03f); _bite.Play(); }
                }
            }
            else if (_rush.isPlaying) { _rushVol -= dt * 10f; if (_rushVol <= 0f) _rush.Stop(); }
            if (_rush.isPlaying && OnRaft(_edge, RunUp * Mathf.Clamp01(_left / 0.8f), out var from)) _rush.transform.position = from;
            _rush.volume = Mathf.Clamp01(_rushVol) * gain;

            if (_held && _phase != SharkPhase.Hold) { _held = false; _biteEnds = Mathf.Max(_biteEnds, 3f); } // it let go
            if (_bite.isPlaying)
            {
                if (OnRaft(_edge, 0f, out var jaws)) _bite.transform.position = jaws;
                _biteVol -= dt * _biteEnds; if (_biteVol <= 0f) _bite.Stop();
            }
            _bite.volume = Mathf.Clamp01(_biteVol) * gain;

            // The fin is as loud as it is fast.
            bool cuts = _phase == SharkPhase.Fin || _phase == SharkPhase.Swimmer;
            if (cuts) { if (_seen && dt > 0.0001f) _speed = Mathf.Lerp(Mathf.Min((_at - _was).magnitude / dt, 9f), _speed, Mathf.Exp(-5f * dt)); _was = _at; _fin.transform.position = _at; }
            _seen = cuts; float pace = Mathf.Clamp01(_speed / Fast), want = !cuts ? 0f : (_phase == SharkPhase.Swimmer ? 1f : Mathf.Lerp(0.6f, 0.95f, _k)) * Mathf.Lerp(0.35f, 1f, pace);
            _finVol = Mathf.MoveTowards(_finVol, want, dt * (cuts ? 0.9f : 2.2f));
            if (_finVol > 0f && !_fin.isPlaying && _fin.clip != null) { _fin.time = Random.Range(0f, _fin.clip.length * 0.9f); _fin.Play(); } else if (_finVol <= 0f && _fin.isPlaying) _fin.Stop();
            _fin.volume = _finVol * gain; _fin.pitch = Mathf.Lerp(0.88f, 1.14f, pace);

            // Under: the sea drops back until there is only the raft to hear. It returns with the bite or a hit, or slowly if nothing comes.
            bool hush = _phase == SharkPhase.Under || _due;
            _still = Mathf.MoveTowards(_still, hush ? 1f : 0f, dt * (hush ? 0.85f : _back)); if (_phase == SharkPhase.Under) _back = 0.7f;
            if (_phase == SharkPhase.Under && _k > 0.45f && !_creaked && OnRaft(Vector3.zero, 0f, out var boards)) { _creaked = true; _root.Shot("wood_creak", boards, 0.4f, 0.8f); }
        }
    }
}
