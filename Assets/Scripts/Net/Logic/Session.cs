using System;
using UnityEngine;

namespace Ahoy.Net
{
    /// Opening: getting a line. Waiting: a host on their own, before the friend comes or after they've gone. Greeting: checking
    /// versions. Together: both here. Alone: the line is gone for good but the host's run goes on. Ended: over, see Why.
    public enum SessionPhase : byte { Opening, Waiting, Greeting, Together, Alone, Ended }

    /// <summary>
    /// Two people playing together, seen from one PC. The game tells it what its own captain does and reads back what to show.
    ///
    /// Each frame: SetRaft, ShowCaptain and SetBody with where things are; on the host SetClock too; then Tick; then read Clock,
    /// Friend, Body and World. Ask before doing: Claim and the rest answer at once from what this PC knows, and if the host has to
    /// say no a moment later, Refused is raised and World is put right. Makes no garbage once running.
    /// </summary>
    public sealed partial class Session
    {
        const float CaptainEvery = 1f / 30f, BodiesEvery = 1f / 20f, PulseEvery = 0.1f, PingEvery = 0.25f;
        public const float StallSeconds = 1.5f, LostSeconds = 8f, OpenSeconds = 40f, JoinSeconds = 25f, GreetSeconds = 8f;
        const int MostReads = 256, MostBad = 20;

        readonly ILink _link;
        readonly uint _rules;
        readonly Writer _w = new Writer(Protocol.MaxMessage);
        readonly Reader _r = new Reader();
        readonly byte[] _in = new byte[2048];
        double _now, _zero;
        bool _begun;
        int _peer, _bad;
        float _silence, _inPhase, _captainIn, _bodiesIn, _pulseIn, _pingIn;
        double _roundBest = double.PositiveInfinity, _roundBefore = double.PositiveInfinity, _roundTurnover;

        public bool IsHost { get; }
        /// This captain's number: 0 for the host, 1 for the guest.
        public byte Me => IsHost ? (byte)0 : (byte)1;
        public byte Them => IsHost ? (byte)1 : (byte)0;
        public SessionPhase Phase { get; private set; } = SessionPhase.Opening;
        public Fault Why { get; private set; }
        /// For the friend to type in.
        public string Code => _link.Code ?? "";
        /// What this player is called. Set it before the first Tick, or at least before the friend comes; later it is told to the next one only.
        public string MyName { get => _myName; set => _myName = Names.Clean(value); }
        string _myName = "";
        /// Known by the time FriendCame is raised. "" before that, or if they gave none. Stays when they have gone, until somebody else comes.
        public string FriendName { get; private set; } = "";
        public bool FriendHere => Phase == SessionPhase.Together;
        /// Nothing heard for a moment. Worth a small sign on screen; the game goes on.
        public bool Stalled => FriendHere && _silence > StallSeconds;
        /// Seconds for a message to get there and back.
        public float RoundTrip { get { double r = Math.Min(_roundBest, _roundBefore); return double.IsInfinity(r) ? 0f : (float)r; } }
        /// Messages from the other end that made no sense.
        public int BadMessages => _bad;

        /// The friend is here and versions match. / They've gone, and why.
        public event Action FriendCame;
        public event Action<Fault> FriendLeft;
        public event Action<Fault> Ended;

        public Session(ILink link, uint rules, int things, int mates)
        {
            _link = link; _rules = rules; IsHost = link.IsHost;
            _truth = new World(things, mates); _spare = new World(things, mates);
            if (IsHost) { _shown = _truth; _was = _spare; } else { _shown = new World(things, mates); _was = new World(things, mates); }
            if (IsHost) _truth.Fates[0] = Fate.Watching;
            MakeBodies();
        }

        // ------------------------------------------------------------------ every frame

        /// now: seconds that never stop or jump back, whatever the game's own time does.
        public void Tick(double now, float dt)
        {
            if (Phase == SessionPhase.Ended) return;
            if (!_begun) { _begun = true; _zero = now; }
            _now = now - _zero; dt = Mathf.Clamp(dt, 0f, 1f);
            // A long hitch on this PC is not the friend's silence.
            float patient = Mathf.Min(dt, 0.25f);
            _inPhase += patient; _silence += patient;

            if (Phase != SessionPhase.Alone)
            {
                _link.Tick();
                Follow();
                for (int i = 0; i < MostReads && Talking; i++)
                {
                    int n = _link.Receive(_in);
                    if (n <= 0) break;
                    Read(n);
                }
                if (Phase == SessionPhase.Ended) return;
                Patience();
                if (Phase == SessionPhase.Ended) return;
            }

            TickClocks(dt);
            if (IsHost) TakeOverStrays(dt);
            StepTracks(dt);
            StepLeg(dt);
            StepLift();
            if (FriendHere) Speak(dt);
            else if (IsHost) SettleUp();
            if (Phase != SessionPhase.Alone && Phase != SessionPhase.Ended) _link.Flush();
        }

        bool Talking => Phase == SessionPhase.Greeting || Phase == SessionPhase.Together;
        uint Stamp => (uint)Math.Max(0.0, _now * 1000.0);

        void Go(SessionPhase p) { Phase = p; _inPhase = 0f; }

        /// Keeps up with what the line is doing.
        void Follow()
        {
            if (_link.State == LinkState.Closed)
            {
                var why = _link.Why == Fault.None ? Fault.LostTouch : _link.Why;
                if (!IsHost) { End(why == Fault.GuestLeft ? Fault.HostLeft : why); return; }
                bool wasHere = Phase == SessionPhase.Together;
                if (_truth.Stage == Stage.Lobby) { End(why); return; }
                Why = why; Go(SessionPhase.Alone);
                if (wasHere) Parted(why);
                return;
            }
            bool joined = _link.State == LinkState.Joined;
            if (Talking && (!joined || _link.Peer != _peer))
            {
                // Someone new may be on the line already, so look at that next.
                if (!IsHost) { End(Fault.LostTouch); return; }
                Part(Fault.GuestLeft, false);
            }
            if (Phase == SessionPhase.Opening && _link.State == LinkState.Waiting) Go(SessionPhase.Waiting);
            if (joined && !Talking)
            {
                _peer = _link.Peer; _bad = 0; _silence = 0f;
                _roundBest = _roundBefore = double.PositiveInfinity; Line.Reset();
                ForgetFriend();
                _acked = 0; _refusedCount = 0; // someone new counts what they do from one
                Go(SessionPhase.Greeting);
                if (!IsHost) { Protocol.Hello(_w, _rules, _myName); SendReliable(); }
            }
        }

        void Patience()
        {
            if (Phase == SessionPhase.Greeting && _inPhase > GreetSeconds || Phase == SessionPhase.Together && _silence > LostSeconds)
            {
                var why = Phase == SessionPhase.Greeting ? Fault.NoAnswer : Fault.LostTouch;
                if (IsHost) Part(why, true); else End(why);
            }
            else if (Phase == SessionPhase.Opening && _inPhase > (IsHost ? OpenSeconds : JoinSeconds)) End(IsHost ? Fault.NoInternet : Fault.NoAnswer);
        }

        void TickClocks(float dt)
        {
            if (IsHost) return;
            double oneWay = RoundTrip * 0.5;
            _clock.Advance(_now, dt, oneWay);
            _shared.Advance(_now, dt, oneWay);
        }

        // ------------------------------------------------------------------ speaking

        bool SendReliable()
        {
            if (_w.Ok && _link.SendReliable(_w.Data, _w.Length)) return true;
            // Can't be put right by trying again: this line is finished. The next Tick deals with it.
            if (IsHost) _dropped = true; else _broken = true;
            return false;
        }
        bool _dropped, _broken;
        void SendLatest() { if (_w.Ok) _link.SendLatest(_w.Data, _w.Length); }

        static bool Due(ref float left, float dt, float every) { left -= dt; if (left > 0f) return false; left = Mathf.Max(left + every, 0f); return true; }

        void Speak(float dt)
        {
            if (IsHost) SettleUp();
            if (Due(ref _captainIn, dt, CaptainEvery)) SendCaptain();
            if (Due(ref _bodiesIn, dt, BodiesEvery)) SendBodies();
            SpeakOfLeg(dt);
            if (IsHost && Due(ref _pulseIn, dt, PulseEvery)) SendPulse();
            if (Due(ref _pingIn, dt, PingEvery)) { _w.Begin(Msg.Ping); _w.UInt(Stamp); SendLatest(); }
            if (_dropped) { _dropped = false; Part(Fault.LostTouch, true); }
            if (_broken) { _broken = false; End(Fault.LostTouch); }
        }

        // ------------------------------------------------------------------ listening

        void Read(int length)
        {
            var type = (Msg)_r.Begin(_in, length).Byte();
            bool fine = _r.Ok && (Phase == SessionPhase.Greeting ? Greet(type) : Hear(type));
            if (fine) { _silence = 0f; return; }
            if (++_bad < MostBad || !Talking) return;
            if (IsHost) Part(Fault.BadData, true); else End(Fault.BadData);
        }

        /// Before versions are agreed, only these few are listened to.
        bool Greet(Msg type)
        {
            if (IsHost)
            {
                if (type != Msg.Hello) return type == Msg.Ping || type == Msg.Bye;
                var no = Protocol.ReadHello(_r, _rules);
                if (no != Fault.None) { Protocol.Refuse(_w, no); _link.SendReliable(_w.Data, _w.Length); _link.Flush(); Part(no, true); return true; }
                FriendName = Names.Read(_r);
                _w.Begin(Msg.Welcome); _w.UShort(Protocol.Version); Names.Write(_w, _myName);
                if (!SendReliable()) return true;
                Go(SessionPhase.Together);
                if (_truth.Fates[1] == Fate.Absent || _truth.Stage == Stage.Lobby) _truth.Fates[1] = Fate.Watching;
                // At sea there is no waiting for the next one: they come straight aboard, if there's a place.
                if (_truth.Stage == Stage.Sea) _truth.Fates[1] = _truth.RoomForFriend ? Fate.Playing : Fate.Watching;
                StartSpeaking();
                SendState(true);
                FriendCame?.Invoke();
                return true;
            }
            switch (type)
            {
                case Msg.Refuse: End(Protocol.ReadFault(_r)); return true;
                case Msg.Bye: End(Fault.HostLeft); return true;
                case Msg.Welcome: _r.UShort(); if (!_r.Ok) return false; FriendName = Names.Read(_r); return true;
                // The first whole state is what says we're in.
                case Msg.State:
                case Msg.Rest:
                    if (!(type == Msg.State ? ReadState(true) : ReadRest(true))) return false;
                    if (_have) { Go(SessionPhase.Together); StartSpeaking(); FriendCame?.Invoke(); if (_truth.Stage != Stage.Lobby) RunBegan?.Invoke(); }
                    return true;
                default: return true;
            }
        }

        void StartSpeaking() { _silence = _captainIn = _bodiesIn = _pulseIn = _pingIn = 0f; _dropped = _broken = false; }

        bool Hear(Msg type)
        {
            switch (type)
            {
                case Msg.Ping:
                {
                    uint t = _r.UInt(); if (!_r.Done) return false;
                    _w.Begin(Msg.Pong); _w.UInt(t); SendLatest(); return true;
                }
                case Msg.Pong:
                {
                    uint t = _r.UInt(); if (!_r.Done) return false;
                    double took = _now - t / 1000.0;
                    if (took < 0.0 || took > 10.0) return true;
                    if (_now >= _roundTurnover) { _roundBefore = _roundBest; _roundBest = double.PositiveInfinity; _roundTurnover = _now + 4.0; }
                    _roundBest = Math.Min(_roundBest, took); Line.Pong(took); return true;
                }
                case Msg.Captain: return ReadCaptain();
                case Msg.Bodies: return ReadBodies();
                case Msg.Shot: return ReadShot();
                case Msg.Bye: if (IsHost) Part(Fault.GuestLeft, true); else End(Fault.HostLeft); return true;
                case Msg.Op: return IsHost && ReadOp();
                case Msg.Again: if (!IsHost || !_r.Done) return false; _askedAgain = true; return true;
                case Msg.State: return !IsHost && ReadState(false);
                case Msg.Rest: return !IsHost && ReadRest(false);
                case Msg.Leg: return !IsHost && ReadLeg();
                case Msg.Raft: return !IsHost && ReadRaft();
                case Msg.Body: return !IsHost && ReadBody();
                case Msg.Row: return IsHost && ReadRow();
                case Msg.Deed: return IsHost && ReadDeed();
                case Msg.Fish: return IsHost ? ReadFishAsk() : ReadFishWord();
                case Msg.Chart: return !IsHost && ReadChart();
                case Msg.Lift: return !IsHost && ReadLift();
                case Msg.Hand: return IsHost && ReadHand();
                case Msg.Pulse: return !IsHost && ReadPulse();
                default: return false;
            }
        }

        // ------------------------------------------------------------------ parting

        /// Says goodbye and stops. The game must drop its reference and carry on as if playing alone.
        public void Leave()
        {
            if (Phase == SessionPhase.Ended) return;
            if (Talking) { _w.Begin(Msg.Bye); _link.SendReliable(_w.Data, _w.Length); _link.Flush(); }
            End(Fault.Cancelled);
        }

        void End(Fault why)
        {
            if (Phase == SessionPhase.Ended) return;
            Why = why; Go(SessionPhase.Ended);
            _link.Close();
            Ended?.Invoke(why);
        }

        /// The host stops hearing from the guest, whoever's doing it was.
        void Part(Fault why, bool hangUp)
        {
            bool wasHere = Phase == SessionPhase.Together;
            if (hangUp) _link.DropPeer();
            Go(SessionPhase.Waiting);
            if (wasHere) Parted(why);
        }

        void Parted(Fault why)
        {
            _changes = 0;
            LetGoOfAll();
            if (_truth.Fates[1] == Fate.Playing || _truth.Fates[1] == Fate.Watching) _truth.Fates[1] = Fate.Absent;
            ForgetFriend();
            FriendLeft?.Invoke(why);
            RaiseChanges();
        }
    }
}
