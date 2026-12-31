using System;
using System.Linq;

// One whole game with every part switched on as it ships and nothing else: off the ship, across, ashore, rope, fire, charcoal, bark, map, the raft mended, off again and on to the open sea.
// For one PC and for two. Nobody is given anything: what is used is what the haul and the island have. "DuoTests whole [alone|two] [from] [to]".
static partial class Program
{
    static void Whole(int seed, bool two, bool talk)
    {
        double delay = two ? 0.01 + 0.03 * (seed % 3) : 0, loss = two ? 0.02 * (seed % 3) : 0, slow = 0.4 + delay * 4 + loss * 12; string at = (two ? "two " : "alone ") + seed; Pair w = null; Pc a, b; double now = 0;
        if (two) { w = new Pair(seed + 12000, "early", "early", delay, delay * 0.4, loss); a = w.A; b = w.B; } else a = b = new Pc("solo", "early", 71 + seed, 5, 1 / 60d, () => false, x => 0, (d, n, r) => { });
        bool For(double s, Func<bool> until = null) { if (two) { if (until != null) return w.For(s, until); w.For(s); return true; } for (double t = 0; t < s; t += a.Step) { a.Frame(a.Step); now += a.Step; if (until != null && until()) return true; } return until == null; }
        var all = two ? new[] { a, b } : new[] { a }; void Both(string s) { foreach (var p in all) p.Do(s); }
        bool Holds(Pc p, int n) => Words(p["about"]).Contains(n + "M"); bool Any(int n) => all.Any(p => Words(Numbers(p["about"])).Contains(n + "")); void Step(string what) { if (talk) Console.WriteLine($"{at}: {what}; {a["legtime"]} s; {a["about"]}; {a["hull"]}"); }
        void Once(string when) { For(two ? 2 + slow * 3 : 0.2, () => !two || a["about"] == Swapped(b["about"])); if (two) Check(a["about"] == Swapped(b["about"]), $"{at} {when}: the same things in the same hands\n   {a["about"]}\n   {b["about"]}"); foreach (var p in all) { var n = Words(Numbers(p["about"])); Check(n.Distinct().Count() == n.Length, $"{at} {when}: nothing twice: {p["about"]}"); } }
        bool Get(Pc p, int n, string what) { for (int go = 0; go < 4 && !Holds(p, n); go++) { bool lies = Words(p["about"]).Contains(n + "A"); if (lies) p.Do("aboard"); For(0.2); p.Do((lies ? "take " : "fetch ") + n); For(0.6 + slow * 2, () => Holds(p, n)); } For(0.5); return Check(Holds(p, n), $"{at}: {what} in hand: {p["about"]}"); }
        int log = Ahoy.ItemCatalog.All.Count, vine = Ahoy.ItemCatalog.FirstVine, coal = Ahoy.ItemCatalog.CharcoalNumber, bark = Ahoy.ItemCatalog.BarkNumber, map = Ahoy.ItemCatalog.MapNumber;

        For(1); Both("sea"); if (two) { w.Connect(); if (!Check(For(20, () => a["phase"] == "Together" && b["phase"] == "Together"), at + ": they meet")) return; For(1); a.Do("begin"); } else a.Do("solo");
        if (!Check(For(110, () => all.All(p => p["state"] == "Haul")), at + ": off the ship, " + a["state"])) return; Check(a["survived"] == "True" && a["cansail"] == "True", at + ": they got away: " + a["ending"]); Step("haul " + a["cargo"]);
        For(1.5 + slow); Both("using 1"); Both("again"); Both("gather 0"); a.Do("sail"); if (!Check(For(4 + slow * 2, () => all.All(p => p["state"] == "Sea")), at + ": at sea")) return;
        Check(For(420, () => all.All(p => p["part"] == "1")), $"{at}: ashore, {a["isle"]} m off, {a["hull"]}"); Both("still 1"); Both("drop"); For(3 + slow); Step("ashore"); Check(all.All(p => p["hull"] == a["hull"] || p["hull"].Split(" water")[0] == a["hull"].Split(" water")[0]), at + ": the same raft");
        Check(For(60, () => Enumerable.Range(0, 5).All(k => Any(log + k)) && Any(vine) && Any(vine + 1) && Words(a["meant"]).All(x => Any(int.Parse(x)))), $"{at}: the island is laid out: {a["about"]} meant {a["meant"]}"); Once("ashore");
        var me = b; var other = a;

        // Rope from two vines.
        Get(me, vine, "a vine"); Get(me, vine + 1, "the other"); For(0.5); string rope = me["fits"]; Check(rope == "rope", at + ": the vines go together: " + rope); me.Do("make press rope"); For(1.5 + slow * 2, () => !Any(vine)); Check(!Any(vine) && !Any(vine + 1), at + ": and are used up: " + me["about"]);
        int coil = Words(me["about"]).Where(x => x.EndsWith("M")).Select(x => int.Parse(x.TrimEnd('M'))).FirstOrDefault(x => Ahoy.ItemCatalog.Numbered(x).Id == "rope", -1); Check(coil >= 0, $"{at}: a rope in hand: {me["about"]}"); Once("rope"); Step("rope " + coil); Both("drop"); For(0.6 + slow);

        // A fire of what lies on the beach, rubbed alight.
        Get(other, log, "driftwood"); other.Do("fire ground 1"); For(0.5); Check(other["job"] == "Lay", at + ": would lay a fire: " + other["job"]); other.Do("fire press Lay"); For(1 + slow * 2); other.Do("fire near"); For(1); Check(other["job"] == "Light", at + ": would light it: " + other["job"]);
        Check(For(12, () => { other.Do("fire rub"); return a["fire"].StartsWith("True True"); }), at + ": it burns: " + a["fire"]); Once("fire"); Step("fire " + a["fire"]);

        // It burns down, and there is charcoal; with a sheet of bark, a map.
        Check(For(240, () => { me.Do("fire near"); return me["offers"].Contains("charcoal"); }), $"{at}: charcoal: {me["offers"]} {me["fire"]}"); For(0.5 + slow); for (int go = 0; go < 4 && !Holds(me, coal); go++) { me.Do("chart ask 0"); For(1 + slow * 2); } Check(Holds(me, coal), $"{at}: charcoal in hand: {me["about"]}");
        me.Do("chart tree"); For(1 + slow); for (int go = 0; go < 4 && !Holds(me, bark); go++) { me.Do("chart ask 1"); For(1 + slow * 2); } Check(Holds(me, bark), $"{at}: bark in hand: {me["about"]} {me["offers"]}"); Check(me["fits"] == "map", at + ": they go together: " + me["fits"]); me.Do("chart make"); For(1.5 + slow * 2, () => Holds(me, map)); Check(Holds(me, map) && !Any(coal) && !Any(bark), $"{at}: a map: {me["about"]}"); Once("map");
        int Squares(Pc p) => p["chart"] == "none" ? 0 : int.Parse(p["chart"].Split(' ')[0]); int was = Squares(a); for (int k = 0; k <= 100; k += 10) { me.Do("chart way 1 " + k); For(0.6); } For(1 + slow * 2); Check(Squares(a) > was + 40, $"{at}: it grows, {was} to {Squares(a)}"); if (two) Check(a["chart"] == b["chart"], $"{at}: the same map: {a["chart"]} | {b["chart"]}"); Step("map " + a["chart"]);

        // Mended with the rope they made: whatever the crossing did, one lashing is surely gone.
        me.Do("drop"); For(0.6 + slow); a.Do("mend hurt lash 2 2"); For(0.5 + slow); Get(me, coil, "the rope"); string craft = ""; Check(For(3 + slow * 2, () => { me.Do("mend stand 2 2"); return (craft = Words(me["craft"])[0]) == "lashing"; }), $"{at}: would lash it: {me["craft"]} {me["hull"]} {me["about"]}"); string Mends() => Words(a["hull"])[Array.IndexOf(Words(a["hull"]), "mends") + 1]; string before = Mends(); For(1.5 + slow); /* held for as long as it takes */ me.Do("mend press lashing"); Check(For(2 + slow * 2, () => Mends() != before), $"{at}: it is mended: {a["hull"]}"); Once("mended"); Step("mended");

        // Off again, with the map aboard, and on.
        Get(me, map, "the map"); Both("still 0"); Both("aboard"); For(1 + slow); a.Do("pushoff"); Check(For(120, () => all.All(p => p["part"] == "2")), $"{at}: off again, {a["part"]} {b["part"]}, {a["isle"]} m, aground {a["aground"]}"); Check(Any(map), at + ": the map is along"); Once("off"); Step("off");

        // On to the second island. The map comes along, turned over: its back is empty and fills with what there is here.
        string first = a["chart"]; int full = Squares(a); Check(For(480, () => all.All(p => p["second"] == "True")), $"{at}: the second island, {a["whereabouts"]}, {a["hull"]}"); For(1 + slow * 2); Check(Any(map) && all.All(p => Squares(p) < full && p["chart"] != first), $"{at}: the map is turned over, {first} | {a["chart"]} | {b["chart"]}"); Once("the second");
        Check(For(300, () => all.All(p => p["part"] == "1") && a["aground"] == "True"), $"{at}: ashore on the second, {a["whereabouts"]}"); Both("still 1"); For(3 + slow); if (!Holds(me, map)) Get(me, map, "the map again"); int begun = Squares(a); me.Do("chart way 0 30"); For(1); me.Do("chart way 0 80"); For(2 + slow * 2); Check(Squares(a) > begun, $"{at}: it is drawn on here, {begun} to {Squares(a)}, {me["about"]}"); if (two) Check(a["chart"] == b["chart"], $"{at}: the same on both: {a["chart"]} | {b["chart"]}"); Step("second " + a["chart"]);
        Check(a["state"] == "Sea" || a["state"] == "Haul", at + ": sailing on: " + a["state"]); foreach (var p in all) foreach (var e in p.Bad) Check(false, $"{at} {p.Name}: {e}"); Both("still 0"); a.Do("title"); For(1 + slow * 2); foreach (var p in all) Clean(p, at + " after");
    }
}
