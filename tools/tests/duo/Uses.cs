using System;
using System.Linq;

// What is left in a tin, a net, a cask and a jug, with two at it: the same on both PCs wherever the thing goes, nobody eats what they don't hold, and an emptied tin is gone for both.
static partial class Program
{
    static void Uses(int seed, bool talk)
    {
        double delay = 0.01 + 0.03 * (seed % 4), jitter = 0.02 * (seed % 3), loss = 0.02 * (seed % 3); if (seed % 5 == 4) { delay = 0.12; jitter = 0.1; loss = 0.12; }
        var w = new Pair(seed + 2700, "early", "early", delay, jitter, loss); string at = $"use {seed} ({delay * 1000:0}+{jitter * 1000:0} ms, {loss * 100:0}% lost)"; double slow = 0.3 + delay * 4 + jitter * 3 + loss * 12;
        void Both(string s) { w.A.Do(s); w.B.Do(s); }
        w.For(1); Both("sea"); w.Connect(); if (!Check(w.For(20, () => w.A["phase"] == "Together" && w.B["phase"] == "Together"), at + ": they meet")) return; w.For(1); w.A.Do("begin");
        Check(w.For(110, () => w.A["state"] == "Haul" && w.B["state"] == "Haul"), at + ": at the haul"); Both("using 1"); w.For(1.5 + slow); Both("again"); w.A.Do("sail"); Check(w.For(4 + slow * 2, () => w.A["state"] == "Sea" && w.B["state"] == "Sea"), at + ": at sea"); Both("still 1"); w.For(2 + slow);
        var cargo = Words(w.A["cargo"]); var ids = new[] { "hardtack", "limes", "water", "rum" }; int tried = 0; bool loose = false;
        string cask = w.A["number water"];
        // Loose water aboard is poured into a cask that comes back, so for the cask it is all the water there is that counts.
        int Left(Pc p, int k) { var l = Words(p["left"]); return k == 2 && !loose ? int.Parse(l[4]) + (Words(p["about"]).Contains(cask + "A") ? 0 : int.Parse(l[2])) : int.Parse(l[k]); }
        // And they pull water in on the way, so there may be more of it than there was, never less.
        bool Same(int k, ref int had) { w.For(slow, () => Left(w.A, k) == Left(w.B, k)); int a = Left(w.A, k), b = Left(w.B, k); bool ok = a == b && (a == had || k == 2 && a > had); had = a; return ok; }
        int Cask(Pc p) => int.Parse(Words(p["left"])[2]);
        for (int k = 0; k < 4; k++)
        {
            if (!cargo.Contains(ids[k])) continue; tried++; string n = w.A["number " + ids[k]]; int had = Left(w.A, k); Check(had > 0 && had == Left(w.B, k), $"{at}: {ids[k]}, the same on both, {w.A["left"]} / {w.B["left"]}");
            foreach (var (me, him) in new[] { (w.A, w.B), (w.B, w.A) })
            {
                w.A.Do("need 0.7"); if (me == w.B) { me.Do("eat " + n); w.For(1 + slow); Check(Same(k, ref had), $"{at}: the {me.Name} doesn't hold the {ids[k]} and gets nothing"); }
                me.Do("take " + n); w.For(1 + slow); Check(Words(me["about"]).Contains(n + "M"), $"{at}: the {me.Name} takes the {ids[k]}"); Check(Same(k, ref had), $"{at}: taking it changes nothing, {w.A["left"]} / {w.B["left"]}, {had}");
                w.A.Do("need 0.7"); int inside = Cask(w.A); me.Do("eat " + n); w.For(1 + slow); had--; if (k == 2) Check(Cask(w.A) == inside - 1 && Cask(w.B) == inside - 1, $"{at}: one less in the cask, {inside} to {w.A["left"]} / {w.B["left"]}"); Check(Same(k, ref had), $"{at}: one less for both, {w.A["left"]} / {w.B["left"]}, {had}");
                me.Do("stow"); w.For(1.5 + slow); Check(Same(k, ref had), $"{at}: back on the raft the same, {w.A["left"]} / {w.B["left"]}, {had}");
            }
            // To the last of it.
            var last = seed % 2 == 0 ? w.A : w.B; last.Do("take " + n); w.For(1 + slow); loose = true; for (int i = 0, m = Left(w.A, k); i < m; i++) { w.A.Do("need 0.7"); last.Do("eat " + n); w.For(1.3 + slow); }
            w.For(2 + slow); Check(Left(w.A, k) == 0 && Left(w.B, k) == 0, $"{at}: {ids[k]} empty, {w.A["left"]} / {w.B["left"]}"); bool goes = k < 2; foreach (var p in new[] { w.A, w.B }) Check(Words(Numbers(p["about"])).Contains(n) != goes, $"{at}: the empty {ids[k]} {(goes ? "is gone" : "stays")} for the {p.Name}, {p["about"]}"); Check(goes ? last["holds"] == "" : last["holds"] != "", $"{at}: in the hands: {last["holds"]}");
            last.Do("stow"); w.For(1.5 + slow); Check(k == 2 ? w.A["left"] == w.B["left"] : Left(w.A, k) == 0 && Left(w.B, k) == 0, $"{at}: empty stays empty on the raft, {w.A["left"]} / {w.B["left"]}"); loose = false; string x = w.A["about"], y = w.B["about"]; Check(x == Swapped(y) && x == w.A["agreed"], $"{at}: the same things in the same hands\n   {x}\n   {y}\n   {w.A["agreed"]}");
        }
        if (cargo.Contains("lantern"))
        {
            tried++; string n = w.A["number lantern"]; foreach (var (me, him) in new[] { (w.A, w.B), (w.B, w.A) })
            { me.Do("take " + n); w.For(1 + slow); foreach (string on in new[] { "0", "1", "0" }) { me.Do("lamp " + on); Check(w.For(slow + 0.3, () => him["lit"] == me["lit"]) && me["lit"] == (on == "1" ? "True" : "False"), $"{at}: the {me.Name}'s lantern {on} is seen by the friend, {him["lit"]}"); } me.Do("stow"); w.For(1.5 + slow); Check(him["lit"] == "False", at + ": out on the raft too"); }
        }
        // The friend goes and comes back: the host's word again.
        if (seed % 2 == 0) { w.Cut(); w.For(10); w.Rejoin(); Check(w.For(15 + slow * 2, () => w.B["state"] == "Sea"), at + ": and back"); w.For(1 + slow); Check(w.A["left"] == w.B["left"], $"{at}: back again, the same, {w.A["left"]} / {w.B["left"]}"); }
        Clean(w.A, at); Clean(w.B, at); if (talk) Console.WriteLine($"{at}: {tried} kinds tried of {string.Join(" ", cargo)}");
    }
}
