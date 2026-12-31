using System;
using System.Collections.Generic;
using System.Linq;

// Making things with two whole PCs: one part each, both at once, two different things at once, taken down by the other, and a friend who goes and comes back.
static partial class Program
{
    static void Makes(int seed, bool talk)
    {
        double delay = 0.01 + 0.03 * (seed % 4), jitter = 0.02 * (seed % 3), loss = 0.02 * (seed % 3); if (seed % 5 == 4) { delay = 0.12; jitter = 0.1; loss = 0.12; }
        var w = new Pair(seed + 8100, "early", "early", delay, jitter, loss); string at = $"make {seed} ({delay * 1000:0}+{jitter * 1000:0} ms, {loss * 100:0}% lost)"; double slow = 0.4 + delay * 4 + jitter * 3 + loss * 12;
        void Both(string s) { w.A.Do(s); w.B.Do(s); }
        w.For(1); Both("sea"); w.A.Do("makes"); w.Connect(); if (!Check(w.For(20, () => w.A["phase"] == "Together" && w.B["phase"] == "Together"), at + ": they meet")) return; w.For(1); w.A.Do("begin");
        Check(w.For(110, () => w.A["state"] == "Haul" && w.B["state"] == "Haul"), at + ": at the haul"); Both("using 1"); w.For(1.5 + slow); Both("again"); w.A.Do("sail"); if (!Check(w.For(4 + slow * 2, () => w.A["state"] == "Sea" && w.B["state"] == "Sea"), at + ": at sea")) return; Both("still 1"); w.For(1 + slow);
        string twice = null; double next = 0; w.Always = () => { if (w.Now < next) return; next = w.Now + 0.05; foreach (var p in new[] { w.A, w.B }) { if (p["state"] != "Sea") continue; var n = Words(Numbers(p["about"])); if (n.Distinct().Count() != n.Length) twice ??= p.Name + " " + p["about"]; } };
        string On(Pc p, int n) { string x = Words(p["about"]).FirstOrDefault(k => k.TrimEnd('A', 'M', 'F', 'L', 'T') == n + ""); return x == null ? "-" : x.Substring((n + "").Length); }
        void Same(string when) { w.For(3 + slow * 3, () => w.A["about"] == Swapped(w.B["about"]) && w.A["made"] == w.B["made"]); string a = w.A["about"], b = w.B["about"]; Check(a == Swapped(b), $"{at} {when}: the same things in the same hands\n   host  {a}\n   guest {b}"); Check(w.A["made"] == w.B["made"], $"{at} {when}: the same is made\n   {w.A["made"]}\n   {w.B["made"]}"); }
        int No(string id) => Ahoy.ItemCatalog.All.FindIndex(d => d.Id == id); int cloth = No("sailcloth"), barrel = No("barrel"), rope = No("rope"), oar = No("oar"), blanket = No("blanket"), cutlass = No("cutlass");
        int branch = Ahoy.ItemCatalog.FirstBranch, vine = Ahoy.ItemCatalog.FirstVine, twisted = vine + 2, spear = vine + 3, torch = vine + 4, fish = Ahoy.ItemCatalog.FirstFish + 1;
        void Give(Pc p, int n) { w.A.Do($"make give {n} {(p == w.A ? 0 : 1)}"); w.For(1.5 + slow * 2, () => On(p, n) == "M"); Check(On(p, n) == "M", $"{at}: {n} in the {p.Name}'s hand, {p["about"]}"); }
        void Stand(Pc p, string where) { p.Do("make at " + where); w.For(0.3 + slow); }
        void Press(Pc p, string id) { bool ok = w.For(2 + slow * 2, () => p["fits"] == id); Check(ok, $"{at}: the {p.Name} would make {id}: {p["fits"]}; {p["about"]}"); p.Do("make press " + id); w.For(1 + slow * 2); }
        bool Rigged(int kind) => (Convert.ToUInt32(Words(w.A["made"])[1], 16) >> kind * 8 & 255) != 0; var me = seed % 2 == 0 ? w.B : w.A; var other = me == w.A ? w.B : w.A;

        // One part each. Whoever hasn't the cloth has the barrel, and either may do it.
        Stand(me, "-0.5 0"); Stand(other, "0.5 0"); Both("drop"); w.For(1 + slow); Give(me, cloth); Give(other, barrel); Stand(me, "-0.5 0"); Stand(other, "0.5 0"); Press(seed % 3 == 0 ? other : me, "rain_catcher"); Same("one part each"); Check(Rigged(0) && On(w.B, cloth) == "-" && On(w.B, barrel) == "A", $"{at}: it stands, and nobody has cloth or barrel: {w.B["about"]}");
        // Both take it down at once.
        me.Do("make down 0"); other.Do("make down 0"); w.For(1 + slow * 2); Same("down again"); Check(!Rigged(0) && On(w.A, cloth) == "A" && On(w.A, barrel) == "A", $"{at}: it's two things again: {w.A["about"]}");

        // The same thing twice at once: one float, and one of everything.
        w.A.Do("make lose " + cloth); Give(me, barrel); Give(other, rope); Stand(me, "-0.5 0"); Stand(other, "0.5 0"); w.For(2 + slow, () => me["fits"] == "float" && other["fits"] == "float"); Check(me["fits"] == "float" && other["fits"] == "float", $"{at}: either could: {me["fits"]} {other["fits"]}"); me.Do("make press float"); other.Do("make press float"); w.For(1 + slow * 2); Same("both at once"); Check(Rigged(1) && On(w.A, barrel) == "-" && On(w.A, rope) == "-", $"{at}: one float: {w.A["about"]}");

        // Two different things at once.
        Give(me, oar); Give(other, branch); w.A.Do("make stow " + blanket); w.A.Do("make stow " + cutlass); w.For(1 + slow); Stand(me, "-0.3 0.2"); Stand(other, "0.6 -0.3"); w.For(1 + slow); string mine = me["fits"], theirs = other["fits"]; me.Do("make press " + mine); other.Do("make press " + theirs); w.For(1 + slow * 2); Same("two things at once");
        Check(mine == "blanket_sail" && Rigged(2) && On(w.B, oar) == "-", $"{at}: the sail is up ({mine}): {w.B["about"]}"); Check(theirs == "spear" && On(other, spear) == "M" || theirs == "torch" && On(other, torch) == "M" || On(other, branch) == "M", $"{at}: and the other has theirs ({theirs}): {other["about"]}"); Check(On(w.A, branch) == "-" != (On(other, branch) == "M"), at + ": the branch is in it, or still in the hand if the cloth went into the sail");
        // Bait on the end of a rope that somebody twisted.
        Both("drop"); w.For(1 + slow); w.A.Do("make down 1"); Give(me, vine); Give(other, vine + 1); Stand(me, "-0.4 0"); Stand(other, "0.4 0"); Press(me, "rope"); Same("rope"); Check(On(me, twisted) == "M" && On(w.A, vine) == "-" && On(w.A, vine + 1) == "-", $"{at}: a rope from two vines: {me["about"]}");
        Give(other, fish); Stand(me, "-0.4 0"); Stand(other, "0.4 0"); Press(other, "shark_lure"); Same("the lure"); Check(Rigged(3) && On(w.B, fish) == "-" && On(w.B, twisted) == "-", $"{at}: it is over the stern: {w.B["about"]}");

        // What doesn't fit, or isn't there, comes to nothing.
        string was = w.A["about"], made = w.A["made"]; for (int k = 0; k < 12; k++) { me.Do("make force " + k); w.For(0.05); } me.Do("make force 250"); me.Do("make down 1"); me.Do("make down 77"); w.For(1 + slow * 2); Same("nonsense"); Check(w.A["made"] == made, $"{at}: nonsense makes nothing: {made} to {w.A["made"]}"); Check(Words(Numbers(was)).All(x => Words(Numbers(w.A["about"])).Contains(x)), $"{at}: and loses nothing\n   {was}\n   {w.A["about"]}");

        // Gone and back again; both know what was made.
        w.Cut(); w.For(10); Check(w.A["state"] == "Sea", at + ": the host goes on"); w.Rejoin(); Check(w.For(15 + slow * 2, () => w.B["state"] == "Sea"), at + ": the friend is back"); w.B.Do("still 1"); w.For(5 + slow); Same("back again"); Check(Rigged(2) && Rigged(3), at + ": and it all still stands: " + w.B["made"]);
        w.For(1); Check(w.A["book"] == w.B["book"] && w.A["book"].Contains("shark_lure") && w.A["book"].Contains("float"), $"{at}: the same in both books: {w.A["book"]} | {w.B["book"]}");
        // Let go of while it is being used, and ashore.
        Check(w.For(260, () => w.A["part"] == "1" && w.B["part"] == "1"), at + ": they get ashore"); w.For(2 + slow); Same("ashore"); Check(w.For(30, () => On(w.A, vine) == "L" || On(w.A, branch + 1) == "L"), $"{at}: something to gather lies there: {w.A["about"]}");
        int lies = On(w.A, branch + 1) == "L" ? branch + 1 : branch + 2; if (On(w.A, lies) == "L") { Both("drop"); w.For(1 + slow); Give(me, cutlass); me.Do("make by " + lies); w.For(0.5 + slow); if (On(w.A, spear) == "-") { Press(me, "spear"); Same("a spear ashore"); Check(On(me, spear) != "-" && On(me, cutlass) != "-" && On(me, lies) == "-", $"{at}: blade and spear: {me["about"]}"); } }
        Check(twice == null, $"{at}: nothing twice: {twice}"); if (talk) Console.WriteLine($"{at}: {w.A["made"]}; {w.A["about"]}");
        w.Always = () => { }; w.A.Do("title"); w.For(1 + slow * 2); Clean(w.A, at + " after"); Clean(w.B, at + " after");
    }
}
