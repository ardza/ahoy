using System;
using System.Collections.Generic;
using System.Linq;

// The fire with two whole PCs: one lays it, the other brings wood, either lights it; what lies on the stones is there once and as brown for both; the stew feeds both; it goes out;
// the wood drifts in again; and a friend who goes and comes back finds it as it is.
static partial class Program
{
    static void Fires(int seed, bool talk)
    {
        double delay = 0.01 + 0.03 * (seed % 4), jitter = 0.02 * (seed % 3), loss = 0.02 * (seed % 3); if (seed % 5 == 4) { delay = 0.12; jitter = 0.1; loss = 0.12; }
        var w = new Pair(seed + 7300, "early", "early", delay, jitter, loss); string at = $"fire {seed} ({delay * 1000:0}+{jitter * 1000:0} ms, {loss * 100:0}% lost)"; double slow = 0.4 + delay * 4 + jitter * 3 + loss * 12;
        void Both(string s) { w.A.Do(s); w.B.Do(s); }
        w.For(1); Both("sea"); w.A.Do("fires"); w.Connect(); if (!Check(w.For(20, () => w.A["phase"] == "Together" && w.B["phase"] == "Together"), at + ": they meet")) return; w.For(1); w.A.Do("begin");
        Check(w.For(110, () => w.A["state"] == "Haul" && w.B["state"] == "Haul"), at + ": at the haul"); Both("using 1"); w.For(1.5 + slow); Both("again"); w.A.Do("sail"); if (!Check(w.For(4 + slow * 2, () => w.A["state"] == "Sea" && w.B["state"] == "Sea"), at + ": at sea")) return; Both("still 1");
        string twice = null; double next = 0; w.Always = () => { if (w.Now < next) return; next = w.Now + 0.05; foreach (var p in new[] { w.A, w.B }) { if (p["state"] != "Sea") continue; var n = Words(Numbers(p["about"])); if (n.Distinct().Count() != n.Length) twice ??= p.Name + " " + p["about"]; } };
        bool There(Pc p, int n) => Words(Numbers(p["about"])).Contains(n + ""); bool Holds(Pc p, int n) => Words(p["about"]).Contains(n + "M"); string On(Pc p, int n) => Words(p["about"]).FirstOrDefault(x => x.TrimEnd('A', 'M', 'F', 'L', 'T') == n + "") ?? "-";
        void Same(string when) { w.For(2 + slow * 3, () => w.A["about"] == Swapped(w.B["about"]) && w.A["fire"] == w.B["fire"]); string a = w.A["about"], b = w.B["about"]; Check(a == Swapped(b), $"{at} {when}: the same things in the same hands\n   host  {a}\n   guest {b}"); Check(w.A["fire"] == w.B["fire"], $"{at} {when}: the same fire\n   host  {w.A["fire"]}\n   guest {w.B["fire"]}"); }
        int log = Ahoy.ItemCatalog.All.Count, fish = Ahoy.ItemCatalog.FirstFish, shell = Ahoy.ItemCatalog.FirstShell, pot = Ahoy.ItemCatalog.All.FindIndex(d => d.Id == "pot");
        bool Job(Pc p, string job, string when) { bool ok = w.For(2 + slow * 2, () => p["job"] == job); return Check(ok, $"{at} {when}: would {job}, is {p["job"]}; {p["about"]} | {p["fire"]}"); }
        void Press(Pc p, string job, string when) { Job(p, job, when); p.Do("fire press " + job); w.For(1 + slow * 2); }
        void Give(Pc p, int n) { w.A.Do($"fire give {n} {(p == w.A ? 0 : 1)}"); w.For(1 + slow * 2, () => Holds(p, n)); Check(Holds(p, n), $"{at}: {n} in hand, {p["about"]}"); p.Do("fire near"); w.For(0.3 + slow); }
        Check(w.For(260, () => w.A["part"] == "1" && w.B["part"] == "1"), at + ": they get ashore"); w.For(1 + slow);
        w.For(40, () => Enumerable.Range(0, 5).All(k => There(w.B, log + k) && There(w.A, log + k))); for (int k = 0; k < 5; k++) Check(There(w.A, log + k) && There(w.B, log + k), $"{at}: driftwood {k} lies there");
        var me = seed % 2 == 0 ? w.B : w.A; var other = me == w.A ? w.B : w.A; Check(me["job"].StartsWith("None"), at + ": nothing to do yet");

        // Laid, fed and lit.
        me.Do("fetch " + log); w.For(1 + slow); Check(Holds(me, log), $"{at}: a log in hand, {me["about"]}"); me.Do("fire ground 1"); w.For(0.3); Press(me, "Lay", "laying it"); Same("laid"); Check(w.A["fire"].StartsWith("True False 1"), at + ": laid: " + w.A["fire"]); Check(!There(w.A, log) && !There(w.B, log), at + ": and the log is in it");
        other.Do("fetch " + (log + 1)); w.For(1 + slow); other.Do("fire near"); w.For(0.3); Press(other, "Wood", "more wood"); Check(w.B["fire"].StartsWith("True False 2"), at + ": two in it: " + w.B["fire"]);
        me.Do("fire near"); w.For(1); Job(me, "Light", "to light"); double from = w.Now; Check(w.For(9, () => { me.Do("fire rub"); return me["fire"].StartsWith("True True"); }), at + ": it burns: " + me["fire"]); Check(w.Now - from > 4.5, $"{at}: by hand that takes a while, {w.Now - from:0.0} s"); Same("lit");

        // A fish: raw, done, taken by the other and eaten.
        Give(me, fish); Press(me, "Cook", "a fish"); Check(On(w.A, fish) == fish + "L" && On(w.B, fish) == fish + "L", $"{at}: it lies on a stone: {On(w.A, fish)} {On(w.B, fish)}"); w.For(9 + slow); Check(w.B["fire"].Contains(fish + ":done"), at + ": and is done: " + w.B["fire"]); Same("cooked");
        other.Do("fetch " + fish); w.For(1 + slow * 2); Check(Holds(other, fish), $"{at}: the other takes it, {other["about"]}"); Check(!w.A["fire"].Contains(fish + ":"), at + ": and the stone is free: " + w.A["fire"]); w.A.Do("fire food 20"); w.For(0.3 + slow); other.Do("eat " + fish); w.For(1.5 + slow * 2); float food = float.Parse(w.A["food"]); Check(food > 0.65f, $"{at}: cooked it feeds, {food}"); w.For(3 + slow); Check(!There(w.A, fish) && !There(w.B, fish), at + ": eaten up, " + On(w.A, fish) + On(w.B, fish)); 
        // Put down again it falls like anything else.
        Give(other, fish + 3); Press(other, "Cook", "a snapper"); w.For(1); other.Do("fetch " + (fish + 3)); w.For(0.6 + slow * 2); other.Do("drop"); w.For(2 + slow * 2); Check(w.A["low"] == "" && On(w.A, fish + 3) == fish + 3 + "L", $"{at}: let go of, it lies there: {w.A["low"]} {On(w.A, fish + 3)}"); Same("raw again");

        // Mussels from the rocks, forgotten on the fire. Both reach for the last handful.
        bool wild = Environment.GetEnvironmentVariable("BIGGER") == "1"; int bed = seed % 4; int[] mine = new int[0]; if (wild) { me.Do("fire bed " + bed); other.Do("fire bed " + bed); w.For(0.5 + slow); int had = me["fire"].Length; me.Do("fire gather " + bed); other.Do("fire gather " + bed); w.For(1.5 + slow * 2); mine = Words(me["about"]).Where(x => x.EndsWith("M") && int.Parse(x.TrimEnd('M')) >= shell).Select(x => int.Parse(x.TrimEnd('M'))).ToArray(); var theirs = Words(other["about"]).Where(x => x.EndsWith("M") && int.Parse(x.TrimEnd('M')) >= shell).ToArray();
        Check(mine.Length == 1 && theirs.Length == 1, $"{at}: each has a handful: {me["about"]}"); Same("gathered"); } other.Do("drop");
        if (wild && mine.Length == 1) { me.Do("fire near"); w.For(0.3 + slow); Press(me, "Cook", "shellfish"); w.For(8.5 + 25 + slow * 2); Check(w.B["fire"].Contains(mine[0] + ":burnt"), at + ": forgotten: " + w.B["fire"]); Same("burnt"); }

        // The pot: a snapper and a crab in it, and a helping for each.
        string where = On(w.A, pot); bool can = where.EndsWith("A") || where.EndsWith("L"); if (can)
        {
            me.Do("fire near"); w.For(0.3); me.Do((where.EndsWith("A") ? "take " : "fetch ") + pot); w.For(1 + slow * 2); Check(Holds(me, pot), $"{at}: the pot in hand, {me["about"]}"); me.Do("fire near"); w.For(0.3); if (w.A["fire"].StartsWith("True True")) Press(me, "Pot", "the pot");
            if (Words(w.A["fire"])[6] == (pot + 1) + "")
            {
                Give(me, fish + 4); Press(me, "Cook", "into the pot"); Give(other, shell + 4); Press(other, "Cook", "into the pot"); Check(!There(w.A, fish + 4) && !There(w.B, shell + 4), at + ": both are in it"); w.For(24 + slow); Check(w.B["fire"].Contains(" True shell"), at + ": the stew is done: " + w.B["fire"]); int left = int.Parse(Words(w.A["fire"])[8]);
                w.A.Do("fire food 20"); w.For(1 + slow); Press(me, "Eat", "a helping"); w.For(1.5 + slow); Check(float.Parse(w.A["food"]) > 0.65f, $"{at}: and it feeds, {w.A["food"]}"); w.A.Do("fire food 20"); w.For(1 + slow); Press(other, "Eat", "another"); w.For(1 + slow); Check(int.Parse(Words(w.B["fire"])[8]) == left - 2, $"{at}: two helpings less of {left}: {w.B["fire"]}");
                other.Do("fetch " + pot); w.For(1 + slow * 2); Check(Holds(other, pot) && Words(w.A["fire"])[6] == "0", $"{at}: off the fire, with what is in it: {w.A["fire"]}"); w.A.Do("fire food 20"); w.For(0.5 + slow); other.Do("eat " + pot); w.For(2 + slow * 2); Check(int.Parse(Words(w.B["fire"])[8]) == left - 3, $"{at}: and eaten from in the hands: {w.B["fire"]}"); Same("the stew");
            }
        }

        // Gone and back again.
        w.Cut(); w.For(10); Check(w.A["state"] == "Sea", at + ": the host goes on"); string then = w.A["fire"]; w.Rejoin(); Check(w.For(15 + slow * 2, () => w.B["state"] == "Sea"), at + ": the friend is back"); w.B.Do("still 1"); w.For(5 + slow); Same("back again");

        // It burns down, and the wood comes in again with the sea.
        Check(w.For(320, () => w.A["fire"].StartsWith("True False 0")), at + ": it goes out: " + w.A["fire"]); Same("out"); Check(w.For(420, () => Enumerable.Range(0, 5).All(k => There(w.B, log + k))), at + ": five logs again: " + w.B["about"]); Same("drifted in");
        // An old one that is given up for a new.
        w.A.Do("fetch " + log); w.For(1 + slow); w.A.Do("fire near"); w.For(0.5); Press(w.A, "Wood", "in the old one"); w.B.Do("drop"); w.B.Do("fetch " + (log + 1)); w.For(1 + slow * 2); w.B.Do("fire ground 3"); w.For(0.5 + slow); Press(w.B, "Lay", "a new one"); Same("moved"); Check(w.A["fire"].StartsWith("True False 1") && There(w.B, log) && !There(w.B, log + 1), $"{at}: the old wood lies there: {w.A["fire"]} {w.B["about"]}");
        Check(twice == null, $"{at}: nothing twice: {twice}"); Check(w.A["low"] == "" && w.B["low"] == "", at + ": nothing under the ground: " + w.A["low"] + w.B["low"]); if (talk) Console.WriteLine($"{at}: pot {where}; {w.A["about"]}");
        w.Always = () => { }; w.A.Do("title"); w.For(1 + slow * 2); Clean(w.A, at + " after"); Clean(w.B, at + " after");
    }
}
