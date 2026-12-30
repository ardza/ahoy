using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Ahoy.AtSea;
using UnityEngine;

static class Program
{
    static int checks, failed;
    static void Is(bool ok, string what) { checks++; if (!ok && ++failed <= 30) Console.WriteLine("FAILED: " + what); }
    static readonly Stopwatch clock = new Stopwatch();
    static void Finish(ChartDrawing d, IslandChart c) { clock.Restart(); while (!d.Work(c, clock, 1e9)) { } }
    static void Save(string dir, string name, ChartDrawing d) { var b = new byte[d.Pixels.Length * 3]; for (int i = 0; i < d.Pixels.Length; i++) { b[i * 3] = d.Pixels[i].r; b[i * 3 + 1] = d.Pixels[i].g; b[i * 3 + 2] = d.Pixels[i].b; } File.WriteAllBytes(Path.Combine(dir, name + ".rgb"), b); }
    static int Ink(ChartDrawing d) { int n = 0; foreach (var p in d.Pixels) if (p.r < 60) n++; return n; }

    static void Main(string[] a)
    {
        int runs = a.Length > 0 ? int.Parse(a[0]) : 4; string dir = a.Length > 1 ? a[1] : null; if (dir != null) Directory.CreateDirectory(dir); IslandShape.Bigger = true;
        for (uint seed = 1; seed <= runs; seed++) Island(seed, seed == 1 ? dir : null);
        Console.WriteLine($"{checks - failed} of {checks} checks passed"); Environment.Exit(failed == 0 ? 0 : 1);
    }

    static void Island(uint seed, string dir)
    {
        var plan = new LegPlan(seed); var s = plan.Shape; string at = "island " + seed; var eye = new ChartEye(s); clock.Restart(); eye.Work(clock, 1e9); double heights = clock.Elapsed.TotalMilliseconds;
        Is(eye.Places.Count(p => p.Kind == ChartMark.Spring) == 1 && eye.Places.Count(p => p.Kind == ChartMark.Hut) == 1 && eye.Places.Count(p => p.Kind == ChartMark.Camp) == 1 && eye.Places.Count(p => p.Kind == ChartMark.Wreck) == 1, at + ": its places: " + string.Join(" ", eye.Places.Select(p => p.Kind)));
        var c = new IslandChart(seed); var d = new ChartDrawing(s, eye, seed, seed % 2 == 0); clock.Restart(); Finish(d, c); double first = clock.Elapsed.TotalMilliseconds; int blank = Ink(d); Is(blank == 0, $"{at}: it starts empty, {blank}"); if (dir != null) Save(dir, "empty", d);
        Vector3 On(Vector3 p) => new Vector3(p.x, s.Height(p.x, p.z), p.z); var raft = s.Landing + new Vector2(2f, -2f);
        void Walk(IEnumerable<Vector3> way) { Vector3? last = null; foreach (var p in way) { if (last.HasValue) { var o = last.Value; float l = Chart2.Dist(new Vector2(o.x, o.z), new Vector2(p.x, p.z)); for (float t = 0; t < l; t += 2f) eye.Look(c, On(o + (p - o) * (t / l)), null, raft); } last = p; } }

        // From the landing along the first way into the jungle, and the one to the spring.
        eye.Look(c, On(new Vector3(s.Landing.x, 0, s.Landing.y + 3f)), null, raft); int few = c.Count; Is(few > 20 && few < 700, $"{at}: on the beach {few} squares"); Is(c.HasRaft && Chart2.Dist(c.Raft, raft) < 1f, at + ": the raft is on it");
        var ways = s.Paths.Where(p => !ReferenceEquals(p, s.Stream)).ToList(); Walk(ways[0].P); Walk(ways[2].P); Walk(ways[3].P); int half = c.Count; clock.Restart(); Finish(d, c); double more = clock.Elapsed.TotalMilliseconds; Is(half > few && half < 2600, $"{at}: half way {half}"); if (dir != null) Save(dir, "half", d);
        Is(eye.Places.Select((p, i) => p.Kind != ChartMark.Spring || c.Has(i)).All(x => x), at + ": the spring is on it"); Is(eye.Places.Select((p, i) => p.Kind != ChartMark.Wreck || !c.Has(i)).All(x => x), at + ": the wreck isn't yet");
        for (int i = 0; i < IslandChart.Wide * IslandChart.Wide; i++) if (!c.Seen(i)) { var m = IslandChart.Middle(i); bool near = false; for (int k = -3; k <= 3 && !near; k++) for (int j = -3; j <= 3; j++) near |= c.Seen(IslandChart.CellOf(m.x + j * IslandChart.Square, m.y + k * IslandChart.Square)); if (near) continue; int x = (int)((m.x + IslandChart.Half) * 3.75f), z = (int)((m.y + IslandChart.Half) * 3.75f); if (d.Pixels[z * ChartDrawing.Px + x].r < 60) { Is(false, at + ": something is drawn that nobody saw, at " + m); break; } }

        // High ground pays, and the glass more.
        var top = s.Spots.First(o => o.Kind == SpotKind.View).At; var hill = new IslandChart(seed); eye.Look(hill, On(top), null, null); var low = new IslandChart(seed); eye.Look(low, On(ways[1].P[ways[1].P.Length / 2]), null, null); int bare = hill.Count;
        for (float g = 0; g < 360; g += 12) eye.Look(hill, On(top), g, null); Is(bare > low.Count * 4, $"{at}: from the hilltop {bare}, among the trees {low.Count}"); Is(hill.Count > bare * 1.4f, $"{at}: with the glass {hill.Count}, without {bare}"); Is(hill.Found == 0, at + ": places aren't found from afar");
        if (dir != null) { var h = new ChartDrawing(s, eye, seed, false); Finish(h, hill); Save(dir, "hilltop", h); }

        // Under the ground nothing of it is to be seen.
        if (s.Under != null) { var u = new IslandChart(seed); var ch = s.Under.Chamber; ch.y = s.Under.Floor(ch.x, ch.z); eye.Look(u, ch, null, null); Is(u.Count == 0, $"{at}: in the cave {u.Count}"); }

        // Everything walked.
        foreach (var w in ways) Walk(w.P); foreach (var p in eye.Places) eye.Look(c, On(p.At), null, raft); for (float g = 0; g < 360; g += 12) eye.Look(c, On(top), g, raft);
        for (float g = 0; g < 360; g += 2) { var way = Chart2.Dir(g); float r = s.Extent; while (r > 5 && s.Height(way.x * r, way.y * r) < 0.4f) r -= 0.5f; eye.Look(c, On(new Vector3(way.x * r, 0, way.y * r)), null, raft); }
        Finish(d, c); int land = 0, seen = 0; for (int i = 0; i < IslandChart.Wide * IslandChart.Wide; i++) { var m = IslandChart.Middle(i); if (s.Height(m.x, m.y) < 0.3f) continue; land++; if (c.Seen(i)) seen++; }
        Is(seen > land * 0.93f, $"{at}: all round it {seen} of {land} squares of land"); Is(c.Found == (1 << eye.Places.Count) - 1, at + ": every place"); if (dir != null) Save(dir, "full", d);
        if (dir != null) { var b = new ChartDrawing(s, eye, seed, true); Finish(b, c); Save(dir, "bark", b); }

        // The raft is moved: the old mark goes, and what it covered comes back.
        var fresh = new ChartDrawing(s, eye, seed, seed % 2 == 0); c.SetRaft(new Vector2(-raft.x, -raft.y)); Finish(d, c); Finish(fresh, c); int off = 0; for (int i = 0; i < d.Pixels.Length; i++) if (Math.Abs(d.Pixels[i].r - fresh.Pixels[i].r) > 60) off++; Is(off < 1500, $"{at}: drawn bit by bit or at once it is the same, {off} spots differ");
        // Over the wire: eight squares at a time.
        var there = new IslandChart(seed); for (int i = 0; i < IslandChart.Bytes; i++) there.Add(i, c[i]); there.Marks(c.Found, c.RaftX, c.RaftZ); Is(there.Count == c.Count && there.HasRaft && there.Found == c.Found, at + ": the same at the other end");
        int turn = there.Turn; for (int i = 0; i < IslandChart.Bytes; i++) there.Add(i, c[i]); there.Marks(c.Found, c.RaftX, c.RaftZ); Is(there.Turn == turn, at + ": told twice changes nothing");
        clock.Restart(); for (int i = 0; i < 50; i++) eye.Look(new IslandChart(seed), On(top), 0, null); double look = clock.Elapsed.TotalMilliseconds / 50; if (seed == 1) Console.WriteLine($"heights {heights:0} ms, sheet and strokes {first:0} ms, half of it {more:0} ms, one look from the top {look:0.00} ms; beach {few}, half {half}, hill {bare}, glass {hill.Count}, all {c.Count}");
    }
}
