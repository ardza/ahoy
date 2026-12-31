using System;
using System.Linq;

// One whole game with every part switched on as it ships and nothing else: off the ship, across, ashore, rope, fire, charcoal, bark, map, the raft mended;
// starved, fallen, down, woken by the friend both ways and alone; the raft lost with all on her, another built and pushed off, on to the second island on that one, and there the run ends, and begins again.
// For one PC and for two. Nobody is given anything but the logs and knots for the crew's places on the new raft: what is used is what the haul and the island have. "DuoTests whole [alone|two] [from] [to]".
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
        Get(other, log, "driftwood"); for (int go = 1; go < 6 && other["job"] != "Lay"; go++) { other.Do("fire ground " + go); For(0.5); } Check(other["job"] == "Lay", at + ": would lay a fire: " + other["job"]); other.Do("fire press Lay"); For(1 + slow * 2); other.Do("fire near"); For(1); Check(other["job"] == "Light", at + ": would light it: " + other["job"]);
        Check(For(12, () => { other.Do("fire rub"); return a["fire"].StartsWith("True True"); }), at + ": it burns: " + a["fire"]); Once("fire"); Step("fire " + a["fire"]);

        // It burns down, and there is charcoal; with a sheet of bark, a map.
        Check(For(240, () => { me.Do("fire near"); return me["offers"].Contains("charcoal"); }), $"{at}: charcoal: {me["offers"]} {me["fire"]}"); For(0.5 + slow); for (int go = 0; go < 4 && !Holds(me, coal); go++) { me.Do("chart ask 0"); For(1 + slow * 2); } Check(Holds(me, coal), $"{at}: charcoal in hand: {me["about"]}");
        me.Do("chart tree"); For(1 + slow); for (int go = 0; go < 4 && !Holds(me, bark); go++) { me.Do("chart ask 1"); For(1 + slow * 2); } Check(Holds(me, bark), $"{at}: bark in hand: {me["about"]} {me["offers"]}"); Check(me["fits"] == "map", at + ": they go together: " + me["fits"]); me.Do("chart make"); For(1.5 + slow * 2, () => Holds(me, map)); Check(Holds(me, map) && !Any(coal) && !Any(bark), $"{at}: a map: {me["about"]}"); Once("map");
        int Squares(Pc p) => p["chart"] == "none" ? 0 : int.Parse(p["chart"].Split(' ')[0]); int was = Squares(a); for (int k = 0; k <= 100; k += 10) { me.Do("chart way 1 " + k); For(0.6); } For(1 + slow * 2); Check(Squares(a) > was + 40, $"{at}: it grows, {was} to {Squares(a)}"); if (two) Check(a["chart"] == b["chart"], $"{at}: the same map: {a["chart"]} | {b["chart"]}"); Step("map " + a["chart"]);

        // Mended with the rope they made: whatever the crossing did, one lashing is surely gone.
        me.Do("drop"); For(0.6 + slow); a.Do("mend hurt lash 2 2"); For(0.5 + slow); Get(me, coil, "the rope"); string craft = ""; Check(For(3 + slow * 2, () => { me.Do("mend stand 2 2"); return (craft = Words(me["craft"])[0]) == "lashing"; }), $"{at}: would lash it: {me["craft"]} {me["hull"]} {me["about"]}"); string Mends() => Words(a["hull"])[Array.IndexOf(Words(a["hull"]), "mends") + 1]; string before = Mends(); For(1.5 + slow); /* held for as long as it takes */ me.Do("mend press lashing"); Check(For(2 + slow * 2, () => Mends() != before), $"{at}: it is mended: {a["hull"]}"); Once("mended"); Step("mended");

        // ---- What happens to them. Hunger and thirst to nothing, a fall, and up again every way there is.
        string Of(Pc p, int who) { var x = p["body both"].Split(' '); return x.Length > who ? x[who] : "-"; } bool Is(int who, string how) => all.All(p => Of(p, who).StartsWith(how)); string Told() => a["body both"] + " | " + b["body both"];
        void Fed(int f = 95) { for (int who = 0; who < all.Length; who++) a.Do($"body food {who} {f} {f}"); } void Well(string when) { Fed(); Check(For(200, () => { Fed(); return all.All(p => Enumerable.Range(0, all.Length).All(w_ => Of(p, w_).StartsWith("Up") && !Of(p, w_).Contains("limps"))); }), $"{at} {when}: sound again: {Told()}"); For(3); }
        void Alone_(int who, string when) { For(4.5 + slow); Check(all[who]["body may"] == "True", $"{at} {when}: may get up alone: {Told()}"); all[who].Do("body wake"); Check(For(2 + slow * 2, () => Is(who, "Rising/Alone")), $"{at} {when}: gets up alone: {Told()}"); Check(For(8 + slow, () => Is(who, "Up")) && Of(a, who).Contains("weak"), $"{at} {when}: weak: {Told()}"); Check(a["state"] == "Sea", $"{at} {when}: it goes on: {a["state"]}"); }
        void Woken(int who, bool wet, string when) { var f = all[1 - who]; For(1); f.Do("body near"); For(0.4 + slow); f.Do("body holds " + (wet ? 1 : 2)); Check(For(9 + slow * 3, () => Is(who, "Rising")), $"{at} {when}: the friend gets them up: {Told()}"); f.Do("body holds 0"); Check(Of(a, who).Contains(wet ? "Wet" : "Dry") || !wet && Of(a, who).Contains("Salts"), $"{at} {when}: that way: {Told()}"); Check(For(6 + slow, () => Is(who, "Up")), $"{at} {when}: on their feet: {Told()}"); }
        foreach (var p in all) if (!Holds(p, map)) p.Do("drop"); For(0.6 + slow); /* Doc sits by the raft and would see to them himself */ a.Do("hand away 25"); For(1 + slow); if (two) { b.Do("hand friend"); For(1 + slow); } int last = all.Length - 1; Check(all.All(p => p["body both"] != "-"), at + ": they have bodies"); Fed();
        a.Do($"body food {last} 1 1"); Check(For(70, () => Is(last, "Down")), $"{at}: starved: {Told()} {a["body fed"]}"); Step("starved " + Told()); if (two) Woken(last, false, "starved"); else Alone_(last, "starved"); Well("starved");
        all[last].Do("body blow Limp Fall"); Check(For(2 + slow * 2, () => all.All(p => Of(p, last).Contains("limps"))), $"{at}: a fall lames: {Told()}"); all[last].Do("body blow Down Fall"); Check(For(2 + slow * 2, () => Is(last, "Down")), $"{at}: a worse one: {Told()}"); if (two) Woken(last, true, "fallen"); else Alone_(last, "fallen"); Well("fallen");
        if (two) { a.Do("body blow Down Fall"); Check(For(2 + slow * 2, () => Is(0, "Down")), $"{at}: the other down: {Told()}"); Alone_(0, "alone"); Well("alone"); } Once("sound"); Step("sound again " + Told());

        // ---- The raft goes down with all that is on her. The map stays on the island; they wake on the beach, weak, and build another on their own feet.
        if (!Holds(me, map) && !Words(a["about"]).Any(x => x.StartsWith(map + "") && !x.EndsWith("A"))) Get(me, map, "the map"); Both("drop"); For(0.6 + slow); var on = Words(a["about"]).Where(x => x.EndsWith("A")).ToArray(); Both("mend aboard"); For(1 + slow); a.Do($"build sink {seed * 83 % 360}");
        Check(For(8 + slow, () => all.All(p => p["hull"].Contains("frame None"))), $"{at}: she is gone: {a["hull"]} | {b["hull"]}"); Check(For(5 + slow * 2, () => Is(0, "Rising/Alone") || Of(a, 0).Contains("weak")), $"{at}: washed up: {Told()}"); Check(For(14 + slow, () => all.All(p => Enumerable.Range(0, all.Length).All(w_ => Of(p, w_).StartsWith("Up")))) && all.All(p => p["inwater"] != "True"), $"{at}: on their feet: {Told()}");
        For(1 + slow); Check(on.Length == 0 || all.All(p => !Words(p["about"]).Any(x => x.EndsWith("A"))), $"{at}: the cargo is gone, had {string.Join(" ", on)}: {a["about"]}"); Check(Any(map), $"{at}: the map lies there: {a["about"]}"); Once("lost"); Step("lost her " + Told()); Fed();
        Both("build go"); double lastFed = 0; Check(For(600, () => { if ((lastFed += 1 / 60d) > 60) { lastFed = 0; Fed(); } return !a["build"].StartsWith("-"); }), $"{at}: built: {a["build"]} | {b["build"]} | {a["hull"]} | {a["about"]}"); For(1.5 + slow); Both("build stop"); Both("drop"); For(1 + slow); Step("built " + a["build"]); Once("built");
        // As many more logs as the crew need.
        int Logs() => Convert.ToInt32(Words(a["hull"])[Array.IndexOf(Words(a["hull"]), "frame") + 2], 16) >> 2 & 7; bool Would(string craft) => For(2 + slow * 2, () => Words(a["craft"])[0] == craft); int coil2 = Enumerable.Range(0, Ahoy.ItemCatalog.Numbers).Last(n => Ahoy.ItemCatalog.Numbered(n).Id == "rope");
        int seats = Words(a["onher"]).Length + all.Length - 2; for (int k = 0; k < seats; k++)
        {
            int n = Logs(); a.Do($"mend give {log + 4} 0"); For(0.6 + slow); a.Do(FormattableString.Invariant($"mend beside {n * 0.25 + 0.7:0.00} 0 0 0")); Check(Would("laid_log"), $"{at}: a log for the crew: {a["craft"]} {a["hull"]}"); For(0.4 + slow); a.Do("mend press laid_log"); For(1.5 + slow * 2); a.Do("drop"); For(0.5 + slow); Check(Logs() == n + 1, $"{at}: {n + 1} logs: {a["hull"]}");
            for (int e = 0; e < 2; e++) { a.Do($"mend give {coil2} 0"); For(0.6 + slow); a.Do($"mend knot {n - 1} {e}"); Check(Would("tied_logs"), $"{at}: tied: {a["craft"]} {a["hull"]}"); For(0.4 + slow); a.Do("mend press tied_logs"); For(1.5 + slow * 2); a.Do("drop"); For(0.5 + slow); }
        }

        // Off again, with the map aboard, and on.
        Get(me, map, "the map"); Fed(); a.Do("mend beside -1.4 0 0 0"); For(0.5 + slow); string side = $"{a["offers"]}, room {a["crowd"]}"; a.Do("mend push"); For(0.3); Both("still 0"); Both("mend aboard"); Check(For(40 + slow * 2, () => all.All(p => p["aground"] == "False")), $"{at}: the new one is off the sand: {side}, {a["whereabouts"]} {a["minds"]}"); Check(For(120, () => all.All(p => p["part"] == "2")), $"{at}: off again, {a["part"]} {b["part"]}, {a["isle"]} m, aground {a["aground"]}"); Check(Any(map), at + ": the map is along"); Once("off"); Step("off");

        // On to the second island. The map comes along, turned over: its back is empty and fills with what there is here.
        string first = a["chart"]; int full = Squares(a); Fed(); Check(For(480, () => all.All(p => p["second"] == "True")), $"{at}: the second island, {a["whereabouts"]}, {a["hull"]}"); For(1 + slow * 2); Check(Any(map) && all.All(p => Squares(p) < full && p["chart"] != first), $"{at}: the map is turned over, {first} | {a["chart"]} | {b["chart"]}"); Once("the second"); Fed();
        Check(For(300, () => all.All(p => p["part"] == "1") && a["aground"] == "True"), $"{at}: ashore on the second, {a["whereabouts"]}"); Both("still 1"); For(3 + slow); if (!Holds(me, map)) Get(me, map, "the map again"); int begun = Squares(a); me.Do("chart way 0 30"); For(1); me.Do("chart way 0 80"); For(2 + slow * 2); Check(Squares(a) > begun, $"{at}: it is drawn on here, {begun} to {Squares(a)}, {me["about"]}"); if (two) Check(a["chart"] == b["chart"], $"{at}: the same on both: {a["chart"]} | {b["chart"]}"); Step("second " + a["chart"]);
        Check(a["state"] == "Sea", at + ": sailing on: " + a["state"]); Step("the second island on the new one"); Both("drop");

        // The end: both at once, or alone a second time before the first is over. And again from the start, sound and with a whole raft.
        For(0.6 + slow); Check(For(30, () => Enumerable.Range(0, all.Length).All(w_ => Is(w_, "Up"))), at + ": up: " + Told()); For(3); if (two) { a.Do("hand away 25"); For(1 + slow); b.Do("hand friend"); For(1 + slow); a.Do("body blow Down Fall"); For(0.4); b.Do("body blow Down Shark"); } else { a.Do("hand away 25"); For(1); a.Do("body blow Down Fall"); For(1); Alone_(0, "at the end"); For(4); a.Do("body blow Down Fall"); }
        Check(For(8 + slow * 3, () => all.All(p => p["state"] == "Haul")), $"{at}: that is the end: {a["state"]} {b["state"]} {Told()}"); For(1 + slow); Check(all.All(p => p["survived"] == "False"), at + ": and it is lost"); Step("over"); a.Do("restart"); For(4 + slow); Check(all.All(p => p["state"] != "Haul" && p["state"] != "Sea"), $"{at}: and again: {a["state"]} {b["state"]}");
        foreach (var p in all) foreach (var e in p.Bad) Check(false, $"{at} {p.Name}: {e}"); Both("still 0"); a.Do("title"); For(1 + slow * 2); foreach (var p in all) Clean(p, at + " after");
    }
}
