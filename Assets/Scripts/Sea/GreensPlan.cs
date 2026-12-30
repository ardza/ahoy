using System.Collections.Generic;
using UnityEngine;

namespace Ahoy.AtSea
{
    /// <summary>
    /// How the plants and rocks of the bigger island are drawn: many of a kind at once, in square patches that are left out when they are
    /// far off or out of the picture. Only the sums; IslandGreens does the drawing.
    /// </summary>
    public sealed class GreensPlan
    {
        /// Model: its name. Instead: what stands there until that one is made. Far: metres at which it is gone; it fades over the last Fade of them.
        /// Shade: how near it still throws a shadow. Reach: how far it extends from its foot, at scale 1.
        public readonly struct Kind
        {
            public readonly string Model, Instead; public readonly float Far, Fade, Shade, Patch, Reach;
            public Kind(string model, string instead, float far, float fade, float shade, float patch, float reach) { Model = model; Instead = instead; Far = far; Fade = fade; Shade = shade; Patch = patch; Reach = reach; }
        }
        /// Tall things make the outline of the island, so they are never left out for being far away.
        public const float Always = 1e5f;
        public static readonly Kind[] Kinds =
        {
            new Kind("isle_palm", null, Always, 0f, 42f, 24f, 8f), new Kind("isle_palm_bent", null, Always, 0f, 42f, 24f, 8f), new Kind("isle_jungle_tree", "isle_palm", Always, 0f, 42f, 24f, 9.5f),
            new Kind("isle_jungle_tree_b", "isle_jungle_tree", Always, 0f, 42f, 24f, 12.5f), new Kind("isle_jungle_tree_c", "isle_jungle_tree", Always, 0f, 42f, 24f, 9.5f),
            new Kind("isle_boulder", null, 170f, 20f, 36f, 32f, 1.2f), new Kind("isle_bush", null, 62f, 12f, 20f, 16f, 1.3f), new Kind("isle_fern", null, 54f, 12f, 14f, 16f, 1.2f),
            new Kind("isle_bigleaf", "isle_fern", 62f, 12f, 20f, 16f, 2f), new Kind("isle_tallgrass", "isle_grass", 36f, 10f, 0f, 18f, 1.7f),
            new Kind("isle_tallgrass_b", "isle_tallgrass", 36f, 10f, 0f, 18f, 1.7f), new Kind("isle_tallgrass_c", "isle_tallgrass", 36f, 10f, 0f, 18f, 1.7f),
        };
        public static int KindOf(string model) { for (int i = 0; i < Kinds.Length; i++) if (Kinds[i].Model == model) return i; return -1; }

        /// Plants of one kind that stand close together. First and Count: where they are in Order.
        public struct Patch { public int Kind, First, Count; public Vector3 Low, High; }
        public readonly List<IslandProp> All = new List<IslandProp>();
        public readonly List<Patch> Patches = new List<Patch>();
        /// No more than this in one call: what the graphics take at once.
        public const int Most = 450;

        public GreensPlan(IslandShape shape)
        {
            var by = new SortedDictionary<long, List<IslandProp>>();
            void Sort(List<IslandProp> l) { foreach (var p in l) { int k = KindOf(p.Name); if (k < 0) continue; float s = Kinds[k].Patch; long key = ((long)k << 40) + ((long)(Mathf.FloorToInt(p.At.z / s) + 512) << 20) + (Mathf.FloorToInt(p.At.x / s) + 512); if (!by.TryGetValue(key, out var q)) by[key] = q = new List<IslandProp>(); q.Add(p); } }
            Sort(shape.Props); Sort(shape.TallGrass());
            foreach (var e in by)
                for (int from = 0; from < e.Value.Count; from += Most)
                {
                    int k = (int)(e.Key >> 40), n = Mathf.Min(Most, e.Value.Count - from); var lo = new Vector3(1e6f, 1e6f, 1e6f); var hi = lo * -1f;
                    for (int i = from; i < from + n; i++)
                    {
                        var p = e.Value[i]; float r = Kinds[k].Reach * p.Scale; bool tall = Kinds[k].Far >= Always; float wide = tall ? r * 0.55f : r;
                        lo = new Vector3(Mathf.Min(lo.x, p.At.x - wide), Mathf.Min(lo.y, p.At.y - 0.6f), Mathf.Min(lo.z, p.At.z - wide)); hi = new Vector3(Mathf.Max(hi.x, p.At.x + wide), Mathf.Max(hi.y, p.At.y + r), Mathf.Max(hi.z, p.At.z + wide)); All.Add(p);
                    }
                    Patches.Add(new Patch { Kind = k, First = All.Count - n, Count = n, Low = lo, High = hi });
                }
        }

        /// How far this place is from the patch; 0 inside it.
        public static float Off(in Patch p, Vector3 eye)
        {
            float x = Mathf.Max(0f, Mathf.Max(p.Low.x - eye.x, eye.x - p.High.x)), y = Mathf.Max(0f, Mathf.Max(p.Low.y - eye.y, eye.y - p.High.y)), z = Mathf.Max(0f, Mathf.Max(p.Low.z - eye.z, eye.z - p.High.z));
            return Mathf.Sqrt(x * x + y * y + z * z);
        }

        /// 0: not drawn. 1: drawn. 2: drawn, and throws a shadow. Whatever may throw one into the picture counts, even from behind the eye.
        /// sides: the planes of the picture as (inward normal, distance), in the island's own space.
        public static int Shows(in Patch p, Vector3 eye, Vector4[] sides)
        {
            float off = Off(p, eye); var k = Kinds[p.Kind]; if (off > k.Far) return 0;
            if (off < k.Shade) return 2;
            for (int i = 0; i < sides.Length; i++)
            {
                var s = sides[i]; float x = s.x > 0f ? p.High.x : p.Low.x, y = s.y > 0f ? p.High.y : p.Low.y, z = s.z > 0f ? p.High.z : p.Low.z;
                if (s.x * x + s.y * y + s.z * z + s.w < 0f) return 0;
            }
            return 1;
        }

        /// The four sides of what an eye sees. forward, up and right are unit; tall and wide: half the picture at one metre.
        public static void Sides(Vector3 eye, Vector3 forward, Vector3 up, Vector3 right, float tall, float wide, Vector4[] into)
        {
            Side(0, forward * wide + right); Side(1, forward * wide - right); Side(2, forward * tall + up); Side(3, forward * tall - up);
            void Side(int i, Vector3 n) { n = n / n.magnitude; into[i] = new Vector4(n.x, n.y, n.z, -(n.x * eye.x + n.y * eye.y + n.z * eye.z)); }
        }

        /// <summary>The water of a stream as a ribbon: x of Uv across it, 0..1; y metres down from the spring. Its edges run in under the banks.</summary>
        public static MeshData Water(IslandShape s)
        {
            const float half = 1.5f; const int across = 4; if (s.Stream == null) return null; var p = s.Stream.P; int n = p.Length, w = across + 1; float gone = 0f;
            var o = new MeshData { V = new Vector3[n * w], N = new Vector3[n * w], C = new Color[n * w], Mask = new Vector4[n * w], Uv = new Vector2[n * w], T = new int[(n - 1) * across * 6] }; int t = 0;
            for (int i = 0; i < n; i++)
            {
                var a = p[Mathf.Max(0, i - 1)]; var b = p[Mathf.Min(n - 1, i + 1)]; float dx = b.x - a.x, dz = b.z - a.z, l = Mathf.Max(0.001f, Mathf.Sqrt(dx * dx + dz * dz)); if (i > 0) gone += (p[i] - p[i - 1]).magnitude;
                for (int k = 0; k < w; k++)
                {
                    float u = k / (float)across, side = (u * 2f - 1f) * half; int at = i * w + k;
                    o.V[at] = new Vector3(p[i].x + dz / l * side, p[i].y + IslandShape.StreamFull, p[i].z - dx / l * side); o.N[at] = Vector3.up; o.C[at] = new Color(1f, 1f, 1f, 1f); o.Uv[at] = new Vector2(u, gone);
                    if (i + 1 < n && k < across) { o.T[t++] = at; o.T[t++] = at + w; o.T[t++] = at + 1; o.T[t++] = at + 1; o.T[t++] = at + w; o.T[t++] = at + w + 1; }
                }
            }
            return o;
        }
    }
}
