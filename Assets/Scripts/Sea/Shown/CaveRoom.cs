using UnityEngine;
using UnityEngine.Rendering;

namespace Ahoy.AtSea
{
    /// What the cave needs while it is there: the water of its pool, which breathes with the sea, and the camera's word that this is indoors.
    sealed class CaveRoom : MonoBehaviour
    {
        /// Beyond this from the middle of the cave its rock isn't drawn: there is a hill round it.
        const float Seen = 60f;

        CavePlan plan; Transform water; Mesh mesh; Renderer rock; System.Func<Vector3, float> indoors, sand;

        /// rock: the inside of the cave, as it is drawn.
        public static void Create(CavePlan plan, Transform ground, Renderer rock)
        {
            var c = new GameObject("Cave room").AddComponent<CaveRoom>(); c.transform.SetParent(ground, false); c.plan = plan; c.rock = rock;
            // A little wider than the pool: it runs in under the strand all round.
            const int n = 28; float r = plan.PoolR + 1.4f; var v = new Vector3[n + 1]; var up = new Vector3[n + 1]; var uv = new Vector2[n + 1]; var t = new int[n * 3];
            for (int i = 0; i <= n; i++) { float a = i * Mathf.PI * 2f / n; v[i] = i == n ? Vector3.zero : new Vector3(Mathf.Sin(a) * r, 0f, Mathf.Cos(a) * r); up[i] = Vector3.up; uv[i] = new Vector2(0.5f + v[i].x / r * 0.45f, v[i].z); if (i < n) { t[i * 3] = n; t[i * 3 + 1] = i; t[i * 3 + 2] = (i + 1) % n; } }
            c.mesh = new Mesh { name = "Pool", vertices = v, normals = up, uv = uv, triangles = t }; var go = new GameObject("Pool"); c.water = go.transform; c.water.SetParent(c.transform, false); c.water.localPosition = plan.Pool;
            go.AddComponent<MeshFilter>().sharedMesh = c.mesh; var shown = go.AddComponent<MeshRenderer>(); shown.shadowCastingMode = ShadowCastingMode.Off; shown.sharedMaterial = GroundLook.Stream();
            c.Heard();
        }

        /// Lapping, and drops into it. The plan comes just after the first OnEnable.
        void Heard() { if (plan != null) Audio.Cave.Pool(transform.TransformPoint(plan.Pool), plan.PoolR); }
        void OnEnable() { ShipProbe.Cave = indoors ??= p => plan.Indoors(transform.InverseTransformPoint(p)); ShipProbe.CaveSand = sand ??= p => plan.Sand(transform.InverseTransformPoint(p)); Heard(); }
        void OnDisable() { Audio.Cave.Gone(); if (ShipProbe.Cave == indoors) ShipProbe.Cave = null; if (ShipProbe.CaveSand == sand) ShipProbe.CaveSand = null; }
        void OnDestroy() { if (mesh != null) Destroy(mesh); }

        void LateUpdate()
        {
            var at = water.position; at.y = ShipMotion.SeaLevel + ShipMotion.WaveHeight(at.x, at.z, ShipMotion.SeaTime); water.position = at;
            var eye = Links.Camera; if (rock != null && eye != null) rock.enabled = (transform.InverseTransformPoint(eye.transform.position) - plan.Chamber).sqrMagnitude < Seen * Seen;
        }
    }
}
