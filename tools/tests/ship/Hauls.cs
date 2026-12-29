using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Ahoy.Tests
{
    /// How much can be saved in sixty seconds? Walks the real layout with the real speeds, slope and wading rules,
    /// throw ranges, raft drift, lashings and carry rules. "Perfect" never aims, stumbles, slips or meets a jammed door.
    /// With 26 things aboard every order is too many to try, so perfect play is a beam search: what it finds can be done,
    /// and nothing it misses is ruled out for certain. Against an exhaustive search over ten things it is checked for how
    /// close it comes.
    static class Hauls
    {
        public sealed class Way { public float Pace, Pick, Throw, Reach; public bool Real; }
        // Numbers for people are estimates, to be corrected by watching some.
        static readonly Way Perfect = new Way { Pace = 1f, Pick = .12f, Throw = .3f, Reach = 1.5f };
        static readonly Way Strong = new Way { Pace = .85f, Pick = .45f, Throw = .9f, Reach = 1f, Real = true };
        static readonly Way Newcomer = new Way { Pace = .62f, Pick = .9f, Throw = 1.7f, Reach = .7f, Real = true };

        /// What-ifs, for choosing a remedy. One is the game as it is.
        struct If { public string Name; public float Knots, Range, Speed, Look; }
        static If _if = new If { Knots = 1, Range = 1, Speed = 1, Look = 1 };
        static float Free(ItemDef d) => SpawnPlan.Knot(d.Size) * _if.Knots;

        const int Drops = 10;
        static readonly Vector3[] Drop =
        {
            new Vector3(-3.5f, 0, .5f), new Vector3(-3.5f, 0, -3.2f), new Vector3(-3.5f, 0, 4.4f), new Vector3(-1.5f, 0, 1.8f), new Vector3(-1.5f, 0, 4f),
            new Vector3(0, 0, 6.6f), new Vector3(-3.4f, 0, -7.8f), new Vector3(-2.4f, 0, -1.4f), new Vector3(0, 0, 4.0f), new Vector3(-3.5f, ShipLayout.QuarterdeckY, -9.6f),
        };
        static readonly Vector3 HatchTop = new Vector3(0, 0, 3.95f), AftTop = new Vector3(-2.1f, 0, -7.95f), CabinDoor = new Vector3(0, 0, -8.7f), GalleyDoor = new Vector3(0, 0, 6.7f);
        static readonly Vector3 BerthDoor = new Vector3(0, ShipLayout.HoldFloorY, 6.6f), StoreDoor = new Vector3(-.9f, ShipLayout.HoldFloorY, -3.7f);

        // 0 deck, 2 cabin, 3 galley, 4 quarterdeck; below deck 1 hold, 5 berth, 6 store
        static int Room(Vector3 p) => p.y < -1 ? p.z > 6.6f ? 5 : p.z < -3.7f ? 6 : 1 : p.y > 2 ? 4 : p.z < ShipLayout.DeckAft ? 2 : p.z > ShipLayout.DeckFore ? 3 : 0;
        static bool Low(int room) => room == 1 || room > 4;
        static Vector3 Mouth(int room) => room == 2 ? CabinDoor : room == 4 ? ShipLayout.SternStairsBottom + new Vector3(0, 0, .4f) : GalleyDoor;

        /// Across the floor below deck, through the openings and past the foot of the fore stairs.
        static List<Vector3> LowWalk(Vector3 a, Vector3 b)
        {
            var p = new List<Vector3> { a }; int ra = Room(a), rb = Room(b);
            void Hold(Vector3 to)
            {
                var h = p[p.Count - 1];
                if ((h.z - .2f) * (to.z - .2f) < 0)
                {
                    float side = Math.Abs(h.x) > .3f ? MathF.Sign(h.x) : to.x < 0 ? -1 : 1, f = ShipLayout.HoldFloorY; bool aft = h.z > to.z;
                    p.Add(new Vector3(side * 1.5f, f, aft ? 3.6f : .1f)); p.Add(new Vector3(side * 1.5f, f, aft ? .1f : 3.6f));
                }
                p.Add(to);
            }
            if (ra == rb) { if (ra == 1) Hold(b); else p.Add(b); return p; }
            if (ra != 1) p.Add(ra == 5 ? BerthDoor : StoreDoor);
            if (rb == 1) { Hold(b); return p; }
            Hold(rb == 5 ? BerthDoor : StoreDoor); p.Add(b); return p;
        }

        /// The walk between two spots as corners, by whichever hatch is nearer.
        static Vector3[] Walk(Vector3 a, Vector3 b)
        {
            int ra = Room(a), rb = Room(b);
            if (Low(ra) && Low(rb)) return LowWalk(a, b).ToArray();
            if (Low(ra)) { var w = Shorter(Down(b, a, true), Down(b, a, false)); Array.Reverse(w); return w; }
            if (Low(rb)) return Shorter(Down(a, b, true), Down(a, b, false));
            return Above(a, b).ToArray();
        }
        static float Len(Vector3[] w) { float d = 0; for (int i = 1; i < w.Length; i++) d += Vector3.Distance(w[i - 1], w[i]); return d; }
        static Vector3[] Shorter(Vector3[] a, Vector3[] b) => Len(a) < Len(b) ? a : b;
        static Vector3[] Down(Vector3 a, Vector3 b, bool aft)
        {
            var p = Above(a, aft ? AftTop : HatchTop); p.Add(aft ? ShipLayout.AftStairsTop : ShipLayout.HoldStairsTop);
            p.AddRange(LowWalk(aft ? ShipLayout.AftStairsBottom : ShipLayout.HoldStairsBottom, b)); return p.ToArray();
        }
        static List<Vector3> Above(Vector3 a, Vector3 b)
        {
            var p = new List<Vector3> { a }; int ra = Room(a), rb = Room(b);
            if (ra != rb)
            {
                if (ra == 4) p.Add(ShipLayout.SternStairsTop);
                if (ra != 0) p.Add(Mouth(ra));
                p.AddRange(DeckPlan.Route(p[p.Count - 1], rb == 0 ? b : Mouth(rb)));
                if (rb == 4) p.Add(ShipLayout.SternStairsTop);
                if (rb != 0) p.Add(b);
            }
            else if (ra == 0) p.AddRange(DeckPlan.Route(a, b));
            else p.Add(b);
            return p;
        }

        static readonly Vector2[] Up = new Vector2[640]; static readonly float[] Flood = new float[640], Sea = new float[640], Reach = new float[640 * Drops];
        static void Prepare()
        {
            for (int i = 0; i < 640; i++)
            {
                float t = i * .1f; ShipMotion.Tick(t, -1, 1); Up[i] = new Vector2(ShipMotion.WorldUp.x, ShipMotion.WorldUp.z); Flood[i] = ShipMotion.HoldWater; Sea[i] = ShipMotion.SeaLevel;
                var r = RaftRules.Place(t + .7f); // it lands a moment later
                for (int d = 0; d < Drops; d++)
                {
                    float dx = Math.Max(0, Math.Abs(Drop[d].x - r.x) - 1.8f - .3f), dz = Math.Max(0, Math.Abs(Drop[d].z - r.z) - 1.5f - .3f);
                    Reach[i * Drops + d] = MathF.Sqrt(dx * dx + dz * dz) - .4f; // arms
                }
            }
        }
        static int At(float t) => Math.Clamp((int)(t * 10), 0, 639);

        static float Time(Vector3[] way, float t, float load, bool heavy, Way who, float skip)
        {
            float start = t;
            for (int i = 1; i < way.Length; i++)
            {
                float dx = way[i].x - way[i - 1].x, dz = way[i].z - way[i - 1].z, d = MathF.Sqrt(dx * dx + dz * dz);
                if (d < 1e-3f) continue;
                var up = Up[At(t)]; var dir = new Vector2(dx / d, dz / d);
                float v = (heavy ? 5.5f : 7f) * load * who.Pace * _if.Speed * DeckFooting.SlopeFactor(dir, up);
                float feet = (way[i].y + way[i - 1].y) / 2;
                float deep = (feet < -.5f ? Flood[At(t)] : Sea[At(t)]) - feet - (way[i].x * up.x + way[i].z * up.y);
                v = deep > 1.22f ? Math.Min(v, 4.6f * load) : v * Mathf.Lerp(1, .55f, Mathf.InverseLerp(.35f, 1.15f, deep));
                if (skip > 0 && i == way.Length - 1) d = Math.Max(0, d - skip);
                if (who.Real && t > RunClock.DoorJams && (way[i - 1].z + 8.85f) * (way[i].z + 8.85f) < 0 && feet > -.5f && feet < 1) t += way[i].z < -8.85f ? 2.2f : .9f;
                t += d / v;
                if (t > 63) return 99;
            }
            return t - start;
        }

        // ---- perfect play

        static int Bits(int m) => System.Numerics.BitOperations.PopCount((uint)m);

        /// Everything a pair of hands and three pockets can hold at once.
        static List<int> MakeHands(ItemDef[] things)
        {
            var l = new List<int> { 0 }; int n = things.Length;
            for (int i = 0; i < n; i++) if (things[i].Hands > 0) l.Add(1 << i);
            for (int i = 0; i < n; i++) for (int j = i + 1; j < n; j++) if (things[i].Hands == 1 && things[j].Hands == 1) l.Add(1 << i | 1 << j);
            var pocket = things.Select((d, i) => (d, i)).Where(x => x.d.Hands == 0).Select(x => 1 << x.i).ToArray();
            foreach (var p in pocket) foreach (var h in l.ToArray()) l.Add(h | p);
            return l.OrderByDescending(Bits).ToList();
        }

        /// How dear a thing is to fetch: its share of the walk to the rail and back, and the knot.
        static float Cost(SpawnPlan.Place p) =>
            p.Item.Hands == 0 ? .3f : Len(Walk(p.Point, Drop[0])) * (1 + 1 / p.Item.Speed) / 7f * p.Item.Hands / 2f + Free(p.Item) + .4f;

        static Vector3[][] Ways(List<SpawnPlan.Place> places, bool pip, out int nodes)
        {
            int n = places.Count, start = n + Drops; nodes = start + 1; var pos = new Vector3[nodes];
            for (int i = 0; i < n; i++) pos[i] = places[i].Point;
            for (int d = 0; d < Drops; d++) pos[n + d] = Drop[d];
            pos[start] = pip ? ShipLayout.PipCatchSpot : ShipLayout.PlayerStart;
            var way = new Vector3[nodes * nodes][]; for (int a = 0; a < nodes; a++) for (int b = 0; b < start; b++) if (a != b) way[a * nodes + b] = Walk(pos[a], pos[b]);
            return way;
        }

        struct Step { public int Had, Held, At; public float T, Rank; }

        /// Good routes for the whole lot, keeping the most promising after each thing picked up. What it finds can be done.
        /// weigh: how much to prefer having the dear things behind you.
        static int Beam(List<SpawnPlan.Place> places, bool pip, float weigh, int width, float[] soonest)
        {
            var who = Perfect; int n = places.Count, best = 0; var way = Ways(places, pip, out int nodes);
            var item = places.Select(p => p.Item).ToArray(); var cost = places.Select(Cost).ToArray(); float far = pip ? 2.4f : 0;
            var now = new List<Step> { new Step { At = nodes - 1, T = far } }; var next = new Dictionary<(int, int, int), Step>(); var spread = new List<Step>();
            void Pace(int held, out float load, out bool heavy, out int busy)
            { load = 1; heavy = false; busy = 0; for (int i = 0; i < n; i++) if ((held >> i & 1) != 0) { load = Math.Min(load, item[i].Speed); heavy |= item[i].Size == ItemSize.Heavy; busy += item[i].Hands; } }
            for (int layer = 0; layer <= n && now.Count > 0; layer++)
            {
                // Everyone may first go and throw some of it over.
                spread.Clear();
                foreach (var s in now)
                {
                    spread.Add(s); if (s.Held == 0) continue; Pace(s.Held, out float load, out bool heavy, out _);
                    if (!heavy)
                    {
                        // Over the side with the last armful: by the mast, or a running jump while the raft is near.
                        float at = s.T + Time(way[s.At * nodes + n], s.T, load, false, who, 0);
                        if (at < 58.8f && (at > 43 || Reach[At(at) * Drops] < 5.5f)) best = Math.Max(best, Bits(s.Had));
                    }
                    for (int d = 0; d < Drops; d++)
                    {
                        float at = s.T + Time(way[s.At * nodes + n + d], s.T, load, heavy, who, 0); if (at > 60) continue;
                        int left = s.Held; float then = at;
                        for (int i = 0; i < n; i++) if ((left >> i & 1) != 0 && Reach[At(then) * Drops + d] <= item[i].ThrowRange * _if.Range + far) { left &= ~(1 << i); then += who.Throw; }
                        if (left != s.Held && then <= 60) spread.Add(new Step { Had = s.Had, Held = left, At = n + d, T = then });
                    }
                }
                next.Clear();
                foreach (var s in spread)
                {
                    int sure = Bits(s.Had & ~s.Held); best = Math.Max(best, sure); soonest[sure] = Math.Min(soonest[sure], s.T);
                    Pace(s.Held, out float load, out bool heavy, out int busy);
                    for (int i = 0; i < n; i++)
                    {
                        if ((s.Had >> i & 1) != 0 || item[i].Hands > 0 && busy + item[i].Hands > 2) continue;
                        float at = s.T + (way[s.At * nodes + i] == null ? 0 : Time(way[s.At * nodes + i], s.T, load, heavy, who, who.Reach)) + who.Pick + Free(item[i]); if (at > 60) continue;
                        var k = (s.Had | 1 << i, s.Held | 1 << i, i); if (next.TryGetValue(k, out var o) && o.T <= at) continue;
                        float rank = at; for (int j = 0; j < n; j++) { if ((k.Item1 >> j & 1) == 0) rank += cost[j] * weigh; if ((k.Item2 >> j & 1) != 0) rank += cost[j] * .5f; }
                        next[k] = new Step { Had = k.Item1, Held = k.Item2, At = i, T = at, Rank = rank };
                    }
                }
                now = next.Values.OrderBy(s => s.Rank).Take(width).ToList();
            }
            return best;
        }

        /// Soonest that a few things can all be on the raft, trying everything. pip: fetch him first, for the longer reach he gives.
        static float Exact(List<SpawnPlan.Place> places, bool pip, Way who)
        {
            var things = places.Select(p => p.Item).ToArray(); var hands = MakeHands(things); int n = things.Length, H = hands.Count, full = 1 << n; var way = Ways(places, pip, out int nodes);
            var hand = new Dictionary<int, int>(); for (int h = 0; h < H; h++) hand[hands[h]] = h;
            var T = new float[(long)full * H * nodes]; Array.Fill(T, 99f); int none = hand[0]; float far = pip ? 2.4f : 0, best = 99f;
            T[(long)none * nodes + nodes - 1] = far;
            for (int m = 0; m < full; m++) for (int h = 0; h < H; h++)
            {
                int c = hands[h]; if ((c & ~m) != 0) continue;
                float load = 1; bool heavy = false; int busy = 0;
                for (int i = 0; i < n; i++) if ((c >> i & 1) != 0) { load = Math.Min(load, things[i].Speed); heavy |= things[i].Size == ItemSize.Heavy; busy += things[i].Hands; }
                for (int k = 0; k < nodes; k++)
                {
                    float t = T[((long)m * H + h) * nodes + k]; if (t > 60) continue;
                    if (m == full - 1 && c == 0) best = Math.Min(best, t);
                    if (c != 0) for (int d = 0; d < Drops; d++)
                    {
                        float at = k == n + d ? t : t + Time(way[k * nodes + n + d], t, load, heavy, who, 0); if (at > 60) continue;
                        int left = c; float then = at;
                        for (int i = 0; i < n; i++) if ((c >> i & 1) != 0 && Reach[At(then) * Drops + d] <= things[i].ThrowRange * _if.Range + far) { left &= ~(1 << i); then += who.Throw; }
                        if (left == c || then > 60) continue;
                        ref float o = ref T[((long)m * H + hand[left]) * nodes + n + d]; if (then < o) o = then;
                    }
                    for (int i = 0; i < n; i++)
                    {
                        if ((m >> i & 1) != 0 || things[i].Hands > 0 && busy + things[i].Hands > 2) continue;
                        float at = t + Time(way[k * nodes + i], t, load, heavy, who, who.Reach) + who.Pick + Free(things[i]); if (at > 60) continue;
                        ref float o = ref T[((long)(m | 1 << i) * H + hand[c | 1 << i]) * nodes + i]; if (at < o) o = at;
                    }
                }
            }
            return best;
        }

        // ---- people

        /// Someone who takes what is quickest from where they stand, as far as they can tell, and gets it to the raft.
        static int Person(List<SpawnPlan.Place> places, Way who, float muddle, float miss, float look, bool pip, Random rng, string crew = "", bool passing = false)
        {
            var left = places.ToDictionary(p => p.Item, p => p.Point); var at = ShipLayout.PlayerStart; float t = 0; int saved = 0, rolls = 0; bool raw = muddle > .5f; var seen = new HashSet<int> { 0 };
            if (raw) t = 1.5f; // looks about
            if (pip) { t += Time(Walk(at, ShipLayout.PipCatchSpot), t, 1, false, who, 0) + 2.2f; at = ShipLayout.PipCatchSpot; }
            var toFetch = crew.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();
            while (t < 57 && (left.Count > 0 || toFetch.Count > 0))
            {
                // The crew: straight away, or when they are close by and otherwise before it gets late.
                if (toFetch.Count > 0)
                {
                    var (who2, there) = toFetch.Select(c => (c, Time(Walk(at, Post(c)), t, 1, false, who, 1f))).OrderBy(x => x.Item2).First();
                    if (!passing || there < 1.8f || t + there > Late(who2))
                    {
                        toFetch.Remove(who2); if (t + there > 56) continue;
                        t += there + (who2 == "pip" ? 2.2f : who2 == "oda" ? 1.2f : .9f) + who.Pick; at = Post(who2); if (who2 == "pip") pip = true; Fetched++;
                        if (seen.Add(Room(at))) t += look;
                        continue;
                    }
                }
                (float cost, List<ItemDef> set, float end, Vector3 pos, bool ok) pick = (99, null, 0, default, false);
                var ways = Enumerable.Range(0, Drops).ToArray();
                foreach (var a in left.Keys)
                {
                    if (a.Id == "bell" && raw) continue; // the heaviest thing aboard, at the bottom of the ship
                    if (left[a].y < -1 && Flood[At(t)] - left[a].y - (left[a].x * Up[At(t)].x + left[a].z * Up[At(t)].y) > (raw ? .9f : 1.3f)) continue; // people don't go down into that
                    var tries = new List<List<ItemDef>> { new List<ItemDef> { a } };
                    foreach (var b in left.Keys) if (b != a && a.Hands + b.Hands <= 2 && Room(left[b]) == Room(left[a])) tries.Add(new List<ItemDef> { a, b });
                    if (!raw) foreach (var two in tries.Where(l => l.Count == 2).ToList()) foreach (var c in left.Keys) if (c.Hands == 0 && !two.Contains(c) && Room(left[c]) == Room(left[a])) tries.Add(new List<ItemDef>(two) { c });
                    foreach (var set in tries)
                    {
                        float now = t, load = 1; var here = at; bool heavy = false;
                        foreach (var i in set) { now += Time(Walk(here, left[i]), now, load, false, who, who.Reach) + who.Pick + Free(i); here = left[i]; load = Math.Min(load, i.Speed); heavy |= i.Size == ItemSize.Heavy; }
                        float range = set.Min(i => i.ThrowRange); int d0 = -1; float fin = 99;
                        foreach (int d in ways)
                        {
                            if (raw && d > 2) continue; // goes to the rail
                            float w = now + Time(Walk(here, Drop[d]), now, load, heavy, who, 0);
                            if (w < 60 && w < fin && Reach[At(w) * Drops + d] <= (pip ? range + 2 : range) * (range > 6 ? .85f : 1)) { fin = w; d0 = d; }
                        }
                        if (d0 < 0) continue;
                        fin += who.Throw * set.Count; float cost = (fin - t) / set.Count * (1 + muddle * (float)rng.NextDouble());
                        if (cost < pick.cost) pick = (cost, set, fin, Drop[d0], true);
                    }
                }
                if (!pick.ok) { if (toFetch.Count == 0) break; passing = false; continue; }
                t = pick.end; at = pick.pos;
                if (seen.Add(Room(left[pick.set[0]]))) t += look; // things move from run to run, so the first time in they look round
                while (rolls < RunClock.BigRolls.Length && t > RunClock.BigRolls[rolls]) { rolls++; if (rng.NextDouble() < muddle) t += 1.3f; }
                foreach (var i in pick.set) { left.Remove(i); if (t < 60 && rng.NextDouble() > miss) saved++; }
            }
            return saved;
        }

        static Vector3 Post(string who) => who == "pip" ? ShipLayout.PipCatchSpot : who == "oda" ? PostMind.PumpSpot : PostMind.TableSpot;
        /// When a player who knows the ship stops putting it off: the mast, the water, the door.
        static float Late(string who) => who == "pip" ? 30f : who == "oda" ? 28f : 26f;
        [ThreadStatic] static int Fetched;

        /// What the crew cost: things saved with nobody fetched, one and two, by the same people on the same shuffles.
        static void Crew(int shuffles)
        {
            var plan = new SpawnPlan(5); var all = Enumerable.Range(0, shuffles).Select(_ => plan.Next(ItemCatalog.All)).ToList(); const int goes = 3;
            foreach (var crew in new[] { "", "pip", "oda", "doc", "pip oda", "pip doc", "oda doc", "pip oda doc" }) foreach (bool passing in new[] { false, true })
            {
                if (crew == "" && passing) continue;
                int a = 0, b = 0, got = 0; int[] low = { 99, 99 }, high = { 0, 0 }; var gate = new object();
                System.Threading.Tasks.Parallel.For(0, all.Count, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 2 }, k =>
                {
                    for (int g = 0; g < goes; g++)
                    {
                        Fetched = 0; int n = Person(all[k], Newcomer, 1f, .2f, 1.4f, false, new Random(k * 100 + g), crew, passing), s = Person(all[k], Strong, .25f, .06f, .7f, false, new Random(k * 100 + g + 50), crew, passing);
                        lock (gate) { a += n; b += s; got += Fetched; low[0] = Math.Min(low[0], n); high[0] = Math.Max(high[0], n); low[1] = Math.Min(low[1], s); high[1] = Math.Max(high[1], s); }
                    }
                });
                float N = all.Count * goes; int size = crew.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
                Console.WriteLine($"CREW {size} [{(crew == "" ? "nobody" : crew)}{(crew == "" ? "" : passing ? ", in passing" : ", first thing")}]: newcomer {a / N:0.0} ({low[0]}-{high[0]}), strong {b / N:0.0} ({low[1]}-{high[1]}); fetched {got / (N * 2):0.00} of {size}");
            }
        }

        public static void Run(Action<bool, string> check)
        {
            Prepare(); Crew(8); if (Environment.GetEnvironmentVariable("HAULS") == "crew") return; var plan = new SpawnPlan(5); bool deep = Environment.GetEnvironmentVariable("HAULS") == "deep"; int whole = ItemCatalog.All.Count;
            var all = Enumerable.Range(0, deep ? 100 : 12).Select(_ => plan.Next(ItemCatalog.All)).ToList();
            Measure(all, out float novice, out float strong, out int most);
            if (Environment.GetEnvironmentVariable("WHATIF") != null)
                foreach (var w in new[]
                {
                    new If { Name = "nothing lashed down", Knots = 0, Range = 1, Speed = 1, Look = 1 },
                    new If { Name = "as the game is, for people who know where everything is", Knots = 1, Range = 1, Speed = 1 },
                    new If { Name = "three fifths of the throwing range", Knots = 1, Range = .6f, Speed = 1, Look = 1 },
                    new If { Name = "range three quarters, speeds down a tenth", Knots = 1, Range = .75f, Speed = .9f, Look = 1 },
                    new If { Name = "speeds down a tenth", Knots = 1, Range = 1, Speed = .9f, Look = 1 },
                    new If { Name = "three quarters of the throwing range", Knots = 1, Range = .75f, Speed = 1, Look = 1 },
                }) { _if = w; Measure(all.Take(8).ToList(), out _, out _, out _); }
            _if = new If { Knots = 1, Range = 1, Speed = 1, Look = 1 };
            Target(novice >= 5 && novice <= 8, $"a newcomer saves 5-8 ({novice:0.0})"); Target(strong >= 11 && strong <= 14, $"a strong player saves 11-14 ({strong:0.0})");
            Target(most < whole, $"nobody can save everything on any of these {all.Count} shuffles, as far as the beam search finds (best {most} of {whole})");
            // Round trips for the table in docs/gameplay.md, from the port rail and back with one small thing.
            foreach (var z in new[] { Zone.Deck, Zone.Mast, Zone.Galley, Zone.Stern, Zone.Hold, Zone.Berth, Zone.Store })
            {
                float Trip(Way w) => ShipLayout.SpawnPoints(z).Average(p => { float t = 5; t += Time(Walk(Drop[0], p), t, 1, false, w, w.Reach) + w.Pick; return t + Time(Walk(p, Drop[0]), t, 1, false, w, 0) + w.Throw - 5; });
                Console.WriteLine($"round trip to {z}: strong {Trip(Strong):0.0} s, newcomer {Trip(Newcomer):0.0} s");
            }
            foreach (var w in new[] { Strong, Newcomer })
            {
                var b = ItemCatalog.Get("bell"); float t = Time(Walk(ShipLayout.PlayerStart, ShipLayout.BellSpot), 0, 1, false, w, w.Reach) + w.Pick + Free(b), back = Time(Walk(ShipLayout.BellSpot, Drop[0]), t, b.Speed, true, w, 0);
                Console.WriteLine($"the Bell: untied at {t:0.0} s, {back:0.0} s to the rail, over the side at {t + back + w.Throw:0.0} s");
            }
            float apart = 0;
            foreach (var p in all.Take(4))
            {
                var some = p.OrderByDescending(Cost).Take(10).ToList(); var soon = new float[27]; Array.Fill(soon, 99f); foreach (float w in Weighs) Beam(some, false, w, Width, soon);
                float exact = Exact(some, false, Perfect); apart = Math.Max(apart, soon[10] - exact); check(soon[10] >= exact - .05f, "no route beats the exhaustive search");
            }
            Console.WriteLine($"beam search against trying everything, the ten dearest things on four shuffles: at worst {apart:0.0} s slower"); check(apart < 3, "the beam search comes close");
            check(novice > 2, "a newcomer saves something");
        }

        /// Balance, not correctness: reported apart so it is neither hidden among the passes nor mistaken for a bug.
        static void Target(bool met, string what) => Console.WriteLine((met ? "TARGET met: " : "TARGET MISSED: ") + what);

        static readonly float[] Weighs = { 0f, .5f, 1f }; const int Width = 1200;

        static void Measure(List<List<SpawnPlan.Place>> all, out float novice, out float strong, out int most)
        {
            int N = ItemCatalog.All.Count + 1; var rng = new Random(2); float a0 = 0, b0 = 0; int top = 0;
            int[] nov = new int[N], str = new int[N], found = new int[N]; var sum = new float[N]; var got = new int[N]; var gate = new object();
            System.Threading.Tasks.Parallel.ForEach(all, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 4 }, p =>
            {
                var soon = new float[N]; Array.Fill(soon, 99f); int b = 0;
                foreach (float w in Weighs) foreach (bool pip in new[] { false, true }) b = Math.Max(b, Beam(p, pip, w, Width, soon));
                lock (gate) { found[b]++; top = Math.Max(top, b); for (int i = 0; i < N; i++) if (soon[i] < 90) { sum[i] += soon[i]; got[i]++; } }
            });
            const int goes = 10; var tally = new object();
            System.Threading.Tasks.Parallel.For(0, all.Count, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 4 }, k =>
            {
                var r = new Random(k + 2);
                for (int g = 0; g < goes; g++) { int a = Person(all[k], Newcomer, 1f, .2f, 1.4f * _if.Look, false, r), b = Person(all[k], Strong, .25f, .06f, .7f * _if.Look, g % 2 == 0, r); lock (tally) { a0 += a; b0 += b; nov[a]++; str[b]++; } }
            });
            novice = a0 / (all.Count * goes); strong = b0 / (all.Count * goes); most = top;
            string Spread(int[] c) => string.Join(" ", c.Select((v, i) => (v, i)).Where(x => x.v > 0).Select(x => $"{x.i}:{x.v * 100f / c.Sum():0}%"));
            string T(int i) => got[i] > 0 ? $"{sum[i] / got[i]:0}" : "never";
            Console.WriteLine($"HAULS {_if.Name ?? "as the game is"}, {all.Count} shuffles: newcomer {novice:0.0} [{Spread(nov)}], strong {strong:0.0} [{Spread(str)}], perfect [{Spread(found)}]; has 8, 12, 16, 20 aboard at {T(8)}, {T(12)}, {T(16)}, {T(20)} s");
        }
    }
}
