using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Ahoy.Net;
using UnityEngine;

static partial class NetTests
{
    static int _run, _failed; static readonly object Gate = new object();
    static void Check(bool ok, string what)
    {
        Interlocked.Increment(ref _run); if (ok) return;
        lock (Gate) if (++_failed <= 40) Console.WriteLine("FAIL  " + what);
    }
    static void Near(double a, double b, double tol, string what) => Check(Math.Abs(a - b) <= tol, $"{what}: got {a:0.0000}, wanted {b:0.0000}");
    static void Note(string s) { lock (Gate) Console.WriteLine("      " + s); }

    static int Main(string[] args)
    {
        var watch = System.Diagnostics.Stopwatch.StartNew(); int size = args.Length > 0 ? int.Parse(args[0]) : 2;
        var parts = new List<(string, Action)> { ("numbers", Numbers), ("rules", RulesOfTheWorld), ("clock", ClockTests), ("smoothing", Smoothing), ("line meter", Meter), ("off the raft", OffTheRaft), ("the shark", SharkOnTheLine), ("hauled in", HauledIn), ("greeting", Greeting), ("garbage", Garbage), ("parting", Parting), ("two hands on one thing", Contest), ("handing over", Handover), ("old news", OldNews), ("a full room", () => Biggest()), ("the world in halves", Halves), ("fishing for two", FishingForTwo),  ("the map", ChartOnTheLine), ("far out at sea", FarOut), ("the leg on the wire", LegNumbers), ("rowing together", Rowing), ("things ashore", Ashore), ("rubbish at sea", LegRubbish), ("lifting each other", Lifting), ("names", NamesTold) };
        for (int k = 0; k < 8; k++) { int n = k; parts.Add(("fuzz " + k, () => Fuzz(n, 250000 * size))); parts.Add(("hostile " + k, () => Hostile(n, 25 * size))); }
        for (int w = 0; w < Weather.All.Length; w++) for (int k = 0; k < 4; k++) { int a = w, b = k; parts.Add(("play", () => Play(a, b, 25 * size))); parts.Add(("cuts", () => Cuts(a, b, 25 * size))); }
        Parallel.ForEach(parts, new ParallelOptions { MaxDegreeOfParallelism = 2 }, p => { try { p.Item2(); } catch (Exception e) { Check(false, p.Item1 + " threw " + e); } });
        Note($"{_games} runs played by two, {_ops} things done, {_refusals} refused, {_restarts} restarts, {_cuts} breaks, {_fuzzed} bad messages read");
        Note($"worst clock difference once settled {_worstClock * 1000:0} ms; longest message {_longest} bytes; busiest line {_rate / 1000:0.0} kB a second both ways");
        Console.WriteLine($"{_run - _failed} of {_run} checks passed in {watch.Elapsed.TotalSeconds:0}s");
        return _failed == 0 ? 0 : 1;
    }
    static int _games, _ops, _refusals, _restarts, _cuts, _longest; static long _fuzzed; static double _worstClock, _rate;

    // ---------------------------------------------------------------- small parts

    static void Numbers()
    {
        var w = new Writer(64); var r = new Reader(); var rng = new System.Random(1);
        for (int i = 0; i < 20000; i++)
        {
            Vector3 p = new Vector3(F(rng, 80), F(rng, 80), F(rng, 80)), v = new Vector3(F(rng, 60), F(rng, 60), F(rng, 60)); float a = F(rng, 720); uint u = (uint)rng.Next();
            var q = Pack.Sound(new Quaternion(F(rng, 1), F(rng, 1), F(rng, 1), F(rng, 1)));
            w.Begin(Msg.Shot); w.Pos(p); w.Vel(v); w.Turn(a); w.UInt(u); w.Rot(q); r.Begin(w.Data, w.Length).Byte();
            bool ok = (r.Pos() - p).magnitude < 0.003f && (r.Vel() - v).magnitude < 0.003f && Mathf.Abs(Pack.Between(r.Turn(), a)) < 0.01f && r.UInt() == u;
            var b = r.Rot(); ok &= Math.Abs(q.x * b.x + q.y * b.y + q.z * b.z + q.w * b.w) > 0.99999 && r.Done;
            if (!ok) { Check(false, "numbers survive the trip " + p + v + a); return; }
        }
        Check(true, "numbers survive the trip");
        foreach (float bad in new[] { float.NaN, float.PositiveInfinity, float.NegativeInfinity, 1e30f, -1e30f })
        {
            w.Begin(Msg.Shot); w.Pos(new Vector3(bad, bad, bad)); w.Turn(bad); w.Part(bad); w.Rot(new Quaternion(bad, bad, 0, 1));
            r.Begin(w.Data, w.Length).Byte(); var p = r.Pos(); float t = r.Turn(), s = r.Part(); var q = r.Rot();
            Check(r.Done && Pack.Sane(p) && Pack.Sane(t) && Pack.Sane(s) && Pack.Sane(q.x + q.y + q.z + q.w), "a silly number arrives as a sensible one: " + bad);
        }
        for (int i = 0; i < 5000; i++) { var p = new Vector3(F(rng, 3000), F(rng, 40), F(rng, 3000)); w.Begin(Msg.Shot); w.Far(p); r.Begin(w.Data, w.Length).Byte(); if ((r.Far() - p).magnitude > 0.003f || !r.Done) { Check(false, "places far out at sea survive the trip " + p); break; } }
        foreach (float bad in new[] { float.NaN, float.PositiveInfinity, -1e30f, 25000f }) { w.Begin(Msg.Shot); w.Far(new Vector3(bad, bad, bad)); r.Begin(w.Data, w.Length).Byte(); var p = r.Far(); Check(r.Done && Pack.Sane(p) && Mathf.Abs(p.x) < 21000f && (bad != 25000f || p.x > 20000f), "too far or silly arrives as the furthest there is: " + bad); }
        for (int i = 0; i < 360; i += 7) Near(Pack.Between(Pack.Heading(new Quaternion(0f, Mathf.Sin(i * Mathf.Deg2Rad / 2), 0f, Mathf.Cos(i * Mathf.Deg2Rad / 2))), i), 0, 0.01, "which way it faces");
        var small = new Writer(4); small.Begin(Msg.Shot); small.UInt(1); small.UInt(2); Check(!small.Ok && small.Length <= 4, "running out of room is noticed, not thrown");
        r.Begin(new byte[2], 2); r.UInt(); Check(!r.Ok, "reading past the end is noticed"); r.Begin(new byte[2], 99); Check(!r.Ok, "a length that lies is noticed"); r.Begin(null, 5); Check(!r.Ok, "nothing at all is noticed");
    }
    /// What -netinfo shows: it must be right, or whoever is testing is misled.
    static void Meter()
    {
        foreach (double lost in new[] { 0, 0.02, 0.1, 0.3 })
        {
            var m = new LineMeter(); var rng = new System.Random(5); byte n = 250; double worst = 0, sum = 0; int looks = 0;
            // Thirty a second for two minutes, some lost, some neighbours changing places, the number going round many times.
            for (int i = 0; i < 3600; i += 2)
            {
                double now = i / 30.0; byte a = n++, b = n++; bool x = rng.NextDouble() >= lost, y = rng.NextDouble() >= lost;
                if (rng.Next(4) == 0) { if (y) m.Heard(b, now); if (x) m.Heard(a, now); } else { if (x) m.Heard(a, now); if (y) m.Heard(b, now); }
                if (now > 10) { worst = Math.Max(worst, Math.Abs(m.Loss - lost)); sum += m.Loss; looks++; }
            }
            // Five to ten seconds are 150 to 300 messages, so one look can be some way off by luck; on the whole it must be right.
            Check(worst < 0.008 + 5 * Math.Sqrt(lost * (1 - lost) / 150), $"loss of {lost * 100:0}% is shown as such, {worst * 100:0.0} off at worst"); Near(sum / looks, lost, 0.004 + lost * 0.15, "loss on the whole");
        }
        var t = new LineMeter(); for (int i = 0; i < 100; i++) t.Pong(0.08 + (i % 2) * 0.02); Near(t.Trip, 0.09, 0.003, "usual round trip"); Near(t.Wobble, 0.01, 0.003, "and how it varies"); t.Reset(); Check(t.Trip == 0 && t.Loss == 0, "a new line starts afresh");
    }
    static float F(System.Random r, float m) => ((float)r.NextDouble() * 2f - 1f) * m;

    static World Ready() { var w = new World(8, 3) { Run = 1, Stage = Stage.Scramble }; w.Fates[0] = w.Fates[1] = Fate.Playing; return w; }
    static void RulesOfTheWorld()
    {
        var w = Ready(); ulong c = 0;
        bool Do(byte who, OpKind k, int i, Fate f = Fate.Absent) => w.Apply(who, new Op { Kind = k, Index = (byte)i, Fate = f, Rot = Quaternion.identity }, ref c);
        Check(Do(0, OpKind.Claim, 0) && !Do(1, OpKind.Claim, 0), "one thing, one pair of hands");
        Check(!Do(1, OpKind.Throw, 0) && !Do(1, OpKind.PutDown, 0) && !Do(1, OpKind.Stow, 0), "no doing things with what the other holds");
        Check(Do(0, OpKind.Throw, 0) && !Do(1, OpKind.Claim, 0) && !Do(1, OpKind.Land, 0) && Do(0, OpKind.Land, 0) && Do(1, OpKind.Claim, 0), "in the air it is the thrower's, then anyone's");
        for (int i = 1; i < 5; i++) Check(Do(1, OpKind.Claim, i), "room for more"); Check(!Do(1, OpKind.Claim, 5), "hands and pockets full");
        w.Things[6].Place = Place.Lashed; Check(!Do(0, OpKind.Claim, 6) && Do(0, OpKind.Untie, 6) && Do(1, OpKind.Untie, 6) && Do(0, OpKind.Claim, 6), "untie, then take");
        Check(Do(0, OpKind.SendMate, 0) && Do(1, OpKind.SendMate, 1) && !Do(1, OpKind.SendMate, 2) && !Do(0, OpKind.SendMate, 0), "the raft takes two of the crew");
        Check(Do(1, OpKind.Finish, 0, Fate.Aboard) && w.Saved == 5 && !Do(1, OpKind.Claim, 7) && !Do(1, OpKind.Finish, 0, Fate.Lost), "what they carry gets off with them, and they're done");
        Check(Do(0, OpKind.Finish, 0, Fate.Lost) && w.Things[6].Place == Place.Loose && w.AllDone && w.AnyoneMade && w.Score == 5, "one lost, one saved: the haul still counts");
        w = Ready(); Do(0, OpKind.Claim, 0); Do(0, OpKind.Stow, 0); Do(0, OpKind.Finish, 0, Fate.Lost); Do(1, OpKind.Finish, 0, Fate.Lost); Check(w.Score == 0 && w.Saved == 1, "nobody left to tell of it");
        w = Ready(); Check(!Do(0, OpKind.Finish, 0, Fate.Playing) && !Do(0, OpKind.Claim, 200) && !Do(3, OpKind.Claim, 0) && !Do(0, OpKind.SendMate, 99), "nonsense is turned down");
        w.Stage = Stage.Haul; Check(!Do(0, OpKind.Claim, 0), "nothing moves once the haul is counted");
    }

    static void ClockTests()
    {
        foreach (var sky in Weather.All)
        {
            var rng = new System.Random(3); var c = new ClockSteer(); double now = 0, last = double.NegativeInfinity, worst = 0; bool back = false; var inbox = new List<(double, double)>(); double next = 0;
            for (int f = 0; f < 60 * 60; f++)
            {
                double dt = 1 / 60.0; now += dt; double host = now * 1.0002 + 17; // clocks that drift apart, as real ones do
                if (now > next) { next += 0.1; if (rng.NextDouble() > sky.Loss) inbox.Add((now + sky.Delay + rng.NextDouble() * sky.Jitter, host)); }
                for (int i = inbox.Count - 1; i >= 0; i--) if (inbox[i].Item1 <= now) { c.Observe(inbox[i].Item2, now); inbox.RemoveAt(i); }
                c.Advance(now, dt, sky.Delay); if (!c.Ready) continue; if (c.Value < last) back = true; last = c.Value; if (now > 8) worst = Math.Max(worst, Math.Abs(c.Value - host));
            }
            Check(!back, "the clock never goes back, " + sky.Name); Check(worst < 0.03 + sky.Jitter * 0.4, $"the clock keeps true, {sky.Name}: {worst * 1000:0} ms");
        }
        var j = new ClockSteer(); j.Observe(10, 0); j.Advance(0, 0, 0); j.Observe(13, 1); double most = 0, was = j.Value; for (int i = 1; i < 1200; i++) { double n = 1 + i / 60.0; j.Observe(12 + n, n); j.Advance(n, 1 / 60.0, 0); most = Math.Max(most, j.Value - was); was = j.Value; }
        Check(most < 1.5 / 60, "seconds behind is made up by hurrying, never by jumping"); Near(j.Error, 0, 0.01, "and it does get there");
    }

    static void Smoothing()
    {
        foreach (var sky in Weather.All)
        {
            var rng = new System.Random(5); var t = new Track(); var play = new Playout(); var inbox = new List<(double at, double time)>(); double now = 0, next = 0, worst = 0, step = 0; Vector3 last = Vector3.zero; bool any = false; double sum = 0; int n = 0;
            Vector3 Path(double s) => new Vector3((float)Math.Sin(s * 1.7) * 4f, 0f, (float)Math.Cos(s * 1.1) * 4f);
            Vector3 Speed(double s) => new Vector3((float)Math.Cos(s * 1.7) * 6.8f, 0f, -(float)Math.Sin(s * 1.1) * 4.4f);
            for (int f = 0; f < 60 * 60; f++)
            {
                now += 1 / 60.0;
                if (now > next) { next += 1 / 30.0; if (rng.NextDouble() >= sky.Loss) inbox.Add((now + sky.Delay + rng.NextDouble() * sky.Jitter, now)); if (rng.NextDouble() < sky.Double) inbox.Add((now + sky.Delay, now)); }
                for (int i = inbox.Count - 1; i >= 0; i--) if (inbox[i].at <= now) { double s = inbox[i].time; play.Observe(s, now); t.Add(s, Path(s), Speed(s), Quaternion.identity, 0, false, false); inbox.RemoveAt(i); }
                play.Advance(now, 1 / 60.0); if (!play.Ready) continue; t.Step(play.Time, 1 / 60f, RaftFrame.None);
                if (now > 4) { double off = (t.Pos - Path(play.Time)).magnitude; worst = Math.Max(worst, off); sum += off; n++; if (any) step = Math.Max(step, (t.Pos - last).magnitude); }
                last = t.Pos; any = true;
            }
            Note($"smoothing, {sky.Name}: shown {play.Delay * 1000:0} ms behind arrival, off by {sum / n * 100:0.0} cm on average and {worst * 100:0} at worst, biggest step {step * 100:0} cm in a frame at up to 8 m/s");
            Check(sum / n < (sky.Loss > 0.2 ? 0.2 : 0.06), "follows the path, " + sky.Name); Check(step < (sky.Loss > 0.2 ? 0.6 : 0.35), $"never jumps, {sky.Name}: {step}");
        }
        var c = new Track(); for (int i = 0; i < 6; i++) c.Add(i * 0.05, new Vector3(i < 3 ? 0 : 20, 0, 0), Vector3.zero, Quaternion.identity, (byte)(i < 3 ? 0 : 1), false, false);
        bool between = false; for (double s = 0.01; s < 0.25; s += 0.007) { c.Step(s, 0.007f, RaftFrame.None); if (c.Pos.x > 0.5f && c.Pos.x < 19.5f) between = true; } Check(!between && c.Pos.x > 19.9f, "put somewhere else means a cut, not a slide");
        var g = new Track(); g.Add(0, Vector3.zero, Vector3.right * 5f, Quaternion.identity, 0, false, false); for (double s = 0; s < 3; s += 0.016) g.Step(s, 0.016f, RaftFrame.None); Check(g.Pos.x > 0.3f && g.Pos.x < 1f, "a long silence stops them a step further on, not over the horizon");
        g.Add(3.1, Vector3.zero, Vector3.zero, Quaternion.identity, 0, false, false); float before = g.Pos.x; g.Step(3.1, 0.016f, RaftFrame.None); Check(Mathf.Abs(g.Pos.x - before) < 0.4f, "word after a silence is eased into");
        Check(!g.Add(3.1, Vector3.one, Vector3.zero, Quaternion.identity, 0, false, false), "the same snapshot twice counts once");
        var raft = new RaftFrame { Pos = new Vector3(3, 1, 2), Rot = Pack.Sound(new Quaternion(0.1f, 0.5f, 0.2f, 1f)) }; Check((raft.Out(raft.In(new Vector3(7, 8, 9))) - new Vector3(7, 8, 9)).magnitude < 1e-4f, "onto the raft and back");
    }

    // ---------------------------------------------------------------- two at once

    sealed class Pair
    {
        public FakeNet Net; public Player Host, Guest; public FakeNet.End GuestEnd; readonly System.Random _r;
        public Pair(int seed, Weather sky, bool join = true) { _r = new System.Random(seed); Net = new FakeNet(seed, sky); Host = new Player(Net.Host, seed * 2 + 1); if (join) Join(seed); }
        public void Join(int seed) { GuestEnd = Net.Join(); Guest = new Player(GuestEnd, seed * 2 + 2); }
        double _h, _g;
        /// Each PC has frames of its own, uneven, and clocks that started at different times.
        public void For(double seconds, Action each = null)
        {
            double end = Net.Now + seconds; _h = Math.Max(_h, Net.Now); _g = Math.Max(_g, Net.Now);
            while (Net.Now < end)
            {
                bool host = _h <= _g; double from = host ? _h : _g; Net.Now = Math.Max(Net.Now, from);
                double dt = _r.NextDouble() < 0.002 ? 0.15 : 0.010 + _r.NextDouble() * 0.012;
                if (host) { _h = from + dt; Host.Frame(Net.Now + 500, (float)(Net.Now - _hl)); _hl = Net.Now; } else { _g = from + dt; Guest?.Frame(Net.Now + 90000, (float)(Net.Now - _gl)); _gl = Net.Now; }
                each?.Invoke();
            }
        }
        double _hl, _gl; public double HostAt => _hl; public double GuestAt => _gl;
        /// With a run going on there is always something on its way, so wait for a moment when there isn't.
        public string Settle() { string no = null; for (int i = 0; i < 100; i++) { For(0.05); no = Host.Mismatch(Guest); if (no == null) return null; } return no; }
        public void Quiet(bool busy) { Host.Busy = busy; if (Guest != null) Guest.Busy = busy; }
        public string Agree() => Host.Mismatch(Guest) ?? (Host.Untold() is string a ? "host " + a : null) ?? (Guest.Untold() is string b ? "guest " + b : null);
    }

    static void Tally(Pair p, int runs, int restarts = 0, int cuts = 0)
    {
        lock (Gate) { _games += runs; _restarts += restarts; _cuts += cuts; _ops += p.Host.Did + (p.Guest?.Did ?? 0); _refusals += p.Guest?.Refusals ?? 0; _longest = Math.Max(_longest, p.Net.Longest); _rate = Math.Max(_rate, p.Net.Bytes / Math.Max(10, p.Net.Now)); }
    }

    /// Whole runs, both playing at random, in all weathers. They must agree at the end, and whenever things go quiet.
    static void Play(int w, int part, int games)
    {
        var sky = Weather.All[w]; int seed = w * 1000 + part * 100 + 7; var p = new Pair(seed, sky); p.For(5); string who = sky.Name + " " + part;
        Check(p.Host.S.FriendHere && p.Guest.S.FriendHere, "together, " + who); int restarts = 0; var rng = new System.Random(seed);
        for (int g = 0; g < games; g++)
        {
            p.Quiet(true); p.Host.StartRun(seed + g);
            if (rng.Next(3) == 0) { p.For(rng.NextDouble() * 12); p.Host.StartRun(seed + g + 500); restarts++; }
            p.For(4 + rng.NextDouble() * 20); p.Quiet(false); bool under = p.Host.S.World.Underway; p.For(1.2 + sky.Delay * 6 + sky.Loss * 8);
            if (p.Host.Elapsed < 24f && under)
            {
                // Mid-run, all quiet for a moment. Things may still be landing, so look only at what must hold.
                Check(p.Guest.S.World.Run == p.Host.S.World.Run && p.Guest.S.World.Attempt == p.Host.S.World.Attempt, "same run, " + who);
                double off = Math.Abs(p.Guest.S.Clock - p.GuestAt - (p.Host.Elapsed - p.HostAt)); lock (Gate) if (w < 3) _worstClock = Math.Max(_worstClock, off);
                Check(off < 0.08 + sky.Jitter * 0.7, $"same second, {who}: {off * 1000:0} ms");
            }
            p.Quiet(true); while (p.Host.S.World.Stage != Stage.Haul) p.For(1);
            p.Quiet(false); p.For(4 + sky.Loss * 10); string no = p.Agree(); Check(no == null, $"agree on the haul, {who} run {g}: {no}");
            Check(p.Host.S.World.AllDone, "everyone accounted for, " + who); double far = 0; int which = 0;
            for (int i = 0; i < Player.Things; i++) if (p.Host.S.World.Things[i].Place == Place.Loose) { double d = (p.Host.Where[i] - p.Guest.Where[i]).magnitude; if (d > far) { far = d; which = i; } }
            Check(far < 0.02, $"loose things lie in the same place, {who}: thing {which} {far:0.00} m apart");
        }
        Check(p.Host.S.BadMessages == 0 && p.Guest.S.BadMessages == 0, "nothing said was nonsense, " + who);
        Check(p.Host.Left == 0 && p.Guest.S.Phase == SessionPhase.Together, "nobody dropped, " + who); Tally(p, games, restarts);
    }

    /// The line breaks at any moment, by any means, and someone comes back.
    static void Cuts(int w, int part, int games)
    {
        var sky = Weather.All[w]; int seed = w * 777 + part * 91 + 13; var rng = new System.Random(seed);
        for (int g = 0; g < games; g++)
        {
            var p = new Pair(seed * 50 + g, sky); string who = $"{sky.Name} {part}/{g}"; int how = rng.Next(5); double when = rng.Next(4) == 0 ? rng.NextDouble() * 1.0 : 1 + rng.NextDouble() * 38;
            if (when > 1) { p.For(Math.Min(when, 4)); p.Host.StartRun(seed + g); if (when > 4) p.For(when - 4); } else p.For(when);
            bool underway = p.Host.S.World.Underway; var guest = p.Guest; var played = p.Host.S.World.Fates[1];
            switch (how) { case 0: guest.S.Leave(); break; case 1: p.GuestEnd.Break(Fault.LostTouch); break; case 2: p.Net.Cut = true; p.For(10); p.Net.Cut = false; break; case 3: p.Host.S.Leave(); break; default: p.Net.Host.DropPeer(); break; }
            p.For(1.5);
            if (how == 3)
            {
                Check(guest.S.Phase == SessionPhase.Ended || guest.S.Phase == SessionPhase.Opening, $"the guest is told the host has gone, {who}: {guest.S.Phase}");
                if (guest.S.Phase == SessionPhase.Ended && guest.Came > 0) Check(guest.S.Why == Fault.HostLeft || guest.S.Why == Fault.LostTouch, $"and why, {who}: {guest.S.Why}"); Tally(p, 1, 0, 1); continue;
            }
            Check(p.Host.S.Phase == SessionPhase.Waiting || !underway || guest.Came == 0, $"the host carries on, {who} {how}: {p.Host.S.Phase}");
            foreach (var t in p.Host.S.World.Things) if (t.Who == 1) { Check(false, "the guest still holds something after going, " + who); break; }
            if (p.Host.S.World.Underway && p.Host.S.Phase == SessionPhase.Waiting) Check(p.Host.S.World.Fates[1] != Fate.Playing, "nobody waits for someone who's gone, " + who);
            string told = p.Host.Untold(); Check(told == null, $"the host was told all, {who} {how}: {told}");
            // They come back, in the middle or after.
            if (p.Host.S.Phase == SessionPhase.Waiting)
            {
                p.Join(seed * 50 + g + 9999); p.For(4 + sky.Loss * 10); Check(p.Guest.S.FriendHere, $"let back in, {who}: {p.Guest.S.Phase} {p.Guest.S.Why}");
                p.Quiet(false); p.For(3 + sky.Loss * 8); while (p.Host.S.World.Underway) p.For(1); p.For(3 + sky.Loss * 8);
                string no = p.Agree(); Check(no == null, $"someone who joins late knows it all, {who}: {no}");
                p.Quiet(true); p.Host.StartRun(5); p.For(8); Check(p.Host.S.World.Fates[1] != Fate.Watching && p.Guest.S.World.Run == p.Host.S.World.Run && p.Guest.Did >= 0, "and plays in the next, " + who);
            }
            Tally(p, 1, 0, 1);
        }
    }

    static void Greeting()
    {
        var sky = Weather.All[1]; var n = new FakeNet(1, sky); var host = new Player(n.Host, 1); var odd = new Player(n.Join(), 2, 12345u); Run(n, 3, host, odd);
        Check(odd.S.Phase == SessionPhase.Ended && odd.S.Why == Fault.Version && host.S.Phase == SessionPhase.Waiting && host.Came == 0, $"another version is turned away and told so: {odd.S.Why}");
        var good = new Player(n.Join(), 3); Run(n, 3, host, good); Check(good.S.FriendHere && host.S.FriendHere && host.Came == 1 && good.Came == 1, "and the right one still gets in"); Check(good.S.World.Stage == Stage.Lobby && good.Runs == 0, "and waits for the host to start");
        var third = new Player(n.Join(), 4); Run(n, 3, host, good, third); Check(third.S.Why == Fault.Full && good.S.FriendHere, "no room for a third: " + third.S.Why);
        host.S.Leave(); Run(n, 2, host, good); Check(good.S.Phase == SessionPhase.Ended && good.S.Why == Fault.HostLeft, "the host leaves and says so: " + good.S.Why);
        var quiet = new FakeNet(2, sky); quiet.Host.Tick(); var lonely = new Player(quiet.Join(), 5); Run(quiet, 12, lonely); Check(lonely.S.Phase == SessionPhase.Ended && lonely.S.Why == Fault.NoAnswer, "a host who never speaks is given up on: " + lonely.S.Why);
        var mute = new FakeNet(3, sky); var h2 = new Player(mute.Host, 6); mute.Join().Tick(); mute.Now = 1; var silent = mute.Join(); silent.Tick(); mute.Now = 2; silent.Tick(); Run(mute, 12, h2); Check(h2.S.Phase == SessionPhase.Waiting, "a guest who never speaks is shown out");
        // What an old copy says must be understood by every later one.
        var w = new Writer(64); w.Begin(Msg.Hello); w.UInt(Protocol.Mark); w.UShort(Protocol.Version + 1); w.UInt(1); w.UInt(2); w.UInt(3); var r = new Reader().Begin(w.Data, w.Length); r.Byte(); Check(Protocol.ReadHello(r, 1) == Fault.Version, "a later version with a longer hello is still a version, not nonsense");
        for (byte a = 0; a < 16; a++) for (byte b = 0; b < 16; b++) { var h = new Writer(64); Protocol.Hello(h, Protocol.Rules(Player.Rules, a)); var q = new Reader().Begin(h.Data, h.Length); q.Byte(); Check(Protocol.ReadHello(q, Protocol.Rules(Player.Rules, b)) == (a == b ? Fault.None : Fault.Trying), $"trying {a} meets {b}"); }
        Check(Protocol.Rules(Player.Rules, 0) == Player.Rules, "trying nothing changes the greeting"); var tn = new FakeNet(4, sky); var th = new Player(tn.Host, 7); var tg = new Player(tn.Join(), 8, Protocol.Rules(Player.Rules, 2)); Run(tn, 3, th, tg); Check(tg.S.Why == Fault.Trying && th.S.Phase == SessionPhase.Waiting, "somebody trying something else is told so: " + tg.S.Why);
        Check(Protocol.Rules("a", "bc") != Protocol.Rules("ab", "c"), "lists that run together alike still differ");
    }
    static void Run(FakeNet n, double seconds, params Player[] ps) { for (double e = n.Now + seconds; n.Now < e; n.Now += 1 / 60.0) foreach (var p in ps) p.Frame(n.Now, 1 / 60f); }

    static void Parting()
    {
        var p = new Pair(5, Weather.All[1]); p.Quiet(false); p.For(3); p.Host.StartRun(1); p.For(3); var g = p.Guest.S; var h = p.Host.S;
        int i = 1; Check(g.Claim(i) && g.World.Things[i].Place == Place.Held, "the hand closes at once"); p.For(1); Check(h.World.Things[i].Who == 1, "and the host agrees");
        int j = 2; Check(g.Claim(j), "another"); p.For(0.5); Check(g.Throw(j, Vector3.up, Quaternion.identity, Vector3.forward), "thrown"); p.For(0.5);
        g.Leave(); p.For(1); Check(h.World.Things[i].Place == Place.Loose && h.World.Things[j].Place != Place.Flying && h.World.Fates[1] == Fate.Absent && h.World.Fates[0] == Fate.Playing && p.Host.Left == 1, "the guest leaves: what they held falls, and the host plays on");
        // A second friend, or the same one back after a restart of their game, counts what they do from one again.
        p.Join(4242); p.Quiet(false); p.For(3); p.Host.StartRun(2); p.For(3); g = p.Guest.S; Check(g.Untie(3) && g.Claim(3), "someone who came back closes their hand"); p.For(1);
        Check(h.World.Things[3].Place == Place.Held && h.World.Things[3].Who == 1 && g.World.Things[3].Place == Place.Held && g.World.Things[3].Who == 1, "and the host hears of it: " + h.World.Things[3].Place + ", they see " + g.World.Things[3].Place);
        // A line that can't take any more is a line that's gone, not a run that quietly comes apart.
        var q = new Pair(6, Weather.All[1]); q.Quiet(false); q.For(3); q.Host.StartRun(1); q.For(2); q.Net.Host.Refuses = true; q.Host.S.Untie(0); q.For(1); q.Net.Host.Refuses = false; Check(q.Host.S.Phase == SessionPhase.Waiting && q.Guest.S.Phase == SessionPhase.Ended, "a choked line is hung up");
        var s = new Pair(7, Weather.All[1]); s.For(3); s.Host.StartRun(1); s.For(2); s.Net.Cut = true; s.For(2); Check(s.Host.S.Stalled && s.Guest.S.Stalled && s.Host.S.FriendHere, "two seconds of silence shows, but isn't the end"); s.Net.Cut = false; s.Quiet(false); s.For(4); Check(!s.Guest.S.Stalled && s.Settle() == null, "and is mended when it's over: " + s.Host.Mismatch(s.Guest));
        // The host's own line to the service goes, in the middle of a run.
        var a = new Pair(8, Weather.All[1]); a.For(3); a.Host.StartRun(1); a.For(5); a.Net.Host.Break(Fault.LostTouch); a.For(3); Check(a.Host.S.Phase == SessionPhase.Alone && a.Host.S.World.Fates[0] != Fate.Absent && a.Host.S.World.Underway, "the host's line dies and the host still plays"); a.Host.S.Untie(0); a.For(2); a.Host.StartRun(2); a.For(1); Check(a.Host.S.World.Underway && a.Host.Untold() == null, "and can start again");
        // A change lost outright (as if a bug swallowed it) is noticed and put right.
        var m = new Pair(9, Weather.All[1]); m.Quiet(false); m.For(3); m.Host.StartRun(1); m.For(2); bool ate = false; m.Net.Meddle = d => { if (!ate && d[0] == (byte)Msg.State) { ate = true; return false; } return true; };
        m.Host.S.Claim(1); m.For(6); Check(ate && m.Settle() == null, "a change that never came is asked for again: " + m.Host.Mismatch(m.Guest));
        // Even when it was the last for a while, with nothing after it to show the gap.
        var l = new Pair(10, Weather.All[1]); l.Quiet(false); l.For(3); l.Host.StartRun(1); while (l.Host.Elapsed < 21.2f) l.For(0.1); bool gone = false; l.Net.Meddle = d => { if (!gone && d[0] == (byte)Msg.State) { gone = true; return false; } return true; };
        l.Host.S.Claim(1); l.For(3.3); Check(gone && l.Host.Elapsed < 25f && l.Host.Mismatch(l.Guest) == null, "a last word that never came is missed all the same: " + l.Host.Mismatch(l.Guest));
    }

    static void Contest()
    {
        int guestWon = 0, hostWon = 0;
        for (int k = 0; k < 60; k++)
        {
            var p = new Pair(300 + k, Weather.All[k % 4]); p.Quiet(false); p.For(4); p.Host.StartRun(k); p.For(4); var g = p.Guest; var h = p.Host;
            if (k % 2 == 0) { bool a = g.S.Claim(1), b = h.S.Claim(1); Check(a && b, "both hands close at once"); } else { g.S.Claim(1); p.For(0.02 * (k % 11)); h.S.Claim(1); }
            p.For(5); var th = h.S.World.Things[1]; var tg = g.S.World.Things[1]; Check(th.Who == tg.Who && th.Place == Place.Held && tg.Place == Place.Held, "one of them has it");
            if (th.Who == 0) { hostWon++; Check(g.Refusals == 1, "and the other is told no, once"); } else { guestWon++; Check(g.Refusals == 0, "the winner hears nothing"); }
        }
        Check(guestWon > 5 && hostWon > 25, $"either can win: guest {guestWon}, host {hostWon}");
        // A chain of guesses built on one that's refused all comes undone, and nothing is left behind.
        var c = new Pair(99, Weather.All[2]); c.Quiet(false); c.For(4); c.Host.StartRun(1); c.For(4); c.Host.S.Claim(1); var s = c.Guest.S; Check(s.Claim(1) && s.PutDown(1, Vector3.one, Quaternion.identity, Vector3.zero) && s.Claim(1) && s.Throw(1, Vector3.one, Quaternion.identity, Vector3.up), "guess upon guess"); c.For(3); Check(c.Guest.Refusals == 4 && s.World.Things[1].Who == 0 && c.Settle() == null, "all undone: " + c.Guest.Refusals + " " + c.Agree());
    }

    /// A throw is seen on both screens as one flight, with no jump when it changes hands, whoever threw it.
    static void Handover()
    {
        for (int w = 0; w < 4; w++) for (int k = 0; k < 20; k++)
        {
            var p = new Pair(900 + k * 7 + w, Weather.All[w]); p.Quiet(false); p.For(4); p.Host.StartRun(k); p.For(4); bool guest = k % 2 == 0; var me = guest ? p.Guest : p.Host; var other = guest ? p.Host : p.Guest;
            me.Lands = true; Check(me.Do(me.S.Claim(1)), "picked up"); p.For(2); Vector3 from = new Vector3(0, 2, 0), vel = new Vector3(7, 5, 0); Check(me.Do(me.S.Throw(1, from, Quaternion.identity, vel)), "thrown");
            Vector3 last = from; double lastAt = -1, fastest = 0; bool seen = false; float highest = 0;
            p.For(3.5, () =>
            {
                bool shows = other.S.World.Things[1].Place == Place.Flying || other.S.World.Things[1].Place == Place.Loose; if (!shows) return;
                Vector3 at = (other.S.Simulates(1) ? other.S.World.Things[1].Place == Place.Loose ? other.Where[1] : other.S.World.Things[1].Pos : other.S.Body(1, out var b) ? b.Pos : last) + other.S.Slack(1); highest = Math.Max(highest, at.y);
                double now = guest ? p.HostAt : p.GuestAt; if (now == lastAt) return; if (seen) fastest = Math.Max(fastest, (at - last).magnitude - (now - lastAt) * 12); last = at; lastAt = now; seen = true;
            });
            // Far from smooth would be a metre or more in a frame.
            Check(seen && fastest < (w == 3 ? 0.9 : 0.45), $"one flight, no jump, {Weather.All[w].Name}, {(guest ? "guest" : "host")} throwing: {fastest:0.00} m too far in a frame"); Check(highest > 2.6f, "and the whole of it is seen: " + highest);
            Check((p.Host.Where[1] - p.Guest.Where[1]).magnitude < 0.02f && p.Host.S.Slack(1) == Vector3.zero || p.Host.S.World.Things[1].Place != Place.Loose, "and it lies in the same place after");
        }
    }

    /// Word that comes too late, or twice, changes nothing.
    static void OldNews()
    {
        for (int k = 0; k < 20; k++)
        {
            var p = new Pair(1500 + k, Weather.All[k % 4]); p.Quiet(false); p.For(4); p.Host.StartRun(k); p.For(4); p.Host.StartRun(k + 1); Check(p.Guest.S.World.Run != p.Host.S.World.Run && p.Guest.S.Claim(1), "the guest acts before hearing of the restart"); p.For(4);
            Check(p.Host.S.World.Things[1].Place == Place.Loose && p.Guest.S.World.Things[1].Place == Place.Loose && p.Settle() == null, "and it doesn't carry into the new run");
            byte[] op = null; p.Net.Meddle = d => { if (d[0] == (byte)Msg.Op) op = (byte[])d.Clone(); return true; }; p.Guest.S.Claim(1); p.For(2); p.Guest.S.PutDown(1, Vector3.one, Quaternion.identity, Vector3.zero); p.For(2); p.Guest.S.Claim(1); p.For(2); 
            var was = op; p.Guest.S.PutDown(1, Vector3.one, Quaternion.identity, Vector3.zero); p.For(2); p.Net.Host.Inject(was); p.For(2);
            Check(p.Host.S.World.Things[1].Place == Place.Loose && p.Settle() == null, "the same word twice counts once");
        }
        // Picked up and put down five metres off before the host has even heard: word of where it used to be is still arriving.
        for (int k = 0; k < 10; k++)
        {
            var q = new Pair(1700 + k, Weather.All[2]); q.Quiet(false); q.For(4); q.Host.StartRun(k); q.For(6); var g = q.Guest; var old = g.Where[1]; q.Host.S.SetBody(1, new BodyPose { Pos = old, Rot = Quaternion.identity }); q.For(0.03);
            var there = old + new Vector3(5, 0, 0); g.Do(g.S.Claim(1)); g.Do(g.S.PutDown(1, there, Quaternion.identity, Vector3.zero)); float nearest = 9; q.For(2, () => { if (g.S.Body(1, out var b)) nearest = Math.Min(nearest, (b.Pos - old).magnitude); });
            Check(nearest > 4.9f, $"a thing put down doesn't flick back to where it was: {nearest:0.0}");
        }
        // Fast asleep, and then put somewhere else: the friend hears at once, not with the next word on things at rest.
        double slowest = 0;
        for (int k = 0; k < 20; k++)
        {
            var q = new Pair(1750 + k, Weather.All[0]); q.Quiet(false); q.For(4); q.Host.StartRun(k); q.For(6 + k * 0.05); var to = q.Host.Where[1] += new Vector3(0, 1, 0); double took = 0; bool there = false;
            q.For(3, () => { if (there) return; took += 1 / 60d; there = q.Guest.S.Body(1, out var b) && (b.Pos - to).magnitude < 0.1f; }); slowest = Math.Max(slowest, there ? took : 9);
        }
        Check(slowest < 0.6, $"a sleeping thing put elsewhere is there for the friend {slowest:0.00} s later at most");
    }

    static void Biggest()
    {
        var net = new FakeNet(1, Weather.All[0]); var g = net.Join(); var a = new Session(net.Host, 1, World.MostThings, World.MostMates); var b = new Session(g, 1, World.MostThings, World.MostMates); var t = new Thing[World.MostThings];
        for (int i = 0; i < t.Length; i++) t[i] = Thing.At(new Vector3(i, 1, 1), Quaternion.identity, false); void Go(int n) { for (int i = 0; i < n; i++) { net.Now += 1 / 60.0; a.Tick(net.Now, 1 / 60f); b.Tick(net.Now, 1 / 60f); } }
        Go(60); a.Start(1, 1, 1, t); a.SetStage(Stage.Scramble); Go(60); for (int i = 0; i < Session.MostBodies; i++) a.SetBody(i, new BodyPose { Pos = Vector3.one * i, Rot = Quaternion.identity }); Go(30);
        Check(b.World.Hash() == a.World.Hash() && b.World.Things[World.MostThings - 1].Place == Place.Loose, "the most there can be still gets there"); bool all = true; for (int i = 0; i < Session.MostBodies; i++) all &= b.Body(i, out var p) && (p.Pos - Vector3.one * i).magnitude < 0.02f || i == World.MostThings; Check(all, "and all of it can move at once");
        // Movement fills one message after another right up to the limit, so its length says nothing. The whole world is what grows with every new thing.
        var full = new World(World.MostThings, World.MostMates); full.CopyFrom(a.World); for (int i = 0; i < full.Things.Length; i++) { full.Things[i].Place = Place.Flying; full.Things[i].Who = 1; full.Things[i].Vel = Vector3.one; }
        var one = new Writer(Protocol.MaxMessage); one.Begin(Msg.State); for (int i = 0; i < 1 + 4 + 1 + 4 * 32 + 8; i++) one.Byte(0); /* as many refusals as it may carry, and what stands before them */ ulong left = full.Write(one, full.AllThings); int first = one.Length; var two = new Writer(Protocol.MaxMessage); two.Begin(Msg.Rest); two.Byte(0); two.UInt(0); ulong none = full.WriteThings(two, left);
        Check(one.Ok && two.Ok && left != 0 && none == 0, $"the whole world at its worst takes two messages and no more: {first} and {two.Length} bytes"); Check(Protocol.MaxMessage - two.Length > 15 * 21, "with room in the second for fifteen more things");
        Note($"{World.MostThings} things at the worst: {first} and {two.Length} bytes of {Protocol.MaxMessage} each");
        Note($"everything at once: longest message {net.Longest} bytes of {Protocol.MaxMessage}");
    }

    /// As many things as there can be, all changing at once, in all weathers; the line cut between the two halves; a half gone missing; and the same half twice.
    static void Halves()
    {
        foreach (var sky in Weather.All)
        {
            var net = new FakeNet(60, sky); int most = World.MostThings; var a = new Session(net.Host, 1, most, 8); Session b = null; var t = new Thing[most]; for (int i = 0; i < most; i++) t[i] = Thing.At(new Vector3(i, 1, 1), Quaternion.identity, false);
            int rests = 0; bool torn = false; Func<byte[], bool> meddle = null; net.Meddle = m => { if (m[0] == (byte)Msg.Rest) rests++; return meddle == null || meddle(m); };
            void Go(double s) { for (double e = net.Now + s; net.Now < e;) { net.Now += 1 / 60.0; a.Tick(net.Now, 1 / 60f); b?.Tick(net.Now, 1 / 60f); } }
            bool Same() => b != null && b.Phase == SessionPhase.Together && b.World.Hash() == a.World.Hash(); double wait = 3 + sky.Delay * 6 + sky.Loss * 20;
            // Things here change in pairs, all in one frame, so a guest who ever sees one without the other has been shown half of it.
            void Watch(Session s) => s.Changed += (i, x, y) => { int with = i < most / 2 ? i + most / 2 : i - most / 2; if (s.World.Things[i].Place != s.World.Things[with].Place) torn = true; };
            a.Start(1, 1, 1, t); a.SetStage(Stage.Scramble); a.SetStage(Stage.Leap); a.SetStage(Stage.Haul); a.SetSail(); for (int i = 0; i < most; i++) a.WashUp(i, new Vector3(i * 3f, 0.4f, -i), Quaternion.identity); Go(1);
            b = new Session(net.Join(), 1, most, 8); Watch(b); Go(wait); Check(Same() && rests > 0, "someone who joins gets both halves, " + sky.Name); if (!Same()) continue;
            for (int k = 0; k < 12; k++) { for (int i = 0; i < most; i++) if (k % 2 == 0) a.Haul(i); else a.Snatch(i); if (k % 2 == 1) for (int i = 0; i < most; i++) a.WashUp(i, Vector3.one * (i + k), Quaternion.identity); Go(k % 3 == 0 ? 0.02 : 0.4); }
            Go(wait); Check(Same() && !torn, "everything changing at once, over and over, is never seen by halves, " + sky.Name); Check(rests >= 6, "it did take two messages: " + rests);
            // Neither a missing first half nor a missing second one leaves them apart for long.
            foreach (var lost in new[] { Msg.Rest, Msg.State }) { int gone = 0; meddle = m => m[0] != (byte)lost || gone++ > 0; for (int i = 0; i < most; i++) a.WashUp(i, Vector3.one * (i + (int)lost), Quaternion.identity); Go(wait + 4); Check(gone > 0 && Same() && !torn, $"a missing {lost} is made good, {sky.Name}"); }
            byte[] kept = null; meddle = m => { if (m[0] == (byte)Msg.Rest) kept = m; return true; }; for (int i = 0; i < most; i++) a.WashUp(i, Vector3.one * i, Quaternion.identity); Go(wait); var end = net.Host.Other; end.Inject(kept); Go(1); Check(Same(), "the same half again changes nothing, " + sky.Name);
            // The line goes just as the first half has left.
            meddle = m => { if (m[0] != (byte)Msg.Rest) return true; net.Cut = true; return false; }; for (int i = 0; i < most; i++) a.WashUp(i, Vector3.one * (i + 100), Quaternion.identity); Go(20); Check(net.Cut && b.Phase == SessionPhase.Ended && !torn, "cut between the halves: the guest is out, and saw nothing of it, " + sky.Name); net.Cut = false; meddle = null; Go(1);
            b = new Session(net.Join(), 1, most, 8); Watch(b); Go(wait + 2); Check(Same() && (b.World.Things[most - 1].Pos - Vector3.one * (most + 99)).magnitude < 0.1f, "and gets all of it on coming back, " + sky.Name);
        }
        var r = new System.Random(9); var na = new FakeNet(61, Weather.All[0]); var ha = new Session(na.Host, 1, World.MostThings, 8); var hb = new Session(na.Join(), 1, World.MostThings, 8); void On(int n) { for (int i = 0; i < n; i++) { na.Now += 1 / 60.0; ha.Tick(na.Now, 1 / 60f); hb.Tick(na.Now, 1 / 60f); } } On(60); uint was = hb.World.Hash();
        for (int k = 0; k < 3; k++) { var junk = new byte[r.Next(1, 60)]; r.NextBytes(junk); junk[0] = (byte)Msg.Rest; na.Host.Other.Inject(junk); On(2); } Check(hb.World.Hash() == was, "a second half nobody asked for does nothing");
    }

    static Quaternion Facing(float a) => new Quaternion(0f, Mathf.Sin(a * Mathf.Deg2Rad / 2), 0f, Mathf.Cos(a * Mathf.Deg2Rad / 2));

    /// Hundreds of metres out, on a raft that moves and turns, in all weathers: each is shown where they stand on it, facing the right way, and off it as well.
    static void FarOut()
    {
        foreach (var sky in Weather.All)
        {
            var net = new FakeNet(9, sky); var g = net.Join(); var a = new Session(net.Host, 1, 4, 3); var b = new Session(g, 1, 4, 3); int began = 0, sailed = 0; b.RunBegan += () => began++; b.StageChanged += s => { if (s == Stage.Sea) sailed++; };
            var t = new Thing[4]; for (int i = 0; i < 4; i++) t[i] = Thing.At(new Vector3(i, 1, 1), Quaternion.identity, false); double apart = 0, turned = 0, step = 0; Vector3 was = default; bool any = false; bool aboard = true; float sea = 0;
            // The guest's raft is a little behind the host's, as it would be.
            RaftFrame Raft(double s) => new RaftFrame { Pos = new Vector3((float)s * 1.6f + 500f, (float)Math.Sin(s) * 0.2f, -700f + 60f * (float)Math.Sin(s * 0.05)), Rot = Facing((float)s * 25f) };
            Vector3 On(double s) => new Vector3(Mathf.Sin((float)s * 1.3f), 0.2f, 0.6f * Mathf.Cos((float)s * 0.9f)); Vector3 Move(double s) => new Vector3(1.3f * Mathf.Cos((float)s * 1.3f), 0f, -0.54f * Mathf.Sin((float)s * 0.9f)); float Face(double s) => 40f * Mathf.Sin((float)s);
            Vector3 Swim(double s) => new Vector3(-812f + (float)s, 0f, 640f + 3f * (float)Math.Sin(s));
            void Go(double secs)
            {
                for (double e = net.Now + secs; net.Now < e;)
                {
                    net.Now += 1 / 60.0; double n = net.Now; var ra = Raft(n); var rb = Raft(n - 0.12); a.SetRaft(ra.Pos, ra.Rot); b.SetRaft(rb.Pos, rb.Rot); float h = Pack.Heading(ra.Rot);
                    a.ShowCaptain(aboard ? new CaptainState { Pos = ra.Out(On(n)), Vel = ra.Rot * Move(n), Yaw = Face(n) + h, LookYaw = Face(n) + h + 90f, OnRaft = true } : new CaptainState { Pos = Swim(n), Vel = new Vector3(1f, 0f, 3f * (float)Math.Cos(n)), Yaw = 10f, InWater = true });
                    a.SetBody(Session.FirstProp, new BodyPose { Pos = Vector3.one, Rot = Quaternion.identity }); a.Tick(n, 1 / 60f); b.Tick(n, 1 / 60f);
                    if (sea < 1f || !b.Friend(out var f)) { any = false; continue; }
                    double then = n - sky.Delay - b.ShownBehind; var at = aboard ? rb.In(f.Pos) : f.Pos; var want = aboard ? On(then) : Swim(then);
                    apart = Math.Max(apart, (at - want).magnitude); turned = Math.Max(turned, Math.Abs(aboard ? Pack.Between(Face(then) + Pack.Heading(rb.Rot), f.Yaw) : Pack.Between(10f, f.Yaw))); if (any) step = Math.Max(step, (at - was).magnitude); was = at; any = true;
                }
            }
            Go(4); a.SetSail(); Check(a.World.Stage == Stage.Lobby, "nobody sails from the menu"); a.Start(1, 1, 1, t); a.SetSail(); Check(a.World.Stage == Stage.Prelude, "nor in the middle of a run"); a.SetStage(Stage.Scramble); Go(1); a.SetStage(Stage.Haul); Go(1); a.SetSail(); Go(3 + sky.Loss * 10);
            string who = sky.Name; Check(sailed == 1 && b.World.Stage == Stage.Sea && a.World.Fates[1] == Fate.Playing && b.World.Fates[1] == Fate.Playing, "the friend is taken to sea, " + who); sea = 1; Go(1); apart = turned = step = 0; Go(40);
            double loose = sky.Loss > 0.2 ? 0.45 : 0.25; Check(apart < loose && turned < loose * 100, $"shown on their own place on the raft, {who}: {apart:0.00} m, {turned:0} degrees"); Check(step < loose, $"without a jump, {who}: {step:0.00}");
            aboard = false; sea = 0; Go(1.5); sea = 1; apart = turned = step = 0; Go(20); Check(apart < loose * 2 && turned < 1 && step < loose, $"and in the water a kilometre out, {who}: {apart:0.00} m");
            // Gone, and back again while the other sails on.
            b.Leave(); Go(1); Check(a.World.Stage == Stage.Sea && a.World.Fates[1] == Fate.Absent && !a.FriendHere, "the host sails on alone, " + who); b = new Session(net.Join(), 1, 4, 3); began = 0; b.RunBegan += () => began++; Go(4 + sky.Loss * 10);
            Check(began == 1 && b.World.Stage == Stage.Sea && b.World.Fates[1] == Fate.Playing, "someone who comes back comes aboard at sea, " + who); b.Leave(); Go(1); for (int i = 0; i < 3; i++) a.SetMate(i, MatePhase.Aboard); b = new Session(net.Join(), 1, 4, 3); began = 0; Go(4 + sky.Loss * 10);
            Check(b.FriendHere && b.World.Fates[1] == Fate.Watching, "with all three of the crew aboard there is no place, " + who); a.Start(2, 2, 1, t); Go(1 + sky.Loss * 8); Check(b.World.Stage == Stage.Prelude && b.World.Fates[1] == Fate.Playing, "until the next run, " + who); Check(a.BadMessages == 0 && b.BadMessages == 0, "nothing said was nonsense at sea, " + who);
        }
    }

    static void Garbage()
    {
        var a = new PipeLink(true); var b = new PipeLink(false); a.Other = b; b.Other = a; var h = new Player(a, 1) { Busy = false }; var g = new Player(b, 2) { Busy = false }; double now = 0;
        void Go(int n) { for (int i = 0; i < n; i++) { now += 1 / 60.0; h.Frame(now, 1 / 60f); g.Frame(now, 1 / 60f); } }
        Go(60); h.StartRun(1); Go(300); long was = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; i++) { now += 1 / 60.0; h.Frame(now, 1 / 60f); g.Frame(now, 1 / 60f); if (i % 20 == 0) { g.S.Claim(1); } if (i % 20 == 10) g.S.PutDown(1, Vector3.one, Quaternion.identity, Vector3.zero); if (i % 50 == 0) g.S.Say(new OneShot { Kind = 2 }); }
        long made = GC.GetAllocatedBytesForCurrentThread() - was; Check(made == 0, $"a run makes no garbage: {made} bytes in 1000 frames"); Check(g.S.FriendHere && h.S.FriendHere && h.Shots > 10, "and it really was running");
    }

    // ---------------------------------------------------------------- rubbish and malice

    /// Random bytes, and real messages with bits broken, into every reader. Nothing may throw, and whatever is accepted must be sane.
    static void Fuzz(int part, int count)
    {
        var rng = new System.Random(part * 31 + 1); var real = new List<byte[]>(); var p = new Pair(part + 40, Weather.All[1]); p.Net.Meddle = d => { if (real.Count < 4000) real.Add((byte[])d.Clone()); return true; }; p.For(3); p.Host.StartRun(1); p.For(20);
        var r = new Reader(); var w = new World(Player.Things, Player.Mates); long before = GC.GetAllocatedBytesForCurrentThread(); var buf = new byte[1400]; int taken = 0;
        for (int i = 0; i < count; i++)
        {
            int n; if (rng.Next(3) == 0) { n = rng.Next(0, 90); for (int k = 0; k < n; k++) buf[k] = (byte)rng.Next(256); } else { var d = real[rng.Next(real.Count)]; n = d.Length; Array.Copy(d, buf, n); int hits = rng.Next(1, 5); for (int k = 0; k < hits; k++) buf[rng.Next(n)] = (byte)rng.Next(256); if (rng.Next(4) == 0) n = rng.Next(n + 1); else if (rng.Next(6) == 0) n = Math.Min(1400, n + rng.Next(20)); }
            r.Begin(buf, n); var type = (Msg)r.Byte();
            switch (type)
            {
                case Msg.Captain: if (CaptainState.Read(r, Player.Things, out _, out _, out _, out _, out var c)) { taken++; if (!Pack.Sane(c.Pos) || !Pack.Sane(c.Vel) || c.Act > CaptainState.MostActs || c.Right > Player.Things) Check(false, "a mad captain got in"); } break;
                case Msg.Op: if (Op.Read(r, out _, out var o)) { taken++; if (o.Kind > OpKind.Finish || !Pack.Sane(o.Pos)) Check(false, "a mad op got in"); } break;
                case Msg.State: r.Byte(3); r.UInt(); int no = r.Byte(32); for (int k = 0; k < no; k++) r.UInt(); r.UInt(); r.Int(); w.Read(r); if (r.Done) { taken++; if (w.Stage > Stage.Sea || w.Fates[0] > Fate.Lost) Check(false, "a mad world got in"); foreach (var t in w.Things) if (t.Place > Place.Sunk || !Pack.Sane(t.Pos)) { Check(false, "a mad thing got in"); break; } } break;
                case Msg.Rest: r.Byte(); r.UInt(); w.ReadThings(r); break;
                case Msg.Pulse: if (Pulse.Read(r, out _)) taken++; break;
                case Msg.Shot: if (OneShot.Read(r, out _, out _, out _)) taken++; break;
                case Msg.Hello: Protocol.ReadHello(r, 1); break;
                case Msg.Refuse: Protocol.ReadFault(r); break;
            }
        }
        Interlocked.Add(ref _fuzzed, count); Check(taken > 100, "some broken ones still read, so the test bites"); long made = GC.GetAllocatedBytesForCurrentThread() - before; Check(made < 100000, $"reading rubbish makes no garbage: {made}");
    }

    /// The same into live sessions, from someone who means it: whole games must survive, or end cleanly with a reason.
    static void Hostile(int part, int games)
    {
        for (int g = 0; g < games; g++)
        {
            int seed = part * 1000 + g; var rng = new System.Random(seed); var p = new Pair(seed + 70000, Weather.All[1]); bool some = g % 2 == 0; int broke = 0;
            p.Net.Meddle = d => { if (rng.NextDouble() < (some ? 0.01 : 0.2)) { broke++; for (int k = rng.Next(1, 4); k > 0; k--) d[rng.Next(d.Length)] = (byte)rng.Next(256); } return true; };
            p.For(3); p.Host.StartRun(g); int sent = 0;
            p.For(20, () => { if (rng.Next(some ? 40 : 4) != 0) return; var d = new byte[rng.Next(1, 60)]; rng.NextBytes(d); d[0] = (byte)rng.Next(1, 19); sent++; if (rng.Next(2) == 0) p.Net.Host.Inject(d); else p.GuestEnd.Inject(d); });
            Interlocked.Add(ref _fuzzed, sent + broke); var w = p.Host.S.World; foreach (var t in w.Things) if (!Pack.Sane(t.Pos) || t.Place > Place.Sunk) { Check(false, "the host's world is spoiled"); break; }
            Check(Pack.Sane(p.Guest.S.Clock) && Pack.Sane((float)p.Guest.S.SharedTime), "clocks survive"); if (p.Guest.S.Friend(out var f)) Check(Pack.Sane(f.Pos) && Pack.Sane(f.Yaw), "the friend survives");
            if (!some) Check(p.Host.S.Phase != SessionPhase.Together || p.Guest.S.Phase != SessionPhase.Together, "someone talking nonsense is hung up on");
            // Clean line again: the host can always go on, and a new guest gets in and agrees.
            p.Net.Meddle = null; p.Quiet(false); if (p.Host.S.FriendHere) p.Guest.S.Leave(); p.For(10); if (p.Host.S.Phase == SessionPhase.Waiting) { p.Join(seed); p.Host.StartRun(3); p.For(5); Check(p.Settle() == null, "a new guest after the trouble agrees: " + p.Host.Mismatch(p.Guest)); } else Check(false, "the host is stuck: " + p.Host.S.Phase);
        }
    }
}
