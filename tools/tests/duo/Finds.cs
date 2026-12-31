using System;
using System.Collections.Generic;
using System.Linq;

// What is washed up, with two captains carrying it about: never in two pairs of hands, never twice, never gone, whoever leaves and whenever the line is cut.
static partial class Program
{
    static string[] Words(string s) => s.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    static string Numbers(string s) => string.Join(" ", Words(s).Select(x => x.TrimEnd('A', 'M', 'F', 'L', 'T')));
    static string Swapped(string s) => s.Replace('M', '?').Replace('F', 'M').Replace('?', 'F');

    /// The number of the thing left behind on the ship, once it has been pulled in out here; otherwise -1.
    static int LeftBehind(string leg)
    {
        foreach (var x in Words(leg.Split('/')[0])) { int cut = x.IndexOf('+'); if (cut > 0 && int.Parse(x.Substring(0, cut)) >= Ahoy.AtSea.LegPlan.FirstItem) return int.Parse(x.Substring(0, cut)) - Ahoy.AtSea.LegPlan.FirstItem; }
        return -1;
    }

    static void Finds(int seed, bool talk)
    {
        double delay = 0.01 + 0.03 * (seed % 4), jitter = 0.02 * (seed % 3), loss = 0.02 * (seed % 3); if (seed % 5 == 4) { delay = 0.12; jitter = 0.1; loss = 0.12; }
        var w = new Pair(seed + 900, "early", "early", delay, jitter, loss); string line = $"finds {seed} ({delay * 1000:0}+{jitter * 1000:0} ms, {loss * 100:0}% lost)"; double slow = 0.3 + delay * 4 + jitter * 3 + loss * 12;
        w.For(1); foreach (var p in new[] { w.A, w.B }) p.Do("sea"); w.Connect(); if (!Check(w.For(20, () => w.A["phase"] == "Together" && w.B["phase"] == "Together"), line + ": they meet")) return; w.For(1); w.A.Do("begin");
        void Both(string s) { w.A.Do(s); w.B.Do(s); }
        for (int go = 0; go < 2; go++)
        {
            string at = $"{line} go {go}"; Check(w.For(110, () => w.A["state"] == "Haul" && w.B["state"] == "Haul"), at + ": at the haul"); w.For(1.5 + slow); Both("again"); Both("gather 0"); Both("still 0"); w.A.Do("sail"); Check(w.For(4 + slow * 2, () => w.A["state"] == "Sea" && w.B["state"] == "Sea"), at + ": out at sea"); w.For(1 + slow);
            int logs = seed % 3 == 0 ? 0 : seed % 3 == 1 ? 2 : 5; w.For(Environment.GetEnvironmentVariable("BIGGER") == "1" ? 5 : 0); w.A.Do("driftwood " + logs); w.For(0.5 + slow);
            // Exactly what the game means to lie there, by number: the ship's things, logs, tackle, vines, and what is in the hut, the cave and the hidden places.
            string Lies() => string.Join(" ", Words(w.A["about"]).Where(x => !x.EndsWith("A")).Select(x => x.TrimEnd('M', 'F', 'L'))); bool Right() { var here = Words(Lies()); var meant = Words(w.A["meant"]); var some = Words(Numbers(w.A["about"])); return here.All(meant.Contains) && meant.All(some.Contains) && some.Distinct().Count() == some.Length; } /* the hooks may have come along on the raft */ w.For(10, Right); w.For(0.5 + slow); string all = Numbers(w.A["about"]); Check(Words(w.A["meant"]).Length >= 5 && Right(), $"{at}: things are washed up: {Lies()}\n   meant: {w.A["meant"]}"); if (talk) Console.WriteLine($"{at}: {Words(w.A["meant"]).Length} things lie about");
            bool hauled = false; string twice = null, gone = null, low = null, hands = null, lost = null; double next = 0, since = -1, longest = 0, deepest = 0; int looks = 0; var under = new Dictionary<string, double>();
            // The same thing lying in two places: right while word of it is under way, and no longer.
            var apart = new Dictionary<string, (double From, float Far, string How)>(); var lay = new Dictionary<string, float[]>(); double longApart = 0; string stays = null, last = null; float bound = (float)(0.6 + delay * 3 + jitter * 3 + (loss > 0 ? loss * 12 : 0));
            void Places()
            {
                if (w.A["state"] != "Sea" || w.B["state"] != "Sea" || w.B["live"] != "True" || !w.Up) { apart.Clear(); return; }
                Dictionary<string, float[]> Of(Pc p) => Words(p["places"]).Select(x => x.Split(':')).ToDictionary(x => x[0], x => x.Skip(1).Select(float.Parse).ToArray()); var x = Of(w.A); var y = Of(w.B);
                foreach (var k in apart.Keys.Where(k => !x.ContainsKey(k) || !y.ContainsKey(k)).ToList()) apart.Remove(k);
                foreach (var (k, p) in x)
                {
                    if (!y.TryGetValue(k, out var q)) continue; float far = Far(p, q); bool moves = !lay.TryGetValue(k, out var o) || Far(o, p) > 0.02f; lay[k] = p; if (moves) apart.Remove(k); /* in the air or adrift: the friend sees that a moment later */ if (moves || far < 0.5f) { if (apart.Remove(k, out var was)) { double took = w.Now - was.From; if (took > longApart) { longApart = took; last = $"{k} at {was.From:0.00}, {was.Far:0.0} m: {was.How}"; } } continue; }
                    if (!apart.TryGetValue(k, out var e)) apart[k] = e = (w.Now, far, $"host {string.Join(",", p.Select(v => v.ToString("0.0")))} guest {string.Join(",", q.Select(v => v.ToString("0.0")))}"); if (w.Now - e.From > bound) stays ??= $"{k} from {e.From:0.00} to {w.Now:0.00} and on: {e.How}, now {far:0.0} m";
                }
            }
            w.Always = () =>
            {
                if (w.Now < next) return; next = w.Now + 0.05; Places(); bool a = w.A["state"] == "Sea", b = w.B["state"] == "Sea"; looks++;
                foreach (var p in new[] { w.A, w.B }) { if (p["state"] != "Sea") continue; var n = Words(Numbers(p["about"])); if (n.Distinct().Count() != n.Length) twice ??= $"{p.Name} at {w.Now:0.0}: {p["about"]}"; // Going into the side of a rock and up onto it is a moment; staying there would be a thing lost.
                    var l = Words(p["low"]).Where((_, k) => k % 2 == 0).Select(x => p.Name + x).ToHashSet(); foreach (var k in under.Keys.Where(k => k.StartsWith(p.Name) && !l.Contains(k)).ToList()) under.Remove(k); foreach (var k in l) { if (!under.ContainsKey(k)) under[k] = w.Now; deepest = Math.Max(deepest, w.Now - under[k]); if (w.Now - under[k] > 0.3) low ??= $"{k} at {w.Now:0.0}: {p["low"]}"; }
                }
                // What was left behind on the ship floats by and is pulled in: that one thing, once, is no surprise.
                if (a && !hauled && LeftBehind(w.A["leg"]) is int left && left >= 0 && Words(Numbers(w.A["about"])).Contains(left.ToString())) { hauled = true; all = string.Join(" ", Words(all).Append(left.ToString()).OrderBy(int.Parse)); }
                string With(string x) => string.Join(" ", Words(Numbers(x)).Concat(Words(w.A["agreed"]).Where(y => y.EndsWith("T")).Select(y => y.TrimEnd('T'))).Distinct().OrderBy(int.Parse)); /* with what a crab is carrying */ if (a && (With(w.A["about"]) != all || Numbers(w.A["agreed"]) != all)) gone ??= $"at {w.Now:0.0}: was {all}\n   is     {w.A["about"]}\n   agreed {w.A["agreed"]}";
                // The host's word is what counts: its own hands never hold what it has agreed is the friend's.
                if (a) foreach (var (x, y) in Words(w.A["about"]).Zip(Words(w.A["agreed"]))) if (x.EndsWith("M") && y.EndsWith("F")) hands ??= $"at {w.Now:0.0}: {x} {y}";
                bool both = a && b && w.B["live"] == "True" && Words(w.A["about"]).Where(x => x.EndsWith("M")).Intersect(Words(w.B["about"]).Where(x => x.EndsWith("M"))).Any(); if (!both) since = -1; else { if (since < 0) since = w.Now; longest = Math.Max(longest, w.Now - since); }
            };
            // Every so often they stop, and everything must then be in the same place on both PCs.
            void Settled(string when)
            {
                Both("still 1"); w.For(8 + slow * 2); string a = w.A["about"], b = w.B["about"]; 
                // Something that drifts onto the raft in this very moment is news the friend hasn't had yet. Anything else stays wrong.
                if (a != Swapped(b)) { Console.WriteLine($"{at} {when}: not alike yet\n   host  {a}\n   guest {b}"); w.For(slow); a = w.A["about"]; b = w.B["about"]; }
                Check(a == Swapped(b), $"{at} {when}: the same things in the same hands\n   host  {a}\n   guest {b}"); Check(a == NoCrabs(w.A["agreed"]) && b == NoCrabs(w.B["agreed"]), $"{at} {when}: as agreed\n   host  {a} / {w.A["agreed"]}\n   guest {b} / {w.B["agreed"]}");
                Check(Sorted(w.A["cargo"]) == Sorted(w.B["cargo"]), $"{at} {when}: the raft holds the same\n   {w.A["cargo"]}\n   {w.B["cargo"]}"); Check(w.A["holds"] == w.B["friendholds"] && w.B["holds"] == w.A["friendholds"] || Sorted(w.A["holds"]) == w.B["friendholds"] && Sorted(w.B["holds"]) == w.A["friendholds"], $"{at} {when}: seen in their hands\n   {w.A["holds"]} / {w.B["friendholds"]}\n   {w.B["holds"]} / {w.A["friendholds"]}");
                var off = new List<float>(); Strewn(w, off); if (off.Count > 0 && off.Max() >= 0.5f) { w.For(slow); off.Clear(); Strewn(w, off); } /* laid ashore by the sea in this very moment: Places() sees to it that it lasts no longer */ Check(off.Count == 0 || off.Max() < 0.5f, $"{at} {when}: lying in the same place, {(off.Count == 0 ? 0 : off.Max()):0.00} m\n   {w.A["places"]}\n   {w.B["places"]}"); Clean(w.A, at + " " + when); Clean(w.B, at + " " + when); Both("still 0");
            }
            Check(w.For(420, () => w.A["part"] == "1" && w.B["part"] == "1"), at + ": they land"); Settled("on landing");
            // Both reach for the same thing in the same moment, or nearly. One gets it, and the other finds out.
            var rng = new Random(seed * 31 + go); int guests = 0, tries = 0;
            for (int k = 0; k < 8; k++)
            {
                Both("still 1"); Both("empty 0"); w.For(2 + slow); var loose = Words(w.A["agreed"]).Where(x => x.EndsWith("L")).Select(x => x.TrimEnd('L')).ToList(); if (loose.Count == 0) break; string n = loose[rng.Next(loose.Count)]; tries++;
                bool first = rng.Next(3) == 0; double gap = k < 3 ? 0 : rng.NextDouble() * (delay + jitter) * 1.5; (first ? w.A : w.B).Do("snatch " + n); if (gap > 0) w.For(gap); (first ? w.B : w.A).Do("snatch " + n);
                // And sometimes throws it or puts it down before the host's word has come.
                if (k % 3 == 1) { w.For(rng.NextDouble() * delay); w.B.Do("empty " + k % 2); }
                w.For(1 + slow); bool x = Words(w.A["about"]).Contains(n + "M"), y = Words(w.B["about"]).Contains(n + "M"); if (y) guests++; Check(!(x && y) && (k % 3 == 1 || x || y), $"{at}: number {n} is one captain's, {x} {y}\n   {w.A["about"]}\n   {w.B["about"]}"); if (k % 4 == 3) Settled("after reaching for " + n);
            }
            Both("empty 0"); Both("still 0"); Both("gather 1"); Both("astray 1");
            for (int k = 0; k < 3; k++) { w.For(12 + seed % 5); Settled("after a while"); }
            // Somebody goes with their arms full, at any moment, and comes back.
            foreach (string how in new[] { "cut", "leave", "cut" })
            {
                bool full = w.For(40, () => w.B["holds"] != ""); w.For((seed * 7 + go * 3) % 10 * 0.13); string had = w.B["about"]; if (how == "cut") w.Cut(); else w.B.Do("leave"); w.For(how == "cut" ? 10 : 2); Check(w.B["state"] == "Title" && w.A["state"] == "Sea", $"{at} {how}: {w.B["state"]} {w.A["state"]}"); Check(!w.A["agreed"].Contains('F') && !w.A["about"].Contains('F'), $"{at} {how}: what they held is there for the taking\n   {w.A["about"]}\n   {w.A["agreed"]}");
                w.For(8); Clean(w.A, at + " " + how); Clean(w.B, at + " " + how); { var loose = Words(w.A["agreed"]).Where(x => x.EndsWith("L")).Select(x => x.TrimEnd('L')).ToList(); if (loose.Count > 0) { w.A.Do("still 1"); w.A.Do("empty 0"); w.For(1); loose = Words(w.A["agreed"]).Where(x => x.EndsWith("L")).Select(x => x.TrimEnd('L')).ToList(); string n = loose[rng.Next(loose.Count)]; w.A.Do("snatch " + n); w.For(0.3); Check(Words(w.A["agreed"]).Contains(n + "M") && Words(w.A["about"]).Contains(n + "M"), $"{at} {how}: the host alone can still take {n}: {w.A["agreed"]}"); w.A.Do("still 0"); } } if (how == "cut") w.Rejoin(); else w.B.Do("join"); Check(w.For(15 + slow * 2, () => w.B["state"] == "Sea"), $"{at} {how}: and comes back, {w.B["phase"]} {w.B["state"]}"); w.For(1 + slow); Settled("back after a " + how); w.B.Do("again"); w.For(6);
            }
            Both("astray 0"); w.For(45); Settled("in the end");
            Check(twice == null, $"{at}: nothing is there twice: {twice}"); Check(gone == null, $"{at}: nothing is lost and nothing added: {gone}"); Check(low == null, $"{at}: nothing under the ground: {low}"); Check(hands == null, $"{at}: never held against the agreement: {hands}"); Check(longest < 0.25 + delay * 2.5 + jitter * 2 + (loss > 0 ? loss * 10 : 0), $"{at}: one pair of hands, {longest:0.00} s at most before the other hears no");
            Check(stays == null, $"{at}: a thing lies in one place, {bound:0.00} s at most before the other hears of it: number {stays}"); if (talk) Console.WriteLine($"{at}: in two places for {longApart:0.00} s at most ({bound:0.00} allowed): {last}");
            if (talk) Console.WriteLine($"{at}: {looks} looks, {Words(w.A["meant"]).Length} washed up, {guests} of {tries} snatched by the guest, now {Words(w.A["about"]).Count(x => x.EndsWith("A"))} of them aboard; host {w.A["gathered"]}, guest {w.B["gathered"]}; in two hands for {longest * 1000:0} ms at most while asking; under the ground {deepest * 1000:0} ms at most; {w.B["netinfo"]}");
            w.Always = () => { }; Both("gather 0"); w.A.Do(go == 0 ? "restart" : "title");
            if (go == 0) { Check(w.For(1 + slow * 2, () => w.B["state"] != "Sea" && w.A["state"] != "Sea"), at + ": back to the ship"); foreach (var p in new[] { w.A, w.B }) Check(Words(p["items"]).Length + Words(p["sunk"]).Length >= 26, $"{at}: the ship has all its things again: {p["items"]} / {p["sunk"]}"); }
            w.For(1 + slow * 2); Check((go == 0 ? w.A["state"] == "Prelude" || w.A["state"] == "Scramble" : w.A["state"] == "Title") && w.B["state"] == w.A["state"], $"{at}: and away, {w.A["state"]} {w.B["state"]}"); Clean(w.A, at + " after"); Clean(w.B, at + " after");
        }
    }

    /// "One up, one down": two digging, together and apart, and what is in the chest.
    static readonly int Shovel = Ahoy.ItemCatalog.All.FindIndex(d => d.Id == "shovel");
    static void Digs(int seed, bool talk)
    {
        double delay = 0.01 + 0.03 * (seed % 4), jitter = 0.02 * (seed % 3), loss = 0.02 * (seed % 3); if (seed % 5 == 4) { delay = 0.12; jitter = 0.1; loss = 0.12; }
        var w = new Pair(seed + 1500, "early", "early", delay, jitter, loss); string at = $"digs {seed} ({delay * 1000:0}+{jitter * 1000:0} ms, {loss * 100:0}% lost)"; double slow = 0.3 + delay * 4 + jitter * 3 + loss * 12;
        void Both(string s) { w.A.Do(s); w.B.Do(s); }
        w.For(1); Both("sea"); Both("cairns"); w.Connect(); if (!Check(w.For(20, () => w.A["phase"] == "Together" && w.B["phase"] == "Together"), at + ": they meet")) return; w.For(1); w.A.Do("begin");
        Check(w.For(110, () => w.A["state"] == "Haul" && w.B["state"] == "Haul"), at + ": at the haul"); w.For(1.5 + slow); Both("again"); w.A.Do("sail"); Check(w.For(420, () => w.A["part"] == "1" && w.B["part"] == "1"), at + ": they land"); Both("still 1"); w.For(3 + slow);
        string right = w.A["right"]; Check(right != "" && right == w.B["right"], $"{at}: the chest is under the same cairn, {right} {w.B["right"]}"); if (right == "") return; int r = int.Parse(right), other = (r + 1) % 12, third = (r + 2) % 12, before = Words(w.A["about"]).Length;
        int Dug(Pc p, int n) => int.Parse(Words(p["dug"])[n]);
        double Time(int n) { double from = w.Now; Check(w.For(12 + slow, () => Dug(w.A, n) >= 100), $"{at}: cairn {n} comes off, {w.A["dug"]}"); double took = w.Now - from; Check(w.For(1 + slow, () => Dug(w.B, n) >= 100), $"{at}: and the friend sees it, {w.B["dug"]}"); return took; }
        w.B.Do("dig " + other); double guest = Time(other); w.B.Do("dig -1"); w.For(1);
        w.A.Do("dig " + third); double host = Time(third); w.A.Do("dig -1"); w.For(1); Check(Words(w.A["about"]).Length == before, at + ": nothing under the others");
        // With the shovel in the hands it goes three times as fast, for either of them.
        if (!w.A["about"].Contains(Shovel + "L")) w.A.Do("spade"); w.For(1 + slow); before = Words(w.A["about"]).Length;
        w.B.Do("snatch " + Shovel); w.For(1 + slow); Check(Words(w.A["about"]).Contains(Shovel + "F"), $"{at}: the guest has the shovel, {w.A["about"]}"); w.B.Do("dig " + (r + 3) % 12); double guestDigs = Time((r + 3) % 12); w.B.Do("dig -1"); w.B.Do("empty 0"); w.For(1 + slow);
        w.A.Do("snatch " + Shovel); w.For(1 + slow); Check(Words(w.A["about"]).Contains(Shovel + "M"), $"{at}: the host has the shovel, {w.A["about"]}"); w.A.Do("dig " + (r + 4) % 12); double hostDigs = Time((r + 4) % 12); w.A.Do("dig -1"); w.A.Do("empty 0"); w.For(1 + slow);
        Check(guestDigs > 1.3 && hostDigs > 1.3 && guestDigs < 1.5 + 1 + slow && hostDigs < 1.5 + 0.8 && Words(w.A["about"]).Length == before, $"{at}: with the shovel: guest {guestDigs:0.0}, host {hostDigs:0.0} s");
        // Half way the friend's line goes dead. What is dug stays dug, and they see that when they are back.
        Both("dig " + r); w.For(8, () => Dug(w.A, r) >= 30); Check(Dug(w.A, r) >= 30, at + ": two at one"); w.Cut(); w.A.Do("dig -1"); w.For(10); int half = Dug(w.A, r); Check(half >= 30 && half < 100, $"{at}: it stops when nobody digs, {half}"); w.B.Do("dig -1"); w.Rejoin(); Check(w.For(15 + slow * 2, () => w.B["state"] == "Sea"), at + ": back"); w.B.Do("still 1"); w.For(3 + slow); Check(w.A["dug"] == w.B["dug"], $"{at}: as it was left\n   {w.A["dug"]}\n   {w.B["dug"]}");
        Both("dig " + r); double both = Time(r) / (1 - half / 100.0); Both("dig -1"); w.For(2 + slow);
        string a = w.A["about"], b = w.B["about"]; Check(Words(a).Length == before + 1 && a == Swapped(b), $"{at}: one thing in the chest, the same on both\n   host  {a}\n   guest {b}"); Check(a == NoCrabs(w.A["agreed"]) && b == NoCrabs(w.B["agreed"]), at + ": as agreed"); var off = new List<float>(); Strewn(w, off); Check(off.Count > 0 && off.Max() < 0.5f, $"{at}: in the same place, {off.DefaultIfEmpty().Max():0.00} m");
        Check(guest < 4.5 + 1 + slow && host < 4.5 + 0.8 && both < 2.25 + 1.2 + slow * 2, $"{at}: how long it takes: guest {guest:0.0}, host {host:0.0}, both {both:0.0} s"); w.B.Do("leave"); w.For(2); w.B.Do("join"); Check(w.For(15 + slow * 2, () => w.B["state"] == "Sea"), at + ": and again"); w.B.Do("still 1"); w.For(4 + slow); Check(Swapped(w.B["about"]) == w.A["about"] && Words(w.A["about"]).Length == before + 1, $"{at}: the chest gives once\n   {w.A["about"]}\n   {w.B["about"]}");
        Clean(w.A, at); Clean(w.B, at); w.A.Do("title"); w.For(1 + slow * 2); Clean(w.A, at + " after"); Clean(w.B, at + " after"); if (talk) Console.WriteLine($"{at}: one cairn takes the guest {guest:0.0} s, the host {host:0.0} s, both {both:0.0} s; with the shovel {guestDigs:0.0} and {hostDigs:0.0} s");
    }

    /// Growth across the way: whoever cuts, it falls on both, and stays down.
    static void Growths(int seed)
    {
        double delay = 0.01 + 0.03 * (seed % 4), jitter = 0.02 * (seed % 3), loss = 0.02 * (seed % 3); var w = new Pair(seed + 1700, "early", "early", delay, jitter, loss); string at = $"growth {seed} ({delay * 1000:0}+{jitter * 1000:0} ms, {loss * 100:0}% lost)"; double slow = 0.3 + delay * 4 + jitter * 3 + loss * 12;
        void Both(string s) { w.A.Do(s); w.B.Do(s); } string Of(Pc p, int n) => Words(p["growth"])[n]; void Are(int n, string what, string when) => Check(w.For(1 + slow, () => Of(w.A, n) == what && Of(w.B, n) == what), $"{at}: {when}, {what} on both: {w.A["growth"]} | {w.B["growth"]}");
        w.For(1); Both("sea"); w.Connect(); if (!Check(w.For(20, () => w.A["phase"] == "Together" && w.B["phase"] == "Together"), at + ": they meet")) return; w.For(1); w.A.Do("begin");
        Check(w.For(110, () => w.A["state"] == "Haul" && w.B["state"] == "Haul"), at + ": at the haul"); w.For(1.5 + slow); Both("again"); w.A.Do("sail"); Check(w.For(420, () => w.A["part"] == "1" && w.B["part"] == "1"), at + ": they land"); Both("still 1"); w.For(3 + slow);
        if (!Check(Words(w.A["growth"]).Length == 6 && w.A["growth"] == w.B["growth"], $"{at}: six growths, {w.A["growth"]} | {w.B["growth"]}")) return; string whole = w.A["growth"]; Check(whole == "3S 3S 3S 3S 3S 3S", at + ": all whole, " + whole);
        w.A.Do("cut 0 1 away"); Check(w.A["hit"] == "False", at + ": nothing cut facing away"); w.For(0.5 + slow); Are(0, "3S", "untouched");
        for (int i = 2; i >= 0; i--) { w.B.Do("cut 1"); Check(w.B["hit"] == "True", at + ": the guest cuts"); w.For(0.5); Are(1, i + (i > 0 ? "S" : "O"), "cut by the guest"); } w.B.Do("cut 1"); Check(w.B["hit"] == "False", at + ": nothing left to cut");
        w.A.Do("cut 2 -1"); w.For(0.5); w.B.Do("cut 2"); w.For(0.5); w.A.Do("cut 2"); w.For(0.5); Are(2, "0O", "cut from both sides"); Both("cut 3"); w.For(0.5); Both("cut 3"); w.For(0.5); Are(3, "0O", "cut at once by both");
        // While the friend is away it goes on, and they find it as it is.
        w.A.Do("cut 4"); w.For(0.5 + slow); w.B.Do("leave"); w.For(2); w.A.Do("cut 5"); w.For(0.5); w.A.Do("cut 4"); w.For(0.5); w.A.Do("cut 4"); w.For(1); w.B.Do("join"); Check(w.For(15 + slow * 2, () => w.B["state"] == "Sea"), at + ": back"); w.B.Do("still 1"); w.For(4 + slow);
        Check(w.A["growth"] == "3S 0O 0O 0O 0O 2S" && w.B["growth"] == w.A["growth"], $"{at}: as it was left, {w.A["growth"]} | {w.B["growth"]}"); Clean(w.A, at); Clean(w.B, at);
    }
}
