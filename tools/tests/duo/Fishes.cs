using System;
using System.Linq;

// Fishing with two whole PCs: the hooks and the branches lie in the same places, a pole is made once, each fish landed is in one captain's hands once and can be eaten,
// the friend sees the pole and the float, and a friend who goes leaves no fish on the hook.
static partial class Program
{
    static void Fishes(int seed, bool talk)
    {
        double delay = 0.01 + 0.03 * (seed % 4), jitter = 0.02 * (seed % 3), loss = 0.02 * (seed % 3); if (seed % 5 == 4) { delay = 0.12; jitter = 0.1; loss = 0.12; }
        var w = new Pair(seed + 5100, "early", "early", delay, jitter, loss); string at = $"fish {seed} ({delay * 1000:0}+{jitter * 1000:0} ms, {loss * 100:0}% lost)"; double slow = 0.3 + delay * 4 + jitter * 3 + loss * 12; var rng = new Random(seed);
        void Both(string s) { w.A.Do(s); w.B.Do(s); }
        w.For(1); Both("sea"); Both("try 1"); Both("respawn"); w.Connect(); if (!Check(w.For(20, () => w.A["phase"] == "Together" && w.B["phase"] == "Together"), at + ": they meet")) return; w.For(1); w.A.Do("begin");
        var t = Words(w.A["tackle"]).Select(int.Parse).ToArray(); int hooks = t[0], branch = t[1], pole = t[2], fish = t[3]; Check(w.For(20, () => w.A["state"] == "Scramble" && w.B["state"] == "Scramble"), at + ": on the ship"); w.For(1 + slow); Check(Numbers(w.A["about"]).Contains(hooks + "") && Numbers(w.B["about"]).Contains(hooks + ""), $"{at}: hooks on the ship, {w.B["about"]}");
        Check(w.For(110, () => w.A["state"] == "Haul" && w.B["state"] == "Haul"), at + ": at the haul"); Both("using 1"); w.For(1.5 + slow); Both("again"); w.A.Do("sail"); if (!Check(w.For(4 + slow * 2, () => w.A["state"] == "Sea" && w.B["state"] == "Sea"), at + ": at sea")) return; Both("empty 0"); Both("still 1"); w.For(6 + slow);
        string twice = null; double next = 0; w.Always = () => { if (w.Now < next) return; next = w.Now + 0.05; foreach (var p in new[] { w.A, w.B }) { if (p["state"] != "Sea") continue; var n = Words(Numbers(p["about"])); if (n.Distinct().Count() != n.Length) twice ??= $"{p.Name} {p["about"]}"; } };
        void Same(string when) { w.For(2 + slow * 3); string a = w.A["about"], b = w.B["about"]; Check(a == Swapped(b), $"{at} {when}: the same things in the same hands\n   host  {a}\n   guest {b}"); Check(a == w.A["agreed"] && b == w.B["agreed"], $"{at} {when}: as agreed\n   {a} / {w.A["agreed"]}\n   {b} / {w.B["agreed"]}"); Clean(w.A, at + " " + when); Clean(w.B, at + " " + when); }
        bool Holds(Pc p, int n) => Words(p["about"]).Contains(n + "M"); bool There(Pc p, int n) => Words(Numbers(p["about"])).Contains(n + "");
        w.For(25, () => There(w.B, hooks) && There(w.B, branch + 2)); Check(There(w.A, hooks) && There(w.B, hooks), at + ": hooks to be had"); for (int k = 0; k < 3; k++) Check(There(w.A, branch + k) && There(w.B, branch + k), $"{at}: branch {k} lies there"); Same("laid out");

        // The guest makes the pole in every other game. Without the hooks nothing comes of it, and asked for twice it is still one.
        var me = seed % 2 == 0 ? w.B : w.A; var other = me == w.A ? w.B : w.A; me.Do("fetch " + (branch + 1)); w.For(1 + slow); Check(Holds(me, branch + 1), at + ": a branch in hand"); me.Do("pole " + (branch + 1)); w.For(1 + slow); Check(Holds(me, branch + 1) && !There(me, pole), at + ": no pole without hooks");
        me.Do("take " + hooks); me.Do("fetch " + hooks); w.For(1 + slow); Check(Holds(me, hooks), $"{at}: hooks in the pocket, {me["about"]}"); me.Do("pole " + (branch + 1)); me.Do("pole " + (branch + 1)); w.For(1.5 + slow * 2); Check(Holds(me, pole) && !There(me, hooks) && !There(me, branch + 1), $"{at}: a pole of the two, {me["about"]}"); Check(There(other, pole) && !There(other, hooks), $"{at}: seen by the friend, {other["about"]}"); Same("with a pole");

        int landed = 0, lost = 0; double worst = 0; string saw = "";
        for (int k = 0; k < 7; k++)
        {
            var p = k == 5 ? other : me; var q = p == w.A ? w.B : w.A; string how = k == 2 ? "lose" : "land", was = p["fished"]; string mine = Words(p["about"]).Where(x => x.EndsWith("M")).Aggregate("", (x, y) => x + " " + y);
            q.Do("listen"); p.Do($"cast {8 + k % 3} {how}"); Check(w.For(2 + slow * 3, () => p["bit"].StartsWith("True")), at + $" {k}: it is told what bites"); string kind = Words(p["bit"])[2]; if (kind == "None") { p.Do("wind"); w.For(0.5 + slow); continue; }
            bool told = false, seen = false; double off = 0; w.For(170, () => { var f = Words(q["friendrod"]); if (f[0] == "Line" && f[3] == "True") { seen = true; if (Words(p["rod"])[1] == "Waiting") { var x = Words(p["float"]).Select(double.Parse).ToArray(); off = Math.Max(off, Math.Sqrt(Math.Pow(double.Parse(f[4]) - x[0], 2) + Math.Pow(double.Parse(f[5]) - x[1], 2))); if (talk && off > 1 && !told) { told = true; Console.WriteLine($"   {k}: float {p["float"]} there, {string.Join(" ", f.Skip(4))} here; {p["me"]} / {q["friend"]}; {p["meon"]} / {q["friendon"]}; raft {p["raft"]} / {q["raft"]}"); } } if (f[1] == "Fight" && f[2] == kind) saw = kind; } return p["fished"] != was && Words(p["rod"])[0] != "Line"; });
            worst = Math.Max(worst, off); Check(seen, $"{at} {k}: the friend sees the pole and the float"); w.For(1 + slow * 2); var now = Words(p["fished"]); if (now[2] != Words(was)[2]) { lost++; Check(Words(p["about"]).Where(x => x.EndsWith("M")).Aggregate("", (x, y) => x + " " + y) == mine, at + $" {k}: lost, and nothing in the hands"); continue; }
            w.For(2.5); var ears = Words(q["heard"]); int N(string id) => ears.Count(x => x == id); Check(N("float_land") == 1 && N("float_under") == 1 && N("fish_out") == 1 && N("fish_flap") <= 2 && N("line_snap") == 0 && N("float_dip") <= 8, $"{at} {k}: the friend hears {q["heard"]}"); Check(int.Parse(ears[^1].Substring(4)) > 60, $"{at} {k}: and the line, {ears[^1]}"); if (talk) Console.WriteLine($"{at} {k}: heard {q["heard"]}");
            landed++; var had = Words(p["about"]).Where(x => x.EndsWith("M")).Select(x => int.Parse(x.TrimEnd('M'))).Where(x => x >= fish).ToArray(); var others = Words(p["about"]).Where(x => int.Parse(x.TrimEnd('M', 'F', 'A', 'L')) >= fish).ToArray();
            Check(others.Length > 0, $"{at} {k}: a {kind} landed, {p["about"]}"); if (k < 4) Check(kind == "Tunny" ? Words(p["about"]).Any(x => x == fish + 5 + "A" || x == fish + 5 + "L") : had.Length == 1, $"{at} {k}: in the hand of whoever caught it, {p["about"]}"); Same("after fish " + k);
            // Eaten, or put down where they stand.
            if (had.Length == 1 && k % 2 == 1) { w.A.Do("need 0.2"); w.For(0.2 + slow); p.Do("eat " + had[0]); w.For(3 + slow); Check(double.Parse(w.A["food"]) > 0.25, $"{at} {k}: and it feeds, {w.A["food"]}"); Check(int.Parse(Words(w.B["fishleft"])[had[0] - fish]) == int.Parse(Words(w.A["fishleft"])[had[0] - fish]), at + ": both know what is left"); if (Words(w.A["fishleft"])[had[0] - fish] == "0") Check(!There(w.A, had[0]) && !There(w.B, had[0]), $"{at} {k}: eaten up, it is gone\n   {w.A["about"]}\n   {w.B["about"]}"); }
            p.Do("drop"); w.For(1 + slow); if (p == me && Words(p["about"]).Contains(pole + "A")) p.Do("take " + pole); else if (p == me) p.Do("fetch " + pole); w.For(0.6 + slow);
        }
        Same("after fishing"); Check(landed >= 4, $"{at}: {landed} landed, {lost} lost"); Check(worst < 0.4 + (delay + loss) * 4, $"{at}: the float where it is, {worst:0.00} m off at worst"); Check(saw != "", at + ": the friend sees a fight");

        // Gone with a line out: the fish is free, the pole is still there, and they can come back and go on.
        me.Do("fetch " + pole); w.B.Do("cast 9 hold"); w.For(2 + slow); w.Cut(); w.For(10); Check(w.A["state"] == "Sea" && There(w.A, pole), at + ": the friend is gone, the pole isn't"); w.Rejoin(); Check(w.For(15 + slow * 2, () => w.B["state"] == "Sea"), at + ": and back"); Both("using 1"); w.B.Do("still 1"); Same("back again");
        w.B.Do("wind"); w.B.Do("cast 8 land"); Check(w.For(2 + slow * 3, () => w.B["bit"].StartsWith("True")), at + ": and is told what bites again");
        Check(twice == null, $"{at}: nothing twice: {twice}"); if (talk) Console.WriteLine($"{at}: {landed} landed, {lost} lost, float {worst:0.00} m off at worst, saw {saw}; {w.A["about"]}");
        w.Always = () => { }; w.A.Do("title"); w.For(1 + slow * 2); Clean(w.A, at + " after"); Clean(w.B, at + " after");
    }
}
