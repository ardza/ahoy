using System.Collections.Generic;
using UnityEngine;

namespace Ahoy
{
    /// <summary>
    /// One solid lump of ship: a convex floor plan, a flat bottom and a flat or sloping top.
    /// Boxes, the tapered bow and the stairs are all this shape, so the level can be built and tested from one list.
    /// </summary>
    public sealed class Solid
    {
        public string Name;
        /// The model that dresses it. Shown as a coloured block when that model is missing.
        public string Art;
        public Vector2[] Plan;   // x, z
        public float[] Top;      // height at each corner; must lie in one plane
        public float Bottom;
        public Color Tint;

        public bool IsBox => Plan.Length == 4 && Plan[0].y == Plan[1].y && Plan[2].y == Plan[3].y && Plan[0].x == Plan[3].x && Plan[1].x == Plan[2].x
                             && Top[0] == Top[1] && Top[1] == Top[2] && Top[2] == Top[3];

        public bool Covers(float x, float z, float grow = 0f)
        {
            int n = Plan.Length;
            for (int i = 0; i < n; i++)
            {
                var a = Plan[i];
                var b = Plan[(i + 1) % n];
                float ex = b.x - a.x, ez = b.y - a.y, len = Mathf.Sqrt(ex * ex + ez * ez);
                if (len < 1e-5f) continue;
                // Plans run anticlockwise seen from above with x right and z up, so inside is to the left.
                if ((ex * (z - a.y) - ez * (x - a.x)) / len < -grow) return false;
            }
            return true;
        }

        public float TopAt(float x, float z)
        {
            for (int i = 1; i + 1 < Plan.Length; i++)
            {
                float ax = Plan[i].x - Plan[0].x, az = Plan[i].y - Plan[0].y, bx = Plan[i + 1].x - Plan[0].x, bz = Plan[i + 1].y - Plan[0].y;
                float det = ax * bz - bx * az;
                if (Mathf.Abs(det) < 1e-5f) continue;
                float px = x - Plan[0].x, pz = z - Plan[0].y;
                float u = (px * bz - bx * pz) / det, v = (ax * pz - px * az) / det;
                return Top[0] + u * (Top[i] - Top[0]) + v * (Top[i + 1] - Top[0]);
            }
            return Top[0];
        }
    }

    /// <summary>Every fixed collider on the ship, worked out from ShipLayout.</summary>
    public static class ShipSolids
    {
        public const float DeckThick = 0.25f;
        public const float WallThick = 0.2f;
        public const float RailThick = 0.15f;
        public const float KeelY = -4.4f;
        /// The bow's outline at the rail: z, then half width. Follows the modelled hull.
        static readonly float[] BowZ = { 7f, 8.5f, 10f, 11.5f, 12.7f, 13.5f, 14f };
        static readonly float[] BowHalf = { 4f, 3.75f, 3.32f, 2.72f, 1.95f, 1.2f, 0.6f };
        /// How much of the mast is left standing.
        public const float StumpHeight = 1.2f;

        static readonly Color Deck = new Color(0.62f, 0.44f, 0.27f), Hull = new Color(0.36f, 0.23f, 0.15f), Wall = new Color(0.55f, 0.36f, 0.24f),
            Galley = new Color(0.6f, 0.42f, 0.3f), Hold = new Color(0.42f, 0.3f, 0.2f), Rail = new Color(0.7f, 0.5f, 0.3f), Stairs = new Color(0.75f, 0.58f, 0.36f);

        static List<Solid> _all;
        public static List<Solid> All => _all ?? (_all = Make());

        static List<Solid> Make()
        {
            var s = new List<Solid>();
            float hw = ShipLayout.DeckHalfWidth, aft = ShipLayout.SternAft, fore = ShipLayout.DeckFore, gf = ShipLayout.GalleyFore, tip = ShipLayout.BowTip;
            float d = -DeckThick;
            var h = ShipLayout.Hatch;

            // Main deck, running on under the cabin and galley, with both hatches left open.
            var h2 = ShipLayout.AftHatch;
            Box(s, "deck aft", "ship_deck", Deck, -hw, hw, d, 0f, aft, h2.yMin);
            Box(s, "deck port of aft hatch", "ship_deck", Deck, -hw, h2.xMin, d, 0f, h2.yMin, h2.yMax);
            Box(s, "deck starboard of aft hatch", "ship_deck", Deck, h2.xMax, hw, d, 0f, h2.yMin, h2.yMax);
            Box(s, "deck midships", "ship_deck", Deck, -hw, hw, d, 0f, h2.yMax, h.yMin);
            Box(s, "deck port of hatch", "ship_deck", Deck, -hw, h.xMin, d, 0f, h.yMin, h.yMax);
            Box(s, "deck starboard of hatch", "ship_deck", Deck, h.xMax, hw, d, 0f, h.yMin, h.yMax);
            Box(s, "deck fore", "ship_deck", Deck, -hw, hw, d, 0f, h.yMax, fore);
            Flat(s, "deck under galley", "ship_deck", Deck, d, 0f, Bow(fore, gf));

            // Below deck: berth, hold and store on one floor, with hull or bulkhead everywhere else.
            float fy = ShipLayout.HoldFloorY, hh = ShipLayout.HoldHalfWidth, sa = ShipLayout.StoreAft, sf = ShipLayout.StoreFore, ho = ShipLayout.HoldAft, hf = ShipLayout.HoldFore;
            float ba = ShipLayout.BerthAft, bf = ShipLayout.BerthFore, b0w = ShipLayout.BerthHalfWidthAft, b1w = ShipLayout.BerthHalfWidthFore, dy = fy + ShipLayout.BulkheadDoorHeight;
            Box(s, "store floor", "ship_store", Hold, -hh, hh, KeelY, fy, sa, sf);
            Box(s, "hold floor", "ship_hold", Hold, -hh, hh, KeelY, fy, sf, ba);
            Flat(s, "berth floor", "ship_berth", Hold, KeelY, fy, V(-b0w, ba), V(b0w, ba), V(b1w, bf), V(-b1w, bf));
            Box(s, "hull port", "ship_hull", Hull, -hw, -hh, KeelY, d, sa, hf);
            Box(s, "hull starboard", "ship_hull", Hull, hh, hw, KeelY, d, sa, hf);
            Box(s, "hull aft", "ship_hull", Hull, -hw, hw, KeelY, d, aft, sa);
            Bulkhead(s, "store", "ship_store", Hold, sf, ho, hh, ShipLayout.StoreDoorWidth * 0.5f, fy, dy, d);
            Bulkhead(s, "berth", "ship_berth", Hold, hf, ba, hw, ShipLayout.BerthDoorWidth * 0.5f, fy, dy, d);
            Flat(s, "hull berth port", "ship_hull", Hull, KeelY, d, Side(-1, fore, gf, b0w, b1w));
            Flat(s, "hull berth starboard", "ship_hull", Hull, KeelY, d, Side(1, fore, gf, b0w, b1w));
            Box(s, "hull berth port aft", "ship_hull", Hull, -hw, -b0w, KeelY, d, ba, fore);
            Box(s, "hull berth starboard aft", "ship_hull", Hull, b0w, hw, KeelY, d, ba, fore);
            Box(s, "berth fore wall", "ship_berth", Hold, -b0w, b0w, KeelY, d, bf, gf);
            Flat(s, "hull bow", "ship_hull", Hull, KeelY, d, Bow(gf, tip));

            // Cabin, with the quarterdeck for its roof.
            float qy = ShipLayout.QuarterdeckY, roof = qy - WallThick, front = ShipLayout.DeckAft, dw = ShipLayout.DoorWidth * 0.5f, w = WallThick;
            Box(s, "cabin port wall", "ship_cabin", Wall, -hw, -hw + w, 0f, roof, aft, front);
            Box(s, "cabin starboard wall", "ship_cabin", Wall, hw - w, hw, 0f, roof, aft, front);
            Box(s, "cabin aft wall", "ship_cabin", Wall, -hw + w, hw - w, 0f, roof, aft, aft + w);
            Box(s, "cabin front, port", "ship_cabin", Wall, -hw + w, -dw, 0f, roof, front - w, front);
            Box(s, "cabin front, starboard", "ship_cabin", Wall, dw, hw - w, 0f, roof, front - w, front);
            Box(s, "cabin lintel", "ship_cabin", Wall, -dw, dw, ShipLayout.DoorHeight, roof, front - w, front);
            Box(s, "quarterdeck", "ship_deck", Deck, -hw, hw, roof, qy, aft, front);

            // Galley, with the foredeck for its roof.
            float ga = ShipLayout.GalleyHalfWidthAft, gt = ShipLayout.GalleyHalfWidthFore, fd = ShipLayout.ForedeckY, groof = fd - WallThick;
            Box(s, "galley front, port", "ship_galley", Galley, -hw, -dw, 0f, groof, fore, fore + w);
            Box(s, "galley front, starboard", "ship_galley", Galley, dw, hw, 0f, groof, fore, fore + w);
            Box(s, "galley lintel", "ship_galley", Galley, -dw, dw, ShipLayout.DoorHeight, groof, fore, fore + w);
            Flat(s, "galley port wall", "ship_galley", Galley, 0f, groof, Side(-1, fore, gf, ga, gt));
            Flat(s, "galley starboard wall", "ship_galley", Galley, 0f, groof, Side(1, fore, gf, ga, gt));
            Flat(s, "bow block", "ship_hull", Hull, d, groof, Bow(gf, tip));
            Flat(s, "foredeck", "ship_deck", Deck, groof, fd, Bow(fore, tip));

            // Rails. A metre high, so anything can be thrown over them.
            float r = RailThick, rh = ShipLayout.RailHeight;
            Box(s, "rail port aft", "ship_hull", Rail, -hw, -hw + r, 0f, rh, front, ShipLayout.GangwayAft);
            Box(s, "rail port fore", "ship_hull", Rail, -hw, -hw + r, 0f, rh, ShipLayout.GangwayFore, fore);
            Box(s, "rail starboard", "ship_hull", Rail, hw - r, hw, 0f, rh, front, fore);
            Box(s, "quarterdeck rail port", "ship_hull", Rail, -hw, -hw + r, qy, qy + rh, aft, front);
            Box(s, "quarterdeck rail starboard", "ship_hull", Rail, hw - r, hw, qy, qy + rh, aft, front);
            Box(s, "quarterdeck rail aft", "ship_hull", Rail, -hw + r, hw - r, qy, qy + rh, aft, aft + r);
            float st = ShipLayout.StairsWidth * 0.5f, sx = ShipLayout.SternStairsTop.x;
            Box(s, "quarterdeck rail front", "ship_hull", Rail, -hw + r, sx - st, qy, qy + rh, front - r, front);
            for (int i = 0; i + 1 < BowZ.Length; i++)
            {
                float z0 = BowZ[i], z1 = BowZ[i + 1], h0 = BowHalf[i], h1 = BowHalf[i + 1];
                Flat(s, "foredeck rail port " + i, "ship_hull", Rail, fd, fd + rh, V(-h0, z0), V(-h0 + r, z0), V(-h1 + r, z1), V(-h1, z1));
                Flat(s, "foredeck rail starboard " + i, "ship_hull", Rail, fd, fd + rh, V(h0 - r, z0), V(h0, z0), V(h1, z1), V(h1 - r, z1));
            }
            float bow = BowHalf[BowHalf.Length - 1];
            Box(s, "bow rail", "ship_hull", Rail, -bow, bow, fd, fd + rh, tip - r, tip);

            // Stairs are smooth ramps under the treads: a capsule climbs them without hopping.
            // The hold stairs fill the whole hatch so nobody can wedge between them and its edge.
            var b0 = ShipLayout.SternStairsBottom;
            var t0 = ShipLayout.SternStairsTop;
            Slope(s, "stern stairs", "ship_stairs_stern", Stairs, sx - st, sx + st, t0.z, t0.y, b0.z, b0.y, 0f);
            var b1 = ShipLayout.HoldStairsBottom;
            var t1 = ShipLayout.HoldStairsTop;
            Slope(s, "hold stairs", "ship_stairs_hold", Stairs, h.xMin, h.xMax, b1.z, b1.y, t1.z, t1.y, fy);
            var b2 = ShipLayout.AftStairsBottom;
            var t2 = ShipLayout.AftStairsTop;
            Slope(s, "aft stairs", "ship_stairs_aft", Stairs, h2.xMin, h2.xMax, t2.z, t2.y, b2.z, b2.y, fy);
            // Boxed in on the hull side: too narrow to walk down, just wide enough to lose something in.
            Box(s, "aft stairs casing", "ship_stairs_aft", Stairs, -hh, h2.xMin, fy, d, t2.z, b2.z);
            Furnish(s);
            return s;
        }

        /// A wall across the ship below deck with an opening in the middle.
        static void Bulkhead(List<Solid> s, string n, string art, Color c, float z0, float z1, float half, float door, float floor, float doorTop, float top)
        {
            Box(s, n + " bulkhead port", art, c, -half, -door, floor - 0.1f, top, z0, z1);
            Box(s, n + " bulkhead starboard", art, c, door, half, floor - 0.1f, top, z0, z1);
            Box(s, n + " bulkhead lintel", art, c, -door, door, doorTop, top, z0, z1);
        }

        /// The big modelled furniture, so nobody walks through a stove. Each piece is closed up to its wall:
        /// no slots to get caught in.
        static void Furnish(List<Solid> s)
        {
            var c = new Color(0.45f, 0.28f, 0.18f);
            float qy = ShipLayout.QuarterdeckY, fd = ShipLayout.ForedeckY, f = ShipLayout.HoldFloorY, d = -DeckThick;
            Box(s, "desk", "ship_cabin", c, -0.88f, 0.88f, 0f, 0.84f, -15.18f, -14.32f);
            Box(s, "chair", "ship_cabin", c, -0.28f, 0.38f, 0f, 1.3f, -15.92f, -15.18f);
            Box(s, "bunk", "ship_cabin", c, -3.8f, -2.84f, 0f, 0.62f, -16.8f, -14.43f);
            Box(s, "bookcase", "ship_cabin", c, 3.4f, 3.8f, 0f, 2.15f, -16.8f, -14.25f);
            Box(s, "examination table", "ship_cabin", c, 2.84f, 3.8f, 0f, 0.9f, -11.45f, -9.2f);
            Box(s, "wardrobe", "ship_cabin", c, -3.8f, -3.2f, 0f, 1.95f, -10.62f, -9.2f);
            Box(s, "globe", "ship_cabin", c, -3.8f, -3.14f, 0f, 1.1f, -12f, -11.5f);

            Box(s, "stove", "ship_galley", c, -3.5f, -2.14f, 0f, 0.95f, 8.7f, 9.78f);
            const float ca = 0.943f, sa = -0.333f, tw = 0.35f, tl = 0.775f;
            Vector2 T(float x, float z) => V(2.62f + ca * x + sa * z, 9.35f - sa * x + ca * z);
            Flat(s, "worktable", "ship_galley", c, 0f, 0.89f, T(-tw, -tl), T(tw, -tl), T(tw, tl), T(-tw, tl));
            Box(s, "galley cask", "ship_galley", c, -3.75f, -3.04f, 0f, 0.62f, 7.2f, 7.76f);
            Box(s, "galley crate", "ship_galley", c, 3.02f, 3.75f, 0f, 0.7f, 7.2f, 7.76f);
            Box(s, "corner cask port", "ship_galley", c, -2.4f, -1.54f, 0f, 0.56f, 10.9f, 11.5f);
            Box(s, "corner cask starboard", "ship_galley", c, 1.54f, 2.4f, 0f, 0.56f, 10.9f, 11.5f);

            var m = ShipLayout.MastBase;
            Box(s, "mast heel", "ship_hold", c, m.x - 0.4f, m.x + 0.4f, f, d, m.z - 0.4f, m.z + 0.4f);
            foreach (float x in new[] { -1.35f, 1.35f })
                foreach (float z in new[] { -0.25f, 3.9f })
                    Box(s, "hatch prop", "ship_hold", c, x - 0.11f, x + 0.11f, f, d, z - 0.11f, z + 0.11f);
            Box(s, "timber rack", "ship_hold", c, -3.4f, -2.9f, f, f + 1.75f, -2.1f, 0.42f);
            Box(s, "hold casks", "ship_hold", c, -3.4f, -2.66f, f, f + 0.8f, 2.55f, 3.9f);
            Box(s, "hold crates", "ship_hold", c, 2.66f, 3.4f, f, f + 1f, 2.5f, 4.05f);
            Box(s, "fore cargo port", "ship_hold", c, -3.4f, -2.02f, f, f + 0.56f, 5.74f, 6.5f);
            Box(s, "fore cargo starboard", "ship_hold", c, 2.44f, 3.4f, f, f + 0.68f, 5.7f, 6.5f);
            Box(s, "sacks port", "ship_hold", c, -3.4f, -2.26f, f, f + 0.46f, -3.6f, -2.9f);
            Box(s, "sacks starboard", "ship_hold", c, 2.12f, 3.4f, f, f + 0.46f, -3.6f, -2.9f);

            Box(s, "pump", "ship_store", c, 2.66f, 3.4f, f, f + 1.3f, -5.1f, -3.8f);
            Box(s, "stool", "ship_store", c, 2.34f, 2.7f, f, f + 0.48f, -5.63f, -5.27f);
            Box(s, "powder shelf", "ship_store", c, -1.45f, 0.75f, f, f + 1.45f, -8.5f, -7.94f);
            Box(s, "spare timber", "ship_store", c, 3.04f, 3.4f, f, f + 1.35f, -8.5f, -6.05f);
            Box(s, "tar cask", "ship_store", c, -3.4f, -2.7f, f, f + 0.84f, -4.7f, -3.8f);
            // Between the shelf and the stairs: a hand's breadth, and nothing should roll in after it.
            Box(s, "behind the stairs", "ship_store", c, -1.45f, -1.3f, f, d, -7.94f, -7.6f);
            Box(s, "tar buckets", "ship_store", c, -3.4f, -2.5f, f, f + 0.36f, -8.5f, -7.6f);

            Box(s, "locker", "ship_berth", c, -1.9f, 1.9f, f, f + 0.5f, 10.35f, 11f);
            Box(s, "Doc's chest", "ship_berth", c, -3f, -2.22f, f, f + 0.46f, 6.7f, 7.68f);
            Box(s, "Pip's chest", "ship_berth", c, -2.5f, -1.82f, f, f + 0.42f, 9.44f, 10.35f);
            Box(s, "Oda's bench", "ship_berth", c, 1.94f, 2.9f, f, f + 0.85f, 7f, 8.99f);
            Box(s, "Oda's chest", "ship_berth", c, 1.88f, 2.6f, f, f + 0.45f, 9.36f, 10.35f);

            Box(s, "skylight", "ship_deck", c, -0.76f, 0.76f, qy, qy + 0.72f, -15.4f, -14f);
            Box(s, "capstan", "ship_deck", c, -0.42f, 0.42f, fd, fd + 1f, 9.38f, 10.22f);
            Box(s, "galley chimney", "ship_deck", c, -2.72f, -2.18f, fd, fd + 1.1f, 8.98f, 9.52f);
            Box(s, "deck pump", "ship_deck", c, -0.3f, 0.22f, 0f, 1.1f, -3.95f, -3.5f);
            Box(s, "flag locker", "ship_deck", c, -3.8f, -2.66f, qy, qy + 0.78f, -16.96f, -16.48f);
            Box(s, "ship's bell", "ship_deck", c, 0.73f, 1.57f, fd, fd + 1.35f, 7.26f, 7.42f);
            Box(s, "boat knee aft", "ship_deck", c, 3.4f, 3.85f, 0f, 0.8f, -4.48f, -4.32f);
            Box(s, "boat knee fore", "ship_deck", c, 3.4f, 3.85f, 0f, 0.8f, -2.93f, -2.77f);
            Box(s, "grating", "ship_deck", c, 3.5f, 3.8f, 0f, 1f, -2.15f, -1.05f);
            Box(s, "window seat", "ship_cabin", c, -3.8f, 3.8f, 0f, 0.8f, -16.98f, -16.8f);
        }

        /// The bow's plan between two heights along it, anticlockwise.
        static Vector2[] Bow(float z0, float z1)
        {
            var p = new List<Vector2>();
            for (int i = 0; i < BowZ.Length; i++) if (BowZ[i] >= z0 && BowZ[i] <= z1) p.Add(V(BowHalf[i], BowZ[i]));
            for (int i = BowZ.Length - 1; i >= 0; i--) if (BowZ[i] >= z0 && BowZ[i] <= z1) p.Add(V(-BowHalf[i], BowZ[i]));
            return p.ToArray();
        }

        /// A galley side wall: straight inside, following the hull outside.
        static Vector2[] Side(int sd, float z0, float z1, float in0, float in1)
        {
            var p = new List<Vector2> { V(sd * in1, z1), V(sd * in0, z0) };
            for (int i = 0; i < BowZ.Length; i++) if (BowZ[i] >= z0 && BowZ[i] <= z1) p.Add(V(sd * BowHalf[i], BowZ[i]));
            if (sd < 0) p.Reverse();
            return p.ToArray();
        }

        static Vector2 V(float x, float z) => new Vector2(x, z);

        static void Box(List<Solid> l, string n, string art, Color c, float x0, float x1, float y0, float y1, float z0, float z1) =>
            Flat(l, n, art, c, y0, y1, V(x0, z0), V(x1, z0), V(x1, z1), V(x0, z1));

        static void Flat(List<Solid> l, string n, string art, Color c, float y0, float y1, params Vector2[] plan)
        {
            var top = new float[plan.Length];
            for (int i = 0; i < top.Length; i++) top[i] = y1;
            l.Add(new Solid { Name = n, Art = art, Tint = c, Plan = plan, Top = top, Bottom = y0 });
        }

        static void Slope(List<Solid> l, string n, string art, Color c, float x0, float x1, float zAft, float yAft, float zFore, float yFore, float bottom) =>
            l.Add(new Solid { Name = n, Art = art, Tint = c, Plan = new[] { V(x0, zAft), V(x1, zAft), V(x1, zFore), V(x0, zFore) }, Top = new[] { yAft, yAft, yFore, yFore }, Bottom = bottom });

        /// Highest surface no higher than `from`, or float.NegativeInfinity over open sea.
        public static float FloorBelow(float x, float z, float from)
        {
            float best = float.NegativeInfinity;
            foreach (var s in All)
            {
                if (!s.Covers(x, z)) continue;
                float y = s.TopAt(x, z);
                if (y <= from && y > best) best = y;
            }
            return best;
        }

        public static bool Inside(Vector3 p)
        {
            foreach (var s in All) if (p.y > s.Bottom + 0.01f && s.Covers(p.x, p.z, -0.01f) && p.y < s.TopAt(p.x, p.z) - 0.01f) return true;
            return false;
        }

        /// Half the hull's width at this z, 0 beyond the ends.
        public static float HullHalfWidth(float z)
        {
            if (z < ShipLayout.SternAft || z > ShipLayout.BowTip) return 0f;
            if (z <= ShipLayout.DeckFore) return ShipLayout.DeckHalfWidth;
            for (int i = 1; i < BowZ.Length; i++)
                if (z <= BowZ[i]) return Mathf.Lerp(BowHalf[i - 1], BowHalf[i], (z - BowZ[i - 1]) / (BowZ[i] - BowZ[i - 1]));
            return 0f;
        }

        public static bool OverHull(Vector3 p, float grow = 0f)
        {
            float w = HullHalfWidth(p.z);
            return w > 0f && Mathf.Abs(p.x) <= w + grow;
        }

        public static bool InCabin(Vector3 p) => p.y > -0.3f && p.y < 2.6f && p.z > ShipLayout.SternAft && p.z < ShipLayout.DeckAft - 0.1f && Mathf.Abs(p.x) < ShipLayout.DeckHalfWidth;
        public static bool InGalley(Vector3 p) => p.y > -0.3f && p.y < 2.3f && p.z > ShipLayout.DeckFore + 0.1f && p.z < ShipLayout.GalleyFore && OverHull(p);
        /// Out in the weather: anywhere aboard that isn't in a room.
        public static bool OnOpenDeck(Vector3 p) => p.y > -0.3f && OverHull(p, 0.2f) && !InCabin(p) && !InGalley(p);

        /// How deep p is under whatever water is around it: the flood in the hold, or the sea everywhere else.
        public static float WaterDepth(Vector3 p) => ShipMotion.InsideHold(p) ? ShipMotion.HoldDepth(p) : ShipMotion.SeaDepth(p);

        /// Height (ship-space y) of the sea at exactly this x and z. SeaPoint moves along the tilted vertical instead.
        public static float SeaHeight(float x, float z)
        {
            float y = 0f;
            for (int i = 0; i < 3; i++) y += ShipMotion.SeaDepth(new Vector3(x, y, z)) / Mathf.Max(0.3f, ShipMotion.WorldUp.y);
            return y;
        }
    }
}
