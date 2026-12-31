using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Ahoy;
using Ahoy.AtSea;
using UnityEngine;

/// Oda ashore, over many islands: she never sticks, never goes through anything solid or into deep water, her feet keep step with the ground, and
/// the raft never leaves without her, whenever they push off.
static partial class Program
{
    static int checks, wrong;
    static void Check(bool ok, string what) { checks++; if (!ok && ++wrong <= 30) Console.WriteLine("WRONG " + what); }

    /// A captain who has things to do.
    sealed class Bot
    {
        public ShoreWalker Feet; public Vector2 Goal; public int Has = -1; public float Rest, Yaw, Hurry = 1f; public bool Aboard, There = true;
    }

    static readonly List<double> come = new(), boarded = new(), tick = new(), ready = new(), slice = new(), search = new(), errand = new(); static int handed, laidDown, tookBack, noWay; static double carrying, laden, walked; static int gaveUp, swims, times, alone, stayed; static long garbage;

    static int Main(string[] a)
    {
        IslandShape.Caves = a.Length > 0 && a[^1] == "caves"; if (IslandShape.Caves) a[^1] = "bigger";
        if (a.Length > 0 && a[^1] == "bigger") { IslandShape.Bigger = true; a = a[..^1]; } // the first leg goes to the bigger island
        if (a.Length > 0 && a[0] == "crabs") return Crabs(a.Length > 1 ? int.Parse(a[1]) : 40, a.Length > 2 ? int.Parse(a[2]) : 0);
        int n = a.Length > 0 ? int.Parse(a[0]) : 300, from = a.Length > 1 ? int.Parse(a[1]) : 0; var clock = Stopwatch.StartNew();
        for (int s = from + 1; s <= from + n; s++) Island((uint)s); for (int s = from + 1; s <= from + Math.Min(n, 12); s++) NoRoad((uint)s);
        come.Sort(); boarded.Sort(); tick.Sort(); ready.Sort(); slice.Sort();
        Console.WriteLine($"{n} islands, {walked / 60:0} minutes ashore. Aboard all along on {stayed}.");
        Console.WriteLine($"gave up openly {gaveUp} times");
        errand.Sort(); if (errand.Count > 0) Console.WriteLine($"handed {handed} things: {laidDown} put aboard, {tookBack} had back; from the last one handed to the first put down {errand[errand.Count / 2]:0.0} s at the middle, {errand[(int)(errand.Count * 0.95)]:0.0} at the 95th, {errand[^1]:0.0} at most; no way to the raft {noWay} times");
        Console.WriteLine($"from grab to her hands on it: {come[come.Count / 2]:0.0} s at the middle, {come[(int)(come.Count * 0.95)]:0.0} at the 95th, {come[^1]:0.0} at most, {come.Count} times, not at all {alone} times. Hands on {100 * carrying / laden:0} % of the way");
        Console.WriteLine($"from push off to her seat: {boarded[boarded.Count / 2]:0.0} s, {boarded[(int)(boarded.Count * 0.95)]:0.0} at the 95th, {boarded[^1]:0.0} at most, {boarded.Count} times; {swims} of them swimming");
        Console.WriteLine($"thinking: {tick[tick.Count / 2] * 1000:0.0} us at the middle, {tick[(int)(tick.Count * 0.999)]:0.00} ms at the 99.9th, {tick[^1]:0.00} at most; ground {ready[ready.Count / 2]:0} ms in all, a step {slice[^1]:0.0} at most; garbage {garbage} bytes"); search.Sort(); Console.WriteLine($"one search for a way: {search[search.Count / 2]:0.00} ms at the middle, {search[^1]:0.00} at most");
        Console.WriteLine($"ashore: {checks} checks, {wrong} wrong, {clock.Elapsed.TotalSeconds:0} s"); return wrong > 0 ? 1 : 0;
    }

    /// No way to the raft with something in her arms: she keeps it, says so, and brings it as soon as there is one.
    static void NoRoad(uint seed)
    {
        var plan = new LegPlan(seed); var crew = new ShoreCrew(plan, new LegShore(plan, null).Finish(), new Vector3?[] { null, new Vector3(-1.0f, 0f, -0.69f), null }); var sw = new Stopwatch(); while (!crew.Ready) crew.Work(sw, 5.0);
        var isl = plan.Island; var sh = plan.Shape; var her = (OdaAshore)crew.Minds[1]; var s = LegState.New(); s.Seed = seed; var at = sh.Landing + new Vector2(0f, -14f); while (plan.Under(isl.ToChart(at), isl.Facing) < -0.12f) at.y += 0.05f; s.At = isl.ToChart(at); s.Heading = isl.Facing; s.Aground = true;
        void For(float t, Action each = null) { for (float x = 0f; x < t; x += 0.02f) { crew.Scene.Captains[0] = new ShoreCaptain { Here = true, At = her.At + new Vector2(1.2f, 0f) }; crew.Tick(s, false, 0.02f); each?.Invoke(); } }
        For(8f); if (her.Seated) { Check(false, seed + ": never off the raft"); return; } int shrugs = 0, put = 0; bool up = false; her.Give(7, false, 0);
        s.At = isl.ToChart(at + new Vector2(0f, -45f)); For(40f, () => { put += her.Puts() >= 0 ? 1 : 0; if (her.Phase == AshorePhase.GivingUp && !up) shrugs++; up = her.Phase == AshorePhase.GivingUp; });
        Check(put == 0 && her.Arms.Count == 1 && her.Arms[0] == 7, $"{seed}: keeps it, {put} {her.Arms.Count}"); Check(shrugs > 0, $"{seed}: and says so, {her.Phase} {her.At}"); noWay += shrugs;
        s.At = isl.ToChart(at); For(40f, () => put += her.Puts() == 7 ? 1 : 0); Check(put == 1 && her.Arms.Count == 0, $"{seed}: aboard after all, {put} {her.Phase} {her.At}");
    }

    static void Island(uint seed)
    {
        var r = new System.Random((int)seed * 7919); float R(float lo, float hi) => lo + (hi - lo) * (float)r.NextDouble();
        var plan = new LegPlan(seed); var shore = new LegShore(plan, null).Finish(); var crew = new ShoreCrew(plan, shore, new Vector3?[] { null, new Vector3(-1.0f, 0f, -0.69f), null }); var sw = new Stopwatch(); double all = 0;
        while (!crew.Ready) { sw.Restart(); crew.Work(sw, 0.0); double t = sw.Elapsed.TotalMilliseconds; all += t; slice.Add(t); } ready.Add(all);
        var g = crew.Scene.Ground; var sh = plan.Shape; var isl = plan.Island; var oda = crew.Minds[1]; var c = crew.Scene.Captains;

        // Aground somewhere about the landing, at any angle.
        var s = LegState.New(); s.Seed = seed; float heading = isl.Facing + R(-60f, 60f); var land = new Vector2(sh.Landing.x + R(-4f, 4f), sh.Landing.y); var at = land + new Vector2(0f, -14f);
        while (plan.Under(isl.ToChart(at), heading) < -0.12f) at.y += 0.05f; s.At = isl.ToChart(at); s.Heading = heading; s.Aground = true;

        var walkable = new List<Vector2>(); for (int z = -60; z <= 60; z++) for (int x = -60; x <= 60; x++) if (shore.Reached(x, z) && sh.Height(x, z) > 0.3f) walkable.Add(new Vector2(x, z));
        if (seed % 10 == 1) // how long one search takes, at best of five: this PC may be busy
        {
            var way = new Vector2[1024]; for (int i = 0; i < 40; i++) { var p0 = walkable[r.Next(walkable.Count)]; var p1 = walkable[r.Next(walkable.Count)]; double best = 1e9; for (int k = 0; k < 5; k++) { sw.Restart(); g.Way(p0, p1, way); best = Math.Min(best, sw.Elapsed.TotalMilliseconds); } search.Add(best); }
        }
        Vector2 Any() => walkable[r.Next(walkable.Count)];
        var things = new List<Vector2> { Any(), Any() }; var held = new bool[2]; int captains = r.Next(3) == 0 ? 1 : 2; var bots = new Bot[2];
        for (int i = 0; i < 2; i++) { bots[i] = new Bot { Feet = new ShoreWalker(g), There = i < captains }; bots[i].Feet.Put(land + new Vector2(i * 1.5f, 5f), 0f); bots[i].Goal = Any(); }
        float leave = R(4f, 110f), time = 0f, grabbed = -1f, called = -1f, stuck = 0f, away = 0f; int grabber = -1; bool off = false, was = false, everOff = false; var last = oda.At; var phase = oda.Phase; int pusher = r.Next(captains);
        var hr = new System.Random((int)seed * 31 + 7); int next = 0, gone = 0; float gaveAt = -1f, hot = 0f; var her = (OdaAshore)oda; var mates = new LegMate[3]; float drift = 0f, skew = 0f, idle = 0f;

        while (time < 200f) // the last push off after two minutes and more, and she may have to swim after the raft
        {
            float dt = R(1f / 120f, 1f / 30f); time += dt; walked += dt;
            // ---- the captains
            crew.Scene.Heavy.Clear(); for (int i = 0; i < things.Count; i++) if (!held[i]) crew.Scene.Heavy.Add(things[i]);
            for (int i = 0; i < 2; i++)
            {
                var b = bots[i]; if (!b.There) { c[i] = default; continue; }
                bool helped = b.Has >= 0 && oda.Phase == AshorePhase.Carrying && oda.With == i + 1; float top = b.Has < 0 ? R(5f, 6.5f) : helped ? 4.1f : 2.5f;
                if (b.Rest > 0f) b.Rest -= dt;
                else if (time > leave && i == pusher && !b.Aboard)
                { if (b.Has >= 0) { held[b.Has] = false; b.Has = -1; } if (b.Feet.Walk(g.RaftSide(b.Feet.At), 1.3f, 6f, dt) || r.Next(400) == 0) { b.Aboard = true; b.Feet.Put(g.OnRaft(0.4f, 0f), 0f); crew.Wait(i); called = time; everOff |= !oda.Seated; if (oda.Seated) off = true; } }
                else if (!b.Aboard && b.Feet.Walk(b.Goal, 0.5f, top, dt))
                {
                    b.Rest = R(0f, 4f);
                    if (b.Has >= 0) { things[b.Has] = b.Feet.At + Chart2.Dir(b.Yaw) * 0.8f; held[b.Has] = false; if (grabber == i) { if (grabbed >= 0f) alone++; grabbed = -1f; } b.Has = -1; b.Goal = Any(); }
                    else
                    {
                        int near = -1; for (int k = 0; k < 2; k++) if (!held[k] && Chart2.Dist(things[k], b.Feet.At) < 1.5f) near = k;
                        if (near >= 0) { b.Has = near; held[near] = true; b.Goal = Any(); if (r.Next(3) == 0) { b.Rest = R(12f, 30f); b.Yaw = R(0f, 360f); } if (oda.With == 0 && !oda.Seated && time < leave) { grabbed = time; grabber = i; } }
                        else b.Goal = r.Next(2) == 0 && !held[i] ? things[i] : Any();
                    }
                }
                // She turns as the captain in the game does, more slowly with a load, and slower yet when it has another end to it.
                float want = b.Feet.Speed > 0.2f ? b.Feet.Heading : b.Yaw, turn = Chart2.Turn(b.Yaw, want), give = turn * (1f - MathF.Exp(-(b.Has >= 0 ? 6.5f : 14f) * dt)); if (helped) give = Mathf.Clamp(give, -160f * dt, 160f * dt); b.Yaw += give;
                c[i] = new ShoreCaptain { Here = true, Aboard = b.Aboard, At = b.Feet.At, Heading = b.Yaw, Laden = b.Has >= 0, Reach = 1.37f };
                if (b.Has >= 0 && b.Feet.Speed > 1f) { laden += dt; if (helped) carrying += dt; }
            }
            // ---- handing her things, as many as she takes, and having one back now and then
            hot -= dt; for (int i = 0; i < 2 && hot <= 0f; i++)
            {
                var b = bots[i]; if (!b.There || b.Aboard || b.Has >= 0 || Chart2.Dist(b.Feet.At, oda.At) > 7.5f) continue; hot = 0.3f + (float)hr.NextDouble();
                bool big = hr.Next(4) == 0; int had = her.Arms.Count; if (her.Accepts(big) && hr.Next(3) > 0) { Check(had < 3 && !(big && had > 0), seed + ": too much for her"); her.Give(next++, big, i); handed++; gaveAt = time; }
                else if (had > 0 && hr.Next(12) == 0 && oda.Phase != AshorePhase.Boarding) { Check(her.TakeBack(her.Arms[^1]), seed + ": had back"); gone++; tookBack++; if (her.Arms.Count == 0) gaveAt = -1f; }
            }
            // ---- the raft
            if (off || crew.Scene.Gone) { drift = Mathf.Min(1.4f, drift + dt); var away_ = (s.At - isl.At).normalized; s.At += away_ * drift * dt; s.Aground = plan.Under(s.At, s.Heading) > -0.12f; }
            foreach (var b in bots) if (b.Aboard) b.Feet.Put(g.OnRaft(0.4f, 0f), 0f);

            long g0 = GC.GetAllocatedBytesForCurrentThread(); sw.Restart(); crew.Tick(s, false, dt); crew.Tell(mates); double ms = sw.Elapsed.TotalMilliseconds; long g1 = GC.GetAllocatedBytesForCurrentThread() - g0; if (time > 0.2f) { garbage += g1; tick.Add(ms); }
            for (int n = her.Puts(); n >= 0; n = her.Puts()) { gone++; laidDown++; Check(crew.Scene.Gone || oda.Seated || g.RaftGap(oda.At) < 1.2f, seed + $": put down {g.RaftGap(oda.At):0.0} m from the raft"); if (gaveAt >= 0f && called < 0f) errand.Add(time - gaveAt); gaveAt = -1f; }
            Check(next == gone + her.Arms.Count, $"{seed} at {time:0.0}: lost or doubled, {next} handed, {gone} gone, {her.Arms.Count} in her arms"); Check(!oda.Seated || her.Arms.Count == 0, seed + ": sits with full arms"); Check(oda.Seated || mates[1].Arms <= her.Arms.Count + 1, seed + ": told wrongly what she has");
            while (crew.Push(out int who)) { off = true; Check(who == pusher, seed + ": the wrong one pushed off"); if (called >= 0f && everOff) { if (oda.Seated) boarded.Add(time - called); } }

            // ---- what must always be so
            string here = $"{seed} at {time:0.0} {oda.Phase} {oda.At}"; var p = oda.At; var ph = oda.Phase; if (ph != phase) times++;
            Check(!float.IsNaN(p.x + p.y + oda.Heading), here + ": nowhere");
            Check(crew.Hold == (!oda.Seated && !crew.Scene.Gone), here + ": the raft could go");
            Check(!(off && !crew.Scene.Gone) || oda.Seated, here + ": left behind");
            if (ph is AshorePhase.Standing or AshorePhase.Mending or AshorePhase.Going or AshorePhase.Carrying or AshorePhase.GivingUp)
            {
                Check(g.Clear(p, 0.3f), here + ": inside something solid"); Check(g.Height(p) > ShoreGround.Deepest - 0.1f, here + $": in deep water, {g.Height(p):0.00}");
                Check(crew.Scene.Gone || g.RaftGap(p) > 0.33f, here + $": in the raft, {g.RaftGap(p):0.00}");
                Check(shore.Reached(p.x, p.y) || Near(shore, p), here + ": where nobody can walk");
                float moved = Chart2.Dist(p, last); if (ph == phase && (int)ph != 1) { Check(moved <= (ph == AshorePhase.Carrying ? 7.6f : 5.25f) * dt + 1e-3f, here + $": {moved / dt:0.0} m/s"); Check(Mathf.Abs(moved / dt - oda.Speed) < 0.15f, here + $": slides, {moved / dt:0.00} at {oda.Speed:0.00}");
                    if (ph == AshorePhase.Going && moved / dt > 1.5f) { skew = Mathf.Abs(Chart2.Turn(oda.Heading, Chart2.Heading(p - last))) > 60f ? skew + dt : 0f; Check(skew < 0.15f, here + ": walks sideways"); } if (ph is AshorePhase.Standing or AshorePhase.Mending or AshorePhase.GivingUp) Check(moved < 0.02f, here + ": drifts while standing"); }
                stuck = ph == AshorePhase.Going && moved / dt < 0.1f ? stuck + dt : 0f; Check(stuck < 2.5f || stuck > 2.6f, here + $": stuck, with {oda.With} c0 {c[0].At} {c[0].Laden} c1 {c[1].At} {c[1].Laden} leaving {crew.Scene.Leaving} heavy {string.Join(" ", crew.Scene.Heavy)}");
            }
            if (ph == AshorePhase.Carrying) { var k = c[oda.With - 1]; Check(k.Laden && !k.Aboard, here + ": carries nothing"); var end = k.At + Chart2.Dir(k.Heading) * k.Reach; Check(Chart2.Dist(end, p) < 1.4f, here + ": not at her end of it"); if (grabbed >= 0f && oda.With == grabber + 1) { come.Add(time - grabbed); grabbed = -1f; } }
            if (ph == AshorePhase.GivingUp && phase != ph) if (her.Arms.Count > 0) { noWay++; Console.WriteLine($"no way for her: {here}, raft {g.RaftGap(p):0.0} m off"); } else gaveUp++;
            // Somebody stands there with it: she never just stands about beside them for long.
            idle = ph == AshorePhase.Standing && oda.With > 0 && bots[oda.With - 1].Rest > 0f && bots[oda.With - 1].Has >= 0 ? idle + dt : 0f; Check(idle < OdaAshore.Patience + 1.5f, here + $": stands about for {idle:0.0} s");
            if (ph == AshorePhase.Swimming && phase != ph) swims++;
            var there = isl.ToLocal(mates[1].At); Check(ph == AshorePhase.Seated ? mates[1].Phase == ph : Chart2.Dist(there, p) < 0.01f, here + ": told wrongly");
            was |= ph != AshorePhase.Seated; last = p; phase = ph; if (off) { away += dt; if (oda.Seated && away > 6f) break; }
        }
        Check(oda.Forced == 0, seed + ": put into her seat"); Check(off && oda.Seated, seed + ": never left with her"); if (!was) stayed++; Check(was || leave < 5f, seed + ": never got off");
    }

    static bool Near(LegShore s, Vector2 p) { for (int i = 0; i < 4; i++) if (s.Reached(MathF.Floor(p.x) + (i & 1), MathF.Floor(p.y) + (i >> 1))) return true; return false; }
}
