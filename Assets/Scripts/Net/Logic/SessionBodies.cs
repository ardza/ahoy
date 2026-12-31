using System;
using UnityEngine;

namespace Ahoy.Net
{
    // Everything that moves: the captains, whatever is loose or in the air, the ship's loose cargo and the crew.
    public sealed partial class Session
    {
        /// Bodies are numbered: things first, then the ship's own loose cargo and cannon, then the crew.
        public const int FirstProp = World.MostThings, MostProps = 24, FirstMate = FirstProp + MostProps, MostBodies = FirstMate + World.MostMates;
        const int EntryBytes = 16, HeaderBytes = 7, MostShots = 32;
        const double RestingEvery = 1.0;

        struct Mine { public BodyPose Pose; public double Set, Moved, Sent; public byte Cut; }
        struct Shot { public double Time; public OneShot What; }

        readonly Track[] _tracks = new Track[MostBodies];
        readonly byte[] _acts = new byte[MostBodies], _cuts = new byte[MostBodies];
        readonly double[] _heardOf = new double[MostBodies]; readonly Vector3[] _lastAt = new Vector3[MostBodies];
        readonly Mine[] _mine = new Mine[MostBodies];
        readonly Shot[] _shots = new Shot[MostShots];
        int _shotCount, _said;
        /// How far from its real place to draw a thing that has just come into this PC's care.
        readonly Vector3[] _slack = new Vector3[World.MostThings];
        readonly CaptainTrack _friend = new CaptainTrack();
        readonly Playout _playout = new Playout();
        RaftFrame _raft = RaftFrame.None;
        CaptainState _me; bool _showing; byte _myCut, _myNumber;
        /// How good the line is, for whoever is testing.
        public readonly LineMeter Line = new LineMeter();

        /// Something the friend did, at the moment it shows on this screen.
        public event Action<OneShot> Heard;
        /// How far behind the friend is shown, in seconds.
        public float ShownBehind => (float)_playout.Delay;

        void MakeBodies() { for (int i = 0; i < MostBodies; i++) _tracks[i] = new Track(); ForgetBodies(); }

        void ForgetBodies()
        {
            for (int i = 0; i < MostBodies; i++) { _tracks[i].Reset(); _heardOf[i] = -1; _acts[i] = 0; _mine[i].Set = -1; _mine[i].Sent = -9; }
            Array.Clear(_slack, 0, _slack.Length);
        }

        void ForgetFriend() { ForgetRowing(); ForgetLift(); _friend.Reset(); _playout.Reset(); _shotCount = 0; for (int i = 0; i < MostBodies; i++) if (!Simulates(i)) { _tracks[i].Reset(); _heardOf[i] = -1; } }

        // ------------------------------------------------------------------ what the game says

        /// Where the raft is on this PC, before the rest.
        public void SetRaft(Vector3 pos, Quaternion rot) => _raft = new RaftFrame { Pos = pos, Rot = Pack.Sound(rot) };

        /// This PC's captain, in ship space. moved: they were put here (a restart, a rescue, the net), not walked.
        public void ShowCaptain(in CaptainState s, bool moved = false) { _me = s; _showing = true; if (moved) _myCut++; }

        /// Where something this PC moves is. Safe to call for things it doesn't move: that only says where they show now, so that
        /// the other PC's word on them can be eased into. moved: it was put here, not pushed.
        public void SetBody(int id, in BodyPose pose, bool moved = false)
        {
            if (id < 0 || id >= MostBodies) return;
            if (!Simulates(id)) { if (!_tracks[id].Any) _tracks[id].Reset(pose.Pos, pose.Rot); return; }
            ref var m = ref _mine[id];
            if (moved) m.Cut++;
            if (m.Set < 0 || moved || !pose.Resting || !m.Pose.Resting || (pose.Pos - m.Pose.Pos).sqrMagnitude > 0.0004f) m.Moved = _now; // at rest, but put somewhere else
            m.Pose = pose; m.Set = _now;
        }

        /// Is it for this PC to work out where this is? If not, ask Body.
        public bool Simulates(int id)
        {
            if (id >= FirstProp) return IsHost;
            if (id < 0 || id >= _shown.Things.Length) return false;
            ref var t = ref _shown.Things[id];
            return t.Place == Place.Flying ? t.Who == Me : IsHost && (t.Place == Place.Loose || t.Place == Place.Lashed);
        }

        /// Tells the friend's PC about something that happens once.
        public void Say(in OneShot s)
        {
            if (!FriendHere || _said >= 32) return;
            _said++;
            s.Write(_w, _shown.Run, Stamp); SendReliable();
        }

        // ------------------------------------------------------------------ what the game reads

        /// The friend's captain, smoothed, in ship space. False if there is nothing to show yet.
        public bool Friend(out CaptainState s) { s = _friend.Now; return _friend.Any && FriendHere; }

        /// Where something the other PC moves should show. False if there's no telling yet, in which case keep on with it as it was.
        public bool Body(int id, out BodyPose pose)
        {
            pose = default;
            if (id < 0 || id >= MostBodies || Simulates(id) || !_tracks[id].Shown) return false;
            pose.Pos = _tracks[id].Pos; pose.Rot = _tracks[id].Rot; pose.Act = _acts[id];
            return true;
        }

        /// Has the other PC said anything yet about where this is, since it last changed hands? Until then this PC may as well keep it
        /// moving by itself, saying where with SetBody.
        public bool Told(int id) => id >= 0 && id < MostBodies && !Simulates(id) && _tracks[id].Any;

        /// Add this to where a thing is drawn, not to where it is. The friend's throw lands here a moment before it has been seen to,
        /// and this makes up the difference without a jump. Nothing at all most of the time.
        public Vector3 Slack(int id) => id >= 0 && id < _slack.Length ? _slack[id] : Vector3.zero;

        // ------------------------------------------------------------------ sending

        void SendCaptain()
        {
            _said = 0;
            if (!_showing || _shown.Stage == Stage.Lobby) return;
            var pos = _me.Pos; var vel = _me.Vel;
            if (_me.OnRaft) { pos = _raft.In(pos); vel = Pack.Undo(_raft.Rot) * vel; }
            _me.Write(_w, _shown.Run, Stamp, _myCut, pos, vel, _me.OnRaft ? Pack.Heading(_raft.Rot) : 0f, _myNumber++);
            SendLatest();
        }

        /// Everything moving, and now and then the things at rest, so that a lost message never leaves one in the wrong place for long.
        void SendBodies()
        {
            if (_shown.Stage == Stage.Lobby) return;
            int n = 0;
            for (int id = 0; id < MostBodies; id++)
            {
                ref var m = ref _mine[id];
                if (m.Set < 0 || _now - m.Set > 0.5 || !Simulates(id)) continue;
                if (m.Pose.Resting && _now - m.Moved > 0.4 && _now - m.Sent < RestingEvery) continue;
                if (n == 0) { _w.Begin(Msg.Bodies); _w.Byte(_shown.Run); _w.UInt(Stamp); }
                _w.Byte((byte)id); _w.Byte(id < FirstProp ? _shown.Things[id].Turn : m.Cut);
                _w.Byte((byte)(m.Pose.Act & 63 | (m.Pose.Resting ? 64 : 0))); _w.Far(m.Pose.Pos); _w.Rot(m.Pose.Rot);
                m.Sent = _now; n++;
                if (_w.Length + EntryBytes <= Protocol.MaxMessage) continue;
                SendLatest(); n = 0;
            }
            if (n > 0) SendLatest();
        }

        // ------------------------------------------------------------------ hearing

        bool ReadCaptain()
        {
            if (!CaptainState.Read(_r, _shown.Things.Length, out byte run, out uint time, out byte cut, out byte number, out var s)) return false;
            Line.Heard(number, _now);
            if (run != _shown.Run) return true;
            double t = time / 1000.0;
            _playout.Observe(t, _now);
            _friend.Add(t, s, cut);
            return true;
        }

        bool ReadBodies()
        {
            byte run = _r.Byte(); uint time = _r.UInt(); double t = time / 1000.0;
            if (!_r.Ok || _r.Left % EntryBytes != 0) return false;
            if (run != _shown.Run) return true;
            _playout.Observe(t, _now);
            while (_r.Ok && _r.Left > 0)
            {
                int id = _r.Byte(); byte turn = _r.Byte(); int act = _r.Byte(127); var pos = _r.Far(); var rot = _r.Rot();
                if (!_r.Ok || id >= MostBodies) return false;
                // Not theirs to move, or word from before it last changed hands.
                if (Simulates(id) || id < FirstProp && (id >= _shown.Things.Length || turn != _shown.Things[id].Turn)) continue;
                if (id >= FirstProp && !IsHost && turn != _cuts[id]) { _cuts[id] = turn; }
                bool resting = (act & 64) != 0;
                var vel = Vector3.zero;
                if (_heardOf[id] >= 0 && t > _heardOf[id] && t - _heardOf[id] < 0.4 && !resting) vel = Vector3.ClampMagnitude((pos - _lastAt[id]) / (float)(t - _heardOf[id]), 40f);
                if (_tracks[id].Add(t, pos, vel, rot, id < FirstProp ? (byte)0 : turn, false, resting) && t > _heardOf[id]) { _heardOf[id] = t; _lastAt[id] = pos; _acts[id] = (byte)(act & 63); }
            }
            return _r.Done;
        }

        bool ReadShot()
        {
            if (!OneShot.Read(_r, out byte run, out uint time, out var s)) return false;
            if (run != _shown.Run) return true;
            if (_shotCount == MostShots) Fire(0);
            // Kept until the friend's captain is seen to reach that moment.
            if (_shotCount < MostShots) _shots[_shotCount++] = new Shot { Time = time / 1000.0, What = s };
            return true;
        }

        void Fire(int i)
        {
            var s = _shots[i].What;
            _shotCount--;
            for (int k = i; k < _shotCount; k++) _shots[k] = _shots[k + 1];
            Heard?.Invoke(s);
        }

        void StepTracks(float dt)
        {
            if (IsHost) { float keep = Mathf.Exp(-dt / 0.08f); for (int i = 0; i < _slack.Length; i++) if (_slack[i] != Vector3.zero) _slack[i] = _slack[i].sqrMagnitude < 1e-5f ? Vector3.zero : _slack[i] * keep; }
            if (!FriendHere) return;
            _playout.Advance(_now, dt);
            if (_playout.Ready)
            {
                _friend.Step(_playout.Time, dt, _raft, (float)(RoundTrip * 0.5) + ShownBehind);
                for (int i = 0; i < MostBodies; i++) if (_tracks[i].Any) _tracks[i].Step(_playout.Time, dt, _raft);
            }
            for (int i = 0; i < _shotCount && FriendHere;) if (!_playout.Ready || _shots[i].Time <= _playout.Time || _now - _playout.Time > 60) Fire(i); else i++;
        }

        /// These things have just changed: what was known of their movement is history. time: when, on the other PC's clock, if known.
        void NoteTurns(ulong things, double time = -1)
        {
            for (int i = 0; i < _shown.Things.Length && things != 0; i++, things >>= 1)
            {
                if ((things & 1) == 0) continue;
                ref var t = ref _shown.Things[i]; var track = _tracks[i]; bool was = track.Shown; var at = track.Pos; var rot = track.Rot;
                track.Reset(); _heardOf[i] = -1; _acts[i] = 0; _slack[i] = Vector3.zero;
                _mine[i].Set = -1; _mine[i].Sent = -9;
                if (t.Place != Place.Loose && t.Place != Place.Flying && t.Place != Place.Lashed) continue;
                if (Simulates(i)) { if (was) _slack[i] = Vector3.ClampMagnitude(at - t.Pos, 4f); continue; }
                // Carry on from where it was last seen, to where it is now said to be.
                track.Reset(was ? at : t.Pos, was ? rot : t.Rot);
                if (time < 0) continue;
                track.Add(time, t.Pos, t.Vel, t.Rot, 0, false, false); _heardOf[i] = time; _lastAt[i] = t.Pos;
            }
        }
    }
}
