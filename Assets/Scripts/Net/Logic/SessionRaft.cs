using Ahoy.AtSea;

namespace Ahoy.Net
{
    // How the raft holds: whole, a few times a second, so a lost message needs no mending and whoever comes back is told at once. It changes seldom and never in a hurry.
    public sealed partial class Session
    {
        const float RaftEvery = 0.2f; float _raftDue; uint _raftTime; RaftState _raftWord;
        void ForgetRaft() { _raftDue = 0f; _raftTime = 0; _raftWord = default; }

        void SpeakOfRaft(float dt)
        {
            if (!_legSet || !_leg.Wears || !Due(ref _raftDue, dt, RaftEvery)) return;
            _w.Begin(Msg.Raft); _w.Byte(_truth.Run); _w.UInt(_legAt); RaftWire.Write(_w, _leg.Raft); SendLatest();
        }

        bool ReadRaft()
        {
            byte run = _r.Byte(); uint time = _r.UInt(); var s = RaftWire.Read(_r); if (!_r.Done) return false;
            if (run != _shown.Run || _shown.Stage != Stage.Sea || time < _raftTime) return true;
            _raftTime = time; _raftWord = s; return true;
        }
    }

    public static class RaftWire
    {
        public static void Write(Writer w, in RaftState s)
        {
            w.UInt(s.Boards); w.UShort(s.Lash); w.UShort(s.Knots); w.UShort(s.Old); w.Byte(s.Leak); w.Byte(s.Plugs); w.Fine(s.Water); w.Byte(s.Wrecks); w.Byte(s.Knocks); w.Byte(s.KnockAt); w.Byte(s.Mends); w.Byte(s.MendAt);
        }
        public static RaftState Read(Reader r)
        {
            var s = new RaftState { Boards = r.UInt(), Lash = r.UShort(), Knots = r.UShort(), Old = r.UShort(), Leak = r.Byte(), Plugs = r.Byte(), Water = r.Fine(), Wrecks = r.Byte(), Knocks = r.Byte(), KnockAt = r.Byte(RaftWear.Places - 1), Mends = r.Byte(), MendAt = r.Byte() };
            if (!s.Sound) r.Fail(); return s;
        }
    }
}
