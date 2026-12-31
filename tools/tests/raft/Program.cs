using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Ahoy.AtSea;

static class Program
{
    static int checks, wrong; static void Is(bool ok, string what) { checks++; if (ok) return; wrong++; if (wrong < 25) Console.WriteLine("  WRONG " + what); }

    static int Main(string[] a)
    {
        int n = a.Length > 0 ? int.Parse(a[0]) : 2000; if (a.Length > 1) { Scoops = float.Parse(a[1]); Renews = a.Length < 3; Lasting(n); return 0; } Rules(); Mending(); Sinking(); Rocks(); Frames.All(Is); Lasting(n);
        Console.WriteLine($"{checks} checked, {wrong} wrong"); return wrong == 0 ? 0 : 1;
    }

    static void Rules()
    {
        var s = new RaftState(); var w = new RaftWear(); var r = new System.Random(3); Is(s.Pull(w) == 1f && s.Heavy == 1f && s.Lies(0.3f, w) == 0.3f && s.Lists(w).magnitude == 0f && s.Bad(w) == 0f && s.Pillow == -1, "a new raft is as she always was");
        for (int k = 0; k < 3000; k++)
        {
            s = default; var b = new int[12]; var l = new int[6]; var c = new int[6]; var d = new int[4]; var e = new int[4];
            for (int i = 0; i < 12; i++) s.SetBoard(i, (Patched)(b[i] = r.Next(3))); for (int i = 0; i < 6; i++) { s.SetLashing(i, (LashStage)(l[i] = r.Next(3))); s.SetKnot(i, (Patched)(c[i] = r.Next(3))); } for (int i = 0; i < 4; i++) { s.SetLeak(i, (LeakStage)(d[i] = r.Next(3))); s.SetIn(i, (Plug)(e[i] = r.Next(4))); }
            Is(Enumerable.Range(0, 12).All(i => (int)s.Board(i) == b[i]) && Enumerable.Range(0, 6).All(i => (int)s.Lashing(i) == l[i] && (int)s.Knot(i) == c[i]) && Enumerable.Range(0, 4).All(i => (int)s.Leaking(i) == d[i] && (int)s.In(i) == e[i]), "every place keeps to itself"); Is(s.Sound, "and is sound");
            w = RaftWear.From((uint)r.Next()); s.Water = (float)r.NextDouble(); Is(s.Pull(w) >= 0.35f && s.Pull(w) <= 1f && s.Lists(w).magnitude <= 0.0851f && s.Lies(0.05f, w) >= RaftState.Under && s.Lies(0.38f, w) <= 0.38f && s.Bad(w) <= 1f, "never beyond what she can show");
        }
        // Every hurt has a lashing and a leak on its own side, and everything can be reached from the boards.
        for (int i = 0; i < 12; i++) { var p = RaftState.LogAt(i); var l = RaftState.LashAt(RaftState.LashBy(i)); var k = RaftState.LeakAt(RaftState.LeakBy(i)); Is(p.x * l.x >= -0.01f && p.x * k.x >= -0.01f && p.y * k.y >= -0.01f, $"place {i}: the leak and the lashing by it"); }
        Is(Enumerable.Range(0, 12).Select(RaftState.LeakBy).Distinct().Count() == 4 && Enumerable.Range(0, 12).Select(RaftState.LashBy).Distinct().Count() == 6, "every leak and lashing has a log by it");
        for (var k = HurtKind.Log; k <= HurtKind.Leak; k++) for (int i = 0, n = k == HurtKind.Log ? 12 : k == HurtKind.Lash ? 6 : 4; i < n; i++) { var p = RaftState.At(k, i); var from = new Vector2(Math.Clamp(p.x, -1.6f, 1.6f), Math.Clamp(p.y, -1.3f, 1.3f)); Is((p - from).magnitude < RaftState.Reach && Math.Abs(p.x) <= 1.81f && Math.Abs(p.y) <= 1.51f, $"{k} {i} can be got at"); }
    }

    static void Mending()
    {
        for (int seed = 0; seed < 400; seed++)
        {
            var r = new System.Random(seed); var m = new RaftMind((uint)seed); for (int i = 0; i < 12; i++) m.Wear[i] = (WearStage)r.Next(4); for (int i = 0; i < 6; i++) m.State.SetLashing(i, (LashStage)r.Next(3)); for (int i = 0; i < 4; i++) m.State.SetLeak(i, (LeakStage)r.Next(3));
            // The wrong thing never does anything; the right one does it once.
            for (var with = MendWith.Rope; with <= MendWith.Pillow; with++) for (var k = HurtKind.Log; k <= HurtKind.Leak; k++) for (int i = 0, n = k == HurtKind.Log ? 12 : k == HurtKind.Lash ? 6 : 4; i < n; i++)
            {
                var t = new RaftMind(1) { State = m.State, Wear = m.Wear }; bool right = k == HurtKind.Lash ? with == MendWith.Rope && t.State.Lashing(i) != LashStage.Sound : k == HurtKind.Leak ? with >= MendWith.Tar && t.State.Leaking(i) != LeakStage.Dry : t.Wear[i] >= WearStage.Cracked && (with == MendWith.Wood || with == MendWith.Nails) || t.Wear[i] == WearStage.Cracked && (with == MendWith.Tar || with == MendWith.TarredCloth);
                Is(t.Mend(with, k, i, false, out _) == right, $"{with} on {k} {i}"); if (!right) continue; Is(!t.Mend(with, k, i, false, out _), $"{with} on {k} {i} twice"); Is(t.State.Mends == 1 && t.State.MendAt == ((int)k << 4 | i), "and says which");
                if (k == HurtKind.Leak && with == MendWith.Pillow) { Is(t.State.Open(i) == LeakStage.Dry && t.State.Pillow == i, "the pillow holds the water back"); Is(t.Mend(MendWith.Tar, k, i, false, out bool freed) && freed && t.State.Pillow < 0, "and is free again once the leak is tarred"); }
            }
            // Somebody who looks at it finds what they stand at, and all of it can be mended by walking about: nothing is left out of reach.
            int went = 0; for (int round = 0; round < 60; round++)
            {
                bool any = false; for (float x = -1.6f; x <= 1.61f; x += 0.4f) for (float z = -1.3f; z <= 1.31f; z += 0.325f) foreach (var with in new[] { MendWith.Rope, MendWith.Wood, MendWith.Tar })
                    if (m.State.Find(with, new Vector2(x, z), Chart2.Dir(r.Next(360)), m.Wear, out var kind, out int at)) { Is((RaftState.At(kind, at) - new Vector2(x, z)).magnitude <= RaftState.Reach + 1e-4f, "within reach"); Is(m.Mend(with, kind, at, false, out _), "what is offered can be done"); any = true; went++; }
                if (!any) break;
            }
            Is(m.State.Bad(m.Wear) == 0f && m.State.Lies(0.3f, m.Wear) == 0.3f, $"mended all over after {went}");
        }
        // The nearer of two is meant, unless they face the other.
        var f = new RaftMind(5); f.State.SetLashing(0, LashStage.Frayed); f.State.SetLashing(1, LashStage.Frayed); Is(f.State.Find(MendWith.Rope, new Vector2(1.2f, 0.5f), new Vector2(0f, 1f), f.Wear, out _, out int one) && one == 0 && f.State.Find(MendWith.Rope, new Vector2(1.2f, 0.55f), new Vector2(0f, -1f), f.Wear, out _, out int two) && two == 1, "whichever they face");
    }

    static void Sinking()
    {
        float T(Action<RaftMind> hurt, float most, Func<RaftMind, bool> until, bool afloat = true, bool manned = true) { var worst = 0f; for (uint k = 0; k < 40; k++) { var m = new RaftMind(k); hurt(m); float t = 0f; while (t < most && !until(m)) { m.Step(0.05f, afloat, manned); t += 0.05f; } worst = k == 0 ? t : Math.Min(worst, t); } return worst; }
        float lone = T(m => m.State.SetLeak(0, LeakStage.Runs), 3000, m => m.Broken), four = T(m => { for (int i = 0; i < 4; i++) m.State.SetLeak(i, LeakStage.Runs); }, 3000, m => m.Broken), fresh = T(m => m.State.SetLeak(0, LeakStage.Weeps), 3000, m => m.Broken);
        Console.WriteLine($"from a running leak that nobody touches to the end: {lone:0} s at the quickest; from four at once {four:0} s; from one that only weeps {fresh:0} s"); Is(lone > 240 && four > 150 && fresh > 330, "time enough to do something about it");
        Is(T(m => m.State.SetLeak(0, LeakStage.Runs), 2000, m => m.Broken, false) >= 1999 && T(m => { m.State.Water = 1f; m.State.SetLeak(0, LeakStage.Runs); }, 100, m => m.State.Water <= 0f, false) < 61, "on the sand she drains, and nothing gets worse"); Is(T(m => m.State.SetLeak(0, LeakStage.Runs), 2000, m => m.Broken, true, false) >= 1999, "with nobody aboard she waits");
        // At the last moment is still in time.
        var l = new RaftMind(9); l.State.SetLeak(2, LeakStage.Runs); while (l.State.Water < 1f) l.Step(0.05f, true, true); for (int i = 0; i < 1700; i++) l.Step(0.05f, true, true); for (int i = 0; i < 4; i++) l.Mend(MendWith.Tar, HurtKind.Leak, i, true, out _); for (int i = 0; i < 1000; i++) l.Step(0.05f, true, true); Is(!l.Broken && l.State.Water < 0.85f, $"stopped at the last moment she comes up again, {l.State.Water}");
        var p = new RaftMind(10); p.State.SetLeak(1, LeakStage.Runs); p.Mend(MendWith.Pillow, HurtKind.Leak, 1, false, out _); float held = 0f; while (!p.PillowOut && held < 1000) { p.Step(0.05f, true, true); held += 0.05f; } Is(held > 200 && held < 220 && p.State.Open(1) == LeakStage.Runs, $"the pillow holds for a while, {held:0} s"); 
        // Broken up there is nothing left of her: the next one is sound, and as mortal as the first.
        var b = new RaftMind(11); for (int k = 1; k < 6; k++) { b.Broken = false; for (int i = 0; i < 4; i++) b.State.SetLeak(i, LeakStage.Runs); b.Wear.Bite(3); b.State.Plugs = 0; while (!b.Broken) b.Step(0.05f, true, true); Is(b.State.Wrecks == k + 1 && b.State.Water == 0f && b.State.Bad(b.Wear) == 0f && b.Wear.Bits == 0u, "gone, and the next one is sound"); }
    }

    static void Rocks()
    {
        var m = new RaftMind(3); m.Rock(4, 0.5f); Is(m.Wear.Bits == 0 && m.State.Knocks == 0, "a nudge does nothing"); m.Step(9, false, true); m.Rock(4, 1f); Is(m.Wear[4] == WearStage.Scratched && m.State.Knocks == 1 && m.State.KnockAt == 4, "a scrape"); m.Rock(4, 2f); Is(m.Wear[4] == WearStage.Scratched, "one knock, not twenty"); m.Step(9, false, true); m.Rock(4, 1.5f); Is(m.Wear[4] == WearStage.Cracked, "a crack"); m.Step(9, false, true); m.Rock(5, 2.6f); Is(m.Wear[5] == WearStage.Missing, "a piece out of her");
        m.Mend(MendWith.Wood, HurtKind.Log, 5, false, out _); m.Step(9, false, true); m.Rock(5, 1.5f); Is(m.State.Board(5) == Patched.No, "the new board takes the next one");
    }

    // ------------------------------------------------------------ how long she lasts

    const float Pot = .046f, Hands = .027f; static float Scoops = 1f; static bool Renews = true;
    enum Kind { Careful, Average, Ignored }

    /// One raft from leg to leg, 230 s afloat each, with rocks and the shark at about the rates its own tests give for captains like these.
    static (float Minutes, int Leg, float First, bool Trouble3) Sail(Kind k, bool oda, int seed, int legs, float[] worst, float[] water)
    {
        var r = new System.Random(seed * 31 + (int)k); var m = new RaftMind((uint)seed); float t = 0f, first = -1; float rock = k == Kind.Careful ? 0.04f : k == Kind.Average ? 0.12f : 0.25f, bite = k == Kind.Careful ? 0.12f : k == Kind.Average ? 0.35f : 0.8f; bool trouble = false; // no two crews are alike: how much of what there is to do ashore they do, how much of the time somebody bails, how soon they see a leak
        float hand = k == Kind.Careful ? 0.5f + 0.5f * (float)r.NextDouble() : 0.2f + 0.8f * (float)r.NextDouble();
        float effort = k == Kind.Careful ? 0.3f + 0.6f * (float)r.NextDouble() : 0.1f + 0.5f * (float)r.NextDouble(), slow = (k == Kind.Careful ? 15f : 45f) * (0.6f + (float)r.NextDouble()); int rope = 4, tar = 4; bool pillow = true, pot = r.NextDouble() < 0.5; int cloth = r.NextDouble() < (k == Kind.Careful ? 0.7 : 0.35) ? 3 : 0;
        for (int leg = 1; leg <= legs; leg++)
        {
            float length = 200f + 60f * (float)r.NextDouble(), shark = leg > 1 && r.NextDouble() < 0.6 ? length * (float)r.NextDouble() : -1f, attention = 0f;
            for (float at = 0f; at < length; at += 0.1f)
            {
                m.Step(0.1f, true, true, 1.5f); t += 0.1f; if (shark >= 0f && at >= shark) { shark = -1f; if (r.NextDouble() < bite) { int p = r.Next(12); m.Wear.Bite(p, r.NextDouble() < 0.5); m.Bitten(p); } }
                if (m.Broken) { worst[Math.Min(leg, worst.Length) - 1]++; return (t / 60f, leg, first, trouble); }
                if (first < 0f && m.State.Bad(m.Wear) > 0f) first = t; trouble |= leg <= 3 && m.State.Water > 0.6f;
                // At sea: whoever is careful sees to a leak at once, others when their feet are wet; the rest waits for the beach.
                bool open = false; for (int i = 0; i < 4; i++) open |= m.State.Open(i) != LeakStage.Dry; if (k == Kind.Ignored || !open || k == Kind.Average && m.State.Water < 0.3f) { attention = 0f; continue; }
                // While the hole is still open, and after: water over the side, by those who think of it.
                if (m.State.Water > (k == Kind.Careful ? 0.2f : 0.7f)) m.Bail(0.1f * Scoops * (pot ? Pot / 1.7f : Hands / 1.3f) * effort);
                attention += 0.1f; if (attention < slow * (oda ? 0.5f : 1f)) continue; attention = 0f; for (int i = 0; i < 4; i++) if (m.State.Open(i) != LeakStage.Dry) { if (tar > 0 && m.Mend(MendWith.Tar, HurtKind.Leak, i, oda, out _)) tar--; else if (cloth > 0 && m.Mend(MendWith.Cloth, HurtKind.Leak, i, oda, out _)) cloth--; else if (pillow && m.Mend(MendWith.Pillow, HurtKind.Leak, i, false, out _)) pillow = false; break; }
            }
            if (leg <= water.Length) water[leg - 1] += m.State.Water; if (r.NextDouble() < rock) m.Rock(r.Next(12), 1f + 1.6f * (float)r.NextDouble()); for (int i = 0; i < 100; i++) m.Step(1f, false, true); rope = Math.Max(rope, 2); // vines grow again
            if (k == Kind.Ignored) continue;
            // Ashore. Careful: everything, with what there is. Average: what they notice, and half of that.
            for (int i = 0; i < 6; i++) if (rope > 0 && (k == Kind.Careful || m.State.Lashing(i) == LashStage.Parted) && r.NextDouble() < hand && m.Mend(MendWith.Rope, HurtKind.Lash, i, oda, out _)) rope--;
            // Driftwood: first a fresh log where water comes in, then what is broken.
            int wood = r.Next(1, 3) + (k == Kind.Careful ? 1 : 0); for (int i = 0; i < 4; i++) if (Renews && wood > 0 && m.State.Open(i) != LeakStage.Dry && r.NextDouble() < hand && m.Renew(default(RaftFrame).LeakLog(i), default)) wood--;
            for (int i = 0; i < 12; i++) if (wood > 0 && r.NextDouble() < hand && m.Mend(MendWith.Wood, HurtKind.Log, i, oda, out _)) wood--;
            // What driftwood is left: a fresh log for the mossiest of the old ones.
            if (Renews) for (var a = LogAge.Mossy; a >= LogAge.Dark; a--) for (int i = 0; i < 8; i++) if (wood > 0 && m.State.Age(i) == a && r.NextDouble() < hand && m.Renew(i, default)) wood--;
            for (int i = 0; i < 4; i++) if (tar > 0 && r.NextDouble() < hand && m.Mend(MendWith.Tar, HurtKind.Leak, i, oda, out _)) tar--; if (r.NextDouble() < 0.35) tar = Math.Max(tar, 2);
        }
        return (t / 60f, legs + 1, first, trouble);
    }

    static void Lasting(int n)
    {
        const int Legs = 30; Console.WriteLine($"{n} rafts each, legs of 200 to 260 s afloat, {Legs} at most:");
        foreach (Kind k in Enum.GetValues(typeof(Kind))) foreach (bool oda in new[] { false, true })
        {
            if (oda && k == Kind.Ignored) continue; var gone = new float[Legs]; var water = new float[8]; var all = new List<(float Minutes, int Leg, float First, bool T)>(); for (int i = 0; i < n; i++) all.Add(Sail(k, oda, i, Legs, gone, water)); var lost = all.Where(x => x.Leg <= Legs).OrderBy(x => x.Minutes).ToList();
            float by(int leg) => 100f * all.Count(x => x.Leg <= leg) / n; float First = all.Where(x => x.First >= 0).Select(x => x.First).OrderBy(x => x).ElementAt(n / 2); string half = lost.Count > n / 2 ? $"half gone after {lost[n / 2].Minutes:0} min (leg {lost[n / 2].Leg})" : "more than half never lost";
            Console.WriteLine($"  {k,-8}{(oda ? "+Oda" : "    ")} first thing to go after {First / 60f:0.0} min; earliest loss {(lost.Count > 0 ? $"{lost[0].Minutes:0} min, leg {lost[0].Leg}" : "never")}; lost by leg 1/2/3/5/6/8/12/30: {by(1):0.0}/{by(2):0}/{by(3):0}/{by(5):0}/{by(6):0}/{by(8):0}/{by(12):0}/{by(30):0} %; {half}; in deep trouble within three legs {100f * all.Count(x => x.T) / n:0} %");
            Is(by(1) == 0f, $"{k}: never lost on the first crossing"); if (oda) continue; if (k == Kind.Careful) Is(by(12) >= 1f && by(12) <= 8f, "careful: about one in twenty by leg 12, at most"); if (k == Kind.Average) Is(by(3) < 5f && by(8) >= 15f && by(8) <= 25f && by(12) >= 40f && by(12) <= 60f, "average: about one in five by leg 8, half by leg 12"); if (k == Kind.Ignored) Is(by(2) < 5f && by(5) > 60f && by(6) > 85f, "never mended: nearly always by leg 5 or 6");
        }
    }
}
