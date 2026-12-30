using System;
using System.Collections.Generic;
using System.Linq;

// Out to sea after the haul, alone and for two: the pieces, the island, off again, and back to the ship, with everything as it was.
static partial class Program
{
    static void Tidy(Pc p, string ship, string where) { Check(p["ship"] == ship, $"{where}: the ship is as it was\n   was {ship}\n   is  {p["ship"]}"); Check(p["tidy"] == "False True True 0 0", $"{where}: nothing is left of the sea: {p["tidy"]}"); }

    static void SailAlone(bool talk)
    {
        var p = new Pc("solo", "early", 3, 5, 1 / 60d, () => false, b => 0, (d, n, r) => { }); bool For(double s, Func<bool> until = null) { for (double t = 0; t < s; t += p.Step) { p.Frame(p.Step); if (until != null && until()) return true; } return until == null; }
        For(1); string ship = p["ship"]; p.Do("nosea"); p.Do("solo"); For(90); p.Do("sail"); For(1); Check(p["state"] == "Haul" && p["cansail"] == "False", "with the sea switched off there is no sailing"); p.Do("sea");
        for (int go = 0; go < 3; go++)
        {
            string at = "alone " + go; Check(p["cansail"] == "True", at + ": may set sail"); p.Do("again"); p.Do("sail"); For(1); Check(p["state"] == "Sea" && p["atsea"] == "True" && p["onraft"] == "True", at + ": out at sea, " + p["state"] + p["atsea"] + p["onraft"] + p["meon"]); Check(p["ship"] != ship, at + ": the ship is put away"); string left = p["ship"];
            bool ashore = For(420, () => p["part"] == "1"); Check(ashore, $"{at}: gets to the island, {p["isle"]} m off after {p["legtime"]} s"); if (talk) Console.WriteLine($"{at}: ashore after {p["legtime"]} s, {p["leg"]}, {p["did_"]}"); Check(For(90, () => p["part"] == "2"), at + ": and off again"); float was = p.Num("isle"); For(15); Check(p.Num("isle") > was + 4f, $"{at}: away from the shore, {was} to {p["isle"]}");
            Check(p["leg"].Count(c => c == '+') > 1, at + ": pulled things in: " + p["leg"]); Clean(p, at);
            if (go == 1) { p.Do("restart"); For(0.1); Tidy(p, ship, at + " restarted"); Check(p["state"] == "Prelude", at + ": straight to the ship again"); } else { p.Do("title"); For(0.1); Tidy(p, ship, at + " at the menu"); Check(p["state"] == "Title", at + ": the menu"); For(1); p.Do("solo"); }
            For(90); Check(p["state"] == "Haul" && p["survived"] == "True", at + ": and the ship plays as before, " + p["state"]); Clean(p, at + " after");
        }
    }

    static void Voyage(int seed, bool talk)
    {
        double delay = 0.01 + 0.03 * (seed % 4), jitter = 0.02 * (seed % 3), loss = 0.02 * (seed % 3); if (seed % 5 == 4) { delay = 0.12; jitter = 0.1; loss = 0.12; }
        var w = new Pair(seed + 300, "early", seed % 3 == 1 ? "drown" : "early", delay, jitter, loss); string at = $"voyage {seed} ({delay * 1000:0}+{jitter * 1000:0} ms, {loss * 100:0}% lost)"; double slow = delay * 4 + jitter * 4 + loss * 12;
        w.For(1); string shipA = w.A["ship"], shipB = w.B["ship"]; w.A.Do("sea"); w.B.Do("sea"); w.Connect(); if (!Check(w.For(20, () => w.A["phase"] == "Together" && w.B["phase"] == "Together"), at + ": they meet")) return; w.For(1); w.A.Do("begin");
        for (int go = 0; go < 2; go++)
        {
            Check(w.For(100, () => w.A["state"] == "Haul" && w.B["state"] == "Haul"), at + ": both at the haul"); w.For(1.5 + slow); Check(w.A["cansail"] == "True" && w.B["cansail"] == "False", at + ": only the host may set sail, " + w.A["ending"]); w.B.Do("sail"); w.For(1); Check(w.B["state"] == "Haul", at + ": and only the host does");
            string cargo = w.A["cargo"]; w.A.Do("again"); w.B.Do("again"); w.A.Do("sail"); Check(w.For(3 + slow * 2, () => w.B["state"] == "Sea") && w.A["state"] == "Sea", $"{at}: the friend is taken along, {w.A["state"]} {w.B["state"]}"); Check(w.A["seed"] == w.B["seed"], at + ": the same sea"); Check(w.B["cargo"].StartsWith(cargo), at + ": with the same cargo");
            int how = (seed + go) % 3; bool cut = false; Sailing(w, at + " leg " + go, slow, talk);
            Clean(w.A, at); Clean(w.B, at);
            if (how == 0)
            {
                // The friend's line goes dead out there. The other sails on alone; then the friend dials in again.
                w.Cut(); w.For(10); cut = true; Check(w.B["state"] == "Title" && w.B["unsaid"] != "None", $"{at}: cut off, back at the menu and told why, {w.B["state"]}"); Tidy(w.B, shipB, at + " cut off"); Check(w.A["state"] == "Sea" && w.A["live"] == "False", $"{at}: the host sails on, {w.A["state"]} {w.A["live"]}"); float t = w.A.Num("legtime"); w.For(5); Check(w.A.Num("legtime") > t + 4f, at + ": and time goes on"); Clean(w.B, at + " cut");
                w.Rejoin(); var odd = new HashSet<string>(); w.Always = () => { string s = w.B["state"]; if (s != "Title" && s != "Sea" && s != "Prelude") odd.Add(s); if (s != "Sea" && w.B["clock"] is string k && float.Parse(k) > 1f && s != "Prelude" && s != "Title") odd.Add(k); }; bool back = w.For(12 + slow * 2, () => w.B["state"] == "Sea"); w.Always = () => { };
                Check(back, $"{at}: the friend comes back aboard at sea, {w.B["phase"]} {w.B["state"]} {w.B["unsaid"]}"); Check(odd.Count == 0, at + ": without running through the ship first: " + string.Join(" ", odd)); w.A.Do("idle"); w.B.Do("idle"); w.For(8 + slow); Agree(w, at + " rejoined", 0.3f); Check(Sorted(w.B["cargo"]) == Sorted(w.A["cargo"]), $"{at}: the raft holds the same\n   {w.A["cargo"]}\n   {w.B["cargo"]}"); Same(w, "crew", at + " rejoined"); w.A.Do("busy"); w.B.Do("busy"); Clean(w.B, at + " rejoined");
                // In the middle of a stroke the friend leaves by the menu. And comes back once more.
                w.For(6); Check(w.B.Num("speed") > 0.2f, at + ": both rowing again"); w.B.Do("leave"); w.For(0.3); Check(w.B["state"] == "Title", at + ": left by the menu"); Tidy(w.B, shipB, at + " left"); w.For(3 + slow); Check(w.A["state"] == "Sea" && w.A["live"] == "False" && w.A.Num("speed") > 0.2f, $"{at}: the host rows on alone, {w.A["state"]} {w.A["speed"]}"); w.B.Do("join"); Check(w.For(15 + slow * 2, () => w.B["state"] == "Sea"), $"{at}: back a second time, {w.B["phase"]} {w.B["state"]}"); w.For(3 + slow); Clean(w.A, at + " again"); Clean(w.B, at + " again");
            }
            if (go == 0 && how == 1) { w.B.Do("restart"); w.B.Do("title"); }
            w.A.Do(how == 2 ? "restart" : "title"); w.For(0.1); Tidy(w.A, shipA, at + " host after"); w.For(1 + slow, () => w.B["state"] != "Sea"); w.For(0.05); Tidy(w.B, shipB, at + " guest after"); w.For(1); string want = how == 2 ? "Prelude" : "Title"; bool Fits(string s) => s == want || want == "Prelude" && s == "Scramble"; Check(Fits(w.A["state"]), $"{at}: the host's {want}: {w.A["state"]}"); Check(Fits(w.B["state"]), $"{at}: and the guest's: {w.B["state"]}"); Check(w.B["phase"] == "Together", at + ": still connected");
            Clean(w.A, at + " after"); Clean(w.B, at + " after"); if (go == 1) break; if (how != 2) w.A.Do("begin"); w.For(4 + slow * 2, () => w.B["state"] == "Prelude" || w.B["state"] == "Scramble"); w.For(0.2); Same(w, "variant", at + " next"); Same(w, "away", at + " next");
        }
        // And the ship once more, from beginning to end.
        if (w.A["state"] == "Title") w.A.Do("begin"); Check(w.For(110, () => w.A["state"] == "Haul" && w.B["state"] == "Haul"), $"{at}: the ship after the sea, {w.A["state"]} {w.B["state"]}"); w.For(1.5 + slow); foreach (var x in new[] { "variant", "cargo", "crew", "sunk", "survived", "score", "fates", "mates", "away" }) Same(w, x, at + " ship after sea"); Clean(w.A, at + " end"); Clean(w.B, at + " end");
    }
    static string Sorted(string s) => string.Join(" ", s.Split(' ').OrderBy(x => x));

    static void Agree(Pair w, string at, float near)
    {
        var a = w.A.Nums("legat"); var b = w.B.Nums("legat"); Check(a.Length == 3 && b.Length == 3 && MathF.Abs(a[0] - b[0]) + MathF.Abs(a[1] - b[1]) < near && MathF.Abs(a[2] - b[2]) % 360 < 3f, $"{at}: the raft lies in the same place: {w.A["legat"]} / {w.B["legat"]}"); w.For(3, () => w.A["leg"] == w.B["leg"]); /* what is asked for on the way takes a moment */ Same(w, "leg", at); Same(w, "aground", at);
    }

    static void Sailing(Pair w, string at, double slow, bool talk)
    {
        double next = 0; var apart = new List<float>(); var turned = new List<float>(); var raft = new List<float>(); float waves = 0; int looks = 0, mixed = 0; float before = 0; double lastNow = 0; float[] was = null; var steps = new List<float>(); string never = null;
        w.Each = () =>
        {
            if (w.A["state"] != "Sea" || w.B["state"] != "Sea") { never ??= w.A["state"] + " " + w.B["state"]; return; } if (w.Now < next) return; next = w.Now + 0.1; looks++; waves = Math.Max(waves, Math.Abs(w.A.Num("sea") - w.B.Num("sea")));
            var x = w.A.Nums("legat"); var y = w.B.Nums("legat"); raft.Add(MathF.Sqrt((x[0] - y[0]) * (x[0] - y[0]) + (x[1] - y[1]) * (x[1] - y[1])));
            foreach (var (m, f) in new[] { (w.A, w.B), (w.B, w.A) }) { var p = m.Nums("meon"); var q = f.Nums("friendon"); if (q.Length == 0 || p[0] != q[0]) { mixed++; continue; } apart.Add(MathF.Sqrt((p[1] - q[1]) * (p[1] - q[1]) + (p[2] - q[2]) * (p[2] - q[2]) + (p[3] - q[3]) * (p[3] - q[3]))); if (p[0] == 1) turned.Add(MathF.Abs(((p[4] - q[4]) % 360 + 540) % 360 - 180)); }
        };
        bool ashore = w.For(420, () => w.A["part"] == "1" && w.B["part"] == "1"); Check(ashore, $"{at}: they reach the island, {w.A["isle"]} m off, {w.A["part"]} {w.B["part"]}"); string took = w.A["legtime"]; w.For(3 + slow); Agree(w, at + " ashore", 0.4f);
        bool off = w.For(120, () => w.A["part"] == "2" && w.B["part"] == "2"); Check(off, $"{at}: and push off again, {w.A["part"]} {w.B["part"]} aground {w.A["aground"]}"); w.For(12); w.A.Do("idle"); w.B.Do("idle"); w.For(20 + slow); w.Each = () => { }; Agree(w, at + " adrift", 0.3f); w.A.Do("busy"); w.B.Do("busy");
        float P(List<float> l, int k) { l.Sort(); return l.Count == 0 ? 99 : l[Math.Min(l.Count - 1, l.Count * k / 100)]; }
        if (talk) Console.WriteLine($"{at}: ashore after {took} s; raft {P(raft, 50):0.00} m apart, {P(raft, 99):0.00} at worst; friend shown {P(apart, 50):0.00} m off, {P(apart, 95):0.00} nearly always, facing {P(turned, 95):0} degrees off; {w.A["leg"]}; host {w.A["did_"]}, guest {w.B["did_"]}");
        Check(waves < 0.25f, $"{at}: waves {waves:0.00} s apart"); Check(never == null, at + ": neither drops out of the voyage: " + never); Check(P(raft, 99) < 0.8f + (float)slow * 0.3f, $"{at}: rafts {P(raft, 99):0.00} m apart"); Check(P(apart, 80) < 1.2f + (float)slow * 0.5f, $"{at}: the friend is shown {P(apart, 80):0.00} m from where they are"); Check(P(turned, 80) < 40, $"{at}: facing {P(turned, 80):0} degrees wrong"); Check(mixed < looks * 0.15 + 5, $"{at}: on the raft for one and not the other {mixed} times in {looks * 2}");
        // What was left behind on the ship and pulled in is the thing itself on both, and only once.
        int kind = int.Parse(new string(w.A["leg"].Split(' ')[1].TakeWhile(char.IsDigit).ToArray())), left = kind - Ahoy.AtSea.LegPlan.FirstItem; if (Check(left >= 0, at + ": something was left behind, " + w.A["leg"])) foreach (var q in new[] { w.A, w.B }) { var its = q["about"].Split(' ').Where(x => x.TakeWhile(char.IsDigit).Count() == left.ToString().Length && x.StartsWith(left.ToString())).ToArray(); Check(its.Length == 1, $"{at}: thing {left}, pulled in, is there {its.Length} times: {q["about"]}"); }
        Check(w.A["leg"].Contains("+0") && w.A["leg"].Contains("+1") && w.A["leg"].Count(c => c == '+') >= 3, at + ": things pulled in: " + w.A["leg"]); Same(w, "seed", at);
    }
}
