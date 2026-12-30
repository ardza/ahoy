using System.Collections.Generic;
using UnityEngine;

namespace Ahoy.AtSea
{
    /// <summary>
    /// The rock inside the cave as a mesh, and the hillside round its mouths with the ways in cut out of it. Plain sums, so another core can do
    /// them. The hillside there is cut finer than the rest of the ground but meets it at the edge, point for point.
    /// </summary>
    public static class CaveMesh
    {
        const float Step = 0.27f; const int Fine = 4;
        // The two lap over each other by so much, or light would show between them. More, and a rim hangs into the way in that feet catch on.
        const float Lap = 0.03f;

        /// The rock, then the hillside at each mouth, then the slabs about each.
        public static List<MeshData> Build(IslandShape s, float[] heights, int side, float cell)
        {
            var c = s.Under; var hill = new Hill[2]; for (int i = 0; i < 2; i++) hill[i] = new Hill(s, c, i, heights, side, cell);
            return new List<MeshData> { Rock(s, c, hill, cell * (side - 1)), hill[0].Cut(s, c, cell * (side - 1)), hill[1].Cut(s, c, cell * (side - 1)), Crags(s, c, 0, cell * (side - 1)), Crags(s, c, 1, cell * (side - 1)) };
        }

        /// Whether the square of ground with its middle here is left to this.
        public static bool Patched(CavePlan c, float x, float z) => In(c, 0, x, z) || In(c, 1, x, z);
        static bool In(CavePlan c, int n, float x, float z) { var m = c.Mouths[n]; float along = (x - m.At.x) * m.Out.x + (z - m.At.z) * m.Out.z, across = (x - m.At.x) * m.Out.z - (z - m.At.z) * m.Out.x; return along > -5f && along < 6f && Mathf.Abs(across) < 3.8f; }

        struct Point { public Vector3 P, N; public Color C; public Vector4 M; public Vector2 D; public float G; }
        static Point Between(in Point a, in Point b, System.Func<Vector3, float> g)
        {
            // Where exactly: the edge is long beside the curves it cuts.
            float lo = 0f, hi = 1f, gl = a.G, gh = b.G, t = gl / (gl - gh); for (int i = 0; i < 3; i++) { float v = g(a.P + (b.P - a.P) * t); if (v > 0f) { lo = t; gl = v; } else { hi = t; gh = v; } t = lo + (hi - lo) * Mathf.Clamp(gl / (gl - gh + 1e-9f), 0.02f, 0.98f); } var c = a.C; c.r += (b.C.r - c.r) * t; c.g += (b.C.g - c.g) * t; c.b += (b.C.b - c.b) * t; c.a += (b.C.a - c.a) * t;
            return new Point { P = a.P + (b.P - a.P) * t, N = (a.N + (b.N - a.N) * t).normalized, C = c, M = new Vector4(a.M.x + (b.M.x - a.M.x) * t, a.M.y + (b.M.y - a.M.y) * t, a.M.z + (b.M.z - a.M.z) * t, a.M.w + (b.M.w - a.M.w) * t), D = a.D + (b.D - a.D) * t };
        }

        sealed class Builder
        {
            readonly List<Point> v = new List<Point>(); readonly List<int> t = new List<int>(); readonly Dictionary<int, int> had = new Dictionary<int, int>(); readonly int[] ids = new int[4]; readonly System.Func<Vector3, float> g;
            /// g: the measure that is cut at 0, anywhere.
            public Builder(System.Func<Vector3, float> g) { this.g = g; }
            /// The part of a triangle where G is above 0. Keys: which points these are, so that they are shared.
            public void Tri(in Point a, in Point b, in Point c, int ka, int kb, int kc)
            {
                if (a.G <= 0f && b.G <= 0f && c.G <= 0f) return;
                int n = 0; Side(a, b, ka); Side(b, c, kb); Side(c, a, kc);
                for (int i = 2; i < n; i++) { t.Add(ids[0]); t.Add(ids[i - 1]); t.Add(ids[i]); }
                void Side(in Point p, in Point q, int k)
                {
                    if (p.G > 0f) { if (!had.TryGetValue(k, out int id)) { id = v.Count; had[k] = id; v.Add(p); } ids[n++] = id; }
                    if (p.G > 0f != q.G > 0f) { ids[n++] = v.Count; v.Add(p.G > 0f ? Between(p, q, g) : Between(q, p, g)); }
                }
            }
            public MeshData Done(float wide)
            {
                var o = new MeshData { V = new Vector3[v.Count], N = new Vector3[v.Count], C = new Color[v.Count], Mask = new Vector4[v.Count], Uv = new Vector2[v.Count], Deep = new Vector2[v.Count], T = t.ToArray() };
                for (int i = 0; i < v.Count; i++) { var p = v[i]; o.V[i] = p.P; o.N[i] = p.N; o.C[i] = p.C; o.Mask[i] = p.M; o.Deep[i] = p.D; o.Uv[i] = new Vector2(p.P.x / wide + 0.5f, p.P.z / wide + 0.5f); }
                return o;
            }
        }

        // ------------------------------------------------------------ the hillside

        /// The ground round one mouth, Fine times as fine as the rest.
        sealed class Hill
        {
            readonly float[] h; readonly int wide, deep; readonly float x0, z0, step; readonly bool[] mine;
            public Hill(IslandShape s, CavePlan c, int mouth, float[] heights, int side, float cell)
            {
                int ax = side, bx = -1, az = side, bz = -1; float At(int i) => (i - (side - 1) * 0.5f) * cell;
                for (int z = 0; z + 1 < side; z++) for (int x = 0; x + 1 < side; x++) if (In(c, mouth, At(x) + cell * 0.5f, At(z) + cell * 0.5f)) { ax = Mathf.Min(ax, x); bx = Mathf.Max(bx, x + 1); az = Mathf.Min(az, z); bz = Mathf.Max(bz, z + 1); }
                wide = (bx - ax) * Fine + 1; deep = (bz - az) * Fine + 1; x0 = At(ax); z0 = At(az); step = cell / Fine; h = new float[wide * deep]; mine = new bool[(bx - ax) * (bz - az)];
                for (int z = az; z < bz; z++) for (int x = ax; x < bx; x++) mine[(z - az) * (bx - ax) + x - ax] = In(c, mouth, At(x) + cell * 0.5f, At(z) + cell * 0.5f);
                for (int z = 0; z < deep; z++)
                    for (int x = 0; x < wide; x++)
                    {
                        // At the edge as the coarse ground has it, further in as it is.
                        int cx = Mathf.Min(x / Fine, bx - ax - 1), cz = Mathf.Min(z / Fine, bz - az - 1), i = (cz + az) * side + cx + ax; float u = x / (float)Fine - cx, w = z / (float)Fine - cz;
                        float plain = Mathf.Lerp(Mathf.Lerp(heights[i], heights[i + 1], u), Mathf.Lerp(heights[i + side], heights[i + side + 1], u), w);
                        float edge = Mathf.Min(Mathf.Min(x, wide - 1 - x), Mathf.Min(z, deep - 1 - z)) / (float)Fine;
                        h[z * wide + x] = edge <= 0f ? plain : Mathf.Lerp(plain, s.Height(x0 + x * step, z0 + z * step), Chart2.Smooth01(edge));
                    }
            }

            /// The height of this mesh here, or false where it isn't.
            public bool Top(float x, float z, out float y)
            {
                float u = (x - x0) / step, w = (z - z0) / step; int i = Mathf.FloorToInt(u), k = Mathf.FloorToInt(w); y = 0f; if (i < 0 || k < 0 || i >= wide - 1 || k >= deep - 1) return false;
                u -= i; w -= k; float a = h[k * wide + i], b = h[k * wide + i + 1], d = h[(k + 1) * wide + i], e = h[(k + 1) * wide + i + 1];
                y = u > w ? a + (b - a) * u + (e - b) * w : a + (d - a) * w + (e - d) * u; return true; // split from a to e
            }

            /// 1 on the level ground in a way in, 0 on the hillside beside and above it.
            static float Sill(CavePlan c, Vector3 at) => (1f - Chart2.Smooth01((at.y - c.Floor(at.x, at.z) - 0.1f) / 0.25f)) * (1f - Chart2.Smooth01((c.Rock(at + Vector3.up * 0.8f) + 0.3f) / 0.4f));

            public MeshData Cut(IslandShape s, CavePlan c, float all)
            {
                var o = new Builder(at => c.Rock(at) + Lap); var p = new Point[h.Length];
                for (int z = 0; z < deep; z++)
                    for (int x = 0; x < wide; x++)
                    {
                        float px = x0 + x * step, pz = z0 + z * step, y = h[z * wide + x], e = step * Fine; var n = new Vector3(s.Height(px - e, pz) - s.Height(px + e, pz), 2f * e, s.Height(px, pz - e) - s.Height(px, pz + e)).normalized;
                        var at = new Vector3(px, y, pz); var tone = s.Paint(px, pz, y, n.y, out var m);
                        // On the sill it is the floor that goes on out, not the foot of the cliff.
                        float sill = Sill(c, at); if (sill > 0f) { n = (n + (Vector3.up - n) * sill).normalized; var inside = CaveMesh.Paint(s, c, at, Vector3.up, out var own); tone = Mix(tone, inside, sill); m = new Vector4(m.x + (own.x - m.x) * sill, m.y + (own.y - m.y) * sill, m.z + (own.z - m.z) * sill, m.w + (own.w - m.w) * sill); }
                        p[z * wide + x] = new Point { P = at, N = n, C = tone, M = m, G = c.Rock(at) + Lap };
                    }
                for (int z = 0; z + 1 < deep; z++) for (int x = 0; x + 1 < wide; x++)
                    {
                        if (!mine[z / Fine * ((wide - 1) / Fine) + x / Fine]) continue; int a = z * wide + x, b = a + 1, d = a + wide, e = d + 1;
                        o.Tri(p[a], p[d], p[e], a, d, e); o.Tri(p[a], p[e], p[b], a, e, b);
                    }
                return o.Done(all);
            }
        }

        // ------------------------------------------------------------ the rock

        static MeshData Rock(IslandShape s, CavePlan c, Hill[] hill, float all)
        {
            int nx = Mathf.CeilToInt((c.High.x - c.Low.x) / Step) + 1, ny = Mathf.CeilToInt((c.High.y - c.Low.y) / Step) + 1, nz = Mathf.CeilToInt((c.High.z - c.Low.z) / Step) + 1;
            var f = new float[nx * ny * nz]; Vector3 At(int x, int y, int z) => new Vector3(c.Low.x + x * Step, c.Low.y + y * Step, c.Low.z + z * Step);
            for (int z = 0; z < nz; z++) for (int x = 0; x < nx; x++)
                {
                    bool near = c.Near(c.Low.x + x * Step, c.Low.z + z * Step);
                    for (int y = 0; y < ny; y++) { int i = (z * nx + x) * ny + y; f[i] = near ? c.Rock(At(x, y, z)) : 9f; if (f[i] == 0f) f[i] = 1e-4f; }
                }
            Net(f, nx, ny, nz, c.Low, Step, c.Rock, true, out var v, out var tri, out var nrm);
            var p = new Point[v.Count];
            for (int i = 0; i < p.Length; i++)
            {
                var at = v[i]; var n = nrm[i].normalized; 
                p[i] = new Point { P = at, N = n, C = Paint(s, c, at, n, out var m), M = m, D = new Vector2(c.Deep(at + n * 0.4f), Wet(c, at)), G = Under(at) };
            }
            var o = new Builder(Under); for (int i = 0; i < tri.Count; i += 3) o.Tri(p[tri[i]], p[tri[i + 1]], p[tri[i + 2]], tri[i], tri[i + 1], tri[i + 2]);
            return o.Done(all);
            float Under(Vector3 at) => hill[0].Top(at.x, at.z, out float top) || hill[1].Top(at.x, at.z, out top) ? top - at.y + Lap + 0.1f * Mathf.Clamp01((at.y - c.Floor(at.x, at.z) - 0.4f) / 0.4f) : 1f; // stands out a little above the feet: a ragged rim, and no chink where its corners are blunt
        }

        // ------------------------------------------------------------ the slabs

        const float Grain = 0.24f;
        static MeshData Crags(IslandShape s, CavePlan c, int mouth, float all)
        {
            Vector3 lo = c.CragLow[mouth], hi = c.CragHigh[mouth]; int nx = Mathf.CeilToInt((hi.x - lo.x) / Grain) + 1, ny = Mathf.CeilToInt((hi.y - lo.y) / Grain) + 1, nz = Mathf.CeilToInt((hi.z - lo.z) / Grain) + 1; var f = new float[nx * ny * nz];
            float G(Vector3 at) => c.Crag(mouth, at);
            for (int z = 0; z < nz; z++) for (int x = 0; x < nx; x++) for (int y = 0; y < ny; y++) { float d = G(new Vector3(lo.x + x * Grain, lo.y + y * Grain, lo.z + z * Grain)); f[(z * nx + x) * ny + y] = d == 0f ? 1e-4f : d; }
            Net(f, nx, ny, nz, lo, Grain, G, false, out var v, out var tri, out var nrm);
            var p = new Point[v.Count]; var deep = new bool[v.Count];
            for (int i = 0; i < p.Length; i++)
            {
                var at = v[i]; var n = nrm[i].sqrMagnitude < 1e-10f ? Vector3.up : nrm[i].normalized; deep[i] = at.y < s.Height(at.x, at.z) - 0.35f; var tone = s.Paint(at.x, at.z, at.y, Mathf.Clamp(n.y, 0f, mouth == 0 ? 1f : 0.45f), out var m); // the sea keeps the cove's bare
                tone = Mix(tone, new Color(1f, 0.97f, 0.9f), 0.16f * m.z); // upright faces get less of the sky than the slope beside them
                p[i] = new Point { P = at, N = n, C = tone, M = m, G = 1f };
            }
            // What is sunk in the hill is left out.
            var o = new Builder(at => 1f); for (int i = 0; i < tri.Count; i += 3) if (!deep[tri[i]] || !deep[tri[i + 1]] || !deep[tri[i + 2]]) o.Tri(p[tri[i]], p[tri[i + 1]], p[tri[i + 2]], tri[i], tri[i + 1], tri[i + 2]);
            return o.Done(all);
        }

        // ------------------------------------------------------------ from a field to a surface

        /// The surface where g0 is 0, by its values f in a lattice. hollow: the side below 0 is the air, otherwise the stone.
        static void Net(float[] f, int nx, int ny, int nz, Vector3 low, float Step, System.Func<Vector3, float> g0, bool hollow, out List<Vector3> v, out List<int> tri, out Vector3[] nrm)
        {
            Vector3 At(int x, int y, int z) => new Vector3(low.x + x * Step, low.y + y * Step, low.z + z * Step);
            // One point in every little box the surface passes through, in the middle of where it crosses the box's edges.
            var id = new int[f.Length]; v = new List<Vector3>(); int Q(int x, int y, int z) => (z * nx + x) * ny + y;
            for (int z = 0; z + 1 < nz; z++) for (int x = 0; x + 1 < nx; x++) for (int y = 0; y + 1 < ny; y++)
                    {
                        int q = Q(x, y, z); id[q] = -1; var sum = Vector3.zero; int n = 0;
                        for (int k = 0; k < 8; k++)
                        {
                            int ax = k & 1, ay = k >> 1 & 1, az = k >> 2; float a = f[Q(x + ax, y + ay, z + az)];
                            for (int d = 0; d < 3; d++) { if ((k >> d & 1) != 0) continue; float b = f[Q(x + (d == 0 ? 1 : ax), y + (d == 1 ? 1 : ay), z + (d == 2 ? 1 : az))]; if (a < 0f == b < 0f) continue; float t = a / (a - b); sum += new Vector3(ax + (d == 0 ? t : 0f), ay + (d == 1 ? t : 0f), az + (d == 2 ? t : 0f)); n++; }
                        }
                        if (n == 0) continue; id[q] = v.Count; v.Add(At(x, y, z) + sum * (Step / n));
                    }
            // The middle of a box is a little off the surface where that bends: onto it, but never out of the box's reach.
            for (int i = 0; i < v.Count; i++)
            {
                var from = v[i]; var at = from; const float e = 0.03f;
                for (int k = 0; k < 2; k++) { float r = g0(at); var g = new Vector3(g0(at + new Vector3(e, 0f, 0f)) - r, g0(at + new Vector3(0f, e, 0f)) - r, g0(at + new Vector3(0f, 0f, e)) - r) * (1f / e); float l = g.sqrMagnitude; if (l < 0.05f) break; at -= g * (r / l); }
                var off = at - from; float far = off.magnitude; v[i] = far > Step * 0.4f ? from + off * (Step * 0.4f / far) : at;
            }
            var t0 = new List<int>(); var v0 = v;
            for (int z = 1; z + 1 < nz; z++) for (int x = 1; x + 1 < nx; x++) for (int y = 1; y + 1 < ny; y++)
                    {
                        bool a = f[Q(x, y, z)] < 0f;
                        if (a != f[Q(x + 1, y, z)] < 0f) Quad(Q(x, y - 1, z - 1), Q(x, y, z - 1), Q(x, y, z), Q(x, y - 1, z), a);
                        if (a != f[Q(x, y + 1, z)] < 0f) Quad(Q(x - 1, y, z - 1), Q(x - 1, y, z), Q(x, y, z), Q(x, y, z - 1), a);
                        if (a != f[Q(x, y, z + 1)] < 0f) Quad(Q(x - 1, y - 1, z), Q(x, y - 1, z), Q(x, y, z), Q(x - 1, y, z), a);
                    }
            // air: the side towards the smaller x, y or z is air, so that is where it faces.
            void Quad(int a, int b, int d, int e, bool air) { a = id[a]; b = id[b]; d = id[d]; e = id[e]; if (!air) { int t = b; b = e; e = t; } if ((v0[a] - v0[d]).sqrMagnitude < (v0[b] - v0[e]).sqrMagnitude) { T(a, b, d); T(a, d, e); } else { T(b, d, e); T(b, e, a); } }
            void T(int a, int b, int d) { t0.Add(a); t0.Add(hollow ? d : b); t0.Add(hollow ? b : d); }
            tri = t0; nrm = new Vector3[v.Count]; for (int i = 0; i < tri.Count; i += 3) { Vector3 a = v[tri[i]], g = Vector3.Cross(v[tri[i + 1]] - a, v[tri[i + 2]] - a); for (int k = 0; k < 3; k++) nrm[tri[i + k]] += g; }
        }

        static float Wet(CavePlan c, Vector3 p) { float x = p.x - c.Pool.x, z = p.z - c.Pool.z; return (1f - Chart2.Smooth01((p.y - 0.1f) / 0.7f)) * (1f - Chart2.Smooth01((Mathf.Sqrt(x * x + z * z) - c.PoolR) / 4f)); }

        /// Sand by the pool and at the cove end, trodden earth between, bare rock for the rest.
        static Color Paint(IslandShape s, CavePlan c, Vector3 p, Vector3 n, out Vector4 mask)
        {
            float a = Noise.Smooth(s.Seed + 51u, p.x / 2.3f, (p.z + p.y) / 2.3f), floor = Chart2.Smooth01((n.y - 0.72f - 0.06f * a) / 0.14f), x = p.x - c.Pool.x, z = p.z - c.Pool.z;
            float sand = Mathf.Max(1f - Chart2.Smooth01((Mathf.Sqrt(x * x + z * z) - 5f - a) / 2f), Chart2.Smooth01((p.z - 23f - 2f * a) / 3f)), loose = floor * Mathf.Clamp01(0.75f + 0.5f * a);
            var rock = Mix(IslandShape.RockLow, IslandShape.RockHigh, 0.3f + 0.3f * Mathf.Sin(p.y * 2.1f + 0.8f * a) + 0.2f * a); var under = Mix(IslandShape.PathTone, Mix(IslandShape.WetSand, IslandShape.DrySand, (p.y - 0.2f) / 0.8f), sand);
            mask = new Vector4(loose * sand, 0f, 1f - loose, loose * (1f - sand)); return Mix(rock, under, loose);
        }
        static Color Mix(Color a, Color b, float t) { t = Mathf.Clamp01(t); return new Color(a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t, 1f); }
    }
}
