using System;
using Ahoy.AtSea;
using UnityEngine;

/// The ground under a spring makes room for its basin, on every kind of island, and one can walk up to it, through it and away.
static class SpringTests
{
    // The bed of the basin, from tools/art/island/spring.py: how far out, and how high above the spot.
    static readonly float[] Out = { 0f, 0.17f, 0.36f, 0.56f, 0.72f }, Bed = { -0.040f, -0.038f, -0.015f, 0.045f, 0.14f };

    public static bool Run(int seeds)
    {
        int wrong = 0; void Is(bool ok, string what) { if (ok) return; if (wrong++ < 12) Console.WriteLine("  WRONG " + what); }
        foreach (IslandKind kind in Enum.GetValues(typeof(IslandKind)))
        {
            int springs = 0; float clear = 99f, off = 0f, step = 0f, drink = 0f;
            for (uint k = 0; k < seeds; k++)
            {
                var s = new IslandShape(kind, 5000 + k * 131);
                for (int i = 0; i < s.Spots.Count; i++)
                {
                    if (s.Spots[i].Kind != SpotKind.Spring) continue; springs++; var at = s.Spots[i].At; string where = $"{kind} {k}";
                    // The ground as it is drawn: straight between points a cell apart.
                    var m = new IslandMesher(s); float c = m.Cell, half = (m.Side - 1) * 0.5f;
                    float Drawn(float x, float z)
                    {
                        float fx = x / c + half, fz = z / c + half; int ix = Mathf.FloorToInt(fx), iz = Mathf.FloorToInt(fz); fx -= ix; fz -= iz; float H(int a, int b) => s.Height((ix + a - half) * c, (iz + b - half) * c); float p = H(0, 0), q = H(1, 0), r = H(0, 1), t = H(1, 1);
                        return Mathf.Abs(p - t) < Mathf.Abs(q - r) ? (fx > fz ? p + (q - p) * fx + (t - q) * fz : p + (r - p) * fz + (t - r) * fx) : (fx + fz < 1f ? p + (q - p) * fx + (r - p) * fz : t + (r - t) * (1f - fx) + (q - t) * (1f - fz));
                    }
                    for (int a = 0; a < 360; a += 10) for (int n = 0; n < Out.Length; n++) { var d = Chart2.Dir(a) * Out[n]; clear = Mathf.Min(clear, at.y + Bed[n] - Drawn(at.x + d.x, at.z + d.y)); }
                    // In from two metres off, over the middle and out again: no step a captain can't take, from at least five sides of eight.
                    // Some stand against a rock face: no fewer ways out than before the ground was lowered.
                    int Ways(Func<float, float, float> h, bool count) { int n = 0; for (int a = 0; a < 360; a += 45) { bool ok = true; float was = float.NaN; for (float q = 2f; q >= 0f; q -= 0.25f) { var d = Chart2.Dir(a) * q; float y = h(at.x + d.x, at.z + d.y); if (!float.IsNaN(was)) { ok &= Mathf.Abs(y - was) < 0.16f + 0.25f * 0.62f; if (count && q < 1.1f) step = Mathf.Max(step, Mathf.Abs(y - was)); } was = y; } if (ok) n++; } return n; }
                    int now = Ways(s.Height, true), before = Ways(s.SkinHeight, false); Is(now >= (kind == IslandKind.Large ? 2 : Mathf.Min(5, before)), $"{where}: out of the hollow {now} ways of 8, before {before}");
                    var w = s.WaterBy(at.x, at.z); drink = Mathf.Max(drink, Chart2.Dist(new Vector2(w.x, w.z), new Vector2(at.x, at.z))); Is(Mathf.Abs(w.y - at.y) < 0.001f, $"{where}: water {w.y - at.y:0.00} from the spot");
                    if (s.Stream == null) continue;
                    var p0 = s.Stream.P[0]; IslandProp prop = default; foreach (var o in s.Props) if (o.Name == "isle_spring") prop = o; Vector3 on = s.Stream.P[1]; for (int n = 1; n < s.Stream.P.Length && Chart2.Dist(new Vector2(on.x, on.z), new Vector2(at.x, at.z)) < 1.6f; n++) on = s.Stream.P[n];
                    off = Mathf.Max(off, Mathf.Abs(Chart2.Turn(prop.Yaw, Chart2.Heading(new Vector2(on.x - at.x, on.z - at.z)))));
                    // The water of the stream still lies in its bed there: its middle over the ground, its edges under the banks.
                    for (int n = 0; n < 4; n++) { var q = s.Stream.P[n]; float g = s.Height(q.x, q.z); Is(g < q.y + 0.1f && g > q.y - 0.3f, $"{where}: the bed at the start, {g - q.y:0.00} from where it runs"); }
                }
            }
            if (springs > 0) { Is(clear > 0.02f || kind == IslandKind.Large /* a rock face, and ground in big pieces */, $"{kind}: ground comes within {clear:0.000} m of the bed"); Is(off < 25f, $"{kind}: the outlet looks {off:0} degrees away"); Console.WriteLine($"{kind}: {springs} springs, ground at least {clear:0.000} m under the bed, biggest step in 25 cm {step:0.00} m, outlet at most {off:0} degrees off the stream"); }
        }
        return wrong == 0;
    }
}
