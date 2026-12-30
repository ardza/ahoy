using UnityEngine;
using UnityEngine.Rendering;

namespace Ahoy.AtSea
{
    /// <summary>
    /// Daylight in the cave: how much of it is left where (AhoyCave.hlsl), the column of it under the crack, and eyes growing used to the dark.
    /// The rock knows how deep it lies from its mesh; captains, crew and things read it off a small map made here, half a row a frame.
    /// </summary>
    public sealed class CaveLight : MonoBehaviour
    {
        const int Map = 64, Bits = 2;
        static readonly int Cave = Shader.PropertyToID("_AhoyCave"), Box = Shader.PropertyToID("_AhoyCaveBox"), Tex = Shader.PropertyToID("_AhoyCaveTex"), Crack = Shader.PropertyToID("_AhoyCaveCrack"), Beam = Shader.PropertyToID("_AhoyCaveBeam");
        static CaveLight told;

        /// 0 in the open .. 1 used to the dark.
        public static float Eye { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { told = null; Eye = 0f; Shader.SetGlobalVector(Box, Vector4.zero); Shader.SetGlobalVector(Crack, Vector4.zero); }

        CavePlan plan; Texture2D map; Mesh column; Material air; Renderer shown; ushort[] pixels = new ushort[Map * Map * 2]; int some; Vector3 fall; float drop;

        /// Once the island's ground is made; does nothing where there is no cave. Goes when the ground does.
        public static void Create(IslandShape shape, Transform ground)
        {
            if (shape.Under == null) return;
            var go = new GameObject("Cave light"); go.transform.SetParent(ground, false); go.AddComponent<CaveLight>().Begin(shape.Under);
        }

        void Begin(CavePlan p)
        {
            plan = p; fall = (p.Crack - p.CrackTop).normalized;
            var at = p.Crack; for (int i = 0; i < 40 && at.y > p.Floor(at.x, at.z); i++) at += fall * 0.2f; drop = (at - p.Crack).magnitude;
            if (LookAssets.Shaft == null) return;
            // A box about the column. The shader finds the lit air inside it, so it needn't fit.
            float wide = (p.CrackR + 0.055f * drop) * 1.35f; var side = Vector3.Cross(fall, Vector3.right).normalized; var other = Vector3.Cross(fall, side); var v = new Vector3[8];
            for (int i = 0; i < 8; i++) v[i] = p.Crack + fall * ((i & 4) == 0 ? -1.5f : drop + 0.3f) + side * ((i & 1) == 0 ? -wide : wide) + other * ((i & 2) == 0 ? -wide : wide);
            column = new Mesh { name = "Daylight", hideFlags = HideFlags.DontSave, vertices = v, triangles = Outward(v, new[] { 0, 1, 3, 0, 3, 2, 4, 5, 7, 4, 7, 6, 0, 1, 5, 0, 5, 4, 2, 3, 7, 2, 7, 6, 0, 2, 6, 0, 6, 4, 1, 3, 7, 1, 7, 5 }) }; column.RecalculateBounds();
            air = LookAssets.Make(LookAssets.Shaft, "Daylight");
            gameObject.AddComponent<MeshFilter>().sharedMesh = column; shown = gameObject.AddComponent<MeshRenderer>(); shown.sharedMaterial = air; shown.shadowCastingMode = ShadowCastingMode.Off; shown.receiveShadows = false; shown.enabled = false;
        }

        static int[] Outward(Vector3[] v, int[] t)
        {
            var mid = Vector3.zero; foreach (var p in v) mid += p / v.Length;
            for (int i = 0; i < t.Length; i += 3)
                if (Vector3.Dot(Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]), v[t[i]] - mid) < 0f) (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]);
            return t;
        }

        Vector2 Wide => new Vector2(plan.High.x - plan.Low.x, plan.High.z - plan.Low.z);

        /// How deep each place lies, a metre above its floor, and how high the roof is over it.
        void Some(int n)
        {
            var w = Wide; int y = n / Bits; float z = plan.Low.z + (y + 0.5f) / Map * w.y;
            for (int x = n % Bits * (Map / Bits), to = x + Map / Bits; x < to; x++)
            {
                var p = new Vector3(plan.Low.x + (x + 0.5f) / Map * w.x, 0f, z); float deep = 0f, roof = -50f;
                if (plan.Near(p.x, p.z))
                {
                    p.y = plan.Floor(p.x, p.z) + 1f; deep = plan.Deep(p); roof = p.y + 0.5f;
                    for (int i = 0; i < 12 && plan.Rock(new Vector3(p.x, roof, p.z)) < 0f; i++) roof += 0.5f;
                }
                int o = (y * Map + x) * 2; pixels[o] = Mathf.FloatToHalf(deep); pixels[o + 1] = Mathf.FloatToHalf(roof);
            }
        }

        void Update()
        {
            if (plan == null) return;
            if (some < Map * Bits) { Some(some++); return; }
            if (map == null)
            {
                map = new Texture2D(Map, Map, UnityEngine.Experimental.Rendering.GraphicsFormat.R16G16_SFloat, UnityEngine.Experimental.Rendering.TextureCreationFlags.None) { name = "Cave", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
                map.SetPixelData(pixels, 0); map.Apply(false, true); pixels = null;
            }
            var cam = Links.Camera; if (cam == null) return;
            var local = transform.InverseTransformPoint(cam.transform.position); bool near = local.x > plan.Low.x - 25f && local.x < plan.High.x + 25f && local.z > plan.Low.z - 25f && local.z < plan.High.z + 25f;
            if (near) Tell(); else if (told == this) Quiet();
            if (shown != null && shown.enabled != near) shown.enabled = near;
            if (told == this) { float deep = Mathf.Clamp01(plan.Deep(local) * 1.3f - 0.3f); Eye = Mathf.MoveTowards(Eye, deep, Time.deltaTime * (deep > Eye ? 0.45f : 0.9f)); }
        }

        void Tell()
        {
            told = this; var o = transform.position; float a = transform.eulerAngles.y * Mathf.Deg2Rad; var w = Wide; var c = transform.TransformPoint(plan.Crack); var d = transform.TransformDirection(fall);
            Shader.SetGlobalTexture(Tex, map); Shader.SetGlobalVector(Cave, new Vector4(o.x, o.z, Mathf.Cos(a), Mathf.Sin(a))); Shader.SetGlobalVector(Box, new Vector4(plan.Low.x, plan.Low.z, 1f / w.x, 1f / w.y));
            Shader.SetGlobalVector(Crack, new Vector4(c.x, c.y, c.z, plan.CrackR)); Shader.SetGlobalVector(Beam, new Vector4(d.x, d.y, d.z, drop));
        }

        void Quiet() { told = null; Eye = 0f; Shader.SetGlobalVector(Box, Vector4.zero); Shader.SetGlobalVector(Crack, Vector4.zero); Shader.SetGlobalTexture(Tex, Texture2D.blackTexture); }

        void OnDisable() { if (told == this) Quiet(); }
        void OnDestroy() { if (map != null) Destroy(map); if (column != null) Destroy(column); if (air != null) Destroy(air); }
    }
}
