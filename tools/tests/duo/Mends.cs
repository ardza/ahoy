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

        // Left alone she goes, and both wake up on the beach; there she can be mended again.
        w.A.Do("mend afloat"); w.For(1 + slow); w.A.Do("mend stand 2 1"); w.B.Do("mend stand 2 4"); w.For(1 + slow); Check(w.A["aground"] == "False" && w.A["onraft"] == "True" && w.B["onraft"] == "True", $"{at}: afloat again, both aboard: {w.A["onraft"]} {w.B["onraft"]}");
        w.A.Do("mend hurt leak 0 2"); w.A.Do("mend water 100"); int wreck = int.Parse(Part(w.A, "wrecks")); double outAt = w.Now; void Out() { if (w.Now < outAt + 25 || Part(w.A, "wrecks") != wreck + "") return; outAt = w.Now; w.A.Do("mend afloat"); w.A.Do("mend stand 2 1"); w.B.Do("mend stand 2 4"); } // these two would row her ashore
        Check(!w.For(50, () => { Out(); return Part(w.A, "wrecks") != wreck + ""; }), at + ": there is time while she is awash: " + w.A["whereabouts"] + w.A["hull"]); Check(w.For(80, () => { Out(); return Part(w.B, "wrecks") == wreck + 1 + ""; }), $"{at}: she breaks up on both: {w.A["hull"]} {w.A["whereabouts"]}"); bool[] with_ = new bool[2]; w.For(6 + slow * 2, () => { with_[0] |= w.A["aground"] == "True" && w.A["onraft"] == "True"; with_[1] |= w.B["aground"] == "True" && w.B["onraft"] == "True"; return with_[0] && with_[1]; }); string where = $"host {w.A["meon"]} guest {w.B["meon"]}, {w.A["whereabouts"]}"; Check(with_[0] && with_[1], $"{at}: both come round on her, on the beach: {where}"); w.For(3); Same("on the beach");
        Check(w.For(25, () => w.A["aground"] == "True"), at + ": she lies on the sand: " + w.A["leg"]); Both("again"); Both("still 1"); Give(w.B, log + 1); w.A.Do("mend whole"); w.A.Do("mend hurt log 4 3"); w.For(0.5 + slow); Ready(w.B, 1, 4, "lashed_log|nailed_board"); w.B.Do("mend press " + Words(w.B["craft"])[0]); Check(w.For(1.5 + slow * 2, () => Part(w.B, "boards") != "0"), at + ": and is mended ashore: " + w.B["hull"]);
        foreach (var p in new[] { w.A, w.B }) foreach (var e in p.Bad) Check(false, $"{at} {p.Name}: {e}"); if (talk) Console.WriteLine($"{at}: {w.A["hull"]}");
    }
}
