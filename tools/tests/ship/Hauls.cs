using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Ahoy.Tests
{
    /// How much can be saved in sixty seconds? Walks the real layout with the real speeds, slope and wading rules,
    /// throw ranges, raft drift and carry rules. "Perfect" is an exhaustive search over every order of picking up and
    /// throwing, by someone who never aims, stumbles, slips or meets a jammed door: nobody can beat it.
    static class Hauls
    {
        public sealed class Way { public float Pace, Pick, Throw, Reach; public bool Real; }
        // Numbers for people are estimates, to be corrected by watching some.
        static readonly Way Perfect = new Way { Pace = 1f, Pick = .12f, Throw = .3f, Reach = 1.5f };
        static readonly Way Strong = new Way { Pace = .85f, Pick = .45f, Throw = .9f, Reach = 1f, Real = true };
        static readonly Way Newcomer = new Way { Pace = .62f, Pick = .9f, Throw = 1.7f, Reach = .7f, Real = true };

        /// What-ifs, for choosing a remedy. Zero and one are the game as it is.
        struct If { public string Name; public float Loose, LooseBig, Range, Speed; }
        static If _if = new If { Range = 1, Speed = 1 };
        static float Free(ItemDef d) => d.Hands == 2 ? _if.LooseBig : d.Hands == 1 ? _if.Loose : 0;

        const int Drops = 9;
        static readonly Vector3[] Drop =
        {
            new Vector3(-3.5f, 0, .5f), new Vector3(-3.5f, 0, -3.2f), new Vector3(-3.5f, 0, 4.4f), new Vector3(-1.5f, 0, 1.8f), new Vector3(-1.5f, 0, 4f),
            new Vector3(0, 0, 6.6f), new Vector3(0, 0, -4.6f), new Vector3(-2.4f, 0, -1.4f), new Vector3(0, 0, 4.0f),
        };
        static readonly Vector3 HatchTop = new Vector3(0, 0, 3.95f), CabinDoor = new Vector3(0, 0, -4.7f), GalleyDoor = new Vector3(0, 0, 6.7f);

        static int Room(Vector3 p) => p.y < -1 ? 1 : p.y > 2 ? 4 : p.z < ShipLayout.DeckAft ? 2 : p.z > ShipLayout.DeckFore ? 3 : 0;
        static Vector3 Mouth(int room) => room == 1 ? HatchTop : room == 2 ? CabinDoor : room == 4 ? ShipLayout.SternStairsBottom + new Vector3(0, 0, .4f) : GalleyDoor;

        /// The walk between two spots as corners.
        static Vector3[] Walk(Vector3 a, Vector3 b)
        {
            var p = new List<Vector3> { a }; int ra = Room(a), rb = Room(b);
            if (ra != rb)
            {
                if (ra == 1) p.Add(ShipLayout.HoldStairsBottom); if (ra == 4) p.Add(ShipLayout.SternStairsTop);
                if (ra != 0) p.Add(Mouth(ra));
                var to = rb == 0 ? b : Mouth(rb);
                p.AddRange(DeckPlan.Route(p[p.Count - 1], to));
                if (rb == 1) p.Add(ShipLayout.HoldStairsBottom); if (rb == 4) p.Add(ShipLayout.SternStairsTop);
                if (rb != 0) p.Add(b);
            }
            else if (ra == 0) p.AddRange(DeckPlan.Route(a, b));
            else p.Add(b);
            return p.ToArray();
        }

        static readonly Vector2[] Up = new Vector2[640]; static readonly float[] Flood = new float[640], Reach = new float[640 * Drops];
        static void Prepare()
        {
            for (int i = 0; i < 640; i++)
            {
                float t = i * .1f; ShipMotion.Tick(t, -1, 1); Up[i] = new Vector2(ShipMotion.WorldUp.x, ShipMotion.WorldUp.z); Flood[i] = ShipMotion.HoldWater;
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
                if (feet < -.5f)
                {
                    float deep = Flood[At(t)] - feet - (way[i].x * up.x + way[i].z * up.y);
                    v = deep > 1.22f ? Math.Min(v, 4.6f * load) : v * Mathf.Lerp(1, .55f, Mathf.InverseLerp(.35f, 1.15f, deep));
                }
                if (skip > 0 && i == way.Length - 1) d = Math.Max(0, d - skip);
                if (who.Real && t > RunClock.DoorJams && way[i - 1].z * 0 == 0 && (way[i - 1].z + 4.85f) * (way[i].z + 4.85f) < 0 && feet > -.5f && feet < 1) t += way[i].z < -4.85f ? 2.2f : .9f;
                t += d / v;
                if (t > 63) return 99;
            }
            return t - start;
        }

        // ---- the perfect run

        static readonly ItemDef[] Things = ItemCatalog.All.ToArray();
        static readonly List<int> Hands = MakeHands();
        static List<int> MakeHands()
        {
            var l = new List<int> { 0 }; int n = Things.Length;
            for (int i = 0; i < n; i++) if (Things[i].Hands > 0) l.Add(1 << i);
            for (int i = 0; i < n; i++) for (int j = i + 1; j < n; j++) if (Things[i].Hands == 1 && Things[j].Hands == 1) l.Add(1 << i | 1 << j);
            var pocket = Things.Select((d, i) => (d, i)).Where(x => x.d.Hands == 0).Select(x => 1 << x.i).ToArray();
            foreach (var p in pocket) foreach (var h in l.ToArray()) l.Add(h | p);
            return l.OrderByDescending(Bits).ToList();
        }
        static int Bits(int m) => System.Numerics.BitOperations.PopCount((uint)m);

        /// Most things that can be on the raft. pip: fetch him first, for the longer reach he gives the raft.
        static int Best(List<SpawnPlan.Place> places, bool pip, Way who, out bool bell, out float[] soonest)
        {
            soonest = new float[13]; Array.Fill(soonest, 99f); int n = Things.Length, nodes = n + Drops + 1, H = Hands.Count, start = nodes - 1, full = 1 << n;
            var pos = new Vector3[nodes]; foreach (var p in places) pos[Array.IndexOf(Things, p.Item)] = p.Point;
            for (int d = 0; d < Drops; d++) pos[n + d] = Drop[d]; pos[start] = pip ? ShipLayout.PipCatchSpot : ShipLayout.PlayerStart;
            var way = new Vector3[nodes * nodes][]; for (int a = 0; a < nodes; a++) for (int b = 0; b < start; b++) if (a != b) way[a * nodes + b] = Walk(pos[a], pos[b]);
            var hand = new Dictionary<int, int>(); for (int h = 0; h < H; h++) hand[Hands[h]] = h;
            var T = new float[full * H * nodes]; Array.Fill(T, 99f); int none = hand[0];
            T[(0 * H + none) * nodes + start] = pip ? 2.4f : 0;
            float far = pip ? 2.4f : 0; int best = 0; bell = false; int bellBit = 1 << Array.FindIndex(Things, d => d.Id == "bell");
            for (int m = 0; m < full; m++) for (int h = 0; h < H; h++)
            {
                int c = Hands[h]; if ((c & ~m) != 0) continue;
                float load = 1; bool heavy = false; int busy = 0;
                for (int i = 0; i < n; i++) if ((c >> i & 1) != 0) { load = Math.Min(load, Things[i].Speed); heavy |= Things[i].Size == ItemSize.Heavy; busy += Things[i].Hands; }
                for (int k = 0; k < nodes; k++)
                {
                    float t = T[(m * H + h) * nodes + k]; if (t > 60) continue;
                    int sure = Bits(m) - Bits(c); if (t < soonest[sure]) soonest[sure] = t; if (sure > best || sure == best && (m & ~c & bellBit) != 0) { best = sure; bell = (m & ~c & bellBit) != 0; }
                    if (c != 0 && !heavy)
                    {
                        // Over the side with the last armful: by the mast, or a running jump while the raft is near.
                        float at = k == n ? t : t + Time(way[k * nodes + n], t, load, false, who, 0);
                        if (at < 58.8f && (at > 43 || Reach[At(at) * Drops] < 5.5f) && Bits(m) > best) { best = Bits(m); bell = (m & bellBit) != 0; }
                    }
                    if (c != 0) for (int d = 0; d < Drops; d++)
                    {
                        float at = k == n + d ? t : t + Time(way[k * nodes + n + d], t, load, heavy, who, 0); if (at > 60) continue;
                        int left = c; float then = at;
                        for (int i = 0; i < n; i++) if ((c >> i & 1) != 0 && Reach[At(then) * Drops + d] <= Things[i].ThrowRange * _if.Range + far) { left &= ~(1 << i); then += who.Throw; }
                        if (left == c || then > 60) continue;
                        ref float o = ref T[(m * H + hand[left]) * nodes + n + d]; if (then < o) o = then;
                    }
                    for (int i = 0; i < n; i++)
                    {
                        if ((m >> i & 1) != 0) continue;
                        int hn = Things[i].Hands; if (hn > 0 && busy + hn > 2) continue;
                        float at = t + Time(way[k * nodes + i], t, load, heavy, who, who.Reach) + who.Pick + Free(Things[i]); if (at > 60) continue;
                        ref float o = ref T[((m | 1 << i) * H + hand[c | 1 << i]) * nodes + i]; if (at < o) o = at;
                    }
                }
            }
            return best;
        }

        // ---- people

        /// Someone who takes what is quickest from where they stand, as far as they can tell, and gets it to the raft.
        static int Person(List<SpawnPlan.Place> places, Way who, float muddle, float miss, bool pip, Random rng)
        {
            var left = places.ToDictionary(p => p.Item, p => p.Point); var at = ShipLayout.PlayerStart; float t = 0; int saved = 0, rolls = 0; float drownedHold = 38;
            if (muddle > .5f) t = 1.5f; // looks about
            if (pip) { t += Time(Walk(at, ShipLayout.PipCatchSpot), t, 1, false, who, 0) + 2.2f; at = ShipLayout.PipCatchSpot; }
            while (t < 57 && left.Count > 0)
            {
                (float cost, List<ItemDef> set, float end, Vector3 pos, bool ok) pick = (99, null, 0, default, false);
                foreach (var a in left.Keys.ToList())
                {
                    if (a.Id == "bell" && muddle > .5f) continue; // the heaviest thing aboard, at the bottom of the ship
                    if (left[a].y < -1 && t > drownedHold) continue;
                    var tries = new List<List<ItemDef>> { new List<ItemDef> { a } };
                    if (a.Hands < 2) foreach (var b in left.Keys) if (b != a && b.Hands < 2 && Room(left[b]) == Room(left[a])) tries.Add(new List<ItemDef> { a, b });
                    foreach (var set in tries)
                    {
                        float now = t, load = 1; var here = at; bool heavy = false;
                        foreach (var i in set) { now += Time(Walk(here, left[i]), now, load, false, who, who.Reach) + who.Pick + Free(i); here = left[i]; load = Math.Min(load, i.Speed); heavy |= i.Size == ItemSize.Heavy; }
                        float far = set.Max(i => 12 - i.ThrowRange); float range = 12 - far; int d0 = -1; float fin = 99;
                        for (int d = 0; d < 3; d++) { float w = now + Time(Walk(here, Drop[d]), now, load, heavy, who, 0); if (w < 60 && w < fin && Reach[At(w) * Drops + d] <= (pip ? range + 2 : range) * (who.Real && range > 6 ? .85f : 1)) { fin = w; d0 = d; } }
                        if (d0 < 0) continue;
                        fin += who.Throw * set.Count; float cost = (fin - t) / set.Count * (1 + muddle * (float)rng.NextDouble());
                        if (cost < pick.cost) pick = (cost, set, fin, Drop[d0], true);
                    }
                }
                if (!pick.ok) break;
                t = pick.end; at = pick.pos;
                while (rolls < 4 && t > RunClock.BigRolls[rolls]) { rolls++; if (rng.NextDouble() < muddle) t += 1.3f; }
                foreach (var i in pick.set) { left.Remove(i); if (t < 60 && rng.NextDouble() > miss) saved++; }
            }
            return saved;
        }

        public static void Run(Action<bool, string> check)
        {
            Prepare(); var plan = new SpawnPlan(5); var all = Enumerable.Range(0, 40).Select(_ => plan.Next(ItemCatalog.All)).ToList();
            Measure(all, out float novice, out float strong, out int top);
            if (Environment.GetEnvironmentVariable("WHATIF") != null)
                foreach (var w in new[]
                {
                    new If { Name = "big things take 2 s to cut loose", LooseBig = 2, Range = 1, Speed = 1 },
                    new If { Name = "big 3 s, small 1 s", LooseBig = 3, Loose = 1, Range = 1, Speed = 1 },
                    new If { Name = "big 4 s, small 1.5 s", LooseBig = 4, Loose = 1.5f, Range = 1, Speed = 1 },
                    new If { Name = "half the throwing range", Range = .5f, Speed = 1 },
                    new If { Name = "speeds down a fifth", Range = 1, Speed = .8f },
                    new If { Name = "half range, speeds down a fifth, big 2 s", LooseBig = 2, Range = .5f, Speed = .8f },
                }) { _if = w; Measure(all.Take(10).ToList(), out _, out _, out _); }
            _if = new If { Range = 1, Speed = 1 };
            Target(novice >= 4 && novice <= 6, $"a newcomer saves 4-6 ({novice:0.0})"); Target(strong >= 7 && strong <= 9, $"a strong player saves 7-9 ({strong:0.0})"); Target(top < 12, $"even a perfect route leaves something behind ({top} of 12)");
            check(novice > 2, "a newcomer saves something");
        }

        /// Balance, not correctness: reported apart so it is neither hidden among the passes nor mistaken for a bug.
        static void Target(bool met, string what) => Console.WriteLine((met ? "TARGET met: " : "TARGET MISSED: ") + what);

        static void Measure(List<List<SpawnPlan.Place>> all, out float novice, out float strong, out int top)
        {
            var rng = new Random(2); var tally = new int[13]; int bells = 0, best = 0; float a0 = 0, b0 = 0; var nov = new int[13]; var str = new int[13];
            var sum = new float[13]; var got = new int[13]; var low = Enumerable.Repeat(99f, 13).ToArray(); var gate = new object();
            System.Threading.Tasks.Parallel.ForEach(all, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 4 }, p =>
            {
                int a = Best(p, false, Perfect, out bool x, out var ta), b = Best(p, true, Perfect, out bool y, out var tb);
                lock (gate) { for (int i = 0; i < 13; i++) { float t = Math.Min(ta[i], tb[i]); if (t < 90) { sum[i] += t; got[i]++; } low[i] = Math.Min(low[i], t); } int m = Math.Max(a, b); tally[m]++; best = Math.Max(best, m); if (a >= b ? x : y) bells++; }
            });
            const int goes = 20;
            foreach (var p in all) for (int g = 0; g < goes; g++) { int a = Person(p, Newcomer, 1f, .2f, false, rng), b = Person(p, Strong, .25f, .06f, g % 2 == 0, rng); a0 += a; b0 += b; nov[a]++; str[b]++; }
            novice = a0 / (all.Count * goes); strong = b0 / (all.Count * goes); top = best;
            string Spread(int[] c) => string.Join(" ", c.Select((v, i) => (v, i)).Where(x => x.v > 0).Select(x => $"{x.i}:{x.v * 100 / c.Sum()}%"));
            Console.WriteLine($"HAULS {_if.Name ?? "as the game is"}: newcomer {novice:0.0} [{Spread(nov)}], strong {strong:0.0} [{Spread(str)}], perfect [{Spread(tally)}] with the Bell {bells}/{all.Count}; perfect has 8, 10, 12 aboard at {T(8)}, {T(10)}, {T(12)} s");
            string T(int i) => got[i] > 0 ? $"{sum[i] / got[i]:0} (best {low[i]:0})" : "never";
        }
    }
}
