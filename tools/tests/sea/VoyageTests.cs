using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Ahoy.AtSea;
using UnityEngine;

static class VoyageTests
{
    public const float Dt = 0.1f;
    public sealed class Result { public float Lived; public string Cause; public List<(float t, FindKind k)> Sights = new(); public HashSet<string> Reached = new(); public int SeenCount, ReachedCount; public float Beacon = -1, Lit = -1, Dist, LongQuiet, FirstLand = -1; public int Boards, Lost; public Dictionary<FindKind, int[]> ByKind = new(); public Player P; public List<Vector2> Track = new(); public Voyage V; public float Dull; public List<float> Quiets = new(); public float LowWater, FirstShark = -1; public List<string> Gains = new(); }

    public static readonly string[] All = ItemCatalogIds().Concat(SeaItems.Others).ToArray();
    static IEnumerable<string> ItemCatalogIds() => Ahoy.ItemCatalog.All.Select(i => i.Id);

    /// The ship carries the same things every run. A haul is n of them, picked blindly: a poor player, not a planner.
    public static (string[] haul, string[] left) Haul(int n, int seed)
    {
        var r = new System.Random(seed); var ship = ItemCatalogIds().Where(i => i != "bell").OrderBy(_ => r.Next()).ToList();
        return (ship.Take(n).ToArray(), ship.Skip(n).Append("bell").ToArray());
    }

    public static Result Sail(uint seed, Style style, float skill, string[] haul, string[] left, int luck, float minutes = 60, bool track = false, Action<Voyage> each = null, string[] crew = null, Func<bool> mayPaddle = null, Func<Voyage, bool> stop = null, bool bound = false)
    {
        var v = new Voyage(seed, haul, left, crew); var p = new Player(style, skill, luck); var res = new Result { P = p, V = v }; if (bound) p.Bound = v.Chart.FirstDay[5];
        v.Sighted += f => { res.Sights.Add((v.Time, f.Kind)); if (!f.Guest) p.Known.Add(f); }; v.CargoLost += _ => res.Lost++; v.Gained += l => res.Gains.Add($"{v.Time:0} {l}");
        v.Cued += c => { if (c == "shark_lunge" && res.FirstShark < 0) res.FirstShark = v.Time; };
        float dull = 0; v.Sighted += _ => { res.Quiets.Add(dull); dull = 0; };
        float last = 0, end = minutes * 60;
        while (!v.Over && v.Time < end)
        {
            var hands = p.Act(v, Dt); if (mayPaddle != null && !mayPaddle()) hands.Raft = default; v.Step(Dt, hands); each?.Invoke(v); if (v.Ashore || v.InLagoon || v.Site != null || v.Now.StormTime >= 0) dull = 0; else { dull += Dt; res.Dull = MathF.Max(res.Dull, dull); }
            if (float.IsNaN(v.Nav.At.x) || float.IsNaN(v.Nav.Heading)) throw new Exception($"NaN seed {seed} {style} at {v.Time}");
            res.Dist = MathF.Max(res.Dist, v.Nav.At.magnitude);
            if (v.Ashore && res.FirstLand < 0) res.FirstLand = v.Time;
            if (v.Ashore && v.Stay.Find.Kind == FindKind.LargeIsland && res.Beacon < 0) res.Beacon = v.Time;
            if (v.BeaconLit && res.Lit < 0) res.Lit = v.Time;
            if (stop != null && stop(v)) break;
            if (track && v.Time - last > 3) { last = v.Time; res.Track.Add(v.Nav.At); }
        }
        res.Lived = v.Time; res.Cause = v.Over ? v.Cause : "still sailing"; res.Boards = v.Hull.Count;
        foreach (var id in p.Landed) p.Reached.Add(id);
        var kinds = p.Known.ToDictionary(f => f.Id, f => f.Kind);
        res.SeenCount = v.Seen.Count; res.ReachedCount = p.Reached.Count(v.Seen.Contains);
        return res;
    }

    static float Median(IEnumerable<float> x) { var a = x.OrderBy(q => q).ToArray(); return a.Length == 0 ? 0 : a[a.Length / 2]; }
    static float Pct(IEnumerable<float> x, float p) { var a = x.OrderBy(q => q).ToArray(); return a.Length == 0 ? 0 : a[(int)(p * (a.Length - 1))]; }

    /// Every seed, with nothing saved off the ship: can the first large island be reached and its beacon lit by someone?
    public static bool Winnable(int seeds)
    {
        Console.WriteLine($"== No seed is lost from the start: {seeds} seeds, nothing saved, 4 tries just playing, then up to 4 making straight for the first hills"); int never = 0, first = 0; var times = new List<float>(); var bad = new List<uint>(); float slow = 0;
        for (uint s = 0; s < seeds; s++)
        {
            float t = -1; int k = 0;
            for (; k < 8 && t < 0; k++) { var (_, l) = Haul(0, (int)s); var r = Sail(s, k % 2 == 0 ? Style.Bold : Style.Planner, 0.8f, Array.Empty<string>(), l, (int)s * 10 + k, 60, false, null, null, null, v => v.BeaconLit, k >= 4); t = r.Lit; }
            if (t < 0) { never++; bad.Add(s); } else { times.Add(t); if (k == 1) first++; slow = MathF.Max(slow, t); }
        }
        Console.WriteLine($"beacon lit on every seed but {never} [{string.Join(" ", bad)}]; first try {first * 100 / seeds}%; median {Median(times) / 60:0} min, slowest {slow / 60:0}"); return never == 0;
    }

    /// Garbage made by a running voyage.
    public static bool Garbage()
    {
        var (h, l) = Haul(7, 1); long total = 0, n = 0, zero = 0; var v = new Voyage(5, h, l); var p = new Player(Style.Bold, 0.7f, 1); p.Known.AddRange(Array.Empty<Find>()); v.Sighted += f => { if (!f.Guest) p.Known.Add(f); };
        while (!v.Over && v.Time < 2400) { var hands = p.Act(v, 0.02f); long a = GC.GetAllocatedBytesForCurrentThread(); v.Step(0.02f, hands); long b = GC.GetAllocatedBytesForCurrentThread() - a; n++; total += b; if (b == 0) zero++; }
        Console.WriteLine($"== Garbage: {zero * 100.0 / n:0.00}% of {n} steps made none; {total / n} bytes a step on average"); return zero > n * 0.98;
    }

    public static bool Run(int seeds)
    {
        Console.WriteLine($"== Voyages: {seeds} seeds each, up to 60 minutes, medium hands (skill 0.6), 7 items saved"); bool ok = true; var sw = Stopwatch.StartNew(); long steps = 0; var causes = new Dictionary<string, int>();
        foreach (Style st in Enum.GetValues(typeof(Style)))
        {
            var rs = new List<Result>();
            for (int i = 0; i < seeds; i++) { var (h, l) = Haul(7, i); var r = Sail((uint)(i * 7919 + 13), st, 0.6f, h, l, i); rs.Add(r); steps += (long)(r.Lived / Dt); }
            var gaps = rs.SelectMany(r => { var t = r.Sights.Select(s => s.t).Prepend(0).ToList(); return t.Zip(t.Skip(1), (a, b) => b - a); }).ToList(); var qs = rs.Select(r => r.Dull).ToList();
            foreach (var r in rs) if (r.V.Over) causes[r.Cause] = causes.GetValueOrDefault(r.Cause) + 1;
            Console.WriteLine($"{st,-8} lived median {Median(rs.Select(r => r.Lived)) / 60:0} min (worst fifth {Pct(rs.Select(r => r.Lived), 0.2f) / 60:0}), alive at 60 min {rs.Count(r => !r.V.Over) * 100 / seeds}% | sights every {gaps.Average():0} s, median {Median(gaps):0}, 90% within {Pct(gaps, 0.9f):0}, longest empty water {qs.Max():0} (median voyage {Median(qs):0}) | reached {rs.Sum(r => r.ReachedCount) * 100 / Math.Max(1, rs.Sum(r => r.SeenCount))}% of {rs.Average(r => r.SeenCount):0} seen | first landing {Median(rs.Where(r => r.FirstLand > 0).Select(r => r.FirstLand)) / 60:0.0} min, large island {rs.Count(r => r.Beacon > 0) * 100 / seeds}% (median {Median(rs.Where(r => r.Beacon > 0).Select(r => r.Beacon)) / 60:0} min), beacon lit {rs.Count(r => r.Lit > 0) * 100 / seeds}%");
        }
        int[] seen = new int[8], got = new int[8];
        Console.WriteLine("Skill and how much was saved (Bold and Planner together): median minutes lived / share alive at 90 min / reached the large island / boards at the end");
        foreach (float skill in new[] { 0.15f, 0.4f, 0.7f, 1f })
        {
            string line = $"  skill {skill:0.00}";
            foreach (int n in new[] { 0, 3, 7, 11 })
            {
                var rs = new List<Result>();
                for (int i = 0; i < seeds; i++) { var (h, l) = Haul(n, i); var r = Sail((uint)(i * 104729 + 7), i % 2 == 0 ? Style.Bold : Style.Planner, skill, h, l, i, 90); rs.Add(r); steps += (long)(r.Lived / Dt); if (r.V.Over) causes[r.Cause] = causes.GetValueOrDefault(r.Cause) + 1; foreach (var s in r.Sights) seen[(int)s.k]++; for (int k = 0; k < 8; k++) got[k] += r.P.Kinds[k]; }
                line += $" | {n,2} saved: {Median(rs.Select(r => r.Lived)) / 60:0} min {rs.Count(r => !r.V.Over) * 100 / seeds}% {rs.Count(r => r.Beacon > 0) * 100 / seeds}% {rs.Average(r => r.Boards):0.0}";
            }
            Console.WriteLine(line);
        }
        Console.WriteLine("Reached, of those seen: " + string.Join(", ", Enumerable.Range(0, 8).Where(k => seen[k] > 0).Select(k => $"{(FindKind)k} {got[k]}/{seen[k]}")));
        Console.WriteLine("What ended them: " + string.Join(", ", causes.OrderByDescending(c => c.Value).Select(c => $"{c.Key} {c.Value}")));
        // The same five small things, with nothing, two or five dead-weight kegs beside them: only the load differs.
        Console.WriteLine("Same useful haul, different load (60 minutes, skill 0.6): finds visited | boards hit | things slid off | meals and drinks aboard at the end | hurt or worse at some time | alive");
        foreach (var (name, kegs) in new[] { ("light", 0), ("middle", 1), ("heavy", 5) })
        {
            float vis = 0, hits = 0, lost = 0, kept = 0, sorry = 0, alive = 0, first = 0, wash = 0, stum = 0; int N = seeds * 2; var rideAt = new float[4];
            for (int i = 0; i < N; i++)
            {
                var at = new float[4]; var haul = new[] { "rope", "spyglass", "hammer", "limes", "sailcloth" }.Concat(Enumerable.Repeat("keg", kegs)).ToArray(); float worst = 0, h = 0, w = 0, st2 = 0;
                var (_, l) = Haul(7, i); var r = Sail((uint)(i * 6151 + 3), i % 2 == 0 ? Style.Bold : Style.Planner, 0.6f, haul, l.Except(haul).ToArray(), i, 60, false, v => { if (v.Time <= Dt * 1.5f) { v.BoardHit += (_, _) => h++; v.Cued += c => { if (c == "awash") w++; if (c == "stumble") st2++; }; } worst = MathF.Max(worst, v.Body.Injury); for (int q = 0; q < 4; q++) if (MathF.Abs(v.Time - new[] { 60, 700, 1500, 3000 }[q]) < Dt * 0.5f) rideAt[q] += v.Ride / N; });
                vis += r.ReachedCount; hits += h; lost += r.Lost; kept += r.V.Stores.Drinks + r.V.Stores.Meals; if (worst > 1) sorry++; if (!r.V.Over) alive++; first += r.Dist; wash += w; stum += st2; steps += (long)(r.Lived / Dt);
            }
            Console.WriteLine($"  {name,-7} {vis / N:0.0} | {hits / N:0.0} | {lost / N:0.0} | {kept / N:0.0} | {sorry * 100 / N:0}% | {alive * 100 / N:0}% | furthest {first / N:0} m, washed over {wash / N:0.0}, stumbled {stum / N:0.0}, ride at 1, 12, 25, 50 min {string.Join(" ", rideAt.Select(q => q.ToString("0.0")))}");
        }
        Console.WriteLine($"{sw.Elapsed.TotalSeconds:0.0} s, {sw.Elapsed.TotalMilliseconds * 1000 / steps:0.0} microseconds a step");
        return ok;
    }
}
