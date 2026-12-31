using System.Collections.Generic;
using UnityEngine;

namespace Ahoy.AtSea
{
    /// Something washed up. At is in the island's own space, on the ground; Number is its place in ItemCatalog.All.
    public struct Ashore { public int Number; public Vector3 At; public float Yaw; public bool Hidden; }

    /// <summary>
    /// What part of the island can be walked to from where they land, and where the things from the ship lie on it. No objects, only numbers.
    /// Whoever leads makes one; what lies where then goes to the other PC as places, like any loose thing.
    /// </summary>
    /// It is worked out a little at a time, by Work.
    public sealed class LegShore
    {
        /// Metres from the island's middle to the edge of what is looked at: its land and a little water.
        readonly int Half, Wide;
        const float Lowest = -0.9f, Steepest = 0.62f, Body = 0.45f;

        readonly LegPlan plan; readonly float[] high; readonly bool[] on;
        readonly List<Vector2> beach = new List<Vector2>();

        readonly IEnumerator<bool> steps;
        /// Everything is known.
        public bool Ready { get; private set; }
        /// What lies where, once Ready.
        public List<Ashore> Washed { get; private set; } = new List<Ashore>();

        /// left: numbers of what this run left behind and isn't spoken for. None: nothing is laid out.
        public LegShore(LegPlan p, List<int> left) { plan = p; Half = Mathf.CeilToInt(p.Shape.LandRadius) + 7; Wide = Half * 2 + 1; high = new float[Wide * Wide]; on = new bool[Wide * Wide]; steps = Steps(left); }

        /// Goes on with it until this much of the clock is used up. Always does something.
        public void Work(System.Diagnostics.Stopwatch clock, double ms) { while (!Ready) { if (!steps.MoveNext()) Ready = true; if (clock.Elapsed.TotalMilliseconds >= ms) return; } }
        public LegShore Finish() { while (steps.MoveNext()) { } Ready = true; return this; }

        IEnumerator<bool> Steps(List<int> left)
        {
            var s = plan.Shape;
            for (int z = -Half; z <= Half; z++) { for (int x = -Half; x <= Half; x++) high[At(x, z)] = s.Blocks(x, z, Body) ? float.NaN : s.Height(x, z); yield return false; }
            foreach (var o in s.Props)
            {
                float r = Thick(o); if (r <= 0f) continue; r += Body;
                for (int z = Mathf.CeilToInt(o.At.z - r); z <= o.At.z + r; z++) for (int x = Mathf.CeilToInt(o.At.x - r); x <= o.At.x + r; x++)
                        if (Mathf.Abs(x) <= Half && Mathf.Abs(z) <= Half && (x - o.At.x) * (x - o.At.x) + (z - o.At.z) * (z - o.At.z) < r * r) high[At(x, z)] = float.NaN;
            }
            var open = new Queue<int>();
            for (int z = Mathf.RoundToInt(s.Landing.y); z < s.Landing.y + 8f && open.Count == 0; z++) { int x = Mathf.RoundToInt(s.Landing.x); if (high[At(x, z)] > 0.1f) { on[At(x, z)] = true; open.Enqueue(At(x, z)); } }
            int done = 0;
            while (open.Count > 0)
            {
                if (++done % 48 == 0) yield return false;
                int c = open.Dequeue(), cx = c % Wide - Half, cz = c / Wide - Half;
                for (int dz = -1; dz <= 1; dz++) for (int dx = -1; dx <= 1; dx++)
                    {
                        int x = cx + dx, z = cz + dz; if (dx == 0 && dz == 0 || Mathf.Abs(x) > Half || Mathf.Abs(z) > Half || on[At(x, z)]) continue;
                        float h = high[At(x, z)], d = dx != 0 && dz != 0 ? 1.414f : 1f; if (!(h > Lowest) || Mathf.Abs(h - high[c]) > Steepest * d) continue;
                        // No bank hidden between two easy places.
                        float mid = s.Height(cx + dx * 0.5f, cz + dz * 0.5f); if (Mathf.Abs(mid - high[c]) > 0.45f * d || Mathf.Abs(h - mid) > 0.45f * d) continue;
                        on[At(x, z)] = true; open.Enqueue(At(x, z));
                    }
            }
            for (int z = -Half + 1; z < Half; z++) { yield return false; for (int x = -Half + 1; x < Half; x++) if (on[At(x, z)] && high[At(x, z)] > 0.7f && high[At(x, z)] < 1.6f && s.Slope(x, z) < 13f && Room(x, z, 0.6f)) beach.Add(new Vector2(x, z)); }

            if (left == null) yield break;
            var dice = new Rng(Hash.Mix(plan.Seed, 0xA5803u)); var from = plan.AtSecond ? left : Pick(left, ref dice); var order = plan.AtSecond ? OnTheSecond : Order;
            for (int i = 0; i < from.Count; i++)
            {
                var where = order[i]; Vector2 at = default; bool found = false;
                for (int go = 0; go < 2 && !found; go++, where = Where.Beach)
                {
                    float best = float.MinValue; int fit = 0;
                    for (int tries = 0; tries < Tries && fit < Enough(where); tries += 4) { yield return false; Look(where, 4, ref dice, ref best, ref fit, ref at); }
                    found = fit > 0; if (found) break;
                }
                Washed.Add(new Ashore { Number = from[i], At = new Vector3(at.x, s.Height(at.x, at.y), at.y), Yaw = dice.Range(0f, 360f), Hidden = where == Where.Tucked });
            }
        }
        const int Tries = 2600;
        static int Enough(Where w) => w == Where.Tucked ? 60 : 14;

        int At(int x, int z) => (z + Half) * Wide + x + Half;
        /// How far from its middle a prop stops somebody walking. Bushes are walked through.
        public static float Thick(IslandProp o) => IslandShape.Boulder(o.Name, out float thick, out _) ? (thick + 0.05f) * o.Scale : o.Name == "isle_palm" || o.Name == "isle_palm_bent" ? 0.3f * o.Scale : IslandShape.Post(o);

        /// Whether somebody who lands can walk here, and so walk back.
        public bool Reached(float x, float z) { int i = Mathf.RoundToInt(x), k = Mathf.RoundToInt(z); return Mathf.Abs(i) <= Half && Mathf.Abs(k) <= Half && on[At(i, k)]; }

        /// The nearest place on the sand that can be walked to, and is clear of the raft. Where the sea brings things back.
        public Vector2 BeachBy(Vector2 local, Vector2 raft)
        {
            Vector2 best = new Vector2(plan.Shape.Landing.x, plan.Shape.Landing.y + 4f); float near = float.MaxValue;
            foreach (var b in beach) { float d = Chart2.Dist(b, local); if (d < near && Chart2.Dist(b, raft) > 3.5f) { near = d; best = b; } }
            return best;
        }

        // ------------------------------------------------------------ laying things out

        enum Where { Near, Beach, Hill, Tucked }
        static readonly Where[] Order = { Where.Near, Where.Hill, Where.Beach, Where.Tucked, Where.Hill, Where.Beach, Where.Beach, Where.Tucked, Where.Beach };
        /// The one worth coming for is up on the rock.
        static readonly Where[] OnTheSecond = { Where.Hill, Where.Near, Where.Beach };
        /// How many. The bigger island takes two more.
        public const int Fewest = 5, Most = 9;

        /// Something of everything: no more than one that takes all of somebody's strength, and little ones only where they'll be seen.
        List<int> Pick(List<int> left, ref Rng r)
        {
            var pool = new List<int>(left); pool.Sort(); for (int i = pool.Count - 1; i > 0; i--) { int k = Mathf.Min(i, Mathf.FloorToInt(r.Value * (i + 1))); int t = pool[i]; pool[i] = pool[k]; pool[k] = t; }
            int more = plan.Shape.Kind == IslandKind.Wild ? 2 : 0, want = Fewest + more + Mathf.Min(2, Mathf.FloorToInt(r.Value * 3f)), heavy = 0, two = 0, tiny = 0; var got = new List<int>();
            foreach (int n in pool)
            {
                var d = ItemCatalog.All[n]; if (got.Count >= want) break;
                if (d.Size == ItemSize.Heavy && heavy++ > 0 || d.Size == ItemSize.Big && two++ > 2 || d.Size == ItemSize.Pocket && tiny++ > 0) continue;
                got.Add(n);
            }
            foreach (int n in pool) if (got.Count < Mathf.Min(want, pool.Count) && !got.Contains(n)) got.Add(n);
            // Heavy down on the beach, small on the hill and tucked away, the tiny one close to where they land.
            var laid = new List<int>();
            for (int i = 0; i < got.Count; i++)
            {
                int best = -1; float most = float.MinValue;
                foreach (int n in got) { if (laid.Contains(n)) continue; float f = Fits(ItemCatalog.All[n].Size, Order[i]); if (f > most) { most = f; best = n; } }
                laid.Add(best);
            }
            return laid;
        }

        static float Fits(ItemSize s, Where w) => w == Where.Near ? (s == ItemSize.Big ? 3f : s == ItemSize.Small ? 2f : 1f) : w == Where.Tucked ? (s == ItemSize.Small ? 3f : s == ItemSize.Big ? 1f : 0f) : w == Where.Hill ? (s == ItemSize.Small ? 3f : s == ItemSize.Big ? 2f : 0f) : (s == ItemSize.Heavy ? 4f : s == ItemSize.Pocket ? 3f : 2f);

        void Look(Where where, int tries, ref Rng r, ref float best, ref int fit, ref Vector2 at)
        {
            var s = plan.Shape; var land = s.Landing; Vector2 view = land; foreach (var p in s.Spots) if (p.Kind == SpotKind.View) view = new Vector2(p.At.x, p.At.z);
            for (int i = 0; i < tries && fit < Enough(where); i++)
            {
                bool by = where == Where.Near; int x = Mathf.FloorToInt(by ? land.x + r.Range(-15f, 16f) : r.Range(-Half + 1f, Half)), z = Mathf.FloorToInt(by ? land.y + r.Range(-15f, 16f) : r.Range(-Half + 1f, Half)); if (Mathf.Abs(x) >= Half || Mathf.Abs(z) >= Half || !on[At(x, z)]) continue;
                float h = high[At(x, z)], off = Chart2.Dist(new Vector2(x, z), land); var here = new Vector2(x, z);
                if (h < 0.7f || h > 1.7f && (where == Where.Beach || where == Where.Near) || h < 3.4f && where == Where.Hill || where == Where.Near && (off < 7f || off > 15f) || where == Where.Beach && off < 18f || where == Where.Tucked && off < 20f) continue;
                if (s.Slope(x, z) > (where == Where.Beach || where == Where.Near ? 11f : 14f) || !Room(x, z, 1.1f)) continue;
                float gap = 99f; foreach (var o in Washed) gap = Mathf.Min(gap, Chart2.Dist(here, new Vector2(o.At.x, o.At.z))); if (gap < 8f) continue;
                fit++; float good = Mathf.Min(gap, 22f); if (where == Where.Hill && plan.AtSecond) good = h;
                // Out of sight of the landing and of the hilltop, off the path, with something growing over it.
                if (where == Where.Tucked) good = (Sees(land, here) ? 0f : 40f) + (Sees(view, here) ? 0f : 25f) + (s.OnPath(x, z, out _) > 0.05f ? -20f : 0f) + (Growing(x, z) ? 12f : 0f) + gap * 0.3f;
                if (good > best) { best = good; at = here; }
            }
        }

        /// Clear of what stands there, of the spots, and of the places kept for the puzzles.
        bool Room(float x, float z, float more)
        {
            var s = plan.Shape;
            foreach (var o in s.Props) { float t = Thick(o); float d = Chart2.Dist(new Vector2(o.At.x, o.At.z), new Vector2(x, z)); if (d < (t > 0f ? t + more : 0.7f)) return false; }
            foreach (var p in s.Spots) if (Chart2.Dist(new Vector2(p.At.x, p.At.z), new Vector2(x, z)) < (p.Kind == SpotKind.Store ? 5.5f : p.Kind == SpotKind.RopePost ? 3.5f : p.Kind == SpotKind.Landing ? 0f : 3f)) return false;
            if (s.Blocks(x, z, more)) return false; var m = s.MeadowAt;
            return Mathf.Abs(x - m.x) > IslandShape.MeadowHalf.x || Mathf.Abs(z - m.y) > IslandShape.MeadowHalf.y;
        }

        bool Growing(float x, float z) { foreach (var o in plan.Shape.Props) if ((o.Name == "isle_bush" || o.Name == "isle_fern") && Chart2.Dist(new Vector2(o.At.x, o.At.z), new Vector2(x, z)) < 2f) return true; return false; }

        /// Whether the ground leaves somebody standing at a sight of something knee high at b.
        public bool Sees(Vector2 a, Vector2 b)
        {
            var s = plan.Shape; float ha = Mathf.Max(0f, s.Height(a.x, a.y)) + 1.6f, hb = s.Height(b.x, b.y) + 0.4f; int n = Mathf.CeilToInt(Chart2.Dist(a, b));
            for (int i = 1; i < n; i++) { float t = (float)i / n; if (s.Height(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t) > ha + (hb - ha) * t) return false; }
            return true;
        }
    }
}
