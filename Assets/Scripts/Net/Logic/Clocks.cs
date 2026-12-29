using System;

namespace Ahoy.Net
{
    /// <summary>
    /// Keeps the guest's copy of one of the host's clocks. It is set once, then only ever run a touch fast or slow until it
    /// agrees: it never jumps and never goes back, so nothing driven by it can either.
    /// </summary>
    public sealed class ClockSteer
    {
        const double Window = 1.0;
        /// Most it runs fast or slow by: too little to notice, and a harder pull if it is badly out.
        const double Gentle = 0.06, Firm = 0.4, Badly = 0.4;

        double _best = double.NegativeInfinity, _before = double.NegativeInfinity, _turnover;
        bool _set;
        public double Value { get; private set; }
        /// How far behind the host it reckons it is.
        public double Error { get; private set; }
        public bool Ready => _set;

        /// Starts over: the next word from the host sets the clock outright.
        public void Reset() { _best = _before = double.NegativeInfinity; _set = false; Error = 0; }

        /// The host's clock read this, in a message that got here now.
        public void Observe(double reading, double now)
        {
            if (now >= _turnover) { _before = _best; _best = double.NegativeInfinity; _turnover = now + Window; }
            // The message that was held up least shows the clock furthest on.
            _best = Math.Max(_best, reading - now);
        }

        /// oneWay: seconds the quickest message takes to get here.
        public double Advance(double now, double dt, double oneWay)
        {
            double ahead = Math.Max(_best, _before);
            if (double.IsNegativeInfinity(ahead)) { if (_set) Value += dt; return Value; }
            double want = now + ahead + oneWay;
            if (!_set) { _set = true; Value = want; Error = 0; return Value; }
            Error = want - (Value + dt);
            double most = Math.Abs(Error) > Badly ? Firm : Gentle;
            Value += dt * (1 + Math.Max(-most, Math.Min(most, Error * 2)));
            return Value;
        }
    }

    /// <summary>
    /// Decides which moment of the other PC's movement to show: about a tenth of a second ago, or a little more when messages
    /// come unevenly, so that there is nearly always one from either side of it. Gives times on the sender's own clock.
    /// </summary>
    public sealed class Playout
    {
        public const double Least = 0.1, Most = 0.25;
        const double Window = 2.0;

        double _best = double.PositiveInfinity, _before = double.PositiveInfinity, _turnover, _late;
        bool _set;
        public double Time { get; private set; }
        public double Delay { get; private set; } = Least;
        public bool Ready => _set;

        public void Reset() { _best = _before = double.PositiveInfinity; _set = false; _late = 0; Delay = Least; }

        public void Observe(double sent, double now)
        {
            if (now >= _turnover) { _before = _best; _best = double.PositiveInfinity; _turnover = now + Window; }
            double took = now - sent;
            _best = Math.Min(_best, took);
            _late = Math.Max(_late, Math.Min(Most, took - Math.Min(_best, _before)));
        }

        public void Advance(double now, double dt)
        {
            double quickest = Math.Min(_best, _before);
            if (double.IsPositiveInfinity(quickest)) { if (_set) Time += dt; return; }
            _late *= Math.Exp(-dt / 3.0);
            Delay = Math.Max(Least, Math.Min(Most, _late + 0.05));
            double want = now - quickest - Delay;
            if (!_set || Math.Abs(want - Time - dt) > 0.6) { _set = true; Time = want; return; }
            Time += dt * (1 + Math.Max(-0.08, Math.Min(0.08, (want - Time - dt) * 3)));
        }
    }
}
