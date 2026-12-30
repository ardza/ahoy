using System;
using System.Collections.Generic;
using System.Linq;

// Oda ashore with two captains: both see the same, she has the far end for whoever took hold first, nothing is lost or doubled, and she is never left behind.
static partial class Program
{
    static void Ashore(int seed, bool talk)
    {
        double delay = 0.01 + 0.03 * (seed % 4), jitter = 0.02 * (seed % 3), loss = 0.02 * (seed % 3); if (seed % 5 == 4) { delay = 0.12; jitter = 0.1; loss = 0.12; }
        var w = new Pair(seed + 2100, "early", "early", delay, jitter, loss); string line = $"ashore {seed} ({delay * 1000:0}+{jitter * 1000:0} ms, {loss * 100:0}% lost)"; double slow = 0.3 + delay * 4 + jitter * 3 + loss * 12; var rng = new Random(seed);
        void Both(string s) { w.A.Do(s); w.B.Do(s); }
        string Oda(Pc p) => p["oda"].Split(' ')[0]; string With(Pc p) => p["oda"].Split(' ')[1];
        w.For(1); Both("sea"); Both("crewashore"); w.Connect(); if (!Check(w.For(20, () => w.A["phase"] == "Together" && w.B["phase"] == "Together"), line + ": they meet")) return; w.For(1); w.A.Do("begin");
        // One of the three is away on each run with two: until she is there and saved.
        bool saved = false; for (int go = 0; go < 9 && !saved; go++) { if (go > 0) { w.A.Do("restart"); w.For(3 + slow); } Check(w.For(110, () => w.A["state"] == "Haul" && w.B["state"] == "Haul"), line + ": at the haul"); w.For(1.5 + slow); saved = w.A["crew"].Contains("oda") && w.A["cansail"] == "True"; }
        if (!saved) { Console.WriteLine(line + ": she was never saved, nothing tried"); return; }
        Both("again"); w.A.Do("sail"); Check(w.For(420, () => w.A["part"] == "1" && w.B["part"] == "1"), line + ": they land"); Both("still 1"); w.For(6 + slow);
        Check(Oda(w.A) != "Seated" && Oda(w.B) != "Seated", $"{line}: she is off the raft, {Oda(w.A)} {Oda(w.B)}"); w.A.Do("heavy 14"); w.For(0.5 + slow); string n = w.A["keg"].Split(' ')[0]; int things = Words(w.A["about"]).Length;
        string bad = null, apart = null; var lag = new List<double>(); double next = 0; var was = w.A.Nums("legat");
        w.Always = () =>
        {
            if (w.Now < next || w.A["state"] != "Sea") return; next = w.Now + 0.05;
            foreach (var p in new[] { w.A, w.B }) { if (p["state"] != "Sea") continue; var x = Words(Numbers(p["about"])); if (x.Distinct().Count() != x.Length) bad ??= $"twice on the {p.Name}'s at {w.Now:0.0}: {p["about"]}"; }
            if (Words(w.A["about"]).Length != things) bad ??= $"lost or added at {w.Now:0.0}: {w.A["about"]}";
            // While she isn't aboard the raft lies still.
            var now = w.A.Nums("legat"); if (Oda(w.A) != "Seated" && Oda(w.A) != "Swimming" && Far(now, was) > 0.01f && Math.Abs(now[0] - was[0]) + Math.Abs(now[1] - was[1]) > 0.01f) bad ??= $"the raft moves without her at {w.Now:0.0}: {Oda(w.A)}"; was = now;
            if (Oda(w.A) == Oda(w.B) && w.B["state"] == "Sea" && Oda(w.A) != "Seated") { var a = w.A.Nums("odaat"); var b = w.B.Nums("odaat"); lag.Add(Far(a, b)); }
        };
        // Each of them in turn, and then both at once with one heavy thing between them.
        double Fetch(Pc p, int who)
        {
            var o = p == w.A ? w.B : w.A; p.Do("snatch " + n); double from = w.Now; bool came = w.For(12 + slow, () => Oda(w.A) == "Carrying" && Oda(w.B) == "Carrying"); if (!came && w.A["room"].Split(']')[who - 1].Contains("shut")) { Check(w.For(6 + slow, () => Oda(w.A) == "GivingUp" && Oda(w.B) == "GivingUp"), $"{line}: she says so openly: {w.A["oda"]} / {w.B["oda"]}"); Console.WriteLine($"{line}: no place for her at that end, so she stands by"); return 0; } Check(came, $"{line}: she takes the other end for the {p.Name}: {w.A["oda"]} / {w.B["oda"]}, {w.A["keg"]} {w.A["room"]}"); double took = w.Now - from; w.For(0.8 + slow);
            Check(With(w.A) == who + "" && With(w.B) == who + "", $"{line}: with the {p.Name}, {With(w.A)} {With(w.B)}"); Check(p.Num("help") > 0.9f && o.Num("help") < 0.1f, $"{line}: the load is lighter for the {p.Name} only, {p["help"]} {o["help"]}");
            foreach (var q in new[] { w.A, w.B }) { float d = Far(q.Nums("odaat"), q.Nums(q == p ? "me" : "friend")); if (d < 0.8f || d > 2.2f) apart ??= $"on the {q.Name}'s {d:0.00} m from the {p.Name}"; }
            return took;
        }
        double first = Fetch(w.A, 1); w.A.Do("empty 0"); w.For(2 + slow); Check(Oda(w.A) != "Carrying" && With(w.A) == "0", line + ": and lets go when it's down"); double second = Fetch(w.B, 2);
        // The line goes dead with her at the guest's end of it.
        w.Cut(); w.For(1.0); w.For(10); Check(Oda(w.A) != "Carrying" && w.A["keg"].EndsWith("lies"), $"{line}: the friend is gone and it lies there, {w.A["oda"]} {w.A["keg"]}"); w.Rejoin(); Check(w.For(15 + slow * 2, () => w.B["state"] == "Sea"), line + ": back"); w.B.Do("still 1"); w.For(3 + slow);
        Check(Oda(w.A) == Oda(w.B), $"{line}: the same after coming back, {w.A["oda"]} / {w.B["oda"]}"); double third = Fetch(w.B, 2);
        // And off, whoever asks and whatever they are doing.
        w.For(rng.NextDouble() * 2); var pusher = seed % 2 == 0 ? w.A : w.B; w.B.Do("empty 0"); pusher.Do("pushoff"); double asked = w.Now; Check(w.For(20 + slow, () => Oda(w.A) == "Seated"), $"{line}: back in her seat, {w.A["oda"]}"); double back = w.Now - asked;
        Check(w.For(8, () => w.A["aground"] == "False"), line + ": and off the sand"); w.For(1 + slow); Check(Oda(w.B) == "Seated" && w.A["odaseat"] == "yes" && w.B["odaseat"] == "yes", $"{line}: sitting on both, {w.A["odaseat"]} {w.B["odaseat"]}");
        Check(bad == null, $"{line}: {bad}"); Check(apart == null, $"{line}: {apart}"); Clean(w.A, line); Clean(w.B, line); w.Always = () => { }; w.A.Do("restart"); w.For(4 + slow * 2); Clean(w.A, line + " after"); Clean(w.B, line + " after"); Check(w.A["odaseat"] != "yes", line + ": not on the raft in the next run");
        lag.Sort(); double worst = lag.Count == 0 ? 0 : lag[(int)(lag.Count * 0.98)]; Check(worst < 1.2 + (delay + jitter) * 6, $"{line}: in the same place on both, {worst:0.0} m");
        if (talk) Console.WriteLine($"{line}: comes in {first:0.0}, {second:0.0}, {third:0.0} s; off after {back:0.0} s; her place on the two PCs {worst:0.0} m apart, but for one moment in fifty");
    }
}
