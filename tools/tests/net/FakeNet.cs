using System;
using System.Collections.Generic;
using Ahoy.Net;

/// How bad the line is. Seconds and chances.
struct Weather
{
    public string Name; public double Delay, Jitter, Loss, Double, Resend;
    public static readonly Weather[] All =
    {
        new Weather { Name = "same room", Delay = 0.001, Jitter = 0.001, Resend = 0.02 },
        new Weather { Name = "good", Delay = 0.03, Jitter = 0.008, Loss = 0.005, Resend = 0.08 },
        new Weather { Name = "far", Delay = 0.11, Jitter = 0.03, Loss = 0.02, Double = 0.01, Resend = 0.3 },
        new Weather { Name = "bad", Delay = 0.08, Jitter = 0.12, Loss = 0.12, Double = 0.05, Resend = 0.25 },
        new Weather { Name = "awful", Delay = 0.2, Jitter = 0.25, Loss = 0.3, Double = 0.1, Resend = 0.5 },
    };
}

/// A pretend network with one host and whoever joins. Reliable messages come late when lost, but in order; latest ones may be lost, doubled or swapped.
sealed class FakeNet
{
    public double Now; public Weather Sky; public readonly Random Rng; public bool Cut;
    public End Host;
    /// Lets a test look at, break or swallow a message on its way. Return false to swallow.
    public Func<byte[], bool> Meddle;
    public long Bytes, Messages; public int Longest;
    public FakeNet(int seed, Weather sky) { Rng = new Random(seed); Sky = sky; Host = new End(this, true); }
    public End Join() => new End(this, false);

    public sealed class End : ILink
    {
        readonly FakeNet _n; readonly List<(double at, byte[] data)> _in = new List<(double, byte[])>(); double _lastReliable;
        double _joinAt; public End Other;
        public End(FakeNet n, bool host) { _n = n; IsHost = host; State = host ? LinkState.Waiting : LinkState.Opening; _joinAt = n.Now + n.Sky.Delay * 2; }
        public bool IsHost { get; }
        public LinkState State { get; private set; }
        public Fault Why { get; private set; }
        public string Code => IsHost ? "BCDFGH" : "";
        public int Peer { get; private set; }
        public int MaxMessage => 1100;
        public bool Refuses; // the reliable queue is full

        public void Tick()
        {
            if (IsHost || State != LinkState.Opening || _n.Now < _joinAt || _n.Cut) return;
            var h = _n.Host;
            if (h.State == LinkState.Closed) { Shut(Fault.NoAnswer); return; }
            if (h.State == LinkState.Joined) { Shut(Fault.Full); return; }
            Other = h; h.Other = this; h.State = State = LinkState.Joined; h.Peer++; Peer++; h._in.Clear();
        }
        double Trip() => _n.Sky.Delay + _n.Rng.NextDouble() * _n.Sky.Jitter;
        byte[] Pack(byte[] d, int n)
        {
            if (n <= 0 || n > MaxMessage) throw new Exception("message of " + n);
            var c = new byte[n]; Array.Copy(d, c, n); _n.Bytes += n; _n.Messages++; _n.Longest = Math.Max(_n.Longest, n);
            return _n.Meddle == null || _n.Meddle(c) ? c : null;
        }
        public bool SendReliable(byte[] d, int n)
        {
            if (State != LinkState.Joined || Refuses) return false;
            var c = Pack(d, n); if (c == null) return true;
            double at = _n.Now + Trip(); while (_n.Rng.NextDouble() < _n.Sky.Loss) at += _n.Sky.Resend;
            _lastReliable = at = Math.Max(at, _lastReliable + 1e-6); Other._in.Add((at, c)); return true;
        }
        public bool SendLatest(byte[] d, int n)
        {
            if (State != LinkState.Joined) return false;
            var c = Pack(d, n); if (c == null) return true;
            if (_n.Rng.NextDouble() >= _n.Sky.Loss) Other._in.Add((_n.Now + Trip(), c));
            if (_n.Rng.NextDouble() < _n.Sky.Double) Other._in.Add((_n.Now + Trip(), c));
            return true;
        }
        public int Receive(byte[] into)
        {
            if (State != LinkState.Joined || _n.Cut) return 0;
            int best = -1; for (int i = 0; i < _in.Count; i++) if (_in[i].at <= _n.Now && (best < 0 || _in[i].at < _in[best].at)) best = i;
            if (best < 0) return 0;
            var d = _in[best].data; _in.RemoveAt(best); Array.Copy(d, into, d.Length); return d.Length;
        }
        public void Inject(byte[] d) => _in.Add((_n.Now, d));
        public void Flush() { }
        public void DropPeer() { if (State != LinkState.Joined) return; Other?.Lose(); Other = null; State = LinkState.Waiting; _in.Clear(); _lastReliable = 0; }
        /// The line broke: what is on its way still gets there first, as Transport does it for a goodbye.
        void Lose() { State = LinkState.Closed; Why = _bye() ?? Fault.LostTouch; }
        Fault? _bye() { foreach (var m in _in) if (m.data[0] == (byte)Msg.Refuse && m.data.Length > 1) return (Fault)m.data[1]; else if (m.data[0] == (byte)Msg.Bye) return Fault.HostLeft; return null; }
        void Shut(Fault f) { State = LinkState.Closed; Why = f; }
        public void Break(Fault f) { var o = Other; Shut(f); if (o != null) { o.Other = null; if (o.IsHost) { o.State = LinkState.Waiting; o._in.Clear(); } else o.Lose(); } }
        public void Close()
        {
            if (State == LinkState.Closed) return;
            var o = Other; State = LinkState.Closed; Why = Fault.Cancelled; Other = null;
            if (o == null) return;
            if (o.IsHost) { o.Other = null; o.State = LinkState.Waiting; o._in.Clear(); o._lastReliable = 0; } else o.Lose();
        }
    }
}

/// Two ends joined by fixed buffers: makes nothing while running, so that the session's own garbage can be measured.
sealed class PipeLink : ILink
{
    readonly byte[][] _ring = new byte[512][]; readonly int[] _len = new int[512]; int _head, _tail; public PipeLink Other;
    public PipeLink(bool host) { IsHost = host; for (int i = 0; i < 512; i++) _ring[i] = new byte[1200]; }
    public bool IsHost { get; }
    public LinkState State => LinkState.Joined; public Fault Why => Fault.None; public string Code => ""; public int Peer => 1; public int MaxMessage => 1100;
    public void Tick() { } public void Flush() { } public void DropPeer() { } public void Close() { }
    public bool SendReliable(byte[] d, int n) { var o = Other; Array.Copy(d, o._ring[o._tail & 511], n); o._len[o._tail++ & 511] = n; return true; }
    public bool SendLatest(byte[] d, int n) => SendReliable(d, n);
    public int Receive(byte[] into) { if (_head == _tail) return 0; int n = _len[_head & 511]; Array.Copy(_ring[_head++ & 511], into, n); return n; }
}
