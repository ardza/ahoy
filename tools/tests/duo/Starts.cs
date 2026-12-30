using System;
using System.Linq;
// Starting out at sea or at the island, for trying things out. "DuoTests starts".
static partial class Program
{
    /// Whoever got away can sail, with all of the crew, some or nobody; and again after starting over from out at sea. "DuoTests crews".
    static void Crews()
    {
        // lost: which of the three never get off the ship, a bit for each. Three ways a run, one after another in the same game.
        var seen = new System.Collections.Generic.SortedDictionary<int, int>(); int[][] ways = { new[] { 7, 0, 7 }, new[] { 6, 5, 3 }, new[] { 1, 7, 2 }, new[] { 4, 7, 6 } };
        for (int seed = 0; seed < ways.Length; seed++)
        {
            string at = $"run {seed}"; var p = new Pc("solo", "early", 40 + seed, 5, 1 / 60d, () => false, b => 0, (d, n, r) => { }); bool For(double s, Func<bool> until) { for (double t = 0; t < s; t += p.Step) { p.Frame(p.Step); if (until()) return true; } return false; }
            For(1, () => false); p.Do("sea"); p.Do("solo");
            for (int go = 0; go < 3; go++)
            {
                int lost = ways[seed][go], want = 3 - System.Numerics.BitOperations.PopCount((uint)lost); For(20, () => p["state"] == "Scramble"); For(1, () => false); p.Do("getaway " + lost);
                Check(For(95, () => p["state"] == "Haul"), $"{at} go {go}: the page after the ship, {p["state"]}"); Console.WriteLine($"{at} go {go}: {p["ending"]}, clock {p["clock"]}, raft: {p["crew"]}, may sail {p["cansail"]}"); int crew = p["crew"].Split(' ', StringSplitOptions.RemoveEmptyEntries).Count(c => c != "wren");
                Check(p["survived"] == "True" && crew == want, $"{at} go {go}: got away {p["survived"]} with {crew} of them, meant {want}"); Check(p["cansail"] == "True", $"{at} go {go}: may not sail with {crew} of them");
                seen.TryGetValue(crew, out int had); seen[crew] = had + 1; p.Do("sail"); Check(For(5, () => p["state"] == "Sea"), $"{at} go {go}: at sea with {crew} of them, {p["state"]}"); For(3, () => false); Clean(p, $"{at} go {go}"); p.Do("restart");
            }
        }
        Console.WriteLine("sailed with: " + string.Join(", ", seen.Select(k => $"{k.Key} crew x{k.Value}"))); for (int n = 0; n < 4; n++) Check(seen.ContainsKey(n), $"nobody sailed with {n} of the crew");
    }

    static void Starts(string half)
    {
        if (half != "two") foreach (int flag in new[] { 64, 128 }) for (int seed = 0; seed < 3; seed++)
        {
            string at = (flag == 64 ? "at sea" : "at the island") + " alone " + seed; bool isle = flag == 128;
            var p = new Pc("solo", "early", 3 + seed, 5, 1 / 60d, () => false, b => 0, (d, n, r) => { }); bool For(double s, Func<bool> until = null) { for (double t = 0; t < s; t += p.Step) { p.Frame(p.Step); if (until != null && until()) return true; } return until == null; }
            For(1); p.Do("sea"); p.Do("try " + flag); p.Do("idle"); p.Do("solo");
            for (int go = 0; go < 2; go++)
            {
                Check(For(20, () => p["state"] == "Sea"), $"{at} go {go}: gets there by itself, {p["state"]}"); For(0.5); Check(p["onraft"] == "True", at + ": on the raft"); Check(p["crew"].Contains("oda"), at + ": Oda is along: " + p["crew"]); Check(p["cargo"].Split(' ').Length >= 10, at + ": with a haul: " + p["cargo"]);
                bool landed = For(isle ? 25 : 12, () => p["aground"] == "True"); Check(landed == isle, $"{at}: {(landed ? "on the beach" : "not on the beach")}, {p["isle"]} m off"); Console.WriteLine($"{at} go {go}: {p["crew"]} | {p["cargo"]} | {p["isle"]} m, aground {p["aground"]}"); Clean(p, at); p.Do("restart");
            }
            p.Do("title"); p.Do("try 0"); For(1); p.Do("busy"); p.Do("solo"); For(20); Check(p["state"] == "Scramble", at + ": and without it the ship plays as before, " + p["state"]); Clean(p, at);
        }
        if (half != "one") foreach (int flag in new[] { 64, 128 }) for (int seed = 0; seed < 3; seed++)
        {
            bool isle = flag == 128; string at = (isle ? "at the island" : "at sea") + " together " + seed; var w = new Pair(600 + seed, "early", "early", 0.02 + 0.03 * seed, 0.02 * seed, 0.02 * seed);
            w.For(1); foreach (var p in new[] { w.A, w.B }) { p.Do("sea"); p.Do("try " + flag); p.Do("idle"); } w.Connect(); if (!Check(w.For(20, () => w.A["phase"] == "Together" && w.B["phase"] == "Together"), at + ": they meet")) continue; w.For(1); w.A.Do("begin");
            for (int go = 0; go < 2; go++)
            {
                Check(w.For(30, () => w.A["state"] == "Sea" && w.B["state"] == "Sea"), $"{at} go {go}: both get there, {w.A["state"]} {w.B["state"]}"); w.For(3); foreach (var p in new[] { w.A, w.B }) Check(p["onraft"] == "True", $"{at} go {go}: the {p.Name} is on the raft");
                Same(w, "seed", at); Check(string.Join(" ", w.A["cargo"].Split(' ').OrderBy(x => x)) == string.Join(" ", w.B["cargo"].Split(' ').OrderBy(x => x)), at + ": the same haul\n   " + w.A["cargo"] + "\n   " + w.B["cargo"]); Check(string.Join(" ", w.A["crew"].Split(' ').OrderBy(x => x)) == string.Join(" ", w.B["crew"].Split(' ').OrderBy(x => x)), at + ": the same crew, " + w.A["crew"] + " / " + w.B["crew"]);
                Check(w.A["crew"].Contains("oda") && w.A["crew"].Split(' ').Length == 3, at + ": two of the crew: " + w.A["crew"]); Check(w.For(isle ? 25 : 8, () => w.A["aground"] == "True" && w.B["aground"] == "True") == isle, $"{at}: aground {w.A["aground"]} {w.B["aground"]}, {w.A["isle"]} m off"); Console.WriteLine($"{at} go {go}: {w.B["crew"]} | {w.B["cargo"]}"); Clean(w.A, at); Clean(w.B, at); if (go == 0) { w.A.Do("restart"); w.For(1); }
            }
        }
    }
}
