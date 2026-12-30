using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Ahoy.AtSea
{
    public enum FindKind { Leavings, Wreck, SmallIsland, LargeIsland, Whale, OtherRaft, SaintOrla, FogBank }
    /// Whose ship it was. The Bell sank all of them: each has a tally scratched on its mast.
    public enum Ship { Widow, Chairs, Hens, Candles }

    /// One thing out on the water. Charted finds are always there; guests are brought by the voyage and drift.
    public sealed class Find
    {
        public long Id; public FindKind Kind; public IslandKind Island; public Ship Ship; public Vector2 At; public float Facing; public uint Seed; public int Tier;
        public bool Guest, Again; public Vector2 Drift; public float Leaves = -1f; public Loot[] Cargo;
        public bool IsIsland => Kind == FindKind.SmallIsland || Kind == FindKind.LargeIsland;
        /// How far out its edge is.
        public float Radius => Kind == FindKind.LargeIsland ? 115f : Kind == FindKind.SmallIsland ? (Island == IslandKind.Green ? 64f : Island == IslandKind.Wild ? 120f : 51f) : Kind == FindKind.FogBank ? 75f : Kind == FindKind.Whale ? 9f : 7f;
        /// How far out to sea this is from its edge, below 0 inside. The bigger island is broader than deep, and its landing side lies near its middle: there the edge is an oval.
        public float Off(Vector2 p)
        {
            if (Kind != FindKind.SmallIsland || Island != IslandKind.Wild) return Chart2.Dist(p, At) - Radius;
            var l = ToLocal(p); l.y -= 12f; float x = l.x / 118f, z = l.y / 97f, k = Mathf.Sqrt(x * x + z * z); return k < 1e-3f ? -97f : l.magnitude * (1f - 1f / k);
        }
        /// What it looks like from afar, so neighbours never look alike.
        public int Look => Kind == FindKind.SmallIsland ? 100 + (int)Island : Kind == FindKind.Wreck ? 200 + (int)Ship : (int)Kind;

        public Vector2 ToLocal(Vector2 p) { var f = Chart2.Dir(Facing); var d = p - At; return new Vector2(d.x * f.y - d.y * f.x, d.x * f.x + d.y * f.y); }
        public Vector2 ToChart(Vector2 l) { var f = Chart2.Dir(Facing); return new Vector2(At.x + l.x * f.y + l.y * f.x, At.y - l.x * f.x + l.y * f.y); }
    }

    /// <summary>
    /// The world, worked out from a seed and never stored. The sea is divided into square chunks; any chunk can be asked for
    /// in any order and always answers the same. Around the start a hand-made first day is laid down with seeded variations.
    /// </summary>
    public sealed class SeaChart
    {
        public readonly uint Seed;
        public readonly Weather Weather;
        /// The heading the first day's finds are strung along. Roughly downwind, so a raft with no oar still gets there.
        public readonly float FirstHeading;
        public readonly List<Find> FirstDay = new List<Find>();

        readonly Dictionary<long, Find> chunks = new Dictionary<long, Find>();
        readonly Dictionary<long, int> looks = new Dictionary<long, int>();
        readonly Dictionary<long, IslandShape> shapes = new Dictionary<long, IslandShape>();

        /// Only the first leg: one green island and open water. Everything else is held off.
        public readonly bool FirstLeg;
        /// How far off that island is.
        public readonly float LegDistance;

        public SeaChart(uint seed, bool firstLeg = false)
        {
            Seed = seed; Weather = new Weather(seed); FirstLeg = firstLeg;
            var r = new Rng(Hash.Mix(seed, 77u));
            if (firstLeg)
            {
                FirstHeading = r.Range(0f, 360f); LegDistance = r.Range(208f, 232f) + (IslandShape.Bigger ? IslandShape.WiderBy : 0f); // the same water to cross, whichever island
                FirstDay.Add(new Find { Id = -100, Kind = FindKind.SmallIsland, Island = IslandShape.Bigger ? IslandKind.Wild : IslandKind.Green, At = Chart2.Dir(FirstHeading) * LegDistance, Facing = FirstHeading + r.Range(-18f, 18f), Seed = r.Next() });
                return;
            }
            FirstHeading = Weather.WindTo(60f) + r.Range(-25f, 25f);
            float s = r.Sign;
            // Where a raft left to itself would go. The first day is strung along it, so bare hands are enough to reach any of it.
            var path = new List<Vector2> { Vector2.zero };
            for (float t = 0f; path.Count < 400 && path[path.Count - 1].magnitude < 1.2f * SeaTuning.FirstBeacon; t += 6f)
                path.Add(path[path.Count - 1] + (OpenCurrent(path[path.Count - 1]) + Chart2.Dir(Weather.WindTo(t)) * 0.35f) * 6f);
            Fix(FindKind.Leavings, default, r.Range(45f, 60f), r.Range(-20f, 20f));
            Fix(FindKind.Wreck, default, r.Range(165f, 200f), s * r.Range(16f, 30f));
            Fix(FindKind.SmallIsland, r.Chance(0.5f) ? IslandKind.CaveSpring : IslandKind.Hut, r.Range(330f, 380f), -s * r.Range(8f, 22f));
            Fix(FindKind.Wreck, default, r.Range(560f, 610f), s * r.Range(10f, 24f));
            Fix(FindKind.SmallIsland, r.Chance(0.5f) ? IslandKind.Lookout : IslandKind.CrabBeach, r.Range(740f, 800f), -s * r.Range(14f, 28f));
            Fix(FindKind.LargeIsland, IslandKind.Large, r.Range(0.97f, 1.08f) * SeaTuning.FirstBeacon, s * r.Range(0f, 14f));

            void Fix(FindKind k, IslandKind isle, float dist, float off)
            {
                var on = path[path.Count - 1]; foreach (var q in path) if (q.magnitude >= dist) { on = q; break; }
                var p = Chart2.Dir(Chart2.Heading(on) + off) * dist;
                FirstDay.Add(new Find { Id = -100 - FirstDay.Count, Kind = k, Island = isle, At = p, Facing = Chart2.Heading(p) + (k == FindKind.LargeIsland || k == FindKind.SmallIsland ? r.Range(-25f, 25f) : r.Range(0f, 360f)), Seed = r.Next(), Tier = dist > 700f ? 1 : 0, Ship = dist < 300f ? Ship.Widow : (Ship)r.Range(1, 4) });
            }
        }

        // ------------------------------------------------------------ what is where

        static long Key(int x, int z) => ((long)x << 32) ^ (uint)z;
        Vector2 Centre(int x, int z)
        {
            float c = SeaTuning.Chunk, jx = Hash.Unit(Hash.Of(Seed, x, z, 11)) - 0.5f, jz = Hash.Unit(Hash.Of(Seed, x, z, 12)) - 0.5f;
            return new Vector2((x + 0.5f + jx * 0.5f) * c, (z + 0.5f + jz * 0.5f) * c);
        }

        static int FloorDiv(int a, int b) => a >= 0 ? a / b : -((-a + b - 1) / b);

        bool LargeHere(int x, int z)
        {
            int e = SeaTuning.LargeEvery, bx = FloorDiv(x, e), bz = FloorDiv(z, e);
            uint h = Hash.Of(Seed, bx, bz, 21);
            // Kept off the edge of its block so two never sit side by side.
            return x - bx * e == (int)(h % (uint)(e - 1)) && z - bz * e == (int)((h >> 8) % (uint)(e - 1)) && ClearOfStart(Centre(x, z), 420f);
        }

        /// True if a point is clear of everything in the hand-made first day.
        bool ClearOfStart(Vector2 p, float gap)
        {
            if (Chart2.Dist(p, Vector2.zero) < 260f) return false;
            // Not the leavings: they drift, and the chart must never depend on when it is asked.
            foreach (var f in FirstDay) if (f.Kind != FindKind.Leavings && Chart2.Dist(p, f.At) < gap + f.Radius - 7f) return false;
            return true;
        }

        const int Empty = -1, LargeLook = (int)FindKind.LargeIsland;

        /// Each chunk takes its favourite kind that no more important neighbour already has.
        int LookAt(int x, int z)
        {
            long key = Key(x, z);
            if (looks.TryGetValue(key, out int look)) return look;
            look = Pick();
            return looks[key] = look;

            int Pick()
            {
                if (LargeHere(x, z)) return LargeLook;
                var p = Centre(x, z);
                if (!ClearOfStart(p, 230f) || Hash.Unit(Hash.Of(Seed, x, z, 1)) < SeaTuning.EmptyChunk) return Empty;
                uint mine = Hash.Of(Seed, x, z, 2); int used = 0; // bit per choice
                for (int dz = -1; dz <= 1; dz++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dz == 0) continue;
                        if (LargeHere(x + dx, z + dz)) { if (Chart2.Dist(Centre(x + dx, z + dz), p) < 215f) return Empty; continue; }
                        if (Hash.Of(Seed, x + dx, z + dz, 2) <= mine) continue;
                        int o = LookAt(x + dx, z + dz);
                        for (int i = 0; i < Choices.Length; i++) if (Choices[i] == o) used |= 1 << i;
                    }
                float best = -1f; int pick = Empty;
                for (int i = 0; i < Choices.Length; i++)
                {
                    if ((used & 1 << i) != 0) continue;
                    // The usual trick for a weighted draw where every choice gets its own roll.
                    float roll = Mathf.Pow(Mathf.Max(1e-6f, Hash.Unit(Hash.Of(Seed, x, z, 30u + (uint)i))), 1f / Weights[i]);
                    if (roll > best) { best = roll; pick = Choices[i]; }
                }
                return pick;
            }
        }

        // Whale, fog, the Saint Orla and the other raft are never here: they come once in a voyage, when it is time (see Voyage).
        static readonly int[] Choices = { 100, 101, 102, 103, 201, 202, 203 };
        static readonly float[] Weights = { 1.0f, 0.75f, 0.75f, 0.6f, 0.75f, 0.6f, 0.6f };

        public static int TierAt(Vector2 p) => Mathf.FloorToInt(Mathf.Sqrt(p.x * p.x + p.y * p.y) / SeaTuning.TierLength);

        public Find InChunk(int x, int z)
        {
            if (FirstLeg) return null;
            long key = Key(x, z);
            if (chunks.TryGetValue(key, out var f)) return f;
            int look = LookAt(x, z);
            if (look != Empty)
            {
                f = new Find { Id = key == 0 ? 1L << 62 : key, At = Centre(x, z), Seed = Hash.Of(Seed, x, z, 5), Facing = Hash.Unit(Hash.Of(Seed, x, z, 6)) * 360f };
                f.Tier = TierAt(f.At);
                if (look >= 200) { f.Kind = FindKind.Wreck; f.Ship = (Ship)(look - 200); }
                else if (look >= 100) { f.Kind = FindKind.SmallIsland; f.Island = (IslandKind)(look - 100); }
                else { f.Kind = (FindKind)look; if (look == LargeLook) f.Island = IslandKind.Large; }
            }
            return chunks[key] = f;
        }

        /// Every charted find within a distance.
        public void Near(Vector2 p, float radius, List<Find> into)
        {
            foreach (var f in FirstDay) if (Chart2.Dist(f.At, p) <= radius) into.Add(f);
            float c = SeaTuning.Chunk;
            for (int z = Mathf.FloorToInt((p.y - radius) / c); z <= Mathf.FloorToInt((p.y + radius) / c); z++)
                for (int x = Mathf.FloorToInt((p.x - radius) / c); x <= Mathf.FloorToInt((p.x + radius) / c); x++)
                {
                    var f = InChunk(x, z);
                    if (f != null && Chart2.Dist(f.At, p) <= radius) into.Add(f);
                }
        }

        public Find ById(long id)
        {
            if (id < 0) foreach (var f in FirstDay) if (f.Id == id) return f;
            if (id == 1L << 62) return InChunk(0, 0);
            return InChunk((int)(id >> 32), (int)(uint)(id & 0xffffffffL));
        }

        readonly Dictionary<long, Task<IslandShape>> coming = new Dictionary<long, Task<IslandShape>>();

        /// Laying out an island takes a few milliseconds, too long for one frame. Ask for it early: null until it is ready.
        public IslandShape ShapeSoon(Find f)
        {
            if (shapes.TryGetValue(f.Id, out var s)) return s;
            if (!coming.TryGetValue(f.Id, out var t)) { var kind = f.Island; uint seed = f.Seed; coming[f.Id] = Task.Run(() => new IslandShape(kind, seed)); return null; }
            if (!t.IsCompleted) return null;
            coming.Remove(f.Id); return Shape(f, t.IsFaulted ? null : t.Result);
        }

        public IslandShape Shape(Find f) => Shape(f, null);
        IslandShape Shape(Find f, IslandShape made)
        {
            if (!f.IsIsland) return null;
            if (!shapes.TryGetValue(f.Id, out var s)) shapes[f.Id] = s = made ?? new IslandShape(f.Island, f.Seed);
            return s;
        }

        // ------------------------------------------------------------ how the water moves

        readonly List<Find> islands = new List<Find>();
        int islandsX = int.MinValue, islandsZ;

        /// The nearest island whose water you are in, or null.
        public Find IslandAt(Vector2 p, float margin = 0f)
        {
            int cx = Mathf.FloorToInt(p.x / 60f), cz = Mathf.FloorToInt(p.y / 60f);
            if (cx != islandsX || cz != islandsZ)
            {
                islandsX = cx; islandsZ = cz; islands.Clear();
                Near(new Vector2((cx + 0.5f) * 60f, (cz + 0.5f) * 60f), 270f, islands);
                islands.RemoveAll(f => !f.IsIsland);
            }
            Find best = null; float bd = 1e9f;
            foreach (var f in islands) { float d = Chart2.Dist(f.At, p) - f.Radius - margin; if (d < 0f && d < bd) { bd = d; best = f; } }
            return best;
        }

        /// Height of the ground above mean sea level; -40 in open water.
        public float Ground(Vector2 p)
        {
            var f = IslandAt(p); if (f == null) return -40f;
            var l = f.ToLocal(p); return Shape(f).Height(l.x, l.y);
        }

        /// The current with no land about.
        Vector2 OpenCurrent(Vector2 p)
        {
            const float L = 620f, e = 0.02f; uint s = Seed + 101u; float x = p.x / L, z = p.y / L;
            float a = Noise.Smooth(s, x, z + e) - Noise.Smooth(s, x, z - e), b = Noise.Smooth(s, x + e, z) - Noise.Smooth(s, x - e, z);
            var v = new Vector2(a, -b) * (0.35f / (2f * e)) + Chart2.Dir(FirstHeading) * 0.55f;
            float m = v.magnitude; v = v * (SeaTuning.CurrentSpeed * Mathf.Min(1.5f, m) / Mathf.Max(m, 0.01f));
            return v;
        }

        /// <summary>
        /// Current in m/s. Broad slow swirls with a drift in one direction; no part of the open sea is a dead end.
        /// Near an island it bends round the shore, and the tide draws rafts in while it rises and out while it falls.
        /// </summary>
        public Vector2 Current(Vector2 p, float time)
        {
            var v = OpenCurrent(p); var f = IslandAt(p, 60f);
            if (f != null)
            {
                var d = p - f.At; float dist = d.magnitude; var o = d / Mathf.Max(dist, 1f);
                float land = f.Kind == FindKind.LargeIsland ? 74f : f.Island == IslandKind.Wild ? 84f : 21f, near = 1f - Chart2.Smooth01((dist - f.Radius + 10f) / 70f);
                float into = Chart2.Dot(v, o); if (into < 0f) v -= o * (into * near);
                v = v * Mathf.Lerp(1f, 0.25f, 1f - Chart2.Smooth01((dist - land) / (f.Radius - land)));
                v -= o * (0.16f * near * new SeaClock(time).TideFlow);
            }
            return v;
        }

        // ------------------------------------------------------------ seeing it

        /// How far off a find can be made out, metres. Islands show from a long way; barrels only when close.
        public static float Sight(Find f, float light, float mist, bool spyglass)
        {
            float r = f.Kind == FindKind.LargeIsland ? 640f : f.Kind == FindKind.SmallIsland ? (f.Island == IslandKind.Lookout ? 430f : 340f) : f.Kind == FindKind.FogBank ? 360f
                : f.Kind == FindKind.Whale ? 260f : f.Kind == FindKind.Wreck ? 240f : f.Kind == FindKind.SaintOrla ? 290f : f.Kind == FindKind.OtherRaft ? 260f : 130f;
            if (f.Kind != FindKind.OtherRaft) r *= Mathf.Lerp(0.42f, 1f, light); // its lantern shows at night
            return r * (1f - 0.6f * mist) * (spyglass ? 1.4f : 1f);
        }
    }
}
