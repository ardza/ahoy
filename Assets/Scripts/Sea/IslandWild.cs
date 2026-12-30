using System.Collections.Generic;
using UnityEngine;

namespace Ahoy.AtSea
{
    /// Part of the first island that feels like a place of its own. Rough round shapes, for laying things out and for checks.
    public struct IslandArea { public string Name; public Vector2 At; public float R; }

    /// <summary>
    /// The first island, the bigger one: a landing beach, a meadow under a high hill, a jungle with a stream through it, a rocky side, and a
    /// cove at the back which can't be seen from where they land. Low ribs of rock stand between the places, so that the ways wind.
    /// Whatever stood on the green island stands here at much the same distances: hilltop over meadow, store, rope post.
    /// </summary>
    public sealed partial class IslandShape
    {
        /// The switch: the first leg goes to the bigger island. Off until everything on it works.
        public static bool Bigger = true;
        /// How much further out its landing beach lies than the green one's, metres.
        public const float WiderBy = 21f;

        /// A stream: where it runs, down to the sea. Y is the bed.
        public Path Stream { get; private set; }
        public const float StreamDeep = 0.42f, StreamHalf = 0.75f;
        /// The surface of its water, above the bed.
        public const float StreamFull = 0.24f;

        public readonly List<IslandArea> Areas = new List<IslandArea>();
        /// Middle of the meadow where the cairns stand, in the island's own space. Half its size is MeadowHalf.
        public Vector2 MeadowAt => new Vector2(MeadowPlain.x * M, MeadowPlain.y);
        /// The same before the island is turned about, as Meadow is for the green one.
        public Vector2 MeadowPlain => Kind == IslandKind.Wild ? new Vector2(12.5f, -14.5f) : Meadow;

        const float WildStoreX = -16f, WildStoreZ = 5f, WildRopeX = -12.6f, WildRopeZ = -0.4f;
        float StoreAtX => Kind == IslandKind.Wild ? WildStoreX : StoreX;
        float StoreAtZ => Kind == IslandKind.Wild ? WildStoreZ : StoreZ;

        void Wild(ref Rng r)
        {
            Land(0, -2, 49); Land(17, 12, 37); Land(-20, 8, 35); Land(-24, 24, 24); Land(20, 28, 25);
            // The outer country: the deep jungle in the west, the palm coast in the east, and two heads with the inlet between them. The landing side stays as it was.
            Land(-49, 0, 35.5f); Land(-42, 34, 37); Land(-32, 50, 27); Land(-41, -16, 30.5f); Land(49, 4, 35); Land(41, 40, 37); Land(41, -14, 29);
            Bay(-6.5f, 54, 12); Bay(-5, 68, 13); Bay(-3, 84, 15);
            // The high hill, seen from everywhere, and the lower one with the store in its foot.
            float top = J(ref r, 17f, 0.04f);
            Raise(12, 10, J(ref r, 18.5f, 0.04f), J(ref r, 14.5f, 0.04f), r.Range(-6f, 6f), top, 3.0f, 0.12f);
            Raise(WildStoreX, 13, 9, 8.5f, r.Range(-12f, 12f), J(ref r, 6.6f, 0.06f), 2.6f, 0.12f);
            // Ribs and knolls between the places: steep enough that one goes round.
            Raise(-9, -21, 3.4f, 7.5f, -12, J(ref r, 5.8f), 5f, 0.25f);          // meadow | jungle
            Raise(-13.5f, -39, 5.5f, 3.2f, 12, J(ref r, 5.2f), 5f, 0.25f);       // beach | jungle
            Raise(17, -34, 7.5f, 3.2f, 8, J(ref r, 5.4f), 5f, 0.25f);            // beach | meadow
            Raise(-38, -18, 2.8f, 5.2f, 14, J(ref r, 5.8f), 5f, 0.25f);          // in the jungle, beyond the stream
            Raise(-33, 6, 2.8f, 6f, -8, J(ref r, 5.6f), 5f, 0.25f);              // stream | outer way
            Raise(-25, 24, 8.5f, 4.2f, 14, J(ref r, 9.5f), 4f, 0.35f);           // spring | cove
            Raise(29, -8, 2.8f, 5.5f, 6, J(ref r, 5.4f), 5f, 0.25f);             // meadow | rocky side
            Raise(5, 34, 9f, 3f, -6, J(ref r, 6.4f), 5f, 0.25f);                 // hill | cove
            Raise(-10.5f, 23.5f, 5f, 3f, 4, J(ref r, 7.2f, 0.05f), 5f, 0.25f);   // behind the old hut, so that its roof isn't seen from the sea on the landing side
            // The arms of the cove.
            Raise(-27, 44, 4.5f, 6.5f, 22, J(ref r, 8.5f), 4f, 0.35f);
            Raise(9, 48, 4.8f, 6f, -20, J(ref r, 9.5f), 4f, 0.35f);

            Country(ref r);

            foreach (var p in Level1) Shelf(p.x, p.y, p.z);                       // where two meet, the later one counts
            foreach (var c in Nuts) Level(c.x, c.y, 1.9f, -1.9f, 3.1f, Mathf.Clamp(RawHeight(c.x * M, c.y + 1.5f), 0.8f, 2.6f), 2.6f);
            Level(WildStoreX, WildStoreZ, 1.7f, -1.6f, 3.3f, 2.4f); Level(WildRopeX, WildRopeZ, 1.1f, -2.2f, 0.6f, Mathf.Clamp(RawHeight(WildRopeX * M, WildRopeZ - 3.5f), 2.4f, 3.6f), 1.7f);
            Level(37.5f, -11, 3.6f, -3.6f, 3.6f, 2.6f);                           // for the big flat rock
            Level(33, -13, 1.2f, -1.2f, 1.2f, 2.7f, 2.2f);                         // the loose stones beside it
            // Room to build: a shelter in the jungle by the water or behind the cove, and a raft by the landing, above the tide, with sand down to the sea.
            Level(-22.8f, -26, 2.7f, -2.7f, 2.7f, 2.5f); Level(-12, 31, 2.7f, -2.7f, 2.7f, 1.7f, 3.2f); Level(8, -43.5f, 2.8f, -2.8f, 2.8f, 1f, 3.4f);
            Level(12, 3.4f, 1.5f, -1.3f, 1.6f, 0.93f * top, 1.4f);                // the edge one looks down from
            Undermine();
            Beach(0);

            // From the beach, and the fork.
            Way(1.5f, V(0, -46), V(-3, -41), V(1.5f, -35.5f), V(-1, -30));
            Way(1.4f, V(-1, -30), V(4, -27), V(1.5f, -21), V(-3, -13), V(-8, -7), V(-13, -6), V(WildRopeX - 2.4f, -1), V(WildStoreX, 2.2f));
            // Into the jungle, over the stream, up its far side and round to the cove.
            Way(1.1f, V(-1, -30), V(-9, -31.5f), V(-16.5f, -33), V(-18.5f, -28), V(-17.5f, -21), V(-23, -14), V(-30, -13), V(-37, -10.5f), V(-43, -7), V(-41, 0), V(-38.5f, 7), V(-41, 14), V(-38, 21), V(-36, 28), V(-29, 32), V(-22, 34), V(-15, 35.5f));
            // On this side of it to the spring, and from there to the store.
            Way(1.1f, V(-23, -14), V(-20, -7), V(-25, -2), V(-24, 6), V(-27.5f, 13));
            Way(1.1f, V(WildStoreX, 1.5f), V(-20, 2), V(-24, 6));
            // Round the meadow to the rocky side, and up the hill from behind.
            Way(1.3f, V(4, -27), V(12, -26.5f), V(21, -26), V(28, -20), V(33, -15.5f), V(38, -6), V(35, 1), V(38, 8));
            Walk(1.3f, V(38, 8), 2.8f, V(35, 15), 4.2f, V(32, 23), 6f, V(23, 27), 8.4f, V(12, 27), 10.6f, V(2, 24), 13f, V(-1, 16), 15f, V(6, 11), top - 0.2f, V(11, 9), top);
            // Down again on the other side, by the store: nobody has to go back the way they came.
            Walk(1.1f, V(-1, 16), 15f, V(-5, 21), 12.6f, V(-9.5f, 18.6f), 10.4f, V(-12.2f, 14), 7.9f, V(-10.6f, 8.6f), 5.5f, V(-9, 3), 3.4f, V(-9, -5), 2.6f);
            // The back way: from the climb down to the cove, and out to the point.
            Walk(1.2f, V(32, 23), 6f, V(31, 31), 4.6f, V(23, 37), 3.2f, V(17, 40), 2.6f, V(13, 38.5f), 2.4f);
            // Home along the west shore, where they haven't been: over the mouth of the stream to the landing.
            Way(1.1f, V(-43, -7), V(-44, -16), V(-41.5f, -24), V(-36, -32), V(-29, -39.5f), V(-22, -43.5f), V(-13, -45), V(-3, -44));
            Ways();
            Way(1.1f, V(13, 38.5f), V(4, 39.5f), V(-4, 37), V(-10, 35.5f));
            Walk(1.1f, V(31, 31), 4.6f, V(37, 32), 3.3f, V(41, 28), 2.2f);
            Run(V(-28.6f, 14.5f), V(-29.2f, 9), V(-29.4f, 2), V(-31, -5), V(-33.5f, -10), V(-31.5f, -17), V(-33.5f, -24), V(-31, -31), V(-26, -37), V(-23.5f, -43), V(-22, -51));

            Spot(SpotKind.Spring, -28, 15.5f); Spot(SpotKind.Fruit, -28, -28); Spot(SpotKind.Fruit, -44, 9.5f); Spot(SpotKind.Fruit, 33.5f, 11); Spot(SpotKind.Fruit, 25, -30); Spot(SpotKind.Fruit, -58, 28); Spot(SpotKind.Fruit, 53, 40);
            Spot(SpotKind.Wood, Strand(-40, -28.5f, 1f)); Spot(SpotKind.Wood, Strand(66, -16, 0.8f)); Spot(SpotKind.Wood, -6, 36);
            Spot(SpotKind.View, 12, 3f); Spot(SpotKind.Beacon, 14, 11); Spot(SpotKind.Store, WildStoreX, WildStoreZ); Spot(SpotKind.RopePost, WildRopeX, WildRopeZ);
            Spot(SpotKind.Rock, 37.5f, -11); foreach (var c in Nuts) Spot(SpotKind.Coconut, c.x, c.y);
            if (Overgrown) foreach (var c in Growths) Spot(SpotKind.Curtain, c.x, c.y);

            Index();
            // For living here later: nothing uses these yet.
            Spot(SpotKind.OldHut, -12, 31); Spot(SpotKind.OldTree, -27, -17.5f); Spot(SpotKind.Camp, -22.8f, -26); Spot(SpotKind.Slip, 8, -43.5f);
            Spot(SpotKind.Fibre, -14.2f, -28); Spot(SpotKind.Fibre, -39, 2.5f); Spot(SpotKind.Fibre, -34, 30); Spot(SpotKind.Trunk, -33, -21); Spot(SpotKind.Trunk, -42, 17); Spot(SpotKind.Trunk, 26, 34);
            Spot(SpotKind.Stone, 33, -13); Spot(SpotKind.Stone, 39, 11); Spot(SpotKind.Stone, -23, 29.5f); Spot(SpotKind.Pools, Strand(-80, 6, 0.6f)); Spot(SpotKind.Pools, 5, 42); Spot(SpotKind.Oysters, Strand(21, -42, 0.6f)); Spot(SpotKind.Oysters, Strand(80, -8, 0.6f));
            foreach (var c in Sand) Spot(SpotKind.Crabbing, Strand(c.x, c.y, 1.1f));

            Area("Landing beach", 0, -46, 12); Area("Meadow", 12.5f, -14.5f, 13); Area("Jungle", -23, -22, 13); Area("Far side of the stream", -40, -2, 12); Area("Spring", -27, 12, 8);
            Area("Store", -15, 1, 7); Area("Rocky side", 38, -7, 11); Area("Hill", 11, 9, 11); Area("Point", 60, 58, 8); Area("Cove", -9, 37, 10);
            Area("Deep jungle", -58, 8, 14); Area("Giants", -61, -13, 9); Area("Old camp", -51, 36, 7); Area("West beach", -76, 4, 8); Area("North head", -36, 58, 9); Area("Wreck", 74, 2, 9); Area("Knoll", 60, 20, 8); Area("Far wood", 46, 45, 11);
        }

        // ------------------------------------------------------------ the outer country

        /// A ridge along a line: steep on both sides, so that one goes round it.
        struct Wall { public float Ax, Az, Bx, Bz, Half, H, X0, X1, Z0, Z1; }
        readonly List<Wall> walls = new List<Wall>();
        void Ridge(float half, float h, params Vector2[] p)
        {
            for (int i = 0; i + 1 < p.Length; i++)
            {
                var w = new Wall { Ax = p[i].x * M, Az = p[i].y, Bx = p[i + 1].x * M, Bz = p[i + 1].y, Half = half, H = h }; float o = half * 1.25f;
                w.X0 = Mathf.Min(w.Ax, w.Bx) - o; w.X1 = Mathf.Max(w.Ax, w.Bx) + o; w.Z0 = Mathf.Min(w.Az, w.Bz) - o; w.Z1 = Mathf.Max(w.Az, w.Bz) + o; walls.Add(w);
            }
        }
        /// A place with ridges all round it but for two gaps: shut is the one with growth across it, open the one that has to be looked for. Degrees from the middle, 0 is +Z.
        /// Gaps where nothing solid may stand.
        readonly List<Vector2> doors = new List<Vector2>(); readonly List<(Vector2, Vector2, float)> posts = new List<(Vector2, Vector2, float)>();
        void Nook(float x, float z, float round, float h, float shut, float open)
        {
            const float half = 2.3f; float a = Mathf.Asin((half + 1.5f) / round) * Mathf.Rad2Deg, b = Mathf.Asin((half + 1.25f) / round) * Mathf.Rad2Deg; while (open < shut) open += 360f; { var d = V(x, z) + Chart2.Dir(open) * round; doors.Add(V(d.x * M, d.y)); } Arc(shut + a, open - b); Arc(open + b, shut + 360f - a);
            void Arc(float from, float to) { int n = Mathf.Max(1, Mathf.CeilToInt((to - from) / 28f)); var l = new Vector2[n + 1]; for (int i = 0; i <= n; i++) l[i] = V(x, z) + Chart2.Dir(from + (to - from) * i / n) * round; Ridge(half, h, l); }
        }

        /// The ridges, on top of what is there.
        float Ridges(float h, float x, float z)
        {
            for (int i = 0; i < walls.Count; i++)
            {
                var w = walls[i]; if (x < w.X0 || x > w.X1 || z < w.Z0 || z > w.Z1) continue;
                float ex = w.Bx - w.Ax, ez = w.Bz - w.Az, px = x - w.Ax, pz = z - w.Az, t = Mathf.Clamp01((px * ex + pz * ez) / (ex * ex + ez * ez + 1e-6f)); px -= ex * t; pz -= ez * t;
                float d2 = (px * px + pz * pz) / (w.Half * w.Half); if (d2 > 1.5f) continue;
                float y = w.H * (1f - d2 * d2 * Mathf.Sqrt(d2)); if (y < -3f) continue; y += 0.25f * Mathf.Sin(y * 2.1f) + 0.5f * Noise.Smooth(Seed + 51u, x / 4f, z / 4f) * Mathf.Clamp01(y); h = SMax(h, y, 1.2f);
            }
            return h;
        }

        /// The switch: growth hangs across the gaps, to be cut. Off, they stand open.
        public static bool Overgrown = true;
        /// Which way one goes through the growth at this spot, degrees in the island's own space. And how far it reaches: half its width, height and depth.
        public float Through(int spot) { int n = 0; for (int i = 0; i < spot; i++) if (Spots[i].Kind == SpotKind.Curtain) n++; return Growths[n].z * M; }
        public static readonly Vector3 GrowthHalf = new Vector3(1.9f, 1.45f, 0.35f);
        /// Where something may lie in the hidden places, on the ground. The old camp comes first and has two.
        public Vector3[] Hidden() { if (Kind != IslandKind.Wild) return new Vector3[0]; var l = new Vector3[Hides_.Length]; for (int i = 0; i < l.Length; i++) { var p = Hides_[i]; l[i] = new Vector3(p.x * M, Height(p.x * M, p.y), p.y); } return l; }
        static readonly Vector2[] Hides_ = { new Vector2(-51.6f, 37.4f), new Vector2(-70.6f, 26.4f), new Vector2(-36, 59), new Vector2(-49.6f, 34.6f) };

        /// Where growth hangs across a gap: x, z, and which way one goes through it, degrees. The cutlass takes it down.
        static readonly Vector3[] Growths = { new Vector3(-49, 15, 90), new Vector3(-63.2f, 23.6f, 110), new Vector3(-55.5f, 41.4f, 320), new Vector3(-36, 50.8f, 180), new Vector3(52, 27.8f, 0), new Vector3(-20.7f, -38.4f, 0) };

        void Country(ref Rng r)
        {
            foreach (var g in Growths) { var d = Chart2.Dir(g.z) * 1.5f; doors.Add(V((g.x + d.x) * M, g.y + d.y)); doors.Add(V((g.x - d.x) * M, g.y - d.y)); }
            // Rock to either side of each, as high above the ground there as anywhere.
            foreach (var g in Growths) { float b = RawHeight(g.x * M, g.y) + 3.4f; var o = Chart2.Dir(g.z + 90f); foreach (float k in new[] { -1f, 1f }) posts.Add((V(g.x, g.y) + o * (3.55f * k), V(g.x, g.y) + o * (4.6f * k), b)); }
            // Between the old way along the stream and the deep jungle: one goes round it by the south or the north, or through where it has grown shut.
            Ridge(2.4f, J(ref r, 6.2f), V(-48, 3.5f), V(-49.5f, 11.2f)); Ridge(2.4f, J(ref r, 6f), V(-49, 18.8f), V(-47.5f, 25), V(-46.5f, 29.5f));
            Nook(-70, 26, 7.2f, J(ref r, 6f), 110, 280);                             // west, by the shore
            Nook(-51, 36, 7f, J(ref r, 5.8f), 320, 135);                             // the old camp
            Nook(-36, 58, 7.2f, J(ref r, 6f), 180, 30);                              // north head
            // Banks along the winding way in the deep jungle.
            Ridge(2.2f, J(ref r, 5.4f), V(-62, 7), V(-57, 9)); Ridge(2.2f, J(ref r, 5.6f), V(-57, -7), V(-50, -11)); Ridge(2.2f, J(ref r, 5.2f), V(-70, -3), V(-71, -10));
            // The far wood, and the knoll in the east with a place to look out from.
            Ridge(2.4f, J(ref r, 5.8f), V(41, 36), V(48.2f, 35), V(48.2f, 28)); Ridge(2.4f, J(ref r, 5.8f), V(55.8f, 28), V(58, 34)); Ridge(2.2f, J(ref r, 5.2f), V(44, 56), V(52, 54));
            Raise(61, 18, J(ref r, 11f, 0.05f), J(ref r, 8.5f, 0.05f), 10, J(ref r, 8.2f, 0.05f), 2.6f, 0.15f);
            // By the landing: straight into the jungle past the rib, the first growth anybody comes by. Or round by the mouth of the stream.
            Ridge(2.2f, J(ref r, 4.8f), V(-24.6f, -38.6f), V(-23.8f, -33.8f));
            foreach (var (from, to, high) in posts) Ridge(1.6f, high, from, to); posts.Clear();
        }

        void Ways()
        {
            // Through the deep jungle, round the outside, and back to the way to the cove.
            Way(1f, V(-43, -7), V(-50, -5), V(-55, 1), V(-63, 0), V(-68, 6), V(-66, 14), V(-58, 17), V(-56, 24), V(-62, 32.5f), V(-61, 42), V(-54, 47), V(-45, 44), V(-41, 36), V(-36, 28));
            Way(1f, V(-49, 15), V(-54, 16), V(-58, 17)); Way(0.9f, V(-41, 14), V(-45, 15), V(-49, 15));
            Way(1f, V(-68, 6), V(-73, 3), V(-78, 4));
            Way(1f, V(-44, -16), V(-51, -19), V(-58, -16), V(-65, -8), V(-63, 0));
            // Round the north head.
            Way(1f, V(-45, 44), V(-41, 49), V(-34, 49), V(-29.5f, 52.5f), V(-22.5f, 51), V(-19.5f, 45), V(-17, 38), V(-15, 35.5f));
            // East: to the wreck, along the palm coast, over the knoll or round it, through the far wood to the point, and to the cove.
            Way(1.3f, V(38, -6), V(47, -8), V(57, -5), V(66, -1), V(73, 1)); Way(1.2f, V(66, -1), V(74, 11), V(75, 22), V(68, 32), V(58, 38), V(56, 46), V(60, 56));
            Way(1f, V(56, 46), V(48, 48), V(38, 50), V(28, 47), V(21, 42), V(17, 40)); Way(1f, V(41, 28), V(45, 24), V(52, 27.8f), V(52.5f, 33), V(58, 38));
            Walk(1.1f, V(47, -8), 2.6f, V(50, 2), 3f, V(52, 11), 4.6f, V(57, 15), 6.8f, V(61, 18), 8f);
            Walk(1f, V(61, 18), 8f, V(66, 21), 6f, V(71, 22), 3.6f, V(75, 22), 2.4f);
        }

        /// The first place on the way out from the middle to here that lies this low: spots along the sea are given by where they look.
        Vector2 Strand(float x, float z, float low)
        {
            // Where the beach falls away steeply just there, a few steps to one side.
            Vector2 best = default; float least = 1e6f, to = Mathf.Atan2(x, z) * Mathf.Rad2Deg;
            for (int i = 0; i < 9; i++)
            {
                var way = Chart2.Dir(to + (i % 2 == 0 ? i : -i - 1) * 1.5f); float d = 30f; while (d < LandRadius + 4f && RawHeight(way.x * d * M, way.y * d) > low) d += 0.25f; var p = way * d; float px = p.x * M;
                float ax = RawHeight(px + 0.6f, p.y) - RawHeight(px - 0.6f, p.y), az = RawHeight(px, p.y + 0.6f) - RawHeight(px, p.y - 0.6f), steep = Mathf.Sqrt(ax * ax + az * az) / 1.2f;
                if (steep < 0.24f) return p; if (steep < least) { least = steep; best = p; }
            }
            return best;
        }
        void Spot(SpotKind k, Vector2 p) => Spot(k, p.x, p.y);

        /// Small level places for what stands on the slopes: x, z, half as wide.
        static readonly Vector3[] Level1 = { new Vector3(-28, -28, 0.8f), new Vector3(-44, 9.5f, 1f), new Vector3(33.5f, 11, 1f), new Vector3(25, -30, 1f), new Vector3(-28, 15.5f, 1.5f), new Vector3(-14.2f, -28, 0.8f), new Vector3(-39, 2.5f, 1f),
            new Vector3(-34, 30, 1f), new Vector3(-27, -17.5f, 2f), new Vector3(-42, 17, 1.5f), new Vector3(26, 34, 1.5f), new Vector3(39, 11, 1f), new Vector3(-23, 29.5f, 1f), new Vector3(-58, 28, 1f), new Vector3(53, 40, 1f) };
        void Shelf(float x, float z, float half) => Level(x, z, half, -half, half, Mathf.Clamp(RawHeight(x * M, z), 0.9f, 6f), 1.6f);

        // The paths by place, four metres a side, because the ground is asked for tens of thousands of times.
        struct Bit { public int Path; public Vector3 A, B; }
        Bit[][] byPlace; const float Place = 4f; int places; float placeFrom;
        void Index()
        {
            placeFrom = -(LandRadius + 16f); places = Mathf.CeilToInt(-2f * placeFrom / Place); var l = new List<Bit>[places * places];
            for (int n = 0; n < Paths.Count; n++)
            {
                var p = Paths[n]; float reach = p.Half + 5f;
                for (int i = 0; i + 1 < p.P.Length; i++)
                {
                    Vector3 a = p.P[i], b = p.P[i + 1];
                    int x0 = At(Mathf.Min(a.x, b.x) - reach), x1 = At(Mathf.Max(a.x, b.x) + reach), z0 = At(Mathf.Min(a.z, b.z) - reach), z1 = At(Mathf.Max(a.z, b.z) + reach);
                    for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) (l[z * places + x] ??= new List<Bit>()).Add(new Bit { Path = n, A = a, B = b });
                }
            }
            var done = new Bit[l.Length][]; for (int i = 0; i < l.Length; i++) done[i] = l[i]?.ToArray();
            byPlace = done;
            int At(float v) => Mathf.Clamp(Mathf.FloorToInt((v - placeFrom) / Place), 0, places - 1);
        }

        /// As OnPath, from the bits of path near by.
        float OnPathNear(float x, float z, out float y)
        {
            y = 0f; int cx = Mathf.FloorToInt((x - placeFrom) / Place), cz = Mathf.FloorToInt((z - placeFrom) / Place); if (cx < 0 || cz < 0 || cx >= places || cz >= places) return 0f;
            var near = byPlace[cz * places + cx]; if (near == null) return 0f;
            float best = 0f;
            for (int i = 0; i < near.Length;)
            {
                int n = near[i].Path; float half = Paths[n].Half, bd = (half + 5f) * (half + 5f), by = 0f;
                for (; i < near.Length && near[i].Path == n; i++)
                {
                    Vector3 a = near[i].A, b = near[i].B; float ex = b.x - a.x, ez = b.z - a.z, px = x - a.x, pz = z - a.z, t = Mathf.Clamp01((px * ex + pz * ez) / (ex * ex + ez * ez + 1e-6f));
                    px -= ex * t; pz -= ez * t; float d = px * px + pz * pz; if (d < bd) { bd = d; by = a.y + (b.y - a.y) * t; }
                }
                float w = 1f - Chart2.Smooth01((Mathf.Sqrt(bd) - half) / Mathf.Clamp(1.6f + by * 0.16f, 2.2f, 5f)); if (w > best) { best = w; y = by; }
            }
            return best;
        }

        /// Where crabs come out of the sand.
        static readonly Vector2[] Sand = { new Vector2(-32, -39), new Vector2(26, -37), new Vector2(80, 14), new Vector2(-64, -34) };
        /// Trunks lie across what is there to cross.
        float TrunkYaw(Vector3 at) => at.z < 0f ? 8f * M : at.x * M < 0f ? 70f * M : -35f * M;

        // ------------------------------------------------------------ what stands in the way

        /// Something with corners that stops people. In its own prop's space: middle, half its size, and turned with it.
        public struct Block { public Vector3 At, Half; public float Yaw; }
        List<Block> blocks;
        /// The old hut: walls that still stand, the beam that fell, what is in it. The floor can be walked on and stops nobody.
        public static readonly Vector3 HutFloor = new Vector3(2f, 0.075f, 1.7f);
        public static readonly Vector3[] HutParts =
        {
            new Vector3(0f, 1.1f, -1.64f), new Vector3(2f, 1.05f, 0.06f), new Vector3(-1.94f, 1.1f, 0f), new Vector3(0.06f, 1.05f, 1.7f),          // back, left
            new Vector3(-1.3f, 1.1f, 1.64f), new Vector3(0.7f, 1.05f, 0.06f), new Vector3(1.3f, 1.1f, 1.64f), new Vector3(0.7f, 1.05f, 0.06f),   // either side of the door
            new Vector3(-0.7f, 0.35f, -1.15f), new Vector3(0.95f, 0.2f, 0.4f), new Vector3(1.35f, 0.4f, -0.95f), new Vector3(0.14f, 0.3f, 0.7f), // bed, beam
        };
        /// Where something may lie in it: on the shelf, by the fallen beam, in the open sea chest. Heights above its foot.
        public static readonly Vector3[] HutFinds = { new Vector3(-1.74f, 1.16f, 0.45f), new Vector3(0.85f, 0.15f, -0.55f), new Vector3(-1.4f, 0.32f, 1.05f) };

        public List<Block> Corners()
        {
            if (blocks != null) return blocks; var l = new List<Block>();
            foreach (var p in Props)
                if (p.Name == "isle_oldhut") for (int i = 0; i < HutParts.Length; i += 2) l.Add(new Block { At = p.At + HutParts[i], Half = HutParts[i + 1], Yaw = p.Yaw });
                else if (p.Name == "isle_trunk") l.Add(new Block { At = p.At + Vector3.up * 0.4f, Half = new Vector3(4f, 0.36f, 0.36f), Yaw = p.Yaw });
                else if (p.Name == "isle_wreck_ribs") for (int i = 0; i < WreckParts.Length; i += 2) { var o = WreckParts[i]; float a = p.Yaw * Mathf.Deg2Rad, c = Mathf.Cos(a), n = Mathf.Sin(a); l.Add(new Block { At = p.At + new Vector3(o.x * c + o.z * n, o.y, o.z * c - o.x * n), Half = WreckParts[i + 1], Yaw = p.Yaw }); }
            for (int i = 0; i < Spots.Count; i++) if (Spots[i].Kind == SpotKind.Curtain) l.Add(new Block { At = Spots[i].At + Vector3.up * GrowthHalf.y, Half = GrowthHalf, Yaw = Through(i) });
            if (Under != null) l.AddRange(Under.Feet());
            return blocks = l;
        }
        /// True where nobody can stand for something with corners, within room of it. Nothing of the kind on the other islands.
        public bool Blocks(float x, float z, float room)
        {
            if (Kind != IslandKind.Wild) return false;
            foreach (var b in Corners())
            {
                float a = b.Yaw * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a), dx = x - b.At.x, dz = z - b.At.z;
                if (Mathf.Abs(dx * c - dz * s) < b.Half.x + room && Mathf.Abs(dx * s + dz * c) < b.Half.z + room) return true;
            }
            return false;
        }
        /// What one runs into on the wreck: her two sides and the stem. Middle and half its size, one after the other. One walks in at the stern.
        public static readonly Vector3[] WreckParts = { new Vector3(-1.65f, 1.1f, 0f), new Vector3(0.22f, 1.1f, 3.6f), new Vector3(1.65f, 1.1f, 0f), new Vector3(0.22f, 1.1f, 3.6f), new Vector3(0f, 1.1f, 4.2f), new Vector3(0.5f, 1.1f, 0.35f) };
        /// The broad trees of the jungle: broad, tall and leaning, low and forked.
        public static readonly string[] JungleTrees = { "isle_jungle_tree", "isle_jungle_tree_b", "isle_jungle_tree_c" };
        public static bool JungleTree(string name) => name.StartsWith("isle_jungle_tree", System.StringComparison.Ordinal);
        /// The three boulders: how thick, how high above their foot, at scale 1. The second is long and low, the third tall and split.
        public static bool Boulder(string name, out float thick, out float high)
        {
            thick = high = 0f; if (!name.StartsWith("isle_boulder", System.StringComparison.Ordinal)) return false;
            if (name == "isle_boulder_b") { thick = 0.85f; high = 0.6f; } else if (name == "isle_boulder_c") { thick = 0.7f; high = 1.3f; } else { thick = 0.7f; high = 1.05f; } return true;
        }
        /// Which of them lies here. By the way it is turned, so that nothing else on the island moves for it.
        static string Boulder(float yaw) { int n = (int)(yaw * 7f) % 5; return n < 2 ? "isle_boulder" : n < 4 ? "isle_boulder_b" : "isle_boulder_c"; }

        /// How thick the round things of the bigger island are, where one walks into them.
        public static float Post(IslandProp p) => p.Name == "isle_palm_low" ? 0.3f * p.Scale : JungleTree(p.Name) ? 0.36f * p.Scale : p.Name == "isle_old_tree" ? 1.05f * p.Scale : p.Name == "prop_crate" ? 0.5f * p.Scale : 0f;

        /// Fresh water: the nearest place to drink from here, on the surface. The spring, and all of the stream down to where the sea comes in.
        public Vector3 WaterBy(float x, float z)
        {
            Vector3 best = default; float near = float.MaxValue;
            foreach (var s in Spots) if (s.Kind == SpotKind.Spring) { float d = (s.At.x - x) * (s.At.x - x) + (s.At.z - z) * (s.At.z - z); if (d < near) { near = d; best = s.At; } }
            if (Stream != null) for (int i = 0; i + 1 < Stream.P.Length && Stream.P[i + 1].y + StreamFull > 0.45f; i++)
                {
                    Vector3 a = Stream.P[i], b = Stream.P[i + 1]; float ex = b.x - a.x, ez = b.z - a.z, t = Mathf.Clamp01(((x - a.x) * ex + (z - a.z) * ez) / (ex * ex + ez * ez + 1e-6f)); var p = a + (b - a) * t; float d = (p.x - x) * (p.x - x) + (p.z - z) * (p.z - z);
                    if (d < near) { near = d; p.y += StreamFull; best = p; }
                }
            return best;
        }

        /// The leaning palms with coconuts: x, z. They lean to +Z, over level ground.
        static readonly Vector2[] Nuts = { new Vector2(-8, -45), new Vector2(43, 5), new Vector2(-17.5f, 35) };

        void Area(string name, float x, float z, float r) => Areas.Add(new IslandArea { Name = name, At = V(x * M, z), R = r });

        /// A path that lies on the ground as it is, evened out along its length.
        void Way(float half, params Vector2[] pts)
        {
            var l = new List<Vector3>();
            foreach (var p in pts) l.Add(new Vector3(p.x, Mathf.Clamp(RawHeight(p.x * M, p.y), 1.1f, 3.4f), p.y));
            for (int i = 1; i + 1 < l.Count; i++) { var v = l[i]; v.y = 0.25f * l[i - 1].y + 0.5f * v.y + 0.25f * l[i + 1].y; l[i] = v; }
            AddPath(l, half);
        }

        /// The stream, from its spring to the sea. Its bed only ever goes down.
        void Run(params Vector2[] pts)
        {
            var l = new List<Vector3>(); foreach (var p in pts) l.Add(new Vector3(p.x, 0f, p.y));
            AddPath(l, StreamHalf); var way = Paths[Paths.Count - 1]; Paths.RemoveAt(Paths.Count - 1);
            var q = way.P; float bed = 99f;
            for (int i = 0; i < q.Length; i++) { bed = Mathf.Min(bed - 0.004f, SkinDry(q[i].x, q[i].z) - StreamDeep); q[i].y = bed; }
            Stream = way;
        }

        /// How far from the middle of the stream, and the bed there. Big if nowhere near.
        public float FromStream(float x, float z, out float bed)
        {
            bed = 0f; var p = Stream; if (p == null) return 1e3f; const float reach = 4f;
            if (x < p.x0 - reach || x > p.x1 + reach || z < p.z0 - reach || z > p.z1 + reach) return 1e3f;
            float bd = 1e6f;
            for (int i = 0; i + 1 < p.P.Length; i++)
            {
                Vector3 a = p.P[i], b = p.P[i + 1]; float ex = b.x - a.x, ez = b.z - a.z, px = x - a.x, pz = z - a.z, t = Mathf.Clamp01((px * ex + pz * ez) / (ex * ex + ez * ez + 1e-6f)), d = (px - ex * t) * (px - ex * t) + (pz - ez * t) * (pz - ez * t);
                if (d < bd) { bd = d; bed = a.y + (b.y - a.y) * t; }
            }
            return Mathf.Sqrt(bd);
        }

        /// Banks that can be stepped down anywhere, so the water never stops anybody.
        float Carved(float h, float x, float z)
        {
            float d = FromStream(x, z, out float bed); if (d > 3.4f) return h;
            return Mathf.Lerp(Mathf.Min(bed, h), h, Chart2.Smooth01((d - StreamHalf * 0.4f) / 1.9f));
        }

        /// Broad swells in the ground, away from the shore, so that it isn't a table.
        float Rolling(float s, float x, float z) => Kind != IslandKind.Wild || s < 9f ? 0f : 0.75f * (1f + Noise.Smooth(Seed + 31u, x / 17f, z / 17f)) * Chart2.Smooth01((s - 9f) / 10f) * (1f - 0.8f * Flat(x, z));
        float Flat(float x, float z) { float o = Mathf.Max(Mathf.Abs(x * M - MeadowPlain.x) - MeadowHalf.x, Mathf.Abs(z - MeadowPlain.y) - MeadowHalf.y); return 1f - Chart2.Smooth01(o / 5f); }

        // ------------------------------------------------------------ what grows

        /// <summary>
        /// How thick it grows here, 0 bare .. 1 a thicket. In patches with clearings between; thin along the paths, where one looks far, and
        /// none at all in the meadow, by the store, round the hilltop or on the sand.
        /// </summary>
        public float Growth(float x, float z)
        {
            // The dear questions last: most places are answered before them.
            float g = Wants(x, z); if (g < 0.02f) return 0f;
            return Grown(g, Height(x, z));
        }
        static float Grown(float g, float h) => h < 1.5f || h > 13f ? 0f : Mathf.Clamp01(g * Chart2.Smooth01((h - 1.5f) / 0.5f));
        /// least: below this nobody cares how much exactly, and the answer is 0.
        float Wants(float x, float z, float least = 0.02f)
        {
            float px = x * M, jungle = 0f;
            foreach (var j in Thick) jungle = Mathf.Max(jungle, 1f - Chart2.Smooth01((Mathf.Sqrt((px - j.x) * (px - j.x) + (z - j.y) * (z - j.y)) - j.z) / 6f));
            float patch = Chart2.Smooth01((Noise.Smooth(Seed + 41u, x / 8f, z / 8f) + 0.15f) / 0.5f), g = Mathf.Max(jungle * Mathf.Lerp(0.55f, 1f, patch), 0.75f * patch);
            if (g < least) return 0f;
            foreach (var c in Clear) g *= Chart2.Smooth01((Mathf.Sqrt((px - c.x) * (px - c.x) + (z - c.y) * (z - c.y)) - c.z) / 2f);
            g *= 1f - Flat(x, z); if (g < least) return 0f;
            return g * (1f - Chart2.Smooth01((OnPath(x, z, out _) - 0.05f) / 0.5f)) * Chart2.Smooth01((FromStream(x, z, out _) - 0.9f) / 0.8f);
        }
        /// Where the jungle is: x, z and how far it reaches.
        static readonly Vector3[] Thick = { new Vector3(-24, -23, 10), new Vector3(-38, -6, 8), new Vector3(-30, 1, 6), new Vector3(-39, 14, 7), new Vector3(-33, 30, 5), new Vector3(27, 35, 4),
            new Vector3(-56, -12, 12), new Vector3(-60, 6, 12), new Vector3(-61, 24, 12), new Vector3(-52, 41, 11), new Vector3(-38, 55, 9), new Vector3(47, 42, 12), new Vector3(34, 50, 6) };
        static readonly Vector3[] Clear = { new Vector3(-22.8f, -26, 3.8f), new Vector3(-28, 14, 3.6f), new Vector3(-42, -3.5f, 2.8f), new Vector3(WildStoreX, 0.5f, 5.5f), new Vector3(12, 4, 7), new Vector3(37.5f, -11, 5), new Vector3(0, -31, 3), new Vector3(-12, 34, 6),
            new Vector3(-70, 26, 2.6f), new Vector3(-51, 36, 3f), new Vector3(-36, 58, 2.6f), new Vector3(74, 2, 7), new Vector3(61, 18, 4), new Vector3(-60.5f, -10.5f, 3), new Vector3(-54, -24, 3), new Vector3(-67, -17, 3) };

        // What stands already, four metres a side: hundreds of plants each ask thousands of times whether there is room.
        List<Vector2>[] standing; int counted;
        bool Roomy(Vector2 p, float gap)
        {
            for (; counted < Props.Count; counted++) { var a = Props[counted].At; (standing[Cell(a.z) * places + Cell(a.x)] ??= new List<Vector2>()).Add(V(a.x, a.z)); }
            for (int z = Cell(p.y - gap); z <= Cell(p.y + gap); z++) for (int x = Cell(p.x - gap); x <= Cell(p.x + gap); x++)
                { var l = standing[z * places + x]; if (l != null) foreach (var o in l) if (Mathf.Abs(o.x - p.x) < gap && Mathf.Abs(o.y - p.y) < gap) return false; }
            return true;
        }
        /// Slope where the height is known already: two more heights instead of a whole normal.
        bool Steeper(float x, float z, float h, float deg) { float t = Mathf.Sin(deg * Mathf.Deg2Rad) / Mathf.Cos(deg * Mathf.Deg2Rad), a = Height(x + 0.5f, z) - h, b = Height(x, z + 0.5f) - h; return (a * a + b * b) * 4f > t * t; }
        int Cell(float v) => Mathf.Clamp(Mathf.FloorToInt((v - placeFrom) / Place), 0, places - 1);

        void Grow(ref Rng r)
        {
            standing = new List<Vector2>[places * places]; counted = 0;
            if (Under != null) Overgrow();
            Landmarks();
            // Palms: thick in the jungle, in twos and threes along the sand, one alone on the point.
            Tree(ref r, new Vector2(62.5f * M, 59f), 1.25f, false);
            for (int i = 0, n = 0; i < 6000 && n < 130; i++)
            {
                var p = Somewhere(ref r); if (Noise.Smooth(Seed + 43u, p.x / 9f, p.y / 9f) < 0.12f || Shore(p.x, p.y) is float s && (s < 0f || s > 9f) || InMeadow(p, 2.5f) || Hides(p) || !Free(p, 2.9f)) continue;
                float h = Height(p.x, p.y); if (h < 0.8f || h > 2f || Steeper(p.x, p.y, h, 26f)) continue; Tree(ref r, p, r.Range(0.85f, 1.3f), true, h); n++;
            }
            Lush(); float g;
            for (int i = 0, n = 0; i < 6000 && n < 290; i++)
            {
                if (!Thicket(ref r, 0.05f, out var p, out g) || InMeadow(p, 2.5f) || Hides(p) || !Free(p, g > 0.5f ? 2.6f : 2.9f)) continue;
                float h = Height(p.x, p.y); if (r.Value * g > Grown(g, h) || Steeper(p.x, p.y, h, 26f)) continue; n++;
                if (g > 0.5f && h > 2f && r.Chance(0.88f)) Props.Add(new IslandProp { Name = JungleTrees[(int)(Hash.Mix(Seed, (uint)(700 + n)) % 3u)], At = new Vector3(p.x, h - 0.1f, p.y), Yaw = r.Range(0f, 360f), Scale = r.Range(0.85f, 1.2f) }); else Tree(ref r, p, r.Range(0.85f, 1.3f), true, h);
            }
            // Taller than anybody: what one can't look over.
            for (int i = 0, n = 0; i < 3000 && n < 300; i++)
            {
                if (!Thicket(ref r, 0.35f, out var p, out g) || InMeadow(p, 3f) || Hides(p) || !Free(p, 1.5f)) continue;
                float h = Height(p.x, p.y); if (r.Value * g > Grown(g, h) || Steeper(p.x, p.y, h, 30f)) continue;
                Props.Add(new IslandProp { Name = "isle_broadleaf", At = new Vector3(p.x, h - 0.1f, p.y), Yaw = r.Range(0f, 360f), Scale = r.Range(0.85f, 1.15f) }); n++;
            }
            for (int i = 0, n = 0; i < 9000 && n < 1150; i++)
            {
                if (!Thicket(ref r, 0.02f, out var p, out g) || InMeadow(p, 0.8f) || !Free(p, 0.95f)) continue;
                float h = Height(p.x, p.y); if (r.Value * g > Grown(g, h) || Steeper(p.x, p.y, h, 36f)) continue;
                Props.Add(new IslandProp { Name = r.Chance(g > 0.5f ? 0.45f : 0.12f) ? "isle_bigleaf" : r.Chance(0.45f) ? "isle_bush" : "isle_fern", At = new Vector3(p.x, h - 0.1f, p.y), Yaw = r.Range(0f, 360f), Scale = r.Range(0.8f, 1.45f) }); n++;
            }
            // Boulders on the rocky side, about the ribs and along the shore. None near the big rock, or they'd be steps.
            for (int i = 0, n = 0; i < 2600 && n < 60; i++)
            {
                var p = Somewhere(ref r); if (InMeadow(p, 2f) || !Free(p, 2.4f)) continue; float h = Height(p.x, p.y), px = p.x * M; bool east = px > 27f && p.y < 22f;
                if (h < -0.6f || h > 9f || r.Value > (east ? 0.7f : h < 1.3f ? 0.25f : Slope(p.x, p.y) > 28f ? 0.35f : 0f) || Chart2.Dist(p, V(37.5f * M, -11f)) < 7.5f) continue;
                float turned = r.Range(0f, 360f); Props.Add(new IslandProp { Name = Boulder(turned), At = new Vector3(p.x, h - 0.12f, p.y), Yaw = turned, Scale = r.Range(0.7f, 1.45f) }); n++;
            }
            standing = null;
        }

        /// What makes the outer country worth the walk: giant trees in the west, somebody's old camp, a wreck on the palm coast.
        void Landmarks()
        {
            foreach (var g in Giants) Set("isle_old_tree", g.x, g.y, g.z, 0.15f, 0.95f);
            Set("isle_wreck_ribs", 75, 3.5f, 25, 0.1f); Set("prop_crate", -53.4f, 37.9f, 20, 0.04f); Set("isle_oldhut_board", -52.2f, 34, 70, 0f); Set("isle_oldhut_board", -51.6f, 33.6f, 25, 0.02f); Set("isle_oldhut_board", -53.6f, 36.3f, 110, 0f);
            Set("loose_bottle", -50.2f, 38.2f, 0, 0.02f); Set("loose_pan", -52.8f, 36.6f, 40, 0.02f); Set("isle_stones", -48.9f, 36.6f, 15, 0.05f);
            void Set(string name, float x, float z, float yaw, float down, float scale = 1f) => Props.Add(new IslandProp { Name = name, At = new Vector3(x * M, Height(x * M, z) - down, z), Yaw = yaw * M, Scale = scale });
        }
        static readonly Vector3[] Giants = { new Vector3(-60.5f, -10.5f, 0), new Vector3(-54, -24, 130), new Vector3(-67, -17, 220) };

        static readonly string[] Tufts = { "isle_tallgrass", "isle_tallgrass_b", "isle_tallgrass_c" };
        /// Tall grass: only to look at, so it isn't among the props. Along the edges of the growth and in the clearings, never on a path.
        public List<IslandProp> TallGrass()
        {
            var l = new List<IslandProp>(); if (Kind != IslandKind.Wild) return l; var r = new Rng(Hash.Mix(Seed, 0x67A55u));
            for (int i = 0; i < 9000 && l.Count < 800; i++)
            {
                var c = Somewhere(ref r); float g = Wants(c.x, c.y); if (g > 0.75f || r.Value > 0.15f + 1.2f * g || Noise.Smooth(Seed + 47u, c.x / 5f, c.y / 5f) < -0.05f) continue;
                for (int k = 0; k < 4; k++)
                {
                    var p = c + Chart2.Dir(r.Range(0f, 360f)) * r.Range(0f, 1.3f); if (InMeadow(p, 0.6f) || OnPath(p.x, p.y, out _) > 0.3f || FromStream(p.x, p.y, out _) < 1.3f || Blocks(p.x, p.y, 0.3f)) continue;
                    float h = Height(p.x, p.y); if (h < 1.7f || h > 14f || Steeper(p.x, p.y, h, 32f)) continue; bool on = false; foreach (var s in Spots) if (s.Kind != SpotKind.Trunk && Chart2.Dist(V(s.At.x, s.At.z), p) < 1.6f) { on = true; break; }
                    if (!on) l.Add(new IslandProp { Name = Tufts[l.Count % 3], At = new Vector3(p.x, h - 0.04f, p.y), Yaw = r.Range(0f, 360f), Scale = r.Range(0.75f, 1f) });
                }
            }
            return l;
        }

        /// Low ground between two banks, close by one, or the foot of a steep one. Nothing solid may stand there: it would shut the only way out.
        bool Gully(Vector2 p)
        {
            if (Between(p, out var low, out float rise, out float fall) || rise > 1.9f) return true;
            return fall > 0.5f && Between(low, out _, out _, out _);
        }
        /// low: the lowest place round about. rise and fall: how far the ground goes up and down from here.
        bool Between(Vector2 p, out Vector2 low, out float rise, out float fall)
        {
            const float d = 1.9f, e = 1.35f; float h = Height(p.x, p.y), most = h, least = h; var at = p;
            float a = H(d, 0f), b = H(-d, 0f), c = H(0f, d), f = H(0f, -d), g = H(e, e), i = H(-e, -e), j = H(e, -e), k = H(-e, e); low = at; rise = most - h; fall = h - least; h += 0.55f;
            return a > h && b > h || c > h && f > h || g > h && i > h || j > h && k > h;
            float H(float x, float z) { float y = Height(p.x + x, p.y + z); if (y > most) most = y; if (y < least) { least = y; at = V(p.x + x, p.y + z); } return y; }
        }

        // How thick it grows, two metres a side, so that plants are only tried where there is something for them: summed up from cell to cell.
        const float Cells = 2f; float[] lush; int lushWide;
        void Lush()
        {
            lushWide = Mathf.CeilToInt((LandRadius + 4f) * 2f / Cells); lush = new float[lushWide * lushWide]; float sum = 0f;
            for (int i = 0; i < lush.Length; i++) { float x = (i % lushWide + 0.5f) * Cells - LandRadius - 4f, z = (i / lushWide + 0.5f) * Cells - LandRadius - 4f; if (Shore(x, z) > 2f) sum += Wants(x, z); lush[i] = sum; }
        }
        /// A place where something wants to grow, the thicker the likelier. False if this throw came to nothing.
        bool Thicket(ref Rng r, float least, out Vector2 p, out float g)
        {
            float v = r.Value * lush[lush.Length - 1]; int lo = 0, hi = lush.Length - 1; while (lo < hi) { int mid = (lo + hi) / 2; if (lush[mid] > v) hi = mid; else lo = mid + 1; }
            p = V((lo % lushWide + r.Value) * Cells - LandRadius - 4f, (lo / lushWide + r.Value) * Cells - LandRadius - 4f); float cell = lush[lo] - (lo > 0 ? lush[lo - 1] : 0f);
            g = Wants(p.x, p.y, least); return g >= least && r.Value * cell <= g;
        }

        Vector2 Somewhere(ref Rng r) { float a = r.Range(0f, 360f); return Chart2.Dir(a) * (Mathf.Sqrt(r.Value) * (LandRadius + 4f)); }
        void Tree(ref Rng r, Vector2 p, float scale, bool any, float h = float.NaN) => Props.Add(new IslandProp { Name = any && r.Chance(0.3f) ? "isle_palm_bent" : "isle_palm", At = new Vector3(p.x, (float.IsNaN(h) ? Height(p.x, p.y) : h) - 0.1f, p.y), Yaw = r.Range(0f, 360f), Scale = scale });

        /// Between the hilltop and the meadow nothing tall may stand.
        bool Hides(Vector2 p) { float x = p.x * M; return x > 0f && x < 25f && p.y > -26f && p.y < 9f; }
    }
}
