using System;
using System.Linq;

// Taking things off the raft at sea and ashore, and putting them back, with two at it: never in two pairs of hands, never twice, never gone, and packed alike on both.
static partial class Program
{
    /// The same things, each within two centimetres.
    static bool Near(string a, string b)
    {
        var x = Words(a); var y = Words(b); if (x.Length != y.Length) return false;
        for (int i = 0; i < x.Length; i++) { var p = x[i].Split('@'); var q = y[i].Split('@'); if (p[0] != q[0] || p[1].Split(',').Zip(q[1].Split(',')).Any(k => Math.Abs(double.Parse(k.First) - double.Parse(k.Second)) > 0.02)) return false; }
        return true;
    }

    /// Without what a crab is carrying (T): it is in nobody's hands and still there to be had back.
    static string NoCrabs(string agreed) => string.Join(" ", Words(agreed).Where(x => !x.EndsWith("T")));

    static void Takes(int seed, bool talk)
    {
        double delay = 0.01 + 0.03 * (seed % 4), jitter = 0.02 * (seed % 3), loss = 0.02 * (seed % 3); if (seed % 5 == 4) { delay = 0.12; jitter = 0.1; loss = 0.12; }
        var w = new Pair(seed + 2100, "early", "early", delay, jitter, loss); string at = $"takes {seed} ({delay * 1000:0}+{jitter * 1000:0} ms, {loss * 100:0}% lost)"; double slow = 0.3 + delay * 4 + jitter * 3 + loss * 12; var rng = new Random(seed);
        void Both(string s) { w.A.Do(s); w.B.Do(s); }
        w.For(1); Both("sea"); if (seed % 2 == 1) Both("crewashore"); w.Connect(); if (!Check(w.For(20, () => w.A["phase"] == "Together" && w.B["phase"] == "Together"), at + ": they meet")) return; w.For(1); w.A.Do("begin");
        Check(w.For(110, () => w.A["state"] == "Haul" && w.B["state"] == "Haul"), at + ": at the haul"); string aboard = Numbers(string.Join(" ", Words(w.A["about"]).Where(x => x.EndsWith("A")))); int most = Words(aboard).Length; var first = Words(aboard);
        Both("using 1"); if (most > 0) { Both("take " + first[0]); w.For(1 + slow); Check(w.A["about"].Contains(first[0] + "A") && w.A["holds"] == "" && w.B["holds"] == "", at + ": not before they have sailed"); }
        w.For(1.5 + slow); Both("again"); w.A.Do("sail"); Check(w.For(4 + slow * 2, () => w.A["state"] == "Sea" && w.B["state"] == "Sea"), at + ": at sea"); w.For(2 + slow); if (!Check(most >= 2, $"{at}: something aboard, {most}")) return;
        bool hauled = false; string twice = null, gone = null; double next = 0; int missing = 0; string all = Numbers(w.A["about"]);
        w.Always = () => { if (w.Now < next) return; next = w.Now + 0.05; foreach (var p in new[] { w.A, w.B }) { if (p["state"] != "Sea") continue; var n = Words(Numbers(p["about"])); if (n.Distinct().Count() != n.Length) twice ??= $"{p.Name} {p["about"]}"; } if (w.A["state"] == "Sea" && !hauled && LeftBehind(w.A["leg"]) is int left && left >= 0 && Words(Numbers(w.A["about"])).Contains(left.ToString()) && !Words(all).Contains(left.ToString())) { hauled = true; all = string.Join(" ", Words(all).Append(left.ToString()).OrderBy(int.Parse)); } string With() => string.Join(" ", Words(Numbers(w.A["about"])).Concat(Words(w.A["agreed"]).Where(x => x.EndsWith("T")).Select(x => x.TrimEnd('T'))).Distinct().OrderBy(int.Parse)); if (w.A["state"] == "Sea" && With() is string now && now != all) { if (Words(all).All(x => Words(now).Contains(x))) { all = now; missing = 0; } /* washed up: the beach is laid out bit by bit, later on a busy machine */ else if (++missing > 6) gone ??= $"was {all}, is {w.A["about"]}"; } else missing = 0; }; // a crab letting go may take a moment to show
        void Settled(string when)
        {
            w.For(3 + slow * 3); string a = w.A["about"], b = w.B["about"]; if (a != Swapped(b)) { double from = w.Now; Console.WriteLine($"{at} {when}: not alike yet\n   host  {a} / {w.A["agreed"]}\n   guest {b} / {w.B["agreed"]}\n   {w.A["crew"]} | {w.A["arms"]} | {w.B["arms"]}"); w.For(3, () => w.A["about"] == Swapped(w.B["about"])); Console.WriteLine($"   after {w.Now - from:0.00} s: {w.A["about"] == Swapped(w.B["about"])}"); if (w.Now - from < slow) { a = w.A["about"]; b = w.B["about"]; } } /* a crab may take something in this very moment */ Check(a == Swapped(b), $"{at} {when}: the same things in the same hands\n   host  {a}\n   guest {b}"); Check(a == NoCrabs(w.A["agreed"]) && b == NoCrabs(w.B["agreed"]), $"{at} {when}: as agreed\n   {a} / {w.A["agreed"]}\n   {b} / {w.B["agreed"]}");
            if (!Near(w.A["packed"], w.B["packed"])) { double from = w.Now; w.For(3, () => Near(w.A["packed"], w.B["packed"])); if (talk) Console.WriteLine($"{at} {when}: alike after {w.Now - from:0.0} s more"); } // something was still finding its place
            Check(w.A["cargo"] == w.B["cargo"] && Near(w.A["packed"], w.B["packed"]), $"{at} {when}: packed alike\n   {w.A["packed"]}\n   {w.B["packed"]}\n   {w.A["order"]}\n   {w.B["order"]}"); Clean(w.A, at + " " + when); Clean(w.B, at + " " + when);
        }
        int raced = 0, guests = 0, took = 0;
        foreach (string where in new[] { "at sea", "ashore" })
        {
            if (where == "ashore") { Both("empty 0"); if (w.A["part"] == "2" || w.B["part"] == "2") Both("again"); /* they landed and left again meanwhile */ Check(w.For(420, () => w.A["part"] == "1" && w.B["part"] == "1"), $"{at}: they land, {w.A["whereabouts"]}"); Both("still 1"); w.For(3); all = Numbers(w.A["about"]); }
            for (int k = 0; k < 8; k++)
            {
                Both("stow"); w.For(1.5 + slow); var there = Words(w.A["agreed"]).Where(x => x.EndsWith("A")).Select(x => x.TrimEnd('A')).ToArray(); if (there.Length == 0) break; string n = there[rng.Next(there.Length)]; bool host = rng.Next(3) == 0; raced++;
                (host ? w.A : w.B).Do("take " + n); if (k > 2) w.For(rng.NextDouble() * (delay + jitter) * 1.5); (host ? w.B : w.A).Do("take " + n); w.For(1 + slow);
                bool x = Words(w.A["about"]).Contains(n + "M"), y = Words(w.B["about"]).Contains(n + "M"); Check(x != y, $"{at} {where}: number {n} is one captain's, {x} {y}\n   {w.A["about"]}\n   {w.B["about"]}"); if (y) guests++;
            }
            Settled(where + ", after racing");
            // Both paddling with something in hand, over and over, also a mere moment: each has their own again. Never the other's, never nobody's.
            Both("stow"); w.For(1.5 + slow); var lie = Words(w.A["agreed"]).Where(x => x.EndsWith("A")).Select(x => x.TrimEnd('A')).Where(x => Ahoy.ItemCatalog.Numbered(int.Parse(x)).Size != Ahoy.ItemSize.Pocket /* stays in the pocket when they kneel */).ToArray();
            if (lie.Length >= 2)
            {
                w.A.Do("take " + lie[0]); w.B.Do("take " + lie[^1]); w.For(1 + slow); bool Own(Pc p, string n) => Words(p["about"]).Contains(n + "M"); Check(Own(w.A, lie[0]) && Own(w.B, lie[^1]), $"{at} {where}: one each");
                for (int k = 0; k < 12; k++) { Both("kneel"); w.For(k % 3 == 0 ? 0.03 : k % 3 == 1 ? 0.3 : 1 + slow); Both("getup"); w.For(k % 2 == 0 ? 0.05 : 0.5); }
                w.For(1 + slow); Check(Own(w.A, lie[0]) && Own(w.B, lie[^1]), $"{at} {where}: after paddling each has their own, {w.A["about"]} / {w.B["about"]}"); Settled(where + ", after paddling");
                // The friend takes it off the cargo meanwhile: then it is theirs, once.
                w.A.Do("kneel"); w.For(1 + slow); w.B.Do("stow"); w.For(1 + slow); bool theirs = false; for (int k = 0; k < 3 && !theirs; k++) { w.B.Do("take " + lie[0]); w.For(1 + slow); theirs = Own(w.B, lie[0]) && Words(w.A["agreed"]).Contains(lie[0] + "F"); } /* on a bad line a grab may have to be tried again */ w.A.Do("getup"); w.For(1 + slow); Check(!Own(w.A, lie[0]) && Own(w.B, lie[0]), $"{at} {where}: taken meanwhile, it is the friend's, {w.A["about"]}"); Settled(where + ", taken meanwhile");
            }
            for (int k = 0; k < 40; k++) { var p = rng.Next(2) == 0 ? w.A : w.B; int what = rng.Next(5); if (what < 3) { p.Do("take " + first[rng.Next(first.Length)]); took++; } else if (what == 3) p.Do("stow"); else p.Do("empty " + (where == "at sea" ? 0 : rng.Next(2))); w.For(rng.NextDouble() * 0.5); }
            Settled(where + ", after a while");
            // The friend and a crab reach for the same thing: the friend has it, and it is still in the world on the host's PC.
            Both("stow"); w.For(1.5 + slow); if (Words(w.A["agreed"]).FirstOrDefault(x => x.EndsWith("A")) is string both) { w.A.Do("crabtoo " + both.TrimEnd('A')); Check(w.A["crabtoo"] == "True False", $"{at} {where}: the crab comes too late, {w.A["crabtoo"]}"); w.For(1 + slow); Check(Words(Numbers(w.A["about"])).Contains(both.TrimEnd('A')), $"{at} {where}: number {both} is gone from the host's PC: {w.A["about"]}"); Settled(where + ", after a crab came too late"); }
            // Going with full arms: what they had stays.
            Both("stow"); w.For(1.5 + slow); foreach (var n in first) w.B.Do("take " + n); w.For(0.05 + rng.NextDouble() * slow); if (seed % 2 == 0) w.Cut(); else w.B.Do("leave"); w.For(10); Check(w.A["state"] == "Sea" && Words(w.A["about"]).All(z => !z.EndsWith("F")), $"{at} {where}: nobody holds what they took with them, {w.A["about"]}");
            if (seed % 2 == 0) w.Rejoin(); else w.B.Do("join"); Check(w.For(15 + slow * 2, () => w.B["state"] == "Sea"), at + ": and back"); w.B.Do("using 1"); if (where == "ashore") w.B.Do("still 1"); Settled(where + ", back again");
        }
        Check(twice == null, $"{at}: nothing twice: {twice}"); Check(gone == null, $"{at}: nothing gone: {gone}"); string low = w.A["low"] + w.B["low"]; Check(low == "", $"{at}: nothing under the ground: {low}");
        if (talk) Console.WriteLine($"{at}: {most} aboard, {guests} of {raced} races to the guest, {took} more tries");
        w.Always = () => { }; w.A.Do("title"); w.For(1 + slow * 2); Clean(w.A, at + " after"); Clean(w.B, at + " after");
    }
}
