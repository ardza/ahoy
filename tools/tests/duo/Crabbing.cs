using System;
using System.Collections.Generic;
using System.Linq;

// The crabs with two whole PCs, on the bigger island: both see the same crab with the same thing, what it takes is on nobody's raft and nowhere twice, it can be fetched back from
// the heap or got back on the way by either captain, and one that is caught is in one pair of hands.
static partial class Program
{
    static void Crabbing(int seed, bool talk)
    {
        double delay = 0.01 + 0.03 * (seed % 4), jitter = 0.02 * (seed % 3), loss = 0.02 * (seed % 3); if (seed % 5 == 4) { delay = 0.12; jitter = 0.1; loss = 0.12; }
        var w = new Pair(seed + 5100, "early", "early", delay, jitter, loss); string at = $"crabs {seed} ({delay * 1000:0}+{jitter * 1000:0} ms, {loss * 100:0}% lost)"; double slow = 0.4 + delay * 4 + jitter * 3 + loss * 12;
        void Both(string s) { w.A.Do(s); w.B.Do(s); }
        w.For(1); Both("sea"); Both("crabs"); w.Connect(); if (!Check(w.For(20, () => w.A["phase"] == "Together" && w.B["phase"] == "Together"), at + ": they meet")) return; w.For(1); w.A.Do("begin");
        Check(w.For(110, () => w.A["state"] == "Haul" && w.B["state"] == "Haul"), at + ": at the haul"); w.For(1.5 + slow); Both("again"); w.A.Do("sail"); if (!Check(w.For(4 + slow * 2, () => w.A["state"] == "Sea" && w.B["state"] == "Sea"), at + ": at sea")) return; Both("still 1");
        string twice = null; double next = 0, apart = 0; w.Always = () =>
        {
            if (w.Now < next) return; next = w.Now + 0.05; if (w.A["state"] != "Sea" || w.B["state"] != "Sea") return; foreach (var p in new[] { w.A, w.B }) { var n = Words(Numbers(p["about"])); if (n.Distinct().Count() != n.Length) twice ??= p.Name + " " + p["about"]; }
            // Where each is seen, while both see it above the sand.
            var x = Words(w.A["crab"]); var y = Words(w.B["crab"]); var xa = Words(w.A["crabat"]).Select(double.Parse).ToArray(); var ya = Words(w.B["crabat"]).Select(double.Parse).ToArray();
            for (int i = 0; i < x.Length && x.Length == y.Length; i++) if (!x[i].StartsWith("Buried") && !x[i].StartsWith("Stirring") && x[i] == y[i]) apart = Math.Max(apart, Math.Sqrt(Math.Pow(xa[i * 2] - ya[i * 2], 2) + Math.Pow(xa[i * 2 + 1] - ya[i * 2 + 1], 2)));
        };
        string On(Pc p, int n) => Words(p["about"]).FirstOrDefault(x => x.TrimEnd('A', 'M', 'F', 'L', 'T') == n + "") ?? "-"; int Carried(Pc p) => Words(p["crab"]).Select(c => int.Parse(c.Split(':')[1]) - 1).DefaultIfEmpty(-1).Max(); int Others(Pc p, int not) => Words(p["crab"]).Select(c => int.Parse(c.Split(':')[1]) - 1).Where(k => k >= 0 && k != not).DefaultIfEmpty(-1).Max();
        void Same(string when) { w.For(2 + slow * 3, () => w.A["about"] == Swapped(w.B["about"]) && Carried(w.A) == Carried(w.B)); string a = w.A["about"], b = w.B["about"]; Check(a == Swapped(b), $"{at} {when}: the same things in the same hands\n   host  {a} {w.A["crab"]}\n   guest {b} {w.B["crab"]}"); }
        Check(w.For(260, () => w.A["part"] == "1" && w.B["part"] == "1"), at + ": they get ashore"); w.For(1 + slow); Both("crab far"); w.For(4); int loot = int.Parse(w.A["crabloot"]); string about = Numbers(w.A["about"]);
        if (loot == 0) { if (talk) Console.WriteLine($"{at}: nothing aboard for them"); } var me = seed % 2 == 0 ? w.B : w.A; var other = me == w.A ? w.B : w.A;
        if (loot > 0)
        {
            double from = w.Now; if (!Check(w.For(190, () => Carried(w.A) >= 0), $"{at}: they come for one of {loot}: {w.A["crab"]} {w.A["crabmind"]}")) return; int n = Carried(w.A); double came = w.Now - from; w.For(0.6 + slow * 2, () => Carried(w.B) >= 0);
            Check(Carried(w.B) == n, $"{at}: both see it carried off, {w.A["crab"]} / {w.B["crab"]}"); w.For(0.5 + slow); Check(On(w.A, n) == "-" && On(w.B, n) == "-", $"{at}: and it is on nobody's raft, {On(w.A, n)} {On(w.B, n)}");
            // To the heap with it, and fetched from there.
            Check(w.For(90, () => On(w.A, n) == n + "L"), $"{at}: {n} is on the heap: {w.A["crab"]}, {On(w.A, n)}"); w.For(1 + slow * 2); Check(On(w.B, n) == n + "L", $"{at}: for both: {On(w.B, n)}"); w.For(60 + slow, () => Carried(w.A) < 0 && !w.A["crab"].Contains("Carrying")); w.For(8 + slow); Same("after the first time"); 
            me.Do("crab heap"); w.For(0.5); me.Do("fetch " + n); w.For(1 + slow * 2); Check(On(me, n) == n + "M" && On(other, n) == n + "F", $"{at}: fetched back, {On(me, n)} {On(other, n)}"); Same("fetched"); me.Do("drop"); w.For(1 + slow); Both("crab far");
            // The next time somebody is there to get it back.
            int left = int.Parse(w.A["crabloot"]); if (left > 0 && Check(w.For(260, () => Others(w.A, -1) >= 0), $"{at}: they come again for one of {left}: {w.A["crab"]}"))
            {
                int m = Carried(w.A); w.For(1.5 + slow * 2); int tries = 0; w.For(25, () => { if (On(me, m) != "-") return true; if (tries++ % 60 == 0) me.Do("crab grab laden"); return false; }); w.For(0.5 + slow); Check(On(me, m) == m + "L", $"{at}: it lets go of {m}: {On(me, m)} {me["crab"]}"); Check(me["crabdid"] == "Get it back" || On(me, m) == m + "L", $"{at}: by the prompt: {me["crabdid"]}"); Same("got back");
            }
        }
        // And one for the pot. Behind it, or the claws are in the way.
        Both("crab far"); int shell = Ahoy.ItemCatalog.FirstShell + 4; int goes = 0; bool Mine() => On(me, shell) == shell + "M"; Check(w.For(120, () => { if (Mine()) return true; if (goes++ % 90 == 0) me.Do("crab grab bare"); return false; }), $"{at}: caught: {me["about"]} | {me["crab"]}"); w.For(0.5 + slow * 2); Check(On(other, shell) == shell + "F", $"{at}: and the friend sees it, {On(other, shell)}"); Same("caught");
        // Gone and back again.
        w.Cut(); w.For(10); w.Rejoin(); Check(w.For(15 + slow * 2, () => w.B["state"] == "Sea"), at + ": the friend is back"); w.B.Do("still 1"); w.For(6 + slow); Same("back again");
        Check(twice == null, $"{at}: nothing twice: {twice}"); Check(w.A["low"] == "" && w.B["low"] == "", at + ": nothing under the ground: " + w.A["low"] + w.B["low"]); Check(apart < 1.0 + 6 * (delay + jitter + loss), $"{at}: in much the same place, {apart:0.00} m");
        if (talk) Console.WriteLine($"{at}: {loot} for them, {apart:0.00} m apart at most, {w.A["about"]}"); w.Always = () => { }; w.A.Do("title"); w.For(1 + slow * 2); Clean(w.A, at + " after"); Clean(w.B, at + " after");
    }
}
