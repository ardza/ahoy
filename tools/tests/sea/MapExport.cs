using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Ahoy.AtSea;
using UnityEngine;

/// Writes one chart as raw colours and a text list, for tools/sea/map.py to draw.
static class MapExport
{
    public const int Px = 900; public const float Across = 2700f;
    public static void Write(string dir, uint seed)
    {
        Directory.CreateDirectory(dir); var c = new SeaChart(seed); var mid = c.FirstDay[5].At * 0.62f; float m = Across / Px; var rgb = new byte[Px * Px * 3];
        for (int y = 0; y < Px; y++) for (int x = 0; x < Px; x++)
        {
            var p = mid + new Vector2((x - Px / 2) * m, (Px / 2 - y) * m); float k = Noise.Smooth(seed + 7, p.x / 260, p.y / 260) * 0.03f; var col = new Color(0.05f + k, 0.36f + k, 0.41f + k, 1); var f = c.IslandAt(p, 6);
            if (f != null)
            {
                var s = c.Shape(f); var l = f.ToLocal(p); float h = s.Height(l.x, l.y); var n = s.Normal(l.x, l.y, 1.5f); var land = s.Paint(l.x, l.y, h, n.y, out _); float lit = h > 0 ? 0.62f + 0.55f * Mathf.Clamp01(n.x * -0.5f + n.y * 0.6f + n.z * 0.5f) : 1; float t = h > 0 ? 1 : Mathf.Clamp01(1 + h / 7f) * 0.75f;
                col = new Color(col.r + (Mathf.Clamp01(land.r * lit) - col.r) * t, col.g + (Mathf.Clamp01(land.g * lit) - col.g) * t, col.b + (Mathf.Clamp01(land.b * lit) - col.b) * t, 1);
            }
            int i = (y * Px + x) * 3; rgb[i] = (byte)(col.r * 255); rgb[i + 1] = (byte)(col.g * 255); rgb[i + 2] = (byte)(col.b * 255);
        }
        File.WriteAllBytes(Path.Combine(dir, seed + ".rgb"), rgb); using var w = new StreamWriter(Path.Combine(dir, seed + ".txt"));
        string P(Vector2 p) => $"{(p.x - mid.x) / m + Px / 2:0.0} {Px / 2 - (p.y - mid.y) / m:0.0}"; var all = new List<Find>(); c.Near(mid, Across, all);
        foreach (var f in all) w.WriteLine($"find {f.Kind} {(f.Kind == FindKind.SmallIsland ? f.Island.ToString() : f.Kind == FindKind.Wreck ? f.Ship.ToString() : "-")} {P(f.At)}");
        for (float y = 45; y < Px; y += 60) for (float x = 45; x < Px; x += 60) { var p = mid + new Vector2((x - Px / 2) * m, (Px / 2 - y) * m); var v = c.Current(p, 220); w.WriteLine($"flow {x} {y} {v.x} {-v.y}"); }
        var (h2, l2) = VoyageTests.Haul(7, (int)seed);
        foreach (var st in new[] { Style.Bold, Style.Planner })
        {
            var guests = new List<string>(); var r = VoyageTests.Sail(seed, st, 0.7f, h2, l2, 4, 40, true, v => { if (guests.Count == 0) { guests.Add(""); v.Sighted += f => { if (f.Guest && f.Kind != FindKind.Leavings) guests.Add($"guest {f.Kind} - {P(f.At)}"); }; } });
            w.WriteLine($"track {st} " + string.Join(" ", r.Track.Select(P))); if (st == Style.Bold) foreach (var g in guests.Skip(1)) w.WriteLine(g);
        }
    }
}
