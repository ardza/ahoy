using System;
using System.Collections.Generic;
using System.Linq;

// Handing Oda things ashore, with two captains: both see them in her arms, she puts them on the raft and comes back, and whatever happens meanwhile nothing is there twice or gone.
static partial class Program
{
    static void Handing(int seed, bool talk)
    {
        double delay = 0.01 + 0.03 * (seed % 4), jitter = 0.02 * (seed % 3), loss = 0.02 * (seed % 3); if (seed % 5 == 4) { delay = 0.12; jitter = 0.1; loss = 0.12; }
        var w = new Pair(seed + 2100, "early", "early", delay, jitter, loss); string line = $"hand {seed} ({delay * 1000:0}+{jitter * 1000:0} ms, {loss * 100:0}% lost)"; double slow = 0.3 + delay * 4 + jitter * 3 + loss * 12; var rng = new Random(seed);
        // What a crab has is still there.
        string Everything() => string.Join(" ", Words(Numbers(w.A["about"])).Concat(Words(w.A["hand crabs"])).OrderBy(int.Parse));
        void Both(string s) { w.A.Do(s); w.B.Do(s); } string Oda(Pc p) => p["oda"].Split(' ')[0];
        w.For(1); Both("sea"); Both("crewashore"); w.Connect(); if (!Check(w.For(20, () => w.A["phase"] == "Together" && w.B["phase"] == "Together"), line + ": they meet")) return; w.For(1); w.A.Do("begin");
        bool saved = false; for (int go = 0; go < 9 && !saved; go++) { if (go > 0) { w.A.Do("restart"); w.For(3 + slow); } Check(w.For(110, () => w.A["state"] == "Haul" && w.B["state"] == "Haul"), line + ": at the haul"); w.For(1.5 + slow); saved = w.A["crew"].Contains("oda") && w.A["cansail"] == "True"; }
        if (!saved) { Console.WriteLine(line + ": she was never saved, nothing tried"); return; }
        Both("again"); w.A.Do("sail"); Check(w.For(420, () => w.A["part"] == "1" && w.B["part"] == "1"), line + ": they land"); Both("still 1"); Both("using 1"); w.For(6 + slow); w.A.Do("driftwood 8"); w.For(1 + slow);
        var size = Words(w.A["hand sizes"]).ToDictionary(x => x.Split(':')[0], x => x.Split(':')[1]); string all = Everything(), bad = null; double next = 0;
        w.Always = () =>
        {
            if (w.Now < next || w.A["state"] != "Sea") return; next = w.Now + 0.05;
            foreach (var p in new[] { w.A, w.B }) { if (p["state"] != "Sea") continue; var x = Words(Numbers(p["about"])); if (x.Distinct().Count() != x.Length) bad ??= $"twice on the {p.Name}'s at {w.Now:0.0}: {p["about"]}"; }
            if (Everything() != all) bad ??= $"lost or added at {w.Now:0.0}: {Everything()}\n   before {all}";
            string where = w.A["hand where"]; if (where.Contains(' ')) bad ??= $"in her arms at {w.Now:0.0}: {where}";
            if (Words(w.A["agreed"]).Count(x => x.EndsWith("T")) != Words(w.A["hand arms"]).Length + Words(w.A["hand crabs"]).Length) bad ??= $"in her arms {w.A["hand arms"]}, agreed {w.A["agreed"]} at {w.Now:0.0}";
        };
        string[] Lying(string kind) => Words(w.A["about"]).Where(x => x.EndsWith("L") || x.EndsWith("A")).Select(x => x.TrimEnd('L', 'A')).Where(x => size.TryGetValue(x, out var s) && (kind == "Big" ? s == "Big" : s == "Small" || s == "Pocket")).ToArray();
        bool Has(Pc p, string n) => Words(p["about"]).Contains(n + "M"); bool Arms(string n) => Words(w.A["hand arms"]).Contains(n) && Words(w.B["hand arms"]).Contains(n);
        bool Get(Pc p, string n) { for (int k = 0; k < 5 && !Has(p, n); k++) { p.Do((Words(w.A["about"]).Contains(n + "A") ? "take " : "snatch ") + n); w.For(1 + slow); } return Has(p, n); }
        // Pressed again if she had just walked out of reach, or the host didn't see the friend there yet: whatever is refused stays in the hands.
        bool Hand(Pc p, string n)
        {
            for (int k = 0; k < 3; k++)
            {
                p.Do("hand beside"); w.For(0.2 + (delay + jitter) * 4); if (!w.For(0.6, () => p["hand prompt"] == "Hand to Oda")) continue;
                p.Do("hand go"); if (w.For(1.5 + slow * 2, () => Arms(n) && !Has(p, n))) return true; if (!Check(Has(p, n) || Arms(n), $"{line}: refused, and still in hand")) return false;
            }
            return false;
        }
        void Idle(string when) { Check(w.For(90, () => w.A["hand arms"] == "" && w.B["hand arms"] == "" && Oda(w.A) is "Standing" or "Going" or "Mending"), $"{line}, {when}: she is free, {w.A["oda"]} {w.A["hand arms"]} gap {w.A["hand gap"]}"); }
        void Away(double far) { w.A.Do("hand away " + far); w.For(0.3 + slow); w.B.Do("hand friend"); w.For(60, () => Oda(w.A) is "Standing" or "Mending" && Far(w.A.Nums("odaat"), w.A.Nums("me")) < 12); w.For(0.5 + slow); }
        void Same(string when)
        {
            w.For(2 + slow * 3); w.For(3, () => Arrange(w.A["about"], w.A) == Arrange(w.B["about"], w.B, true)); /* a crab may be putting something down just now */ string a = w.A["about"], b = w.B["about"]; Check(Arrange(a, w.A) == Arrange(b, w.B, true), $"{line}, {when}: the same on both\n   {a}\n   {b}"); Check(w.A["hand arms"] == w.B["hand arms"], $"{line}, {when}: the same in her arms"); Clean(w.A, line + ", " + when); Clean(w.B, line + ", " + when);
        }
        // Hers is neither captain's.
        string Arrange(string about, Pc p, bool swap = false) { var hers = Words(p["hand arms"]); return string.Join(" ", Words(about).Select(x => { string n = x.Substring(0, x.Length - 1); char c = x[^1]; if (hers.Contains(n)) c = 'T'; else if (swap) c = c == 'M' ? 'F' : c == 'F' ? 'M' : c; return n + c; })); }
        var trips = new List<double>(); int hands = 0;

        // Each in turn hands her one, has it back, and hands it again; she takes it to the raft and is there again after.
        foreach (var p in new[] { w.A, w.B })
        {
            Idle(p.Name + " first"); Away(25); var small = Lying("Small"); if (!Check(small.Length > 0, line + ": something small")) return; string n = small[rng.Next(small.Length)]; if (!Check(Get(p, n), $"{line}: the {p.Name} has {n}")) continue;
            if (!Check(Hand(p, n), $"{line}: the {p.Name} hands her {n}, {p["hand prompt"]} {w.A["oda"]} {w.A["hand arms"]}/{w.B["hand arms"]}")) continue; hands++; w.For(0.6 + slow);
            foreach (var q in new[] { w.A, w.B }) { var at = q["hand where"]; Check(!at.Contains(' ') && double.Parse(at) < 2.2, $"{line}: on the {q.Name}'s it is before her, {at}"); }
            p.Do("hand beside"); w.For(0.2); if (p["hand prompt"] == "Take it back") { p.Do("hand go"); Check(w.For(1.5 + slow * 2, () => Has(p, n) && w.B["hand arms"] == "" && w.A["hand arms"] == ""), $"{line}: the {p.Name} has it back, {p["about"]}"); w.For(0.8); Same("had back"); Check(Hand(p, n), $"{line}: and hands it again"); hands++; }
            else Check(Oda(w.A) == "Going", $"{line}: it could be had back, {w.A["oda"]}");
            double from = w.Now; Check(w.For(90, () => Words(w.A["about"]).Contains(n + "A") && Words(w.B["about"]).Contains(n + "A")), $"{line}: {n} is aboard on both, {w.A["oda"]} {w.A["hand arms"]} gap {w.A["hand gap"]}"); trips.Add(w.Now - from);
            Check(w.For(60, () => Far(w.A.Nums("odaat"), p.Nums("me")) < 13), $"{line}: and she comes back to the {p.Name}, {Far(w.A.Nums("odaat"), p.Nums("me")):0} m off"); Same("one put aboard");
        }
        // Three small ones between them, and no fourth. Then a big one, and nothing with it.
        Idle("three"); Away(22); var three = Lying("Small").Take(4).ToArray();
        if (three.Length == 4)
        {
            var mine = new[] { w.A, w.B, w.A, w.B }; bool ok = true; for (int k = 0; k < 2; k++) ok &= Get(mine[k], three[k]); string why = $"{w.A["holds"]}/{w.B["holds"]}"; foreach (int k in new[] { 0, 1 }) { ok &= Hand(mine[k], three[k]); why += $"; {w.A["oda"]}, {w.A["hand prompt"]}/{w.B["hand prompt"]}, {w.A["hand arms"]}"; } w.B.Do("take " + three[2]); w.B.Do("snatch " + three[2]); w.For(0.4 + slow);
            if (ok && Has(w.B, three[2]) && Oda(w.A) != "Going") { Hand(w.B, three[2]); hands++; } Check(ok || Has(w.B, three[1]) /* on a bad line she had set off just before */ && loss > 0, $"{line}: one from each, {why}"); hands += 2; int full = Words(w.A["hand arms"]).Length; Check(full <= 3, line + ": never more than three");
            if (talk) Console.WriteLine($"{line}: {full} at once"); Check(w.For(90, () => (ok ? three.Take(full) : three.Take(1)).All(n => Words(w.A["about"]).Contains(n + "A"))), $"{line}: all aboard, {w.A["about"]} {w.A["oda"]}"); Same("three put aboard");
        }
        Idle("big"); Away(20); var big = Lying("Big");
        if (Check(big.Length >= 2, line + ": something big")) { Both("empty 0"); w.For(0.5 + slow); if (Check(Get(w.B, big[0]) && Get(w.A, big[1]), $"{line}: a big one each")) { Check(Hand(w.B, big[0]), $"{line}: she takes a big one, {w.B["hand prompt"]} {w.A["oda"]}"); hands++; w.A.Do("hand beside"); w.For(0.2); Check(w.A["hand prompt"] != "Hand to Oda", line + ": and nothing with it"); Check(w.For(90, () => Words(w.A["about"]).Contains(big[0] + "A")), $"{line}: the big one is aboard, {w.A["oda"]}"); } Both("empty 0"); Same("a big one"); }
        // Both at the same moment: handing her two big things, and having the same one back.
        Idle("at once"); Away(18); big = Lying("Big"); if (big.Length >= 2 && Get(w.A, big[0]) && Get(w.B, big[1])) { Both("hand beside"); w.For(0.3); Both("hand go"); w.For(1 + slow * 2); Check(Words(w.A["hand arms"]).Length <= 1, line + ": one big thing at a time"); Same("both hand at once"); Both("empty 0"); w.For(1 + slow); Both("hand beside"); w.For(0.8); Both("hand go"); w.For(1 + slow); Same("both have it back at once"); Both("empty 0"); }
        // On to a raft with everything on it that there is.
        Idle("laden"); foreach (var n in Lying("Small").Concat(Lying("Big")).Where(n => Words(w.A["about"]).Contains(n + "L")).Take(14).ToArray()) { w.A.Do("snatch " + n); w.For(0.3); w.A.Do("stow"); w.For(0.3); }
        w.For(1 + slow); int load = Words(w.A["about"]).Count(x => x.EndsWith("A")); Away(16); var last = Lying("Small"); if (last.Length > 0 && Get(w.B, last[0]) && Hand(w.B, last[0])) { hands++; Check(w.For(90, () => Words(w.A["about"]).Contains(last[0] + "A")), $"{line}: also on to a laden raft of {load}"); } Same("a laden raft"); Check(w.A["cargo"] == w.B["cargo"], line + ": the same cargo");
        // The guest's line dies as they hand it over; and again with it in her arms.
        foreach (double after in new[] { 0.0, delay + jitter, 1.0 + slow })
        {
            Idle("cut"); Away(24); var s = Lying("Small"); if (s.Length == 0 || !Get(w.B, s[0])) continue; w.B.Do("hand beside"); w.For(0.3); w.B.Do("hand go"); w.For(after); if (after > 0 && seed % 2 == 1) { w.B.Do("leave"); w.For(6); w.B.Do("join"); } else { w.Cut(); w.For(rng.Next(2) == 0 ? 2 : 11); w.Rejoin(); } Check(w.For(20 + slow * 2, () => w.B["state"] == "Sea"), line + ": back"); w.B.Do("still 1"); w.B.Do("using 1"); Same($"cut {after:0.0} s after handing it");
        }
        // The run is over with something in her arms: nothing stays there.
        if (seed % 3 == 2)
        {
            Idle("ends"); Away(24); var e = Lying("Small"); Check(e.Length > 0 && Get(w.B, e[0]) && Hand(w.B, e[0]), line + ": something in her arms at the end"); Check(bad == null, $"{line}: {bad}"); w.Always = () => { }; w.A.Do(seed % 2 == 0 ? "restart" : "title"); w.For(4 + slow * 2); Clean(w.A, line + " ended"); Clean(w.B, line + " ended"); Check(w.A["hand arms"] == "" && w.B["hand arms"] == "", line + ": nothing in her arms after the end"); return;
        }
        // Off, with her arms full.
        Idle("off"); Away(26); var full2 = Lying(seed % 2 == 0 ? "Small" : "Big"); string o = null; if (full2.Length > 0 && Get(w.A, full2[0]) && Hand(w.A, full2[0])) { o = full2[0]; hands++; w.For(4 + rng.NextDouble() * 3); }
        Both("empty 0"); (seed % 2 == 0 ? w.B : w.A).Do("pushoff"); double asked = w.Now; Check(w.For(20 + slow, () => Oda(w.A) == "Seated"), $"{line}: in her seat, {w.A["oda"]}"); double back = w.Now - asked; w.For(1 + slow); Check(o == null || Words(w.A["about"]).Contains(o + "A") && Words(w.B["about"]).Contains(o + "A"), $"{line}: with what she had, {w.A["about"]}"); Same("off");
        Check(bad == null, $"{line}: {bad}"); string low = w.A["low"] + w.B["low"]; Check(low == "", $"{line}: under the ground: {low}");
        if (talk) Console.WriteLine($"{line}: {hands} handed over, aboard after {string.Join(" ", trips.Select(t => t.ToString("0.0")))} s, off after {back:0.0} s, {load} on the raft");
        w.Always = () => { }; w.A.Do(seed % 2 == 0 ? "restart" : "title"); w.For(4 + slow * 2); Clean(w.A, line + " after"); Clean(w.B, line + " after");
    }
}
