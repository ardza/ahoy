using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = System.Random;

namespace Ahoy.Tests
{
    static class ShipTests
    {
        static int _bad, _n;
        static void Check(bool ok, string what) { _n++; if (!ok) { _bad++; Console.WriteLine("FAIL " + what); } }

        const float Body = 0.35f, Tall = 1.8f, Step = 0.35f;

        /// What the ship carries. FISHING=1: with the hooks among it.
        static readonly List<ItemDef> Things = ItemCatalog.Cargo(Environment.GetEnvironmentVariable("FISHING") == "1");

        static int Main()
        {
            if (!(Environment.GetEnvironmentVariable("HAULS") is "none" or "dance")) Hauls.Run(Check); if (Environment.GetEnvironmentVariable("HAULS") is "only" or "crew") return 0; if (Environment.GetEnvironmentVariable("HAULS") == "dance") { DanceTests.Run(Check); Console.WriteLine($"{_n - _bad}/{_n} checks passed"); return _bad == 0 ? 0 : 1; } if (Environment.GetEnvironmentVariable("CREW") == "only") { CrewTests.Run(Check); Console.WriteLine($"{_n - _bad}/{_n} checks passed"); return _bad == 0 ? 0 : 1; } CrewTests.Run(Check); DanceTests.Run(Check); Tosses(); Practising(); Garbage(); Schedule(); Rules(); Motion(); Solids(); Spawns(); Walking(); Loads(); Cargo(); Slides(); Routes(); Mast(); Timing(); Flooding(); Sinking(); Loose();
            foreach (var v in SinkVariant.All.Where(v => v.Ready))
            { Console.WriteLine(v.Name); MotionReport.Print(v.List, v.Trim, new float[] { 0, 12, 15, 26, 30, 39, 45, 51, 60 }); }
            Console.WriteLine($"{_n - _bad}/{_n} checks passed");
            return _bad == 0 ? 0 : 1;
        }

        /// The captain thrown clear at zero, flown with the player section's own rules for the air.
        static void Tosses()
        {
            for (float t = 60; t < 60.3f; t += .1f)
            {
                ShipMotion.Tick(t, -1, 1);
                var up = ShipMotion.WorldUp; var raft = RaftRules.Place(t);
                foreach (var y in new[] { 0f, ShipLayout.QuarterdeckY, ShipLayout.ForedeckY })
                    for (float z = y == 0 ? -8.4f : y > 2.6f ? -16 : 7.5f; z < (y == 0 ? 6.6f : y > 2.6f ? -9.4f : 11); z += .6f)
                        for (float x = RunRules.TossMinX; x < 3.5f; x += .5f)
                        {
                            var from = new Vector3(x, y + .05f, z); var to = RunRules.TossTarget(from, raft); to.y = ShipSolids.SeaHeight(to.x, to.z) - .6f;
                            var v = RunRules.Toss(from, to, up, out float time); var p = from; float dt = 1 / 60f, clear = 9;
                            Check(time < 1.95f, $"flight from {from} takes {time}");
                            while (p.y > to.y || v.y > 0)
                            {
                                v = new Vector3(v.x - up.x * 18 * .4f * dt, v.y - 18 * up.y * (v.y > 0 ? 1 : 1.25f) * dt, v.z - up.z * 18 * .4f * dt); p += v * dt;
                                if (p.x < -3.4f && p.x > -4.5f) clear = Math.Min(clear, p.y - y);
                            }
                            Check(Sq(p.x - to.x, p.z - to.z) < .5f, $"toss from {from} lands at {p}, wanted {to}");
                            Check(clear > ShipLayout.RailHeight + .05f, $"toss from {from} clears the rail by {clear - 1}");
                            float swim = MathF.Sqrt(Sq(to.x - raft.x - 1.8f, Math.Max(0, Math.Abs(to.z - raft.z) - 1.5f)));
                            Check(swim / 3.6f < 7, $"swim from {to} is {swim}m");
                        }
            }
        }

        static void Practising()
        {
            var home = ShipLayout.PlayerStart; var spot = PracticePlan.Spot; const float dt = 1 / 30f;
            Check(ShipSolids.FloorBelow(spot.x, spot.z, 1) == 0 && !ShipSolids.Inside(spot + Vector3.up * .3f), "practice coil stands on the deck");
            var back = PracticePlan.BackOnDeck;
            Check(ShipSolids.FloorBelow(back.x, back.z, 1) == 0 && !ShipSolids.Inside(back + Vector3.up * .7f), "the captain is put back on the deck");
            var p = new PracticePlan(); p.Begin();
            for (int i = 0; i < 3000; i++) p.Tick(dt, home, true, false, false, spot, false);
            Check(p.Step == PracticeStep.Move && !p.Over, "standing still waits for ever");
            var at = home;
            for (int i = 0; i < 60; i++) { at += new Vector3(-.03f, 0, -.07f); p.Tick(dt, at, true, false, false, spot, false); }
            Check(p.Step == PracticeStep.Grab, "walked over");
            p.Tick(dt, at, true, true, false, spot, false); Check(p.Step == PracticeStep.Throw, "picked it up");
            int returned = 0;
            for (int i = 0; i < 45; i++) { p.Tick(dt, at, true, false, false, new Vector3(-9, -3, 4), true); if (p.ReturnItem) returned++; }
            Check(returned == 1 && p.Step == PracticeStep.Grab, "a miss gives another go");
            returned = 0;
            for (int i = 0; i < 130; i++) { p.Tick(dt, at, true, false, false, new Vector3(0, -2.8f, 1), false); if (p.ReturnItem) returned++; }
            Check(returned == 1, "dropped down the hatch, it comes back");
            returned = 0;
            for (int i = 0; i < 280; i++) { p.Tick(dt, new Vector3(-7, -2, 1), false, false, false, spot, false); if (p.ReturnCaptain) returned++; }
            Check(returned == 1, "overboard, the captain comes back");
            p.Tick(dt, at, true, true, false, spot, false); p.Tick(dt, at, true, false, true, spot, false);
            Check(p.Step == PracticeStep.Done && !p.Over, "landed"); for (int i = 0; i < 30; i++) p.Tick(dt, at, true, false, true, spot, false);
            Check(p.Over, "then the ship is hit");
            p.Begin(); p.Tick(dt, home, true, true, false, spot, false); Check(p.Step == PracticeStep.Throw, "no waiting for those who know how");
        }

        /// What runs every frame must not make garbage.
        static void Garbage()
        {
            var b = new SlideBody { Pos = new Vector2(1, 5), Radius = .4f, Friction = .3f, Loose = true }; var sched = new HazardSchedule(); Action<Hazard> none = h => { };
            var plan = new PracticePlan(); plan.Begin(); var p = new Vector3(1, .05f, 2); long before = 0; float sink = 0;
            for (int i = 0; i < 2000; i++)
            {
                if (i == 1000) before = GC.GetAllocatedBytesForCurrentThread();
                ShipMotion.Tick(i * .03f, -1, 1); sched.Advance(i * .03f, none); b.Step(.016f, new Vector2(ShipMotion.Gravity.x, ShipMotion.Gravity.z)); b.Keep();
                sink += ShipSolids.FloorBelow(p.x, p.z, 1) + (ShipSolids.Inside(p) ? 1 : 0) + ShipSolids.WaterDepth(p) + RaftRules.Place(i).x + FallenMast.TopAt(-2, 0, 5);
                CannonPush.Clear(b, .5f); plan.Tick(.016f, p, true, false, false, p, false);
            }
            long made = GC.GetAllocatedBytesForCurrentThread() - before; Check(made < 512, $"1000 frames make {made} bytes of garbage ({sink})");
        }

        static void Schedule()
        {
            foreach (var dt in new[] { 1 / 144f, 1 / 30f, 7f })
            {
                var s = new HazardSchedule(); var got = new List<Hazard>();
                for (float t = -6; t < 60 + dt; t += dt) { int n = got.Count; s.Advance(t, h => got.Add(h)); if (t < 5) Check(n == got.Count && n == 0, "nothing before 5 s"); }
                Check(got.Count == HazardSchedule.Table.Length, "each hazard once at dt " + dt);
                Check(got.IndexOf(Hazard.MastWarning) < got.IndexOf(Hazard.MastFalls), "warning first");
                Check(got.Last() == Hazard.GoesUnder, "goes under last");
            }
            var w = HazardSchedule.Table.First(e => e.What == Hazard.MastWarning).Time; Check(w == 40f, "2 s warning");
        }

        static void Rules()
        {
            Check(RunRules.TrappedAtZero(true, false, 0), "hold drowns");
            Check(RunRules.TrappedAtZero(false, true, 2) && !RunRules.TrappedAtZero(false, true, .3f), "galley drowns only when flooded");
            Check(!RunRules.TrappedAtZero(false, false, 5), "open deck is thrown clear");
            Check(RunRules.CommitSeconds(40, -7) > 3 && RunRules.CommitSeconds(5, -12) < 1, "commit time");
            Check(RunRules.Score(5, 1, false) == 0 && RunRules.Score(5, 1, true) == 6, "score");
        }

        static void Motion()
        {
            ShipMotion.Tick(60, 1, 0); Check(ShipMotion.SeaDepth(new Vector3(4, 0, 0)) > ShipMotion.SeaDepth(new Vector3(-4, 0, 0)), "list +1 puts starboard down");
            ShipMotion.Tick(60, 0, 1); Check(ShipMotion.SeaDepth(new Vector3(0, 0, 7)) > ShipMotion.SeaDepth(new Vector3(0, 0, -7)), "trim +1 puts the bow down");
            for (float t = 0; t <= 60; t += .5f)
            {
                ShipMotion.Tick(t, -1, 1); Time.time = 30 + t;
                float y = ShipSolids.SeaHeight(-13, 2.5f);
                Check(Mathf.Abs(ShipMotion.SeaDepth(new Vector3(-13, y, 2.5f))) < .06f, "SeaHeight lands on the surface at " + t);
            }
            Time.time = 0;
        }

        static void Solids()
        {
            foreach (var s in ShipSolids.All)
            {
                for (int i = 0; i < s.Plan.Length; i++)
                {
                    Check(s.Covers(s.Plan[i].x, s.Plan[i].y, .001f), "convex anticlockwise plan: " + s.Name);
                    Check(Mathf.Abs(s.TopAt(s.Plan[i].x, s.Plan[i].y) - s.Top[i]) < .001f, "flat top: " + s.Name);
                    Check(s.Top[i] >= s.Bottom - 1e-4f, "right way up: " + s.Name);
                }
            }
            // Stairs match the layout and are climbable.
            Stairs("stern", ShipLayout.SternStairsBottom, ShipLayout.SternStairsTop);
            Stairs("hold", ShipLayout.HoldStairsBottom, ShipLayout.HoldStairsTop); Stairs("aft", ShipLayout.AftStairsBottom, ShipLayout.AftStairsTop);
            // Nobody can fall through: every deck point has a floor.
            for (float x = -3.95f; x < 4; x += .05f) for (float z = -16.95f; z < 11.4f; z += .05f)
                if (Mathf.Abs(x) < ShipSolids.HullHalfWidth(z)) Check(ShipSolids.FloorBelow(x, z, .01f) >= ShipLayout.HoldFloorY - .001f, $"floor at {x:0.0},{z:0.0}");
            for (float z = -.55f; z < 1.55f; z += .1f) Check(!ShipSolids.Inside(new Vector3(-3.95f, .5f, z)), "gangway is open");
            Check(!ShipSolids.Inside(new Vector3(0, 1, -9.1f)) && !ShipSolids.Inside(new Vector3(0, 1, 7.1f)), "doorways are open");
            Check(ShipSolids.Inside(new Vector3(-3.95f, .5f, 3)) && !ShipSolids.Inside(new Vector3(-3.95f, 1.05f, 3)), "rail is 1 m");
        }

        static void Stairs(string n, Vector3 a, Vector3 b)
        {
            float run = MathF.Sqrt((b.x - a.x) * (b.x - a.x) + (b.z - a.z) * (b.z - a.z)), deg = MathF.Atan2(MathF.Abs(b.y - a.y), run) * Mathf.Rad2Deg;
            Console.WriteLine($"{n} stairs: {deg:0.0} degrees");
            Check(deg < 47, n + " stairs climbable");
            for (float k = .02f; k < 1; k += .02f)
            {
                var p = a + (b - a) * k;
                float y = ShipSolids.FloorBelow(p.x, p.z, p.y + .02f);
                Check(Mathf.Abs(y - p.y) < .02f, $"{n} stairs at {k:0.00}: {y:0.00} vs {p.y:0.00}");
            }
            Check(Mathf.Abs(ShipSolids.FloorBelow(b.x, b.z - .05f * MathF.Sign(a.z - b.z), Mathf.Max(a.y, b.y) + .05f) - b.y) < .06f || n != "stern", n + " top meets its deck");
        }

        // ---- A flood fill with a person-sized cylinder, over the same solids Unity gets.
        const float G = .1f; const int NX = 90, NZ = 330;
        static (int, int) Cell(float x, float z) => ((int)MathF.Round((x + 4.5f) / G), (int)MathF.Round((z + 18) / G));
        static Vector3 At(int i, int j, float y) => new Vector3(i * G - 4.5f, y, j * G - 18);

        static bool Fits(float x, float y, float z, Func<float, float, float, bool> extra)
        {
            foreach (var s in ShipSolids.All)
            {
                if (!s.Covers(x, z, Body)) continue;
                if (s.Bottom >= y + Tall) continue;
                // Highest point of this solid under the body, allowing for a step and for slopes across the radius.
                float top = float.NegativeInfinity;
                for (int k = 0; k < 9; k++)
                {
                    float px = x + (k % 3 - 1) * Body * .7f, pz = z + (k / 3 - 1) * Body * .7f;
                    if (s.Covers(px, pz)) top = Mathf.Max(top, s.TopAt(px, pz));
                }
                if (float.IsNegativeInfinity(top)) top = s.Top.Min() == s.Top.Max() ? s.Top[0] : y;
                if (top > y + Step) return false;
            }
            float mx = x - ShipLayout.MastBase.x, mz = z - ShipLayout.MastBase.z, r = Body + ShipLayout.MastRadius;
            if (y > -.5f && mx * mx + mz * mz < r * r) return false;
            return extra == null || extra(x, y, z);
        }

        static Dictionary<(int, int, int), Vector3> Fill(Vector3 start, Func<float, float, float, bool> extra = null, Func<float, float, float> over = null)
        {
            var seen = new Dictionary<(int, int, int), Vector3>(); var q = new Queue<Vector3>();
            void Visit(int i, int j, float from)
            {
                if (i < 0 || j < 0 || i >= NX || j >= NZ) return;
                var p = At(i, j, 0);
                float y = ShipSolids.FloorBelow(p.x, p.z, from + Step);
                if (over != null) { float o = over(p.x, p.z); if (o <= from + Step && o > y) y = o; }
                if (float.IsNegativeInfinity(y) || y < from - 3f) return;
                var key = (i, j, (int)MathF.Round(y * 2));
                if (seen.ContainsKey(key) || !Fits(p.x, y, p.z, extra)) return;
                seen[key] = new Vector3(p.x, y, p.z); q.Enqueue(seen[key]);
            }
            var (a, b) = Cell(start.x, start.z); Visit(a, b, start.y);
            while (q.Count > 0) { var p = q.Dequeue(); var (i, j) = Cell(p.x, p.z); Visit(i + 1, j, p.y); Visit(i - 1, j, p.y); Visit(i, j + 1, p.y); Visit(i, j - 1, p.y); }
            return seen;
        }

        static bool Reach(Dictionary<(int, int, int), Vector3> f, Vector3 p, float within) => f.Values.Any(q => Vector3.Distance(p, q) < within);
        static readonly Zone[] Zones = { Zone.Deck, Zone.Mast, Zone.Galley, Zone.Stern, Zone.Hold, Zone.Berth, Zone.Store };

        static void Walking()
        {
            var g = new Vector3(-3.4f, 0, .9f);
            void All(string when, Dictionary<(int, int, int), Vector3> f)
            {
                Check(f.Count > 1000, when + ": can move at all");
                foreach (var z in Zones) foreach (var p in ShipLayout.SpawnPoints(z)) Check(Reach(f, p, .75f), $"{when}: reach {z} {p}");
                Check(Reach(f, ShipLayout.BellSpot, .9f), when + ": reach the Bell");
                Check(Reach(f, new Vector3(0, ShipLayout.QuarterdeckY, -12), .3f), when + ": reach the quarterdeck");
                Check(Reach(f, g, .2f), when + ": reach the gangway");
                Check(Reach(f, ShipLayout.PipCatchSpot, .2f), when + ": reach Pip's catch spot");
            }
            var open = Fill(ShipLayout.PlayerStart);
            All("start", open);
            // From everywhere anyone can get to on foot, you can get back to the gangway.
            foreach (var p in new[] { new Vector3(1.2f, ShipLayout.HoldFloorY, -2), new Vector3(0, ShipLayout.HoldFloorY, 9.8f), new Vector3(2.6f, ShipLayout.HoldFloorY, -8), new Vector3(-3.35f, 0, -6), new Vector3(3, ShipLayout.HoldFloorY, 5), new Vector3(0, 0, 10.5f), new Vector3(0, 0, -16.35f), new Vector3(-3, ShipLayout.QuarterdeckY, -16), new Vector3(-3.2f, 0, -8.3f), new Vector3(2.1f, 0, -8.5f) })
                Check(Reach(Fill(p), g, .2f), "way out from " + p);

            // With the cannon jammed in the port rail, the mast down and barrels heaped wherever they settle.
            foreach (var seed in Enumerable.Range(0, 12))
            {
                var settled = Settle(60, seed, out _);
                Func<float, float, float, bool> clutter = (x, y, z) =>
                {
                    if (y < -.5f || y > 1.2f) return true;
                    if (CannonRun.Touches(x, z, Body, 1)) return false;
                    foreach (var b in settled) if (!b.Overboard && Sq(x - b.Pos.x, z - b.Pos.y) < Sq2(b.Radius + Body)) return false;
                    return true;
                };
                All("late, cargo " + seed, Fill(ShipLayout.PlayerStart, clutter, (x, z) => FallenMast.TopAt(x, z, 0)));
            }
        }
        static float Sq(float a, float b) => a * a + b * b;
        static float Sq2(float a) => a * a;

        static void Spawns()
        {
            foreach (var z in Zones) foreach (var p in ShipLayout.SpawnPoints(z))
            {
                Check(Mathf.Abs(ShipSolids.FloorBelow(p.x, p.z, p.y + .05f) - p.y) < .02f, $"{z} {p} sits on a floor");
                Check(!ShipSolids.Inside(p + new Vector3(0, .4f, 0)), $"{z} {p} not in a wall");
            }
            var plan = new SpawnPlan(7);
            var visits = new Dictionary<string, HashSet<int>>(); var homes = new Dictionary<string, int>();
            for (int run = 0; run < 400; run++)
            {
                var ps = plan.Next(Things);
                Check(ps.Count == Things.Count, "everything spawns"); int moved = ps.Count(p => p.Zone != p.Item.Zone); Check(moved >= 2 && moved <= 6, moved + " things next door");
                foreach (var p in ps)
                {
                    if (p.Item.Id != "bell") Check(Vector3.Distance(ShipLayout.SpawnPoints(p.Zone)[p.Index], p.Point) < .45f && SpawnPlan.Suits(p.Item, p.Zone, ShipLayout.SpawnPoints(p.Zone)[p.Index]), p.Item.Id + " where it belongs");
                    if (run < 400)
                    {
                        if (!visits.TryGetValue(p.Item.Id, out var set)) visits[p.Item.Id] = set = new HashSet<int>();
                        if (p.Zone == p.Item.Zone) { set.Add(p.Index); homes[p.Item.Id] = homes.GetValueOrDefault(p.Item.Id) + 1; }
                    }
                    foreach (var c in Corners(p)) 
                    {
                        Check(!ShipSolids.Inside(new Vector3(c.x, p.Point.y + .1f, c.y)), $"{p.Item.Id} at {p.Point} clear of walls");
                        Check(p.Point.y > -1 || ShipLayout.Below(c.x, c.y), $"{p.Item.Id} at {p.Point} in its room");
                        Check(ShipSolids.FloorBelow(c.x, c.y, p.Point.y + .05f) > p.Point.y - .02f, $"{p.Item.Id} at {p.Point} not over a hole");
                    }
                    if (p.Point.y == 0)
                    {
                        foreach (var d in DeckCargo.All) Check(!Overlap(p, d.At, d.Radius), $"{p.Item.Id} at {p.Point} clear of cargo at {d.At.x},{d.At.y}");
                        for (float k = -.8f; k <= .81f; k += .1f)
                        { var a = (CannonRun.To - CannonRun.From).normalized; Check(!Overlap(p, new Vector2(CannonRun.From.x + a.x * k, CannonRun.From.z + a.z * k), .42f), $"{p.Item.Id} at {p.Point} clear of cannon"); }
                        Check(!Overlap(p, new Vector2(0, -3), ShipLayout.MastRadius), p.Item.Id + " clear of the mast");
                    }
                }
                for (int i = 0; i < ps.Count; i++) for (int j = i + 1; j < ps.Count; j++)
                    if (Mathf.Abs(ps[i].Point.y - ps[j].Point.y) < 1) Check(!Meets(ps[i], ps[j]), $"{ps[i].Item.Id} and {ps[j].Item.Id} apart");
            }
            foreach (var d in Things) if (d.Id != "bell") Check(homes.TryGetValue(d.Id, out int h) && h > 200, $"{d.Id} is mostly at home ({h} of 400)");
            foreach (var d in Things) if (d.Id != "bell") Check(visits[d.Id].Count == ShipLayout.SpawnPoints(d.Zone).Count(p => SpawnPlan.Suits(d, d.Zone, p)), $"{d.Id} visits every place ({visits[d.Id].Count}: {string.Join(' ', visits[d.Id])})");
            foreach (var d in DeckCargo.All)
            {
                Check(DeckPlan.Free(d.At.x, d.At.y, d.Radius - .02f), $"cargo at {d.At.x},{d.At.y} stands clear");
                Check(!CannonRun.Touches(d.At.x, d.At.y, d.Radius, 0), "cargo clear of the cannon");
            }
        }

        static Vector3 Ground(ItemDef d) => d.Id == "portrait" ? new Vector3(d.Bounds.x, d.Bounds.z, d.Bounds.y) : d.Bounds;
        internal static IEnumerable<Vector2> Corners(SpawnPlan.Place p)
        {
            float a = p.Yaw * Mathf.Deg2Rad, c = MathF.Cos(a), s = MathF.Sin(a); var b = Ground(p.Item);
            for (float u = -1; u <= 1; u += .5f) for (float v = -1; v <= 1; v += .25f)
            { float x = u * b.x * .5f, z = v * b.z * .5f; yield return new Vector2(p.Point.x + x * c + z * s, p.Point.z - x * s + z * c); }
        }
        static bool Overlap(SpawnPlan.Place p, Vector2 at, float r) => Corners(p).Any(c => Sq(c.x - at.x, c.y - at.y) < r * r);
        static bool Meets(SpawnPlan.Place a, SpawnPlan.Place b) => Corners(a).Any(c => Corners(b).Any(d => Sq(c.x - d.x, c.y - d.y) < .0025f));

        static void Loads()
        {
            float last = 0; for (float t = 0; t < 61; t += .1f) { float d = RaftRules.Drift01(t); Check(d >= last && d <= 1, "raft only drifts away"); last = d; }
            float Gap(float t) => -4f - (RaftRules.Place(t).x + 1.8f);
            Console.WriteLine($"gap from the ship's side to the raft: 0 s {Gap(0):0.0}, 12 s {Gap(12):0.0}, 25 s {Gap(25):0.0}, 40 s {Gap(40):0.0}, 45 s {Gap(45):0.0}, 60 s {Gap(60):0.0} m");
            Check(Gap(25) <= 2.05f, "heavy shoves reach until 25 s"); Check(Gap(40) <= 6 && Gap(40) > 2.5f, "big throws reach until 40 s");
            for (int l = 1; l <= RaftRules.Laden; l++) Check(RaftRules.Freeboard(l, 3) < RaftRules.Freeboard(l - 1, 3) && RaftRules.Freeboard(l, 3) >= .05f, "every load shows, none swamps it");
            Check(RaftRules.LoadOf(ItemCatalog.All) == RaftRules.Laden, "fully laden is the whole catalogue");
        }

        /// Cargo put aboard in any order, up to everything: on the boards, never through one another, out of the crew's
        /// way, and whatever stands on something stands properly.
        static void Cargo()
        {
            var rng = new Random(3); float tallest = 0, worstRest = 1; int most = 0, full = 0, poor = 0, placed = 0; double ups = 0;
            for (int run = 0; run < 1500; run++)
            {
                bool all = run % 2 == 0; var grid = new CargoGrid(); var put = new List<(ItemDef d, CargoGrid.Slot s, float w, float l)>(); int up = 0;
                foreach (var d in Things.OrderBy(_ => rng.Next()).Take(all ? 99 : rng.Next(3, 15)))
                {
                    var s = grid.Add(d);
                    float w = (s.Turned ? d.Bounds.z : d.Bounds.x) / 2, l = (s.Turned ? d.Bounds.x : d.Bounds.z) / 2;
                    Check(Mathf.Abs(s.X) + w <= 1.8f && Mathf.Abs(s.Z) + l <= 1.5f, d.Id + " on the boards");
                    foreach (var o in put)
                    {
                        bool apart = Mathf.Abs(s.X - o.s.X) >= w + o.w - .001f || Mathf.Abs(s.Z - o.s.Z) >= l + o.l - .001f || s.Y >= o.s.Y + o.d.Bounds.y - .001f || o.s.Y >= s.Y + d.Bounds.y - .001f;
                        Check(apart, $"{d.Id} not through {o.d.Id}");
                    }
                    Check(s.X + w <= CargoGrid.TightMinX + .001f || s.Z + l <= CargoGrid.CrewMinZ + .001f || s.Z - l >= CargoGrid.CrewMaxZ - .001f, d.Id + " leaves room for people");
                    if (s.Y > 0)
                    {
                        up++; int on = 0, n = 0;
                        for (float u = -.95f; u <= .96f; u += .1f) for (float v = -.95f; v <= .96f; v += .1f)
                        { n++; float x = s.X + u * w, z = s.Z + v * l; if (put.Any(o => Mathf.Abs(x - o.s.X) <= o.w && Mathf.Abs(z - o.s.Z) <= o.l && Mathf.Abs(o.s.Y + o.d.Bounds.y - s.Y) < .04f)) on++; }
                        float rest = on / (float)n; if (rest < worstRest) worstRest = rest;
                        if (rest < .45f) poor++; placed++; Check(rest > .25f, $"{d.Id} rests on something ({rest:0.00})");
                    }
                    tallest = Math.Max(tallest, s.Y + d.Bounds.y); put.Add((d, s, w, l));
                }
                if (all) { most = Math.Max(most, up); ups += up; full++; }
            }
            Console.WriteLine($"all {Things.Count} aboard: {ups / full:0.0} stacked on average, {most} at most, tallest {tallest:0.00} m, least of a base resting on something {worstRest:0.00}");
            Check(tallest < 2.1f, "no towers"); Check(poor * 200 < placed, $"hardly anything overhangs ({poor} of {placed} stacked)");
        }

        /// Pans and charts end up on the floor of their own room, never inside the furniture, and settle again on a restart.
        static void Loose()
        {
            var desk = Rect.MinMaxRect(-.86f, -15.16f, .86f, -14.34f); var room = Rect.MinMaxRect(-3.6f, -16.6f, 3.6f, -9.4f); int fell = 0;
            foreach (var hung in new[] { false, true }) foreach (var grip in new[] { .13f, .2f, .3f }) foreach (var floats in new[] { false, true })
            {
                var l = new LooseThing { Start = new Vector3(hung ? 2 : .3f, hung ? 1.55f : .84f, hung ? -12.5f : -14.7f), Top = hung ? default : desk, Room = room, Grip = grip, Floats = floats }; l.Reset();
                for (float t = 0; t < 60; t += 1 / 60f)
                {
                    ShipMotion.Tick(t, -1, 1); l.Step(1 / 60f, ShipMotion.Gravity);
                    Check(l.At.x >= -3.61f && l.At.x <= 3.61f && l.At.z >= -16.61f && l.At.z <= -9.39f && l.At.y >= 0 && l.At.y < 2, $"loose thing stays in its room: {l.At}"); Check(!ShipSolids.Inside(l.At + Vector3.up * .06f), $"loose thing not inside anything: {l.At}");
                }
                if (l.At.y < .5f) fell++; l.Reset(); Check(Vector3.Distance(l.At, l.Start) < 1e-4f && l.OnHook == hung, "back where it was");
            }
            Console.WriteLine($"loose things on the floor by 60 s: {fell} of 12"); Check(fell >= 8, "most of it comes down");
        }

        /// After the minute she goes on down: never a jump, never faster than anyone can swim, and the raft isn't flung about.
        static void Sinking()
        {
            const float dt = 1 / 60f; ShipMotion.Tick(60 - dt, -1, 1); float sea = ShipMotion.SeaLevel, fastest = 0, swing = 0, under = 0;
            Vector3 Raft(float t) { var r = RaftRules.Place(t); return ShipMotion.WorldToShip * new Vector3(r.x, ShipMotion.SeaLevel, r.z); }
            var last = Raft(60);
            for (float t = 60; t < 110; t += dt)
            {
                ShipMotion.Tick(t, -1, 1); float up = (ShipMotion.SeaLevel - sea) / dt; sea = ShipMotion.SeaLevel;
                Check(up >= -1e-2f && up < 2.2f, $"sea rises smoothly at {t:0.0}: {up:0.00} m/s"); var r = Raft(t);
                if (t > 60.1f && t < 70) { fastest = Math.Max(fastest, up); swing = Math.Max(swing, new Vector2(r.x - last.x, r.z - last.z).magnitude / dt); }
                last = r; float top = -99;
                foreach (var x in new[] { -4f, 4f }) foreach (var z in new[] { ShipLayout.SternAft, ShipLayout.DeckAft, ShipLayout.BowTip }) top = Math.Max(top, Vector3.Dot(ShipMotion.WorldUp, new Vector3(x, 4f, z)));
                if (under == 0 && sea > top) under = t;
            }
            Console.WriteLine($"after the minute: sea climbs at most {fastest:0.00} m/s in the leap, raft moves across the ship at most {swing:0.0} m/s, hull under at {under:0.0} s, sea ends {sea:0.0}");
            Check(fastest < 1.2f, "a swimmer rides it up"); Check(under > 68 && under < 95, "she goes under behind the haul"); Check(swing < 3.6f, "the raft stays catchable");
        }

        /// Every place floods when docs/ship-v2.md says, and in the right order. The rolling is averaged out over its 7.6 s.
        static void Flooding()
        {
            (float dry, float gone) Times(Vector3 p)
            {
                float dry = 99, gone = 99; bool below = p.y < -.5f;
                for (float t = 0; t <= 72; t += .5f)
                {
                    ShipMotion.Tick(t, -1, 1); float level = below ? ShipMotion.HoldWater : ShipMotion.SeaLevel, sum = 0; int n = 0;
                    for (float s = -3.8f; s <= 3.8f; s += .4f) { ShipMotion.Tick(t + s, -1, 1); sum += level - Vector3.Dot(p, ShipMotion.WorldUp); n++; }
                    float deep = sum / n; if (dry > 90 && deep > .05f) dry = t; if (gone > 90 && deep > 1.22f) gone = t;
                }
                return (dry, gone);
            }
            float f = ShipLayout.HoldFloorY, before = 0;
            foreach (var (name, p, starts, ends) in new[]
            {
                ("berth", new Vector3(0, f, 9), 5f, 30f), ("hold", new Vector3(0, f, 1.5f), 8f, 38f), ("store", new Vector3(.5f, f, -6), 14f, 44f), ("galley", new Vector3(0, 0, 9.5f), 39f, 48f),
                ("deck, port rail", new Vector3(-3.4f, 0, 2), 40f, 49f), ("deck, middle", new Vector3(1.5f, 0, 0), 51f, 62f), ("cabin", new Vector3(-2f, 0, -10), 61f, 99f), ("quarterdeck", new Vector3(0, ShipLayout.QuarterdeckY, -12), 66f, 99f),
            })
            {
                var (a, b) = Times(p); Console.WriteLine($"floods {name}: wet at {a:0.0} s (wanted {starts}), swimming at {b:0.0} s (wanted {ends})");
                Check(Mathf.Abs(a - starts) <= 4 || name == "quarterdeck" && a > 60, $"{name} starts flooding about {starts}: {a}"); Check(Mathf.Abs(b - ends) <= 4 || ends > 90 && b > 60, $"{name} is done for about {ends}: {b}");
                Check(a >= before - 1, name + " in order"); before = a;
            }
            foreach (var z in Zones) Console.WriteLine($"  flood at {z} spots, wet/swimming: " + string.Join("  ", ShipLayout.SpawnPoints(z).Select(p => { var (a, b) = Times(p); return $"({p.x:0.0},{p.z:0.0}) {a:0}/{b:0}"; })));
            for (float t = 0; t <= 60; t += .5f)
            {
                ShipMotion.Tick(t, -1, 1);
                Check(ShipMotion.HoldDepth(new Vector3(-2.1f, 0, -7.6f)) < .3f, "air at the aft hatch at " + t); Check(ShipMotion.HoldWater <= ShipMotion.SeaLevel + .02f, "the flood is never above the sea at " + t);
            }
        }

        static List<SlideBody> Settle(float until, int seed, out float hits)
        {
            var rng = new Random(seed); hits = 0;
            var l = DeckCargo.All.Select(d => new SlideBody { Pos = d.At, Radius = d.Radius, Friction = d.Friction * (1 + (float)rng.NextDouble() * .3f) }).ToList();
            const float dt = 1 / 60f;
            for (float t = 0; t < until; t += dt)
            {
                ShipMotion.Tick(t, -1, 1);
                var g = ShipMotion.Gravity; var flat = new Vector2(g.x, g.z);
                foreach (var b in l)
                {
                    if (t > 11) b.Loose = true;
                    b.Step(dt, flat);
                    if (b.Overboard) continue;
                    foreach (var o in l) if (o != b && !o.Overboard) b.Away(o.Pos, o.Radius);
                    if (t > 28) { float k = CannonRun.At(t - 28); if (CannonRun.Touches(b.Pos.x, b.Pos.y, b.Radius, k)) CannonPush.Clear(b, k); }
                    b.Keep();
                    Check(b.Overboard || Mathf.Abs(b.Pos.x) < 4 && b.Pos.y > -9 && b.Pos.y < 7, "cargo stays on deck");
                    hits = Mathf.Max(hits, b.Knock);
                }
            }
            return l;
        }

        static void Slides()
        {
            var l = Settle(12, 1, out _);
            var end = Settle(60, 1, out float hardest);
            Console.WriteLine("cargo at 60 s: " + string.Join(", ", end.Select(b => b.Overboard ? "overboard" : $"({b.Pos.x:0.0}, {b.Pos.y:0.0})")) + $"; hardest knock {hardest:0.0} m/s");
            for (float t = 12; t < 60; t += 6) Console.WriteLine($"  {t}: " + string.Join(", ", Settle(t, 1, out _).Select(b => b.Overboard ? "overboard" : $"({b.Pos.x:0.0}, {b.Pos.y:0.0})")));
            Check(CannonRun.At(5) == 1 && CannonRun.At(.3f) < .03f, "cannon rattles then arrives");
            for (float k = 0; k <= 1; k += .05f)
            {
                var c = CannonRun.From + (CannonRun.To - CannonRun.From) * k; var a = (CannonRun.To - CannonRun.From).normalized;
                foreach (var u in new[] { -1, 1 }) foreach (var v in new[] { -1, 1 })
                {
                    float x = c.x + a.x * u * .85f - a.z * v * .42f, z = c.z + a.z * u * .85f + a.x * v * .42f;
                    Check(DeckPlan.Free(x, z, 0f), $"cannon clear of the hatch and rails at {k:0.00}: {x:0.00},{z:0.00}");
                }
            }
        }

        static void Routes()
        {
            var to = new Vector3(-3.5f, 0, .9f); float worst = 0;
            for (float x = -3.4f; x <= 3.4f; x += .3f) for (float z = -8.5f; z <= 6.5f; z += .3f)
            {
                if (!DeckPlan.Free(x, z, .35f)) continue;
                var from = new Vector3(x, 0, z); var r = DeckPlan.Route(from, to); var p = from; float len = 0;
                foreach (var q in r) { Check(DeckPlan.ClearLine(p, q, .3f), $"Pip's route from {from} is clear"); len += Vector3.Distance(p, q); p = q; }
                Check(Vector3.Distance(p, to) < .01f, "route arrives"); worst = Mathf.Max(worst, len);
            }
            Console.WriteLine($"Pip's longest run to the gangway: {worst:0.0} m");
            foreach (var bad in new[] { new Vector3(0, 0, 2), new Vector3(9, 0, 9), new Vector3(0, 0, -3), new Vector3(3.2f, 0, -7), new Vector3(-2, 0, -6) }) Check(DeckPlan.Route(bad, to).Count > 0, "route from an odd spot");
        }

        static void Mast()
        {
            for (float s = 0; s < 4.3f; s += .1f) { var p = FallenMast.PointAt(s, 0); Check(p.x < -3.6f || DeckPlan.Free(p.x, p.z, .3f) || s < .4f, $"mast lies clear at {s:0.0}: {p}"); }
            var side = FallenMast.PointAt((4 - .45f * -FallenMast.Along.x) / -FallenMast.Along.x, 0); Check(side.z - .34f > ShipLayout.GangwayAft && side.z + FallenMast.DeckHalf < ShipLayout.GangwayFore, "through the gangway: " + side);
            for (float t = 43.25f; t <= 60; t += .25f)
            {
                ShipMotion.Tick(t, -1, 1); Time.time = t;
                var flat = FallenMast.PointAt(FallenMast.Length, 0);
                float lift = FallenMast.LiftFor(ShipSolids.SeaHeight(flat.x, flat.z)); var tip = FallenMast.PointAt(FallenMast.Length, lift);
                var raft = RaftRules.Place(t);
                float gap = tip.x - (raft.x + 1.8f);
                if (t == 44 || t == 48 || t == 51 || t == 56 || t == 60) Console.WriteLine($"mast at {t}: lift {lift:0} degrees, tip {tip}, raft edge {raft.x + 1.8f:0.0}, sea there {ShipSolids.SeaHeight(raft.x + 1.8f, raft.z):0.0}, gap {gap:0.0} m");
                Check(gap > 0f && gap < 4f, $"mast reaches towards the raft but not onto it at {t}: {gap:0.0}");
                Check(tip.z > raft.z - 1.5f && tip.z < raft.z + 1.5f, "mast points at the raft");
            }
            Time.time = 0;
        }

        // Rough speed-run sums: can the best of it be done in a minute, from any spread?
        static void Timing()
        {
            var plan = new SpawnPlan(11); float worstAll = 0, worstKeg = 0; float bell = 0;
            for (int i = 0; i < 200; i++)
            {
                float t = 0;
                foreach (var p in plan.Next(ItemCatalog.All))
                {
                    float d = FromGangway(p.Point);
                    float trip = d / 6f + d / (6f * p.Item.Speed) + .8f;
                    if (p.Item.Id == "keg") worstKeg = Mathf.Max(worstKeg, trip);
                    if (p.Item.Id == "bell") { bell = trip; continue; }
                    if (p.Item.Size == ItemSize.Heavy) continue;
                    t += p.Item.Size == ItemSize.Pocket ? trip * .3f : p.Item.Size == ItemSize.Small ? trip * .55f : trip;
                }
                worstAll = Mathf.Max(worstAll, t);
            }
            Console.WriteLine($"round trips at 6 m/s on the level: keg at worst {worstKeg:0.0} s, Bell {bell:0.0} s, everything but those two {worstAll:0} s at worst");
            Check(worstKeg < 25 && bell < 25, "heavy things can beat the 0:25 deadline");
        }
        static float FromGangway(Vector3 p)
        {
            var g = new Vector3(-3.5f, 0, .9f); float D(Vector3 a, Vector3 b) => Vector3.Distance(a, b);
            if (p.y < -1) return D(g, new Vector3(-1.4f, 0, 4)) + D(new Vector3(-1.4f, 0, 4), ShipLayout.HoldStairsTop) + 4.4f + D(ShipLayout.HoldStairsBottom, p);
            if (p.z < -9) return D(g, new Vector3(0, 0, -9)) + D(new Vector3(0, 0, -9), p);
            if (p.z > 7) return D(g, new Vector3(0, 0, 7)) + D(new Vector3(0, 0, 7), p);
            return D(g, p) * 1.15f;
        }
    }
}
