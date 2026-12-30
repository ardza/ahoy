using System.Collections.Generic;
using UnityEngine;

namespace Ahoy.AtSea
{
    /// The ways in as the weather left them: a lopsided gap, wider low than high, with broken slabs about it and one hanging over it.
    /// A mouth's own space: x across, y up from its floor, z out from the hill. x is turned about with the island.
    public sealed partial class CavePlan
    {
        /// A slab of rock with worn edges.
        struct Slab { public Vector3 At, Half, X, Y, Z; public float Reach; }
        readonly List<Slab>[] slabs = { new List<Slab>(), new List<Slab>() };
        /// The sides of the gap: (inward normal across, inward normal up, distance). Where it is highest is well off the middle.
        struct Edge { public float X, Y, D; }
        readonly List<Edge>[] gap = { new List<Edge>(), new List<Edge>() };
        /// What there is of the slabs lies between these, by mouth.
        public readonly Vector3[] CragLow = new Vector3[2], CragHigh = new Vector3[2];
        float turned = 1f;

        void Break(ref Rng r, float m)
        {
            turned = m; float J(ref Rng q, float v) => q.Range(-v, v);
            // Jungle: leans to the left, a slab has come down on the right.
            Gap(0, new Vector2(-2f, -0.2f), new Vector2(-1.95f, 0.9f), new Vector2(-1.45f + J(ref r, 0.1f), 2.35f), new Vector2(-0.7f + J(ref r, 0.12f), 3.05f), new Vector2(0.55f, 2.6f + J(ref r, 0.08f)), new Vector2(1.35f, 1.75f), new Vector2(1.75f, 0.6f), new Vector2(1.8f, -0.2f));
            // Hanging over it: three that have slid over each other, the lowest furthest out.
            Add(0, -0.75f, 2.95f, -0.1f, 1.75f, 0.45f, 1.45f, 9f + J(ref r, 5f), 17f, -13f + J(ref r, 3f)); Add(0, 0.95f, 2.95f, -0.4f, 1.4f, 0.6f, 1.35f, -16f, 6f, -24f + J(ref r, 4f)); Add(0, -0.1f, 3.65f, -0.35f, 1.7f, 0.55f, 0.9f, 22f, 10f, 5f);
            Add(0, -2.7f, 0.95f, 0.3f, 0.85f, 1.6f, 0.95f, 24f + J(ref r, 8f), -5f, 12f); Add(0, -2.55f, 0.15f, 1.6f, 0.6f, 0.55f, 0.5f, -32f, 12f, 16f);   // left
            Add(0, 2.6f, 0.6f, 0.4f, 0.9f, 1.3f, 0.85f, -28f + J(ref r, 8f), 6f, -19f); Add(0, 2.4f, 0.1f, 1.7f, 0.75f, 0.42f, 0.55f, 38f, -10f, 14f);       // right
            // Cove: the sea has been at it, lower and rounder, with less about it.
            // Its left side keeps clear of the hill's flank, which turns in there.
            Gap(1, new Vector2(-1.35f, -0.2f), new Vector2(-1.35f, 0.8f), new Vector2(-1.1f, 1.8f), new Vector2(-0.3f, 2.45f + J(ref r, 0.08f)), new Vector2(0.75f + J(ref r, 0.1f), 2.95f), new Vector2(1.5f, 2.2f), new Vector2(2.05f, 1f), new Vector2(2.15f, -0.2f));
            Add(1, 1.1f, 2.95f, -0.45f, 1.7f, 0.75f, 1f, -10f + J(ref r, 5f), 20f, 15f); Add(1, -1f, 2.75f, -0.4f, 1.5f, 0.7f, 0.9f, 15f, 16f, -14f + J(ref r, 4f)); Add(1, 0.2f, 3.7f, -0.9f, 1.9f, 0.7f, 1f, 5f, 24f, 3f);
            Add(1, 2.7f, 0.9f, -0.1f, 0.8f, 1.6f, 0.9f, -20f, 5f, -12f); Add(1, -2.6f, 1f, -0.15f, 0.8f, 1.5f, 0.8f, 22f, 6f, 9f); Add(1, -2.5f, 0f, 1.0f, 0.55f, 0.5f, 0.5f, 30f, 14f, 16f);
            for (int n = 0; n < 2; n++)
            {
                Vector3 lo = new Vector3(1e6f, 1e6f, 1e6f), hi = lo * -1f; foreach (var s in slabs[n]) { lo = new Vector3(Mathf.Min(lo.x, s.At.x - s.Reach), Mathf.Min(lo.y, s.At.y - s.Reach), Mathf.Min(lo.z, s.At.z - s.Reach)); hi = new Vector3(Mathf.Max(hi.x, s.At.x + s.Reach), Mathf.Max(hi.y, s.At.y + s.Reach), Mathf.Max(hi.z, s.At.z + s.Reach)); } CragLow[n] = lo; CragHigh[n] = hi;
            }

            void Gap(int n, params Vector2[] p) { for (int i = 0; i + 1 < p.Length; i++) { var d = (p[i + 1] - p[i]).normalized; gap[n].Add(new Edge { X = d.y, Y = -d.x, D = -(d.y * p[i].x - d.x * p[i].y) }); } }
            void Add(int n, float x, float y, float z, float hx, float hy, float hz, float yaw, float pitch, float roll)
            {
                var o = Mouths[n]; var across = new Vector3(o.Out.z, 0f, -o.Out.x) * m; var up = Vector3.up;
                // Turned in the mouth's space first, then into the island's: turning about is a mirror, so no rotation will do.
                Vector3 T(float a, float b, float c)
                {
                    float k = roll * Mathf.Deg2Rad, s = Mathf.Sin(k), q = Mathf.Cos(k); (a, b) = (a * q - b * s, a * s + b * q); k = pitch * Mathf.Deg2Rad; s = Mathf.Sin(k); q = Mathf.Cos(k); (b, c) = (b * q - c * s, b * s + c * q);
                    k = yaw * Mathf.Deg2Rad; s = Mathf.Sin(k); q = Mathf.Cos(k); (a, c) = (a * q + c * s, c * q - a * s); return across * a + up * b + o.Out * c;
                }
                slabs[n].Add(new Slab { At = o.At + across * x + up * y + o.Out * z, Half = new Vector3(hx, hy, hz), X = T(1f, 0f, 0f), Y = T(0f, 1f, 0f), Z = T(0f, 0f, 1f), Reach = Mathf.Sqrt(hx * hx + hy * hy + hz * hz) + 0.3f });
            }
        }

        /// The air of the ways in: d where the passages have their own shape, this near the mouths.
        float Ragged(Vector3 p, float d)
        {
            for (int n = 0; n < 2; n++)
            {
                var m = Mouths[n]; float dx = p.x - m.At.x, dz = p.z - m.At.z, z = dx * m.Out.x + dz * m.Out.z; if (z < -2.6f || z > 6f) continue; float x = (dx * m.Out.z - dz * m.Out.x) * turned; if (Mathf.Abs(x) > 4.5f) continue;
                float y = p.y - m.At.y, w = -1e3f; foreach (var e in gap[n]) w = Mathf.Max(w, -(e.X * x + e.Y * y + e.D));
                // Chipped, in steps rather than waves, and no finer than the mesh of the rock can follow.
                w += 0.17f * Chip(p, 1.15f, 3u); w = Mathf.Max(w, z - 3.2f); d += (w - d) * Chart2.Smooth01((z + 2.6f) / 1.5f);
            }
            return d;
        }
        float Chip(Vector3 p, float size, uint n) { float v = Noise.Smooth(seed + n, (p.x + 0.35f * p.y) / size, (p.z + 0.8f * p.y) / size); return Mathf.Clamp(v * 2.2f, -1f, 1f); }

        /// The slabs at one mouth, below 0 inside them. The gap is cut out of them too, a finger's breadth narrower than out of the hill, so that they cover its edge.
        public float Crag(int mouth, Vector3 p)
        {
            float d = 1e3f;
            foreach (var s in slabs[mouth])
            {
                var o = p - s.At; if (o.sqrMagnitude > (s.Reach + 0.5f) * (s.Reach + 0.5f)) { d = Mathf.Min(d, o.magnitude - s.Reach); continue; }
                const float worn = 0.09f; float a = Mathf.Abs(Vector3.Dot(o, s.X)) - s.Half.x + worn, b = Mathf.Abs(Vector3.Dot(o, s.Y)) - s.Half.y + worn, c = Mathf.Abs(Vector3.Dot(o, s.Z)) - s.Half.z + worn;
                // A corner broken off each.
                float cut = (Vector3.Dot(o, s.X) + Vector3.Dot(o, s.Y)) * 0.707f - (s.Half.x + s.Half.y) * 0.707f + 0.34f, q = new Vector3(Mathf.Max(a, 0f), Mathf.Max(b, 0f), Mathf.Max(c, 0f)).magnitude + Mathf.Min(Mathf.Max(a, Mathf.Max(b, c)), 0f) - worn;
                d = Mathf.Min(d, Mathf.Max(q, cut));
            }
            if (d > 0.6f) return d; d += 0.07f * Chip(p, 0.7f, 5u) + 0.035f * Chip(p, 0.28f, 6u);
            return Mathf.Max(d, -0.03f - Rock(p));
        }

        /// Where the slabs stand on the ground, for whoever has to find a way round them.
        internal IEnumerable<IslandShape.Block> Feet()
        {
            for (int n = 0; n < 2; n++) foreach (var s in slabs[n])
                    if (s.At.y - s.Half.y < Mouths[n].At.y + 1f) yield return new IslandShape.Block { At = s.At, Half = new Vector3(s.Half.x, s.Half.y, s.Half.z) * 0.92f, Yaw = Mathf.Atan2(-s.X.z, s.X.x) * Mathf.Rad2Deg };
        }
    }
}
