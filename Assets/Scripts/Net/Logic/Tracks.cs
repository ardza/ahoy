using UnityEngine;

namespace Ahoy.Net
{
    /// Carries points between ship space and the raft's own space.
    public struct RaftFrame
    {
        public Vector3 Pos; public Quaternion Rot;
        public static RaftFrame None => new RaftFrame { Rot = new Quaternion(0f, 0f, 0f, 1f) };
        public Vector3 Out(Vector3 p) => Pos + Rot * p;
        public Vector3 In(Vector3 p) => Pack.Undo(Rot) * (p - Pos);
    }

    /// <summary>
    /// Turns another PC's snapshots into smooth movement. Copes with them coming late, twice, out of order or not at all: it
    /// carries on for a moment on the last known speed, then waits, and eases back in without a jump when word comes.
    /// </summary>
    public sealed class Track
    {
        struct Sample { public double Time; public Vector3 Pos, Vel; public Quaternion Rot; public byte Cut; public bool Raft, Resting; }

        const int Kept = 12;
        const float CarryOn = 0.15f, EaseSeconds = 0.09f, TooFar = 4f;

        // In order of time, oldest first.
        readonly Sample[] _all = new Sample[Kept];
        int _count;
        bool _news, _shown;
        double _at;
        Vector3 _pos, _off;
        Quaternion _rot = new Quaternion(0f, 0f, 0f, 1f), _turnOff = new Quaternion(0f, 0f, 0f, 1f);

        public bool Any => _count > 0;
        /// Pos means something: it has been told where it is, or where it starts from.
        public bool Shown => _shown;
        public double Newest => _count > 0 ? _all[_count - 1].Time : double.NegativeInfinity;
        public Vector3 Pos => _pos + _off;
        public Quaternion Rot => _turnOff * _rot;

        /// Forgets everything. from: carry on smoothly from here when the first snapshot comes.
        public void Reset() { _count = 0; _news = _shown = false; Still(); }
        public void Reset(Vector3 from, Quaternion rot) { Reset(); _pos = from; _rot = Pack.Sound(rot); _shown = true; }
        void Still() { _off = Vector3.zero; _turnOff = new Quaternion(0f, 0f, 0f, 1f); }

        /// Speed is how it moves in whichever space Pos is in. cut: goes up when it was put somewhere else, not moved there.
        public bool Add(double time, Vector3 pos, Vector3 vel, Quaternion rot, byte cut, bool raft, bool resting)
        {
            int i = _count;
            while (i > 0 && _all[i - 1].Time > time) i--;
            if (i > 0 && _all[i - 1].Time == time) return false;
            if (_count == Kept)
            {
                if (i == 0) return false; // older than anything still of use
                for (int k = 1; k < i; k++) _all[k - 1] = _all[k];
                i--;
            }
            else { for (int k = _count; k > i; k--) _all[k] = _all[k - 1]; _count++; }
            _all[i] = new Sample { Time = time, Pos = pos, Vel = vel, Rot = rot, Cut = cut, Raft = raft, Resting = resting };
            _news = true;
            return true;
        }

        /// Moves on to this moment of the sender's time. Read Pos and Rot after.
        public void Step(double time, float dt, in RaftFrame raft)
        {
            if (_count == 0) return;
            if (_news)
            {
                _news = false;
                if (_shown)
                {
                    // Whatever the news changes about what was last on screen is made up gradually.
                    Eval(_at > 0 ? _at : time, raft, out var p, out var r, out _);
                    _off += _pos - p; _turnOff = Pack.Sound(_turnOff * (_rot * Pack.Undo(r)));
                    if (_off.sqrMagnitude > TooFar * TooFar) Still();
                }
            }
            bool cut = false;
            if (_shown && _at > 0 && Between(_at, time)) cut = true;
            Eval(time, raft, out _pos, out _rot, out _);
            if (cut) Still();
            float keep = Mathf.Exp(-dt / EaseSeconds);
            _off *= keep; _turnOff = Pack.Mix(new Quaternion(0f, 0f, 0f, 1f), _turnOff, keep);
            _at = time; _shown = true;
        }

        int Before(double time) { int i = _count - 1; while (i > 0 && _all[i].Time > time) i--; return i; }

        /// Was it put somewhere else between these two moments?
        bool Between(double a, double b) => _all[Before(a)].Cut != _all[Before(b)].Cut;

        void Eval(double time, in RaftFrame raft, out Vector3 pos, out Quaternion rot, out bool carried)
        {
            int i = Before(time); ref var a = ref _all[i];
            carried = false; rot = a.Rot;
            float past = (float)(time - a.Time);
            if (past <= 0f) { pos = Ship(a, a.Pos, raft); return; }
            if (i + 1 >= _count)
            {
                carried = true;
                pos = Ship(a, a.Resting ? a.Pos : a.Pos + a.Vel * Mathf.Min(past, CarryOn), raft);
                return;
            }
            ref var b = ref _all[i + 1];
            if (a.Cut != b.Cut) { pos = Ship(a, a.Resting ? a.Pos : a.Pos + a.Vel * Mathf.Min(past, 0.05f), raft); return; }
            float span = (float)(b.Time - a.Time), t = Mathf.Clamp01(past / span);
            rot = Pack.Mix(a.Rot, b.Rot, t);
            if (a.Raft != b.Raft) { pos = Vector3.LerpUnclamped(Ship(a, a.Pos, raft), Ship(b, b.Pos, raft), t); return; }
            // A curve through both that leaves and arrives at the right speed, unless the gap is so long it would swing wide.
            Vector3 p;
            if (span > 0.3f || a.Resting || b.Resting) p = Vector3.LerpUnclamped(a.Pos, b.Pos, t);
            else
            {
                float t2 = t * t, t3 = t2 * t;
                p = a.Pos * (2f * t3 - 3f * t2 + 1f) + a.Vel * (span * (t3 - 2f * t2 + t)) + b.Pos * (3f * t2 - 2f * t3) + b.Vel * (span * (t3 - t2));
            }
            pos = Ship(a, p, raft);
        }

        static Vector3 Ship(in Sample s, Vector3 p, in RaftFrame raft) => s.Raft ? raft.Out(p) : p;
    }

    /// <summary>The other captain: a Track for the body, and the rest of the snapshot kept in step with it.</summary>
    public sealed class CaptainTrack
    {
        struct Kept { public double Time; public CaptainState S; }

        readonly Track _body = new Track();
        readonly Kept[] _all = new Kept[12];
        int _count;
        byte _act; double _actSince;
        CaptainState _now; Vector3 _tow;
        static readonly Quaternion Level = new Quaternion(0f, 0f, 0f, 1f);

        public bool Any => _count > 0;
        public double Newest => _body.Newest;
        public ref readonly CaptainState Now => ref _now;

        public void Reset() { _body.Reset(); _count = 0; _now = default; _act = 0; _actSince = 0; }

        public void Add(double time, in CaptainState s, byte cut)
        {
            if (!_body.Add(time, s.Pos, s.Vel, Level, cut, s.OnRaft, false)) return;
            int i = _count;
            while (i > 0 && _all[i - 1].Time > time) i--;
            if (_count == _all.Length) { for (int k = 1; k < i; k++) _all[k - 1] = _all[k]; i--; }
            else { for (int k = _count; k > i; k--) _all[k] = _all[k - 1]; _count++; }
            _all[i] = new Kept { Time = time, S = s };
        }

        /// behind: how long ago that moment was, by the sender's clock.
        public void Step(double time, float dt, in RaftFrame raft, float behind = 0f)
        {
            if (_count == 0) return;
            _body.Step(time, dt, raft);
            int i = _count - 1; while (i > 0 && _all[i].Time > time) i--;
            ref var a = ref _all[i];
            var s = a.S; float faces = Pack.Heading(raft.Rot);
            if (i + 1 < _count && time > a.Time)
            {
                ref var b = ref _all[i + 1]; float t = Mathf.Clamp01((float)((time - a.Time) / (b.Time - a.Time)));
                // Stepping on or off the raft is a change of what the angles are measured from, not a turn.
                float from = s.OnRaft == b.S.OnRaft ? 0f : s.OnRaft ? -faces : faces;
                s.Yaw = Pack.Wrap(s.Yaw + Pack.Between(s.Yaw, b.S.Yaw + from) * t, 360f); s.LookYaw = Pack.Wrap(s.LookYaw + Pack.Between(s.LookYaw, b.S.LookYaw + from) * t, 360f);
                s.LookPitch = Mathf.Lerp(s.LookPitch, b.S.LookPitch, t); s.Speed = Mathf.Lerp(s.Speed, b.S.Speed, t); s.Vel = Vector3.LerpUnclamped(s.Vel, b.S.Vel, t);
                s.Stride = Pack.Wrap(s.Stride + Pack.Between(s.Stride * 360f, b.S.Stride * 360f) / 360f * t, 1f);
                if (s.Fish.On && b.S.Fish.Rod == s.Fish.Rod) { s.Fish.Float = FishSight.Mix(s.Fish.Float, b.S.Fish.Float, t); s.Fish.Tension = Mathf.Lerp(s.Fish.Tension, b.S.Fish.Tension, t); s.Fish.Danger = Mathf.Lerp(s.Fish.Danger, b.S.Fish.Danger, t); }
            }
            Tow(ref s.Fish, i, dt, behind);
            if (s.Act != _act || _actSince == 0) { _act = s.Act; _actSince = time; }
            s.ActTime = Mathf.Max(0f, (float)(time - _actSince));
            if (s.OnRaft) { s.Vel = raft.Rot * s.Vel; s.Yaw = Pack.Wrap(s.Yaw + faces, 360f); s.LookYaw = Pack.Wrap(s.LookYaw + faces, 360f); }
            s.Pos = _body.Pos;
            _now = s;
        }

        /// The raft is shown where she is now, so a float that is towed behind her is brought up to now as well. One that lies still stays where it is.
        void Tow(ref FishSight f, int i, float dt, float behind)
        {
            int j = i; while (j > 0 && _all[i].Time - _all[j].Time < 0.09) j--; ref var a = ref _all[j]; ref var b = ref _all[i]; float span = (float)(b.Time - a.Time);
            bool lies = f.On && f.Afloat && f.Phase != Fighting && a.S.Fish.Afloat && b.S.Fish.Afloat && a.S.Fish.Phase != Fighting && span > 0.03f;
            var speed = lies ? (FishSight.Mix(a.S.Fish.Float, b.S.Fish.Float, 1f) - a.S.Fish.Float) / span : Vector3.zero; speed.y = 0f;
            _tow = f.On && f.Afloat ? _tow + (Vector3.ClampMagnitude(speed, 9f) - _tow) * (1f - Mathf.Exp(-dt / 0.08f)) : Vector3.zero; f.Float += _tow * Mathf.Min(behind, 0.5f);
        }
        const byte Fighting = (byte)AtSea.FishPhase.Fight;
    }
}
