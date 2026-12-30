using System;
using UnityEngine;

namespace Ahoy.Net
{
    // The shared world: what the host says, what the guest has done since, and telling the game about both.
    public sealed partial class Session
    {
        const int MostPending = 64, MostRefused = 32;
        /// A thing the guest threw and never said landed. Longer than any throw takes.
        const float StraySeconds = 10f;

        World _truth, _spare; readonly World _shown, _was;
        readonly Op[] _pending = new Op[MostPending];
        int _pendingCount;
        uint _opId, _acked;
        readonly uint[] _refused = new uint[MostRefused];
        readonly Op[] _no = new Op[MostPending];
        int _refusedCount;
        ulong _dirty;
        bool _headDirty, _ackDue, _askedAgain, _have;
        uint _hash;
        float _behind; double _nextAsk, _nextWhole;
        readonly ClockSteer _clock = new ClockSteer(), _shared = new ClockSteer();
        float _hostClock;
        readonly float[] _strays = new float[World.MostThings];

        struct Change { public int Index; public Thing Before, After; }
        readonly Change[] _changed = new Change[World.MostThings];
        int _changes;

        /// What to show and play by: the shared state as this PC knows it. Read only; change it through the calls below.
        public World World => _shown;
        /// The countdown both share, as Run.Elapsed. On the guest it follows the host's without ever jumping.
        public float Clock => IsHost ? _hostClock : (float)_clock.Value;
        /// Seconds that run alike on both PCs the whole time they are together, for the waves and anything else that just goes on.
        public double SharedTime => IsHost ? _now : _shared.Value;
        /// How far out the guest's countdown is, in seconds.
        public float ClockError => IsHost ? 0f : (float)_clock.Error;
        /// Metres the raft has come closer (x) or gone away (y), set by the host.
        public Vector2 RaftNudge { get; private set; }

        /// Guest: a run has begun or been restarted; build the whole scene from World.
        public event Action RunBegan;
        /// A thing changed hands or places, other than by this PC's own doing: which, before, after.
        public event Action<int, Thing, Thing> Changed;
        /// Guest: the host said no to this. World is already put right.
        public event Action<Op> Refused;
        public event Action<Stage> StageChanged;
        public event Action<int, Fate> FateChanged;
        public event Action<int, Mate> MateChanged;
        /// Guest: the host's clock has passed this line of the hazard list.
        public event Action<int> HazardPassed;
        /// Host: asked before a guest's landing, stowing or getting off is allowed. Leave empty to trust them.
        public Func<Op, bool> Judge;

        // ------------------------------------------------------------------ what a captain can do. True if it's done, as far as this PC knows

        public bool Untie(int i) => Do(new Op { Kind = OpKind.Untie, Index = (byte)i });
        public bool Claim(int i) => Do(new Op { Kind = OpKind.Claim, Index = (byte)i });
        /// Out of the hands and into the air. This PC moves it until it says Land, Stow or Sink.
        public bool Throw(int i, Vector3 pos, Quaternion rot, Vector3 vel) => Do(new Op { Kind = OpKind.Throw, Index = (byte)i, Pos = pos, Rot = rot, Vel = vel });
        /// Out of the hands and into the host's care.
        public bool PutDown(int i, Vector3 pos, Quaternion rot, Vector3 vel) => Do(new Op { Kind = OpKind.PutDown, Index = (byte)i, Pos = pos, Rot = rot, Vel = vel });
        public bool Land(int i, Vector3 pos, Quaternion rot, Vector3 vel) => Do(new Op { Kind = OpKind.Land, Index = (byte)i, Pos = pos, Rot = rot, Vel = vel });
        /// Onto the raft, out of the hands or the air.
        public bool Stow(int i) => Do(new Op { Kind = OpKind.Stow, Index = (byte)i });
        public bool Sink(int i) => Do(new Op { Kind = OpKind.Sink, Index = (byte)i });
        public bool SendMate(int i) => Do(new Op { Kind = OpKind.SendMate, Index = (byte)i });
        /// This captain is off the ship, or lost. Whatever they hold goes with them, or falls here.
        public bool Finish(Fate fate, Vector3 at) => Do(new Op { Kind = OpKind.Finish, Fate = fate, Pos = at });

        bool Do(Op op)
        {
            if (Phase == SessionPhase.Ended || !IsHost && !_have) return false;
            op.Rot = Pack.Sound(op.Rot);
            if (!IsHost && _pendingCount >= MostPending) return false;
            ulong changed = 0;
            if (!_shown.Apply(Me, op, ref changed)) return false;
            if (IsHost) { _dirty |= changed; _headDirty = true; NoteTurns(changed); return true; }
            op.Id = ++_opId;
            _pending[_pendingCount++] = op;
            NoteTurns(changed);
            op.Write(_w, _truth.Run);
            SendReliable();
            return true;
        }

        // ------------------------------------------------------------------ what only the host can do

        bool HostOnly => IsHost && Phase != SessionPhase.Ended;

        /// Begins a run, or begins again. things: each one lashed or loose where it starts.
        public void Start(ushort attempt, int seed, byte variant, Thing[] things)
        {
            if (!HostOnly) return;
            var w = _truth;
            w.Run = (byte)(w.Run % 255 + 1); w.Attempt = attempt; w.Seed = seed; w.Variant = variant; w.Stage = Stage.Prelude;
            w.Hazards = 0; w.RaftCloser = w.RaftAway = false; w.NextOrder = 0; RaftNudge = Vector2.zero;
            w.Fates[0] = Fate.Playing; w.Fates[1] = FriendHere ? Fate.Playing : Fate.Absent;
            Array.Clear(w.Mates, 0, w.Mates.Length);
            for (int i = 0; i < w.Things.Length; i++)
            {
                byte turn = (byte)(w.Things[i].Turn + 1);
                w.Things[i] = things != null && i < things.Length ? things[i] : new Thing { Place = Place.Sunk };
                w.Things[i].Who = Thing.Nobody; w.Things[i].Turn = turn; w.Things[i].Rot = Pack.Sound(w.Things[i].Rot);
                if (w.Things[i].Place != Place.Lashed && w.Things[i].Place != Place.Sunk) w.Things[i].Place = Place.Loose;
            }
            Array.Clear(_strays, 0, _strays.Length);
            ForgetFriend(); ForgetBodies(); ForgetLeg();
            _askedAgain = true; _nextWhole = 0; // everything goes, not just what's different
        }

        /// The countdown as it is this frame.
        public void SetClock(float elapsed) { if (IsHost) _hostClock = Pack.Sane(elapsed) ? Mathf.Clamp(elapsed, -Pulse.MostClock / 1000f, Pulse.MostClock / 1000f) : 0f; }
        /// Haul counts the haul, and whoever is still at it then is lost: give a friend a moment to say how they fared first.
        public void SetStage(Stage s)
        {
            if (!HostOnly || _truth.Stage == s) return;
            if (s == Stage.Haul) for (byte who = 0; who < 2; who++) if (_truth.Fates[who] == Fate.Playing) Drown(who);
            _truth.Stage = s; _headDirty = true;
        }

        /// Off to sea with whoever is here, the lost and the late included. From the haul.
        public void SetSail()
        {
            if (!HostOnly || _truth.Stage != Stage.Haul) return;
            _truth.Fates[0] = Fate.Playing; _truth.Fates[1] = !FriendHere ? Fate.Absent : _truth.RoomForFriend ? Fate.Playing : Fate.Watching;
            // Whatever isn't on the raft went down with the ship.
            for (int i = 0; i < _truth.Things.Length; i++) if (_truth.Things[i].Place != Place.Aboard && _truth.Things[i].Place != Place.Sunk) { _truth.Things[i].Set(Place.Sunk, Thing.Nobody); _dirty |= 1UL << i; }
            ForgetBodies(); ForgetLeg(); ForgetRowing();
            SetStage(Stage.Sea);
        }

        void Drown(byte who)
        {
            if (!_truth.Underway) { _truth.Fates[who] = Fate.Lost; return; }
            ulong changed = 0; bool friend = who == 1 && _friend.Any;
            if (_truth.Stage == Stage.Prelude) _truth.Stage = Stage.Scramble;
            _truth.Apply(who, new Op { Kind = OpKind.Finish, Fate = Fate.Lost, Pos = friend ? _friend.Now.Pos : _me.Pos, Rot = new Quaternion(0f, 0f, 0f, 1f) }, ref changed);
            _dirty |= changed; NoteTurns(changed);
        }
        public void SetRaftState(bool closer, bool away, Vector2 nudge)
        {
            if (!HostOnly) return;
            RaftNudge = nudge;
            if (_truth.RaftCloser == closer && _truth.RaftAway == away) return;
            _truth.RaftCloser = closer; _truth.RaftAway = away; _headDirty = true;
        }
        public void PassHazard(int line) { if (HostOnly && line >= 0 && line < 32 && (_truth.Hazards >> line & 1) == 0) { _truth.Hazards |= 1u << line; _headDirty = true; } }
        /// Crew who arrived, were lost, or are to be fetched again.
        public void SetMate(int i, MatePhase phase) { if (HostOnly && i >= 0 && i < _truth.Mates.Length && _truth.Mates[i].Phase != phase) { _truth.Mates[i].Phase = phase; _headDirty = true; } }
        /// The raft caught a loose thing, or its crew hooked one out of the water.
        public bool Catch(int i)
        {
            ulong changed = 0;
            if (!HostOnly || i < 0 || i >= _truth.Things.Length || !_truth.HostStow(i, ref changed)) return false;
            _dirty |= changed; NoteTurns(changed); return true;
        }
        /// At sea: hauled in over the side, from wherever it was.
        public bool Haul(int i)
        {
            ulong changed = 0;
            if (!HostOnly || i < 0 || i >= _truth.Things.Length || !_truth.HostHaul(i, ref changed)) return false;
            _dirty |= changed; NoteTurns(changed); return true;
        }
        /// The sea has it.
        public bool LoseToSea(int i) => ByHost(i, HostOnly && i >= 0 && i < _truth.Things.Length && _truth.HostSink(i));
        /// At sea: it lies here now. / A crab has it off the raft. / It hangs on the end of a rope. / It went on the fire.
        public bool WashUp(int i, Vector3 at, Quaternion rot) => ByHost(i, HostOnly && i >= 0 && i < _truth.Things.Length && _truth.HostWash(i, at, rot));
        public bool Snatch(int i) => ByHost(i, HostOnly && i >= 0 && i < _truth.Things.Length && _truth.HostSnatch(i));
        public bool Hang(int i, Vector3 at, Quaternion rot) => ByHost(i, HostOnly && i >= 0 && i < _truth.Things.Length && _truth.HostHang(i, at, rot));
        public bool Burn(int i) => ByHost(i, HostOnly && i >= 0 && i < _truth.Things.Length && _truth.HostBurn(i));
        public bool Give(int i, int who) => ByHost(i, HostOnly && i >= 0 && i < _truth.Things.Length && who >= 0 && _truth.HostGive(i, (byte)who));
        bool ByHost(int i, bool done) { if (done) { _dirty |= 1UL << i; NoteTurns(1UL << i); } return done; }

        /// What the guest had in the air or in hand is the host's now.
        void LetGoOfAll()
        {
            for (int i = 0; i < _truth.Things.Length; i++)
                if (_truth.Things[i].Who == 1) TakeOver(i);
        }

        void TakeOver(int i)
        {
            var before = _truth.Things[i];
            Vector3 at = before.Pos, vel = Vector3.zero; var rot = before.Rot;
            if (before.Place == Place.Held) { if (_friend.Any) at = _friend.Now.Pos + Vector3.up; rot = new Quaternion(0f, 0f, 0f, 1f); }
            else if (_tracks[i].Any) { at = _tracks[i].Pos; rot = _tracks[i].Rot; } else vel = before.Vel;
            _truth.HostTake(i, at, vel, rot);
            _dirty |= 1UL << i; NoteTurns(1UL << i); Note(i, before);
        }

        void TakeOverStrays(float dt)
        {
            _changes = 0;
            for (int i = 0; i < _truth.Things.Length; i++)
            {
                if (_truth.Things[i].Place != Place.Flying || _truth.Things[i].Who != 1) { _strays[i] = 0f; continue; }
                if ((_strays[i] += dt) > StraySeconds) { _strays[i] = 0f; TakeOver(i); }
            }
            RaiseChanges();
        }

        bool ReadOp()
        {
            if (!Op.Read(_r, out byte run, out var op)) return false;
            if (op.Id <= _acked) return true; // had it already
            _acked = op.Id; _ackDue = true; _changes = 0;
            ulong changed = 0;
            var fate = _truth.Fates[1]; bool mate = op.Kind == OpKind.SendMate && op.Index < _truth.Mates.Length;
            var phase = mate ? _truth.Mates[op.Index].Phase : default;
            _was.CopyFrom(_truth);
            bool judged = op.Kind != OpKind.Land && op.Kind != OpKind.Stow && op.Kind != OpKind.Sink && op.Kind != OpKind.Finish || Judge == null || Judge(op);
            if (run != _truth.Run || !judged || !_truth.Apply(1, op, ref changed))
            {
                if (_refusedCount == MostRefused) SendState(false);
                _refused[_refusedCount++] = op.Id;
                return true;
            }
            _headDirty = true; _dirty |= changed; NoteTurns(changed);
            for (int i = 0; i < _truth.Things.Length; i++) if ((changed >> i & 1) != 0) Note(i, _was.Things[i]);
            if (_truth.Fates[1] != fate) FateChanged?.Invoke(1, _truth.Fates[1]);
            if (mate && _truth.Mates[op.Index].Phase != phase) MateChanged?.Invoke(op.Index, _truth.Mates[op.Index]);
            RaiseChanges();
            return true;
        }

        // ------------------------------------------------------------------ passing it on

        /// Tells the guest whatever is new, or keeps the books straight if there is no guest to tell.
        void SettleUp()
        {
            if (FriendHere && _askedAgain && _now >= _nextWhole) { SendState(true); return; }
            if (_dirty != 0 || _headDirty || _ackDue || _refusedCount > 0) SendState(false);
        }

        /// Whoever hears all of it is new here: a loose thing is where it lies now, not where it was let go of.
        void SayWhereThingsLie()
        {
            for (int i = 0; i < _truth.Things.Length && i < _mine.Length; i++)
            {
                ref var t = ref _truth.Things[i]; ref var m = ref _mine[i];
                if (t.Place == Place.Loose && m.Set >= 0 && _now - m.Set < 0.5) { t.Pos = m.Pose.Pos; t.Rot = m.Pose.Rot; if (m.Pose.Resting) t.Vel = Vector3.zero; }
            }
        }

        /// Many things at once don't fit one message. The rest follows straight after, under the same revision, and the guest uses
        /// neither before it has both.
        void SendState(bool whole)
        {
            if (whole) SayWhereThingsLie();
            _truth.Revision++;
            if (FriendHere)
            {
                ulong things = whole ? _truth.AllThings : _dirty;
                _w.Begin(Msg.State); int flags = _w.Length; _w.Byte((byte)(whole ? 1 : 0)); _w.UInt(_acked); _w.Byte((byte)_refusedCount);
                for (int i = 0; i < _refusedCount; i++) _w.UInt(_refused[i]);
                _w.UInt(Stamp); _w.Int(ClockMs);
                things = _truth.Write(_w, things); if (things != 0) _w.Data[flags] |= 2;
                if (SendReliable() && things != 0)
                {
                    _w.Begin(Msg.Rest); _w.Byte(_truth.Run); _w.UInt(_truth.Revision);
                    if (_truth.WriteThings(_w, things) != 0) throw new InvalidOperationException("The world is too big for two messages.");
                    SendReliable();
                }
            }
            _hash = _truth.Hash();
            _dirty = 0; _headDirty = _ackDue = false; _refusedCount = 0;
            if (whole) { _askedAgain = false; _nextWhole = _now + 0.5; }
        }

        int ClockMs => (int)Math.Round(_hostClock * 1000.0);

        void SendPulse()
        {
            new Pulse { Run = _truth.Run, Time = Stamp, Clock = ClockMs, Revision = _truth.Revision, Hash = _hash, RaftNudge = RaftNudge }.Write(_w);
            SendLatest();
        }

        // ------------------------------------------------------------------ the guest hears of it

        /// What the first of two messages said, kept in _spare and here until the second comes.
        bool _half, _halfWhole; uint _halfAck, _halfTime; int _halfNo, _halfClock; ulong _halfThings; double _halfAt;

        bool ReadState(bool first)
        {
            _half = false;
            int flags = _r.Byte(3); _halfWhole = (flags & 1) != 0; _halfAck = _r.UInt(); _halfNo = _r.Byte(MostRefused);
            for (int i = 0; i < _halfNo; i++) _refused[i] = _r.UInt();
            _halfTime = _r.UInt(); _halfClock = _r.Int(); _halfAt = _now;
            _spare.CopyFrom(_truth);
            _halfThings = _spare.Read(_r);
            if (!_r.Done || _halfClock < -Pulse.MostClock || _halfClock > Pulse.MostClock) return false;
            if ((flags & 2) != 0) { _half = true; return true; }
            return TakeState(first);
        }

        bool ReadRest(bool first)
        {
            byte run = _r.Byte(); uint revision = _r.UInt();
            // Without its first part, or with another's, it says nothing: the next change shows that one is missing, and all of it is asked for.
            if (!_half || run != _spare.Run || revision != _spare.Revision) { _half = false; return _r.Ok; }
            _half = false; ulong things = _spare.ReadThings(_r);
            if (!_r.Done || (things & _halfThings) != 0) return false;
            _halfThings |= things; return TakeState(first);
        }

        bool TakeState(bool first)
        {
            bool whole = _halfWhole; uint ack = _halfAck, time = _halfTime; int no = _halfNo, clock = _halfClock; double heard = _halfAt;
            if (whole && _halfThings != _spare.AllThings) return false;
            if (!whole && (first || !_have || _spare.Run != _truth.Run || _spare.Revision != _truth.Revision + 1)) { AskAgain(); return true; }

            bool newRun = !_have || _spare.Run != _truth.Run;
            var t = _truth; _truth = _spare; _spare = t;
            _have = true; _hash = _truth.Hash(); _behind = 0f;
            _shared.Observe(time / 1000.0, heard);
            if (newRun) _clock.Reset();
            _clock.Observe(clock / 1000.0, heard);
            double oneWay = RoundTrip * 0.5;
            if (!_clock.Ready) _clock.Advance(_now, 0, oneWay);
            if (!_shared.Ready) _shared.Advance(_now, 0, oneWay);

            // What the host has dealt with is part of the truth now, or was turned down. The rest is still ours to claim.
            int refused = 0, kept = 0;
            for (int i = 0; i < _pendingCount; i++)
            {
                if (newRun) continue;
                if (_pending[i].Id > ack) { _pending[kept++] = _pending[i]; continue; }
                for (int k = 0; k < no; k++) if (_refused[k] == _pending[i].Id) { _no[refused++] = _pending[i]; break; }
            }
            _pendingCount = kept;
            _was.CopyFrom(_shown);
            _shown.CopyFrom(_truth);
            ulong ignore = 0;
            for (int i = 0; i < _pendingCount; i++) _shown.Apply(1, _pending[i], ref ignore);

            if (newRun)
            {
                ForgetFriend(); ForgetBodies(); ForgetLeg();
                if (!first) { if (_shown.Stage != Stage.Lobby) RunBegan?.Invoke(); else StageChanged?.Invoke(Stage.Lobby); }
                return true;
            }
            // The ship and all that moved on it is behind them.
            if (_was.Stage != Stage.Sea && _shown.Stage == Stage.Sea) { ForgetBodies(); ForgetLeg(); }
            _changes = 0; ulong turned = 0;
            for (int i = 0; i < _shown.Things.Length; i++)
            {
                ref var a = ref _was.Things[i]; ref var b = ref _shown.Things[i];
                if (a.Turn == b.Turn && a.Place == b.Place && a.Who == b.Who && (b.Place != Place.Aboard || a.Order == b.Order)) continue;
                turned |= 1UL << i; Note(i, a);
            }
            NoteTurns(turned, time / 1000.0);
            byte run = _shown.Run;
            RaiseChanges();
            for (int i = 0; i < refused; i++) Refused?.Invoke(_no[i]);
            if (Phase == SessionPhase.Ended || run != _shown.Run) return true;
            for (int i = 0; i < 2; i++) if (_was.Fates[i] != _shown.Fates[i]) FateChanged?.Invoke(i, _shown.Fates[i]);
            for (int i = 0; i < _shown.Mates.Length; i++) if (_was.Mates[i].Phase != _shown.Mates[i].Phase) MateChanged?.Invoke(i, _shown.Mates[i]);
            uint passed = _shown.Hazards & ~_was.Hazards;
            for (int i = 0; i < 32; i++) if ((passed >> i & 1) != 0) HazardPassed?.Invoke(i);
            if (_was.Stage != _shown.Stage) StageChanged?.Invoke(_shown.Stage);
            return true;
        }

        void AskAgain()
        {
            if (_now < _nextAsk) return;
            _nextAsk = _now + 1.0;
            _w.Begin(Msg.Again); SendReliable();
        }

        bool ReadPulse()
        {
            if (!Pulse.Read(_r, out var p)) return false;
            _shared.Observe(p.Time / 1000.0, _now);
            if (p.Run != _truth.Run) return true;
            _clock.Observe(p.Clock / 1000.0, _now);
            RaftNudge = p.RaftNudge;
            // Missing a change for longer than it can take to get here, or disagreeing about one we both have: ask for all of it.
            int ahead = (int)(p.Revision - _truth.Revision);
            _behind = ahead > 0 ? _behind + PulseEvery : 0f;
            if (ahead == 0 && p.Hash != _hash || _behind > 2f) { _behind = 0f; AskAgain(); }
            return true;
        }

        // ------------------------------------------------------------------ telling the game

        void Note(int i, in Thing before) { if (_changes < _changed.Length) _changed[_changes++] = new Change { Index = i, Before = before, After = _shown.Things[i] }; }

        /// Last of all, when everything is consistent, since the game may well act on what it hears.
        void RaiseChanges() { int n = _changes; _changes = 0; for (int i = 0; i < n; i++) { var c = _changed[i]; Changed?.Invoke(c.Index, c.Before, c.After); } }
    }
}
