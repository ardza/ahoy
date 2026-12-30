using System.Collections.Generic;
using UnityEngine;

namespace Ahoy
{
    /// <summary>
    /// The crew dancing on the raft once everyone has got away: who does which dance, when, how fast, and where there is room for it.
    /// All in raft space (x to starboard, z to the bow, metres from its centre).
    /// </summary>
    public static class DanceRules
    {
        /// Which there are. Each picks one of these.
        public const int Dances = 2;
        /// Beats in one round of each clip, and the beats a minute each is made for: jig, smooth.
        public static readonly int[] Beats = { 24, 14 };
        public static readonly float[] Tempo = { 120f, 87.5f };
        /// Seconds after the page opens before anyone begins, between one and the next, and for the few steps to where there is room.
        public const float First = 1.6f, Between = 0.8f, Steps = 0.6f;

        /// They dance facing port, towards the page's camera. How far the hands get, measured on the clips: to the sides, in front and
        /// behind. Below LowCargo only the legs are in the way.
        public const float Side = 0.6f, Front = 0.44f, Back = 0.22f, LegSide = 0.28f, LegFront = 0.24f, LowCargo = 0.55f;
        /// Side by side in the jig everybody swings the same way at once, so they can stand closer. In the smooth one hands go up to the head,
        /// and next to Oda's nobody wants to be near.
        public const float InStep = 0.84f, OutOfStep = 1.1f, Behind = 0.45f, Standing = 0.28f;
        /// How much higher the page's camera looks meanwhile, so that nobody's head is behind the number at the top.
        public const float Raise = 0.55f;
        /// From the edge of the boards to the middle of a dancer. Hands may reach out over the water.
        public const float FromEdge = 0.27f;
        const float Step = 0.1f, Body = 0.2f, Furthest = 1.8f;

        /// Which dance this one does in this run. The same on every PC that knows the run's numbers.
        public static int Pick(int seed, int run, int who)
        {
            unchecked
            {
                uint h = (uint)seed * 2654435761u ^ (uint)(run * 7919 + who * 104729 + 1);
                h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; h *= 3266489917u; h ^= h >> 16;
                return (int)(h % Dances);
            }
        }

        /// Beats a minute for everyone: the dance's own if they all do the same one, and one between the two if not.
        public static float Pace(bool jig, bool smooth) => jig && smooth ? 102f : jig ? Tempo[0] : Tempo[1];

        /// How far round its clip a dance is, 0..1, from the clock both PCs share.
        public static float Round(int dance, double time, float pace) { double r = time * pace / 60d / Beats[dance]; return (float)(r - System.Math.Floor(r)); }

        /// Something stowed, square to the raft: where the middle of its foot is, its size and how high its top is.
        public struct Thing { public Vector2 At, Size; public float Top; }

        /// Metres from a point to the side of a thing. 0 inside it.
        public static float Beside(in Thing t, Vector2 p)
        {
            float x = Mathf.Max(0f, Mathf.Abs(p.x - t.At.x) - t.Size.x * 0.5f), z = Mathf.Max(0f, Mathf.Abs(p.y - t.At.y) - t.Size.y * 0.5f);
            return Mathf.Sqrt(x * x + z * z);
        }

        /// Room to dance here beside this thing.
        public static bool Past(in Thing t, Vector2 p, float small = 1f)
        {
            bool low = t.Top <= LowCargo; float hx = t.Size.x * 0.5f, hz = t.Size.y * 0.5f;
            return Mathf.Abs(p.y - t.At.y) >= hz + (low ? LegSide : Side * small) || t.At.x - p.x >= hx + Back || p.x - t.At.x >= hx + (low ? LegFront : Front * small);
        }

        /// Room to dance here beside somebody who only stands. / Beside somebody else who dances.
        public static bool PastStanding(Vector2 p, Vector2 o, float small = 1f) => Mathf.Abs(p.y - o.y) >= Side * small + Standing || Mathf.Abs(p.x - o.x) >= Front * small + Standing;
        public static bool PastDancer(Vector2 p, Vector2 o, bool bothJig, float small = 1f) => Mathf.Abs(p.y - o.y) >= (bothJig ? InStep : OutOfStep) * small || Mathf.Abs(p.x - o.x) >= Behind;

        /// Places for them all, dancing full out if everyone has room for that, otherwise smaller if more of them can dance that way.
        /// Returns how much of the dance they do, 0..1.
        public static float Settle(IReadOnlyList<Vector2> seats, IReadOnlyList<int> which, IReadOnlyList<Vector2> captains, IReadOnlyList<Thing> cargo, Vector2[] at, bool[] dances)
        {
            Places(seats, which, captains, cargo, at, dances);
            int full = 0; for (int i = 0; i < seats.Count; i++) if (dances[i]) full++;
            if (full == seats.Count) return 1f;
            var near = new Vector2[seats.Count]; var up = new bool[seats.Count]; Places(seats, which, captains, cargo, near, up, Small);
            int more = 0; foreach (bool u in up) if (u) more++;
            if (more <= full) return 1f;
            for (int i = 0; i < near.Length; i++) { at[i] = near[i]; dances[i] = up[i]; }
            return Share;
        }
        /// How far the hands may go in a crowd, as a share of what they do otherwise, and how much of the dance is left for that: the rest
        /// is standing still.
        public const float Small = 0.75f, Share = 0.65f;

        /// Finds each of them a place near their seat, clear of the cargo, the captains and one another. False in `dances` for whoever
        /// has none: they stay at their seat. As many as possible get to dance.
        public static void Places(IReadOnlyList<Vector2> seats, IReadOnlyList<int> which, IReadOnlyList<Vector2> captains, IReadOnlyList<Thing> cargo, Vector2[] at, bool[] dances, float small = 1f)
        {
            int n = seats.Count, nx = Mathf.FloorToInt((ShipLayout.RaftSize.x - 2f * FromEdge) / Step) + 1, nz = Mathf.FloorToInt((ShipLayout.RaftSize.y - 2f * FromEdge) / Step) + 1;
            float x0 = -(nx - 1) * Step * 0.5f, z0 = -(nz - 1) * Step * 0.5f;
            var free = new List<Vector2>();
            for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) { var p = new Vector2(x0 + i * Step, z0 + j * Step); if (Clear(p, captains, cargo, small)) free.Add(p); }
            var spot = new Vector2[n]; var up = new bool[n]; int most = -1; float least = 0f;
            for (int order = 0; order < Orders(n); order++)
            {
                for (int i = 0; i < n; i++) { spot[i] = seats[i]; up[i] = false; }
                for (int k = 0; k < n * 2; k++) // twice round: whoever moved off may have made room
                {
                    int i = Nth(order, k % n, n); if (up[i]) continue;
                    float best = float.PositiveInfinity; var to = Vector2.zero;
                    foreach (var p in free)
                    {
                        float d = Far(p, seats[i]); if (d >= best || d > Furthest) continue;
                        bool ok = true; for (int j = 0; ok && j < n; j++) if (j != i) ok = up[j] ? PastDancer(p, spot[j], which[i] == 0 && which[j] == 0, small) : PastStanding(p, spot[j], small);
                        if (ok && Path(seats[i], p, cargo)) { best = d; to = p; }
                    }
                    if (best < float.PositiveInfinity) { spot[i] = to; up[i] = true; }
                }
                int count = 0; float way = 0f; for (int i = 0; i < n; i++) if (up[i]) { count++; way += Far(spot[i], seats[i]); }
                if (count < most || count == most && way >= least) continue;
                most = count; least = way; for (int i = 0; i < n; i++) { at[i] = spot[i]; dances[i] = up[i]; }
            }
        }

        static bool Clear(Vector2 p, IReadOnlyList<Vector2> captains, IReadOnlyList<Thing> cargo, float small)
        {
            for (int i = 0; i < captains.Count; i++) if (!PastStanding(p, captains[i], small)) return false;
            for (int i = 0; i < cargo.Count; i++) if (!Past(cargo[i], p, small)) return false;
            return true;
        }

        /// Nothing to walk through on the way there.
        static bool Path(Vector2 a, Vector2 b, IReadOnlyList<Thing> cargo)
        {
            for (int k = 1; k < 10; k++) { var p = a + (b - a) * (k / 10f); for (int i = 0; i < cargo.Count; i++) if (Beside(cargo[i], p) < Body && Beside(cargo[i], p) < Beside(cargo[i], a)) return false; }
            return true;
        }

        static float Far(Vector2 a, Vector2 b) { float x = a.x - b.x, y = a.y - b.y; return Mathf.Sqrt(x * x + y * y); }
        static int Orders(int n) => n < 2 ? 1 : n == 2 ? 2 : 6;
        /// Who is k-th in this order, of up to three.
        static int Nth(int order, int k, int n)
        {
            if (n < 3) return (order + k) % n;
            int step = order < 3 ? 1 : 2; return (order + k * step) % 3;
        }
    }
}
