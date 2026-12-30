using System.Collections.Generic;
using UnityEngine;

namespace Ahoy.AtSea
{
    /// <summary>
    /// What the sea leaves on the sand: weed, shells, pebbles and sticks along the tide line, thick in places and thin in others.
    /// Plain meshes made from the island's heights, a square of beach at a time. Only for looks, and nothing to trip over.
    /// Colours are light as it is (linear) at half strength, as Ahoy/Surface wants its painted tints.
    /// </summary>
    public sealed class IslandLitter
    {
        /// Metres above the still sea where the strongest wave turns: AHOY_SWASH in AhoyShore.hlsl.
        public const float Swash = 0.36f;
        const float Square = 24f;
        const int Tries = 6400, Parts = 16; // tosses in a square, and how many bites they are spread over

        public readonly List<MeshData> Pieces = new List<MeshData>();
        readonly float[] h; readonly int side, squares; readonly float cell, from; readonly uint seed; int at;
        readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); readonly List<Color> c = new List<Color>(); readonly List<int> t = new List<int>();
        Vector3 o, up, x, z; Rng r; int part;

        public IslandLitter(float[] heights, int side, float cell, uint seed)
        {
            h = heights; this.side = side; this.cell = cell; this.seed = seed; from = -(side - 1) * 0.5f * cell;
            squares = Mathf.CeilToInt(-2f * from / Square);
        }

        float Height(float px, float pz)
        {
            float a = Mathf.Clamp((px - from) / cell, 0f, side - 1.001f), b = Mathf.Clamp((pz - from) / cell, 0f, side - 1.001f); int i = (int)a, j = (int)b; a -= i; b -= j; int k = j * side + i;
            return (h[k] * (1f - a) + h[k + 1] * a) * (1f - b) + (h[k + side] * (1f - a) + h[k + side + 1] * a) * b;
        }

        /// Part of a square at a time; false when all are done.
        public bool Step()
        {
            if (at >= squares * squares) return false;
            int sx = at % squares, sz = at / squares; if (part == 0) { r = new Rng(Hash.Mix(seed, 0x5EBu + (uint)at)); v.Clear(); n.Clear(); c.Clear(); t.Clear(); }
            float x0 = from + sx * Square, z0 = from + sz * Square;
            for (int i = 0; i < Tries / Parts; i++)
            {
                float px = x0 + r.Range(0f, Square), pz = z0 + r.Range(0f, Square), y = Height(px, pz);
                if (y < Swash - 0.10f || y > Swash + 0.75f) continue;
                up = new Vector3(Height(px - 0.4f, pz) - Height(px + 0.4f, pz), 0.8f, Height(px, pz - 0.4f) - Height(px, pz + 0.4f)).normalized; if (up.y < 0.9f) continue;
                // Most of it in one wandering line, a little in an older one above, crumbs in between.
                float wander = 0.09f * Noise.Smooth(seed + 31u, px / 3.1f, pz / 3.1f), lush = Noise.Smooth(seed + 32u, px / 7f, pz / 7f);
                float l1 = Mathf.Abs(y - Swash - 0.10f - wander), l2 = Mathf.Abs(y - Swash - 0.38f - wander);
                float want = 0.95f * Mathf.Exp(-l1 * l1 / 0.0016f) * Mathf.Clamp01(0.55f + lush) + 0.40f * Mathf.Exp(-l2 * l2 / 0.0022f) * Mathf.Clamp01(0.35f + lush) + 0.045f;
                if (!r.Chance(want)) continue;
                o = new Vector3(px, y, pz); float a = r.Range(0f, 6.283f); x = Vector3.Cross(up, new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a))).normalized; z = Vector3.Cross(x, up);
                float k = r.Range(0f, 1f);
                if (l1 < 0.07f && k < 0.62f) Weed(); else if (k < 0.72f) Pebble(); else if (k < 0.88f) Fan(); else if (k < 0.93f) Whelk(); else Stick();
            }
            if (++part < Parts) return true;
            part = 0; at++;
            if (t.Count > 0) Pieces.Add(new MeshData { V = v.ToArray(), N = n.ToArray(), C = c.ToArray(), Uv = new Vector2[v.Count], T = t.ToArray() });
            return true;
        }

        // ------------------------------------------------------------ the things

        static Color Tint(float red, float green, float blue, float by) => new Color(red * by * 0.5f, green * by * 0.5f, blue * by * 0.5f, 1f);
        int P(float a, float b, float d, Vector3 normal, Color k) { v.Add(o + x * a + up * b + z * d); n.Add((x * normal.x + up * normal.y + z * normal.z).normalized); c.Add(k); return v.Count - 1; }
        /// Turned the way its points face, so the light falls on the right side.
        void T(int a, int b, int d) { bool right = Vector3.Dot(Vector3.Cross(v[b] - v[a], v[d] - v[a]), n[a] + n[b] + n[d]) >= 0f; t.Add(a); t.Add(right ? b : d); t.Add(right ? d : b); }

        /// A tangle of flat strands, dark and wet below, dried brown on top. Both sides show, because each lies almost flat.
        void Weed()
        {
            int strands = r.Range(4, 9); float big = r.Range(0.7f, 1.35f); bool green = r.Chance(0.25f);
            for (int s = 0; s < strands; s++)
            {
                float a = r.Range(-0.9f, 0.9f) + (r.Chance(0.5f) ? 3.14f : 0f), px = r.Range(-0.12f, 0.12f) * big, pz = r.Range(-0.08f, 0.08f) * big, w = r.Range(0.018f, 0.036f) * big, turn = r.Range(-0.9f, 0.9f), lift = r.Range(0.006f, 0.028f);
                var k = green ? Tint(0.090f, 0.120f, 0.036f, r.Range(0.6f, 1.2f)) : Tint(0.125f, 0.068f, 0.030f, r.Range(0.45f, 1.25f)); const int N = 5; int last = -1;
                for (int i = 0; i <= N; i++)
                {
                    float q = i / (float)N, wide = w * (1f - q * q * 0.8f) * (0.8f + 0.4f * Mathf.Sin(i * 2.3f + s)), y = 0.008f + lift * Mathf.Sin(q * 3.1f);
                    float ca = Mathf.Cos(a), sa = Mathf.Sin(a); int here = P(px - sa * wide, y, pz + ca * wide, new Vector3(-sa * 0.4f, 1f, ca * 0.4f), k); P(px, y + wide * 0.6f, pz, Vector3.up, k * 1.25f); P(px + sa * wide, y, pz - ca * wide, new Vector3(sa * 0.4f, 1f, -ca * 0.4f), k);
                    if (last >= 0) { T(last, here, last + 1); T(last + 1, here, here + 1); T(last + 1, here + 1, last + 2); T(last + 2, here + 1, here + 2); }
                    last = here; px += ca * 0.055f * big; pz += sa * 0.055f * big; a += turn * r.Range(0.2f, 0.9f);
                }
            }
        }

        /// Half a cockle, ribbed, hollow side down.
        void Fan()
        {
            float s = r.Range(0.030f, 0.055f), warm = r.Range(0f, 1f), tilt = r.Range(-0.2f, 0.3f); var pale = Tint(0.80f, 0.66f - 0.16f * warm, 0.52f - 0.22f * warm, 1f); var line = pale * 0.62f; const int N = 8; int top = P(0f, s * 0.62f, -s * 0.15f, new Vector3(0f, 1f, 0.1f), pale), foot = P(0f, s * 0.14f, -s * 0.95f, new Vector3(0f, 0.5f, -1f), line), first = v.Count;
            for (int i = 0; i <= N; i++)
            {
                float a = Mathf.Lerp(-2.15f, 2.15f, i / (float)N), sa = Mathf.Sin(a), ca = Mathf.Cos(a), rad = s * (i % 2 == 0 ? 1.04f : 0.95f);
                P(sa * rad, 0.002f + Mathf.Max(0f, tilt * sa) * s, ca * rad, new Vector3(sa, 0.55f, ca), i % 2 == 0 ? pale : line);
            }
            for (int i = 0; i < N; i++) T(top, first + i, first + i + 1);
            T(top, first + N, foot); T(top, foot, first);
        }

        /// A little pointed turret on its side.
        void Whelk()
        {
            float l = r.Range(0.05f, 0.085f); var a = Tint(0.72f, 0.52f, 0.36f, r.Range(0.8f, 1.1f)); var b = Tint(0.42f, 0.24f, 0.15f, 1f); const int Rings = 6, N = 6; int first = v.Count;
            for (int i = 0; i <= Rings; i++)
            {
                float q = i / (float)Rings, rad = l * 0.34f * Mathf.Sin(Mathf.Min(1f, q * 3.4f) * 1.5708f) * (1.05f - q) * (i % 2 == 0 ? 0.86f : 1.08f);
                for (int j = 0; j < N; j++) { float w = j * 6.2832f / N; P(Mathf.Cos(w) * rad, l * 0.27f * (1f - q * 0.75f) + Mathf.Sin(w) * rad, (q - 0.4f) * l, new Vector3(Mathf.Cos(w), Mathf.Sin(w), 0.3f), i % 2 == 0 ? b : a); }
            }
            Tube(first, Rings, N);
        }

        /// A stick the sea has worn smooth and silver, with a bend in it.
        void Stick()
        {
            float l = r.Range(0.16f, 0.55f), w = l * r.Range(0.030f, 0.050f), bend = r.Range(-0.18f, 0.18f) * l; var k = Tint(0.36f, 0.29f, 0.215f, r.Range(0.7f, 1.25f)); const int Rings = 5, N = 5; int first = v.Count;
            for (int i = 0; i <= Rings; i++)
            {
                float q = i / (float)Rings, rad = w * (i == 0 ? 0.45f : i == Rings ? 0.30f : 1f - 0.45f * q + 0.18f * Mathf.Sin(i * 2.7f)), side_ = bend * Mathf.Sin(q * 3.1416f);
                for (int j = 0; j < N; j++) { float a = j * 6.2832f / N; P(side_ + Mathf.Cos(a) * rad, w * 0.75f + Mathf.Sin(a) * rad, (q - 0.5f) * l, new Vector3(Mathf.Cos(a), Mathf.Sin(a), i == 0 ? -0.7f : i == Rings ? 0.7f : 0f), i == 0 ? k * 0.6f : k); }
            }
            Tube(first, Rings, N);
        }

        void Tube(int first, int rings, int around)
        {
            for (int i = 0; i < rings; i++) for (int j = 0; j < around; j++) { int a = first + i * around + j, b = first + i * around + (j + 1) % around; T(a, a + around, b); T(b, a + around, b + around); }
        }

        /// A flat rounded stone, sunk a little.
        void Pebble()
        {
            float s = r.Range(0.014f, 0.042f), wide = r.Range(0.75f, 1.35f), flat = r.Range(0.35f, 0.65f), g = r.Range(0.10f, 0.36f), warm = r.Range(0.86f, 1.16f); var k = Tint(g * warm, g, g / warm, 1f); const int N = 7; int top = P(0f, s * flat, 0f, Vector3.up, k * 1.1f), mid = v.Count;
            for (int ring = 0; ring < 2; ring++) for (int j = 0; j < N; j++)
            {
                float a = j * 6.2832f / N, ca = Mathf.Cos(a), sa = Mathf.Sin(a), rad = s * (ring == 0 ? 0.72f : 1f) * (0.92f + 0.13f * Mathf.Sin(j * 2.4f + g * 40f));
                P(ca * rad * wide, ring == 0 ? s * flat * 0.78f : -0.002f, sa * rad, ring == 0 ? new Vector3(ca * 0.8f, 1f, sa * 0.8f) : new Vector3(ca, 0.25f, sa), k);
            }
            for (int j = 0; j < N; j++) { int a = mid + j, b = mid + (j + 1) % N; T(top, b, a); T(a, b, b + N); T(a, b + N, a + N); }
        }
    }
}
