// Pip and his pillow in the leak: the same on both PCs, whichever leak it is, and he sits as always once it is out. "DuoTests pip a b".
using System;
using System.Linq;

static partial class Program
{
    static void PipIsSad(int seed, bool talk)
    {
        var w = new Pair(seed + 9700, "early", "early", 0.05 + 0.03 * (seed % 3), 0.02 * (seed % 3), 0.02 * (seed % 3)); string at = $"pip {seed}"; void Both(string s) { w.A.Do(s); w.B.Do(s); }
        // The clip maker's table: docs/crew.md. By seat, for each leak.
        var table = new[] { new[] { "Sad", "Sit", "Sad", "Sad" }, new[] { "SadLeft", "Sad", "Sad", "SadLeft" }, new[] { "SadLeft", "Sad", "Sad", "Sad" } };
        for (int s = 0; s < 3; s++) for (int l = 0; l < 4; l++) { var o = Ahoy.PipSad.Over(Ahoy.RaftRules.CrewSeat(s), Ahoy.AtSea.RaftState.LeakAt(l)); Check((o == Ahoy.SadLook.None ? "Sit" : o == Ahoy.SadLook.Left ? "SadLeft" : "Sad") == table[s][l], $"seat {s}, leak {l}: {o}"); }
        w.For(1); Both("sea"); Both("making"); Both("dances"); w.Connect(); if (!Check(w.For(20, () => w.A["phase"] == "Together" && w.B["phase"] == "Together"), at + ": they meet")) return; w.For(1); w.A.Do("begin"); if (!Check(w.For(110, () => w.A["state"] == "Haul" && w.B["state"] == "Haul"), at + ": at the haul")) return; w.For(2); Both("again"); w.A.Do("sail"); if (!Check(w.For(6, () => w.A["state"] == "Sea" && w.B["state"] == "Sea"), at + ": at sea")) return; Both("still 1"); w.For(2);
        string Act(Pc p) => Words(p["pip"])[0]; if (w.A["pip"] == "-") { Check(w.B["pip"] == "-", at + ": he isn't along on either"); if (talk) Console.WriteLine(at + ": he isn't along"); return; }
        _pips++; int seat = int.Parse(Words(w.A["pip"])[1]); if (seed % 3 > 0) { seat = seed % 3; Both("pipseat " + seat); w.For(0.5); } Check(Words(w.B["pip"])[1] == seat + "", $"{at}: the same seat, {w.A["pip"]} {w.B["pip"]}");
        for (int leak = 0; leak < 4; leak++)
        {
            string want = table[seat][leak]; w.A.Do($"mend plug {leak} 1"); double apart = 0, since = 0; bool mixed = false; string seen = "";
            for (double t = 0; t < 12; t += 1 / 30d) { w.For(1 / 30d); string a = Act(w.A), b = Act(w.B); if (a != b) { since += 1 / 30d; apart = Math.Max(apart, since); } else since = 0; if (a != "GiveUp" && !a.StartsWith(want)) mixed |= a != "Sit"; if (!seen.EndsWith(a)) seen += " " + a; }
            Check(Act(w.A) == want && Act(w.B) == want, $"{at}: seat {seat}, leak {leak}: {want}, but {w.A["pip"]} | {w.B["pip"]}"); Check(!mixed && apart < 0.6, $"{at}: leak {leak}: one look, and never long apart: {seen}, {apart:0.00} s");
            // The friend comes back in the middle of it.
            if (leak == 0 && seed % 3 == 0) { w.Cut(); w.For(8); w.Rejoin(); Check(w.For(15, () => w.B["state"] == "Sea"), at + ": the friend is back"); w.B.Do("still 1"); w.For(6); Check(Act(w.A) == want && Act(w.B) == want, $"{at}: back again: {w.A["pip"]} | {w.B["pip"]}"); }
            w.A.Do($"mend plug {leak} 0"); w.For(6); Check(Act(w.A) == "Sit" && Act(w.B) == "Sit", $"{at}: he sits as always again: {w.A["pip"]} | {w.B["pip"]}"); if (talk) Console.WriteLine($"{at}: seat {seat} leak {leak}:{seen}, at most {apart:0.00} s apart");
        }
        foreach (var p in new[] { w.A, w.B }) foreach (var e in p.Bad) Check(false, $"{at} {p.Name}: {e}");
    }
    static int _pips;
}
