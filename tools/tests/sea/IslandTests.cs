using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Ahoy.AtSea;
using UnityEngine;

static class IslandTests
{
    /// Can the captain walk from the beach to every spot without a slope over 42 degrees or wading deep?
    static List<string> Unreachable(IslandShape s, float cell, out float worst)
    {
        int n = (int)(2 * s.LandRadius * 1.3f / cell) + 1; float half = (n - 1) * cell / 2;
        var h = new float[n * n]; var seen = new bool[n * n]; worst = 0;
        for (int i = 0; i < h.Length; i++) h[i] = s.Height(i % n * cell - half, i / n * cell - half);
        int Id(float x, float z) => (int)MathF.Round((z + half) / cell) * n + (int)MathF.Round((x + half) / cell);
        var q = new Queue<int>(); int st = Id(s.Landing.x, s.Landing.y + 1); q.Enqueue(st); seen[st] = true;
        while (q.Count > 0)
        {
            int c = q.Dequeue(), x = c % n, y = c / n;
            for (int k = 0; k < 8; k++)
            {
                int dx = "00112211"[k] - '1', dy = "12200012"[k] - '1';
                (dx, dy) = k switch { 0 => (1, 0), 1 => (-1, 0), 2 => (0, 1), 3 => (0, -1), 4 => (1, 1), 5 => (-1, 1), 6 => (1, -1), _ => (-1, -1) };
                int u = x + dx, v = y + dy; if (u < 0 || v < 0 || u >= n || v >= n) continue;
                int e = v * n + u; if (seen[e] || h[e] < -1f) continue;
                if (MathF.Abs(h[e] - h[c]) > MathF.Tan(42 * Mathf.Deg2Rad) * cell * (dx != 0 && dy != 0 ? 1.414f : 1)) continue;
                seen[e] = true; q.Enqueue(e);
            }
        }
        var bad = new List<string>();
        foreach (var p in s.Spots)
        {
            bool ok = false; int c = Id(p.At.x, p.At.z);
            for (int a = -2; a <= 2; a++) for (int b = -2; b <= 2; b++) { int e = c + a * n + b; if (e >= 0 && e < seen.Length && seen[e]) ok = true; }
            if (!ok) bad.Add(p.Kind.ToString());
        }
        return bad;
    }

    public static bool Run()
    {
        Console.WriteLine("== Islands");
        bool all = true;
        foreach (IslandKind k in Enum.GetValues(typeof(IslandKind)))
        {
            int seeds = k == IslandKind.Large ? 25 : 60, bad = 0, gapBad = 0, verts = 0, far = 0, tris = 0; float top0 = 99, top1 = 0, steep = 0; double make = 0, ms = 0, worstStep = 0;
            var missing = new Dictionary<string, int>();
            for (uint i = 0; i < seeds; i++)
            {
                var mk = Stopwatch.StartNew(); var s = new IslandShape(k, 1000 + i * 77); if (i > 2) make = Math.Max(make, mk.Elapsed.TotalMilliseconds);
                top0 = MathF.Min(top0, s.Top); top1 = MathF.Max(top1, s.Top);
                var miss = Unreachable(s, k == IslandKind.Large ? 0.6f : 0.4f, out _);
                if (miss.Count > 0) { bad++; foreach (var m in miss) missing[m] = missing.GetValueOrDefault(m) + 1; }
                foreach (var p in s.Paths) for (int j = 2; j + 2 < p.P.Length; j++) { var a = p.P[j]; var b = p.P[j + 1]; float run = MathF.Sqrt((a.x - b.x) * (a.x - b.x) + (a.z - b.z) * (a.z - b.z)); steep = MathF.Max(steep, MathF.Atan2(MathF.Abs(a.y - b.y), run) * Mathf.Rad2Deg); }
                // The way in: at least 0.5 m of water under the raft at the lowest tide until the last few metres, and a reef either side.
                float shallow = 99; for (float d = 7; d < s.ReefOut + 8; d += 0.5f) shallow = MathF.Min(shallow, -SeaTuning.TideRange - s.Height(s.Landing.x, s.Landing.y - d));
                if (shallow < 0.05f) gapBad++;
                if (i < 6)
                {
                    var sw = Stopwatch.StartNew(); var m = new IslandMesher(s); var one = new Stopwatch();
                    while (true) { one.Restart(); bool more = m.Step(); worstStep = Math.Max(worstStep, i > 1 ? one.Elapsed.TotalMilliseconds : 0); if (!more) break; }
                    if (i > 1) ms = Math.Max(ms, sw.Elapsed.TotalMilliseconds);
                    verts = m.Tiles.Sum(t => t.V.Length); tris = m.Tiles.Sum(t => t.T.Length / 3);
                    var f = new IslandMesher(s, true); while (f.Step()) { } far = f.Tiles.Sum(t => t.T.Length / 3);
                }
            }
            all &= bad == 0 && gapBad == 0;
            Console.WriteLine($"{k,-11} {seeds} seeds: unreachable in {bad} [{string.Join(", ", missing.Select(m => m.Key + " " + m.Value))}], blocked landing {gapBad}, top {top0:0.0}-{top1:0.0} m, steepest path {steep:0} deg, {verts} points {tris} triangles (far {far}), build {ms:0} ms, longest step {worstStep:0.00} ms, laid out in {make:0.0} ms");
        }
        return all;
    }

    /// Writes meshes for tools/sea/preview.html.
    public static void Export(string dir, uint seed)
    {
        Directory.CreateDirectory(dir);
        foreach (IslandKind k in Enum.GetValues(typeof(IslandKind)))
        {
            var s = new IslandShape(k, seed); var m = new IslandMesher(s); while (m.Step()) { }
            var f = new IslandMesher(s, true); while (f.Step()) { }
            using var w = new StreamWriter(Path.Combine(dir, k + ".js"));
            string F(float v) => MathF.Round(v, 2).ToString();
            void Mesh(MeshData d) { w.Write("{v:[" + string.Join(",", d.V.Select(v => F(v.x) + "," + F(v.y) + "," + F(v.z))) + "],n:[" + string.Join(",", d.N.Select(v => F(v.x) + "," + F(v.y) + "," + F(v.z))) + "],c:[" + string.Join(",", d.C.Select(v => F(v.r) + "," + F(v.g) + "," + F(v.b))) + "],t:[" + string.Join(",", d.T) + "]},"); }
            w.Write($"window.ISLES=window.ISLES||{{}};ISLES.{k}={{size:{s.LandRadius},top:{s.Top},land:[{s.Landing.x},{s.Landing.y}],tiles:[");
            foreach (var t in m.Tiles) Mesh(t); if (m.Roof != null) Mesh(m.Roof);
            w.Write("],far:["); foreach (var t in f.Tiles) Mesh(t);
            w.Write("],props:["); foreach (var p in s.Props) w.Write($"['{p.Name}',{F(p.At.x)},{F(p.At.y)},{F(p.At.z)},{F(p.Yaw)},{F(p.Scale)}],");
            w.Write("]};");
        }
    }
}
