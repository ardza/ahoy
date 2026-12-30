using System;
using System.Linq;

// The map somebody draws, with two whole PCs: the charcoal and the bark, one sheet that is the same on both, whoever carries it; held open, taken out of the other's hands, left on the
// raft; and a friend who goes and comes back gets the whole of it.
static partial class Program
{
    static void Maps(int seed, bool talk)
    {
        double delay = 0.01 + 0.03 * (seed % 4), jitter = 0.02 * (seed % 3), loss = 0.02 * (seed % 3); if (seed % 5 == 4) { delay = 0.12; jitter = 0.1; loss = 0.12; }
        var w = new Pair(seed + 9100, "early", "early", delay, jitter, loss); string at = $"map {seed} ({delay * 1000:0}+{jitter * 1000:0} ms, {loss * 100:0}% lost)"; double slow = 0.4 + delay * 4 + jitter * 3 + loss * 12;
        void Both(string s) { w.A.Do(s); w.B.Do(s); }
        w.For(1); Both("sea"); w.A.Do("fires"); w.A.Do("makes"); w.Connect(); if (!Check(w.For(20, () => w.A["phase"] == "Together" && w.B["phase"] == "Together"), at + ": they meet")) return; w.For(1); w.A.Do("begin");
        Check(w.For(110, () => w.A["state"] == "Haul" && w.B["state"] == "Haul"), at + ": at the haul"); Both("using 1"); w.For(1.5 + slow); Both("again"); w.A.Do("sail"); if (!Check(w.For(4 + slow * 2, () => w.A["state"] == "Sea" && w.B["state"] == "Sea"), at + ": at sea")) return;
        Check(w.For(260, () => w.A["part"] == "1" && w.B["part"] == "1"), at + ": they get ashore"); w.For(3 + slow); Both("still 1"); Both("drop"); w.For(1 + slow);
        int coal = Ahoy.ItemCatalog.CharcoalNumber, bark = Ahoy.ItemCatalog.BarkNumber, map = Ahoy.ItemCatalog.MapNumber;
        bool Holds(Pc p, int n) => Words(p["about"]).Contains(n + "M"); bool Any(Pc p, int n) => Words(Numbers(p["about"])).Contains(n + ""); int Squares(Pc p) => p["chart"] == "none" ? 0 : int.Parse(p["chart"].Split(' ')[0]);
        void Same(string when) { w.For(3 + slow * 3, () => w.A["chart"] == w.B["chart"] && w.A["about"] == Swapped(w.B["about"])); Check(w.A["chart"] == w.B["chart"], $"{at} {when}: the same drawing: {w.A["chart"]} | {w.B["chart"]}"); Check(w.A["about"] == Swapped(w.B["about"]), $"{at} {when}: the same hands: {w.A["about"]} | {w.B["about"]}"); }
        var me = seed % 2 == 0 ? w.B : w.A; var other = me == w.A ? w.B : w.A; 
        Check(w.A["offers"] == "" && w.B["offers"] == "", $"{at}: nothing to be had yet: {w.A["offers"]} {w.B["offers"]}");

        // The fire burns down; then, and not before, there is charcoal in it.
        w.A.Do("chart way 0 30"); w.For(0.5); w.A.Do("chart fire"); w.For(1 + slow); me.Do("fire near"); w.For(1); Check(!me["offers"].Contains("charcoal"), at + ": not out of a burning fire"); w.For(150 + slow); me.Do("fire near"); w.For(1 + slow); Check(me["offers"] == "charcoal", $"{at}: charcoal, {me["offers"]}, {me["fire"]}");
        me.Do("chart ask 0"); other.Do("fire near"); other.Do("chart ask 0"); w.For(1 + slow * 2); Check(Holds(w.A, coal) != Holds(w.B, coal), $"{at}: one of them has it: {w.A["about"]} | {w.B["about"]}"); if (!Holds(me, coal)) { other.Do("drop"); w.For(1 + slow); me.Do("fetch " + coal); w.For(1 + slow); }
        Check(me["offers"] == "", at + ": and there is no more of it: " + me["offers"]);
        me.Do("chart tree"); w.For(1 + slow); Check(me["offers"] == "bark", $"{at}: bark, {me["offers"]}"); me.Do("chart ask 1"); w.For(1 + slow * 2); Check(Holds(me, bark) && Holds(me, coal), $"{at}: a sheet in one hand and charcoal in the other: {me["about"]}"); Same("the two");

        // Made. It starts with next to nothing and grows with whoever carries it, on both.
        Check(me["fits"] == "map", $"{at}: they go together: {me["fits"]}"); me.Do("chart make"); w.For(1 + slow * 2); Check(w.A["book"].Split(',').Contains("map") && w.B["book"].Split(',').Contains("map"), $"{at}: in the book of both, {w.A["book"]} {w.B["book"]}"); Check(Holds(me, map) && !Any(w.A, coal) && !Any(w.B, bark), $"{at}: the map: {me["about"]}"); w.For(2); Same("made"); Check(Squares(w.A) > 5 && Squares(w.A) < 500 && w.B["chart"].EndsWith("bark"), $"{at}: hardly begun: {w.A["chart"]}");
        int was = Squares(w.A); for (int k = 0; k <= 100; k += 10) { me.Do("chart way 2 " + k); w.For(0.6); } Same("walked"); Check(Squares(w.B) > was + 60, $"{at}: it has grown, {was} to {Squares(w.B)}");
        was = Squares(w.A); other.Do("chart top"); w.For(2); Check(Squares(w.A) == was, at + ": nothing from where the other stands"); me.Do("chart top"); w.For(2 + slow); Same("hilltop"); int top = Squares(w.A); Check(top > was + 150, $"{at}: from the hilltop, {was} to {top}");
        me.Do("chart spy 1"); w.For(9 + slow); me.Do("chart spy 0"); Same("spyglass"); Check(Squares(w.A) > top + 10, $"{at}: the glass sees further, {top} to {Squares(w.A)}");
        me.Do("chart place 0"); w.For(1.5 + slow); Same("a place"); Check((int.Parse(w.B["chart"].Split(' ')[2]) & 1) == 1, $"{at}: that place is on it: {w.B["chart"]}");

        // Held open, the other sees it, and takes it out of their hands. Only from open hands, and only from near by.
        me.Do("chart way 0 40"); w.For(0.5 + slow); other.Do("chart meet"); w.For(1 + slow); Check(!other["offers"].Contains("take"), at + ": not out of a pocket"); me.Do("chart open 1"); w.For(1 + slow * 2); Check(other["seen"] == "open", at + ": the other sees it open"); Check(other["offers"] == "take", $"{at}: and could take it: {other["offers"]}");
        other.Do("chart ask 2"); w.For(1 + slow * 2); me.Do("chart open 0"); Check(Holds(other, map) && !Holds(me, map), $"{at}: handed over: {other["about"]}"); Same("handed over"); was = Squares(w.A);
        for (int k = 0; k <= 100; k += 10) { other.Do("chart way 4 " + k); w.For(0.6); } Same("the other draws"); Check(Squares(w.A) > was, $"{at}: and goes on drawing, {was} to {Squares(w.A)}");

        // Left lying: no one draws. Gone and back again: all of it at once.
        other.Do("drop"); w.For(1.5 + slow); was = Squares(w.A); Both("chart place 1"); w.For(2); Check(Squares(w.A) == was, at + ": lying there it stays as it is"); w.Cut(); w.For(10); w.Rejoin(); Check(w.For(15 + slow * 2, () => w.B["state"] == "Sea"), at + ": the friend is back"); w.B.Do("still 1"); w.For(4 + slow * 2); Same("back again"); Check(Squares(w.B) == was, $"{at}: all of it: {was}, {Squares(w.B)}");
        w.A.Do("fetch " + map); w.For(1 + slow); Check(Holds(w.A, map), at + ": taken up again"); w.A.Do("aboard"); w.For(1 + slow); if (talk) Console.WriteLine($"{at}: {w.A["chart"]}; {w.A["about"]}");
        w.A.Do("title"); w.For(1 + slow * 2); Clean(w.A, at + " after"); Clean(w.B, at + " after");
    }
}
