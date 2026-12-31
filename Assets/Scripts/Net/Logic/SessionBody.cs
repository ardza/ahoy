using UnityEngine;
using Ahoy.AtSea;

namespace Ahoy.Net
{
    // How the captains are: whole, a few times a second, more often while one of them lies there, and at once when one goes down or gets up. A lost message needs no mending.
    public sealed partial class Session
    {
        const float BodyEvery = 0.25f, DownEvery = 0.08f; float _bodyDue; uint _bodyTime; BodiesNow _bodyWord = BodiesNow.New; int _bodySaid = -1; bool _bodyHeard;
        void ForgetBody() { _bodyDue = 0f; _bodyTime = 0; _bodyWord = BodiesNow.New; _bodySaid = -1; _bodyHeard = false; }

        static int Turns(in BodiesNow b) => b.One.Turn | b.Two.Turn << 8 | b.Mark.Turn << 16 | (b.Over ? 1 << 24 : 0);

        void SpeakOfBody(float dt)
        {
            if (!_legSet || (_leg.More & LegMore.Body) == 0) return; ref var b = ref _leg.Bodies; int turns = Turns(b); bool news = turns != _bodySaid;
            if (!Due(ref _bodyDue, dt, b.One.Up && b.Two.Up ? BodyEvery : DownEvery) && !news) return;
            _w.Begin(Msg.Body); _w.Byte(_truth.Run); _w.UInt(_legAt); BodyWire.Write(_w, b); if (news) { _bodySaid = turns; SendReliable(); } else SendLatest();
        }

        bool ReadBody()
        {
            byte run = _r.Byte(); uint time = _r.UInt(); var b = BodyWire.Read(_r); if (!_r.Done) return false;
            if (run != _shown.Run || _shown.Stage != Stage.Sea || time < _bodyTime) return true;
            _bodyTime = time; _bodyWord = b; _bodyHeard = true; return true;
        }

        /// The guest's own hunger and thirst, in the place where everything looks for them.
        void TakeBody(ref LegState s) { if ((s.More & LegMore.Body) == 0) return; s.Bodies = _bodyWord; if (_bodyHeard) { s.Food = _bodyWord.Two.Food; s.Water = _bodyWord.Two.Water; } }
    }

    /// <summary>Some forty bytes for the two of them, and nineteen more once something has been taken.</summary>
    public static class BodyWire
    {
        const float Longest = 600f; const int LastPhase = (int)DownPhase.Rising, LastBy = (int)HurtBy.Cold, LastHow = (int)HowUp.Alone, LastThief = (int)Thief.Wind;

        public static void Write(Writer w, in BodiesNow b)
        {
            Write(w, b.One); Write(w, b.Two); w.Byte((byte)((int)b.Mark.Who | (b.Over ? 128 : 0))); if (b.Mark.Who == Thief.None) return;
            w.Byte(b.Mark.Turn); w.Far(b.Mark.From); w.Far(b.Mark.To); // the bigger island is wider than Pos can tell
        }
        static void Write(Writer w, in BodyNow b)
        {
            w.Fine(b.Food); w.Fine(b.Water); w.Part(b.Warmth); w.Fine(b.Limp / Longest); w.Fine(b.Weak / Longest); w.Part(b.Full);
            w.Byte((byte)((int)b.Phase | (int)b.By << 2 | (b.Last ? 128 : 0))); w.Byte((byte)b.How); w.Part(b.Got); w.Fine(Mathf.Min(b.Time, 60f) / 60f); w.Byte(b.Turn);
        }

        public static BodiesNow Read(Reader r)
        {
            var b = new BodiesNow { One = ReadOne(r), Two = ReadOne(r) }; int f = r.Byte(); b.Over = (f & 128) != 0; f &= 127; if (f > LastThief) { r.Fail(); return b; }
            if (f != 0) b.Mark = new ThiefMark { Who = (Thief)f, Turn = r.Byte(), From = r.Far(), To = r.Far() }; return b;
        }
        static BodyNow ReadOne(Reader r)
        {
            var b = new BodyNow { Food = r.Fine(), Water = r.Fine(), Warmth = r.Part(), Limp = r.Fine() * Longest, Weak = r.Fine() * Longest, Full = r.Part() };
            int f = r.Byte(), phase = f & 3, by = f >> 2 & 31; if (phase > LastPhase || by > LastBy) r.Fail(); b.Phase = (DownPhase)phase; b.By = (HurtBy)by; b.Last = (f & 128) != 0;
            b.How = (HowUp)r.Byte(LastHow); b.Got = r.Part(); b.Time = r.Fine() * 60f; b.Turn = r.Byte(); return b;
        }
    }
}
