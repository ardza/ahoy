using System;
using System.Collections.Generic;
using System.Linq;
using Ahoy;
using Ahoy.AtSea;
using UnityEngine;

/// A raft built of logs: what holds together, what floats, where everything on her is, and what she is worth at sea.
static class Frames
{
    internal static void All(Action<bool, string> Is)
    {
        var r = new System.Random(8); Is(default(RaftFrame).Sort == RaftSort.Ship && default(RaftFrame).Floats && default(RaftFrame).Sound && default(RaftFrame).Pull == 1f && default(RaftFrame).Frail == 1f && default(RaftFrame).Over(400, 4) == 0f, "the ship's raft is as she was");
        Is(RaftFrame.Lost.Sound && !RaftFrame.Lost.Any && !RaftFrame.Lost.Floats, "no raft is no raft");
        for (int k = 0; k < 4000; k++)
        {
            // Logs laid on either side, knots in any order, against a plain list of what lies where.
            var f = RaftFrame.First; var ids = new List<int> { 0 }; var tied = new HashSet<(int, int, int)>(); int next = 1; float mid = 0f; for (int step = 0; step < 30; step++)
            {
                if (r.Next(3) == 0) { bool port = r.Next(2) == 0; float before = f.LogAt(0); int had = f.Logs; bool ok = f.Add(port, out float shift); Is(ok == (had < RaftFrame.Most), "no more logs than there is room for"); if (!ok) continue; mid += shift; if (port) ids.Insert(0, next++); else ids.Add(next++); Is(Math.Abs(mid + f.LogAt(port ? 1 : 0) - (mid - shift + before)) < 1e-4f, "what lies there stays where it lies"); }
                else if (f.Logs > 1) { int j = r.Next(f.Logs - 1), e = r.Next(2); bool ok = f.Tie(j, e), was = tied.Contains((ids[j], ids[j + 1], e)); Is(ok == !was, "a knot is tied once"); tied.Add((ids[j], ids[j + 1], e)); }
                Is(f.Sound && f.Logs == ids.Count, "always sound"); for (int j = 0; j < f.Logs - 1; j++) for (int e = 0; e < 2; e++) Is(f.IsTied(j, e) == tied.Contains((ids[j], ids[j + 1], e)), "the knots move with their logs");
            }
            int best = 0, run = 1; for (int i = 1; i <= ids.Count; i++) { if (i < ids.Count && tied.Contains((ids[i - 1], ids[i], 0)) && tied.Contains((ids[i - 1], ids[i], 1))) { run++; continue; } best = Math.Max(best, run); run = 1; }
            Is(f.Run(out int from) == best && f.Floats == best >= 3 && f.Loose == best < f.Logs, "what holds together"); Is(f.Floats == false || f.Room == best - 1, "room for one fewer than she has logs");
            var g = f; int first = f.Which(from); g.Trim(out int left, out int right, out float by); Is(g.Sound && g.Logs == best && left + right + best == f.Logs && !g.Loose && Math.Abs(by + g.LogAt(0) - f.LogAt(from)) < 1e-4f && (left > 0 || g.Which(0) == first), "what isn't tied stays behind, and nothing else moves");
            var any = new RaftFrame { Data = (byte)r.Next(256), Tied = (ushort)r.Next(65536) }; if (any.Sound) { any.Run(out _); any.Trim(out _, out _, out _); Is(any.Sound, "whatever the line says and is taken, is sound"); }
        }
        // Tying a raft together by walking round it, never standing on the same knot twice.
        for (int logs = 2; logs <= RaftFrame.Most; logs++)
        {
            var f = RaftFrame.First; while (f.Logs < logs) f.Add(false, out _); RaftNow.Set(logs); int knots = 0; float hx = RaftNow.Deck.x * 0.5f + 0.4f, hz = RaftNow.Deck.y * 0.5f + 0.4f;
            for (int round = 0; round < 40; round++) for (float x = -hx; x <= hx; x += 0.25f) foreach (float z in new[] { -hz, hz }) if (f.Find(new Vector2(x, z), new Vector2(0f, -Math.Sign(z)), out int j, out int e)) { Is((f.KnotAt(j, e) - new Vector2(x, z)).magnitude <= RaftFrame.Reach && Math.Abs(f.KnotAt(j, e).x) <= RaftNow.Deck.x * 0.5f, "within reach"); if (f.Tie(j, e)) knots++; }
            Is(knots == (logs - 1) * 2 && f.Run(out _) == logs, $"{logs} logs take {(logs - 1) * 2} knots, all of them from the sand beside her");
        }
        // One coil is four knots, and they always make three logs float: two captains, each wherever they like, however many logs lie there.
        for (int t = 0; t < 20000; t++)
        {
            int logs = 3 + r.Next(RaftFrame.Most - 2); var f = RaftFrame.First; while (f.Logs < logs) f.Add(r.Next(2) == 0, out _); RaftNow.Set(logs); int knots = 0, open = 0;
            for (int go = 0; go < 4000 && knots < 4; go++)
            {
                var at = new Vector2(((float)r.NextDouble() - 0.5f) * (RaftNow.Deck.x + 1f), ((float)r.NextDouble() - 0.5f) * (RaftNow.Deck.y + 1f)); if (!f.Find(at, Chart2.Dir(r.Next(360)), out int j, out int e, r.Next(2) * 0.5f)) continue;
                Is(f.Next(j) && f.Tie(j, e), "what is offered can be tied"); knots++; open = 0; for (int k = 0; k < logs - 1; k++) if (f.IsTied(k, 0) != f.IsTied(k, 1)) open++; Is(open <= 1, "never two begun at once");
            }
            Is(knots == 4 && f.Floats, $"{logs} logs, four knots: she floats");
        }
        // At sea: each log more makes her better, and a good load is too much for the smallest.
        for (int logs = 3; logs <= RaftFrame.Most; logs++)
        {
            RaftNow.Set(logs); var f = RaftFrame.First; while (f.Logs < logs) f.Add(true, out _); for (int j = 0; j < logs - 1; j++) for (int e = 0; e < 2; e++) f.Tie(j, e); Is(f.Floats && f.Over(3, 2) == 0f, $"{logs} logs carry two and a little"); Is(f.Pull < 0.85f && f.Frail > 1.3f && f.Board(0.3f, 0, 1) > f.Board(0.3f, 10, 2), "worse than the ship's raft");
            var s = new RaftState(); var w = new RaftWear(); var seen = new HashSet<Vector2>();
            for (int i = 0; i < 12; i++) { var p = RaftState.LogAt(i); Is(Math.Abs(p.x) <= RaftNow.Deck.x * 0.5f + 1e-3f && Math.Abs(p.y) <= RaftNow.Deck.y * 0.5f + 1e-3f, "every place is on her"); Is(RaftState.HasLash(RaftState.LashBy(i)), "and has a lashing by it that is there"); }
            for (int i = 0; i < 6; i++) if (RaftState.HasLash(i)) { var p = RaftState.LashAt(i); bool joint = false; for (int j = 0; j < logs - 1; j++) for (int e = 0; e < 2; e++) joint |= (f.KnotAt(j, e) - p).magnitude < 1e-3f; Is(joint && seen.Add(new Vector2((float)Math.Round(p.x, 2), (float)Math.Round(p.y, 2))), $"{logs} logs, lashing {i}: over a joint, each over its own"); }
            for (int i = 0; i < 4; i++) { var p = RaftState.LeakAt(i); bool gap = false; for (int j = 0; j < logs - 1; j++) gap |= Math.Abs(f.KnotAt(j, 0).x - p.x) < 1e-3f; Is(gap, $"{logs} logs, leak {i}: between two of them"); }
            // Whatever wears on her can be mended from the boards.
            for (uint seed = 0; seed < 60; seed++) { var m = new RaftMind(seed); m.Afresh(); for (int t = 0; t < 6000 && !m.Broken; t++) m.Step(0.1f, true, true, 0f, 0f, f.Frail); if (m.Broken) continue; for (int round = 0; round < 40; round++) for (float x = -RaftNow.Deck.x * 0.4f; x <= RaftNow.Deck.x * 0.4f + 0.01f; x += 0.2f) for (float z = -0.6f; z < 0.61f; z += 0.3f) foreach (var with in new[] { MendWith.Rope, MendWith.Wood, MendWith.Tar }) if (m.State.Find(with, new Vector2(x, z), new Vector2(0f, 1f), m.Wear, out var kind, out int at)) m.Mend(with, kind, at, false, out _); Is(m.State.Bad(m.Wear) == 0f, "mended all over"); }
        }
        RaftNow.Set(0);
        // Too much on her and she fills, even sound; and it can be got out again.
        var o = new RaftMind(4); for (int t = 0; t < 600; t++) o.Step(0.1f, true, true, 0f, 0f, 1f, 1f); Is(o.State.Water > 0.3f, "twice too heavy, a third full in a minute"); float had_ = o.State.Water; o.Bail(0.5f); Is(Math.Abs(had_ * 0.5f - o.State.Water) < 1e-4f, "and bailed"); o.Bail(9f); Is(o.State.Water == 0f, "never less than dry");
    }
}
