using System;
using System.Collections.Generic;
using System.Linq;
using Ahoy;
using Ahoy.AtSea;
using UnityEngine;

/// A captain on the raft or beside it, with human eyes and hands: sees the raft tip, runs to that side, and swings when they think it is time.
sealed class Hand
{
    public SharkHit With; public double See, Late, Spread; public Vector2 At; public bool Water, Drowsy, Dives; public LegHurt Hurt = new LegHurt(); public int Bites, In, Down; double _sees = -1, _swing = -1, _again, _dark, _climb; int _go = -1, _early; public Random R; public bool Hammers, Surprised;
    public double Norm() => Math.Sqrt(-2 * Math.Log(1 - R.NextDouble())) * Math.Cos(6.283185 * R.NextDouble());
    public Vector2 Chart; public bool Swam; double _wet; public double WetFor => _wet;
    /// line: seconds a word takes to the host.
    public void Tick(double now, float dt, LegShark s, Vector2 raft, float heading, int me, bool shallow, Action<double, Action> tell, double line)
    {
        Hurt.Step(dt, true, false); var st = s.State; var d = Chart2.Dir(heading); var side = new Vector2(d.y, -d.x);
        if (_dark > 0) { _dark -= dt; if (_dark <= 0) { Water = false; At = Vector2.zero; } }
        if (Water && _dark <= 0)
        {
            // Back to the raft and up, or a long swim for the fun of it.
            _wet += dt; if (Dives && _wet < 70) Chart += Chart2.Dir((float)now * 9f) * (1.5f * dt); else { var by = raft - Chart; float far = by.magnitude; if (far > 2f) Chart += by * (4.2f * dt / far); else if ((_climb += dt) > 1.0) { Water = false; At = Vector2.zero; } }
            if (!shallow && st.Go != _bitGo && SharkRules.Bites(st, me, Chart)) { Bites++; bool down = Hurt.Hurt() == HurtNow.Down; if (down) { Down++; _dark = LegHurt.DarkSeconds; } int w = me; tell(line, () => s.Bitten(w)); _bitGo = st.Go; }
        }
        else if (!Water)
        {
            Chart = raft + d * At.y + side * At.x; _wet = 0; _climb = 0;
            if (st.Phase == SharkPhase.Bump && st.Go != _go) { _go = st.Go; _early = 0; _sees = Surprised ? st.BiteAt - SharkRules.RiseSeconds + 0.35 + 0.5 * R.NextDouble() : now + See * (0.75 + 0.5 * R.NextDouble()); _swing = Hammers ? 0 : Surprised ? _sees + 0.5 + 0.45 * R.NextDouble() : st.BiteAt - Late + Norm() * Spread; }
            bool on = st.Phase == SharkPhase.Bump || st.Phase == SharkPhase.Rush || st.Phase == SharkPhase.Hold;
            if (on && _go == st.Go && now >= _sees && !Drowsy)
            {
                var to = SharkRules.Out(st.Edge) * (SharkRules.FromEdge(Vector2.zero, st.Edge) - Mathf.Min(0.85f, SharkRules.Reach(With) - 0.1f) * (With == SharkHit.Harpoon ? 1.6f : 1f)); to += SharkRules.Spot(st.Edge, st.Along) - SharkRules.Spot(st.Edge, 1); var by = to - At; float far = by.magnitude; if (far > 0.02f) At += by * Mathf.Min(1f, 4f * dt / far);
                if (now >= _swing && now >= _again)
                {
                    bool hit = SharkRules.Lands(With, st, st.BiteAt - (float)now, At, SharkRules.Out(st.Edge)); _again = now + StrikeRules.Wait(Id(With), hit, true); if (!hit && SharkRules.TooSoon(With, st, st.BiteAt - (float)now, At)) { int go = st.Go; tell(line, () => s.TooSoon(go)); } if (st.BiteAt < now) Late_++; if (hit) { int gone = st.Go; tell(line, () => s.Struck(With, gone)); _swing = 1e9; } else { _early++; _swing = Hammers ? 0 : st.BiteAt - Late * 0.8 + Norm() * Spread * 0.7; }
                }
            }
            else if (!on) { var home = new Vector2(me == 0 ? 0.9f : -0.6f, 0f) - At; float far = home.magnitude; if (far > 0.02f) At += home * Mathf.Min(1f, 2f * dt / far); }
        }
        ref var c = ref s.Captain(me); c = new SharkCaptain { Here = true, Aboard = !Water, Swims = Water && !shallow, At = Chart, OnRaft = At, Hauls = st.Phase == SharkPhase.Dead && !Water };
    }
    public int Late_; static string Id(SharkHit h) => h == SharkHit.Boot ? null : h == SharkHit.Thing ? "keg" : h.ToString().ToLower();
    int _bitGo = -1; public void Fall(Vector2 raft) { if (Water) return; Water = true; In++; _wet = _climb = 0; Chart = raft + new Vector2(2.6f, 0f); }
}

static class Program
{
    static int _run, _failed; static void Check(bool ok, string what) { _run++; if (!ok) { _failed++; if (_failed < 40) Console.WriteLine("FAILED: " + what); } }
    sealed class Tale { public int Visits, Goes, Hits, Wounds, Kills, Took, Cracks, KnockedIn, Bites, Downs, Meals; public double First = -1, FirstEnd; public List<double> Lengths = new(), Begins = new(); public bool Came; public SharkLife After; public RaftWear Wear; public double Longest; }

    /// One crossing of so many metres, and then time ashore and off again, as often as asked.
    static Tale Cross(int seed, SharkLife life, Hand[] hands, double metres, double speed, int legs, double line, bool cargo = true)
    {
        var s = new LegShark((uint)seed, life); var t = new Tale(); double now = 0; float dt = 1f / 60f, heading = 30f; var raft = Vector2.zero; bool aground = false; double sailed = 0, ashore = 0, began = -1; int leg = 0; byte go = 0, wounds = life.Wounds; var post = new List<(double, Action)>(); var was = SharkPhase.None;
        var loot = new List<SharkLoot>(); if (cargo) for (int i = 0; i < 8; i++) loot.Add(new SharkLoot { Number = i, OnRaft = new Vector2(-1.4f + i % 4 * 0.5f, i < 4 ? 1.1f : -1.1f), Kept = i < 2 }); var gone = new HashSet<int>(); var lastAt = s.State.At; float lastWay = 0f; double dived = 0; bool chased = false; int inVisit = 0; bool seenBite = false;
        for (; leg < legs; now += dt)
        {
            if (!aground) { heading = 30f + 40f * Mathf.Sin((float)now * 0.35f + seed); sailed += speed * dt; raft += Chart2.Dir(30f + seed % 360) * (float)(speed * dt); } else if ((ashore += dt) > 100) { aground = false; ashore = 0; sailed = 0; leg++; s.PushedOff(); }
            float beach = leg == 0 ? (float)(metres - sailed) : (float)Math.Min(sailed, 60); if (leg == 0 && beach <= 0 && !aground) { aground = true; ashore = 0; } if (leg > 0 && sailed > 150) { aground = true; ashore = 0; sailed = 0; }
            bool shallow = beach < 12; for (int i = 0; i < hands.Length; i++) { if (aground) { hands[i].Water = false; } if (hands[i].Dives && !hands[i].Water && !aground && s.State.Phase == SharkPhase.None && hands[i].R.NextDouble() < dt / 60) hands[i].Fall(raft); hands[i].Tick(now, dt, s, raft, heading, i, shallow, (d, a) => post.Add((now + d, a)), i == 0 ? 0 : line); }
            for (int k = 0; k < post.Count;) if (post[k].Item1 <= now) { var a = post[k].Item2; post.RemoveAt(k); a(); } else k++;
            s.Loot.Clear(); foreach (var l in loot) if (!gone.Contains(l.Number)) s.Loot.Add(l);
            s.Step((float)now, dt, raft, heading, aground, beach); var st = s.State;
            if (st.Phase != SharkPhase.None && was == SharkPhase.None) { began = now; t.Begins.Add(now); inVisit = 0; seenBite = false; if (leg == 0) { t.Came = true; Check(now >= 40 || hands.Any(h => h.Dives), $"{seed}: too soon, {now:0}"); } }
            if (st.Phase == SharkPhase.None && was != SharkPhase.None) t.Lengths.Add(now - began);
            if (st.Phase == SharkPhase.Bump && was != SharkPhase.Bump) { t.Goes++; inVisit++; if (t.First < 0 && leg == 0) { t.First = now; t.FirstEnd = beach; } Check(inVisit <= 2, $"{seed}: more than two goes"); Check(Math.Abs(st.BiteAt - now - 2.3) < 0.05, $"{seed}: told {st.BiteAt - now:0.00} s ahead"); Check(beach >= 15, $"{seed}: at the beach, {beach:0}"); }
            if (st.Wounds > wounds) { t.Wounds += st.Wounds - wounds; Check(st.Wounds == wounds + 1, $"{seed}: one wound at a time"); } wounds = st.Wounds; Check(st.Wounds <= 3, "three at most");
            if (st.Phase == SharkPhase.Dead && was != SharkPhase.Dead) t.Kills++;
            if (st.Phase != SharkPhase.None && was != SharkPhase.None)
            {
                float top = st.Phase == SharkPhase.Rush || st.Phase == SharkPhase.Hold ? SharkRules.Rushes : SharkRules.Swims; Check((st.At - lastAt).magnitude <= top * dt + 0.003f, $"{seed}: it jumps {(st.At - lastAt).magnitude:0.00} m from {was} to {st.Phase}"); Check(Math.Abs(Chart2.Turn(lastWay, st.Heading)) <= SharkRules.Turns * dt + 0.05f, $"{seed}: it spins {Chart2.Turn(lastWay, st.Heading):0} degrees from {was} to {st.Phase}");
                if (st.Phase == SharkPhase.Under && was != SharkPhase.Under) dived = now; if (st.Phase == SharkPhase.Turn && was != SharkPhase.Turn) { chased = was == SharkPhase.Swimmer; if (!chased) dived = now; }
                if (st.Phase == SharkPhase.Bump && was != SharkPhase.Bump) { var from = SharkRules.Start(st.Edge, st.Along, raft, heading, out float faces); Check((st.At - from).magnitude < 1.2f && Math.Abs(Chart2.Turn(st.Heading, faces)) < 40f, $"{seed}: the knock comes before it is there, {(st.At - from).magnitude:0.0} m"); if (was == SharkPhase.Under) Dives.Add(now - dived); else if (chased) Check(now - dived >= 3.0, $"{seed}: {now - dived:0.0} s from one go to the next, a swimmer in between"); else Turns.Add(now - dived); }
                if (st.Phase == SharkPhase.Hold && was != SharkPhase.Hold) Check((st.At - raft).magnitude < 2.3f, $"{seed}: the jaws close {(st.At - raft).magnitude:0.0} m from the middle of the raft");
            }
            if (st.Phase == SharkPhase.None && was == SharkPhase.Leaving) Gone = Math.Min(Gone, (st.At - raft).magnitude);
            lastAt = st.At; lastWay = st.Heading; was = st.Phase;
            for (;;) { var did = s.Did(out int who); if (did == SharkDid.None) break; if (did == SharkDid.KnockedIn) { t.KnockedIn++; Check(SharkRules.FromEdge(hands[who].At, st.Edge) < 1.0f, $"{seed}: knocked in from the middle"); hands[who].Fall(raft); } else if (did == SharkDid.Took) { t.Took++; Check(who >= 2 && gone.Add(who), $"{seed}: took {who}"); } else if (did == SharkDid.Cracked) t.Cracks++; else t.Meals += who; }
        }
        t.Hits = 0; t.Visits = s.Visits; t.Bites = hands.Sum(h => h.Bites); t.Downs = hands.Sum(h => h.Down); t.After = s.Life; t.Longest = t.Lengths.Count == 0 ? 0 : t.Lengths.Max(); Check(s.Visits <= (s.Life.Wounds > 0 || t.Wounds > 0 ? 3 : 2), $"{seed}: {s.Visits} visits"); t.Wear = s.Wear; Check(RaftWear.Sound(s.Wear.Bits), "wear"); int marks = 0; for (int i = 0; i < RaftWear.Places; i++) marks += (int)s.Wear[i]; Check(marks >= 1 + t.KnockedIn + t.Took + t.Cracks || t.KnockedIn + t.Took + t.Cracks == 0 || s.Wear.Worst >= 0 && s.Wear[s.Wear.Worst] == WearStage.Missing, $"{seed}: every bite leaves a mark");
        for (int i = 1; i < t.Begins.Count; i++) Check(t.Begins[i] - t.Begins[i - 1] > 100, $"{seed}: visits {t.Begins[i] - t.Begins[i - 1]:0} s apart"); return t;
    }

    static readonly List<double> Dives = new(), Turns = new(); static double Gone = 1e9;
    static Hand Make(string kind, SharkHit w, int seed) => kind == "good" ? new Hand { With = w, See = 0.35, Late = 0.25, Spread = 0.08, R = new Random(seed) } : kind == "middling" ? new Hand { With = w, See = 0.6, Late = 0.36, Spread = 0.33, R = new Random(seed) } : kind == "surprised" ? new Hand { With = w, Surprised = true, R = new Random(seed) } : kind == "hammers" ? new Hand { With = w, See = 0.4, Hammers = true, R = new Random(seed) } : kind == "hopeless" ? new Hand { With = w, See = 1.0, Late = 0.4, Spread = 0.8, R = new Random(seed) } : new Hand { With = w, Drowsy = true, R = new Random(seed), See = 9 };

    static int Marks(RaftWear w, WearStage s) { int n = 0; for (int i = 0; i < RaftWear.Places; i++) if (w[i] == s) n++; return n; }

    /// How often a single go is beaten off.
    static double Rate(string kind, SharkHit w, int n)
    {
        int hit = 0, goes = 0;
        for (int i = 0; i < n; i++)
        {
            var h = Make(kind, w, i * 7 + 1); var s = new LegShark((uint)i, new SharkLife { Crossings = 1, Without = 1 }); double now = 0; float dt = 1f / 60f; var was = SharkPhase.None; int landed = 0; bool done = false;
            for (; now < 100 && !done; now += dt) { h.Tick(now, dt, s, Vector2.zero, 0f, 0, false, (d, a) => a(), 0); s.Step((float)now, dt, Vector2.zero, 0f, false, 100f); if (s.State.Phase != was) { if (was == SharkPhase.None) goes++; } was = s.State.Phase; if (s.State.Wounds > 0 || s.State.Scrapes > 0) { landed = 1; done = true; } if (s.Did(out _) != SharkDid.None) done = true; }
            if (landed > 0) hit++;
        }
        return hit / (double)goes;
    }

    static int Main(string[] args)
    {
        int n = args.Length > 0 ? int.Parse(args[0]) : 1000; var met = new SharkLife { Crossings = 1, Without = 0 };
        foreach (var w in (SharkHit[])Enum.GetValues(typeof(SharkHit))) Console.WriteLine($"a go beaten off with {w,-8} good {Rate("good", w, n):0%}  middling {Rate("middling", w, n):0%}  hopeless {Rate("hopeless", w, n):0%}  surprised {Rate("surprised", w, n):0%}  hammering {Rate("hammers", w, n):0%}");
        double oar = Rate("middling", SharkHit.Oar, n), boot = Rate("middling", SharkHit.Boot, n), cut = Rate("middling", SharkHit.Cutlass, n), spear = Rate("middling", SharkHit.Harpoon, n);
        foreach (var w in (SharkHit[])Enum.GetValues(typeof(SharkHit))) Check(Rate("hammers", w, n) < Rate("middling", w, n), $"hammering away with {w} is worse than waiting: {Rate("hammers", w, n):0%}");
        // Easier on purpose: it hangs there for all to see. Whoever goes to that side and strikes once it is up has it; whoever only beats about at random does not.
        Check(oar > 0.9, $"a middling captain with an oar: {oar:0%}"); Check(boot > 0.75 && boot < 0.95, $"with a boot: {boot:0%}"); foreach (var w in (SharkHit[])Enum.GetValues(typeof(SharkHit))) Check(Rate("hopeless", w, n) > 0.6 && Rate("hopeless", w, n) < (w == SharkHit.Oar ? 0.97 : 0.9), $"a hopeless one with {w}: {Rate("hopeless", w, n):0%}"); foreach (var w in (SharkHit[])Enum.GetValues(typeof(SharkHit))) { Check(Rate("surprised", w, n) > 0.75, $"surprised, turning round and striking once with {w}: {Rate("surprised", w, n):0%}"); Check(Rate("hammers", w, n) < (w == SharkHit.Harpoon ? 0.4 : 0.1), $"hammering away with {w}: {Rate("hammers", w, n):0%}"); } Check(Math.Abs(cut - spear) < 0.16, $"harpoon {spear:0%} and cutlass {cut:0%} about alike");

        // The very first crossing never; then two in three, and never two running without it.
        for (int i = 0; i < n; i++) { var t = Cross(i, default, new[] { Make("middling", SharkHit.Oar, i) }, 150, 1.1, 1, 0); Check(t.Visits == 0, "not on a player's first crossing"); }
        foreach (var (name, speed, two) in new[] { ("alone, hands", 150 / 139.0, false), ("alone, oar", 150 / 122.0, false), ("two with an oar", 150 / 75.0, true) })
        {
            int came = 0, bit = 0; for (int i = 0; i < n; i++) { var h = two ? new[] { Make("middling", SharkHit.Oar, i), Make("middling", SharkHit.Boot, i + 5) } : new[] { Make("middling", SharkHit.Oar, i) }; var probe = new LegShark((uint)i, met); bool meant = probe.Life.Without == 0; var t = Cross(i, met, h, 148 + i % 17, speed, 1, 0.1); Check(!t.Came || meant, "only when meant"); if (meant) { came++; if (t.First > 0) bit++; } }
            Console.WriteLine($"{name}: meant to come in {came / (double)n:0%} of crossings, and got to a first go in {bit / (double)came:0%} of those"); Check(came / (double)n > 0.6 && came / (double)n < 0.73, $"{name}: two in three, {came / (double)n:0%}"); Check(bit >= came * 0.95, $"{name}: it gets there, {bit} of {came}");
        }
        { var life = met; int without = 0; for (int i = 0; i < n; i++) { var s = new LegShark((uint)(i * 31 + 7), life); life = s.Life; without = life.Without; Check(without <= 1, "never two crossings running without it"); } }

        foreach (string kind in new[] { "good", "middling", "hopeless", "asleep" }) foreach (bool two in new[] { false, true }) foreach (double line in new[] { 0.05, 0.3 })
        {
            if (!two && line > 0.1) continue; var all = new List<Tale>(); for (int i = 0; i < n / 2; i++) { var h = two ? new[] { Make(kind, SharkHit.Cutlass, i), Make(kind, SharkHit.Oar, i + 9) } : new[] { Make(kind, i % 2 == 0 ? SharkHit.Cutlass : SharkHit.Harpoon, i) }; all.Add(Cross(i * 3 + 1, new SharkLife { Crossings = 1, Without = 1 }, h, 150, two ? 1.6 : 1.15, 5, line)); }
            double A(Func<Tale, double> f) => all.Average(f); Console.WriteLine($"{kind,-8} {(two ? "two" : "one")}, line {line * 1000:0} ms, an evening of five legs: {A(t => t.Visits):0.0} visits, {A(t => t.Goes):0.0} goes, {A(t => t.Wounds):0.0} wounds, killed {A(t => t.Kills):0%}, knocked in {A(t => t.KnockedIn):0.0}, took {A(t => t.Took):0.0}, bitten {A(t => t.Bites):0.00}, down {A(t => t.Downs):0.00}, longest visit {all.Max(t => t.Longest):0} s; on the raft {A(t => Marks(t.Wear, WearStage.Scratched)):0.0} scratched {A(t => Marks(t.Wear, WearStage.Cracked)):0.0} cracked {A(t => Marks(t.Wear, WearStage.Missing)):0.0} gone, a chunk in {A(t => Marks(t.Wear, WearStage.Missing) > 0 ? 1 : 0):0%} of evenings and a crack or worse in {A(t => Marks(t.Wear, WearStage.Missing) + Marks(t.Wear, WearStage.Cracked) > 0 ? 1 : 0):0%}"); Check(all.Max(t => t.Longest) < 130, "a visit ends");
            double chunk = A(t => Marks(t.Wear, WearStage.Missing) > 0 ? 1 : 0); if (n >= 100) { if (kind == "middling" && !two) Check(chunk > 0.2 && chunk < 0.5, $"a middling captain sees a chunk missing in {chunk:0%} of evenings"); if (kind == "asleep") Check(chunk > 0.6 && A(t => Marks(t.Wear, WearStage.Scratched)) == 0, $"and whoever does nothing in {chunk:0%}, and never mere scratches"); }
            if (kind != "asleep") Check(all.All(t => t.Kills == 0 || t.Meals == 6), "what is dead can be hauled in"); if (kind == "asleep") Check(A(t => t.Wounds) == 0, "asleep");
        }
        // People who go swimming far out for the fun of it.
        { var all = new List<Tale>(); for (int i = 0; i < n / 2; i++) { var h = new[] { Make("middling", SharkHit.Oar, i), Make("middling", SharkHit.Boot, i + 3) }; h[1].Dives = true; all.Add(Cross(i, new SharkLife { Crossings = 1, Without = 1 }, h, 150, 0.9, 3, 0.1)); } Console.WriteLine($"a friend who likes swimming: bitten {all.Average(t => t.Bites):0.0} times in three legs, down {all.Average(t => t.Downs):0.00}, at most {all.Max(t => t.Bites)}"); Check(all.All(t => t.Bites <= t.Visits), "bitten once in a visit at most"); }

        // A fish on the line: sooner, never by more than it fought, never at once, and never where none was to come.
        {
            double Comes(int seed, double from, double secs, SharkLife life) { var s = new LegShark((uint)seed, life); s.Captain(0) = new SharkCaptain { Here = true, Aboard = true }; float dt = 1f / 30f; for (double t = 0; t < 400; t += dt) { if (t >= from && t < from + secs) s.Lure(dt); s.Step((float)t, dt, Vector2.zero, 0f, false, 60f); if (s.State.Phase != SharkPhase.None) return t; } return -1; }
            int sooner = 0, none = 0; double most = 0, least = 1e9; for (int i = 0; i < 400; i++)
            {
                double plain = Comes(i, 0, 0, met), from = i % 45, with = Comes(i, from, 18, met); if (plain < 0) { none++; Check(with < 0, $"{i}: a fish brings a visit that wasn't to be, at {with:0}"); continue; }
                Check(with <= plain + 0.1 && plain - with < 18.2, $"{i}: {plain:0.0} and with a fish {with:0.0}"); if (with > from) Check(plain < from + SharkRules.LuredSoonest || with - from > SharkRules.LuredSoonest - 0.1, $"{i}: at once, {with - from:0.0} s after the bite"); if (with < plain - 0.5) sooner++; most = Math.Max(most, plain - with); least = Math.Min(least, with);
            }
            Check(sooner > 100 && none > 50, $"sooner in {sooner}, none in {none}"); Console.WriteLine($"a fish of 18 s on the line: the visit comes sooner in {sooner} of {400 - none}, by {most:0} s at most, never before {least:0} s; {none} crossings without one stay without");
        }

        Check(Turns.Min() >= 3.0 && Turns.Max() < 12 && Dives.Min() >= 3.0 && Dives.Max() < 8, $"time to get ready: {Dives.Min():0.0} to {Dives.Max():0.0} s, and {Turns.Min():0.0} to {Turns.Max():0.0} s");
        Console.WriteLine($"from diving to the knock {Dives.Min():0.0} to {Dives.Max():0.0} s, {Dives.Average():0.0} on average; from one go to the next {Turns.Min():0.0} to {Turns.Max():0.0} s, {Turns.Average():0.0}; {Gone:0} m off at least when it vanishes");
        // What is left on the raft.
        for (int p = 0; p < RaftWear.Places; p++)
        {
            var w = new RaftWear(); Check(w.Worst == -1 && w.Worn == 0 && w.Graze(p) == WearStage.Scratched && w.Graze(p) == WearStage.Scratched && w.Worn == 0, "grazed: scratches, and no more"); Check(w.Bite(p) == WearStage.Cracked && w.Bite(p) == WearStage.Missing && w.Bite(p) == WearStage.Missing && w.Graze(p) == WearStage.Missing, "worse each time");
            for (int q = 0; q < RaftWear.Places; q++) Check(q == p || w[q] == WearStage.None, "and nowhere else"); Check(w.Worst == p && RaftWear.From(w.Bits).Bits == w.Bits, "as it was"); Check(w.Mend(p) && w.Mend(p) && w.Mend(p) && !w.Mend(p) && w.Bits == 0, "mended"); Check(w.Bite(p) == WearStage.Cracked && w.Bite(p) == WearStage.Missing, "a sound board cracks at once"); { var x = new RaftWear(); Check(x.Bite(p, true) == WearStage.Missing, "bitten hard"); }
            // Seen from the place itself, from the next one and from the far end: only the last is too far for an arm.
            int e = p / RaftWear.Along, a = p % RaftWear.Along; var st = new SharkState { Phase = SharkPhase.Hold, Edge = (byte)e, Along = (byte)a }; for (int b = 0; b < RaftWear.Along; b++) { var on = SharkRules.Spot(e, b) - SharkRules.Out(e) * 0.5f; Check(SharkRules.Lands(SharkHit.Boot, st, -0.3f, on, SharkRules.Out(e)) == (Math.Abs(a - b) < 2), $"a boot from place {b} at {a}"); }
            var from = SharkRules.Start(e, a, new Vector2(3f, 4f), 37f, out float faces); for (float t = 0.8f; t > 0f; t -= 0.1f) { st.BiteAt = 10f; SharkRules.Place(ref st, 10f - t, new Vector2(3f, 4f), 37f); var off = st.At - from; Check(Math.Abs(Chart2.Dot(off, Chart2.Dir(faces + 90f))) < 0.01f, $"{p}: it rushes in on a straight line"); }
        }
        // Something towed behind her that is better than the raft: it takes that, bites nobody, and stays away for longer.
        int stayed = 0; for (int seed = 1; seed <= 60; seed++) // on some crossings it doesn't come at all
        {
            var s = new LegShark((uint)seed, new SharkLife { Crossings = 5, Without = 1 }) { Bait = true }; s.Captain(0) = new SharkCaptain { Here = true, Aboard = true }; float dt = 1f / 30f; double had = -1, came = -1, again = -1; bool bit = false; var was = SharkPhase.None;
            for (double t = 0; t < 900 && again < 0; t += dt)
            {
                s.Step((float)t, dt, Vector2.zero, 0f, false, 200f); var ph = s.State.Phase; if (had < 0 && (s.Did(out _) != SharkDid.None || ph == SharkPhase.Bump)) bit = true; if (ph == SharkPhase.Fin && was == SharkPhase.None) { if (came < 0) came = t; else again = t; }
                if (had < 0 && !s.Bait) { had = t; Check((s.State.At - RaftRigs.LureAt(Vector2.zero, 0f)).magnitude < 2f, "it took it where it was"); } was = ph;
            }
            if (came < 0) { stayed++; continue; } Check(had > came && had < came + 25 && !bit, $"seed {seed}: came {came:0}, had it {had:0}, bit {bit}"); Check(again < 0 || again > had + RaftRigs.Fed, $"seed {seed}: fed at {had:0}, back at {again:0}");
        }
        Check(stayed < 33, $"it came for the bait on {60 - stayed} of 60 crossings");
        // Its marks and its end.
        { var s = new LegShark(5, new SharkLife { Crossings = 3, Without = 1, Wounds = 2, Scrapes = 5 }); Check(s.State.Wounds == 2 && s.State.Scrapes == 5 && s.State.Fresh == 0, "it brings its scars along"); }
        { var s = new LegShark(5, new SharkLife { Crossings = 4, Gone = 3, Before = 1 }); Check(s.Life.Gone == 2 && s.Life.Before == 1, "one island less to go"); }
        { var h = new LegHurt(); Check(h.Hurt() == HurtNow.Limping && h.Speed == 0.7f && !h.Sprints, "limping"); h.Step(60, false, false); Check(Math.Abs(h.Left - 180) < 0.1, "mends by itself"); h.Step(10, true, true); Check(Math.Abs(h.Left - 140) < 0.1, "four times as fast fed and at rest"); h.Ate(); Check(Math.Abs(h.Left - 110) < 0.1, "a meal"); h.Treat(3); h.Step(10, false, false); Check(Math.Abs(h.Left - 80) < 0.1, "treated"); Check(h.Hurt() == HurtNow.Down && h.Left == 240, "hurt again: down"); h.Step(999, false, false); Check(!h.Limping && h.Sprints && h.Hurt() == HurtNow.Limping, "well again"); }
        Console.WriteLine($"{_run - _failed} of {_run} checks passed"); return _failed == 0 ? 0 : 1;
    }
}
