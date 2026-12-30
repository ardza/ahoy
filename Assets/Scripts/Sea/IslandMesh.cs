using System.Collections.Generic;
using UnityEngine;

namespace Ahoy.AtSea
{
    /// Bare mesh arrays, ready to hand to Unity or to a test.
    public sealed class MeshData
    {
        public Vector3[] V, N; public Color[] C; public Vector4[] Mask; public Vector2[] Uv; public int[] T;
        /// In a cave: how far from the daylight, and how wet. Null elsewhere.
        public Vector2[] Deep;
    }

    /// <summary>
    /// Turns an IslandShape into tiles of mesh, a few rows at a time. Call Step until it returns false; each call is a fraction
    /// of a millisecond of work, so the caller can stop whenever its frame budget runs out.
    /// </summary>
    public sealed class IslandMesher
    {
        public const int Tile = 32;
        public readonly IslandShape Shape;
        public readonly float Cell;
        public readonly int Side;                  // points along one edge
        public readonly List<MeshData> Tiles = new List<MeshData>();
        public MeshData Roof;
        readonly float cutBelow;
        readonly bool far;
        readonly float[] h; readonly Vector3[] n; readonly Color[] c; readonly Vector4[] m;
        int row, phase, tx, ty;
        IEnumerator<bool> roof;

        /// far: a light version for the horizon. Ground below cutBelow is left out.
        public IslandMesher(IslandShape shape, bool far = false)
        {
            Shape = shape; this.far = far;
            Cell = far ? (shape.IsLarge ? 5f : shape.Kind == IslandKind.Wild ? 2.9f : 2.2f) : (shape.IsLarge ? 1.25f : shape.Kind == IslandKind.Wild ? 0.8f : 0.7f);
            float ext = far ? shape.LandRadius + 6f : shape.Extent;
            cutBelow = far ? -0.4f : -9f;
            Side = Mathf.CeilToInt(2f * ext / Cell / Tile) * Tile + 1;
            if (far) Side = Mathf.CeilToInt(2f * ext / Cell) + 1;
            h = new float[Side * Side]; n = new Vector3[h.Length]; c = new Color[h.Length]; m = new Vector4[h.Length];
        }

        float At(int i) => (i - (Side - 1) * 0.5f) * Cell;
        /// 0..1 for a loading readout or a test.
        public float Progress => phase == 0 ? 0.5f * row / Side : phase == 1 ? 0.5f + 0.4f * row / Side : 0.95f;

        public bool Step()
        {
            if (phase == 0)
            {
                // Part of a row at a time: heights are the dear bit.
                float z = At(row / 4); int from = Side * (row % 4) / 4, to = Side * (row % 4 + 1) / 4;
                for (int x = from; x < to; x++) h[row / 4 * Side + x] = far ? Shape.SkinHeight(At(x), z) : Shape.Height(At(x), z); // no caves from far off
                if (++row >= Side * 4) { row = 0; phase = 1; }
                return true;
            }
            if (phase == 1)
            {
                int y = row / 2; float z = At(y);
                for (int x = Side * (row % 2) / 2; x < Side * (row % 2 + 1) / 2; x++)
                {
                    int i = y * Side + x;
                    float l = h[y * Side + Mathf.Max(x - 1, 0)], r = h[y * Side + Mathf.Min(x + 1, Side - 1)], d = h[Mathf.Max(y - 1, 0) * Side + x], u = h[Mathf.Min(y + 1, Side - 1) * Side + x];
                    n[i] = new Vector3(l - r, 2f * Cell, d - u).normalized;
                    c[i] = Shape.Paint(At(x), z, h[i], n[i].y, out m[i]);
                }
                if (++row >= Side * 2) { row = 0; phase = 2; }
                return true;
            }
            if (phase == 2)
            {
                int step = far ? Side - 1 : Tile, count = (Side - 1) / step;
                var t = CutTile(tx * step, ty * step, step); if (t != null) Tiles.Add(t);
                if (++tx >= count) { tx = 0; if (++ty >= count) phase = far || !Shape.Hollow.Any ? 4 : 3; }
                return true;
            }
            if (phase == 3)
            {
                if (roof == null) roof = BuildRoof(Shape);
                if (!roof.MoveNext()) phase = 4;
                return true;
            }
            return false;
        }

        MeshData CutTile(int x0, int y0, int size)
        {
            var map = new Dictionary<int, int>(); var idx = new List<int>(); var tri = new List<int>();
            for (int y = y0; y < y0 + size; y++)
                for (int x = x0; x < x0 + size; x++)
                {
                    if (!far && Shape.Under != null && CaveMesh.Patched(Shape.Under, At(x) + Cell * 0.5f, At(y) + Cell * 0.5f)) continue; // cut finer, with the way in: CaveMesh
                    int a = y * Side + x, b = a + 1, d = a + Side, e = d + 1;
                    if (h[a] < cutBelow && h[b] < cutBelow && h[d] < cutBelow && h[e] < cutBelow) continue;
                    // Split each square the way that follows the ground, so ridges stay clean.
                    if (Mathf.Abs(h[a] - h[e]) < Mathf.Abs(h[b] - h[d])) { Tri(a, d, e); Tri(a, e, b); } else { Tri(a, d, b); Tri(b, d, e); }
                }
            if (tri.Count == 0) return null;
            var o = new MeshData { V = new Vector3[idx.Count], N = new Vector3[idx.Count], C = new Color[idx.Count], Mask = new Vector4[idx.Count], Uv = new Vector2[idx.Count], T = tri.ToArray() };
            for (int i = 0; i < idx.Count; i++)
            {
                int k = idx[i]; float px = At(k % Side), pz = At(k / Side);
                o.V[i] = new Vector3(px, h[k], pz); o.N[i] = n[k]; o.C[i] = c[k]; o.Mask[i] = m[k]; o.Uv[i] = new Vector2((k % Side) / (float)(Side - 1), (k / Side) / (float)(Side - 1));
            }
            return o;
            void Tri(int p, int q, int r) { tri.Add(Id(p)); tri.Add(Id(q)); tri.Add(Id(r)); }
            int Id(int k) { if (!map.TryGetValue(k, out int v)) { v = idx.Count; map[k] = v; idx.Add(k); } return v; }
        }

        /// The whole island's colours as one small picture, for materials that cannot read vertex colours.
        public Color[] Picture() => c;
        /// Heights, Side by Side, row by row from -X -Z.
        public float[] Heights => h;

        /// Colours of the lid, RoofWide across; its own Uv match.
        public Color[] RoofPicture; public const int RoofWide = 21;

        /// The lid over the cave: hill on top, vault underneath, with a thick lip at the mouth.
        IEnumerator<bool> BuildRoof(IslandShape s)
        {
            var cave = s.Hollow; Vector2 dir = cave.Dir, right = new Vector2(dir.y, -dir.x);
            float len = cave.Length + 1.6f, half = cave.Half + 3f; const int A = RoofWide; int L = Mathf.CeilToInt(len / 0.7f);
            // The lid begins where the hill stands clear above the vault.
            float start = 0f;
            for (; start < len * 0.6f; start += 0.2f)
            {
                var p = cave.Mouth + dir * start;
                if (s.SkinHeight(p.x, p.y) > cave.Floor + cave.Height + 0.55f) break;
            }
            var v = new List<Vector3>(); var col = new List<Color>(); var mk = new List<Vector4>(); var tri = new List<int>();
            for (int side = 0; side < 2; side++)
                for (int j = 0; j <= L; j++)
                {
                    yield return true;
                    for (int i = 0; i < A; i++)
                    {
                        float u = (i / (float)(A - 1) * 2f - 1f) * half, w = Mathf.Lerp(start, len, j / (float)L);
                        // A bulging lip, further forward in the middle.
                        if (j == 0) w -= 0.5f * (1f - u * u / (half * half));
                        var p = cave.Mouth + dir * w + right * u;
                        float top = s.SkinHeight(p.x, p.y), a = Mathf.Clamp(u / cave.Half, -1f, 1f);
                        float vault = cave.Floor - 0.3f + (cave.Height + 0.3f) * Mathf.Sqrt(Mathf.Max(0f, 1f - a * a * a * a)) * (1f - 0.45f * Chart2.Smooth01((w - len + 4f) / 4f));
                        // The top lies just proud of the hill and its edges tuck into it, square to the slope, so no seam shows even on a cliff.
                        var up = new Vector3(s.SkinHeight(p.x - 0.5f, p.y) - s.SkinHeight(p.x + 0.5f, p.y), 1f, s.SkinHeight(p.x, p.y - 0.5f) - s.SkinHeight(p.x, p.y + 0.5f)).normalized;
                        float tuck = i == 0 || i == A - 1 || j == L ? -0.3f : j == 0 ? 0.12f : 0.06f;
                        var at = side == 0 ? new Vector3(p.x, Mathf.Max(top, vault + 0.12f), p.y) + up * tuck : new Vector3(p.x, Mathf.Min(vault, top - 0.35f), p.y);
                        v.Add(at); float y = at.y, ny = side == 1 || j == 0 ? 0.4f : up.y;
                        var c0 = s.Paint(p.x, p.y, y, ny, out var m0);
                        if (side == 1) c0 = new Color(c0.r * 0.62f, c0.g * 0.6f, c0.b * 0.66f, 1f);
                        col.Add(c0); mk.Add(m0);
                    }
                }
            int per = (L + 1) * A;
            for (int j = 0; j < L; j++)
                for (int i = 0; i + 1 < A; i++)
                {
                    int a = j * A + i;
                    Quad(a, a + A, a + A + 1, a + 1); Quad(per + a, per + a + 1, per + a + A + 1, per + a + A);
                }
            // Lip: its own points so the edge stays crisp.
            int e0 = v.Count;
            for (int i = 0; i < A; i++) { v.Add(v[i]); v.Add(v[per + i]); var k = s.Paint(v[i].x, v[i].z, 6f, 0.3f, out var mm); col.Add(k); col.Add(new Color(k.r * 0.8f, k.g * 0.78f, k.b * 0.8f, 1f)); mk.Add(mm); mk.Add(mm); }
            for (int i = 0; i + 1 < A; i++) Quad(e0 + i * 2 + 1, e0 + i * 2, e0 + i * 2 + 2, e0 + i * 2 + 3);
            var o = new MeshData { V = v.ToArray(), C = col.ToArray(), Mask = mk.ToArray(), T = tri.ToArray(), N = new Vector3[v.Count], Uv = new Vector2[v.Count] };
            for (int i = 0; i < tri.Count; i += 3)
            {
                Vector3 a = v[tri[i]], fn = Vector3.Cross(v[tri[i + 1]] - a, v[tri[i + 2]] - a);
                for (int k = 0; k < 3; k++) o.N[tri[i + k]] += fn;
            }
            for (int i = 0; i < o.N.Length; i++) o.N[i] = o.N[i].normalized;
            // Rows of the picture: the top of the lid, then the vault. The lip borrows the first row of each.
            int rows = 2 * (L + 1); RoofPicture = new Color[rows * A]; for (int i = 0; i < RoofPicture.Length; i++) RoofPicture[i] = col[i];
            for (int i = 0; i < o.Uv.Length; i++)
            {
                int across = i < e0 ? i % A : (i - e0) / 2, down = i < e0 ? i / A : (i - e0) % 2 == 0 ? 0 : L + 1;
                o.Uv[i] = new Vector2((across + 0.5f) / A, (down + 0.5f) / rows);
            }
            Roof = o;
            void Quad(int a, int b, int c, int d) { tri.Add(a); tri.Add(b); tri.Add(c); tri.Add(a); tri.Add(c); tri.Add(d); }
        }
    }
}
