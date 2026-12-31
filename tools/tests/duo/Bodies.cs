using System;
using System.Linq;

// The captains' bodies with two whole PCs: each hurts and is hurt on their own PC, whoever leads decides, both see the same; one gets the other up on a poor line; both down is the end; a friend who goes leaves nobody stuck.
static partial class Program
{
    static void Bodies(int seed, bool talk)
    {
        double delay = 0.01 + 0.03 * (seed % 4), jitter = 0.02 * (seed % 3), loss = 0.02 * (seed % 3); if (seed % 5 == 4) { delay = 0.12; jitter = 0.1; loss = 0.12; }
        var w = new Pair(seed + 9100, "early", "early", delay, jitter, loss); string at = $"body {seed} ({delay * 1000:0}+{jitter * 1000:0} ms, {loss * 100:0}% lost)"; double slow = 0.4 + delay * 4 + jitter * 3 + loss * 12;
        void Both(string s) { w.A.Do(s); w.B.Do(s); } string Of(Pc p, int who) { var x = p["body both"].Split(' '); return x.Length > who ? x[who] : "-"; } Pc P(int who) => who == 0 ? w.A : w.B;
        w.For(1); Both("sea"); w.A.Do("body on"); w.B.Do("body off"); w.Connect(); if (!Check(w.For(20, () => w.A["phase"] == "Together" && w.B["phase"] == "Together"), at + ": they meet")) return; w.For(1); w.A.Do("begin");
        void Out() { Check(w.For(110, () => w.A["state"] == "Haul" && w.B["state"] == "Haul"), at + ": at the haul"); w.For(1.5 + slow); Both("again"); w.A.Do("sail"); Check(w.For(6 + slow * 2, () => w.A["state"] == "Sea" && w.B["state"] == "Sea"), at + ": at sea"); Both("still 1"); w.For(3 + slow); }
        Out(); Check(w.B["body both"] != "-", at + ": the host's rules hold for both");
        void Up(string when) { Check(w.For(12 + slow * 3, () => Of(w.A, 0).StartsWith("Up") && Of(w.A, 1).StartsWith("Up") && Of(w.B, 0).StartsWith("Up") && Of(w.B, 1).StartsWith("Up")), $"{at} {when}: both up on both: {w.A["body both"]} | {w.B["body both"]}"); w.For(3); }
        bool Fell(int who, string how, string when) { P(who).Do("body blow Down " + how); bool own = P(who)["body lies"] == "True"; Check(own, $"{at} {when}: at once on their own PC"); return Check(w.For(2 + slow * 3, () => Of(w.A, who).StartsWith("Down") && Of(w.B, who).StartsWith("Down")), $"{at} {when}: down on both: {w.A["body both"]} | {w.B["body both"]}"); }

        // Each their own needs; the guest's come from the host.
        w.A.Do("body food 1 70 90"); w.For(1 + slow); Check((w.B["body fed"].Split(' ')[1] + "0").StartsWith("0.7/") || w.B["body fed"].Split(' ')[1].StartsWith("0.6") || w.B["body fed"].Split(' ')[1].StartsWith("0.7") && w.A["body fed"].Split(' ')[0].StartsWith("0.8"), $"{at}: each hungry by themselves, {w.A["body fed"]} | {w.B["body fed"]}");
        // Doc aboard sees to it himself.
        if (w.A["crew"].Contains("doc")) { Fell(1, "Shark", "Doc aboard"); Check(w.For(13 + slow * 2, () => Of(w.B, 1).StartsWith("Up/Doc") && Of(w.A, 1).StartsWith("Up/Doc")), $"{at}: Doc gets them up: {w.A["body both"]} | {w.B["body both"]}"); Check(!Of(w.B, 1).Contains("limps"), at + ": and well"); w.For(3); }
        else Console.WriteLine(at + ": Doc isn't with them");
        Check(w.For(420, () => w.A["part"] == "1" && w.B["part"] == "1"), at + ": they land"); w.For(6 + slow); w.A.Do("hand away 25"); w.For(1 + slow); w.B.Do("hand friend"); w.For(1 + slow); w.A.Do("body food 0 90 90"); w.A.Do("body food 1 90 90"); w.For(1);
        double[] took = new double[4]; int n = 0;
        for (int who = 0; who < 2; who++)
        {
            string when = who == 0 ? "the host down" : "the guest down"; var me = P(who); var other = P(1 - who); if (!Fell(who, "Fall", when)) return; w.For(8); Check(Of(w.A, who).StartsWith("Down/None") && Of(w.B, who).StartsWith("Down/None"), $"{at} {when}: stays down");
            // Let go of too soon.
            other.Do("body near"); w.For(0.5 + slow); other.Do("body holds 1"); w.For(1.2 + slow); other.Do("body holds 0"); w.For(1 + slow); Check(Of(w.A, who).StartsWith("Down"), $"{at} {when}: letting go stops it, {w.A["body both"]}");
            other.Do("body holds " + (1 + (who + seed) % 2)); double from = w.Now; string acts = ""; bool up = w.For(16 + slow * 3, () => { string x = me["body acts"] + " | " + other["body seen"]; if (!acts.EndsWith(x)) acts += "\n   " + x; return Of(w.A, who).StartsWith("Rising") && Of(w.B, who).StartsWith("Rising"); }); took[n++] = w.Now - from; string both = w.A["body both"]; other.Do("body holds 0");
            Check(up, $"{at} {when}: got up by the friend, {both} | {w.B["body both"]}"); Check(took[n - 1] < 9 + slow * 3, $"{at} {when}: in {took[n - 1]:0.0} s"); Check(acts.Contains((who + seed) % 2 == 0 ? "WakeWet" : "WakeDry") && acts.Contains((who + seed) % 2 == 0 ? "Pee" : "ShakeSlap"), $"{at} {when}: seen: {acts}"); if (talk) Console.WriteLine($"{at} {when}: {both}, {took[n - 1]:0.0} s{acts}"); Up(when);
            Check(!Of(w.A, who).Contains("weak") && w.A["body mark"].StartsWith("None"), $"{at} {when}: nothing taken, not weak");
        }
        // One lets themselves wake: the friend is far off.
        w.A.Do("body blow Down Fall"); w.For(3 + slow); if (Of(w.A, 0).StartsWith("Up")) { w.For(1); w.A.Do("body blow Down Fall"); w.For(3); } w.For(5 + slow); Check(w.A["body may"] == "True", at + ": may get up by themselves: " + w.A["body both"]); w.A.Do("body wake"); w.For(2 + slow); Check(Of(w.B, 0).Contains("Alone"), at + ": and does: " + w.B["body both"]); Up("alone"); Check(Of(w.B, 0).Contains("weak"), at + ": weak on both");
        // Washed up, the two of them, on their own PCs.
        Both("body washed"); w.For(1.5 + slow * 2); Check(Of(w.A, 1).Contains("Alone") && Of(w.B, 1).Contains("weak"), at + ": washed up: " + w.A["body both"] + " | " + w.B["body both"]); Up("washed up");
        // The friend's line dies with the captain down: then as if alone. Back again, all is as it was.
        w.A.Do("body food 0 90 90"); w.A.Do("body food 1 90 90"); w.For(140); w.A.Do("body food 0 90 90"); w.A.Do("body food 1 90 90"); w.For(140); w.A.Do("body food 0 90 90"); w.A.Do("body food 1 90 90"); w.For(1); if (w.A["state"] != "Sea") { Console.WriteLine(at + ": no longer at sea, " + w.A["state"]); return; }
        if (seed % 2 == 0) { Fell(0, "Shark", "cut off"); w.Cut(); w.For(16); w.A.Do("body wake"); w.For(9); Check(Of(w.A, 0).StartsWith("Up") && w.A["state"] == "Sea", at + ": alone gets up alone: " + w.A["body both"]); w.Rejoin(); Check(w.For(40, () => w.B["state"] == "Sea" && w.B["body both"] == w.A["body both"]), $"{at}: back: {w.A["body both"]} | {w.B["body both"]} {w.B["state"]}"); w.For(4 + slow); Both("still 1"); }
        // Both at once, away from the raft and Doc.
        w.A.Do("hand away 25"); w.For(1 + slow); w.B.Do("hand friend"); w.For(1 + slow);
        w.A.Do("body blow Down Fall"); w.For(0.4); w.B.Do("body blow Down Shark"); bool over = w.For(8 + slow * 3, () => w.A["state"] == "Haul" && w.B["state"] == "Haul"); Check(over, $"{at}: both down is the end on both: {w.A["state"]} {w.B["state"]} {w.A["body both"]} | {w.B["body both"]}"); w.For(1 + slow); Check(w.A["survived"] == "False" && w.B["survived"] == "False", at + ": and it is lost");
        Both("still 0"); w.A.Do("restart"); w.For(4 + slow); Check(w.A["state"] != "Haul" && w.B["state"] != "Haul", $"{at}: and again from the start: {w.A["state"]} {w.B["state"]}"); Out(); Check(w.A["body both"] == "Up/None Up/None" && w.B["body both"] == "Up/None Up/None" && w.A["body over"] == "False", $"{at}: sound again: {w.A["body both"]} | {w.B["body both"]}");
        foreach (var p in new[] { w.A, w.B }) foreach (var e in p.Bad) Check(false, $"{at}: {p.Name}: {e}");
    }
}
