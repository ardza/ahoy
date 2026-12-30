using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Ahoy.AtSea;
using UnityEngine;

/// The cave of the bigger island: rock over it everywhere, no hole in it, a way through for somebody on foot, and mouths nobody sees from the beach.
static class CaveTests
{
    static int checks, wrong; static readonly Dictionary<string, int> bad = new();
    static bool Is(bool ok, string what, string at) { checks++; if (ok) return true; wrong++; bad.TryGetValue(what, out int n); bad[what] = n + 1; if (n < 4) Console.WriteLine($"  WRONG {what}: {at}"); return false; }
    static float Mid(List<float> l, float q = 0.5f) { l.Sort(); return l.Count == 0 ? -1 : l[Math.Min(l.Count - 1, (int)(l.Count * q))]; }
    /// Metres in from the nearer mouth.
    static float In(CavePlan c, Vector3 p) => c.Mouths.Min(m => (m.At.x - p.x) * m.Out.x + (m.At.z - p.z) * m.Out.z);

    public static bool Check(int seeds)
    {
        IslandShape.Caves = true; int have = 0, n = 0; List<float> cover = new(), tris = new(), ms = new(), gap = new(), through = new(), tight = new(), steep = new();
        for (int k = 0; have < seeds && k < seeds * 4; k++)
        {
            uint seed = (uint)(k * 977 + 3); var s = new IslandShape(IslandKind.Wild, seed); n++; var c = s.Under; if (c == null) continue; have++; string at = $"seed {seed}{(s.Mirror ? " mirrored" : "")}";
            // Rock overhead, everywhere but at the mouths.
            float least = 99; Vector3 thin = default;
            for (float z = c.Low.z; z < c.High.z; z += 0.5f) for (float x = c.Low.x; x < c.High.x; x += 0.5f)
                {
                    if (In(c, new Vector3(x, 0, z)) < 2.5f || !c.Near(x, z)) continue; float top = -9; for (float y = c.Low.y; y < c.High.y; y += 0.25f) if (c.Rock(new Vector3(x, y, z)) < 0) top = y;
                    if (top > -5) { float r = s.Height(x, z) - top; if (r < least) { least = r; thin = new Vector3(x * s.Side, top, z); } }
                }
            cover.Add(least); Is(least > 0.8f, "rock over it", $"{at}: {least:0.00} m at {thin}");
            // The mesh.
            var near = new IslandMesher(s); while (near.Step()) { } var w = Stopwatch.StartNew(); var made = CaveMesh.Build(s, near.Heights, near.Side, near.Cell); ms.Add((float)w.Elapsed.TotalMilliseconds); tris.Add(made.Sum(m => m.T.Length / 3));
            Mesh(s, c, near, made, at, gap); Walk(s, c, at, through, tight, steep);
            // From the landing, from the water before it, and from the middle of the meadow: is any of a mouth to be seen?
            var eyes = new[] { new Vector3(s.Landing.x, 1.7f, s.Landing.y + 2), new Vector3(s.Landing.x + 6, 1.7f, s.Landing.y + 3), new Vector3(s.MeadowAt.x, s.Height(s.MeadowAt.x, s.MeadowAt.y) + 1.7f, s.MeadowAt.y) };
            for (int i = 0; i < 2; i++) foreach (var eye in eyes)
                {
                    var m = c.Mouths[i]; bool clear = true; var to = m.At + Vector3.up * 1.6f + m.Out; for (float t = 0.02f; t < 0.98f && clear; t += 0.01f) { var p = eye + (to - eye) * t; if (s.Height(p.x, p.z) > p.y) clear = false; }
                    Is(!clear, "a mouth hidden from the landing side", $"{at}: mouth {i} from {eye}");
                }
            foreach (var p in s.Props) if (LegShore.Thick(p) > 0f && In(c, p.At) < 2f && c.Near(p.At.x, p.At.z) && c.Rock(p.At + Vector3.up) < 0.4f) Is(false, "nothing grows in the way", $"{at}: {p.Name} {p.At}");
        }
        Is(have > n * 0.55f && have < n * 0.85f || seeds < 20, "seven in ten have one", $"{have} of {n}");
        Console.WriteLine($"cave: {have} of {n} islands have one. Rock overhead at its thinnest: {Mid(cover, 0f):0.0} m (median {Mid(cover):0.0}); {Mid(tris):0} triangles, built in {Mid(ms):0} ms (most {Mid(ms, 1f):0}) on another core; edges at the mouths meet within {Mid(gap):0.000} m, 95 in 100 within {Mid(gap, .95f):0.000}, most {Mid(gap, 1f):0.00}");
        Console.WriteLine($"  on foot from mouth to mouth {Mid(through):0} m (most {Mid(through, 1f):0}), {Mid(through) / 5.5f:0} s; tightest place {Mid(tight, 0f):0.00} m to either side; steepest step on the way {Mid(steep, 1f):0} degrees");
        Console.WriteLine($"cave: {checks} checks, {wrong} wrong"); foreach (var b in bad) Console.WriteLine($"  {b.Value} x {b.Key}"); return wrong == 0;
    }

    static void Mesh(IslandShape s, CavePlan c, IslandMesher near, List<MeshData> made, string at, List<float> gap)
    {
        // Facing the air, and nothing sticks out of the hill.
        var r = made[0]; int away = 0, odd = 0, all = r.T.Length / 3;
        for (int i = 0; i < r.T.Length; i += 3)
        {
            Vector3 a = r.V[r.T[i]], b = r.V[r.T[i + 1]], d = r.V[r.T[i + 2]], mid = (a + b + d) / 3f, f = Vector3.Cross(b - a, d - a); if (f.magnitude < 1e-3f) continue; f = f.normalized;
            if (c.Rock(mid + f * 0.12f) > c.Rock(mid - f * 0.12f)) away++; if (mid.y > s.Height(mid.x, mid.z) + 0.5f) odd++;
        }
        Is(away < all * 0.01f, "it faces inwards", $"{at}: {away} of {all} don't"); Is(odd == 0, "none of it outside the hill", $"{at}: {odd}");
        foreach (var m in made) Is(m.V.All(v => float.IsFinite(v.x + v.y + v.z)) && m.N.All(v => v.magnitude > 0.5f), "whole numbers", at);
        // Open edges: of the rock only at the mouths, and there the hillside begins.
        var rock = Open(r); var hill = Open(made[1]).Concat(Open(made[2])).ToList(); var slopes = made.Skip(1).SelectMany(m => Enumerable.Range(0, m.T.Length / 3).Select(i => (m, i * 3))).ToList(); var tiles = new HashSet<(int, int)>(); foreach (var t in near.Tiles) foreach (var e in Open(t)) { tiles.Add(Key(e.a)); tiles.Add(Key(e.b)); }
        // No folds: two triangles side by side never turn their backs on each other.
        { var by = new Dictionary<(int, int), int>(); for (int i = 0; i < r.T.Length; i += 3) for (int k = 0; k < 3; k++) by[(r.T[i + k], r.T[i + (k + 1) % 3])] = i;
          Vector3 Face(int i) { var a = r.V[r.T[i]]; return Vector3.Cross(r.V[r.T[i + 1]] - a, r.V[r.T[i + 2]] - a); }
          foreach (var q in by) if (q.Key.Item1 < q.Key.Item2 && by.TryGetValue((q.Key.Item2, q.Key.Item1), out int o)) { var u = Face(q.Value); var w = Face(o); if (u.magnitude < 0.002f || w.magnitude < 0.002f) continue; float dot = Vector3.Dot(u.normalized, w.normalized); Is(dot > -0.17f, "no fold in the rock", $"{at}: {Math.Acos(Math.Clamp(dot, -1f, 1f)) * 57.3:0} degrees at {r.V[q.Key.Item1]}"); } }
        foreach (var e in rock)
        {
            var p = (e.a + e.b) * 0.5f; if (!Is(In(c, p) < 4.5f, "no hole in the rock", $"{at}: {p} {In(c, p):0.0} m in")) continue;
            float d = 9; foreach (var (h, i) in slopes) d = Math.Min(d, Away(p, h.V[h.T[i]], h.V[h.T[i + 1]], h.V[h.T[i + 2]])); gap.Add(d); Is(d < 0.17f, "the hillside meets the rock", $"{at}: {d:0.00} m apart at {p}");
        }
        // The outer edge of the finer ground lies on the edge of the rest.
        // A straight edge cuts a bent one short by a little. Whether that can be seen through is asked in tools/tests/cave.
        foreach (var e in hill)
        {
            var p = (e.a + e.b) * 0.5f; float d = 9; for (int i = 0; i < r.T.Length && d > 0.2f; i += 3) { var a = r.V[r.T[i]]; if (Mathf.Abs(a.x - p.x) < 1 && Mathf.Abs(a.z - p.z) < 1) d = Math.Min(d, Away(p, a, r.V[r.T[i + 1]], r.V[r.T[i + 2]])); } if (d < 0.2f) continue;
            float u = p.x / near.Cell + (near.Side - 1) * 0.5f, w = p.z / near.Cell + (near.Side - 1) * 0.5f; bool line = Mathf.Abs(u - MathF.Round(u)) < 0.01f || Mathf.Abs(w - MathF.Round(w)) < 0.01f; Is(line || tiles.Contains(Key(e.a)) || tiles.Contains(Key(e.b)), "the finer ground ends where the rest begins", $"{at}: {p}, {d:0.00} from the rock");
        }
        static (int, int) Key(Vector3 v) => (Mathf.RoundToInt(v.x * 50), Mathf.RoundToInt(v.z * 50));
    }
    static List<(Vector3 a, Vector3 b)> Open(MeshData m)
    {
        var id = new Dictionary<(int, int, int), int>(); var e = new Dictionary<(int, int), (int n, int a, int b)>();
        int[] same = m.V.Select(v => { var k = (Mathf.RoundToInt(v.x * 500), Mathf.RoundToInt(v.y * 500), Mathf.RoundToInt(v.z * 500)); if (!id.TryGetValue(k, out int i)) id[k] = i = id.Count; return i; }).ToArray();
        for (int i = 0; i < m.T.Length; i += 3) for (int k = 0; k < 3; k++) { int a = m.T[i + k], b = m.T[i + (k + 1) % 3], x = same[a], y = same[b]; if (x == y) continue; var q = x < y ? (x, y) : (y, x); e.TryGetValue(q, out var had); e[q] = (had.n + 1, a, b); }
        return e.Values.Where(v => v.n % 2 == 1).Select(v => (m.V[v.a], m.V[v.b])).ToList();
    }
    /// How far a point is from a triangle.
    static float Away(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
    {
        var n = Vector3.Cross(b - a, c - a); float l = n.magnitude; if (l > 1e-8f) { n = n / l; float h = Vector3.Dot(p - a, n); var q = p - n * h; if (Vector3.Dot(Vector3.Cross(b - a, q - a), n) >= 0 && Vector3.Dot(Vector3.Cross(c - b, q - b), n) >= 0 && Vector3.Dot(Vector3.Cross(a - c, q - c), n) >= 0) return Mathf.Abs(h); }
        return Math.Min(Far(p, a, b), Math.Min(Far(p, b, c), Far(p, c, a)));
    }
    static float Far(Vector3 p, Vector3 a, Vector3 b) { var e = b - a; float t = Mathf.Clamp01(Vector3.Dot(p - a, e) / (Vector3.Dot(e, e) + 1e-9f)); return (p - a - e * t).magnitude; }

    /// A quarter of a metre at a time, with room for the shoulders and the hat.
    static void Walk(IslandShape s, CavePlan c, string at, List<float> through, List<float> tight, List<float> steep)
    {
        const float G = 0.25f; int nx = (int)((c.High.x - c.Low.x) / G), nz = (int)((c.High.z - c.Low.z) / G); var y = new float[nx * nz];
        for (int z = 0; z < nz; z++) for (int x = 0; x < nx; x++)
            {
                float px = c.Low.x + x * G, pz = c.Low.z + z * G; y[z * nx + x] = float.NaN; if (!c.Near(px, pz)) continue; float outside = s.Height(px, pz), f = c.Floor(px, pz); bool under = f < outside; float g = under ? f : outside;
                if (c.Rock(new Vector3(px, g + 1f, pz)) < -0.4f && c.Rock(new Vector3(px, g + 1.75f, pz)) < -0.15f || !under && s.Slope(px, pz) < 32f) y[z * nx + x] = g;
            }
        int Cell(Vector3 p) => Mathf.Clamp(Mathf.RoundToInt((p.z - c.Low.z) / G), 0, nz - 1) * nx + Mathf.Clamp(Mathf.RoundToInt((p.x - c.Low.x) / G), 0, nx - 1);
        var far = new float[y.Length]; Array.Fill(far, 1e9f); var from = new int[y.Length]; var q = new PriorityQueue<int, float>(); int start = Cell(c.Mouths[0].At + c.Mouths[0].Out * 1.2f); far[start] = 0; from[start] = -1; q.Enqueue(start, 0);
        while (q.TryDequeue(out int i, out float d))
        {
            if (d > far[i]) continue; int cx = i % nx, cz = i / nx;
            for (int k = 0; k < 9; k++)
            {
                int x = cx + k % 3 - 1, z = cz + k / 3 - 1; if (k == 4 || x < 0 || z < 0 || x >= nx || z >= nz) continue; int j = z * nx + x; float l = k % 2 == 0 ? 1.414f * G : G;
                if (Mathf.Abs(y[j] - y[i]) < 0.7f * l + 0.02f && d + l < far[j]) { far[j] = d + l; from[j] = i; q.Enqueue(j, d + l); }
            }
        }
        int end = Cell(c.Mouths[1].At + c.Mouths[1].Out * 1.2f);
        if (Is(far[end] < 1e8f, "a way through", at))
        {
            float side = 9, up = 0; for (int i = end; from[i] >= 0; i = from[i]) up = Math.Max(up, MathF.Atan(Mathf.Abs(y[i] - y[from[i]]) / G) * Mathf.Rad2Deg);
            foreach (var p in c.Mid.Skip(4).Take(c.Mid.Count - 8)) side = Math.Min(side, -c.Rock(new Vector3(p.At.x, c.Floor(p.At.x, p.At.z) + 1.2f, p.At.z))); through.Add(far[end]); tight.Add(side); steep.Add(up);
        }
        Is(far[Cell(c.OnStrand)] < 1e8f, "a way to the strand", at); Is(far[Cell(c.InPocket)] < 1e8f, "a way into the pocket", at); Is(far[Cell(c.Pool)] < 1e8f, "a way into the pool and out", at); Is(c.OnStrand.y > 0.35f, "the strand is above the swell", $"{at}: {c.OnStrand.y:0.00}");
        // Outside: from the landing to both.
        var land = new WildTests.Land(s); for (int i = 0; i < 2; i++) { var m = c.Mouths[i]; int k = land.Near(new Vector2(m.At.x + m.Out.x * 2.6f, m.At.z + m.Out.z * 2.6f)); Is(k >= 0 && land.On[k], "a way to the mouth", $"{at}: mouth {i}"); }
        // What it says of a place: inside, outside, on top of the hill.
        foreach (var p in c.Mid.Concat(c.Side))
        {
            float roofed = In(c, p.At); var foot = new Vector3(p.At.x, c.Floor(p.At.x, p.At.z), p.At.z); if (roofed > 0.7f) Is(c.Holds(foot), "in it is in it", $"{at}: {foot} {roofed:0.0}"); if (roofed < -0.2f) Is(!c.Holds(foot), "before it isn't", $"{at}: {foot}");
            if (roofed > 4f) Is(!c.Holds(new Vector3(p.At.x, s.Height(p.At.x, p.At.z), p.At.z)), "on the hill isn't", $"{at}: {foot}");
        }
        float dark = c.Deep(c.InPocket + Vector3.up), mid = c.Deep(c.Crack - Vector3.up * 3f); Is(dark > 1.7f, "the pocket is dark", $"{at}: {dark:0.00}"); Is(mid > 0.5f && mid < 0.7f, "light under the crack", $"{at}: {mid:0.00}");
    }
}
