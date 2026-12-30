using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Ahoy;
using Ahoy.AtSea;
using UnityEngine;

/// The crabs, over many islands: word `crabs`, how many, the first one. Where they walk, what they take and when, and how hard they are to catch.
static partial class Program
{
    static int Crabs(int n, int from)
    {
        IslandShape.Bigger = true; var firsts = new List<double>(); var carries = new List<double>(); var chase = new List<double>(); int took = 0, brought = 0, dropped = 0, raids = 0, tried = 0, got = 0, booted = 0, none = 0; double ms = 0; var slow = new List<(double, int, string)>(); var sw = new Stopwatch();
        for (int s = from + 1; s <= from + n; s++)
        {
            var plan = new LegPlan((uint)s); var shore = new LegShore(plan, null).Finish(); var sh = plan.Shape; var isl = plan.Island; var places = CrabPlaces.Of(sh); if (places == null) { none++; continue; } string at = "seed " + s;
            var g = new ShoreGround(sh, shore, isl.Radius, new[] { new Vector3(places.Heap.x, places.Heap.y, CrabPlaces.Thick) }).Finish(); var r = new System.Random(s * 31); float R(float a, float b) => a + (b - a) * (float)r.NextDouble();
            for (int k = 0; k < 3; k++) { var p = places.Slot(k, sh.Landing); Check(Beach(shore, p) && sh.Height(p.x, p.y) > 0.2f, $"{at}: place {k} at the heap can be walked to, {p}, {sh.Height(p.x, p.y):0.00}"); }
            foreach (var h in places.Homes) Check(g.Stand(h) || g.Way(sh.Landing + new Vector2(0f, 4f), h, new Vector2[1024]) > 0, at + ": where one lives can be reached");
            float heading = isl.Facing + R(-60f, 60f); var land = new Vector2(sh.Landing.x + R(-4f, 4f), sh.Landing.y); var raft = land + new Vector2(0f, -14f); while (plan.Under(isl.ToChart(raft), heading) < -0.12f) raft.y += 0.05f; g.SetRaft(true, raft, heading - isl.Facing);
            var m = new LegCrabs((uint)s, g, places, sh.Landing); var loot = new List<CrabLoot>(); for (int k = 0; k < 6; k++) loot.Add(new CrabLoot { Number = k + 1, At = g.OnRaft(R(-1.2f, 1.2f), R(-1.2f, 1.2f)) });
            var lies = new Dictionary<int, Vector2>(); var crab = new LegCrab[3]; var last = new LegCrab[3]; var since = new float[3]; string how = new[] { "away", "chase", "near", "off" }[s % 4]; var cap = new ShoreWalker(g); cap.Put(land + new Vector2(0f, 4f), 0f); float time = 0f, chasing = 0f; int fetched = 0; bool aground = true; int target = -1;
            while (time < 600f)
            {
                float dt = R(1f / 120f, 1f / 30f); time += dt;
                // away: at the far side all day. chase: goes after whatever is about. near: never leaves the raft. off: pushes off as soon as one has something.
                var me = new CrabCaptain { Here = true };
                if (how == "chase")
                {
                    if (target >= 0 && (crab[target].Phase == LegCrabPhase.Buried || crab[target].Phase == LegCrabPhase.Stirring)) target = -1;
                    if (target < 0) { chasing = 0f; float best = 40f; for (int i = 0; i < 3; i++) if (crab[i].Phase != LegCrabPhase.Buried && crab[i].Phase != LegCrabPhase.Stirring && Chart2.Dist(isl.ToLocal(crab[i].At), cap.At) < best) { best = Chart2.Dist(isl.ToLocal(crab[i].At), cap.At); target = i; } }
                    if (target >= 0)
                    {
                        var to = isl.ToLocal(crab[target].At); if (Chart2.Dist(to, cap.At) < 9f) { if (chasing == 0f) tried++; chasing += dt; } bool front = Mathf.Abs(Chart2.Turn(crab[target].Heading - isl.Facing, Chart2.Heading(cap.At - to))) < 55f;
                        if (!cap.Chase(to, 5.5f, dt)) cap.Walk(to, 0.8f, 5.5f, dt);
                        if (Chart2.Dist(to, cap.At) < 1.5f && r.NextDouble() < dt / 0.35) { Check(m.Within(target, cap.At), at + ": within reach"); bool laden = crab[target].Phase == LegCrabPhase.Carrying; if (front && crab[target].Phase == LegCrabPhase.Fleeing) m.Boot(target); else if (laden && r.Next(2) == 0) { m.Boot(target); booted++; target = -1; } else { m.Caught(target); got++; chase.Add(chasing); target = -1; } }
                    }
                    else { int h = (int)(time / 40f) % 3; cap.Walk(h < places.Homes.Count ? places.Homes[h] : places.Heap, 3f, 5.5f, dt); }
                }
                else if (how == "near") cap.Walk(raft + new Vector2(0f, 5f), 2f, 5f, dt); else cap.Walk(places.Homes[^1], 2f, 5f, dt);
                me.At = cap.At; me.Speed = cap.Speed; if (how == "off" && !aground) me.Aboard = true; m.Captains[0] = me; m.Loot.Clear(); foreach (var l in loot) if (!lies.ContainsKey(l.Number)) m.Loot.Add(l);
                for (int k = 0; k < 3; k++) m.Full[k] = lies.Values.Any(p => Chart2.Dist(p, places.Slot(k, sh.Landing)) < 0.8f);
                sw.Restart(); m.Step(aground, dt); double t = sw.Elapsed.TotalMilliseconds; ms += t; if (t > 3) slow.Add((t, s, string.Join(",", crab.Select(c => c.Phase)))); m.Tell(crab, isl);
                foreach (var e in m.News)
                {
                    if (e.Did == CrabDid.Took) { took++; if (raids == 0 || took == 1 || !lies.Any()) firsts.Add(time); Check(!lies.ContainsKey(e.Number), $"{at}: {e.Number} was still on the raft"); lies[e.Number] = new Vector2(999, 999); since[e.Crab] = time; Check(how != "near", at + ": nothing is taken from under their noses"); Check(aground, at + ": not off a raft that is away"); if (how == "off" && r.Next(2) == 0) aground = false; }
                    else { Check(lies.ContainsKey(e.Number), at + ": it had that"); lies[e.Number] = e.At; Check(shore.Reached(e.At.x, e.At.y) || Beach(shore, e.At), $"{at}: {e.Did} where one can walk, {e.At}"); if (e.Did == CrabDid.Brought) { brought++; carries.Add(time - since[e.Crab]); } else dropped++; if (r.Next(3) == 0) { lies.Remove(e.Number); fetched++; } }
                }
                m.News.Clear();
                for (int i = 0; i < 3; i++)
                {
                    var p = isl.ToLocal(crab[i].At); var was = isl.ToLocal(last[i].At); bool about = crab[i].Phase != LegCrabPhase.Buried && last[i].Phase != LegCrabPhase.Buried;
                    if (about) { Check(Chart2.Dist(p, was) < 5.2f * dt + 0.01f, $"{at}: no jumps, {Chart2.Dist(p, was) / dt:0.0} m/s, {last[i].Phase} to {crab[i].Phase}"); Check(g.Clear(p, 0.3f), $"{at}: not through anything solid, {p}"); Check(sh.Height(p.x, p.y) > ShoreGround.Deepest - 0.1f, $"{at}: not into deep water"); if (aground) Check(g.RaftGap(p) > 0.2f, $"{at}: not into the raft, {g.RaftGap(p):0.00}"); }
                    if (last[i].Phase == LegCrabPhase.Buried && crab[i].Phase != LegCrabPhase.Buried && time > 1f) Check(crab[i].Phase == LegCrabPhase.Stirring, at + ": out of the sand first"); if (crab[i].Carries > 0) Check(time - since[i] < 150f, $"{at}: it isn't carried about for ever");
                    last[i] = crab[i];
                }
            }
            raids += m.Raids; Check(lies.Values.All(p => p.x < 900f) || m.Raiding || crab.Any(c => c.Carries > 0), at + ": nothing is lost"); if (how == "away") Check(m.Raids >= 2 || m.Raids == 1 && lies.Count >= 3, $"{at}: they come, {m.Raids} times");
            if (how == "near") Check(m.Raids == 0, at + ": not while somebody is by the raft");
        }
        chase.Sort(); carries.Sort(); Console.WriteLine($"{n} islands ({none} without crabs): {raids} raids, {took} taken, {brought} brought to the heap in {(carries.Count > 0 ? carries[carries.Count / 2] : 0):0} s, {dropped} dropped");
        Console.WriteLine($"chased {tried} times: {got} caught ({(chase.Count > 0 ? chase[chase.Count / 2] : 0):0.0} s at the middle, {(chase.Count > 0 ? chase[(int)(chase.Count * .9)] : 0):0.0} at the 90th), {booted} made to drop theirs; {slow.Count} steps over 3 ms"); foreach (var q in slow.OrderByDescending(q => q.Item1).Take(8)) Console.WriteLine($"  {q}");
        Console.WriteLine($"crabs: {checks} checks, {wrong} wrong"); return wrong > 0 ? 1 : 0;
    }
    static bool Beach(LegShore s, Vector2 p) { for (int z = -1; z <= 1; z++) for (int x = -1; x <= 1; x++) if (s.Reached(p.x + x, p.y + z)) return true; return false; }
}
