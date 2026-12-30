using System;
using System.Collections.Generic;
using System.Linq;

// The page after getting away, with two: the crew do the same dances on both PCs, in the same places and in time, and nothing of it comes along to sea or into the next run.
static partial class Program
{
    static void Dances(int seed)
    {
        bool lost = seed % 5 > 2; double delay = 0.01 + 0.03 * (seed % 4), jitter = 0.02 * (seed % 3), loss = 0.02 * (seed % 3), slow = 0.3 + delay * 4 + jitter * 3 + loss * 12;
        var w = new Pair(seed + 3100, seed % 5 == 4 ? "drown" : "early", seed % 5 == 3 ? "drown" : "early", delay, jitter, loss); string line = $"dances {seed} ({delay * 1000:0}+{jitter * 1000:0} ms, {loss * 100:0}% lost)";
        w.For(1); foreach (var p in new[] { w.A, w.B }) { p.Do("sea"); p.Do("dances"); } w.Connect(); if (!Check(w.For(20, () => w.A["phase"] == "Together" && w.B["phase"] == "Together"), line + ": they meet")) return; w.For(1); w.A.Do("begin");
        var seen = new HashSet<string>(); int danced = 0, still = 0; double off = 0;
        for (int go = 0; go < 6; go++)
        {
            string at = $"{line} go {go}"; if (!Check(w.For(110, () => w.A["state"] == "Haul" && w.B["state"] == "Haul"), at + ": at the haul")) return;
            Check(!w.A["dance"].Contains(',') && !w.B["dance"].Contains(','), at + ": not at once"); w.For(5 + slow); string a = w.A["dance"], b = w.B["dance"]; Check(a == b, $"{at}: the same on both\n   {a}\n   {b}");
            if (lost) Check(!a.Contains(',') && !b.Contains(','), $"{at}: somebody went down with the ship and they dance: {a}");
            foreach (var one in a.Split(' ', StringSplitOptions.RemoveEmptyEntries)) { if (one.EndsWith("still")) still++; else { danced++; seen.Add(one.Split(':')[1]); } }
            var ra = w.A["round"].Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(double.Parse).ToArray(); var rb = w.B["round"].Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(double.Parse).ToArray();
            for (int i = 0; i < Math.Min(ra.Length, rb.Length); i++) { double d = Math.Abs(ra[i] - rb[i]); d = Math.Min(d, 1 - d) * 10; off = Math.Max(off, d); Check(d < 0.12, $"{at}: in time, {d:0.00} s apart"); }
            if (go % 2 == 1 && w.A["cansail"] == "True") { w.A.Do("sail"); Check(w.For(30, () => w.A["state"] == "Sea" && w.B["state"] == "Sea"), at + ": out at sea"); w.For(0.2); Check(w.A["seated"] == "yes" && w.B["seated"] == "yes", at + ": all sitting again"); w.For(1); }
            w.A.Do("restart"); w.For(3 + slow); Check(!w.A["dance"].Contains(',') && !w.B["dance"].Contains(','), at + ": over with the next run");
        }
        Clean(w.A, line); Clean(w.B, line); if (lost) { Console.WriteLine($"{line}: a captain lost, {danced} danced"); return; } Console.WriteLine($"{line}: {danced} danced, {still} had no room, {string.Join(" and ", seen)}; {off * 1000:0} ms apart at most");
    }
}
