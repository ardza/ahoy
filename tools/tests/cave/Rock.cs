// The island as it is drawn and walked on, triangle by triangle: casts, and a captain-sized body that is pushed out of what it touches.
using System;
using System.Collections.Generic;
using Ahoy.AtSea;
namespace UnityEngine
{
    public static class Ground
    {
        public static Collider Land;
        struct Tri { public Vector3 A, B, C, N; }
        static readonly List<Tri> tris = new List<Tri>(); static readonly Dictionary<(int, int), List<int>> bins = new Dictionary<(int, int), List<int>>(); static readonly List<Vector4> posts = new List<Vector4>(); static Transform at;
        static (int, int) Bin(float x, float z) => ((int)MathF.Floor(x), (int)MathF.Floor(z));
        public static int Count => tris.Count;

        /// meshes in the island's own space; posts: x, top, z, how thick.
        public static void Lay(Transform island, IEnumerable<MeshData> meshes, IEnumerable<Vector4> stand)
        {
            tris.Clear(); bins.Clear(); posts.Clear(); posts.AddRange(stand); at = island;
            foreach (var m in meshes) for (int i = 0; i < m.T.Length; i += 3)
                {
                    var t = new Tri { A = m.V[m.T[i]], B = m.V[m.T[i + 1]], C = m.V[m.T[i + 2]] }; t.N = Vector3.Cross(t.B - t.A, t.C - t.A).normalized; if (t.N.magnitude < 0.5f) continue; int n = tris.Count; tris.Add(t);
                    var (x0, z0) = Bin(MathF.Min(t.A.x, MathF.Min(t.B.x, t.C.x)), MathF.Min(t.A.z, MathF.Min(t.B.z, t.C.z))); var (x1, z1) = Bin(MathF.Max(t.A.x, MathF.Max(t.B.x, t.C.x)), MathF.Max(t.A.z, MathF.Max(t.B.z, t.C.z)));
                    for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) { if (!bins.TryGetValue((x, z), out var l)) bins[(x, z)] = l = new List<int>(); l.Add(n); }
                }
        }
        public static Vector3 In(Vector3 world) => at.InverseTransformPoint(world); public static Vector3 Out(Vector3 local) => at.TransformPoint(local); public static Vector3 InDir(Vector3 d) => at.InverseTransformDirection(d); public static Vector3 OutDir(Vector3 d) => at.TransformDirection(d);
        public static bool There => at != null && tris.Count > 0;

        static Vector3 Closest(Vector3 p, in Tri t)
        {
            Vector3 ab = t.B - t.A, ac = t.C - t.A, ap = p - t.A; float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap); if (d1 <= 0 && d2 <= 0) return t.A; var bp = p - t.B; float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp); if (d3 >= 0 && d4 <= d3) return t.B;
            float vc = d1 * d4 - d3 * d2; if (vc <= 0 && d1 >= 0 && d3 <= 0) return t.A + ab * (d1 / (d1 - d3)); var cp = p - t.C; float d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp); if (d6 >= 0 && d5 <= d6) return t.C;
            float vb = d5 * d2 - d1 * d6; if (vb <= 0 && d2 >= 0 && d6 <= 0) return t.A + ac * (d2 / (d2 - d6)); float va = d3 * d6 - d5 * d4; if (va <= 0 && d4 - d3 >= 0 && d5 - d6 >= 0) return t.B + (t.C - t.B) * ((d4 - d3) / (d4 - d3 + d5 - d6));
            float k = 1f / (va + vb + vc); return t.A + ab * (vb * k) + ac * (vc * k);
        }
        /// The nearest place of anything solid within r that faces this way, or none. Island space.
        public static bool Near(Vector3 p, float r, out Vector3 touch, out Vector3 n)
        {
            touch = n = default; float best = r * r; bool any = false; var (x0, z0) = Bin(p.x - r, p.z - r); var (x1, z1) = Bin(p.x + r, p.z + r);
            for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) if (bins.TryGetValue((x, z), out var l)) foreach (int i in l)
                        { var t = tris[i]; if (Vector3.Dot(p - t.A, t.N) < 0f) continue; var c = Closest(p, t); float d = (c - p).sqrMagnitude; if (d < best) { best = d; touch = c; n = t.N; any = true; } }
            foreach (var q in posts) if (p.y < q.y + r) { var c = new Vector3(q.x, MathF.Min(p.y, q.y), q.z); var o = p - c; float l = o.magnitude; if (l < 1e-4f) continue; c += o * (MathF.Min(q.w, l) / l); float d = (c - p).sqrMagnitude; if (d < best) { best = d; touch = c; n = o / l; any = true; } }
            return any;
        }
        /// A ball let go along a line: how far until it touches. A ball that starts touching something doesn't feel that.
        public static bool Sweep(Vector3 a, float r, Vector3 d, float len, out float free, out Vector3 touch, out Vector3 n)
        {
            free = 0f; touch = n = default; bool begun = !Near(a, r, out _, out _); float t = begun ? 0f : 0.02f;
            for (int i = 0; i < 400 && t <= len; i++)
            {
                var p = a + d * t; float reach = r + 0.5f; if (!Near(p, reach, out var c, out var m)) { t += 0.5f; begun = true; continue; } float gap = (c - p).magnitude - r;
                if (gap < 0.002f) { if (begun && Vector3.Dot(d, c - p) > 0f) { free = MathF.Max(t, 1e-4f); touch = c; n = m; return true; } t += 0.02f; } else { begun = true; t += MathF.Max(gap, 0.002f); }
            }
            return false;
        }
        public static bool Ray(Vector3 a, Vector3 d, float len, out float free, out Vector3 n)
        {
            free = len; n = default; bool any = false; var b = a + d * len; var (x0, z0) = Bin(MathF.Min(a.x, b.x), MathF.Min(a.z, b.z)); var (x1, z1) = Bin(MathF.Max(a.x, b.x), MathF.Max(a.z, b.z));
            for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) if (bins.TryGetValue((x, z), out var l)) foreach (int i in l)
                        {
                            var t = tris[i]; float down = Vector3.Dot(d, t.N); if (down > -1e-6f) continue; float h = Vector3.Dot(t.A - a, t.N) / down; if (h <= 0f || h >= free) continue; var p = a + d * h;
                            if (Vector3.Dot(Vector3.Cross(t.B - t.A, p - t.A), t.N) < -1e-6f || Vector3.Dot(Vector3.Cross(t.C - t.B, p - t.B), t.N) < -1e-6f || Vector3.Dot(Vector3.Cross(t.A - t.C, p - t.C), t.N) < -1e-6f) continue; free = h; n = t.N; any = true;
                        }
            return any;
        }
        /// The floor under a place, whichever is below it.
        public static float Below(Vector3 world) { if (!There) return -100f; var l = In(world + Vector3.up * 0.3f); return Ray(l, new Vector3(0f, -1f, 0f), 40f, out float f, out _) ? Out(l + new Vector3(0f, -f, 0f)).y : -100f; }
    }

    public static partial class Physics
    {
        public static int OverlapSphereNonAlloc(Vector3 p, float r, Collider[] h, int m, QueryTriggerInteraction q) => 0;
        public static int RaycastNonAlloc(Vector3 a, Vector3 d, RaycastHit[] h, float l, int m, QueryTriggerInteraction q) { if (!Ground.There || !Ground.Ray(Ground.In(a), Ground.InDir(d), l, out float f, out var n)) return 0; h[0] = new RaycastHit { distance = f, point = a + d * f, normal = Ground.OutDir(n), collider = Ground.Land }; return 1; }
        public static int SphereCastNonAlloc(Vector3 a, float r, Vector3 d, RaycastHit[] h, float l, int m, QueryTriggerInteraction q) { if (!Ground.There || !Ground.Sweep(Ground.In(a), r, Ground.InDir(d), l, out float f, out var c, out _)) return 0; var p = a + d * f; var t = Ground.Out(c); h[0] = new RaycastHit { distance = f, point = t, normal = (p - t).normalized, collider = Ground.Land }; return 1; }
        public static int OverlapCapsuleNonAlloc(Vector3 a, Vector3 b, float r, Collider[] h, int m, QueryTriggerInteraction q) { if (!Ground.There) return 0; for (int i = 0; i <= 4; i++) if (Ground.Near(Ground.In(a + (b - a) * (i / 4f)), r, out _, out _)) { h[0] = Ground.Land; return 1; } return 0; }
    }

    [Flags] public enum CollisionFlags { None = 0, Sides = 1, Above = 2, Below = 4 }
    public sealed class CharacterController : Collider
    {
        public float height, radius, skinWidth, minMoveDistance, stepOffset, slopeLimit; public Vector3 center; public bool isGrounded;
        /// How far it had to be pushed out of anything at the end of a move, at most: something is wrong if it stays large.
        public static float Stuck;
        public CollisionFlags Move(Vector3 d)
        {
            if (!enabled) throw new Exception("moved while switched off"); var f = CollisionFlags.None; isGrounded = false; if (!Ground.There) { transform.position += d; return f; }
            int n = Math.Max(1, (int)MathF.Ceiling(d.magnitude / 0.05f)); var p = Ground.In(transform.position); var step = Ground.InDir(d) / n; float lo = center.y - height * 0.5f + radius, hi = center.y + height * 0.5f - radius, limit = MathF.Cos(slopeLimit * MathF.PI / 180f);
            for (int i = 0; i < n; i++)
            {
                p += step; float left = 0f;
                for (int go = 0; go < 6; go++)
                {
                    left = 0f;
                    for (int k = 0; k < 4; k++)
                    {
                        var c = p + new Vector3(0f, lo + (hi - lo) * k / 3f, 0f); if (!Ground.Near(c, radius, out var t, out var face)) continue; var o = c - t; float l = o.magnitude; o = l > 1e-4f ? o / l : face; float push = radius - l; if (push < 1e-4f) continue;
                        // Too steep to climb: it only pushes aside.
                        if (o.y > 0f && o.y < limit && step.y > -0.02f) { var s = new Vector3(o.x, 0f, o.z).normalized; o = s; f |= CollisionFlags.Sides; } else if (o.y >= limit) { f |= CollisionFlags.Below; isGrounded = true; o = new Vector3(0f, 1f, 0f); push = MathF.Min(push * 1.6f, 0.2f); } else f |= o.y < -0.5f ? CollisionFlags.Above : CollisionFlags.Sides;
                        p += o * push; left = MathF.Max(left, push);
                    }
                    if (left < 0.002f) break;
                }
                Stuck = MathF.Max(Stuck, left);
            }
            transform.position = Ground.Out(p); return f;
        }
    }
}
