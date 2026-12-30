using UnityEngine;
using UnityEngine.Rendering;

namespace Ahoy.AtSea
{
    /// <summary>
    /// The water of the spring, in the creek's own paint: what lies in the channel of the slab, the trickle off its lip, the pool, and what
    /// runs out of the notch in front. Where there is a creek, that ends on the creek's first edge; anywhere else it sinks into the ground.
    /// The measures are those of the model, tools/art/island/spring.py. The mesh begins where the trickle lands, which is where its rings start.
    /// </summary>
    sealed class SpringWater : MonoBehaviour
    {
        internal const float Level = 0.17f, Out = 1.09f; const float Notch = 0.17f, Under = 0.035f;
        static readonly Vector3 Lip = new Vector3(0.02f, 0.455f, -0.585f), Lands = new Vector3(0.02f, Level, -0.47f);
        /// How far the still water reaches from the middle, every nine degrees from +Z towards +X. The first is the notch.
        static readonly float[] Rim = { 1.105f, 1.087f, 0.751f, 0.732f, 0.759f, 0.781f, 0.769f, 0.754f, 0.760f, 0.759f, 0.722f, 0.673f, 0.669f, 0.712f, 0.744f, 0.738f, 0.729f, 0.744f, 0.761f, 0.745f, 0.729f, 0.753f, 0.806f, 0.822f, 0.790f, 0.752f, 0.747f, 0.745f, 0.719f, 0.698f, 0.717f, 0.756f, 0.753f, 0.709f, 0.686f, 0.704f, 0.729f, 0.733f, 0.740f, 1.056f };
        Mesh mesh;

        public static void Create(IslandShape shape, IslandProp spring, Transform stones)
        {
            var d = Build(shape, spring); var go = new GameObject("Spring water"); go.transform.SetParent(stones, false); go.transform.localPosition = Lands;
            var m = new Mesh { name = "Spring water", vertices = d.V, normals = d.N, uv = d.Uv, triangles = d.T }; m.RecalculateBounds(); go.AddComponent<SpringWater>().mesh = m;
            go.AddComponent<MeshFilter>().sharedMesh = m; var r = go.AddComponent<MeshRenderer>(); r.shadowCastingMode = ShadowCastingMode.Off; r.sharedMaterial = GroundLook.Stream();
        }

        void OnDestroy() { if (mesh != null) Destroy(mesh); }

        /// Only sums, so that they can be checked without a picture. Counted from where the trickle lands, in the stones' own space.
        internal static MeshData Build(IslandShape shape, IslandProp spring)
        {
            const int across = 4, down = 6, head = 3, bank = 12, falls = 9, round = 6, slab = 3; int rim = Rim.Length, w = across + 1; bool creek = shape.Stream != null;
            int pool = 0, run = pool + rim + 1, fall = run + (down + 1) * w, top = fall + (falls + 1) * (round + 1), sheet = top + slab * 2, all = sheet + (creek ? (head + 1) * (bank + 1) : 0);
            var o = new MeshData { V = new Vector3[all], N = new Vector3[all], Uv = new Vector2[all], T = new int[(rim + down * across * 2 + falls * round * 2 + (slab - 1) * 2 + (creek ? head * bank * 2 : 0)) * 3] }; int t = 0;
            void Quad(int a, int b, int c, int d) { o.T[t++] = a; o.T[t++] = b; o.T[t++] = c; o.T[t++] = c; o.T[t++] = b; o.T[t++] = d; }
            void Put(int i, Vector3 v, Vector3 n, float x, float y) { o.V[i] = v - Lands; o.N[i] = n; o.Uv[i] = new Vector2(x, y); }

            // The still water, a little in under the stones all round but at the notch, where the running water joins it.
            Put(pool + rim, new Vector3(0f, Level, 0f), Vector3.up, -1f, 0f);
            for (int i = 0; i < rim; i++)
            {
                float a = i * Mathf.PI * 2f / rim; bool open = i == 0 || i == 1 || i == rim - 1; float r = open ? NotchIn / Mathf.Max(Mathf.Cos(a), 0.5f) : Rim[i] + Under;
                Put(pool + i, new Vector3(Mathf.Sin(a) * r, Level, Mathf.Cos(a) * r), Vector3.up, -1f, 0f); o.T[t++] = pool + rim; o.T[t++] = pool + i; o.T[t++] = pool + (i + 1) % rim;
            }

            // The creek's own water, carried back round the stones to where the ground stops it. Its first row is the creek's first edge.
            var turn = Quaternion.Euler(0f, spring.Yaw, 0f); var back = Quaternion.Inverse(turn); Vector3 Here(Vector3 island) => back * (island - spring.At) * (1f / spring.Scale);
            float land;
            if (creek)
            {
                var p = shape.Stream.P; float dx = p[1].x - p[0].x, dz = p[1].z - p[0].z, l = Mathf.Max(0.001f, Mathf.Sqrt(dx * dx + dz * dz)); dx /= l; dz /= l; float y = GreensPlan.Head(shape);
                for (int k = 0; k <= bank; k++)
                {
                    float u = 0.5f - 0.5f * Mathf.Cos(k * Mathf.PI / bank), side = (u * 2f - 1f) * GreensPlan.WaterHalf, x = p[0].x + dz * side, z = p[0].z - dx * side, far = Mathf.Sqrt(Mathf.Max(0f, GreensPlan.WaterHalf * GreensPlan.WaterHalf - side * side));
                    // Not into the basin: as far as a ring in the thick of its rim.
                    float mx = x - spring.At.x, mz = z - spring.At.z, along = mx * dx + mz * dz, gap = along * along - (mx * mx + mz * mz - Ring * Ring); if (gap > 0f) far = Mathf.Min(far, Mathf.Max(0f, along - Mathf.Sqrt(gap)));
                    for (int i = 0; i <= head; i++)
                    {
                        float d = far * i / head; Put(sheet + i * (bank + 1) + k, Here(new Vector3(x - dx * d, y, z - dz * d)), Vector3.up, u, -d);
                        if (i < head && k < bank) { int at = sheet + i * (bank + 1) + k; Quad(at, at + 1, at + bank + 1, at + bank + 2); }
                    }
                }
                land = (y - spring.At.y) / spring.Scale - 0.015f;
            }
            else { var g = spring.At + turn * new Vector3(0f, 0f, Out + 0.4f) * spring.Scale; land = Mathf.Min(Level - 0.10f, (shape.Height(g.x, g.z) - spring.At.y) / spring.Scale - 0.06f); }

            // Out through the notch and down: into the creek, or away into the ground.
            float half = Mathf.Tan(Mathf.PI * 2f / rim) * NotchIn;
            for (int i = 0; i <= down; i++)
                for (int k = 0; k < w; k++)
                {
                    // Level as far as the outer edge of the rim, between its two stones, and only then does it fall and widen a little.
                    float u = k / (float)across, m = u * 2f - 1f; Vector3 v, n = Vector3.up;
                    if (i <= 2) v = new Vector3(m * Mathf.Lerp(half, Notch, i * 0.5f), Level - 0.004f * i, Mathf.Lerp(NotchIn, Out, i * 0.5f));
                    else { float s = (i - 2f) / (down - 2f), tall = Level - 0.008f - land; v = new Vector3(m * Mathf.Lerp(Notch, 0.27f, s), Level - 0.008f - tall * s * s * (3f - 2f * s), Out + 0.4f * s); n = new Vector3(0f, 0.4f, tall * 6f * s * (1f - s)).normalized; }
                    Put(run + i * w + k, v, n, u, v.z - NotchIn);
                    if (i < down && k < across) { int at = run + i * w + k; Quad(at, at + w, at + 1, at + w + 1); }
                }

            // Off the lip in a curve, drawn thinner the faster it goes.
            float drop = Lip.y + 0.012f - (Lands.y - 0.012f);
            for (int i = 0; i <= falls; i++)
            {
                float s = i / (float)falls; var mid = new Vector3(Lip.x, Lip.y + 0.012f - drop * s * s, Mathf.Lerp(Lip.z - 0.006f, Lands.z, s)); float wide = Mathf.Lerp(0.052f, 0.020f, Mathf.Sqrt(s)), thick = Mathf.Lerp(0.010f, 0.014f, s);
                for (int k = 0; k <= round; k++)
                {
                    float a = k * Mathf.PI * 2f / round; Put(fall + i * (round + 1) + k, mid + new Vector3(Mathf.Sin(a) * wide, 0f, Mathf.Cos(a) * thick), new Vector3(Mathf.Sin(a), 0.1f, Mathf.Cos(a) * 1.5f).normalized, 2f + k / (float)round, drop * s * s);
                    if (i < falls && k < round) { int at = fall + i * (round + 1) + k; Quad(at, at + round + 1, at + 1, at + round + 2); }
                }
            }

            // And what comes to the lip, in the channel of the slab.
            for (int i = 0; i < slab; i++)
                for (int k = 0; k < 2; k++)
                {
                    float z = Mathf.Lerp(-0.92f, Lip.z, i / (slab - 1f)); Put(top + i * 2 + k, new Vector3(Lip.x + (k - 0.5f) * 0.17f, Lip.y + 0.016f - (z - Lip.z) * 0.10f, z), Vector3.up, k, z);
                    if (i + 1 < slab && k == 0) { int at = top + i * 2; Quad(at, at + 2, at + 1, at + 3); }
                }
            return o;
        }
        /// Where the pool ends and the running water begins, on the way out.
        const float NotchIn = 0.74f, Ring = 0.98f;
    }
}
