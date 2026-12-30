using System;

namespace Ahoy.Net
{
    /// <summary>
    /// How good the line is, in numbers, for somebody testing. Counts the friend's captain messages, which carry a running number: what
    /// is missing between the first and the last was lost. Over the last five to ten seconds.
    /// </summary>
    public sealed class LineMeter
    {
        const double Window = 5.0;
        int _want, _got, _wantBefore, _gotBefore;
        byte _last; bool _any; double _turn; double _trip = -1, _wobble;

        /// 0..1 of the messages sent here never came.
        public float Loss { get { int w = _want + _wantBefore, g = _got + _gotBefore; return w <= 0 ? 0f : Math.Max(0f, 1f - (float)g / w); } }
        /// There and back, in seconds: usually, and how much it varies.
        public float Trip => (float)Math.Max(0.0, _trip);
        public float Wobble => (float)_wobble;

        /// The friend is seen as they were this long ago: half the round trip, and the buffer.
        public static string Say(Session s) =>
            $"round trip {s.Line.Trip * 1000f:0} ms (+-{s.Line.Wobble * 1000f:0}), buffer {s.ShownBehind * 1000f:0} ms, friend shown {(s.RoundTrip * 0.5f + s.ShownBehind) * 1000f:0} ms behind, loss {s.Line.Loss * 100f:0.0}%{(s.Stalled ? ", nothing heard" : "")}";

        public void Reset() { _want = _got = _wantBefore = _gotBefore = 0; _any = false; _trip = -1; _wobble = 0; _turn = 0; }

        public void Heard(byte number, double now)
        {
            if (now >= _turn) { _wantBefore = _want; _gotBefore = _got; _want = _got = 0; _turn = now + Window; }
            if (!_any) { _any = true; _last = number; _want = _got = 1; return; }
            int on = (sbyte)(number - _last);
            if (on > 0) { _last = number; _want += on; _got++; }
            else if (on < 0) _got++; // late, but here; its place was counted as missing
        }

        public void Pong(double took)
        {
            if (_trip < 0) { _trip = took; return; }
            _wobble += (Math.Abs(took - _trip) - _wobble) * 0.1; _trip += (took - _trip) * 0.1;
        }
    }
}
