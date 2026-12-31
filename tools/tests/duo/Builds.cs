// How long it takes to build the smallest raft from waking on the beach, for one of two captains alone and for both: "DuoTests build a b".
using System;
using System.Collections.Generic;
using System.Linq;

static partial class Program
{
    static bool _four; // "DuoTests build a b four": a log too many, and one coil
    static readonly List<double> _aloneTook = new(), _bothTook = new();
    static void Building(int seed, bool both, bool talk)
    {
        var w = new Pair(seed + 9300, "early", "early", 0.04, 0.02, 0.01); string at = $"build {seed} {(both ? "both" : "alone")}"; void Both(string s) { w.A.Do(s); w.B.Do(s); }
        w.For(1); Both("sea"); Both("makes"); Both("fires"); w.Connect(); if (!Check(w.For(20, () => w.A["phase"] == "Together" && w.B["phase"] == "Together"), at + ": they meet")) return; w.For(1); w.A.Do("begin");
        Check(w.For(110, () => w.A["state"] == "Haul" && w.B["state"] == "Haul"), at + ": at the haul"); w.For(2); Both("again"); w.A.Do("sail"); if (!Check(w.For(6, () => w.A["state"] == "Sea" && w.B["state"] == "Sea"), at + ": at sea")) return; Both("still 1"); w.For(12);
        w.A.Do("mend aboard"); w.B.Do("mend aboard"); w.For(1); w.A.Do($"build sink {seed * 83 % 360}"); Check(w.For(6, () => w.A["hull"].Contains("frame None") && w.B["hull"].Contains("frame None")), at + ": she is gone on both"); w.For(4); Both("drop"); w.For(0.5);
        if (_four) Both("build want 4"); w.A.Do("build go"); if (both) w.B.Do("build go"); double from = w.Now; bool ok = w.For(600, () => !w.A["build"].StartsWith("-")); double took = w.Now - from; Check(ok, $"{at}: built: {w.A["build"]} | {w.B["build"]} | {w.A["hull"]} | {w.A["about"]}"); w.For(1.5); string Raft(Pc p) { var s = p["hull"]; return s.Substring(0, Math.Max(0, s.IndexOf(" water"))); } Check(Raft(w.A) == Raft(w.B), $"{at}: the same on both");
        if (ok) (both ? _bothTook : _aloneTook).Add(took); foreach (var p in new[] { w.A, w.B }) foreach (var e in p.Bad) Check(false, $"{at} {p.Name}: {e}"); if (talk) Console.WriteLine($"{at}: {took:0} s; {w.A["build"]} | {w.B["build"]}");
    }
    static void BuildingAll(int a, int b, bool talk)
    {
        for (int i = a; i < b; i++) { Building(i, false, talk); Building(i, true, talk); }
        void Say(string who, List<double> l) { if (l.Count == 0) return; l.Sort(); Console.WriteLine($"{who}: {l[0]:0} to {l[^1]:0} s, {l[l.Count / 2]:0} s in the middle, {l.Average():0} s on average, {l.Count} islands"); } Say("one of them", _aloneTook); Say("both", _bothTook);
    }
}
