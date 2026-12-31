using System;
using System.Collections.Generic;
using System.Linq;

// The shark with two whole PCs: both see the same visits, wounds and scars, what it drags off is nobody's twice, and nobody is left in the water.
static partial class Program
{
    static void Sharks(int seed, bool talk)
    {
        double delay = 0.01 + 0.03 * (seed % 4), jitter = 0.02 * (seed % 3), loss = 0.02 * (seed % 3); if (seed % 5 == 4) { delay = 0.12; jitter = 0.1; loss = 0.12; }
        string what = new[] { "guest", "host", "both", "sleep", "edge", "swim" }[seed % 6]; var w = new Pair(seed + 3300, "early", "early", delay, jitter, loss); string at = $"shark {seed}, {what} ({delay * 1000:0}+{jitter * 1000:0} ms, {loss * 100:0}% lost)"; double slow = 0.3 + delay * 4 + jitter * 3 + loss * 12;
        void Both(string s) { w.A.Do(s); w.B.Do(s); }
        w.For(1); Both("sea"); Both("shark"); w.Connect(); if (!Check(w.For(20, () => w.A["phase"] == "Together" && w.B["phase"] == "Together"), at + ": they meet")) return; w.For(1); w.A.Do("begin");
        Check(w.For(110, () => w.A["state"] == "Haul" && w.B["state"] == "Haul"), at + ": at the haul"); w.For(1.5 + slow); Both("again"); Both("using 1"); Both("swings"); if (seed % 12 == 6 || seed % 12 == 7) Both("swingat 1.1");
        w.A.Do("plan " + (what == "guest" ? "sleep" : what == "both" || what == "host" ? "fight" : what)); w.B.Do("plan " + (what == "host" ? "sleep" : what == "both" || what == "guest" ? "fight" : what)); w.A.Do("weapon " + (what == "both" ? "oar" : "cutlass")); w.B.Do("weapon " + (what == "both" ? "harpoon" : "cutlass"));
        w.A.Do("sail"); if (!Check(w.For(4 + slow * 2, () => w.A["state"] == "Sea" && w.B["state"] == "Sea"), at + ": at sea")) return; w.For(1 + slow);
        if (seed % 12 == 11)
        {
            // Bitten while limping: it goes dark, and they come round on the raft.
            Both("hurt"); Both("plan down"); bool up = w.For(110, () => Words(w.A["downs"])[0] == "1" || Words(w.B["downs"])[0] == "1"); var hurt = Words(w.A["downs"])[0] == "1" ? w.A : w.B; Check(up, at + ": bitten twice, and down"); w.For(5); Check(hurt["downs"] == "1 sleep True", $"{at}: round again on the raft, {hurt["downs"]}"); Clean(w.A, at); Clean(w.B, at); if (talk) Console.WriteLine($"{at}: down and up again, {w.A["downs"]} / {w.B["downs"]}"); return;
        }
        if (seed % 12 == 9)
        {
            // The game's own feet: off the raft, into the water, and up again.
            Both("plan sleep"); w.For(1); Both("foot"); w.For(1); Check(w.B["onraft"] == "True", at + ": on their feet"); w.B.Do("knock"); w.For(2); Check(w.B["onraft"] == "False" && w.B["swims"] == "True", $"{at}: knocked into the water, {w.B["onraft"]} {w.B["swims"]}"); double from = w.Now;
            bool back = w.For(8, () => { var m = Words(w.B["me"]).Select(double.Parse).ToArray(); var r = Words(w.B["raft"]).Select(double.Parse).ToArray(); double x = r[0] - m[0], z = r[2] - m[2], d = Math.Max(0.01, Math.Sqrt(x * x + z * z)); w.B.Do($"stick {x / d:0.000} {z / d:0.000}"); return w.B["onraft"] == "True"; }); w.B.Do("stick 0 0");
            Check(back, at + ": and swims back and climbs up"); Check(w.For(2, () => w.A["friendon"].StartsWith("1")), at + ": seen aboard by the friend"); Clean(w.A, at); Clean(w.B, at); if (talk) Console.WriteLine($"{at}: up again {w.Now - from:0.0} s after"); return;
        }
        string all = Numbers(w.A["about"]), twice = null, gone = null; double next = 0, apart = 0, worst = 0, rush = 0, wet = 0, wettest = 0; var seenA = new HashSet<string>(); var seenB = new HashSet<string>(); string lastA = "", lastB = ""; int limped = 0; var rushA = new Dictionary<string, double>(); var rushB = new Dictionary<string, double>(); int most = 0;
        string blow = (int)Ahoy.BodyAct.Strike + "", la = "", lb = ""; int sawA = 0, sawB = 0;
        w.Always = () =>
        {
            if (w.Now < next) return; double dt = 0.02; next = w.Now + dt; if (w.A["state"] != "Sea" || w.B["state"] != "Sea") return; string a = w.A["shark"], b = w.B["shark"]; var x = Words(a); var y = Words(b);
            if (x[0] == "Rush" && !rushA.ContainsKey(x[1])) rushA[x[1]] = w.Now; if (y[0] == "Rush" && !rushB.ContainsKey(y[1])) rushB[y[1]] = w.Now;
            if (x[0] != lastA) { seenA.Add(x[1] + x[0]); lastA = x[0]; } if (y[0] != lastB) { seenB.Add(y[1] + y[0]); lastB = y[0]; } most = Math.Max(most, int.Parse(x[2]));
            apart = x[2] != y[2] || x[3] != y[3] || x[4] != y[4] ? apart + dt : 0; worst = Math.Max(worst, apart); wet = w.A["swims"] == "True" || w.B["swims"] == "True" ? wet + dt : 0; if (what != "swim") wettest = Math.Max(wettest, wet);
            if (Words(w.A["sharkdid"])[3] == "True") limped |= 1; if (Words(w.B["sharkdid"])[3] == "True") limped |= 2;
            string fa = w.A["friendact"], fb = w.B["friendact"]; if (fa == blow && la != fa) sawB++; if (fb == blow && lb != fb) sawA++; la = fa; lb = fb;
            foreach (var p in new[] { w.A, w.B }) { var n = Words(Numbers(p["about"])); if (n.Distinct().Count() != n.Length) twice ??= $"{p.Name} {p["about"]}"; } var there = Words(Numbers(w.A["about"])).Concat(Words(w.A["agreed"]).Where(x => x.EndsWith("T")).Select(x => x.TrimEnd('T'))).ToHashSet(); if (Words(all).All(there.Contains)) all = string.Join(" ", there.OrderBy(int.Parse)); /* more is washed up as the beach is laid out */ else gone ??= $"was {all}, is {w.A["about"]}";
        };
        bool blade = what == "guest" || what == "host" || what == "both"; if (blade) for (int k = 0; k < 3 && Words(w.A["sharkdid"])[4] == "0"; k++) { if (k > 0) w.A.Do("sharkagain"); int had = rushA.Count; w.For(75, () => rushA.Count > had); w.For(30, () => { var s = Words(w.A["shark"])[0]; return s == "None" || s == "Dead"; }); } else w.For(130);
        w.For(10 + slow * 2, () => Words(w.A["shark"])[0] == "None"); w.For(4 + slow * 2); string did = w.A["sharkdid"], same = w.B["sharkdid"]; var h = Words(did); var g = Words(same);
        if (talk && what == "swim") Console.WriteLine($"{at}: limped {limped}");
        foreach (var k in rushA.Keys) if (rushB.ContainsKey(k)) rush = Math.Max(rush, Math.Abs(rushA[k] - rushB[k]));
        // Beaten too soon it stays down for that go: the swings come in pairs, one for nothing and one that lands the next time.
        bool ducks = seed % 12 == 6 || seed % 12 == 7;
        Check((rushA.Count > 0 || what == "swim") && rushA.Count == rushB.Count, $"{at}: both see every rush, {rushA.Count} {rushB.Count}"); Check(rush < 0.1 + delay * 2.5 + jitter * 3 + loss * 1.5, $"{at}: at the same moment, {rush * 1000:0} ms"); Check(worst < 0.3 + delay * 3 + jitter * 3 + loss * 12, $"{at}: the same wounds and scars, {worst:0.00} s apart at most"); Check(w.A["shark"] == w.B["shark"] || Words(w.A["shark"])[0] != "None", $"{at}: the same at the end\n   {w.A["shark"]}\n   {w.B["shark"]}");
        Check(h[0] == rushA.Count + "" && g[0] == rushB.Count + "", $"{at}: one knock for each go, {h[0]} {g[0]} of {rushA.Count}"); Check(h[1] == g[1] || loss > 0.1, $"{at}: every blow that counted is heard on both, {h[1]} {g[1]}");
        string swA = did.Split(' ').Last(), swB = same.Split(' ').Last(); int Swung(string x) => int.Parse(x.Split('/')[1]); if (loss < 0.1) Check(sawA >= Swung(swA) && sawB >= Swung(swB), $"{at}: every swing is seen by the friend, {sawA} of {swA}, {sawB} of {swB}"); if (talk) Console.WriteLine($"{at}: swings seen {sawA} of {swA}, {sawB} of {swB}");
        if (ducks) Check(Swung(swA) + Swung(swB) >= 6, $"{at}: too soon the first time, and then once more, {swA} {swB}");
        if (blade) { Check(most >= 2 && h[4] == "1", $"{at}: three wounds and it is dead, {most} wounds, killed {h[4]}"); Check(double.Parse(h[5]) >= 6, $"{at}: and there is meat, {h[5]}"); }
        if (what == "sleep") Check(Words(w.A["shark"])[4] != "0", $"{at}: nobody beat it off, and it has left its teeth in the raft");
        if (what == "sleep") Check(h[2] == "0" && g[2] == "0" && h[3] == "False" && g[3] == "False", $"{at}: nobody asleep in the middle goes in or is hurt, {did} / {same}");
        if (what == "edge") { Check(int.Parse(h[2]) + int.Parse(g[2]) > 0, $"{at}: somebody at the edge is knocked in, {h[2]} {g[2]}"); Check(h[3] == "False" && g[3] == "False" && limped == 0, $"{at}: but not bitten"); Check(wettest < 8, $"{at}: and is soon out again, {wettest:0.0} s"); }
        if (what == "swim") Check(limped > 0, $"{at}: a swimmer is bitten, {did} / {same}");
        // Whoever comes back finds the same shark with the same marks.
        string marks = string.Join(" ", Words(w.A["shark"]).Skip(2)); w.Cut(); w.For(10); w.Rejoin(); Check(w.For(15 + slow * 2, () => w.B["state"] == "Sea"), at + ": and back"); w.For(2 + slow * 3); Check(string.Join(" ", Words(w.B["shark"]).Skip(2)) == string.Join(" ", Words(w.A["shark"]).Skip(2)), $"{at}: with the same marks\n   {w.A["shark"]}\n   {w.B["shark"]}\n   {marks}");
        Both("plan sleep"); w.For(50 + slow * 3); string ab = w.A["about"], ba = w.B["about"]; Check(ab == Swapped(ba), $"{at}: the same things in the same places\n   {ab}\n   {ba}"); Check(twice == null, $"{at}: nothing twice: {twice}"); Check(gone == null, $"{at}: nothing gone: {gone}"); Clean(w.A, at); Clean(w.B, at);
        if (talk) Console.WriteLine($"{at}: {rushA.Count} goes, {rush * 1000:0} ms apart at most, marks {worst:0.00} s; host {did}, guest {same}");
        w.Always = () => { }; w.A.Do("title"); w.For(1 + slow * 2); Clean(w.A, at + " after"); Clean(w.B, at + " after");
    }
}
