using System.Collections.Generic;
using UnityEngine;

namespace Ahoy.AtSea
{
    /// <summary>
    /// The map as somebody would draw it with a stick of charcoal: the coast in one bold wandering line, hills as strokes running down them, the
    /// ways dashed, the creek, and a small mark for each place found. Every stroke waits for the square it lies in to be seen.
    /// Plain pixels and no engine, so the same picture can be looked at outside Unity. Pixels run from the lower left, +Z up.
    /// </summary>
    public sealed class ChartDrawing
    {
        public const int Px = 768; const float PerMetre = Px / (IslandChart.Half * 2f);
        /// The part of it that is on the sheet: the island lies a little above the middle.
        public const float U0 = 0.04f, U1 = 0.96f, V0 = 0.11f, V1 = 1f;
        struct Stroke { public float Ax, Az, Bx, Bz, Wide, Dark; }

        readonly IslandShape shape; readonly ChartEye eye; readonly bool bark; readonly uint seed;
        readonly List<Stroke>[] waiting = new List<Stroke>[IslandChart.Wide * IslandChart.Wide];
        readonly byte[] paper = new byte[Px * Px], ink = new byte[Px * Px]; readonly bool[] drawn = new bool[IslandChart.Wide * IslandChart.Wide];
        /// What is to be shown. Changed: something in it is new since it was last asked.
        public readonly Color32[] Pixels = new Color32[Px * Px];
        int step, row, turn = -1; byte found, raftX = IslandChart.NoRaft, raftZ; Vector2 raftAt; bool changed;
        /// The sheet itself is there; before that Pixels is empty.
        public bool Ready => step >= 3;

        public ChartDrawing(IslandShape s, ChartEye e, uint island, bool onBark) { shape = s; eye = e; bark = onBark; seed = Hash.Mix(island, 0xC4A7u); }

        /// A little at a time. True once it shows everything that has been seen.
        public bool Work(IslandChart c, System.Diagnostics.Stopwatch clock, double ms)
        {
            if (step == 0) { if (!eye.Work(clock, ms)) return false; step = 1; }
            if (step == 1) { while (row < Px) { Paper(row++); if (clock.Elapsed.TotalMilliseconds > ms) return false; } row = 0; step = 2; }
            if (step == 2) { while (row < 5) { if (row == 0) Coast(); else if (row == 1) Hills(); else if (row == 2) Ways(); else if (row == 3) Creek(); row++; if (clock.Elapsed.TotalMilliseconds > ms) return false; } step = 3; row = 0; changed = true; }
            if (c.Turn == turn) return true;
            // A raft that has moved is rubbed out where it was, and what the mark had covered is drawn again.
            if (raftX != IslandChart.NoRaft && (c.RaftX != raftX || c.RaftZ != raftZ)) { Rub(raftAt, 6f); raftX = IslandChart.NoRaft; row = 0; }
            int now = c.Turn;
            for (; row < waiting.Length; row++)
            {
                if (drawn[row] || !c.Seen(row)) continue; drawn[row] = true; if (waiting[row] == null) continue;
                foreach (var s in waiting[row]) if (!Covered((s.Ax + s.Bx) * 0.5f, (s.Az + s.Bz) * 0.5f)) Draw(s); changed = true; if (clock.Elapsed.TotalMilliseconds > ms) { row++; return false; }
            }
            row = 0;
            for (int i = 0; i < eye.Places.Count; i++) if (c.Has(i) && (found >> i & 1) == 0) { found |= (byte)(1 << i); Sign(eye.Places[i]); changed = true; }
            if (c.HasRaft && (c.RaftX != raftX || c.RaftZ != raftZ)) { raftX = c.RaftX; raftZ = c.RaftZ; raftAt = c.Raft; RaftSign(raftAt); changed = true; }
            turn = now; return c.Turn == turn;
        }

        /// The same sheet told afresh: what is on it stays, and is gone through again.
        public void Again() { turn = -1; }

        /// True once for each time there is something new to show.
        public bool Fresh() { bool b = changed; changed = false; return b; }

        // ------------------------------------------------------------ the sheet

        static float Grain(uint s, int x, int y) => Hash.Unit(Hash.Of(s, x, y));

        void Paper(int y)
        {
            for (int x = 0; x < Px; x++)
            {
                float v;
                if (bark)
                {
                    // Long fibres, darker streaks and a few knots of cork.
                    float run = Noise.Smooth(seed + 1u, x / 90f, y / 5f), streak = Noise.Smooth(seed + 2u, x / 260f, y / 17f); v = 0.80f + 0.09f * run + 0.10f * streak + 0.05f * (Grain(seed, x / 2, y) - 0.5f);
                    float cork = Noise.Smooth(seed + 3u, x / 34f, y / 7f); if (cork > 0.55f) v -= (cork - 0.55f) * 0.7f;
                }
                else
                {
                    // Woven: thread over thread, some thicker than others, and stains from the sea.
                    float warp = Mathf.Sin(x * 1.57f) * 0.5f + 0.5f, weft = Mathf.Sin(y * 1.57f) * 0.5f + 0.5f, over = ((x >> 2) + (y >> 2) & 1) == 0 ? warp : weft;
                    v = 0.89f + 0.05f * over + 0.03f * (Grain(seed, x >> 2, 7) + Grain(seed, y >> 2, 9) - 1f) + 0.05f * Noise.Smooth(seed + 1u, x / 120f, y / 120f) + 0.03f * (Grain(seed, x, y) - 0.5f);
                    float stain = Noise.Smooth(seed + 2u, x / 170f, y / 150f), rim = 1f - Mathf.Clamp01(Mathf.Abs(stain - 0.38f) / 0.035f); v -= 0.05f * rim + (stain > 0.38f ? 0.025f : 0f);
                }
                // Handled at the edges.
                float e = Mathf.Max(0f, Mathf.Min(Mathf.Min(x - U0 * Px, y - V0 * Px), Mathf.Min(U1 * Px - x, V1 * Px - y))); v -= 0.2f * Mathf.Exp(-e / 24f);
                int n = y * Px + x; paper[n] = (byte)Mathf.Clamp((int)(v * 255f), 0, 255); Colour(n);
            }
        }

        void Colour(int n)
        {
            float p = paper[n] / 255f, k = ink[n] / 255f; k = Mathf.Min(k, 0.94f);
            float r = bark ? 0.80f : 0.93f, g = bark ? 0.62f : 0.86f, b = bark ? 0.42f : 0.71f;
            Pixels[n] = new Color32((byte)((r * p * (1f - k) + 0.085f * k) * 255f), (byte)((g * p * (1f - k) + 0.078f * k) * 255f), (byte)((b * p * (1f - k) + 0.075f * k) * 255f), 255);
        }

        // ------------------------------------------------------------ strokes

        /// Metres on the island, the width and the wobble too: a hand doesn't draw a straight line.
        void Add(float ax, float az, float bx, float bz, float wide, float dark)
        {
            int c = IslandChart.CellOf((ax + bx) * 0.5f, (az + bz) * 0.5f); if (c < 0) return;
            (waiting[c] ??= new List<Stroke>(4)).Add(new Stroke { Ax = ax, Az = az, Bx = bx, Bz = bz, Wide = wide, Dark = dark });
        }
        Vector2 Wobble(float x, float z, float by, uint n = 0) => new Vector2(x + by * Noise.Smooth(seed + 20u + n, x / 5f, z / 5f), z + by * Noise.Smooth(seed + 21u + n, x / 5f, z / 5f));
        void Line(float ax, float az, float bx, float bz, float wide, float dark, float by, uint n = 0) { var a = Wobble(ax, az, by, n); var b = Wobble(bx, bz, by, n); Add(a.x, a.y, b.x, b.y, wide, dark); }

        void Draw(in Stroke s) => Draw(s.Ax, s.Az, s.Bx, s.Bz, s.Wide, s.Dark);
        void Draw(float ax, float az, float bx, float bz, float wide, float dark)
        {
            ax = (ax + IslandChart.Half) * PerMetre; az = (az + IslandChart.Half) * PerMetre; bx = (bx + IslandChart.Half) * PerMetre; bz = (bz + IslandChart.Half) * PerMetre; float w = wide * PerMetre * 0.5f, dust = w * 3.2f + 1.5f;
            int x0 = Mathf.Max(0, (int)(Mathf.Min(ax, bx) - dust)), x1 = Mathf.Min(Px - 1, (int)(Mathf.Max(ax, bx) + dust + 1f)), z0 = Mathf.Max(0, (int)(Mathf.Min(az, bz) - dust)), z1 = Mathf.Min(Px - 1, (int)(Mathf.Max(az, bz) + dust + 1f)); float ex = bx - ax, ez = bz - az, l = ex * ex + ez * ez + 1e-4f;
            for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++)
                {
                    float px = x + 0.5f - ax, pz = z + 0.5f - az, t = Mathf.Clamp01((px * ex + pz * ez) / l), dx = px - ex * t, dz = pz - ez * t, d = Mathf.Sqrt(dx * dx + dz * dz); if (d > dust) continue;
                    // It catches on the threads, and leaves dust beside the line.
                    float g = Grain(seed + 5u, x, z), tooth = 0.52f + 0.4f * g + 0.3f * Noise.Smooth(seed + 6u, x / 2.6f, z / 2.6f) + 0.22f * Noise.Smooth(seed + 7u, x / 16f, z / 16f), k = Mathf.Clamp01(w + 0.75f * g - d) * tooth, soft = 1f - d / dust; k = Mathf.Max(k, 0.2f * soft * soft * (0.4f + g)) * dark;
                    int n = z * Px + x; int v = Mathf.Clamp((int)(k * 255f), 0, 255); if (v <= ink[n]) continue; ink[n] = (byte)v; Colour(n);
                }
        }

        /// A mark stands there already.
        bool Covered(float x, float z)
        {
            if (raftX != IslandChart.NoRaft && Chart2.Dist(raftAt, new Vector2(x, z)) < 4.2f) return true;
            for (int i = 0; i < eye.Places.Count; i++) if ((found >> i & 1) != 0 && Chart2.Dist(new Vector2(eye.Places[i].At.x, eye.Places[i].At.z), new Vector2(x, z)) < 4.6f) return true; return false;
        }

        void Rub(Vector2 at, float r)
        {
            int cx = (int)((at.x + IslandChart.Half) * PerMetre), cz = (int)((at.y + IslandChart.Half) * PerMetre), n = (int)(r * PerMetre);
            for (int z = Mathf.Max(0, cz - n); z <= Mathf.Min(Px - 1, cz + n); z++) for (int x = Mathf.Max(0, cx - n); x <= Mathf.Min(Px - 1, cx + n); x++) if ((x - cx) * (x - cx) + (z - cz) * (z - cz) < n * n) { int i = z * Px + x; ink[i] = (byte)Mathf.Min(ink[i], 22); Colour(i); }
            for (int c = 0; c < drawn.Length; c++) if (drawn[c] && Chart2.Dist(IslandChart.Middle(c), at) < r + 8f) drawn[c] = false; // the coast beneath it is drawn again
            for (int i = 0; i < eye.Places.Count; i++) if (Chart2.Dist(new Vector2(eye.Places[i].At.x, eye.Places[i].At.z), at) < r + 5f) found &= (byte)~(1 << i);
            changed = true;
        }

        // ------------------------------------------------------------ what there is to draw

        /// Where the land meets the sea, bold, with a second lighter go at it here and there; and the water's edge echoed further out.
        void Coast()
        {
            Contour(0.05f, 1.2f, 1f, 0.7f, 0u, 1f); Contour(0.05f, 0.5f, 0.55f, 1.1f, 40u, 0.45f); Contour(-0.42f, 0.38f, 0.42f, 0.9f, 60u, 0.72f); Contour(-0.95f, 0.32f, 0.28f, 1.1f, 80u, 0.5f);
        }

        void Contour(float level, float wide, float dark, float by, uint n, float share)
        {
            const int F = ChartEye.Fine; var p = new Vector2[4];
            for (int k = 0; k + 1 < F; k++) for (int i = 0; i + 1 < F; i++)
                {
                    float a = eye.At(i, k) - level, b = eye.At(i + 1, k) - level, c = eye.At(i + 1, k + 1) - level, d = eye.At(i, k + 1) - level; if (a > 0f == b > 0f && b > 0f == c > 0f && c > 0f == d > 0f) continue;
                    float x = ChartEye.X(i), z = ChartEye.X(k); if (share < 1f && Noise.Smooth(seed + n, x / 13f, z / 13f) * 0.5f + 0.5f > share) continue; int m = 0; const float S = ChartEye.Step;
                    if (a > 0f != b > 0f) p[m++] = new Vector2(x + S * a / (a - b), z); if (b > 0f != c > 0f) p[m++] = new Vector2(x + S, z + S * b / (b - c));
                    if (c > 0f != d > 0f) p[m++] = new Vector2(x + S * d / (d - c), z + S); if (d > 0f != a > 0f) p[m++] = new Vector2(x, z + S * a / (a - d));
                    float w = wide * (1f + 0.3f * Noise.Smooth(seed + n + 9u, x / 7f, z / 7f));
                    for (int q = 0; q + 1 < m; q += 2) Line(p[q].x, p[q].y, p[q + 1].x, p[q + 1].y, w, dark, by, n);
                }
        }

        /// Strokes down every steep place, longer and darker the steeper it is. The tops stay bare, and so stand out.
        void Hills()
        {
            const float apart = 2.7f; int m = (int)(IslandChart.Half * 2f / apart);
            for (int k = 0; k < m; k++) for (int i = 0; i < m; i++)
                {
                    uint h = Hash.Of(seed + 30u, i, k); float x = (i + 0.15f + 0.7f * Hash.Unit(h)) * apart - IslandChart.Half, z = (k + 0.15f + 0.7f * Hash.Unit(Hash.Mix(h, 1u))) * apart - IslandChart.Half, y = eye.Height(x, z); if (y < 1.3f) continue;
                    float gx = (eye.Height(x + 1.6f, z) - eye.Height(x - 1.6f, z)) / 3.2f, gz = (eye.Height(x, z + 1.6f) - eye.Height(x, z - 1.6f)) / 3.2f, g = Mathf.Sqrt(gx * gx + gz * gz); if (g < 0.3f) continue;
                    float s = Mathf.Min(g, 1.5f), l = (1.3f + 1.7f * s) * (0.8f + 0.4f * Hash.Unit(Hash.Mix(h, 2u))), dx = -gx / g, dz = -gz / g, bend = 0.35f * (Hash.Unit(Hash.Mix(h, 3u)) - 0.5f), mx = x + dx * l * 0.5f - dz * bend * l, mz = z + dz * l * 0.5f + dx * bend * l, dark = Mathf.Min(0.85f, 0.32f + 0.4f * s);
                    int c = IslandChart.CellOf(x, z); if (c < 0) continue; Add(x, z, mx, mz, 0.42f + 0.22f * s, dark); Add(mx, mz, x + dx * l, z + dz * l, 0.3f + 0.1f * s, dark * 0.8f);
                }
        }

        void Ways()
        {
            foreach (var way in shape.Paths)
            {
                if (ReferenceEquals(way, shape.Stream)) continue; float gone = 0f; const float dash = 1.7f, gap = 1.25f;
                for (int i = 0; i + 1 < way.P.Length; i++)
                {
                    Vector3 a = way.P[i], b = way.P[i + 1]; float dx = b.x - a.x, dz = b.z - a.z, l = Mathf.Sqrt(dx * dx + dz * dz); if (l < 0.01f) continue; dx /= l; dz /= l;
                    for (float t = 0f; t < l;)
                    {
                        float r = gone % (dash + gap), go = Mathf.Min(l - t, r < dash ? dash - r : dash + gap - r) + 1e-3f; float x = a.x + dx * t, z = a.z + dz * t;
                        if (r < dash && go > 0.2f && eye.Height(x, z) > 0.35f) Line(x, z, x + dx * go, z + dz * go, 0.5f, 0.62f, 0.5f, 100u); t += go; gone += go;
                    }
                }
            }
        }

        /// Two thin lines, close together at the spring and further apart at the sea.
        void Creek()
        {
            if (shape.Stream == null) return; var p = shape.Stream.P;
            for (int i = 0; i + 1 < p.Length; i++)
            {
                Vector3 a = p[i], b = p[i + 1]; if (a.y < -0.25f) return; float dx = b.x - a.x, dz = b.z - a.z, l = Mathf.Sqrt(dx * dx + dz * dz); if (l < 0.01f) continue; dx /= l; dz /= l; float w = 0.5f + 0.6f * i / p.Length;
                for (float t = 0f; t < l; t += 1.5f) { float e = Mathf.Min(l, t + 1.55f); for (int k = -1; k <= 1; k += 2) Line(a.x + dx * t - dz * w * k, a.z + dz * t + dx * w * k, a.x + dx * e - dz * w * k, a.z + dz * e + dx * w * k, 0.42f, 0.8f, 0.7f, 120u); }
            }
        }

        // ------------------------------------------------------------ marks

        /// Points in metres round the place, a stroke between each two. NaN lifts the hand.
        void Pen(Vector2 at, float wide, params float[] p)
        {
            for (int i = 0; i + 3 < p.Length; i += 2) if (!float.IsNaN(p[i]) && !float.IsNaN(p[i + 2])) { float j = 0.16f; uint h = Hash.Mix(seed, (uint)(i + p.Length * 31)); Draw(at.x + Big * p[i] + j * (Hash.Unit(h) - 0.5f), at.y + Big * p[i + 1], at.x + Big * p[i + 2], at.y + Big * p[i + 3] + j * (Hash.Unit(h + 1u) - 0.5f), wide * 1.25f, 1f); }
        }
        /// Room for the mark among the strokes round it.
        void Bare(Vector2 at, float r)
        {
            int cx = (int)((at.x + IslandChart.Half) * PerMetre), cz = (int)((at.y + IslandChart.Half) * PerMetre), n = (int)(r * PerMetre);
            for (int z = Mathf.Max(0, cz - n); z <= Mathf.Min(Px - 1, cz + n); z++) for (int x = Mathf.Max(0, cx - n); x <= Mathf.Min(Px - 1, cx + n); x++) { float d = Mathf.Sqrt((x - cx) * (x - cx) + (z - cz) * (z - cz)) / n; if (d >= 1f) continue; int i = z * Px + x; ink[i] = (byte)Mathf.Min(ink[i], (int)(255f * Mathf.Max(0f, d - 0.72f) * 3.5f)); Colour(i); }
        }
        const float U = float.NaN, Big = 1.35f;

        void Sign(ChartPlace p)
        {
            var at = new Vector2(p.At.x, p.At.z); Bare(at, p.Kind == ChartMark.Wreck ? 7.4f : 6f);
            switch (p.Kind)
            {
                case ChartMark.Spring: // a drop over two ripples
                    Pen(at, 0.8f, 0f, 3.4f, -0.75f, 2.0f, -1.25f, 0.95f, -1.1f, 0.0f, -0.45f, -0.55f, 0.45f, -0.55f, 1.1f, 0.0f, 1.25f, 0.95f, 0.75f, 2.0f, 0f, 3.4f);
                    Pen(at, 0.72f, -2.6f, -1.5f, -1.7f, -1.15f, -0.8f, -1.6f, 0.1f, -1.15f, 1f, -1.6f, 1.9f, -1.15f, 2.7f, -1.5f, U, U, -1.6f, -2.6f, -0.8f, -2.25f, 0f, -2.7f, 0.8f, -2.25f, 1.6f, -2.6f); break;
                case ChartMark.Hut: Pen(at, 0.68f, -2.3f, -2f, -2.3f, 0.5f, U, U, 2.3f, -2f, 2.3f, 0.5f, U, U, -2.4f, -2f, 2.4f, -2f, U, U, -3.1f, 0.2f, 0f, 2.7f, 3.1f, 0.2f, U, U, -0.6f, -2f, -0.6f, -0.4f, 0.6f, -0.4f, 0.6f, -2f); break;
                case ChartMark.Camp: Pen(at, 0.68f, -2.9f, -2f, 0.3f, 2.9f, U, U, 2.9f, -2f, -0.3f, 2.9f, U, U, -2.9f, -2f, 2.9f, -2f, U, U, 0f, 2.1f, -0.7f, -2f, U, U, 0f, 2.1f, 0.7f, -2f); break;
                case ChartMark.Wreck: Pen(at, 0.72f, -4f, 1.1f, -3.2f, -0.9f, -1.5f, -1.8f, 1.3f, -1.8f, 3.1f, -0.8f, 4.1f, 1.5f, U, U, -2.6f, -1.2f, -3f, 1.7f, U, U, -1.1f, -1.8f, -1.3f, 1.9f, U, U, 0.5f, -1.8f, 0.5f, 1.4f, U, U, 2f, -1.5f, 2.3f, 2.1f); break;
            }
        }

        void RaftSign(Vector2 at) { Bare(at, 5.4f); Pen(at, 0.68f, -2.7f, -1.7f, 2.7f, -1.7f, U, U, -2.5f, -0.9f, 2.5f, -0.9f, U, U, -2.6f, -1.8f, -2.5f, -0.8f, U, U, 2.6f, -1.8f, 2.5f, -0.8f, U, U, -0.2f, -0.9f, -0.2f, 2.9f, U, U, -0.2f, 2.8f, 2.1f, 0.3f, -0.2f, 0.2f); }
    }
}
