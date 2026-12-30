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

        /// Half the room a dance takes, half what somebody standing takes, and what the legs alone need beside low cargo.
        public const float Room = 0.42f, Standing = 0.28f, Legs = 0.3f, LowCargo = 0.5f;
        /// How much higher the page's camera looks meanwhile, so that nobody's head is behind the number at the top.
        public const float Raise = 0.55f;
        /// From the edge of the boards to the middle of a dancer. Hands may reach out over the water.
        public const float FromEdge = 0.27f;
        const float Step = 0.1f, Body = 0.2f, Furthest = 1.6f;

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

        /// Something stowed: where the middle of its foot is, which way it's turned (degrees), its size and how high its top is.
        public struct Thing { public Vector2 At; public float Yaw, Top; public Vector2 Size; }

        /// Metres from a point to the side of a thing. 0 inside it.
        public static float Beside(in Thing t, Vector2 p)
        {
            float a = t.Yaw * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a), dx = p.x - t.At.x, dz = p.y - t.At.y;
            float x = Mathf.Max(0f, Mathf.Abs(dx * c - dz * s) - t.Size.x * 0.5f), z = Mathf.Max(0f, Mathf.Abs(dx * s + dz * c) - t.Size.y * 0.5f);
            return Mathf.Sqrt(x * x + z * z);
        }

        /// Finds each of them a place near their seat, clear of the cargo, the captains and one another. False in `dances` for whoever
        /// has none: they stay at their seat. As many as possible get to dance.
        public static void Places(IReadOnlyList<Vector2> seats, IReadOnlyList<Vector2> captains, IReadOnlyList<Thing> cargo, Vector2[] at, bool[] dances)
        {
            int n = seats.Count, nx = Mathf.FloorToInt((ShipLayout.RaftSize.x - 2f * FromEdge) / Step) + 1, nz = Mathf.FloorToInt((ShipLayout.RaftSize.y - 2f * FromEdge) / Step) + 1;
            float x0 = -(nx - 1) * Step * 0.5f, z0 = -(nz - 1) * Step * 0.5f;
            var free = new List<Vector2>();
            for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) { var p = new Vector2(x0 + i * Step, z0 + j * Step); if (Clear(p, captains, cargo)) free.Add(p); }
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
                        bool ok = true; for (int j = 0; ok && j < n; j++) if (j != i) ok = Far(p, spot[j]) >= Room + (up[j] ? Room : Standing);
                        if (ok && Path(seats[i], p, cargo)) { best = d; to = p; }
                    }
                    if (best < float.PositiveInfinity) { spot[i] = to; up[i] = true; }
                }
                int count = 0; float way = 0f; for (int i = 0; i < n; i++) if (up[i]) { count++; way += Far(spot[i], seats[i]); }
                if (count < most || count == most && way >= least) continue;
                most = count; least = way; for (int i = 0; i < n; i++) { at[i] = spot[i]; dances[i] = up[i]; }
            }
        }

        static bool Clear(Vector2 p, IReadOnlyList<Vector2> captains, IReadOnlyList<Thing> cargo)
        {
            for (int i = 0; i < captains.Count; i++) if (Far(p, captains[i]) < Room + Standing) return false;
            for (int i = 0; i < cargo.Count; i++) if (Beside(cargo[i], p) < (cargo[i].Top > LowCargo ? Room : Legs)) return false;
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
