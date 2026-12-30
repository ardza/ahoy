using System.Collections.Generic;
using UnityEngine;

namespace Ahoy.AtSea
{
    /// <summary>
    /// "One up, one down": twelve cairns in the meadow, all alike, and pale stones in long lines that cross at one of them. The grass hides
    /// the stones from whoever stands among them; from the hilltop one looks down between the tufts. Only numbers, from the island alone,
    /// so it is the same on every PC.
    /// </summary>
    public sealed class LegCairns
    {
        public struct Thing { public Vector3 At; public float Yaw, Scale; }
        public const int Lines = 3; public const float Eye = 1.6f, GrassHigh = 0.5f, GrassWide = 0.3f, StoneHigh = 0.12f;
        public const float Clear = 5.4f;
        const float Apart = 3.3f, Near = 1.75f, Step = 1.5f, Longest = 16f, Ring = 0.95f;

        public readonly Thing[] Cairns = new Thing[LegState.CairnCount];
        /// Which one the lines cross at.
        public int Right { get; private set; }
        public readonly List<Thing> Stones = new List<Thing>(), Grass = new List<Thing>();
        /// Which line each stone belongs to, -1 for the odd one that is in none, and which way each line runs, in degrees.
        public readonly List<int> LineOf = new List<int>(); public readonly float[] Runs = new float[Lines];

        Vector3 hill;
        readonly IslandShape s; readonly uint seed; readonly List<Vector2> solid = new List<Vector2>(); readonly IEnumerator<bool> steps;
        /// Everything is known.
        public bool Ready { get; private set; }

        public LegCairns(LegPlan plan) { s = plan.Shape; seed = plan.Seed; steps = Steps(); }

        /// Goes on with it until this much of the clock is used up. Always does something.
        public void Work(System.Diagnostics.Stopwatch clock, double ms) { while (!Ready) { if (!steps.MoveNext()) Ready = true; if (clock.Elapsed.TotalMilliseconds >= ms) return; } }
        public LegCairns Finish() { while (!Ready) if (!steps.MoveNext()) Ready = true; return this; }

        IEnumerator<bool> Steps()
        {
            foreach (var o in s.Spots) if (o.Kind == SpotKind.View) hill = o.At + Vector3.up * Eye;
            var r = new Rng(Hash.Mix(seed, 0xCA124u));
            foreach (var o in s.Props) if (Mathf.Abs(o.At.x - s.MeadowAt.x) < IslandShape.MeadowHalf.x + 2f && Mathf.Abs(o.At.z - s.MeadowAt.y) < IslandShape.MeadowHalf.y + 2f) solid.Add(new Vector2(o.At.x, o.At.z));

            // Scattered evenly: of several throws the one furthest from the others. The first is the right one, so it has room for its lines.
            var at = new List<Vector2>(); float most = float.MinValue; var mid = new Vector2(); var way = new float[Lines]; var turn = new float[Lines];
            for (int go = 0; go < 90 || most < 36f && go < 400; go++) // 36: every line has its six stones
            {
                yield return false;
                var p = new Vector2(r.Range(-9f, 9f), r.Range(-6f, 6f)); float start = r.Range(86f, 94f); var c = InMeadow(p); if (Inside(c) > Deepest || !Good(c, 0.6f)) continue; // never the one furthest in: that would tell
                float good = 0f, least = float.MaxValue; for (int l = 0; l < Lines; l++) { turn[l] = start + (l - 1) * 45f + r.Range(-3f, 3f); // mostly along the meadow, where there is length for them
                    int n = 0; for (int side = -1; side <= 1; side += 2) n += Along(c, turn[l] + (side < 0 ? 180f : 0f), l); good += n; least = Mathf.Min(least, n); }
                // Any place where they fit, not the best one: that would be the middle.
                good = Mathf.Min(least, 6f) * 6f + Mathf.Min(good, 19f) * 0.2f + r.Range(0f, 4f);  if (good > most) { most = good; mid = c; System.Array.Copy(turn, way, Lines); }
            }
            at.Add(mid); System.Array.Copy(way, Runs, Lines);
            for (int l = 0; l < Lines; l++) for (int side = -1; side <= 1; side += 2) Along(mid, way[l] + (side < 0 ? 180f : 0f), l, true);
            var left = new int[Lines]; foreach (int l in LineOf) left[l]++;
            for (int k = 1; k < Cairns.Length; k++)
            {
                Vector2 best = default; float far = -1f;
                for (int go = 0; go < 220; go++)
                {
                    if (go % 12 == 0) yield return false;
                    // The first few go further in than the right one can.
                    float wide = k <= Central ? 7f : 10.4f, deep = k <= Central ? 3f : 6.4f; var p = InMeadow(new Vector2(r.Range(-wide, wide), r.Range(-deep, deep))); if (!Good(p, 0.6f)) continue;
                    float d = float.MaxValue; foreach (var o in at) d = Mathf.Min(d, Chart2.Dist(o, p)); d = Mathf.Min(d, Apart + r.Range(0f, 0.8f)); if (d > far && Spares(p, left)) { far = d; best = p; }
                }
                at.Add(best);
                // Stones keep away from every cairn, so that standing by one tells nothing.
                for (int i = Stones.Count - 1; i >= 0; i--) if (Chart2.Dist(new Vector2(Stones[i].At.x, Stones[i].At.z), best) < Near) { left[LineOf[i]]--; Stones.RemoveAt(i); LineOf.RemoveAt(i); }
            }
            yield return false;
            // Which place in the list the right one has says nothing.
            for (int i = at.Count - 1; i > 0; i--) { int k = r.Range(0, i + 1); var t = at[i]; at[i] = at[k]; at[k] = t; if (Right == i) Right = k; else if (Right == k) Right = i; }
            for (int i = 0; i < at.Count; i++) Cairns[i] = On(at[i], r.Range(0f, 360f), r.Range(0.94f, 1.06f));

            // Odd stones beside the cairns, or the right one could be told by the bare ground round it. It comes last, and gets as many as some other has.
            for (int k = 0; k < at.Count; k++)
            {
                yield return false; int i = k < at.Count - 1 ? k < Right ? k : k + 1 : Right; bool last = i == Right; int by = About(at[i], Beside), want = r.Range(0f, 1f) < 0.3f ? 2 : 1;
                if (last) { int o = r.Range(0, at.Count - 1); want = Mathf.Clamp(About(at[o < Right ? o : o + 1], Round), 1, 5); if (by > 0) by = About(at[i], Round); }
                for (int go = 0; go < 90 && by < want; go++) { var p = at[i] + Chart2.Dir(r.Range(0f, 360f)) * r.Range(Near + 0.1f, by == 0 || !last ? Beside : Round - 0.3f); if (!Odd(p, mid, at)) continue; Stones.Add(On(p, 0f, 1f)); LineOf.Add(-1); by++; }
            }
            for (int i = 0; i < Stones.Count; i++) { var t = Stones[i]; t.Yaw = r.Range(0f, 360f); t.Scale = r.Range(0.9f, 1.12f); Stones[i] = t; }

            // Grass all round every stone, a step off, and rings of it with nothing in them, so that where it grows says nothing either.
            int stones = Stones.Count;
            for (int i = 0; i < stones; i++)
            {
                yield return false;
                // One between each two of a line as well: the cairn they point at is just where one would look along them.
                for (int k = 0; k < 10; k++) { bool on = k % 5 == 0; float out_ = on ? Step * 0.5f : r.Range(Ring - 0.04f, Ring + 0.03f); Tuft(ref r, new Vector2(Stones[i].At.x, Stones[i].At.z) + Chart2.Dir((LineOf[i] < 0 ? 0f : Runs[LineOf[i]]) + k * 36f + (on ? 0f : r.Range(-4f, 4f))) * out_, 0.95f, 1f, out_); }
            }
            for (int k = 0, go = 0; k < stones / 2 && go < 900; go++)
            {
                if (go % 12 == 0) yield return false;
                var p = InMeadow(new Vector2(r.Range(-10.6f, 10.6f), r.Range(-6.6f, 6.6f))); if (!Good(p, 0.3f)) continue; bool close = false;
                foreach (var t in Stones) if (Chart2.Dist(new Vector2(t.At.x, t.At.z), p) < 1.5f) { close = true; break; }
                foreach (var c in Cairns) if (Chart2.Dist(new Vector2(c.At.x, c.At.z), p) < 1.4f) { close = true; break; }
                if (close) continue; k++; float from = r.Range(0f, 60f);
                for (int i = 0; i < 6; i++) Tuft(ref r, p + Chart2.Dir(from + i * 60f + r.Range(-12f, 12f)) * r.Range(0.6f, 0.95f), 0.85f, 1f);
            }
            // What still stands between the hilltop and a stone goes.
            foreach (var t in Stones) { yield return false; for (int i = Blocks(hill, t.At); i >= 0; i = Blocks(hill, t.At)) Grass.RemoveAt(i); }
        }

        /// Room here for a stone that belongs to no line and makes none longer.
        bool Odd(Vector2 p, Vector2 mid, List<Vector2> at)
        {
            if (!Good(p, 0.3f)) return false;
            foreach (var c in at) if (Chart2.Dist(c, p) < Near) return false;
            foreach (var t in Stones) if (Chart2.Dist(new Vector2(t.At.x, t.At.z), p) < 1.35f) return false;
            foreach (float w in Runs) { var d = Chart2.Dir(w); if (Mathf.Abs((p.x - mid.x) * d.y - (p.y - mid.y) * d.x) < 0.7f) return false; }
            return true;
        }
        /// How far in from the edge of the meadow.
        float Inside(Vector2 p) => Mathf.Min(IslandShape.MeadowHalf.x - Mathf.Abs(p.x - s.MeadowAt.x), IslandShape.MeadowHalf.y - Mathf.Abs(p.y - s.MeadowAt.y));
        const float Deepest = 4.2f; const int Central = 3;
        const float Beside = 3f, Round = 5f;
        int About(Vector2 p, float round) { int n = 0; foreach (var t in Stones) if (Chart2.Dist(new Vector2(t.At.x, t.At.z), p) < round) n++; return n; }

        /// Whether every line still has enough stones with a cairn here.
        bool Spares(Vector2 p, int[] left)
        {
            for (int l = 0; l < Lines; l++) { int n = left[l]; for (int i = 0; i < Stones.Count; i++) if (LineOf[i] == l && Chart2.Dist(new Vector2(Stones[i].At.x, Stones[i].At.z), p) < Near) n--; if (n < Fewest && n < left[l]) return false; }
            return true;
        }
        const int Fewest = 5;

        Vector2 InMeadow(Vector2 p) => new Vector2(s.MeadowAt.x + p.x * s.Side, s.MeadowAt.y + p.y);
        bool Within(Vector2 p) => Mathf.Abs(p.x - s.MeadowAt.x) <= IslandShape.MeadowHalf.x && Mathf.Abs(p.y - s.MeadowAt.y) <= IslandShape.MeadowHalf.y;
        Thing On(Vector2 p, float yaw, float scale) => new Thing { At = new Vector3(p.x, s.Height(p.x, p.y), p.y), Yaw = yaw, Scale = scale };

        /// Level meadow, off the path, clear of what grows there.
        bool Good(Vector2 p, float room)
        {
            if (!Within(p) || s.Height(p.x, p.y) < 1.7f || s.Slope(p.x, p.y) > 15f || s.OnPath(p.x, p.y, out _) > 0.12f) return false;
            foreach (var o in solid) if (Chart2.Dist(o, p) < room + 0.8f) return false;
            return true;
        }

        /// Stones from here outwards, and how many there are.
        int Along(Vector2 from, float way, int line, bool lay = false)
        {
            var d = Chart2.Dir(way); int n = 0;
            for (float f = Clear; f < Longest; f += Step)
            {
                var p = from + d * f; if (!Good(p, 0.3f)) continue;
                n++; if (lay) { Stones.Add(On(p, 0f, 1f)); LineOf.Add(line); }
            }
            return n;
        }

        /// As high as it can be without hiding from the hill what lies a step behind it.
        float Tall(Vector2 p, float ring) { float y = s.Height(p.x, p.y), down = (hill.y - y) / Mathf.Max(1f, Chart2.Dist(new Vector2(hill.x, hill.z), p)); return Mathf.Clamp((StoneHigh + ring * down - 0.02f) / GrassHigh, 0.7f, 1.5f); }

        void Tuft(ref Rng r, Vector2 p, float low, float high, float ring = Ring)
        {
            float yaw = r.Range(0f, 360f), scale = r.Range(low, high) * Tall(p, ring); if (Grass.Count >= MostGrass || s.OnPath(p.x, p.y, out _) > 0.4f || s.Slope(p.x, p.y) > 24f) return;
            foreach (var t in Stones) if (Chart2.Dist(new Vector2(t.At.x, t.At.z), p) < 0.7f) return;
            foreach (var c in Cairns) if (Chart2.Dist(new Vector2(c.At.x, c.At.z), p) < 0.95f) return;
            foreach (var g in Grass) if (Chart2.Dist(new Vector2(g.At.x, g.At.z), p) < 0.4f) return;
            Grass.Add(On(p, yaw, scale));
        }
        public const int MostGrass = 300;

        /// Whether the grass and the ground leave an eye here a sight of a stone.
        public bool Sees(Vector3 eye, Vector3 stone)
        {
            if (Blocks(eye, stone) >= 0) return false;
            var to = stone + Vector3.up * StoneHigh; float dx = to.x - eye.x, dz = to.z - eye.z, l = Mathf.Sqrt(dx * dx + dz * dz);
            for (float f = 1f; f < l; f += 0.7f) { float t = f / l; if (s.Height(eye.x + dx * t, eye.z + dz * t) > eye.y + (to.y - eye.y) * t) return false; }
            return true;
        }

        /// The tuft that hides a stone from here, or -1.
        int Blocks(Vector3 eye, Vector3 stone)
        {
            var to = stone + Vector3.up * StoneHigh; float dx = to.x - eye.x, dz = to.z - eye.z, l = Mathf.Sqrt(dx * dx + dz * dz); if (l < 0.3f) return -1;
            for (int i = 0; i < Grass.Count; i++)
            {
                var g = Grass[i];
                float t = ((g.At.x - eye.x) * dx + (g.At.z - eye.z) * dz) / (l * l); if (t <= 0f || t >= 1f) continue;
                float ox = eye.x + dx * t - g.At.x, oz = eye.z + dz * t - g.At.z, off = Mathf.Sqrt(ox * ox + oz * oz) / g.Scale; if (off > GrassWide) continue;
                if (eye.y + (to.y - eye.y) * t < g.At.y + GrassHigh * g.Scale * (1f - 0.4f * off / GrassWide)) return i;
            }
            return -1;
        }
    }
}
