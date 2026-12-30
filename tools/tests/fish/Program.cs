// Fishing without Unity: how long each fish takes, and how often each kind of angler gets it.
using System;
using System.Collections.Generic;
using System.Linq;
using Ahoy.AtSea;
using UnityEngine;

static class Program
{
    static int _n, _bad; static readonly HashSet<string> _said = new HashSet<string>();
    static bool Check(bool ok, string what) { _n++; if (!ok) { _bad++; if (_said.Add(what)) Console.WriteLine("WRONG " + what); } return ok; }

    /// Sees a thing happen this much later, forgets to lean this often, and strikes at a nibble this often.
    readonly struct Angler { public readonly string Name; public readonly float Late, Lean, Jumpy; public Angler(string n, float late, float lean, float jumpy) { Name = n; Late = late; Lean = lean; Jumpy = jumpy; } }
    static readonly Angler[] Anglers = { new Angler("good", 0.22f, 0.9f, 0.01f), new Angler("middling", 0.38f, 0.5f, 0.06f), new Angler("new", 0.55f, 0f, 0.15f) };

    static (FishLine Line, float Fight, float Whole) Cast(FishKind kind, uint seed, Func<FishLine, float, Random, (bool, bool, float)> hands, float dt)
    {
        var l = new FishLine(); l.Begin(kind, 9f, seed); var r = new Random((int)seed); float t = 0f, f = 0f;
        while (l.Phase != FishPhase.Landed && l.Phase != FishPhase.Lost && t < 300f) { var (p, h, lean) = hands(l, dt, r); l.Tick(p, h, lean, dt); t += dt; if (l.Phase == FishPhase.Fight) f += dt; Check(l.Tension >= 0f && l.Tension <= 1.2f && l.Strength >= 0f && l.Out > 1f && l.Danger <= 1f, "out of bounds"); }
        return (l, f, t);
    }
    static Func<FishLine, float, Random, (bool, bool, float)> Person(Angler a)
    {
        var seen = new Queue<(float, FishPhase, bool, int, float)>(); float now = 0f, late = a.Late; bool was = false, ran = false, leans = false, jumps = false, asked = false;
        return (l, dt, r) =>
        {
            now += dt; if (l.Running != was) { was = l.Running; late = a.Late * (0.6f + 0.8f * (float)r.NextDouble()); } seen.Enqueue((now, l.Phase, l.Running, l.Side, l.Tension)); while (seen.Count > 1 && seen.ElementAt(1).Item1 <= now - late + 1e-4f) seen.Dequeue(); var (_, phase, running, side, tension) = seen.Peek();
            if (l.Phase == FishPhase.Nibble && !asked) { asked = true; jumps = r.NextDouble() < a.Jumpy; } if (jumps && l.Phase == FishPhase.Nibble) return (true, true, 0f);
            if (phase == FishPhase.Bite && l.Phase == FishPhase.Bite) return (true, true, 0f);
            if (l.Phase != FishPhase.Fight) return (false, false, 0f);
            if (running && !ran) leans = r.NextDouble() < a.Lean; ran = running; return (false, !running && tension < 0.95f, running && leans ? -side : 0f);
        };
    }

    static int Main(string[] args)
    {
        int casts = args.Length > 0 ? int.Parse(args[0]) : 2000;
        foreach (var kind in new[] { FishKind.Silver, FishKind.Snapper, FishKind.Tunny })
            foreach (var a in Anglers)
            {
                var fights = new List<float>(); var why = new Dictionary<FishLost, int>(); int got = 0; for (uint s = 1; s <= casts; s++) { var c = Cast(kind, s * 7919, Person(a), 1 / 60f); if (c.Line.Phase == FishPhase.Landed) { got++; fights.Add(c.Fight); } else why[c.Line.Why] = why.GetValueOrDefault(c.Line.Why) + 1; Check(c.Whole < 300f, "never ends"); }
                fights.Sort(); (kind == FishKind.Tunny && a.Name == "new" ? (Action)(() => Check(got > casts * 0.05f && got < casts * 0.6f, $"tunny, new: {got} of {casts}")) : () => Check(got > casts * 0.45f, $"{kind}, {a.Name}: too hard, {got} of {casts}"))(); Console.WriteLine($"{kind,-8} {a.Name,-9} lands {100f * got / casts,3:0}%  fight {(fights.Count == 0 ? 0 : fights[fights.Count / 2]),4:0} s ({(fights.Count == 0 ? 0 : fights[fights.Count / 20]):0}-{(fights.Count == 0 ? 0 : fights[fights.Count * 19 / 20]):0})   {string.Join(", ", why.OrderByDescending(w => w.Value).Select(w => $"{w.Key} {100f * w.Value / casts:0}%"))}");
            }
        // Whoever only holds the button, only lets go, or hammers it gets nothing worth having.
        foreach (var kind in new[] { FishKind.Silver, FishKind.Snapper, FishKind.Tunny })
            foreach (var (name, how, most) in new (string, Func<FishLine, float, bool>, float)[] { ("holds on", (l, t) => true, 0.1f), ("lets go", (l, t) => false, 0f), ("hammers", (l, t) => t % 0.2f < 0.1f, 0.6f) })
            {
                int got = 0; for (uint s = 1; s <= 500; s++) { float t = 0f; var c = Cast(kind, s * 104729, (l, dt, r) => { t += dt; return (l.Phase == FishPhase.Bite, l.Phase == FishPhase.Fight && how(l, t), 0f); }, 1 / 60f); if (c.Line.Phase == FishPhase.Landed) got++; }
                Console.WriteLine($"{kind,-8} {name,-9} lands {got / 5f:0}%"); if (kind != FishKind.Silver) Check(got / 500f <= most, $"{kind}: whoever {name} lands {got / 5f:0}%");
            }
        // Not one frame's length may matter.
        foreach (var a in Anglers) { var by = new[] { 1 / 20f, 1 / 30f, 1 / 60f, 1 / 144f }.Select(dt => Enumerable.Range(1, 600).Count(s => Cast(FishKind.Snapper, (uint)s * 7919, Person(a), dt).Line.Phase == FishPhase.Landed) / 6f).ToArray(); Console.WriteLine($"snapper, {a.Name}, at 20, 30, 60, 144 a second: {string.Join(", ", by.Select(b => $"{b:0}%"))}"); Check(by.Max() - by.Min() < 12f, a.Name + ": the frame rate matters"); }
        // Nothing bites where nothing is, early and late lose it, and winding in is always possible.
        { var l = new FishLine(); l.Begin(FishKind.None, 6f, 3); for (int i = 0; i < 6000; i++) l.Tick(false, false, 0f, 1 / 60f); Check(l.Phase == FishPhase.Waiting && !l.Looked, "something came where there is nothing"); l.Tick(true, true, 0f, 1 / 60f); Check(l.Phase == FishPhase.Lost && l.Why == FishLost.WoundIn, "can't wind in"); }
        Check(Cast(FishKind.Silver, 5, (l, d, r) => (l.Phase == FishPhase.Nibble, false, 0f), 1 / 60f).Line.Why == FishLost.Early, "struck at a nibble"); Check(Cast(FishKind.Silver, 5, (l, d, r) => (false, false, 0f), 1 / 60f).Line.Why == FishLost.Late, "never struck");
        // A raft drifts: the line pays out a metre and then the float comes along, so that nothing is ever lost by it; and the fight begins where the float is.
        foreach (float drift in new[] { 0f, 0.3f, 0.8f, 1.4f }) foreach (float towards in new[] { -1f, 0f, 1f })
        {
            var l = new FishLine(); l.Begin(FishKind.Silver, 9f, 77); var raft = Vector3.zero; var at = new Vector3(9f, 0f, 0f); var go = towards == 0f ? new Vector3(0f, 0f, drift) : new Vector3(drift * towards, 0f, 0f); float dt = 1 / 60f, jump = 0f, far = 0f;
            for (int i = 0; i < 6000 && l.Phase < FishPhase.Fight; i++) { raft += go * dt; var was = at; at = l.Trail(raft, at); jump = Mathf.Max(jump, (at - was).magnitude); far = Mathf.Max(far, (at - raft).magnitude); l.Tick(l.Phase == FishPhase.Bite && l.Time > 0.2f, false, 0f, dt); }
            Check(l.Phase == FishPhase.Fight, $"drifting {go}: {l.Phase}"); Check(far < 10.05f && jump < 0.03f, $"drifting {go}: {far:0.0} m of line, jumps {jump:0.00}"); Check(Mathf.Abs(l.Out - Mathf.Max(1.2f, (at - raft).magnitude)) < 0.1f, $"drifting {go}: the fight begins at {l.Out:0.0}, the float is at {(at - raft).magnitude:0.0}");
        }
        // Where each kind comes.
        var rnd = new Random(1); foreach (var (where, depth, shore, cover, tunny) in new[] { ("beach", 1f, 8f, false, true), ("rocks", 1.5f, 12f, true, true), ("off the beach", 2.5f, 20f, false, true), ("open sea", 12f, 200f, false, true), ("open sea, no tunny", 12f, 200f, false, false), ("under the raft", 12f, 200f, true, false) })
        { var k = Enumerable.Range(0, 20000).Select(_ => FishRules.Comes(depth, shore, cover, tunny, (float)rnd.NextDouble())).ToList(); Console.WriteLine($"{where,-20} silver {k.Count(x => x == FishKind.Silver) / 200f:0}%, snapper {k.Count(x => x == FishKind.Snapper) / 200f:0}%, tunny {k.Count(x => x == FishKind.Tunny) / 200f:0}%"); if (shore < 25f || !tunny) Check(!k.Contains(FishKind.Tunny), where + ": a tunny"); }
        Check(FishRules.Comes(0.3f, 2f, false, true, 0.5f) == FishKind.None && FishRules.Cast(0f) == 4f && FishRules.Cast(9f) == 14f, "too shallow, and how far a cast goes");
        Console.WriteLine($"fish: {_n} checks, {_bad} wrong"); return _bad == 0 ? 0 : 1;
    }
}
