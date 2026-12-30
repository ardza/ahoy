using UnityEngine;
using UnityEngine.Rendering;

namespace Ahoy
{
    /// <summary>
    /// The sheet of water that leaps up round something heavy as it breaks the surface, and the ring of foam it leaves there.
    /// A few of them, made once and used in turn; AhoyCrown.hlsl moves and tears them, so a crown costs nothing here but its age.
    /// </summary>
    sealed class Crown
    {
        internal const float Falls = 18f, Lasts = 0.95f;
        const int Most = 4, Round = 120, High = 10; const float RingLasts = 2.4f;
        static readonly int Where = Shader.PropertyToID("_Where"), Push = Shader.PropertyToID("_Push"), Ring = Shader.PropertyToID("_Ring"), Rings = Shader.PropertyToID("_AhoyRings");
        static readonly Crown[] all = new Crown[Most]; static readonly Vector4[] rings = new Vector4[2]; static readonly float[] since = new float[2], size = new float[2], thick = new float[2];
        static Mesh sheet; static int next, nextRing; static bool ready, foams;

        MeshRenderer shown; Material water; Vector4 push; float age;

        internal static void Begin(Transform parent)
        {
            Clear(); ready = LookAssets.Crown != null; if (!ready) return;
            if (sheet == null) sheet = Grid();
            for (int i = 0; i < Most; i++)
            {
                var go = new GameObject("Crown"); go.transform.SetParent(parent, false); go.AddComponent<MeshFilter>().sharedMesh = sheet;
                var c = all[i] = new Crown { shown = go.AddComponent<MeshRenderer>(), water = LookAssets.Make(LookAssets.Crown, "Crown") };
                c.shown.sharedMaterial = c.water; c.shown.shadowCastingMode = ShadowCastingMode.Off; c.shown.receiveShadows = false; c.shown.enabled = false;
            }
        }

        internal static void End() { Clear(); for (int i = 0; i < Most; i++) if (all[i] != null) { Object.Destroy(all[i].water); all[i] = null; } ready = false; }

        internal static void Clear()
        {
            for (int i = 0; i < Most; i++) if (all[i] != null && all[i].shown != null) all[i].shown.enabled = false;
            since[0] = since[1] = RingLasts; rings[0] = rings[1] = Vector4.zero; foams = false; Shader.SetGlobalVectorArray(Rings, rings);
        }

        /// pos in ship space; at, go and axis are the same in sea space, x and z.
        internal static void Throw(Vector3 pos, Vector2 at, float big, float own, Vector2 go, Vector2 axis, float half, float across)
        {
            if (!ready) return;
            var c = all[next]; next = (next + 1) % Most;
            c.water.SetVector(Where, new Vector4(at.x, at.y, big, own)); c.water.SetVector(Ring, new Vector4(axis.x, axis.y, half, across));
            c.push = new Vector4(go.x, go.y, 0f, 0f); c.age = 0f; c.water.SetVector(Push, c.push); c.shown.transform.position = pos; c.shown.enabled = true;
            since[nextRing] += 0.5f; nextRing ^= 1; thick[nextRing] = Mathf.Clamp01(0.45f + 0.25f * big); since[nextRing] = 0f; size[nextRing] = (half + across) * 0.5f + 0.2f * big; rings[nextRing] = new Vector4(at.x, at.y, 0f, 0f); foams = true;
        }

        internal static void Tick(float dt)
        {
            if (!ready) return;
            for (int i = 0; i < Most; i++)
            {
                var c = all[i]; if (!c.shown.enabled) continue;
                c.age += dt; if (c.age > Lasts) { c.shown.enabled = false; continue; }
                c.push.w = c.age; c.water.SetVector(Push, c.push);
            }
            if (!foams) return;
            foams = false;
            for (int i = 0; i < 2; i++)
            {
                since[i] += dt; float t = Mathf.Clamp01(since[i] / RingLasts); if (t < 1f) foams = true;
                rings[i].z = size[i] * (0.65f + 1.1f * (1f - (1f - t) * (1f - t))); rings[i].w = t >= 1f ? 0f : Mathf.Clamp01(since[i] * 8f) * (1f - t) * thick[i];
            }
            Shader.SetGlobalVectorArray(Rings, rings);
        }

        /// How far the ring throws at this angle, as in AhoyCrown.hlsl.
        internal static float Finger(float a, float own) => Mathf.Clamp01(0.46f + 0.20f * Mathf.Sin(a * 3f + own * 5.1f) + 0.18f * Mathf.Sin(a * 7f + own * 9.7f) + 0.12f * Mathf.Sin(a * 13f + own * 3.3f) + 0.07f * Mathf.Sin(a * 23f + own * 7.9f));

        static Mesh Grid()
        {
            int row = Round + 1; var v = new Vector3[row * (High + 1) * 2]; var t = new int[Round * High * 12]; int k = 0;
            for (int l = 0; l < 2; l++)
                for (int y = 0; y <= High; y++)
                    for (int x = 0; x <= Round; x++)
                    {
                        int a = (l * (High + 1) + y) * row + x; v[a] = new Vector3((float)x / Round, (float)y / High, l);
                        if (x == Round || y == High) continue;
                        t[k++] = a; t[k++] = a + row; t[k++] = a + 1; t[k++] = a + 1; t[k++] = a + row; t[k++] = a + row + 1;
                    }
            return new Mesh { name = "Crown", hideFlags = HideFlags.DontSave, vertices = v, triangles = t, bounds = new Bounds(new Vector3(0f, 1f, 0f), new Vector3(9f, 7f, 9f)) };
        }
    }
}
