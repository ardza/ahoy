using System;
using System.Linq;
// Sailing on from the first island to the second, alone and for two: "DuoTests onward from to [talk]". With BIGGER=1 CAVES=1, as the game has it.
static partial class Program
{
    const string TrySailOn = "try 128"; // straight to the first beach, and on from there

    static void OnwardAlone(bool talk)
    {
        var p = new Pc("solo", "early", 7, 5, 1 / 60d, () => false, b => 0, (d, n, r) => { }); bool For(double s, Func<bool> until = null) { for (double t = 0; t < s; t += p.Step) { p.Frame(p.Step); if (until != null && until()) return true; } return until == null; }
        string at = "alone"; For(1); p.Do("sea"); p.Do("nomore"); p.Do(TrySailOn); p.Do("solo"); Check(For(20, () => p["state"] == "Sea"), at + ": gets there, " + p["state"]); Check(For(60, () => p["part"] == "1"), at + ": ashore on the first"); Check(For(90, () => p["part"] == "2"), at + ": off again, " + p["whereabouts"]); string crew = p["crew"], cargo = p["cargo"], lies = p["lies"], needs = ""; float t0 = p.Num("legtime");
        Check(For(420, () => { if (p["second"] != "True") { cargo = p["cargo"]; needs = p["needs"]; lies = p["lies"]; } return p["second"] == "True"; }), $"{at}: the second takes over, {p["whereabouts"]}, the other {p["wayoff"]} m off"); Check(p["crew"] == crew && p["cargo"] == cargo, $"{at}: crew and cargo come along: {crew} / {p["crew"]}\n   {cargo}\n   {p["cargo"]}"); Close(needs, p["needs"], at);
        Check(For(200, () => p["part"] == "1" && p["aground"] == "True"), $"{at}: ashore on the second, {p["whereabouts"]}"); float t1 = p.Num("legtime"); For(6); Second(p, lies, cargo, at, talk); if (talk) Console.WriteLine($"{at}: {t1 - t0:0} s from beach to beach; {p["cargo"]}; prompts {p["prompts"]}"); For(60); Clean(p, at);
        // Without it the sea ends at the first, as before.
        p = new Pc("solo", "early", 7, 5, 1 / 60d, () => false, b => 0, (d, n, r) => { }); For(1); p.Do("sea"); p.Do("try " + (128u | 2048u << 16)); p.Do("solo"); Check(For(20, () => p["state"] == "Sea"), at + ": and without it"); Check(p["wayoff"] == "999" && uint.Parse(p["seed"]) < 1u << 30, at + ": there is nothing further on"); Clean(p, at + " without it");
    }
    static void Close(string a, string b, string at) { var x = a.Split(' ').Select(float.Parse).ToArray(); var y = b.Split(' ').Select(float.Parse).ToArray(); Check(MathF.Abs(x[0] - y[0]) < 0.01f && MathF.Abs(x[1] - y[1]) < 0.01f && x.Skip(2).SequenceEqual(y.Skip(2)), $"{at}: food, water and stores come along: {a} / {b}"); }

    /// What lies on the second island, and that what they left on the first is still there.
    static void Second(Pc p, string before, string cargo, string at, bool talk)
    {
        var now = p["lies"].Split(' ', StringSplitOptions.RemoveEmptyEntries); var was = before.Split(' ', StringSplitOptions.RemoveEmptyEntries); int took = p["cargo"].Split(' ').Except(cargo.Split(' ')).Count(x => !x.StartsWith("sea_") && x != "driftwood"), ship = now.Count(x => x.EndsWith(":2s")) + took, wood = now.Count(x => x.EndsWith(":2w")); if (talk) Console.WriteLine($"{at}: on the second {string.Join(" ", now.Where(x => x.Contains(":2")))}; still on the first {now.Count(x => x.Contains(":1"))} of {was.Count(x => x.Contains(":1"))}");
        Check(ship == Ahoy.AtSea.Voyage.Finds, $"{at}: things from the ship on the second, and already picked up: {ship}; {p["about"]}"); Check(wood >= 2, $"{at}: driftwood on the second: {wood}"); foreach (var x in was.Where(x => x.EndsWith(":1s"))) Check(now.Contains(x), $"{at}: {x} was left on the first, and isn't there any more");
        var said = p["prompts"].Split('|'); Check(!said.Contains("Dig"), at + ": nothing to dig for"); Check(said.Count(x => x == "Push off") == 1 && said.Count(x => x == "Hand to Oda") <= 1, at + ": everything to do is there once: " + p["prompts"]); Check(!said.Contains("Fill the cask"), at + ": no spring");
    }

    static void Onward(int seed, bool talk)
    {
        double delay = 0.01 + 0.03 * (seed % 4), jitter = 0.02 * (seed % 3), loss = 0.02 * (seed % 3), slow = delay * 4 + jitter * 4 + loss * 12; var w = new Pair(900 + seed, "early", "early", delay, jitter, loss); string at = $"onward {seed} ({delay * 1000:0}+{jitter * 1000:0} ms, {loss * 100:0}% lost)";
        w.For(1); foreach (var p in new[] { w.A, w.B }) { p.Do("sea"); p.Do("nomore"); p.Do(TrySailOn); } w.Connect(); if (!Check(w.For(20, () => w.A["phase"] == "Together" && w.B["phase"] == "Together"), at + ": they meet")) return; w.For(1); w.A.Do("begin");
        Check(w.For(30, () => w.A["state"] == "Sea" && w.B["state"] == "Sea"), $"{at}: both get there, {w.A["state"]} {w.B["state"]}"); Check(w.For(80, () => w.A["part"] == "1" && w.B["part"] == "1"), at + ": both ashore on the first");
        // One of them stays on the sand. The other pushes off alone and gets nowhere near the second.
        w.For(20); w.B.Do("idle"); w.A.Do("rowoff"); float closest = 999f; w.Each = () => closest = MathF.Min(closest, w.A.Num("wayoff")); w.For(230); w.Each = () => { }; Check(w.A["second"] == "False" && w.B["second"] == "False" && closest < 150f && closest > 45f, $"{at}: without the friend nobody sails on: {closest:0} m off the second at the nearest, now {w.A["whereabouts"]}");
        w.A.Do("rowback"); Check(w.For(200, () => w.A["part"] == "1" && w.A["aground"] == "True"), $"{at}: and back to fetch them, {w.A["whereabouts"]}"); w.B.Do("busy"); Check(w.For(150, () => w.A["part"] == "2" && w.B["part"] == "2"), $"{at}: off again together, {w.A["whereabouts"]}, {w.A["part"]} {w.B["part"]}");
        string crew = w.A["crew"], cargo = "", lies = "", needs = ""; float t0 = w.A.Num("legtime"), worst = 0f; double next = 0, late = -1, hostAt = 0; w.Each = () =>
        {
            if (w.Now < next) return; next = w.Now + 0.05; bool a = w.A["second"] == "True", b = w.B["second"] == "True"; if (!a) { cargo = w.A["cargo"]; lies = w.A["lies"]; needs = w.A["needs"]; hostAt = w.Now; } else if (b && late < 0) late = w.Now - hostAt;
            var x = w.A.Nums("legat"); var y = w.B.Nums("legat"); worst = MathF.Max(worst, MathF.Sqrt((x[0] - y[0]) * (x[0] - y[0]) + (x[1] - y[1]) * (x[1] - y[1])));
        };
        bool over = w.For(420, () => w.A["second"] == "True"); Check(over, $"{at}: the second takes over, {w.A["whereabouts"]}, the other {w.A["wayoff"]} m off, raft {w.A["onraft"]} {w.B["onraft"]}"); if (!over) { Clean(w.A, at); Clean(w.B, at); return; } string had = w.A["needs"]; w.For(1 + slow); Check(w.B["second"] == "True" && late < 0.5 + slow, $"{at}: on both PCs, {late:0.00} s later"); Same(w, "seed", at);
        Close(needs, had, at); Check(w.A["crew"] == crew && Sorted(w.B["crew"]) == Sorted(crew), $"{at}: the crew come along: {crew} / {w.A["crew"]} / {w.B["crew"]}"); Check(w.A["cargo"].StartsWith(cargo), $"{at}: the cargo comes along\n   {cargo}\n   {w.A["cargo"]}");
        Check(w.For(200, () => w.A["part"] == "1" && w.B["part"] == "1" && w.A["aground"] == "True"), $"{at}: both ashore on the second, {w.A["whereabouts"]}"); float t1 = w.A.Num("legtime"); w.For(6 + slow); w.Each = () => { }; Check(worst < 0.8f + (float)slow * 0.3f, $"{at}: rafts {worst:0.00} m apart at worst");
        Second(w.A, lies, cargo, at + " host", talk); Second(w.B, lies, cargo, at + " guest", false); Agree(w, at + " on the second", 0.4f); w.For(3, () => w.A["lies"] == w.B["lies"]); Same(w, "lies", at); Check(Sorted(w.A["cargo"]) == Sorted(w.B["cargo"]), $"{at}: the same cargo\n   {w.A["cargo"]}\n   {w.B["cargo"]}"); if (talk) Console.WriteLine($"{at}: {t1 - t0:0} s from beach to beach, the friend's PC {late:0.00} s behind, rafts {worst:0.00} m apart at worst; prompts {w.A["prompts"]}");
        Clean(w.A, at); Clean(w.B, at);
        // The friend's line goes dead, and they dial in again: at the second island, not at the first.
        w.Cut(); w.For(10); w.Rejoin(); Check(w.For(14 + slow * 2, () => w.B["state"] == "Sea"), $"{at}: the friend comes back, {w.B["phase"]} {w.B["state"]}"); w.For(6 + slow); Check(w.B["second"] == "True", at + ": to the second island"); Same(w, "seed", at + " rejoined"); w.For(3, () => w.A["lies"] == w.B["lies"]); Same(w, "lies", at + " rejoined"); Clean(w.A, at + " rejoined"); Clean(w.B, at + " rejoined");
    }

    /// The raft as she is, without the water in her, which rises and is bailed all the time.
    static string Boat(Pc p) { var s = p["hull"]; int i = s.IndexOf(" water"); return (i < 0 ? s : s.Substring(0, i)) + " | " + p["rigs"]; }

    /// The shark on the way across, and the raft damaged, mended and rigged: she is the same after the change of islands as before it, and so is the shark. Seed 0 alone, the others for two.
    static void Biting(int seed, bool talk)
    {
        bool two = seed > 0; double delay = 0.01 + 0.03 * (seed % 4), jitter = 0.02 * (seed % 3), loss = 0.02 * (seed % 3), slow = delay * 4 + jitter * 4 + loss * 12; string at = $"biting {seed}"; Pc A, B = null; Pair w = null; double now = 0; Action each = () => { };
        bool For(double s, Func<bool> until = null)
        {
            if (two) { w.Each = each; return w.For(s, until); }
            for (double t = 0; t < s; t += A.Step) { A.Frame(A.Step); now += A.Step; each(); if (until != null && until()) return true; } return until == null;
        }
        if (two) { w = new Pair(1500 + seed, "early", "early", delay, jitter, loss); A = w.A; B = w.B; } else A = new Pc("solo", "early", 7, 5, 1 / 60d, () => false, b => 0, (d, n, r) => { });
        For(1); foreach (var p in new[] { A, B }) if (p != null) { p.Do("sea"); p.Do("nomore"); p.Do("bites"); p.Do(TrySailOn); }
        if (two) { w.Connect(); if (!Check(For(20, () => A["phase"] == "Together" && B["phase"] == "Together"), at + ": they meet")) return; For(1); A.Do("begin"); } else A.Do("solo");
        Check(For(30, () => A["state"] == "Sea" && (B == null || B["state"] == "Sea")), at + ": out at sea"); Check(For(80, () => A["part"] == "1" && (B == null || B["part"] == "1")), at + ": ashore on the first");
        A.Do("mend patched"); A.Do("mend hurt log 10 2"); A.Do("mend hurt lash 3 2"); A.Do("mend rig 1 barrel rope"); A.Do("mend rig 2 oar sailcloth"); For(2 + slow); string rigs = A["rigs"], fitted = Boat(A); Check(B == null || Boat(B) == fitted, $"{at}: rigged and mended, on both\n   {fitted}\n   {(B == null ? "" : Boat(B))}");
        Check(For(150, () => A["part"] == "2" && (B == null || B["part"] == "2")), at + ": off again"); A.Do("sharkcomes");
        string before = "", shark = "", did = ""; int visits = 0, bites = 0; bool about = false, differ = false; float worst = 0f; string wear = Words(A["shark"])[4]; double apart = 0, most = 0, last = 0; var phases = new System.Collections.Generic.List<string>();
        each = () =>
        {
            double t = two ? w.Now : now; if (A["second"] != "True") { before = Boat(A); shark = A["shark"]; }
            var s = Words(A["shark"]); bool here = s[0] != "None"; if (here && !about) visits++; about = here; if (phases.Count == 0 || phases[^1] != s[0]) phases.Add(s[0]); if (s[4] != wear) { bites++; wear = s[4]; }
            if (B != null) { bool same = Words(B["shark"])[0] == s[0] && Boat(B).Split('|')[0] == Boat(A).Split('|')[0]; apart = same ? 0 : apart + (t - last); most = Math.Max(most, apart); var x = A.Nums("legat"); var y = B.Nums("legat"); worst = MathF.Max(worst, MathF.Sqrt((x[0] - y[0]) * (x[0] - y[0]) + (x[1] - y[1]) * (x[1] - y[1]))); } last = t;
        };
        bool over = For(500, () => A["second"] == "True"); Check(over, $"{at}: the second takes over, {A["whereabouts"]}, {A["wayoff"]}"); if (!over) return; string after = Boat(A), sharkThen = A["shark"];
        Check(after == before, $"{at}: the raft is as she was a frame before\n   {before}\n   {after}"); Check(sharkThen == shark || Words(sharkThen)[0] == Words(shark)[0], $"{at}: and so is the shark: {shark} / {sharkThen}"); Check(A["rigs"] == rigs, $"{at}: what was rigged up still is: {rigs} / {A["rigs"]}"); int visited = visits;
        if (B != null) { For(1.5 + slow * 2, () => B["second"] == "True" && Boat(A) == Boat(B)); Check(Boat(A) == Boat(B), $"{at}: the same raft on both\n   {Boat(A)}\n   {Boat(B)}"); }
        // Once more on the other side of it, where it is the second island it must keep away from.
        A.Do("sharkcomes"); Check(For(300, () => A["part"] == "1" && A["aground"] == "True"), $"{at}: ashore on the second, {A["whereabouts"]}"); For(6 + slow); Check(Words(A["shark"])[0] == "None" || Words(A["shark"])[0] == "Dead", $"{at}: and it is gone from the beach: {A["shark"]}");
        Check(visits > 0, at + ": it came at all"); if (B != null) { Check(most < 1.0 + slow * 2, $"{at}: the same shark and the same damage on both, {most:0.00} s different at most"); Check(worst < 0.8f + (float)slow * 0.3f, $"{at}: rafts {worst:0.00} m apart at worst"); Check(Boat(A) == Boat(B), $"{at}: the same raft on the beach\n   {Boat(A)}\n   {Boat(B)}"); Clean(B, at); } Clean(A, at);
        if (talk) Console.WriteLine($"{at}: it came {visited} times before and {visits - visited} after the change of islands, {bites} bites into the raft; as they changed it was {Words(shark)[0]}; {string.Join(" ", phases)}\n   {fitted}\n   {before}\n   {Boat(A)}");
    }
}
