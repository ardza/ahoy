using System.Collections.Generic;
using UnityEngine;

namespace Ahoy.AtSea
{
    /// <summary>
    /// The cave under the high hill of the bigger island, as pure maths: where there is air and where there is rock, in the island's own space.
    /// In from the dell on the jungle side, round two bends to a chamber with a pool the sea breathes in, and out by another way behind the cove.
    /// IslandShape.Height goes on speaking of the outside of the hill: whoever is in here is under it, and asks this instead.
    /// </summary>
    public sealed partial class CavePlan
    {
        /// Somewhere along a passage: the middle of its floor, half its width and its height.
        public struct Point { public Vector3 At; public float Half, High; }
        /// A way in. Out: level, away from the hill.
        public struct Mouth { public Vector3 At, Out; public float Half, High; }

        /// From the jungle mouth to the cove mouth, through the chamber. The first and last lie a little outside.
        public readonly List<Point> Mid = new List<Point>();
        /// The pocket off the way in, where no light comes.
        public readonly List<Point> Side = new List<Point>();
        public readonly Mouth[] Mouths = new Mouth[2];
        public readonly Vector3 Chamber; public readonly float ChamberR = 4.7f, ChamberHigh = 5.2f;
        /// Middle of the pool, at the level of the still sea.
        public readonly Vector3 Pool; public readonly float PoolR = 2.4f;
        /// Where daylight falls in: the rim in the chamber's roof, and where the shaft above it ends.
        public readonly Vector3 Crack, CrackTop; public readonly float CrackR = 0.75f;
        /// Where something may lie: on the strand of the pool, and at the back of the pocket. Up on the floor.
        public readonly Vector3 OnStrand, InPocket;
        /// Everything of it lies between these.
        public readonly Vector3 Low, High;

        readonly IslandShape shape; readonly uint seed;
        struct Leg { public Vector3 A, B; public float Ha, Hb, Ta, Tb, Dark; }
        readonly List<Leg> legs = new List<Leg>();

        internal CavePlan(IslandShape s)
        {
            shape = s; seed = Hash.Mix(s.Seed, 0xCA7Eu); var r = new Rng(seed); float m = s.Side;
            float inY = JungleFloor, outY = CoveFloor, low = 1.25f; Vector3 P(float x, float y, float z) => new Vector3(x * m, y, z);
            float a = r.Range(-0.6f, 0.6f), b = r.Range(-0.6f, 0.6f), c = r.Range(-0.6f, 0.6f);
            Chamber = P(13.2f + 0.5f * c, low, 12.2f + 0.5f * a);
            Bend(Mid, 1.5f, 2.9f, P(-5.8f, inY + 0.6f, JungleZ), P(-4.4f, inY + 0.05f, JungleZ), P(-0.5f, inY - 0.1f, JungleZ + 0.3f), P(2.6f, inY - 0.35f, 6.6f + a), P(6.2f, 2f, 5.6f + a), P(9.4f, 1.6f, 8.2f), P(11.6f + c, low + 0.1f, 11.4f), P(9.6f, low + 0.1f, 14.6f), P(5.8f, 1.5f, 15.6f + 0.6f * b), P(2f, 1.75f, 17.6f), P(0.3f, 2f, 21f + b), P(CoveX, outY - 0.03f, 25f), P(CoveX, outY + 0.05f, 27.9f), P(CoveX, outY + 0.6f, 29.3f));
            Bend(Side, 1.05f, 2.3f, P(6f, 2.05f, 5.4f + a), P(7.8f, 2f, 3.4f + 0.5f * a), P(9.6f, 2.1f, 1.9f));
            Mouths[0] = new Mouth { At = P(-4f, inY, JungleZ), Out = new Vector3(-m, 0f, 0f), Half = 1.9f, High = 2.9f };
            Mouths[1] = new Mouth { At = P(CoveX, outY, 27.2f), Out = new Vector3(0f, 0f, 1f), Half = 1.9f, High = 2.8f };
            Pool = P(15.4f + 0.5f * c, 0f, 13.6f + 0.5f * a); Crack = P(14.4f + 0.5f * c, low + 4.9f, 12.6f + 0.5f * a); CrackTop = Crack + new Vector3(1.6f * m, 4.2f, -1.2f);
            Break(ref r, m);
            for (int i = 0; i + 1 < Mid.Count; i++) Add(Mid[i], Mid[i + 1], 0f, 0f);
            float n = Side.Count - 1; for (int i = 0; i < n; i++) Add(Side[i], Side[i + 1], i / n, (i + 1) / n);
            Vector3 from = new Vector3(1e9f, -1.7f, 1e9f), to = new Vector3(-1e9f, 0f, -1e9f);
            foreach (var l in legs) { Widen(l.A, l.Ha + 1f, l.Ta + 1f); Widen(l.B, l.Hb + 1f, l.Tb + 1f); } Widen(Chamber, ChamberR + 1.2f, ChamberHigh + 1f); Widen(CrackTop, 1.2f, 1.2f); Low = from; High = to;
            { var up = (Chamber - Pool) * (1f / (Chamber - Pool).magnitude); OnStrand = Down(Pool + new Vector3(up.x * 0.55f - up.z * m, 0f, up.z * 0.55f + up.x * m).normalized * (PoolR + 1.9f)); } InPocket = Down(Side[Side.Count - 1].At * 0.7f + Side[Side.Count - 2].At * 0.3f);
            void Widen(Vector3 p, float w, float h) { from.x = Mathf.Min(from.x, p.x - w); from.z = Mathf.Min(from.z, p.z - w); to.x = Mathf.Max(to.x, p.x + w); to.z = Mathf.Max(to.z, p.z + w); to.y = Mathf.Max(to.y, p.y + h); }
            Vector3 Down(Vector3 p) { p.y = Floor(p.x, p.z); return p; }
        }

        // Where the mouths are, before the island is turned about; IslandShape levels the ground before them.
        internal const float JungleZ = 8.6f, JungleFloor = 3.2f, CoveX = -0.9f, CoveFloor = 2.1f;

        void Add(Point a, Point b, float da, float db) => legs.Add(new Leg { A = a.At, B = b.At, Ha = a.Half, Hb = b.Half, Ta = a.High, Tb = b.High, Dark = (da + db) * 0.5f });

        /// Rounds the corners, a point about every metre.
        static void Bend(List<Point> into, float half, float high, params Vector3[] c)
        {
            for (int i = 0; i + 1 < c.Length; i++)
            {
                Vector3 a = c[Mathf.Max(i - 1, 0)], b = c[i], d = c[i + 1], e = c[Mathf.Min(i + 2, c.Length - 1)]; int n = Mathf.Max(1, Mathf.RoundToInt(Vector3.Distance(b, d) / 1.1f));
                for (int k = 0; k < n; k++)
                {
                    float t = k / (float)n, t2 = t * t, t3 = t2 * t; var p = 0.5f * (2f * b + (d - a) * t + (2f * a - 5f * b + 4f * d - e) * t2 + (3f * b - a - 3f * d + e) * t3); p.y = Mathf.Lerp(b.y, d.y, t);
                    into.Add(new Point { At = p, Half = half, High = high });
                }
            }
            into.Add(new Point { At = c[c.Length - 1], Half = half, High = high });
        }

        // ------------------------------------------------------------ air and rock

        static float SMin(float a, float b, float k) { float h = Mathf.Max(k - Mathf.Abs(a - b), 0f) / k; return Mathf.Min(a, b) - h * h * k * 0.25f; }

        /// The height of the floor here, going by the ways near by. Means something only in there.
        public float Floor(float x, float z)
        {
            float sum = 0f, all = 0f;
            foreach (var l in legs)
            {
                float ex = l.B.x - l.A.x, ez = l.B.z - l.A.z, px = x - l.A.x, pz = z - l.A.z, t = Mathf.Clamp01((px * ex + pz * ez) / (ex * ex + ez * ez + 1e-6f)); px -= ex * t; pz -= ez * t;
                float w = 1f / (px * px + pz * pz + 0.25f); w *= w * w; sum += w * (l.A.y + (l.B.y - l.A.y) * t); all += w;
            }
            float y = sum / all, cx = x - Chamber.x, cz = z - Chamber.z; y = Mathf.Lerp(Chamber.y, y, Chart2.Smooth01((Mathf.Sqrt(cx * cx + cz * cz) - ChamberR * 0.75f) / 1.6f));
            // A strand down into the pool, which can be walked up again on every side but the far one.
            cx = x - Pool.x; cz = z - Pool.z; float bowl = Mathf.Max(-1.05f, -1.05f + (Mathf.Sqrt(cx * cx + cz * cz) - 0.2f) * 0.47f);
            return SMin(y, bowl, 0.5f) + 0.05f * Noise.Smooth(seed, x / 1.9f, z / 1.9f);
        }

        /// Whether any of it lies above or below here.
        internal bool Near(float x, float z)
        {
            foreach (var l in legs)
            {
                float ex = l.B.x - l.A.x, ez = l.B.z - l.A.z, px = x - l.A.x, pz = z - l.A.z, t = Mathf.Clamp01((px * ex + pz * ez) / (ex * ex + ez * ez + 1e-6f)); px -= ex * t; pz -= ez * t;
                if (px * px + pz * pz < (l.Ha + 1f) * (l.Ha + 1f)) return true;
            }
            x -= Chamber.x; z -= Chamber.z; return x * x + z * z < (ChamberR + 1.3f) * (ChamberR + 1.3f);
        }

        /// How far it is to where the air ends, roughly, in metres: below 0 in the air, above 0 in rock. The hill's own surface isn't in it.
        public float Rock(Vector3 p)
        {
            float dome = Dome(p); if (dome > 1.5f) return dome;
            return -SMin(-dome, p.y - Floor(p.x, p.z), 0.4f); // earth and grit lie in the angle of floor and wall
        }

        float Dome(Vector3 p)
        {
            float d = 1e3f;
            foreach (var l in legs)
            {
                float ex = l.B.x - l.A.x, ez = l.B.z - l.A.z, px = p.x - l.A.x, pz = p.z - l.A.z, t = Mathf.Clamp01((px * ex + pz * ez) / (ex * ex + ez * ez + 1e-6f)); px -= ex * t; pz -= ez * t;
                float half = l.Ha + (l.Hb - l.Ha) * t, high = l.Ta + (l.Tb - l.Ta) * t, flat = px * px + pz * pz; if (flat > (half + 3f) * (half + 3f)) continue;
                d = SMin(d, Round(flat, p.y - (l.A.y + (l.B.y - l.A.y) * t), half, high), 0.7f);
            }
            float cx = p.x - Chamber.x, cz = p.z - Chamber.z; d = SMin(d, Round(cx * cx + cz * cz, p.y - Chamber.y, ChamberR, ChamberHigh), 1.2f);
            // The shaft the light comes down.
            { var e = CrackTop - Crack; var q = p - Crack; float t = Mathf.Clamp01(Vector3.Dot(q, e) / Vector3.Dot(e, e)); d = SMin(d, (q - e * t).magnitude - Mathf.Lerp(CrackR, CrackR * 0.8f, t), 0.6f); }
            if (d < 1.5f) d += 0.13f * (Noise.Smooth(seed + 1u, (p.x + 0.6f * p.y) / 2.1f, (p.z - 0.5f * p.y) / 2.1f) + 0.4f * Noise.Smooth(seed + 2u, (p.x - p.y) / 0.9f, (p.z + 0.8f * p.y) / 0.9f));
            return Ragged(p, d);
        }

        /// An arch: round above, nearly upright below. flat: how far to the side, squared. up: above the floor.
        static float Round(float flat, float up, float half, float high)
        {
            float mid = up - 0.45f * high, v = mid > 0f ? mid * half / (0.55f * high) : mid * 0.3f; return Mathf.Sqrt(flat + v * v) - half;
        }

        // ------------------------------------------------------------ for whoever is in there

        /// Whether this is under the hill, in the cave. slack: metres of doubt in their favour, for whoever was in there a moment ago.
        public bool Holds(Vector3 p, float slack = 0f) => p.x > Low.x && p.x < High.x && p.z > Low.z && p.z < High.z && p.y < High.y && Roofed(p) > 0.5f - slack && Rock(p + Vector3.up * 0.5f) < 0.6f;

        /// Metres in from the nearer mouth, below 0 outside.
        float Roofed(Vector3 p) { float a = In(Mouths[0], p), b = In(Mouths[1], p); return Mathf.Min(a, b); }
        static float In(in Mouth m, Vector3 p) => (m.At.x - p.x) * m.Out.x + (m.At.z - p.z) * m.Out.z;

        /// How far from the daylight: 0 at a mouth .. 1 five metres in; 0.6 where the crack lights it; up to 2 at the back of the pocket. The island's own space.
        public float Deep(Vector3 p)
        {
            if (p.x < Low.x || p.x > High.x || p.z < Low.z || p.z > High.z || p.y > High.y) return 0f;
            float inside = Mathf.Clamp01(Roofed(p) / 5f); if (inside <= 0f || Rock(p) > 1.2f) return 0f;
            float cx = p.x - Crack.x, cz = p.z - Crack.z, under = 1f - Chart2.Smooth01((Mathf.Sqrt(cx * cx + cz * cz) - 1.5f) / 4.5f), side = 0f, best = 1e3f;
            foreach (var l in legs)
            {
                float ex = l.B.x - l.A.x, ez = l.B.z - l.A.z, px = p.x - l.A.x, pz = p.z - l.A.z, t = Mathf.Clamp01((px * ex + pz * ez) / (ex * ex + ez * ez + 1e-6f)); px -= ex * t; pz -= ez * t;
                float d = px * px + pz * pz; if (d < best) { best = d; side = l.Dark; }
            }
            return Mathf.Lerp(inside, 0.6f, under * inside) + inside * Chart2.Smooth01(side * 1.4f);
        }

        /// Sand on the floor here, 0 .. 1: round the pool and at the cove end. a: how it frays, about 0 on average.
        public float Sand(Vector3 p, float a = 0f)
        {
            float x = p.x - Pool.x, z = p.z - Pool.z; return Mathf.Max(1f - Chart2.Smooth01((Mathf.Sqrt(x * x + z * z) - 5f - a) / 2f), Chart2.Smooth01((p.z - 23f - 2f * a) / 3f));
        }

        /// 0 in the open .. 1 indoors, for the camera.
        public float Indoors(Vector3 p) => p.x > Low.x && p.x < High.x && p.z > Low.z && p.z < High.z && p.y < High.y && Rock(p + Vector3.up) < 0.8f ? Mathf.Clamp01((Roofed(p) + 0.8f) / 2f) : 0f;

        /// Where somebody who stays outside waits for whoever is at p in there: before the nearer mouth.
        public Vector2 Wait(Vector3 p)
        {
            int n = 0; float best = 1e9f; for (int i = 0; i < 2; i++) { float d = Way(p, i); if (d < best) { best = d; n = i; } }
            var m = Mouths[n]; return new Vector2(m.At.x + m.Out.x * 2.6f, m.At.z + m.Out.z * 2.6f);
        }
        /// Metres on foot from here to a mouth.
        float Way(Vector3 p, int mouth)
        {
            int at = 0; float d = 1e9f; for (int i = 0; i < Mid.Count; i++) { float e = (Mid[i].At - p).sqrMagnitude; if (e < d) { d = e; at = i; } }
            float l = 0f; for (int i = mouth == 0 ? 0 : at; i < (mouth == 0 ? at : Mid.Count - 1); i++) l += Vector3.Distance(Mid[i].At, Mid[i + 1].At); return l;
        }

        /// Nothing may grow or lie here: before the mouths, and in what is cut away at them.
        internal bool Before(float x, float z, float room)
        {
            foreach (var m in Mouths) { float along = (x - m.At.x) * m.Out.x + (z - m.At.z) * m.Out.z, side = Mathf.Abs((x - m.At.x) * m.Out.z - (z - m.At.z) * m.Out.x); if (along > -3f && along < 5.5f && side < m.Half + room) return true; }
            return false;
        }
    }

    public sealed partial class IslandShape
    {
        /// The switch: the bigger island may have its cave.
        public static bool Caves = true;
        /// The cave under the high hill, or null: seven islands in ten have one.
        public CavePlan Under { get; private set; }

        static bool Hollowed(uint seed) => Hash.Unit(Hash.Mix(seed, 0x0CA7Eu)) < 0.7f;

        /// Level ground before its mouths, so that the hill stands up sharply behind.
        void Undermine()
        {
            if (!Caves || !Hollowed(Seed)) return;
            Level(-5.6f, CavePlan.JungleZ, 1.6f, -1.5f, 1.5f, CavePlan.JungleFloor, 2f); Level(CavePlan.CoveX, 28.6f, 1.6f, -0.9f, 2f, CavePlan.CoveFloor, 1f);
            Under = new CavePlan(this);
        }

        /// A boulder and big leaves before the way in on the jungle side: seen in passing it is a dark place behind them, and there is room to walk by. A boulder alone at the cove.
        void Overgrow()
        {
            var m = Under.Mouths[0]; Set(m, "isle_boulder", 2.1f, 2.45f, 1.3f, 40f); Set(m, "isle_bigleaf", 2.7f, 1.1f, 1.3f, 200f); Set(m, "isle_bigleaf", 1.5f, -1.9f, 1.55f, 75f); Set(m, "isle_fern", 2.9f, -2.1f, 1.2f, 10f);
            Set(Under.Mouths[1], "isle_boulder", 3f, 2.6f, 1.15f, 120f);
            // On the slabs, and hanging from the one overhead.
            Set(m, "isle_fern", 0.35f, -2.75f, 0.9f, 60f, 2.35f); Set(m, "isle_fern", 0.35f, 2.65f, 0.8f, 150f, 1.75f); Set(m, "isle_bigleaf", -0.2f, 1.7f, 0.8f, 290f, 3.3f);
            Hang(m, 1.22f, -0.95f, 1f, 3.12f); Hang(m, 0.88f, 1f, 0.8f, 3.3f); Hang(Under.Mouths[1], 0.7f, 1.7f, 0.8f, 3.4f);
            void Hang(CavePlan.Mouth w, float before, float aside, float scale, float up) => Set(w, "isle_vines", before, aside, scale, Mathf.Atan2(w.Out.x, w.Out.z) * Mathf.Rad2Deg, up);
            void Set(CavePlan.Mouth w, string name, float before, float aside, float scale, float yaw, float up = -1f)
            {
                aside *= M; float x = w.At.x + w.Out.x * before + w.Out.z * aside, z = w.At.z + w.Out.z * before - w.Out.x * aside; Props.Add(new IslandProp { Name = name, At = new Vector3(x, up < 0f ? Height(x, z) - 0.12f : w.At.y + up - 0.05f, z), Yaw = yaw, Scale = scale });
            }
        }
    }
}
