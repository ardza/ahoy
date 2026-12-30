using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

namespace Ahoy.AtSea
{
    /// <summary>
    /// Where the crew can walk on an island, and the way from one place to another. It starts from what LegShore says a captain can
    /// reach, for an island of any size, and adds everything solid, exactly. Metres in the island's own space. Worked out a little at a
    /// time, by Work; after that nothing here makes garbage.
    /// </summary>
    public sealed class ShoreGround
    {
        /// Half as wide as the widest of them, and a little.
        public const float Body = 0.36f;
        /// How deep they wade, and how steeply they climb.
        public const float Deepest = -0.9f, Steepest = 0.62f;
        /// Kept clear of the raft's sides.
        public const float Beside = 0.45f;
        const int Bin = 4;

        struct Solid { public float X, Z, R; }

        readonly IslandShape shape; readonly LegShore shore; readonly int half, wide, bins;
        readonly float[] high; readonly bool[] on; readonly byte[] ways;
        readonly List<Solid> solids = new List<Solid>(); readonly int[] first; readonly List<int> next = new List<int>(), which = new List<int>();
        readonly IEnumerator<bool> steps;
        // For finding a way.
        readonly float[] cost; readonly int[] from, seen, heap; readonly float[] rank; int count, turn;

        public bool Ready { get; private set; }

        /// size: how far out the island goes. more: solid things that aren't among the island's props, as x, z and how thick.
        public ShoreGround(IslandShape s, LegShore walked, float size, IEnumerable<Vector3> more = null)
        {
            shape = s; shore = walked; half = Mathf.CeilToInt(size) + 1; wide = half * 2 + 1; bins = wide / Bin + 1; int n = wide * wide;
            high = new float[n]; on = new bool[n]; ways = new byte[n]; cost = new float[n]; from = new int[n]; seen = new int[n]; heap = new int[n]; rank = new float[n];
            first = new int[bins * bins]; for (int i = 0; i < first.Length; i++) first[i] = -1;
            foreach (var o in s.Props) { float r = LegShore.Thick(o); if (r > 0f) Add(o.At.x, o.At.z, r); }
            if (more != null) foreach (var m in more) Add(m.x, m.y, m.z);
            steps = Steps();
        }

        void Add(float x, float z, float r)
        {
            int n = solids.Count; solids.Add(new Solid { X = x, Z = z, R = r }); float far = r + 1.7f; // half the longest line asked about, and a body
            for (int k = InBin(z - far); k <= InBin(z + far); k++) for (int i = InBin(x - far); i <= InBin(x + far); i++) { which.Add(n); next.Add(first[k * bins + i]); first[k * bins + i] = next.Count - 1; }
        }
        int InBin(float v) => Mathf.Clamp(Mathf.FloorToInt((v + half) / Bin), 0, bins - 1);

        /// Goes on with it until this much of the clock is used up.
        public void Work(Stopwatch clock, double ms) { while (!Ready) { if (!steps.MoveNext()) Ready = true; if (clock.Elapsed.TotalMilliseconds >= ms) return; } }
        public ShoreGround Finish() { while (steps.MoveNext()) { } Ready = true; return this; }

        static readonly int[] Dx = { 1, 1, 0, -1, -1, -1, 0, 1 }, Dz = { 0, 1, 1, 1, 0, -1, -1, -1 };

        IEnumerator<bool> Steps()
        {
            for (int z = -half; z <= half; z++)
            {
                for (int x = -half; x <= half; x++)
                {
                    int i = At(x, z); if (!shore.Reached(x, z)) continue;
                    high[i] = shape.Height(x, z); on[i] = high[i] > Deepest && Clear(new Vector2(x, z), Body);
                }
                yield return false;
            }
            for (int z = -half + 1; z < half; z++)
            {
                int done = 0;
                for (int x = -half + 1; x < half; x++)
                {
                    int i = At(x, z); if (!on[i]) continue;
                    if (++done % 24 == 0) yield return false;
                    for (int d = 0; d < 4; d++) // there and back at once
                    {
                        int j = At(x + Dx[d], z + Dz[d]); if (!on[j]) continue;
                        float far = (d & 1) != 0 ? 1.414f : 1f, mid = shape.Height(x + Dx[d] * 0.5f, z + Dz[d] * 0.5f);
                        if (Mathf.Abs(high[i] - high[j]) > Steepest * far || Mathf.Abs(mid - high[i]) > 0.45f * far || Mathf.Abs(mid - high[j]) > 0.45f * far) continue;
                        // Slantwise only between two places that are both open, or it would cut a corner.
                        if ((d & 1) != 0 && (!on[At(x + Dx[d], z)] || !on[At(x, z + Dz[d])])) continue;
                        if (!Passes(new Vector2(x, z), new Vector2(x + Dx[d], z + Dz[d]), Body)) continue;
                        ways[i] |= (byte)(1 << d); ways[j] |= (byte)(1 << (d + 4));
                    }
                }
                yield return false;
            }
            // Only what hangs together with the landing, or somebody could end up where there is no way out.
            var joined = new bool[on.Length]; var open = new Queue<int>(); int land = Nearest(shape.Landing, 9f);
            if (land >= 0) { joined[land] = true; open.Enqueue(land); }
            for (int done = 1; open.Count > 0; done++)
            {
                if (done % 256 == 0) yield return false;
                int i = open.Dequeue(); for (int d = 0; d < 8; d++) { int j = i + Dz[d] * wide + Dx[d]; if ((ways[i] & 1 << d) != 0 && !joined[j]) { joined[j] = true; open.Enqueue(j); } }
            }
            for (int i = 0; i < on.Length; i++) on[i] &= joined[i];
        }

        int At(int x, int z) => (z + half) * wide + x + half;
        Vector2 Place(int i) => new Vector2(i % wide - half, i / wide - half);
        public float Height(Vector2 p) => shape.Height(p.x, p.y);

        // ------------------------------------------------------------ the raft

        bool raft; Vector2 raftAt, bow, side;

        /// Where she lies, or that she isn't there.
        public void SetRaft(bool there, Vector2 at, float heading) { raft = there; raftAt = at; bow = Chart2.Dir(heading); side = new Vector2(bow.y, -bow.x); }
        /// A place on her, x to starboard and z towards the bow, on the island.
        public Vector2 OnRaft(float x, float z) => raftAt + side * x + bow * z;
        /// How far this is from her edge. 0 on her.
        public float RaftGap(Vector2 p)
        {
            var d = p - raftAt; float x = Mathf.Max(0f, Mathf.Abs(Chart2.Dot(d, side)) - ShipLayout.RaftSize.x * 0.5f), z = Mathf.Max(0f, Mathf.Abs(Chart2.Dot(d, bow)) - ShipLayout.RaftSize.y * 0.5f);
            return Mathf.Sqrt(x * x + z * z);
        }
        /// The nearest point of her.
        public Vector2 RaftSide(Vector2 p)
        {
            var d = p - raftAt; float hx = ShipLayout.RaftSize.x * 0.5f, hz = ShipLayout.RaftSize.y * 0.5f;
            return OnRaft(Mathf.Clamp(Chart2.Dot(d, side), -hx, hx), Mathf.Clamp(Chart2.Dot(d, bow), -hz, hz));
        }
        /// The line from a to b keeps clear of her.
        bool PastRaft(Vector2 a, Vector2 b)
        {
            if (!raft || RaftGap(a) > Beside + Chart2.Dist(a, b)) return true;
            int n = Mathf.CeilToInt(Chart2.Dist(a, b) / 0.15f); for (int i = 1; i <= n; i++) if (!OffRaft(a + (b - a) * ((float)i / n))) return false;
            return true;
        }
        bool OffRaft(Vector2 p) => !raft || RaftGap(p) >= Beside - 0.01f;

        // ------------------------------------------------------------ what is open

        /// Nothing solid within this of here.
        public bool Clear(Vector2 p, float body)
        {
            for (int e = first[InBin(p.y) * bins + InBin(p.x)]; e >= 0; e = next[e]) { var s = solids[which[e]]; float x = p.x - s.X, z = p.y - s.Z, r = s.R + body; if (x * x + z * z < r * r) return false; }
            return true;
        }

        /// Nothing solid within this of the line, for short lines.
        bool Passes(Vector2 a, Vector2 b, float body)
        {
            var mid = (a + b) * 0.5f; var d = b - a; float l = Chart2.Dot(d, d);
            for (int e = first[InBin(mid.y) * bins + InBin(mid.x)]; e >= 0; e = next[e])
            {
                var s = solids[which[e]]; var c = new Vector2(s.X, s.Z); float t = l < 1e-6f ? 0f : Mathf.Clamp01(Chart2.Dot(c - a, d) / l); var q = a + d * t - c; float r = s.R + body;
                if (Chart2.Dot(q, q) < r * r) return false;
            }
            return true;
        }

        bool Open(int x, int z) => x >= -half && x <= half && z >= -half && z <= half && on[At(x, z)];
        /// Good ground on every side of here.
        bool Firm(Vector2 p) { int x = Mathf.FloorToInt(p.x), z = Mathf.FloorToInt(p.y); return Open(x, z) && Open(p.x > x ? x + 1 : x, z) && Open(x, p.y > z ? z + 1 : z) && Open(p.x > x ? x + 1 : x, p.y > z ? z + 1 : z); }

        /// Somebody could stand here.
        public bool Stand(Vector2 p) => Firm(p) && Clear(p, Body) && OffRaft(p) && Height(p) > Deepest;

        /// Somebody could walk straight from a to b. a itself is taken as given.
        public bool Straight(Vector2 a, Vector2 b)
        {
            float l = Chart2.Dist(a, b); if (l < 1e-3f) return true; int n = Mathf.CeilToInt(l / 0.4f); float was = Height(a), most = 0.7f * l / n + 0.02f; bool leaving = !OffRaft(a); float gap = leaving ? RaftGap(a) : 0f;
            for (int i = 1; i <= n; i++)
            {
                var p = a + (b - a) * ((float)i / n); if (!Firm(p) || !Passes(a + (b - a) * ((i - 1f) / n), p, Body - 0.01f)) return false;
                if (leaving) { float g = RaftGap(p); if (g < gap) return false; gap = g; leaving = !OffRaft(p); } else if (!PastRaft(a + (b - a) * ((i - 1f) / n), p)) return false;
                float h = Height(p); if (Mathf.Abs(h - was) > most) return false; was = h;
            }
            return true;
        }

        // ------------------------------------------------------------ finding the way

        /// The open place nearest to here, or -1.
        int Nearest(Vector2 p, float within)
        {
            int cx = Mathf.RoundToInt(p.x), cz = Mathf.RoundToInt(p.y), best = -1, far = Mathf.CeilToInt(within); float near = within;
            for (int z = cz - far; z <= cz + far; z++) for (int x = cx - far; x <= cx + far; x++)
                {
                    if (!Open(x, z) || ways[At(x, z)] == 0) continue; var q = new Vector2(x, z); float d = Chart2.Dist(p, q);
                    if (d >= near || !OffRaft(q)) continue; near = d; best = At(x, z);
                }
            return best;
        }

        /// <summary>
        /// The way from a to b, or to the nearest place to b there is, written into path. The number of points in it, a not counted; 0 if
        /// there is no way. Each point can be walked to straight from the one before.
        /// </summary>
        public int Way(Vector2 a, Vector2 b, Vector2[] path)
        {
            if (Stand(b) && Straight(a, b)) { path[0] = b; return 1; }
            int goal = Nearest(b, 6f); if (goal < 0) return 0;
            turn++; count = 0; bool found = false; int looked = 0, best = -1; float least = float.MaxValue; int cx = Mathf.FloorToInt(a.x), cz = Mathf.FloorToInt(a.y);
            // From every place round about, so that a new way never begins with a step back.
            for (int z = cz - 1; z <= cz + 2; z++) for (int x = cx - 1; x <= cx + 2; x++)
                {
                    var q = new Vector2(x, z); if (!Open(x, z) || !OffRaft(q) || OffRaft(a) && !PastRaft(a, q) || !Passes(a, q, Body - 0.02f)) continue;
                    float d = Chart2.Dist(a, q); if (d < 1.5f && Mathf.Abs(high[At(x, z)] - Height(a)) < 0.7f * d + 0.1f) Begin(At(x, z), d, goal);
                }
            if (count == 0) { int start = Nearest(a, 2.5f); if (start < 0) return 0; Begin(start, 0f, goal); }
            while (count > 0 && !found)
            {
                int i = Pop(out float r); if (r > cost[i] + Guess(i, goal) + 1e-3f) continue; // a better way here was found since
                if (i == goal) { found = true; break; }
                if (++looked > heap.Length) break; float g = Guess(i, goal); if (g < least) { least = g; best = i; }
                int w = ways[i];
                for (int d = 0; d < 8; d++)
                {
                    if ((w & 1 << d) == 0) continue; int j = i + Dz[d] * wide + Dx[d]; if (raft && !PastRaft(Place(i), Place(j))) continue;
                    float c = cost[i] + ((d & 1) != 0 ? 1.414f : 1f) * (high[j] < 0f ? 1.6f : 1f) + Mathf.Abs(high[j] - high[i]) * 0.5f;
                    if (seen[j] == turn && cost[j] <= c) continue; if (count >= heap.Length - 1) return 0;
                    seen[j] = turn; cost[j] = c; from[j] = i; Push(j, c + Guess(j, goal));
                }
            }
            if (!found) { if (best < 0) return 0; goal = best; } // as near as one can get
            int n = 0; for (int i = goal; i >= 0; i = from[i]) n++;
            if (n >= path.Length) return 0;
            int k = n; for (int i = goal; i >= 0; i = from[i]) path[--k] = Place(i);
            if (Stand(b) && Straight(path[n - 1], b)) path[n++] = b;
            return n;
        }

        void Begin(int i, float c, int goal) { cost[i] = c; from[i] = -1; seen[i] = turn; Push(i, c + Guess(i, goal)); }

        float Guess(int i, int goal) { float x = Mathf.Abs(i % wide - goal % wide), z = Mathf.Abs(i / wide - goal / wide); return x > z ? x + 0.414f * z : z + 0.414f * x; }

        void Push(int i, float r)
        {
            int k = count++; while (k > 0) { int up = (k - 1) / 2; if (rank[up] <= r) break; rank[k] = rank[up]; heap[k] = heap[up]; k = up; }
            rank[k] = r; heap[k] = i;
        }
        int Pop(out float r)
        {
            int top = heap[0]; r = rank[0]; count--; if (count == 0) return top; float v = rank[count]; int i = heap[count], k = 0;
            while (true) { int c = k * 2 + 1; if (c >= count) break; if (c + 1 < count && rank[c + 1] < rank[c]) c++; if (rank[c] >= v) break; rank[k] = rank[c]; heap[k] = heap[c]; k = c; }
            rank[k] = v; heap[k] = i; return top;
        }
    }
}
