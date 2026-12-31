using System;
using System.Linq;

// The raft wearing and being mended with two whole PCs: both see the same damage, each mends a place of their own at the same moment, what mends is used up as it should be, the pillow goes into
// a leak and comes out of it again, a friend who goes and comes back finds her as she is, and when the sea has broken her up both come round on the beach.
static partial class Program
{
    static void Mends(int seed, bool talk)
    {
        double delay = 0.01 + 0.03 * (seed % 4), jitter = 0.02 * (seed % 3), loss = 0.02 * (seed % 3); if (seed % 5 == 4) { delay = 0.12; jitter = 0.1; loss = 0.12; }
        var w = new Pair(seed + 9100, "early", "early", delay, jitter, loss); string at = $"mend {seed} ({delay * 1000:0}+{jitter * 1000:0} ms, {loss * 100:0}% lost)"; double slow = 0.6 + delay * 4 + jitter * 3 + loss * 14;
        void Both(string s) { w.A.Do(s); w.B.Do(s); }
        w.For(1); Both("sea"); Both("making"); w.Connect(); if (!Check(w.For(20, () => w.A["phase"] == "Together" && w.B["phase"] == "Together"), at + ": they meet")) return; w.For(1); w.A.Do("begin");
        Check(w.For(110, () => w.A["state"] == "Haul" && w.B["state"] == "Haul"), at + ": at the haul"); Both("using 1"); w.For(1.5 + slow); Both("again"); w.A.Do("sail"); if (!Check(w.For(4 + slow * 2, () => w.A["state"] == "Sea" && w.B["state"] == "Sea"), at + ": at sea")) return; Both("still 1"); w.For(1 + slow);
        int Id(string id) => Ahoy.ItemCatalog.All.FindIndex(d => d.Id == id); int log = Ahoy.ItemCatalog.All.Count; string Part(Pc p, string k) { var s = Words(p["hull"]); int i = Array.IndexOf(s, k); return i < 0 ? "?" : s[i + 1]; }
        string Raft(Pc p) { var s = p["hull"]; return s.Substring(0, Math.Max(0, s.IndexOf(" water"))); } bool Same(string when) { bool ok = w.For(1.5 + slow * 2, () => Raft(w.A) == Raft(w.B)); return Check(ok, $"{at} {when}: the same raft on both\n   host  {w.A["hull"]}\n   guest {w.B["hull"]}"); }
        bool Holds(Pc p, int n) => Words(p["about"]).Contains(n + "M"); bool There(Pc p, int n) => Words(p["about"]).Any(x => x.TrimEnd('A', 'M', 'F', 'L', 'T') == n + "");
        void Give(Pc p, int n) { w.A.Do($"mend give {n} {(p == w.A ? 0 : 1)}"); w.For(1.5 + slow * 2, () => Holds(p, n)); Check(Holds(p, n), $"{at}: {n} in hand, {p["about"]}"); }
        // Of two ways the better one is offered, when what it takes lies near: a|b.
        void Ready(Pc p, int kind, int i, string craft) { bool ok = w.For(1.5 + slow * 2, () => { p.Do($"mend stand {kind} {i}"); return craft.Split('|').Contains(Words(p["craft"])[0]); }); w.For(1.2 + slow); /* held for as long as it takes */ Check(ok, $"{at}: {p.Name} would {craft} at {kind} {i}, but {p["craft"]}; {p["hull"]}; {p["about"]}"); }
        void Empty(Pc p) { p.Do("drop"); w.For(0.4 + slow); }
        Check(Part(w.A, "wrecks") == "1" && Same("at first"), at + ": sound at first");

        // Each at a place of their own, in the same moment.
        w.A.Do("mend hurt lash 0 2"); w.A.Do("mend hurt log 10 2"); Same("hurt"); Give(w.A, Id("rope")); Give(w.B, log); Ready(w.A, 2, 0, "lashing"); Ready(w.B, 1, 10, "lashed_log|nailed_board"); w.A.Do("mend press lashing"); w.B.Do("mend press " + Words(w.B["craft"])[0]);
        Check(w.For(1.5 + slow * 2, () => Part(w.B, "mends") == "2"), $"{at}: both are mended: {w.B["hull"]}"); Same("mended by both"); Check(Part(w.B, "lash") == "0" && Part(w.B, "knots") != "0" && Part(w.B, "boards") != "0", at + ": and it shows: " + w.B["hull"]);
        w.For(1 + slow); Check(Holds(w.A, Id("rope")) && !There(w.A, log) && !There(w.B, log), $"{at}: there is rope left, and the wood is in the raft: {w.A["about"]}"); w.A.Do("mend stand 2 0"); w.For(0.3); Check(!w.A["craft"].StartsWith("lashing"), at + ": nothing more to lash: " + w.A["craft"]);

        // Four lashings to a coil, and then it is gone.
        for (int k = 1; k < 4; k++) { w.A.Do($"mend hurt lash {k} 1"); w.For(0.3 + slow); string before = Part(w.A, "mends"); for (int go = 0; go < 4 && Part(w.A, "mends") == before; go++) { Ready(w.A, 2, k, "lashing"); w.A.Do("mend press lashing"); w.For(0.6 + slow); } Check(Part(w.A, "mends") != before, $"{at}: lashing {k} is done: {w.A["craft"]} {w.A["hull"]}"); } w.For(1 + slow); Check(!There(w.A, Id("rope")) && !There(w.B, Id("rope")), $"{at}: a coil is used up after four: {w.A["about"]}"); Empty(w.A); Empty(w.B);

        // Both reach for the same leak: it is mended once.
        w.A.Do("mend hurt leak 1 2"); Same("leaking"); Give(w.A, Id("tar")); Give(w.B, Id("sailcloth")); string mends = Part(w.A, "mends"); w.A.Do("mend stand 3 1"); w.B.Do("mend stand 3 1"); w.For(1.2 + slow); string a = Words(w.A["craft"])[0], b = Words(w.B["craft"])[0]; Check(a == "tarred_patch" && b == "tarred_patch", $"{at}: tar here and cloth there make one patch: {a} {b}");
        w.A.Do("mend press " + a); w.B.Do("mend press " + b); w.For(1.5 + slow * 2); Same("one leak, two captains"); Check(int.Parse(Part(w.A, "mends")) == (int.Parse(mends) + 1) % 256, $"{at}: once: {w.A["hull"]}"); Empty(w.A); Empty(w.B);

        // The pillow, by the guest; then a proper patch, and it is aboard again.
        int pillow = Id("pillow"); w.A.Do("mend hurt leak 3 1"); Give(w.B, pillow); Ready(w.B, 3, 3, "pillow_leak"); w.B.Do("mend press pillow_leak"); w.For(1.5 + slow * 2); Same("the pillow is in"); Check(!There(w.A, pillow) && !There(w.B, pillow) && Part(w.B, "plugs") != "0", $"{at}: it is in the leak, not about: {w.B["about"]} {w.B["hull"]}");
        w.Cut(); w.For(8); w.Rejoin(); Check(w.For(15 + slow * 2, () => w.B["state"] == "Sea"), at + ": the friend is back"); w.B.Do("still 1"); w.For(1 + slow); Same("back again");
        Give(w.A, Id("tar")); Ready(w.A, 3, 3, "tarred_seam|tarred_patch"); w.A.Do("mend press " + Words(w.A["craft"])[0]); w.For(1.5 + slow * 2); Same("tarred"); Check(There(w.A, pillow) && There(w.B, pillow), $"{at}: the pillow is free again: {w.A["about"]} | {w.B["about"]}"); Empty(w.A);

        // Left alone she goes, with everything on her but what is in their hands, and both wake up on the beach.
        w.A.Do("mend afloat"); w.For(1 + slow); w.A.Do("mend stand 2 1"); w.B.Do("mend stand 2 4"); w.For(1 + slow); Check(w.A["aground"] == "False" && w.A["onraft"] == "True" && w.B["onraft"] == "True", $"{at}: afloat again, both aboard: {w.A["onraft"]} {w.B["onraft"]}");
        int cutlass = Id("cutlass"), hammer = Id("hammer"); Give(w.A, cutlass); Give(w.B, hammer); Give(w.A, Id("spoon")); Give(w.B, Id("limes")); /* pockets: those go too */ w.A.Do("mend hurt leak 0 2"); w.A.Do("mend water 100"); int wreck = int.Parse(Part(w.A, "wrecks")); double outAt = w.Now; void Out() { if (w.Now < outAt + 25 || Part(w.A, "wrecks") != wreck + "") return; outAt = w.Now; w.A.Do("mend afloat"); w.A.Do("mend stand 2 1"); w.B.Do("mend stand 2 4"); } // these two would row her ashore
        Check(!w.For(50, () => { Out(); return Part(w.A, "wrecks") != wreck + ""; }), at + ": there is time while she is awash: " + w.A["whereabouts"] + w.A["hull"]); Check(w.For(80, () => { Out(); return Part(w.B, "wrecks") == wreck + 1 + ""; }), $"{at}: she breaks up on both: {w.A["hull"]} {w.A["whereabouts"]}"); w.For(6 + slow * 2); Same("she is gone");
        bool NoRaft(Pc p) => p["hull"].Contains("frame None") && p["onraft"] == "False"; Check(NoRaft(w.A) && NoRaft(w.B), $"{at}: there is no raft on either: {w.A["hull"]} | {w.B["hull"]}"); string mine = string.Join(" ", Words(w.A["about"]).Where(x => int.Parse(x.TrimEnd('A', 'M', 'F', 'L', 'T')) < log && !x.EndsWith("L"))), theirs = string.Join(" ", Words(w.B["about"]).Where(x => int.Parse(x.TrimEnd('A', 'M', 'F', 'L', 'T')) < log && !x.EndsWith("L")));
        Check(mine == string.Join(" ", new[] { (cutlass, "M"), (hammer, "F") }.OrderBy(x => x.Item1).Select(x => x.Item1 + x.Item2)) && theirs == string.Join(" ", new[] { (cutlass, "F"), (hammer, "M") }.OrderBy(x => x.Item1).Select(x => x.Item1 + x.Item2)), $"{at}: each has what was in their hands and nothing else is left: {w.A["about"]} | {w.B["about"]}");
        var pa = w.A.Nums("me"); var pb = w.B.Nums("me"); Check(Far(pa, pb) < 8f && pa[1] > -0.2f && w.A["swims"] == "False" && w.B["swims"] == "False", $"{at}: on the beach, near each other: {w.A["me"]} | {w.B["me"]}"); Check(w.A["state"] == "Sea" && w.B["state"] == "Sea", at + ": and the run goes on");

        // The first log by the guest, and then one from each at the same moment.
        void Can(Pc p, string craft) { bool ok = w.For(2 + slow * 2, () => Words(p["craft"])[0] == craft); w.For(0.4 + slow); Check(ok, $"{at}: {p.Name} would {craft}, but {p["craft"]}; {p["hull"]}; {p["about"]}; {p["whereabouts"]}"); } int Logs() => Convert.ToInt32(Part(w.A, "frame") == "Logs" ? Words(w.A["hull"])[Array.IndexOf(Words(w.A["hull"]), "frame") + 2] : "0", 16) >> 2 & 7;
        Empty(w.A); Empty(w.B); Give(w.B, log); w.B.Do("mend spot"); Can(w.B, "laid_log"); w.B.Do("mend press laid_log"); w.For(1.5 + slow * 2); Same("one log"); Check(Part(w.B, "frame") == "Logs" && !Holds(w.B, log), $"{at}: it lies there: {w.B["hull"]} {w.B["about"]}");
        Give(w.A, log + 1); Give(w.B, log + 2); w.A.Do("mend beside 1.2 0 0 0"); w.B.Do("mend beside -1.2 0 0 0"); Can(w.A, "laid_log"); Can(w.B, "laid_log"); w.A.Do("mend press laid_log"); w.B.Do("mend press laid_log"); w.For(1.5 + slow * 2); Same("three logs"); Check(!Holds(w.A, log + 1) && !Holds(w.B, log + 2) && Logs() == 3, $"{at}: both are in her: {w.A["about"]} {w.A["hull"]}");
        // Each a knot at the same moment, and then both the same one.
        int rope = Id("rope"); Give(w.A, rope); int vines = Enumerable.Range(0, Ahoy.ItemCatalog.Numbers).Last(n => Ahoy.ItemCatalog.Numbered(n).Id == "rope"); Give(w.B, vines); string Tied() => Words(w.A["hull"])[Array.IndexOf(Words(w.A["hull"]), "frame") + 3]; int Knots() => System.Numerics.BitOperations.PopCount(Convert.ToUInt32(Tied(), 16));
        w.A.Do("mend knot 0 0"); w.B.Do("mend knot 1 1"); Can(w.A, "tied_logs"); Can(w.B, "tied_logs"); w.A.Do("mend press tied_logs"); w.B.Do("mend press tied_logs"); w.For(1.5 + slow * 2); Same("two knots at once"); Check(Knots() == 2, $"{at}: two knots: {w.A["hull"]}");
        w.A.Do("mend push"); w.For(5 + slow); Check(w.A["aground"] == "True", at + ": she doesn't go before she holds");
        w.A.Do("mend knot 0 1"); w.B.Do("mend knot 0 1"); Can(w.A, "tied_logs"); Can(w.B, "tied_logs"); w.A.Do("mend press tied_logs"); w.B.Do("mend press tied_logs"); w.For(1.5 + slow * 2); Same("one knot, two captains"); /* whoever comes second ties the one next to it, if that is in reach: nobody works for nothing */ Check(Knots() == 3 || Knots() == 4, $"{at}: it is tied once: {w.A["hull"]}");
        // The friend goes and comes back while she is half done.
        w.Cut(); w.For(8); w.Rejoin(); Check(w.For(15 + slow * 2, () => w.B["state"] == "Sea"), at + ": the friend is back at the half built one"); w.B.Do("still 1"); w.For(1 + slow); Same("half built, back again");
        if (Knots() == 3) { w.A.Do("mend knot 1 0"); Can(w.A, "tied_logs"); w.A.Do("mend press tied_logs"); } w.For(1.5 + slow * 2); Same("she holds"); Check(Knots() == 4, $"{at}: four knots: {w.A["hull"]}"); Empty(w.A); Empty(w.B);
        // As many more as it takes for everybody who came ashore with them; before that nobody leaves.
        int mates = Words(w.A["onher"]).Length; if (mates > 0) { w.A.Do("mend beside -1.4 0 0 0"); w.For(0.4); w.A.Do("mend push"); w.For(5 + slow); Check(w.A["aground"] == "True", $"{at}: not without the {mates} others"); }
        for (int k = 0; k < mates; k++)
        {
            int n = Logs(); double edge = n * 0.25 + 0.7; Give(w.A, log); w.A.Do(FormattableString.Invariant($"mend beside {edge:0.00} 0 0 0")); Can(w.A, "laid_log"); w.A.Do("mend press laid_log"); w.For(1.5 + slow * 2); Same("another log"); Check(Logs() == n + 1, $"{at}: {n + 1} logs: {w.A["hull"]}"); Empty(w.A);
            for (int e = 0; e < 2; e++) { int had = Knots(); Give(w.A, rope); w.A.Do($"mend knot {n - 1} {e}"); Can(w.A, "tied_logs"); w.A.Do("mend press tied_logs"); w.For(1.5 + slow * 2); Check(Knots() == had + 1, $"{at}: and tied: {w.A["hull"]}"); Empty(w.A); }
        }
        // One of the logs is rotten: the guest puts a fresh one there, and it is as it was.
        w.A.Do("mend soak 0 1500"); w.For(0.5 + slow); Same("one log is old"); Check(Part(w.B, "old") == "3", $"{at}: and both see it: {w.B["hull"]}"); { string done = Part(w.A, "mends"); Give(w.B, log + 1); w.B.Do("mend onlog 0"); Can(w.B, "fresh_log"); w.B.Do("mend press fresh_log"); w.For(1.5 + slow * 2); Same("a fresh one"); Check(Part(w.A, "old") == "0" && Part(w.A, "mends") != done && !Holds(w.B, log + 1), $"{at}: the guest has changed it: {w.A["hull"]} {w.B["about"]}"); Empty(w.B); }
        // One more laid by her and not tied stays on the sand.
        Give(w.B, log + 3); double wide = Logs() * 0.25 + 0.75; string Side(double x) => FormattableString.Invariant($"mend beside {x:0.00} 0 0 0"); w.B.Do(Side(wide)); Can(w.B, "laid_log"); w.B.Do("mend press laid_log"); w.For(1.5 + slow * 2); Same("a loose one"); w.A.Do(Side(-wide - 0.1)); w.B.Do(Side(wide + 0.4)); w.For(0.5 + slow); if (talk) Console.WriteLine(w.A["minds"]); w.A.Do("mend push"); if (talk) for (int i = 0; i < 4; i++) { Console.WriteLine(w.A["minds"]); w.For(1); } w.For(0.3); w.A.Do("mend aboard"); w.B.Do("mend aboard");
        Check(w.For(40 + slow * 2, () => w.A["aground"] == "False" && w.B["aground"] == "False"), $"{at}: off the sand: {w.A["whereabouts"]} {w.A["minds"]}"); w.For(1 + slow); Same("afloat"); Check(Enumerable.Range(log, Ahoy.ItemCatalog.Driftwood).Count(n => There(w.A, n)) >= 1 && Enumerable.Range(log, Ahoy.ItemCatalog.Driftwood).All(n => There(w.A, n) == There(w.B, n)), $"{at}: the loose one is a log on the sand again: {w.A["about"]} | {w.B["about"]}");
        // Water out of her, by the guest with bare hands and by the host with the pot.
        double Water(Pc p) => double.Parse(Part(p, "water"), System.Globalization.CultureInfo.InvariantCulture); w.A.Do("mend afloat"); w.For(0.5 + slow); w.A.Do("mend aboard"); w.B.Do("mend aboard"); w.A.Do("mend water 60"); int pot = Enumerable.Range(0, Ahoy.ItemCatalog.Numbers).First(n => Ahoy.ItemCatalog.Numbered(n).Id == "pot"); Give(w.A, pot); w.A.Do("mend aboard"); w.For(0.5 + slow); w.A.Do("mend water 60"); w.For(0.5 + slow); Can(w.A, "bailing"); Can(w.B, "bailing_hands"); w.A.Do("mend water 60"); w.For(0.5 + slow);
        for (int k = 0; k < 8; k++) { w.A.Do("mend press bailing"); w.B.Do("mend press bailing_hands"); w.For(0.6); } w.For(1 + slow * 2); Check(Water(w.A) <= 0.45 && Math.Abs(Water(w.A) - Water(w.B)) < 0.11, $"{at}: bailed by both: {Water(w.A)} {Water(w.B)} {w.B["craft"]}");
        foreach (var p in new[] { w.A, w.B }) foreach (var e in p.Bad) Check(false, $"{at} {p.Name}: {e}"); if (talk) Console.WriteLine($"{at}: {w.A["hull"]}");
    }
}
