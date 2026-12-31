using System.Collections.Generic;
using UnityEngine;

namespace Ahoy.AtSea
{
    public enum IslandKind { CaveSpring, CrabBeach, Hut, Lookout, Large, Green, Wild }
    public enum SpotKind { Landing, Spring, Fruit, Wood, Timber, BlockedCave, CrabPile, Hut, View, Beacon, Camp, Crabs, Boar, Climb, Store, RopePost, Rock, Coconut, Slip, Fibre, Trunk, Stone, Pools, OldHut, OldTree, Oysters, Crabbing, Curtain }

    /// A place on an island where something can be done.
    public struct IslandSpot { public SpotKind Kind; public Vector3 At; public float Yaw; }
    /// A model to stand on the island. Name is Resources/Models/<Name>.
    public struct IslandProp { public string Name; public Vector3 At; public float Yaw, Scale; }

    /// <summary>
    /// The form of one island as a height at every point, in its own space: metres, sea level 0, landing beach towards -Z.
    /// Plain maths, so navigation, meshes and tests all agree. Made from a few big rounded shapes rather than rough noise,
    /// because it has to read as a silhouette from half a kilometre away.
    /// </summary>
    public sealed partial class IslandShape
    {
        struct Blob { public float X, Z, R; }
        struct Hill { public float X, Z, Rx, Rz, Cos, Sin, H, N, Ledge; }
        public sealed class Path { public Vector3[] P; public float Half; internal float x0, x1, z0, z1; }
        /// A cave: a cut into the hill which the mesh builder roofs over.
        public struct Cave { public Vector2 Mouth, End; public float Floor, Half, Height; public bool Any => Half > 0f; public Vector2 Dir => (End - Mouth).normalized; public float Length => Chart2.Dist(Mouth, End); }

        public readonly IslandKind Kind;
        public readonly uint Seed;
        public readonly bool Mirror;
        public readonly List<IslandSpot> Spots = new List<IslandSpot>();
        public readonly List<IslandProp> Props = new List<IslandProp>();
        public readonly List<Path> Paths = new List<Path>();
        public Cave Hollow;
        public Vector2 Landing;                       // where the sand meets the sea at mid tide
        public Vector2 Gap => new Vector2(Landing.x, Landing.y - ReefOut - 9f); // outside the gap in the reef
        public readonly float LandRadius, ReefOut, GapHalf, Extent;
        public float Top { get; private set; }

        readonly List<Blob> land = new List<Blob>(), bays = new List<Blob>();
        readonly List<Hill> hills = new List<Hill>();

        public bool IsLarge => Kind == IslandKind.Large;

        public IslandShape(IslandKind kind, uint seed)
        {
            Kind = kind; Seed = seed;
            var r = new Rng(seed);
            Mirror = r.Chance(0.5f);
            LandRadius = kind == IslandKind.Large ? 74f : kind == IslandKind.Green ? 31f : kind == IslandKind.Wild ? 84f : 21f;
            ReefOut = kind == IslandKind.Large ? 21f : 14f;
            GapHalf = kind == IslandKind.Large ? 9f : 7f;
            Extent = LandRadius + ReefOut + (kind == IslandKind.Large ? 20f : 16f);
            switch (kind)
            {
                case IslandKind.CaveSpring: CaveSpring(ref r); break;
                case IslandKind.CrabBeach: CrabBeach(ref r); break;
                case IslandKind.Hut: Hut(ref r); break;
                case IslandKind.Lookout: Lookout(ref r); break;
                case IslandKind.Green: Green(ref r); break;
                case IslandKind.Wild: Wild(ref r); break;
                default: Large(ref r); break;
            }
            SettleSpots();
            Sink();
            Scatter(ref r);
        }

        // ------------------------------------------------------------ the five shapes

        float J(ref Rng r, float v, float by = 0.1f) => v * r.Range(1f - by, 1f + by);

        /// A tall gumdrop with a shoulder, and a dark doorway in its face. Fresh water inside.
        void CaveSpring(ref Rng r)
        {
            Land(0, 0, 19); Land(9, 6, 13); Land(-10, 4, 12);
            float top = J(ref r, 16.5f);
            Raise(3, 6, J(ref r, 12.5f), 12f, 12, top, 2.1f, 0.2f);
            Raise(-10, 5, 9, J(ref r, 8), -20, J(ref r, 8.5f), 2.4f, 0.2f);
            Raise(14, -2, 5, 6, 10, 5.5f, 2.6f, 0.2f);
            Dig(3, -4.5f, 3, 8, 2.1f, 2.3f, 3.5f);
            Beach(0);
            Walk(1.3f, V(0, -14.5f), 1.2f, V(1.6f, -10.5f), 1.9f, V(2.8f, -6.5f), 2.1f);
            Walk(1.1f, V(1, -10), 1.9f, V(-7, -8), 2.4f, V(-14.5f, -3), 3.6f, V(-16, 4), 5.4f, V(-12, 9), 7.4f, V(-9.5f, 5), 8.6f);
            Spot(SpotKind.Spring, 3, 6.3f); Spot(SpotKind.Fruit, -9.5f, 5); Spot(SpotKind.Fruit, 10, -8);
            Spot(SpotKind.Wood, -8, -11.5f); Spot(SpotKind.Crabs, 8, -13);
        }

        /// The first one you ever land on. One round green hill set well back, a lower one beside it, a meadow before them and beach nearly
        /// all the way round, with no reef: wherever you run her up, you can walk about and get her off again. The hilltop looks down on
        /// the whole meadow, and the foot of the lower hill has a level place cut into it for the store.
        void Green(ref Rng r)
        {
            Land(0, 0, 30); Land(10, 7, 20); Land(-12, 8, 18);
            float top = J(ref r, 12.5f, 0.06f);
            Raise(4, 13, J(ref r, 13, 0.05f), J(ref r, 10.5f, 0.05f), r.Range(-10f, 10f), top, 3.2f, 0.12f);
            Raise(StoreX, 14, 9, 8.5f, r.Range(-12f, 12f), J(ref r, 6.4f), 2.6f, 0.12f);
            Level(StoreX, StoreZ, 1.7f, -1.6f, 3.3f, 2.4f); Level(RopeX, RopeZ, 1.1f, -2.2f, 0.6f, 2.4f);
            Beach(0);
            Walk(1.5f, V(0, -25), 1.2f, V(-3, -19), 2f, V(-9, -13), 2.4f, V(-14, -7), 2.4f, V(-19, -2), 2.4f);
            Walk(1.2f, V(-14, -7), 2.4f, V(StoreX - 1f, -2), 2.4f, V(StoreX, StoreZ - 1f), 2.4f);
            Walk(1.3f, V(-3, -19), 2f, V(9, -17.5f), 2.3f, V(19, -9), 2.8f, V(23.5f, 2), 3.8f, V(22, 13), 5.8f, V(14, 21), 8.2f, V(5, 20.5f), 10.6f, V(3.5f, 14), top);
            Spot(SpotKind.Spring, -21, -3); Spot(SpotKind.Fruit, 13, -21); Spot(SpotKind.Fruit, -24, 6); Spot(SpotKind.Fruit, 24.5f, 9);
            Spot(SpotKind.Wood, 7, -26.5f); Spot(SpotKind.Wood, -15, -21); Spot(SpotKind.Wood, 27, -6);
            Spot(SpotKind.View, 3.5f, 8.5f); Spot(SpotKind.Beacon, 6, 14); Spot(SpotKind.Store, StoreX, StoreZ); Spot(SpotKind.RopePost, RopeX, RopeZ);
        }
        const float StoreX = -15f, StoreZ = 6f, RopeX = -11.6f, RopeZ = 0.6f;
        /// The green island's meadow, where the cairns stand: its middle and half its size, in the island's own space.
        public static readonly Vector2 Meadow = new Vector2(4.5f, -8.5f), MeadowHalf = new Vector2(11f, 7f);
        /// Which way the green island is turned about: its x runs the other way when mirrored.
        public float Side => M;

        /// A claw of land: two rocky pincers round a bay. The crabs here take things, and they keep a pile.
        void CrabBeach(ref Rng r)
        {
            Land(0, 10, 13); Land(-12, 6, 11); Land(12, 6, 11); Land(-17.5f, -6, 7); Land(17.5f, -6, 7); Land(-13, -14.5f, 5); Land(13.5f, -14, 4.5f);
            Bay(0, -9, 9.5f);
            Raise(-18, -4, 5.5f, J(ref r, 8), 14, J(ref r, 10.5f), 3.2f, 0.35f);
            Raise(-12.5f, -15, 3.4f, 4, 40, J(ref r, 6.5f), 3f, 0.3f);
            Raise(18, -4, 5, J(ref r, 7.5f), -14, J(ref r, 8), 3.2f, 0.35f);
            Raise(13, -14.5f, 3, 3.6f, -40, 5, 3f, 0.3f);
            Raise(1, 14, 13, 7, 0, 5.4f, 2.4f, 0.15f);
            Beach(0);
            Walk(1.3f, V(0, 3), 1.2f, V(-3, 7), 2.2f, V(-7, 11.5f), 3.8f, V(-1, 15), 5.3f);
            Spot(SpotKind.CrabPile, -8, 5.5f); Spot(SpotKind.Wood, 4, 4.5f); Spot(SpotKind.Wood, -5, 4.5f);
            Spot(SpotKind.Crabs, 0, 6.5f); Spot(SpotKind.Fruit, 0, 14.5f);
        }

        /// Two humps with a hut on the saddle between them. Somebody left in a hurry, and a boar has moved in.
        void Hut(ref Rng r)
        {
            Land(0, 0, 18); Land(-10, 6, 13); Land(11, 7, 12);
            Raise(-10, 8, J(ref r, 9.5f), 9, 15, J(ref r, 13), 2.2f, 0.2f);
            Raise(11, 9, J(ref r, 8.5f), 8, -15, J(ref r, 9), 2.1f, 0.2f);
            Raise(1, 4, 9, 7.5f, 0, 4.2f, 7f, 0f);
            Beach(0);
            Walk(1.3f, V(0, -14), 1.2f, V(-3.5f, -10), 1.9f, V(-4, -5.5f), 3f, V(0.5f, -1), 4.2f, V(1, 5), 4.2f);
            Walk(1.1f, V(1, 5), 4.2f, V(2.5f, 10.5f), 5f, V(8, 16), 6.4f, V(14.5f, 13), 8f, V(11.5f, 9), 9f);
            Spot(SpotKind.Hut, 1.2f, 5.4f); Spot(SpotKind.Fruit, 11.5f, 9.5f); Spot(SpotKind.Wood, 7, -10.5f);
            Spot(SpotKind.Boar, 1.2f, 1.2f);
        }

        /// A great stone stack with a path winding round it. From the top you can see what is coming.
        void Lookout(ref Rng r)
        {
            Land(0, 0, 18); Land(6, 8, 13); Land(-11, 5, 10);
            float top = J(ref r, 18.5f, 0.07f), cx = 2.5f, cz = 4;
            Raise(cx, cz, 7f, 7f, 0, top, 8f, 0.45f);
            Raise(cx, cz, 13.5f, 13f, 0, 4.4f, 2.6f, 0.1f);
            Raise(-12.5f, 7, 3.2f, 3.6f, 20, J(ref r, 10), 4.5f, 0.45f);
            Raise(-15.5f, 1, 2.6f, 2.6f, 0, 5, 3.5f, 0.35f);
            Beach(0);
            Walk(1.2f, V(0, -14), 1.2f, V(1, -9.5f), 2.6f);
            // Most of a turn round the stack, then in over the lip.
            var pts = new List<Vector3> { new Vector3(1, 2.4f, -10) };
            const int n = 13;
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n, a = (190f + t * 305f) * Mathf.Deg2Rad, rad = Mathf.Lerp(11.5f, 7.3f, Mathf.Min(1f, t * 1.1f));
                pts.Add(new Vector3(cx + Mathf.Sin(a) * rad, Mathf.Lerp(3f, top, t), cz + Mathf.Cos(a) * rad));
            }
            pts.Add(new Vector3(cx - 1f, top, cz + 0.5f));
            AddPath(pts, 1.1f);
            Spot(SpotKind.View, cx, cz); Spot(SpotKind.Wood, -9, -10); Spot(SpotKind.Fruit, 11, -7); Spot(SpotKind.Crabs, 9, -12);
        }

        /// The big one. West: wreck cove. Middle: jungle bowl and spring. East: the bluff, its beacon and its sea cave.
        void Large(ref Rng r)
        {
            Land(0, 8, 50); Land(-34, 4, 34); Land(34, 14, 36); Land(4, -30, 26); Land(-10, 40, 30);
            Bay(-42, -34, 23);
            float peak = J(ref r, 37), bluff = J(ref r, 25, 0.06f);
            Raise(-14, 34, 35, 30, 10, peak, 1.9f, 0.3f);
            Raise(-38, 22, 20, 18, -20, J(ref r, 19), 2.0f, 0.3f);
            Raise(40, 14, 25, 27, 0, bluff, 6.5f, 0.6f);
            Raise(24, 34, 20, 17, 25, J(ref r, 17), 2.6f, 0.3f);
            Raise(-58, -8, 9, 13, 10, J(ref r, 13), 3.4f, 0.5f);
            Raise(60, -26, 5, 5.5f, 0, 14, 5f, 0.6f);
            Raise(22, -28, 10, 9, 0, 8, 2.5f, 0.2f);
            Beach(4);
            // Front way up the bluff: switchbacks.
            Walk(1.6f, V(4, -50), 1.3f, V(9, -40), 2.2f, V(11, -28), 3f, V(9, -16), 4f);
            Walk(1.6f, V(9, -16), 4f, V(18, -13), 6.2f, V(31, -17), 9.6f, V(45, -16), 13f, V(54, -14), 15f, V(50, -9.5f), 16.6f, V(38, -9), 19.6f, V(26, -8.5f), 22.6f, V(21, -3), 24.4f, V(27, 5), bluff, V(40, 12), bluff);
            // Jungle way: spring, then the saddle behind.
            Walk(1.4f, V(9, -16), 4f, V(3, -8), 4.4f, V(-3, 1), 4.6f, V(-14, -1), 5f);
            Walk(1.3f, V(-3, 1), 4.6f, V(6, 8), 7f, V(9, 20), 10.5f, V(8, 32), 14f, V(17, 38), 17f, V(27, 34), 19.5f, V(33, 27), 22.6f, V(38, 18), bluff);
            // Cove way.
            Walk(1.5f, V(-2, -44), 1.4f, V(-12, -30), 2.4f, V(-24, -14), 3.4f, V(-36, -10.5f), 1.6f);
            Walk(1.3f, V(-24, -14), 3.4f, V(-14, -1), 5f);
            // Shore way to the sea cave under the bluff.
            Walk(1.4f, V(11, -28), 3f, V(20, -39), 1.8f, V(34, -31), 1.7f, V(43, -24), 1.5f, V(46, -17), 1.4f);
            Dig(46, -17, 46, -1, 1.4f, 3f, 4.6f);
            Spot(SpotKind.Beacon, 41, 13); Spot(SpotKind.View, 50, 4); Spot(SpotKind.BlockedCave, 46, -3.5f); Spot(SpotKind.Climb, 46, -8);
            Spot(SpotKind.Spring, -5, 3.5f); Spot(SpotKind.Camp, 3, -38);
            var fruit = new[] { V(-14, -1), V(8, 28), V(-10, -26), V(17, -20) };
            int a0 = r.Range(0, fruit.Length);
            for (int i = 0; i < 3; i++) { var p = fruit[(a0 + i) % fruit.Length]; Spot(SpotKind.Fruit, p.x, p.y); }
            Spot(SpotKind.Timber, -38, -11);                              // the ribs of a ship in the cove
            Spot(SpotKind.Wood, -33, -9); Spot(SpotKind.Wood, 13, -24); Spot(SpotKind.Wood, 2, 10); Spot(SpotKind.Wood, 24, -37); Spot(SpotKind.Wood, 27, 9);
            Spot(SpotKind.CrabPile, -8, -36); Spot(SpotKind.Crabs, -8, -40);
        }

        // ------------------------------------------------------------ building blocks

        /// A level place, square to the island: half as wide as hx, from z0 to z1 beside the point, with short banks round it.
        struct Pad { public float X, Z, Hx, Z0, Z1, Y, Soft; }
        readonly List<Pad> pads = new List<Pad>();
        void Level(float x, float z, float hx, float z0, float z1, float y, float soft = 0.9f) => pads.Add(new Pad { X = x * M, Z = z, Hx = hx, Z0 = z0, Z1 = z1, Y = y, Soft = soft });
        float Levelled(float h, float x, float z)
        {
            foreach (var p in pads)
            {
                float out_ = Mathf.Max(Mathf.Abs(x - p.X) - p.Hx, Mathf.Max(p.Z0 - (z - p.Z), z - p.Z - p.Z1));
                h = Mathf.Lerp(p.Y, h, Chart2.Smooth01(out_ / p.Soft));
            }
            return h;
        }

        float M => Mirror ? -1f : 1f;
        static Vector2 V(float x, float z) => new Vector2(x, z);
        void Land(float x, float z, float r) => land.Add(new Blob { X = x * M, Z = z, R = r });
        void Bay(float x, float z, float r) => bays.Add(new Blob { X = x * M, Z = z, R = r });
        void Raise(float x, float z, float rx, float rz, float deg, float h, float n, float ledge) =>
            hills.Add(new Hill { X = x * M, Z = z, Rx = rx, Rz = rz, Cos = Mathf.Cos(deg * M * Mathf.Deg2Rad), Sin = Mathf.Sin(deg * M * Mathf.Deg2Rad), H = h, N = n, Ledge = ledge });
        void Spot(SpotKind k, float x, float z) => Spots.Add(new IslandSpot { Kind = k, At = new Vector3(x * M, 0f, z) });

        void Dig(float x0, float z0, float x1, float z1, float floor, float half, float height) =>
            Hollow = new Cave { Mouth = V(x0 * M, z0), End = V(x1 * M, z1), Floor = floor, Half = half, Height = height };

        void Beach(float x)
        {
            x *= M;
            float z = -LandRadius - 10f;
            while (z < LandRadius && Shore(x, z) < 0f) z += 0.25f;
            Landing = V(x, z);
        }

        void Walk(float half, params object[] pts)
        {
            var l = new List<Vector3>();
            for (int i = 0; i + 1 < pts.Length; i += 2) { var p = (Vector2)pts[i]; l.Add(new Vector3(p.x, System.Convert.ToSingle(pts[i + 1]), p.y)); }
            AddPath(l, half);
        }

        /// Rounds the corners and cuts the line into short steps.
        void AddPath(List<Vector3> c, float half)
        {
            var o = new List<Vector3>();
            for (int i = 0; i + 1 < c.Count; i++)
            {
                Vector3 a = c[Mathf.Max(i - 1, 0)], b = c[i], d = c[i + 1], e = c[Mathf.Min(i + 2, c.Count - 1)];
                int n = Mathf.Max(2, Mathf.CeilToInt(Vector3.Distance(b, d) / 1.6f));
                for (int k = 0; k < n; k++)
                {
                    float t = k / (float)n, t2 = t * t, t3 = t2 * t;
                    var p = 0.5f * (2f * b + (d - a) * t + (2f * a - 5f * b + 4f * d - e) * t2 + (3f * b - a - 3f * d + e) * t3);
                    p.y = Mathf.Lerp(b.y, d.y, t);
                    o.Add(p);
                }
            }
            o.Add(c[c.Count - 1]);
            var path = new Path { P = o.ToArray(), Half = half, x0 = 1e9f, z0 = 1e9f, x1 = -1e9f, z1 = -1e9f };
            for (int i = 0; i < path.P.Length; i++)
            {
                path.P[i].x *= M;
                path.x0 = Mathf.Min(path.x0, path.P[i].x); path.x1 = Mathf.Max(path.x1, path.P[i].x);
                path.z0 = Mathf.Min(path.z0, path.P[i].z); path.z1 = Mathf.Max(path.z1, path.P[i].z);
            }
            Paths.Add(path);
        }

        // ------------------------------------------------------------ height

        static float SMax(float a, float b, float k) { float h = Mathf.Max(k - Mathf.Abs(a - b), 0f) / k; return Mathf.Max(a, b) + h * h * k * 0.25f; }

        /// Roughly how many metres inland (positive) or out to sea (negative).
        public float Shore(float x, float z)
        {
            float k = IsLarge ? 16f : 7f, s = -1e3f;
            foreach (var b in land) { float dx = x - b.X, dz = z - b.Z; s = SMax(s, b.R - Mathf.Sqrt(dx * dx + dz * dz), k); }
            foreach (var b in bays) { float dx = x - b.X, dz = z - b.Z; s = -SMax(-s, b.R - Mathf.Sqrt(dx * dx + dz * dz), k * 0.6f); }
            float w = IsLarge ? 22f : 9f;
            return s + Noise.Smooth(Seed, x / w, z / w) * (IsLarge ? 3.2f : 1.3f);
        }

        float Ground(float s, float x, float z)
        {
            if (s > 0f) return 1.35f * (1f - Mathf.Exp(-s * 0.19f)) + 1.05f * Chart2.Smooth01((s - 4.5f) / 6f) + 0.35f * Noise.Smooth(Seed + 4u, x / 9f, z / 9f) * Chart2.Smooth01((s - 7f) / 6f);
            float floor = Mathf.Max(0.13f * s, -3.1f), past = -s - ReefOut;   // past: 0 on the reef
            // Knuckles of coral that just break the surface at low tide, with chinks between them.
            float lump = Noise.Smooth(Seed + 3u, x / 6f, z / 6f), wide = 1f + 0.5f * Noise.Smooth(Seed + 6u, x / 13f, z / 13f);
            float reef = Kind == IslandKind.Green || Kind == IslandKind.Wild ? 0f : Mathf.Exp(-past * past / (7f * wide)) * Chart2.Smooth01(0.95f + 1.1f * lump);
            float open = z < Landing.y ? Chart2.Smooth01((Mathf.Abs(x - Landing.x) - GapHalf) / 4f) : 1f;
            float h = floor;
            if (past > 0f) h -= Mathf.Min(past * past * 0.06f, past * 0.7f);
            h = Mathf.Lerp(h, -0.38f + 0.3f * lump, reef * open);
            return Mathf.Max(h, -14f);
        }

        float RawHeight(float x, float z)
        {
            float s = Shore(x, z), h = Ground(s, x, z) + Rolling(s, x, z);
            if (s > -14f)
            {
                float wx = x + 1.1f * Noise.Smooth(Seed + 11u, x / 6.5f, z / 6.5f), wz = z + 1.1f * Noise.Smooth(Seed + 12u, x / 6.5f, z / 6.5f);
                foreach (var l in hills)
                {
                    float dx = wx - l.X, dz = wz - l.Z, u = (dx * l.Cos + dz * l.Sin) / l.Rx, v = (dz * l.Cos - dx * l.Sin) / l.Rz, d2 = u * u + v * v;
                    if (d2 > 1.5f) continue;
                    float y = l.H * (1f - Mathf.Pow(d2, l.N * 0.5f));
                    if (y < -3f) continue;
                    y += l.Ledge * Mathf.Sin(y * 2.1f);                 // soft ledges in the rock
                    h = SMax(h, y, 1.6f);
                }
            }
            return h;
        }

        /// How strongly a path covers a point (0..1) and the height it wants.
        public float OnPath(float x, float z, out float y)
        {
            float best = 0f; y = 0f;
            if (byPlace != null) return OnPathNear(x, z, out y);
            foreach (var p in Paths)
            {
                float reach = p.Half + 5f;
                if (x < p.x0 - reach || x > p.x1 + reach || z < p.z0 - reach || z > p.z1 + reach) continue;
                float bd = reach * reach, by = 0f;
                for (int i = 0; i + 1 < p.P.Length; i++)
                {
                    Vector3 a = p.P[i], b = p.P[i + 1];
                    float ex = b.x - a.x, ez = b.z - a.z, px = x - a.x, pz = z - a.z;
                    float t = Mathf.Clamp01((px * ex + pz * ez) / (ex * ex + ez * ez + 1e-6f));
                    px -= ex * t; pz -= ez * t;
                    float d = px * px + pz * pz;
                    if (d < bd) { bd = d; by = a.y + (b.y - a.y) * t; }
                }
                float w = 1f - Chart2.Smooth01((Mathf.Sqrt(bd) - p.Half) / Mathf.Clamp(1.6f + by * 0.16f, 2.2f, 5f));
                if (w > best) { best = w; y = by; }
            }
            return best;
        }

        /// Height before the cave is cut: the hill as it looks from outside.
        public float SkinHeight(float x, float z) => Stream == null ? SkinDry(x, z) : Carved(SkinDry(x, z), x, z);
        float SkinDry(float x, float z)
        {
            float h = RawHeight(x, z), w = OnPath(x, z, out float y);
            if (w <= 0f) return Ridges(Levelled(h, x, z), x, z);
            h = Mathf.Lerp(h, y, w);
            return Ridges(Levelled(h + 1.2f * w * (1f - w) * Mathf.Sin(h * 2.1f), x, z), x, z); // the ridges stand whatever runs by them; carry the ledges down the banks
        }

        /// Height you stand on.
        public float Height(float x, float z)
        {
            float h = SkinHeight(x, z);
            if (Hollow.Any)
            {
                CavePoint(x, z, out float along, out float side);
                float w = (1f - Chart2.Smooth01((Mathf.Abs(side) - Hollow.Half) / 0.7f)) * (1f - Chart2.Smooth01((along - Hollow.Length) / 0.8f)) * Chart2.Smooth01((along + 3f) / 1.5f);
                h = Mathf.Min(h, Mathf.Lerp(h, Hollow.Floor, w));
            }
            if (basins != null) foreach (var b in basins)
                {
                    float dx = x - b.x, dz = z - b.z, d = dx * dx + dz * dz; if (d >= BasinEdge * BasinEdge) continue;
                    h = Mathf.Lerp(Mathf.Min(h, b.y - BasinDeep), h, Chart2.Smooth01((Mathf.Sqrt(d) - BasinHalf) / (BasinEdge - BasinHalf)));
                }
            return h;
        }

        // The ground makes room for the bed of a spring's basin, or grass would stand in its water. The spot itself keeps the height it had.
        const float BasinDeep = 0.14f, BasinHalf = 0.75f, BasinEdge = 1.05f;
        Vector3[] basins;
        void Sink() { var l = new List<Vector3>(); foreach (var s in Spots) if (s.Kind == SpotKind.Spring) l.Add(s.At); if (l.Count > 0) basins = l.ToArray(); }

        /// On the bigger island its outlet faces the first stretch of the stream. The number is drawn all the same, so that nothing else moves.
        void Fountain(ref Rng r, Vector3 at)
        {
            Put(ref r, "isle_spring", at, 1f); if (Stream == null) return; var p = Stream.P; int i = 0; while (i + 1 < p.Length && Chart2.Dist(V(p[i].x, p[i].z), V(at.x, at.z)) < 2f) i++;
            var o = Props[Props.Count - 1]; o.Yaw = Chart2.Heading(V(p[i].x - at.x, p[i].z - at.z)); Props[Props.Count - 1] = o;
        }

        /// Distance into the cave from its mouth, and sideways from its middle.
        public void CavePoint(float x, float z, out float along, out float side)
        {
            var d = Hollow.Dir; float dx = x - Hollow.Mouth.x, dz = z - Hollow.Mouth.y;
            along = dx * d.x + dz * d.y; side = dx * d.y - dz * d.x;
        }

        public Vector3 Normal(float x, float z, float e = 0.35f) =>
            new Vector3(Height(x - e, z) - Height(x + e, z), 2f * e, Height(x, z - e) - Height(x, z + e)).normalized;

        /// Steepness in degrees over about a stride.
        public float Slope(float x, float z) => Mathf.Acos(Mathf.Clamp(Normal(x, z, 0.5f).y, -1f, 1f)) * Mathf.Rad2Deg;

        // ------------------------------------------------------------ colour

        public static readonly Color DrySand = C(0xEBC98A), WetSand = C(0xB98C58), SeaFloor = C(0xA9CDB0), Deep = C(0x0E5360), Coral = C(0xA4584E);
        public static readonly Color GrassLow = C(0x4F8A3A), GrassHigh = C(0xA3B848), RockLow = C(0x6B4A48), RockHigh = C(0xB07C5C), PathTone = C(0xDCB277);
        static Color C(int v) => new Color((v >> 16 & 255) / 255f, (v >> 8 & 255) / 255f, (v & 255) / 255f);
        static Color Blend(Color a, Color b, float t) { t = Mathf.Clamp01(t); return new Color(a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t, 1f); }

        /// Paint for a point. Its alpha is 1 on ordinary ground, less where leaves lie damp under thick growth. Mask is how much sand, grass, rock and path, for a finer shader later.
        public Color Paint(float x, float z, float h, float up, out Vector4 mask)
        {
            float n = Noise.Smooth(Seed + 21u, x / 5f, z / 5f), fine = Noise.Smooth(Seed + 22u, x / 1.7f, z / 1.7f);
            float grass = Chart2.Smooth01((h - 1.75f - 0.35f * n) / 0.45f), rock = Chart2.Smooth01((0.62f - up + 0.09f * n) / 0.10f);
            if (h < 0.4f) rock *= 0.3f;
            float path = OnPath(x, z, out _); path = Chart2.Smooth01((path - 0.76f - 0.14f * fine) / 0.16f) * Chart2.Smooth01((up - 0.80f) / 0.1f) * Chart2.Smooth01((h - 1f) / 0.6f);
            var sand = Blend(WetSand, DrySand, (h - 0.15f) / 0.55f);
            if (h < 0f) sand = Blend(Blend(WetSand, SeaFloor, -h / 0.9f), Deep, (-h - 3f) / 5f);
            float past = Mathf.Abs(-Shore(x, z) - ReefOut);
            if (h < 0f && h > -2f && past < 4.5f) sand = Blend(sand, Coral, (h + 2f) / 1.1f * (1f - past / 4.5f));
            var c = Blend(sand, Blend(GrassLow, GrassHigh, 0.35f + h / 30f + 0.45f * n), grass);
            c = Blend(c, Blend(RockLow, RockHigh, 0.35f + h / 34f + 0.32f * Mathf.Sin(h * 2.1f + 0.8f * n) + 0.3f * n), rock);
            c = Blend(c, PathTone, path);
            float left = 1f - path; float gr = grass * (1f - rock) * left, ro = rock * left;
            mask = new Vector4(Mathf.Clamp01(left - gr - ro), gr, ro, path);
            float shade = 1f + 0.06f * fine;
            return new Color(Mathf.Clamp01(c.r * shade), Mathf.Clamp01(c.g * shade), Mathf.Clamp01(c.b * shade), Kind == IslandKind.Wild ? 1f - 0.9f * Grown(Wants(x, z), h) : 1f);
        }

        // ------------------------------------------------------------ things standing on it

        void SettleSpots()
        {
            for (int i = 0; i < Spots.Count; i++) { var s = Spots[i]; s.At.y = Height(s.At.x, s.At.z); s.Yaw = s.Kind == SpotKind.Store ? 180f : s.Kind == SpotKind.RopePost ? Chart2.Heading(V(s.At.x - StoreAtX * M, s.At.z - StoreAtZ + 2f)) : Chart2.Heading(Landing - V(s.At.x, s.At.z)); Spots[i] = s; }
            Spots.Insert(0, new IslandSpot { Kind = SpotKind.Landing, At = new Vector3(Landing.x, 0f, Landing.y), Yaw = 0f });
            foreach (var h in hills) Top = Mathf.Max(Top, SkinHeight(h.X, h.Z));
        }

        void Scatter(ref Rng r)
        {
            foreach (var s in Spots)
            {
                switch (s.Kind)
                {
                    case SpotKind.Spring: Fountain(ref r, s.At); break;
                    case SpotKind.Fruit: Put(ref r, "isle_fruit_bush", s.At, 1f); break;
                    case SpotKind.Wood: Put(ref r, "isle_driftwood", s.At, 1f); break;
                    case SpotKind.CrabPile: Put(ref r, "isle_crab_pile", s.At, 1f); break;
                    case SpotKind.BlockedCave: Put(ref r, "isle_rockfall", s.At, 1f); break;
                    case SpotKind.Hut: Props.Add(new IslandProp { Name = "isle_hut", At = s.At, Yaw = 180f, Scale = 1f }); break;
                    case SpotKind.OldHut: Props.Add(new IslandProp { Name = "isle_oldhut", At = s.At, Yaw = 0f, Scale = 1f }); break;
                    case SpotKind.OldTree: Props.Add(new IslandProp { Name = "isle_old_tree", At = s.At - Vector3.up * 0.15f, Yaw = 0f, Scale = 1f }); break;
                    case SpotKind.Trunk: Props.Add(new IslandProp { Name = "isle_trunk", At = s.At - Vector3.up * 0.1f, Yaw = TrunkYaw(s.At), Scale = 1f }); break;
                    case SpotKind.Stone: Put(ref r, "isle_stones", s.At, 1f); break;
                    case SpotKind.Coconut: Props.Add(new IslandProp { Name = "isle_palm_low", At = s.At, Yaw = 0f, Scale = 1f }); break;
                    case SpotKind.Beacon: if (Kind != IslandKind.Green && Kind != IslandKind.Wild) Put(ref r, "isle_beacon", s.At, 1f); break; // the green one's comes with the fire
                    case SpotKind.Crabs: if (Kind != IslandKind.Lookout) Put(ref r, "isle_crab_holes", s.At, 1f); break; // no crabs on that one yet, and no model of their holes
                }
            }
            if (Hollow.Any) Props.Add(new IslandProp { Name = "isle_cave_vines", At = new Vector3(Hollow.Mouth.x, Hollow.Floor + Hollow.Height, Hollow.Mouth.y), Yaw = 180f, Scale = 1f });
            if (Kind == IslandKind.Hut) Props.Add(new IslandProp { Name = "isle_jetty", At = new Vector3(Landing.x + 5f, 0f, Landing.y - 1f), Yaw = 0f, Scale = 1f });
            if (IsLarge) Props.Add(new IslandProp { Name = "isle_wreck_ribs", At = new Vector3(-41f * M, Height(-41f * M, -16f) - 0.1f, -16f), Yaw = 60f * M, Scale = 1f });

            if (Kind == IslandKind.Wild) { Grow(ref r); return; }
            int palms = IsLarge ? 60 : Kind == IslandKind.CrabBeach ? 6 : Kind == IslandKind.Green ? 20 : 9, tries = palms * 30;
            for (int i = 0; i < tries && palms > 0; i++)
            {
                float a = r.Range(0f, 360f), rad = r.Range(0.35f, 1.05f) * LandRadius; var d = Chart2.Dir(a) * rad;
                float s = Shore(d.x, d.y), h = Height(d.x, d.y);
                bool jungle = IsLarge && h > 3f && h < 15f;
                if (h < 0.7f || (!jungle && (s > 12f || h > 4f)) || Slope(d.x, d.y) > 24f || !Free(d, IsLarge ? 3.4f : 2.8f) || InMeadow(d, 2f)) continue;
                Props.Add(new IslandProp { Name = r.Chance(0.7f) ? "isle_palm" : "isle_palm_bent", At = new Vector3(d.x, h - 0.1f, d.y), Yaw = a + r.Range(-40f, 40f), Scale = r.Range(0.85f, 1.25f) });
                palms--;
            }
            int rest = IsLarge ? 90 : Kind == IslandKind.Green ? 50 : 20;
            for (int i = 0; i < rest * 6 && rest > 0; i++)
            {
                var d = Chart2.Dir(r.Range(0f, 360f)) * (Mathf.Sqrt(r.Value) * (LandRadius + 3f));
                float h = Height(d.x, d.y), sl = Slope(d.x, d.y);
                if (h < -0.6f || !Free(d, 1.9f) || InMeadow(d, 0f) && r.Chance(0.75f)) continue;
                string name = h < 1.4f ? "isle_boulder" : sl < 32f ? (r.Chance(0.55f) ? "isle_bush" : r.Chance(0.5f) ? "isle_fern" : "isle_boulder") : null;
                if (name == null || (name == "isle_boulder" && r.Chance(0.35f))) continue;
                float turned = r.Range(0f, 360f); Props.Add(new IslandProp { Name = name == "isle_boulder" ? Boulder(turned) : name, At = new Vector3(d.x, h - 0.12f, d.y), Yaw = turned, Scale = r.Range(0.7f, 1.35f) });
                rest--;
            }
        }

        void Put(ref Rng r, string name, Vector3 at, float scale) => Props.Add(new IslandProp { Name = name, At = at, Yaw = r.Range(0f, 360f), Scale = scale });

        bool InMeadow(Vector2 p, float more) => (Kind == IslandKind.Green || Kind == IslandKind.Wild) && Mathf.Abs(p.x * M - MeadowPlain.x) < MeadowHalf.x + more && Mathf.Abs(p.y - MeadowPlain.y) < MeadowHalf.y + more;

        /// Keep paths, the landing, the cave and other things clear.
        bool Free(Vector2 p, float gap)
        {
            if (OnPath(p.x, p.y, out _) > 0.15f) return false;
            if (Mathf.Abs(p.x - Landing.x) < 4.5f && p.y < Landing.y + 9f) return false;
            // The dark mouth of a cave has to show from the beach.
            if (Hollow.Any) { CavePoint(p.x, p.y, out float al, out float sd); if (al > -14f && al < Hollow.Length + 1f && Mathf.Abs(sd) < Hollow.Half + 1.8f) return false; }
            if (Under != null && Under.Before(p.x, p.y, 1.1f)) return false;
            if (gap >= 1.9f) foreach (var d in doors) if (Chart2.Dist(d, p) < 3f) return false;
            foreach (var s in Spots) { float room = s.Kind == SpotKind.Store ? 4.2f : s.Kind == SpotKind.RopePost ? 2.6f : s.Kind == SpotKind.Beacon ? 2.6f : s.Kind == SpotKind.View && (Kind == IslandKind.Green || Kind == IslandKind.Wild) ? 4f : s.Kind == SpotKind.Rock ? 4.6f : s.Kind == SpotKind.Coconut ? 3.6f : s.Kind == SpotKind.Curtain ? 2.4f : Kind == IslandKind.Wild && (s.Kind == SpotKind.Camp || s.Kind == SpotKind.Slip) ? 4.4f : s.Kind == SpotKind.OldHut ? 4f : s.Kind == SpotKind.OldTree ? 4.2f : s.Kind == SpotKind.Trunk ? 4.6f : 0f; if (Chart2.Dist(V(s.At.x, s.At.z), p) < room) return false; }
            if (standing != null) return Roomy(p, gap) && (gap < 2.4f || !Gully(p));
            foreach (var o in Props) if (Mathf.Abs(o.At.x - p.x) < gap && Mathf.Abs(o.At.z - p.y) < gap) return false;
            return true;
        }
    }
}
