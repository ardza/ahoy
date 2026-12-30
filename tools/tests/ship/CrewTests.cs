using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = System.Random;

namespace Ahoy.Tests
{
    /// Oda, Doc and Pip: who may come, how they get to the raft, and where they sit.
    static class CrewTests
    {
        static Action<bool, string> _check;
        static void Check(bool ok, string what) => _check(ok, what);

        public static void Run(Action<bool, string> check) { _check = check; Places(); Mustered(); Seats(); Posts(); Asking(); PipJumps(); Journeys(); Barrels(); Orders(); Garbage(); }

        const float Dt = 1 / 30f;

        /// The ship going down with nobody at the controls: tilt, door, mast, loose cargo and raft as the game moves them.
        public sealed class Ship
        {
            public readonly CrewWorld W = new CrewWorld { Playing = true }; public float T; public bool Door = true; readonly SinkVariant _v; readonly List<SlideBody> _cargo = new List<SlideBody>(); bool _jammed, _burst; readonly Random _rng;
            public Ship(SinkVariant v, int seed, float from, bool cargo = true)
            {
                _v = v; _rng = new Random(seed);
                if (cargo) foreach (var p in DeckCargo.All) _cargo.Add(new SlideBody { Pos = p.At, Radius = p.Radius, Friction = p.Friction * (1 + .3f * (float)_rng.NextDouble()) });
                T = 0; while (T < from) Step(null); T = Math.Max(T, from);
                Look();
            }
            void Look()
            {
                ShipMotion.Tick(T, _v.List, _v.Trim); Time.time = T + 3;
                W.MastFalling = T >= RunClock.MastFalls && T < RunClock.MastFalls + 1.05f; W.MastDown = T >= RunClock.MastFalls + 1.05f; W.Playing = T >= 0;
                if (W.MastDown) { var f = FallenMast.PointAt(FallenMast.Length, 0); W.Lift = Mathf.MoveTowards(W.Lift, FallenMast.LiftFor(ShipSolids.SeaHeight(f.x, f.z)), 20 * Dt); W.Perch = FallenMast.PointAt(4, 0); }
                W.DoorShut = Door && _jammed && !_burst;
                var r = RaftRules.Place(T); r.y = ShipSolids.SeaHeight(r.x, r.z) + .2f; W.Raft = r; for (int i = 0; i < CrewPlaces.Most; i++) W.Seats[i] = r + RaftRules.CrewSeat(i);
                W.RollerCount = 0; foreach (var b in _cargo) if (!b.Overboard) W.Rollers[W.RollerCount++] = new Roller { At = b.Pos, Speed = b.Vel, Radius = b.Radius };
            }
            public void Step(params CrewMind[] crew)
            {
                T += Dt; var g = ShipMotion.Gravity; crew ??= Array.Empty<CrewMind>();
                foreach (var b in _cargo)
                {
                    b.Loose = T > RunClock.BigRolls[0]; if (!b.Loose || b.Overboard) continue; b.Step(Dt, new Vector2(g.x, g.z)); if (b.Overboard) continue;
                    foreach (var o in _cargo) if (o != b && !o.Overboard) b.Away(o.Pos, o.Radius);
                    if (T > RunClock.CannonLoose && CannonRun.Touches(b.Pos.x, b.Pos.y, b.Radius, CannonRun.At(T - RunClock.CannonLoose))) CannonPush.Clear(b, CannonRun.At(T - RunClock.CannonLoose));
                    if (W.MastDown) { FallenMast.Locate(b.Pos.x, b.Pos.y, 0, out float s, out float side); float need = FallenMast.DeckHalf + b.Radius; if (s > -b.Radius && Math.Abs(side) < need) { var a = FallenMast.Along; float p = (need - Math.Abs(side)) * Mathf.Sign(side); b.Pos = new Vector2(b.Pos.x + a.z * p, b.Pos.y - a.x * p); b.Vel = Vector2.zero; } }
                    foreach (var c in crew) if (c.Afoot && c.Now.At.y > -.4f && c.Now.At.y < .75f) b.Away(new Vector2(c.Now.At.x, c.Now.At.z), .34f);
                    b.Keep();
                }
                if (T > RunClock.DoorJams + .3f && !_jammed) _jammed = !crew.Any(c => c.Now.At.y > -.5f && Math.Abs(c.Now.At.x) < 1.25f && Math.Abs(c.Now.At.z + 9.05f) < .75f && c.Afoot);
                if (T > 60) _burst = true;
                Look();
                foreach (var c in crew)
                {
                    c.Tick(W, Dt); if (c.ForcesDoor) _burst = true;
                    if (c.Struck >= 0) { int n = 0; foreach (var b in _cargo) if (!b.Overboard && n++ == c.Struck) b.Vel *= -.3f; }
                }
            }
        }

        static PostMind Make(bool oda, CrewPlaces p) => oda ? PostMind.Oda(p) : PostMind.Doc(p);

        /// The first solid someone standing here has their body in, or null.
        static string InWall(Vector3 p, CrewWorld w, float r)
        {
            foreach (var s in ShipSolids.All) if (s.Bottom < p.y + 1.5f && s.Covers(p.x, p.z, r) && s.TopAt(p.x, p.z) > p.y + .5f) return s.Name;
            float mx = p.x, mz = p.z + 3; if (p.y > -.5f && p.y < ShipSolids.StumpHeight && MathF.Sqrt(mx * mx + mz * mz) < r + ShipLayout.MastRadius) return "the mast";
            if (w.DoorShut && p.y > -.5f && Math.Abs(p.z + 9.05f) < r && Math.Abs(p.x) < .75f) return "the shut door";
            return null;
        }

        static void Places()
        {
            var ids = new[] { "oda", "doc", "pip" }; var rng = new Random(4);
            for (int run = 0; run < 3000; run++)
            {
                var p = new CrewPlaces(); int room = run % 2 == 0 ? 3 : 2; p.Clear(4 - room); var has = new Dictionary<string, int>();
                for (int i = 0; i < 14; i++)
                {
                    var id = ids[rng.Next(3)]; int what = rng.Next(12);
                    if (what < 6)
                    {
                        bool could = has.ContainsKey(id) || has.Count < room; Check(p.Open(id) == could, "says whether there is room"); bool got = p.Claim(id, out int at); Check(got == could, "a claim works exactly when there is room");
                        if (got) { Check(at >= 0 && at < room && (!has.TryGetValue(id, out int old) || old == at), "the same place if asked twice"); has[id] = at; } else Check(at == -1, "no place");
                    }
                    else if (what < 11) { p.Free(id); has.Remove(id); }
                    else { p.Clear(4 - room); has.Clear(); }
                    Check(has.Count <= room && has.Values.Distinct().Count() == has.Count, "never two in one place"); Check(p.Full == (has.Count == room), "full when every place is taken");
                }
            }
        }

        static void Mustered()
        {
            var seen = new HashSet<int>();
            for (int a = 0; a < 9; a++) { Check(CrewPlaces.Away(a, 1) == -1, "alone, everyone is aboard"); int away = CrewPlaces.Away(a, 2); Check(away >= 0 && away < 3 && away != CrewPlaces.Away(a + 1, 2), "for two, one is away, and another next time"); seen.Add(away); }
            Check(seen.Count == 3, "each of them is away sometimes");
            for (int away = 0; away < 3; away++)
            {
                var places = new CrewPlaces(); places.Clear(2); var pip = new PipMind(places); var all = new CrewMind[] { pip, PostMind.Oda(places), PostMind.Doc(places) }; var ship = new Ship(SinkVariant.All[0], 3, 1);
                for (int i = 0; i < 3; i++) { all[i].Away = i == away; all[i].Restart(); }
                ship.W.CaptainCount = 1; var spots = new[] { ShipLayout.PipCatchSpot, PostMind.PumpSpot, PostMind.TableSpot };
                for (int i = 0; i < 3; i++) { bool sent = i == 0 ? pip.Ask(ship.W, spots[0]) : ((PostMind)all[i]).Send(); Check(sent == (i != away), all[i].Id + " can be saved exactly when aboard the ship"); }
                while (ship.T < 60) { ship.W.Captains[0] = new CaptainView { At = spots[away], FreeArms = true, Forward = new Vector3(0, 0, 1) }; ship.Step(all); Check(all[away].Now.Phase == CrewPhase.Gone && all.All(c => c.Now.Phase != CrewPhase.Refusing), "nobody is found who can't come"); }
                Check(all.Count(c => c.Aboard) == 2, "both of the others are saved"); all[away].Away = false; places.Clear(); foreach (var c in all) c.Restart(); ShipMotion.Tick(0, -1, 1); Time.time = 0; Check(all.All(c => c.CanCome), "and back to three alone");
            }
        }

        static void Seats()
        {
            foreach (var all in new[] { new[] { RaftRules.CrewSeat(0), RaftRules.CrewSeat(1), RaftRules.CaptainSeat(0), RaftRules.CaptainSeat(1) }, new[] { RaftRules.CrewSeat(0), RaftRules.CrewSeat(1), RaftRules.CrewSeat(2), RaftRules.CaptainSeat(0) } }) SeatsOf(all);
        }

        static void SeatsOf(Vector3[] all)
        {
            const float h = RaftRules.SeatHalf;
            for (int i = 0; i < 4; i++)
            {
                for (int j = i + 1; j < 4; j++) Check(Vector3.Distance(all[i], all[j]) >= 2 * h - .001f, $"seats {i} and {j} apart");
                Check(all[i].x - h > CargoGrid.TightMinX && all[i].x + h < CargoGrid.CrewMaxX && all[i].z - h > CargoGrid.CrewMinZ && all[i].z + h < CargoGrid.CrewMaxZ, $"seat {i} inside the strip the cargo keeps clear");
                Check(all[i].x + h < ShipLayout.RaftSize.x / 2 && Math.Abs(all[i].z) + h < ShipLayout.RaftSize.y / 2, $"seat {i} on the boards");
            }
        }

        static void Posts()
        {
            var plan = new SpawnPlan(17); float near = 9; var which = "";
            foreach (var post in new[] { PostMind.PumpSpot, PostMind.TableSpot })
            {
                Check(Math.Abs(ShipSolids.FloorBelow(post.x, post.z, post.y + .1f) - post.y) < .01f, $"post {post} stands on a floor");
                Check(InWall(post, new CrewWorld(), .08f) == null, $"post {post} not in {InWall(post, new CrewWorld(), .08f)}"); // close up to the work: the models are slimmer than their solids
            }
            for (int run = 0; run < 400; run++) foreach (var p in plan.Next(ItemCatalog.All)) foreach (var post in new[] { PostMind.PumpSpot, PostMind.TableSpot })
                if (Math.Abs(p.Point.y - post.y) < 1) foreach (var c in ShipTests.Corners(p)) { float d = MathF.Sqrt((c.x - post.x) * (c.x - post.x) + (c.y - post.z) * (c.y - post.z)); if (d < near) { near = d; which = $"{p.Item.Id} at {p.Point}"; } }
            Console.WriteLine($"nearest anything is ever put to Oda or Doc: {near:0.00} m ({which})"); Check(near > .25f, $"nothing is put down inside them ({near:0.00})");
            // Nobody has to clear a barrel out of the way first: a captain, 0.6 m wide, can walk straight from the door to her and to the pump side of her.
            int blocked = 0; var worst = ""; var from = new Vector2(0f, ShipLayout.StoreFore - .2f); var to = new Vector2(PostMind.PumpSpot.x, PostMind.PumpSpot.z);
            for (int run = 0; run < 2000; run++) foreach (var p in plan.Next(ItemCatalog.All)) if (p.Item.Hands == 2 && Math.Abs(p.Point.y - PostMind.PumpSpot.y) < 1)
            {
                var at = new Vector2(p.Point.x, p.Point.z); var way = to - from; float along = Mathf.Clamp01(((at.x - from.x) * way.x + (at.y - from.y) * way.y) / (way.x * way.x + way.y * way.y));
                float gap = (at - (from + way * along)).magnitude - Math.Max(p.Item.Bounds.x, p.Item.Bounds.z) * .5f; if (gap < .32f) { blocked++; worst = $"{p.Item.Id} at {p.Point}"; }
            }
            Check(blocked == 0, $"the way to Oda is clear ({blocked}, {worst})");
            foreach (bool oda in new[] { true, false })
            {
                float chest = 99, head = 99; var m = Make(oda, new CrewPlaces());
                for (float t = 0; t < 90; t += .1f) { ShipMotion.Tick(t, -1, 1); Time.time = t; if (chest > 90 && m.Deep > PostMind.Chest) chest = t; if (head > 90 && m.Deep > PostMind.Head) head = t; }
                Console.WriteLine($"{m.Id}: water over the chest at {chest:0.0} s, over the head at {head:0.0} s"); if (oda) Check(chest > 42 && chest < 50, "Oda can be sent until about 0:46");
            }
        }

        static void Asking()
        {
            var places = new CrewPlaces(); var oda = PostMind.Oda(places); var doc = PostMind.Doc(places); var pip = new PipMind(places); var ship = new Ship(SinkVariant.All[0], 1, 2, false);
            Check(oda.Send() && doc.Send() && pip.Ask(ship.W, ShipLayout.PipCatchSpot) && pip.Now.Seat == 2 && places.Full, "one captain can bring all three"); places.Clear(2); oda.Reset(); doc.Reset(); pip.Reset(); // two captains from here on
            void Run(float s) { for (float t = 0; t < s; t += Dt) ship.Step(oda, doc, pip); }
            Run(1); Check(oda.Now.Phase == CrewPhase.Working && oda.CanCome && doc.CanCome && pip.CanCome, "everyone can be asked at first");
            // On deck right over her head doesn't count as near.
            ship.W.CaptainCount = 1; ship.W.Captains[0] = new CaptainView { At = new Vector3(2, 0, -4), FreeArms = true }; Run(.5f); Check(oda.Now.Phase == CrewPhase.Working, "Oda doesn't call through the deck");
            ship.W.Captains[0].At = new Vector3(0, -2.8f, -4.5f); Run(.1f); Check(oda.Now.Phase == CrewPhase.Calling, "Oda calls to a captain in the store");
            Check(oda.Send() && oda.Now.Phase == CrewPhase.Turning && oda.Now.Seat == 0 && !oda.CanCome, "Oda sets off"); Check(!oda.Send(), "and can't be sent twice");
            Check(doc.Send() && doc.Now.Seat == 1, "Doc too"); Check(places.Full && !pip.CanCome && !pip.Hears(ShipLayout.PipCatchSpot) && !pip.Ask(ship.W, ShipLayout.PipCatchSpot), "then there is no catching Pip");
            ship.W.Captains[0].At = ShipLayout.PipCatchSpot; int said = 0; var was = pip.Now.Phase;
            for (int i = 0; i < 300; i++) { ship.Step(oda, doc, pip); if (pip.Now.Phase == CrewPhase.Refusing && was != CrewPhase.Refusing) said++; Check(pip.Now.Phase != CrewPhase.Waving, "no waving for help that can't come"); was = pip.Now.Phase; }
            Check(said == 1, $"Pip says there's no room once ({said})");
            doc.Lose(); Check(pip.CanCome && doc.Now.Phase == CrewPhase.Gone && !doc.Coming && !doc.Send(), "a lost place is free again, and Doc doesn't come back");
            Check(pip.Ask(ship.W, ShipLayout.PipCatchSpot) && pip.Now.Phase == CrewPhase.Dropping && pip.Now.Seat == 1, "so Pip can have it");
            // Two captains at once, one place left.
            places.Clear(2); oda.Reset(); doc.Reset(); pip.Reset(); oda.Send(); bool a = doc.Send(), b = pip.Ask(ship.W, ShipLayout.PipCatchSpot); Check(a && !b, "only the first of two captains gets the last place");
            places.Clear(2); oda.Reset(); doc.Reset(); pip.Reset(); Check(oda.CanCome && doc.CanCome && pip.CanCome && oda.Now.Seat == -1 && oda.Now.At.x == PostMind.PumpSpot.x, "a restart puts everyone back");
            // The third at their post, asked in the same instant the last place went.
            pip.Ask(ship.W, ShipLayout.PipCatchSpot); doc.Send(); Check(!oda.Send() && oda.Now.Phase == CrewPhase.Refusing, "Oda says no"); ship.W.CaptainCount = 0; Run(2); Check(oda.Now.Phase == CrewPhase.Working, "and goes back to work");
        }

        static void PipJumps()
        {
            foreach (bool caught in new[] { true, false }) foreach (float at in new[] { 5f, 20f, 38f })
            {
                var pip = new PipMind(new CrewPlaces()); var ship = new Ship(SinkVariant.All[0], 3, at); ship.W.CaptainCount = 2;
                ship.W.Captains[0] = new CaptainView { At = new Vector3(3, 0, 3), FreeArms = true, Forward = new Vector3(0, 0, 1) }; ship.W.Captains[1] = new CaptainView { At = ShipLayout.PipCatchSpot + new Vector3(.4f, 0, 0), FreeArms = caught, Forward = new Vector3(0, 0, -1) };
                Check(pip.Ask(ship.W, ship.W.Captains[1].At), "Pip hears"); var seen = new HashSet<CrewPhase>(); int who = -1; float t0 = ship.T;
                while (ship.T < t0 + 20 && !pip.Aboard) { ship.Step(pip); seen.Add(pip.Now.Phase); if (pip.Catcher >= 0) who = pip.Catcher; }
                Check(pip.Aboard, $"Pip gets there from {at}"); Check(seen.Contains(CrewPhase.Caught) == caught && seen.Contains(CrewPhase.Heap) != caught, "caught or not"); if (caught) Check(who == 1, "by the captain underneath him");
                Console.WriteLine($"Pip asked at {at:0}, {(caught ? "caught" : "missed")}: aboard after {ship.T - t0:0.0} s");
            }
            // Left up there, the mast throws him down; full or not decides whether he can be helped.
            foreach (bool full in new[] { true, false })
            {
                var places = new CrewPlaces(); var pip = new PipMind(places); places.Clear(2); if (full) { places.Claim("oda", out _); places.Claim("doc", out _); }
                var ship = new Ship(SinkVariant.All[0], 3, 40); while (ship.T < 46) ship.Step(pip); Check(pip.Now.Phase == CrewPhase.Winded, "thrown down, winded"); Check(pip.CanCome == !full && pip.Ask(ship.W, pip.Now.At) == !full, "helped up only if there's a place");
                if (full) continue; float t0 = ship.T; while (ship.T < t0 + 20 && !pip.Aboard) ship.Step(pip); Check(pip.Aboard, "and then he's off");
            }
        }

        /// Sent at every second, under every sinking, with the loose cargo falling out several ways.
        static void Journeys()
        {
            var phases = new int[32];
            foreach (bool oda in new[] { true, false })
            {
                float slowest = 0; int down = 0, trips = 0, swam = 0, dived = 0, waited = 0; var table = new SortedDictionary<int, float>();
                foreach (var v in SinkVariant.All) for (int start = 0; start < 60; start++) for (int seed = 0; seed < 5; seed++)
                {
                    var p = new CrewPlaces(); var m = Make(oda, p); var ship = new Ship(v, seed * 31 + start, start); string tag = $"{m.Id} sent at {start}, {v.Name}, cargo {seed}";
                    if (!m.CanCome) { Check(m.Deep >= PostMind.Chest, tag + ": only water stops them"); continue; }
                    Check(m.Send(), tag + " sets off"); trips++; var was = m.Now; bool wet = false, over = false, wait = false; string wall = null; string leap = ""; float jump = 0, fast = 0, flight = 0;
                    while (ship.T < start + 45 && m.Coming)
                    {
                        ship.Step(m); var n = m.Now; float moved = Vector3.Distance(n.At, was.At);
                        if (n.Phase != CrewPhase.Seated && n.Phase != CrewPhase.Gone) { if (n.Phase == CrewPhase.Jumping) flight = Math.Max(flight, moved); else if (moved > jump) { jump = moved; leap = $"{was.Phase} {was.At} to {n.Phase} {n.At}"; } }
                        if (n.Phase == CrewPhase.Running && was.Phase == n.Phase) fast = Math.Max(fast, n.Speed);
                        if (n.Phase == CrewPhase.Down && was.Phase != n.Phase) down++; wet |= n.Phase == CrewPhase.Swimming; wait |= n.Phase == CrewPhase.Waiting && n.At.z < -9; over |= n.Phase == CrewPhase.Swimming && !ShipSolids.OverHull(n.At, .5f);
                        phases[(int)n.Phase]++;
                        if (m.Afoot || n.Phase == CrewPhase.Swimming) { var hit = Vector3.Distance(n.At, oda ? PostMind.PumpSpot : PostMind.TableSpot) < .35f ? null : InWall(n.At, ship.W, .2f); if (hit == null && n.At.y > -.4f && n.At.y < 1 && ship.T > RunClock.CannonLoose && CannonRun.Touches(n.At.x, n.At.z, .25f, CannonRun.At(ship.T - RunClock.CannonLoose))) hit = "the loose cannon"; if (hit != null) wall ??= $"{hit} at {n.At} at {ship.T:0.0}"; if (n.Phase != CrewPhase.Swimming && n.At.y > -.4f && !ShipLayout.AftHatch.Contains(new Vector2(n.At.x, n.At.z))) Check(n.At.y > -.05f, tag + " stands on the deck"); }
                        if (T(ship.T) % 5 == 0 && float.IsNaN(n.At.x + n.At.y + n.At.z + n.Yaw)) Check(false, tag + " is somewhere");
                        was = n;
                    }
                    float took = ship.T - start; slowest = Math.Max(slowest, took); if (wet) swam++; if (over) dived++; if (wait) waited++;
                    Check(m.Aboard && m.Now.Seat == 0, $"{tag} gets aboard (ended {m.Now.Phase} at {m.Now.At} after {took:0.0} s)"); Check(wall == null, $"{tag} keeps out of {wall}"); Check(flight < .65f, $"{tag} leaps in one arc ({flight:0.00} m in a frame)"); /* the raft can drop into a trough under a leap, and they follow it down */ Check(jump < .36f, /* a step up of under .3 is taken at once, and running adds .17 */ $"{tag} never jumps about ({jump:0.00} m in a frame, {leap})");
                    Check(took < 24, $"{tag} isn't stuck ({took:0.0} s)"); if (v.Ready) table[start] = Math.Max(table.GetValueOrDefault(start), took);
                }
                Console.WriteLine($"{(oda ? "Oda" : "Doc")}: {trips} journeys, slowest {slowest:0.0} s, sat down {down} times, waded into swimming {swam}, swam outside the hull {dived}, waited at the door {waited}; slowest by when sent: " + string.Join(" ", table.Where(k => k.Key % 5 == 0 || k.Key > 40 && k.Key % 2 == 0).Select(k => $"{k.Key}:{k.Value:0.0}")));
            }
            int T(float t) => (int)(t * 30);
        }

        /// Barrels thrown straight at someone crossing the deck, one after another.
        static void Barrels()
        {
            int down = 0; float slowest = 0;
            for (int k = 0; k < 200; k++)
            {
                var rng = new Random(k); var m = Make(k % 2 == 0, new CrewPlaces()); var ship = new Ship(SinkVariant.All[0], k, 5, false); m.Send(); var was = m.Now.Phase; var b = new Roller { At = new Vector2(9, 9), Radius = .36f }; float t0 = ship.T;
                while (ship.T < t0 + 45 && m.Coming)
                {
                    if (m.Afoot && m.Now.At.y > -.1f && m.Now.At.z > -8.5f && Math.Abs(b.At.x) > 4.5f) { float a = (float)rng.NextDouble() * 6.28f; b.At = new Vector2(m.Now.At.x + 2 * MathF.Sin(a), m.Now.At.z + 2 * MathF.Cos(a)); b.Speed = new Vector2(-5 * MathF.Sin(a), -5 * MathF.Cos(a)); }
                    b.At += b.Speed * Dt; if ((b.At - new Vector2(m.Now.At.x, m.Now.At.z)).magnitude > 2.5f) b.At = new Vector2(9, 9);
                    ship.T += Dt; ShipMotion.Tick(ship.T, -1, 1); ship.W.Rollers[0] = b; ship.W.RollerCount = 1; m.Tick(ship.W, Dt); if (m.Struck == 0) b.At = new Vector2(9, 9);
                    if (m.Now.Phase == CrewPhase.Down && was != CrewPhase.Down) down++; was = m.Now.Phase;
                    if (m.Afoot) { var hit = Vector3.Distance(m.Now.At, k % 2 == 0 ? PostMind.PumpSpot : PostMind.TableSpot) < .35f ? null : InWall(m.Now.At, ship.W, .2f); Check(hit == null, $"dodging keeps {m.Id} out of {hit} at {m.Now.At}"); }
                }
                Check(m.Aboard, $"{m.Id} gets there through a hail of barrels ({m.Now.Phase} at {m.Now.At})"); slowest = Math.Max(slowest, ship.T - t0);
            }
            Console.WriteLine($"200 crossings with a barrel thrown at them the whole way: sat down {down} times, slowest {slowest:0.0} s"); Check(down > 40, "barrels do sit people down");
        }

        /// Every order of asking for two or three of them at different times, with people lost on the way.
        static void Orders()
        {
            var rng = new Random(9); int most = 0, runs = 0;
            for (int run = 0; run < 300; run++, runs++)
            {
                var places = new CrewPlaces(); int room = run / 4 % 2 == 0 ? 3 : 2; places.Clear(4 - room); var oda = PostMind.Oda(places); var doc = PostMind.Doc(places); var pip = new PipMind(places); var all = new CrewMind[] { oda, doc, pip }; var ship = new Ship(SinkVariant.All[run % 4], run, 0);
                var when = all.Select(_ => (float)rng.NextDouble() * 50).ToArray(); int lose = rng.Next(5); float loseAt = (float)rng.NextDouble() * 55, restart = rng.Next(6) == 0 ? (float)rng.NextDouble() * 50 : 99; ship.W.CaptainCount = 1;
                while (ship.T < 85)
                {
                    ship.W.Captains[0] = new CaptainView { At = ShipLayout.PipCatchSpot, FreeArms = true, Forward = new Vector3(0, 0, 1) };
                    for (int i = 0; i < 3; i++) if (ship.T >= when[i] && ship.T < when[i] + 1.5f) { if (i == 2) pip.Ask(ship.W, ship.W.Captains[0].At); else ((PostMind)all[i]).Send(); }
                    if (lose < 3 && ship.T >= loseAt && all[lose].Coming) { all[lose].Lose(); lose = 9; }
                    if (ship.T >= restart) { restart = 99; places.Clear(4 - room); foreach (var c in all) c.Reset(); Check(!places.Full && all.All(c => c.Now.Seat < 0 && !c.Coming), "a restart forgets everything"); }
                    ship.Step(all);
                    int holding = all.Count(c => c.Now.Seat >= 0); most = Math.Max(most, holding); Check(holding <= room, "never more on the way or aboard than there is room for"); Check(all.Where(c => c.Now.Seat >= 0).Select(c => c.Now.Seat).Distinct().Count() == holding, "each in their own place");
                    foreach (var c in all) { Check(!(c.Coming || c.Aboard) || c.Now.Seat >= 0, c.Id + " has a place if on the way"); if (places.Full && c.Now.Seat < 0) Check(!c.CanCome, c.Id + " can't be asked when it's full"); }
                }
                Check(all.All(c => !c.Coming), "everyone has ended up somewhere by 1:25: " + string.Join(", ", all.Select(c => c.Id + " " + c.Now.Phase)));
            }
            Console.WriteLine($"{runs} runs with everyone asked at random times: at most {most} with a place");
        }

        static void Garbage()
        {
            var places = new CrewPlaces(); var doc = PostMind.Doc(places); var ship = new Ship(SinkVariant.All[0], 1, 1); var w = ship.W; w.CaptainCount = 1; long before = 0;
            for (int i = 0; i < 400; i++) { if (i == 200) before = GC.GetAllocatedBytesForCurrentThread(); doc.Tick(w, Dt); }
            long made = GC.GetAllocatedBytesForCurrentThread() - before; Check(made < 256, $"working makes {made} bytes of garbage");
            doc.Send(); for (int i = 0; i < 40; i++) doc.Tick(w, Dt); before = GC.GetAllocatedBytesForCurrentThread(); for (int i = 0; i < 60; i++) doc.Tick(w, Dt); made = GC.GetAllocatedBytesForCurrentThread() - before; Check(made < 256, $"walking makes {made} bytes of garbage");
        }
    }
}
