using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Ahoy;
using Ahoy.AtSea;
using UnityEngine;

/// What washes up on the first island: always there, always to be walked to, one of it out of sight, and the same again from the same seed.
static class ShoreFinds
{
    public static int Run(int seeds, int from)
    {
        int checks = 0, wrong = 0; void Check(bool ok, string what) { checks++; if (!ok && ++wrong <= 25) Console.WriteLine("WRONG " + what); }
        var count = new List<int>(); var ms = new List<double>(); var longest = new List<double>(); var frames = new List<int>(); var far = new List<float>(); int unseen = 0, hill = 0; float ground = 1f;
        for (uint s = (uint)from + 1; s <= from + seeds; s++)
        {
            var r = new System.Random((int)s); var all = ItemCatalog.All.Select(d => d.Id).OrderBy(x => r.Next()).ToList(); int took = r.Next(3, 22); var haul = all.Take(took).ToList(); var left = all.Skip(took).ToList();
            var g = Leg.Lead(s, haul, left, new[] { "pip" }, LegMore.WashedUp); int slices = 0; double worst = 0, all_ = 0; var clock = new Stopwatch(); while (!g.Shore.Ready) { clock.Restart(); g.Shore.Work(clock, 1.0); double took_ = clock.Elapsed.TotalMilliseconds; worst = Math.Max(worst, took_); all_ += took_; slices++; } ms.Add(all_); if (s > from + 5) longest.Add(worst); frames.Add(slices);
            var got = g.Shore.Washed; var sh = g.Plan.Shape; count.Add(got.Count); int open = left.Count(i => i != "bell") - 1;
            Check(got.Count >= Math.Min(LegShore.Fewest, open) && got.Count <= LegShore.Most, $"{s}: {got.Count} things of {open}"); Check(got.Select(a => a.Number).Distinct().Count() == got.Count, s + ": the same thing twice");
            foreach (var a in got)
            {
                string at = $"{s}: {ItemCatalog.All[a.Number].Id} at {a.At}"; Check(left.Contains(ItemCatalog.All[a.Number].Id) && ItemCatalog.All[a.Number].Id != "bell", at + " wasn't left behind");
                for (int i = 0; i < g.State.PieceCount; i++) Check(g.State.Pieces[i].Kind != LegPlan.FirstItem + a.Number, at + " is afloat too");
                Check(g.Shore.Reached(a.At.x, a.At.z), at + " can't be walked to"); Check(a.At.y > 0.65f && sh.Slope(a.At.x, a.At.z) < 15f, $"{at} lies on a slope of {sh.Slope(a.At.x, a.At.z):0} or in the water"); Check(Mathf.Abs(sh.Height(a.At.x, a.At.z) - a.At.y) < 0.01f, at + " isn't on the ground");
                foreach (var o in got) if (o.Number != a.Number) Check(Chart2.Dist(new Vector2(o.At.x, o.At.z), new Vector2(a.At.x, a.At.z)) > 7.9f, at + " close to another");
                if (a.At.y > 3f) hill++; if (a.Hidden && !g.Shore.Sees(sh.Landing, new Vector2(a.At.x, a.At.z))) unseen++; far.Add(Chart2.Dist(sh.Landing, new Vector2(a.At.x, a.At.z)));
                // Wherever it falls in the sea, there is a beach to lay it on, away from the raft.
                var raft = new Vector2(sh.Landing.x, sh.Landing.y); var b = g.Shore.BeachBy(new Vector2(a.At.x * 2f, a.At.z * 2f), raft); Check(g.Shore.Reached(b.x, b.y) && sh.Height(b.x, b.y) > 0.6f && Chart2.Dist(b, raft) > 3f, at + ": nowhere to lay it ashore, " + b);
            }
            if (got.Count >= 5) { Check(got.Any(a => a.Hidden), s + ": none takes finding"); Check(got.Any(a => Chart2.Dist(sh.Landing, new Vector2(a.At.x, a.At.z)) < 16f), s + ": nothing close to where they land"); }
            var again = Leg.Lead(s, haul, left, new[] { "pip" }, LegMore.WashedUp).Shore.Finish().Washed; Check(again.Count == got.Count && again.Zip(got, (x, y) => x.Number == y.Number && (x.At - y.At).magnitude < 1e-4f).All(x => x), s + ": not the same again");
            foreach (var p in g.Plan.Spots) { var q = sh.Spots[p]; bool any = false; for (int d = 0; d < 8 && !any; d++) any = g.Shore.Reached(q.At.x + 1.2f * MathF.Sin(d * 0.785f), q.At.z + 1.2f * MathF.Cos(d * 0.785f)); Check(any, $"{s}: {q.Kind} can't be walked to"); }
            // What goes aboard counts in the voyage, and what comes off doesn't.
            var one = ItemCatalog.All[got[0].Number]; float ride = g.Voyage.Ride; g.Voyage.Stow(one.Id); g.Voyage.Stow(one.Id); Check(g.Voyage.Has(one.Id) && (one.Load == 0 || g.Voyage.Ride > ride), s + ": aboard, but not in the voyage"); g.Voyage.Unstow(one.Id); Check(!g.Voyage.Has(one.Id) && Mathf.Abs(g.Voyage.Ride - ride) < 1e-4f, s + ": off again, but still in the voyage");
        }
        ms.Sort(); far.Sort(); Console.WriteLine($"washed up: {count.Average():0.0} things ({count.Min()}-{count.Max()}), {hill} of {far.Count} on the hill, the tucked away one out of sight of the landing on {unseen} of {seeds}, {far[far.Count / 2]:0} m off at the middle, {far[^1]:0} at most; working it out {ms[ms.Count / 2]:0.0} ms over {frames.Average():0} frames, {frames.Max()} at most; the longest single frame {longest.OrderBy(x => x).ElementAt(longest.Count / 2):0.0} ms at the middle, {longest.Max():0.0} at most");
        Console.WriteLine($"finds: {checks} checks, {wrong} wrong"); return wrong;
    }
}
/// "One up, one down": what can be told from the hilltop, and what from the meadow.
static class CairnTests
{
    public static int Run(int seeds, int from)
    {
        int checks = 0, wrong = 0; void Check(bool ok, string what) { checks++; if (!ok && ++wrong <= 25) Console.WriteLine("WRONG " + what); }
        var ms = new List<double>(); var stones = new List<int>(); var grass = new List<int>(); var seen = new List<float>(); var ground = new List<float>(); var told = new List<float>(); var gap = new List<float>(); var least = new List<int>(); var slice = new List<double>(); var picks = new float[8]; int rowsElse = 0; var besideRight = new List<float>(); var besideOthers = new List<float>();
        for (uint s = (uint)from + 1; s <= from + seeds; s++)
        {
            var g = new LegPlan(s); var sh = g.Shape; var c = new LegCairns(g); var clock = new Stopwatch(); double sum_ = 0, one = 0; while (!c.Ready) { clock.Restart(); c.Work(clock, 1.0); sum_ += clock.Elapsed.TotalMilliseconds; one = Math.Max(one, clock.Elapsed.TotalMilliseconds); } ms.Add(sum_); if (s > from + 3) slice.Add(one); stones.Add(c.Stones.Count); grass.Add(c.Grass.Count);
            var shore = new LegShore(g, null).Finish(); Vector2 F(Vector3 v) => new Vector2(v.x, v.z); var right = F(c.Cairns[c.Right].At);
            Check(c.Stones.Count < 60, s + ": too many stones");
            for (int i = 0; i < c.Cairns.Length; i++)
            {
                var p = F(c.Cairns[i].At); Check(sh.Slope(p.x, p.y) < 15.1f && sh.Height(p.x, p.y) > 1.6f, $"{s}: cairn {i} on a slope or on the beach"); float near = 99f; for (int k = 0; k < i; k++) near = Mathf.Min(near, Chart2.Dist(p, F(c.Cairns[k].At))); if (i > 0) { gap.Add(near); Check(near > 2.4f, $"{s}: cairns {near:0.0} m apart"); }
                bool any = false; for (int d = 0; d < 8 && !any; d++) any = shore.Reached(p.x + MathF.Sin(d * 0.785f), p.y + MathF.Cos(d * 0.785f)); Check(any, $"{s}: cairn {i} can't be walked to");
                // Standing beside any of them there is no more to see than beside another.
                foreach (var t in c.Stones) Check(Chart2.Dist(F(t.At), p) > 1.7f, $"{s}: a stone right beside cairn {i}");
            }
            // The three lines cross at the right one, far apart in direction, and no other cairn has more than one of them.
            var n = new int[LegCairns.Lines]; for (int i = 0; i < c.Stones.Count; i++) if (c.LineOf[i] >= 0) { n[c.LineOf[i]]++; Check(Off(F(c.Stones[i].At), right, c.Runs[c.LineOf[i]]) < 0.02f, s + ": a stone out of line"); } least.Add(n.Min()); Check(n.Min() >= 4, $"{s}: a line of only {n.Min()} stones");
            for (int a = 0; a < 3; a++) for (int b = 0; b < a; b++) { float d = Mathf.Abs(Chart2.Turn(c.Runs[a] * 2f, c.Runs[b] * 2f)) * 0.5f; Check(d > 38f, $"{s}: two lines only {d:0} degrees apart"); }
            for (int i = 0; i < c.Cairns.Length; i++) if (i != c.Right) { int on = 0; for (int l = 0; l < 3; l++) if (Off(F(c.Cairns[i].At), right, c.Runs[l]) < 0.5f) on++; Check(on <= 1, $"{s}: cairn {i} lies on {on} lines too"); }
            // From the hill, a step either way.
            var v = sh.Spots.First(q => q.Kind == SpotKind.View).At; float all = 0f; var up = new int[3];
            for (int i = 0; i < c.Stones.Count; i++) { bool sees = false; foreach (var o in new[] { Vector3.zero, new Vector3(1f, 0f, 0f), new Vector3(-1f, 0f, 0f), new Vector3(0f, 0f, -1f) }) { var e = v + o; e.y = sh.Height(e.x, e.z) + LegCairns.Eye; sees |= c.Sees(e, c.Stones[i].At); } if (sees) { if (c.LineOf[i] >= 0) up[c.LineOf[i]]++; all++; } }
            seen.Add(all / c.Stones.Count); for (int l = 0; l < 3; l++) Check(up[l] >= 4, $"{s}: only {up[l]} of the {n[l]} stones of line {l} show from the hill");
            // In the meadow: how much of it can be made out from any one place, and whether two lines ever show at once, which would point at the cairn.
            int stood = 0, tells = 0; float part = 0f;
            for (float x = -10f; x <= 10f; x += 1f) for (float z = -6f; z <= 6f; z += 1f)
                {
                    var e = new Vector3((IslandShape.Meadow.x + x) * sh.Side, 0f, IslandShape.Meadow.y + z); if (sh.Slope(e.x, e.z) > 15f) continue; e.y = sh.Height(e.x, e.z) + LegCairns.Eye; var k = new int[3]; int sum = 0;
                    for (int i = 0; i < c.Stones.Count; i++) if (c.Sees(e, c.Stones[i].At)) { if (c.LineOf[i] >= 0) k[c.LineOf[i]]++; sum++; }
                    stood++; part += (float)sum / c.Stones.Count; if (k.Count(q => q >= 3) >= 2) tells++;
                }
            ground.Add(part / stood); told.Add((float)tells / stood);
            // Beside each cairn, all the way round it: how many of the lines can be made out, two stones or more.
            var marks = new float[12][]; float rightHas = 0f, othersHave = 0f; for (int i = 0; i < c.Cairns.Length; i++) { float have = 0f; for (int d = 0; d < 8; d++) { var e = c.Cairns[i].At + new Vector3(MathF.Sin(d * 0.785f), 0f, MathF.Cos(d * 0.785f)); e.y = sh.Height(e.x, e.z) + LegCairns.Eye; var k = new int[3]; for (int q = 0; q < c.Stones.Count; q++) if (c.LineOf[q] >= 0 && c.Sees(e, c.Stones[q].At)) k[c.LineOf[q]]++; have += k.Count(q => q >= 2) / 8f; } if (i == c.Right) rightHas = have; else othersHave += have / 11f;
                // What somebody going round them could compare: how many stones show from beside it, how near the nearest is, how many lie about it.
                int show = 0, about = 0; float nearest = 99f; for (int q = 0; q < c.Stones.Count; q++) { float far = Chart2.Dist(F(c.Stones[q].At), F(c.Cairns[i].At)); nearest = Mathf.Min(nearest, far); if (far < 5f) about++; bool any = false; for (int d = 0; d < 8 && !any; d++) { var e = c.Cairns[i].At + new Vector3(MathF.Sin(d * 0.785f), 0f, MathF.Cos(d * 0.785f)); e.y = sh.Height(e.x, e.z) + LegCairns.Eye; any = c.Sees(e, c.Stones[q].At); } if (any) show++; }
                float edge = Mathf.Min(IslandShape.MeadowHalf.x - Mathf.Abs(c.Cairns[i].At.x * sh.Side - IslandShape.Meadow.x), IslandShape.MeadowHalf.y - Mathf.Abs(c.Cairns[i].At.z - IslandShape.Meadow.y));
                marks[i] = new[] { show, nearest, about, edge }; }
            // Each of those, most and least, as a way of picking one: how often it would pick the right one, ties shared.
            for (int m = 0; m < 4; m++) for (int w = 0; w < 2; w++) { float best = marks.Max(q => w == 0 ? q[m] : -q[m]); int ties = marks.Count(q => (w == 0 ? q[m] : -q[m]) >= best - 0.001f); if ((w == 0 ? 1 : -1) * marks[c.Right][m] >= best - 0.001f) picks[m * 2 + w] += 1f / ties; }
            // From the hill, odd stones and all: no other cairn has two straight rows of four pointing at it.
            for (int i = 0; i < c.Cairns.Length; i++) { int rows = 0; float last = -99f; for (float w = 0f; w < 180f; w += 1f) { int on = c.Stones.Count(q => Off(F(q.At), F(c.Cairns[i].At), w) < 0.2f); if (on >= 5 && w - last > 20f) { rows++; last = w; } } if (i == c.Right) Check(rows >= 3, $"{s}: only {rows} rows through the right one"); else { if (rows > 0) rowsElse++; Check(rows < 2, $"{s}: {rows} rows through cairn {i} too"); } }
            besideRight.Add(rightHas); besideOthers.Add(othersHave);
            var again = new LegCairns(new LegPlan(s)).Finish(); Check(again.Right == c.Right && again.Stones.Count == c.Stones.Count && again.Grass.Count == c.Grass.Count, s + ": not the same again");
        }
        ms.Sort(); seen.Sort(); ground.Sort(); told.Sort(); gap.Sort();
        Console.WriteLine($"cairns: {stones.Average():0} stones ({stones.Min()}-{stones.Max()}), shortest line {least.Min()} stones, {grass.Average():0} tufts ({grass.Max()} at most), cairns at least {gap[0]:0.0} m apart; {ms[ms.Count / 2]:0.0} ms, {ms[^1]:0.0} at most, the longest frame {slice.OrderBy(q => q).ElementAt(slice.Count / 2):0.0} at the middle");
        Console.WriteLine($"cairns: from the hill {seen[seen.Count / 2]:0%} of the stones show ({seen[0]:0%} at least); from a place in the meadow {ground[ground.Count / 2]:0%} ({ground[^1]:0%} at most), and two lines at once from {told[told.Count / 2]:0%} of places ({told[^1]:0%} at most)");
        Console.WriteLine($"cairns: beside the right one {besideRight.Average():0.00} of the 3 lines can be made out, beside another {besideOthers.Average():0.00}");
        var rule = new[] { "most stones showing", "fewest showing", "furthest from a stone", "nearest to one", "most about it", "fewest about it", "furthest in", "furthest out" };
        for (int m = 0; m < 8; m++) Check(picks[m] / seeds < 0.25f, $"picking the one with the {rule[m]} is right {picks[m] / seeds:0%} of the time");
        Console.WriteLine("cairns: guessing from the ground is right (chance 8%): " + string.Join(", ", rule.Select((q, m) => $"{q} {picks[m] / seeds:0%}")) + $"; {rowsElse} other cairns with one row");
        Console.WriteLine($"cairns: {checks} checks, {wrong} wrong"); return wrong;
    }
    static float Off(Vector2 p, Vector2 on, float way) { var d = Chart2.Dir(way); return Mathf.Abs((p.x - on.x) * d.y - (p.y - on.y) * d.x); }
}
