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
        var count = new List<int>(); var ms = new List<double>(); var far = new List<float>(); int unseen = 0, hill = 0; float ground = 1f;
        for (uint s = (uint)from + 1; s <= from + seeds; s++)
        {
            var r = new System.Random((int)s); var all = ItemCatalog.All.Select(d => d.Id).OrderBy(x => r.Next()).ToList(); int took = r.Next(3, 22); var haul = all.Take(took).ToList(); var left = all.Skip(took).ToList();
            var clock = Stopwatch.StartNew(); var g = Leg.Lead(s, haul, left, new[] { "pip" }, LegMore.WashedUp); double with = clock.Elapsed.TotalMilliseconds; clock.Restart(); Leg.Lead(s, haul, left, new[] { "pip" }); ms.Add(with - clock.Elapsed.TotalMilliseconds);
            var got = g.Washed; var sh = g.Plan.Shape; count.Add(got.Count); int open = left.Count(i => i != "bell") - 1;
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
            var again = Leg.Lead(s, haul, left, new[] { "pip" }, LegMore.WashedUp).Washed; Check(again.Count == got.Count && again.Zip(got, (x, y) => x.Number == y.Number && (x.At - y.At).magnitude < 1e-4f).All(x => x), s + ": not the same again");
            foreach (var p in g.Plan.Spots) { var q = sh.Spots[p]; bool any = false; for (int d = 0; d < 8 && !any; d++) any = g.Shore.Reached(q.At.x + 1.2f * MathF.Sin(d * 0.785f), q.At.z + 1.2f * MathF.Cos(d * 0.785f)); Check(any, $"{s}: {q.Kind} can't be walked to"); }
            // What goes aboard counts in the voyage, and what comes off doesn't.
            var one = ItemCatalog.All[got[0].Number]; float ride = g.Voyage.Ride; g.Voyage.Stow(one.Id); g.Voyage.Stow(one.Id); Check(g.Voyage.Has(one.Id) && (one.Load == 0 || g.Voyage.Ride > ride), s + ": aboard, but not in the voyage"); g.Voyage.Unstow(one.Id); Check(!g.Voyage.Has(one.Id) && Mathf.Abs(g.Voyage.Ride - ride) < 1e-4f, s + ": off again, but still in the voyage");
        }
        ms.Sort(); far.Sort(); Console.WriteLine($"washed up: {count.Average():0.0} things ({count.Min()}-{count.Max()}), {hill} of {far.Count} on the hill, the tucked away one out of sight of the landing on {unseen} of {seeds}, {far[far.Count / 2]:0} m off at the middle, {far[^1]:0} at most; working it out {ms[ms.Count / 2]:0.0} ms, {ms[^1]:0.0} at most");
        Console.WriteLine($"finds: {checks} checks, {wrong} wrong"); return wrong;
    }
}
