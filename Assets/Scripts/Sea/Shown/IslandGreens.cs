using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ahoy.AtSea
{
    /// <summary>
    /// Draws what grows on the bigger island and its boulders, hundreds of a kind with a handful of calls, and the water of its stream.
    /// There are no objects for them, only posts to walk into. Which and where: GreensPlan. Made by IslandView, in small bites.
    /// </summary>
    [DefaultExecutionOrder(900)]
    public sealed class IslandGreens : MonoBehaviour
    {
        /// How much is drawn just now, for the line readout: calls for the picture, calls for shadows (each once for every ring of them), triangles.
        public static int Calls { get; private set; }
        public static int ShadowCalls { get; private set; }
        public static int Triangles { get; private set; }

        sealed class Part { public Mesh Mesh; public Material Paint; public Matrix4x4 At; public int Sub, Triangles; }
        IslandShape shape; Task<GreensPlan> work; GreensPlan plan; Part[][] parts, low; Matrix4x4[][] places; int kind, patch, post; bool ready;
        Matrix4x4[] full; readonly Vector4[] sides = new Vector4[4]; readonly List<Object> made = new List<Object>(); Camera eye; GameObject posts;

        /// Whether this kind of thing is drawn here rather than stood up as an object of its own.
        public static bool Draws(string model) => GreensPlan.KindOf(model) >= 0;

        public static IslandGreens Create(IslandShape shape, Transform island)
        {
            var g = new GameObject("Greens").AddComponent<IslandGreens>(); g.transform.SetParent(island, false); g.shape = shape;
            g.work = Task.Run(() => new GreensPlan(shape)); return g; // nothing but sums, so another core can do them
        }

        /// A little more; false when it is all there, or when there is nothing to do but wait.
        public bool Work()
        {
            if (ready) return false;
            if (plan == null)
            {
                if (!work.IsCompleted) return false;
                if (work.IsFaulted) { Debug.LogException(work.Exception); ready = true; plan = null; return false; }
                plan = work.Result; parts = new Part[GreensPlan.Kinds.Length][]; low = new Part[parts.Length][]; places = new Matrix4x4[plan.Patches.Count][]; posts = new GameObject("Posts"); posts.transform.SetParent(transform, false); return true;
            }
            if (kind < parts.Length * 2)
            {
                int n = kind / 2; var k = GreensPlan.Kinds[n]; if (kind++ % 2 == 0) parts[n] = Parts(k, k.Model, k.Instead); else { low[n] = k.Low != null ? Parts(k, k.Low, null) : null; if (low[n] == null || low[n].Length == 0) low[n] = parts[n]; }
                return true;
            }
            if (patch < places.Length)
            {
                var p = plan.Patches[patch]; var l = places[patch] = new Matrix4x4[p.Count]; var here = transform.localToWorldMatrix;
                for (int i = 0; i < l.Length; i++) { var o = plan.All[p.First + i]; l[i] = here * Matrix4x4.TRS(o.At, Quaternion.Euler(0f, o.Yaw, 0f), Vector3.one * o.Scale); }
                patch++; return true;
            }
            for (int n = 0; n < 16 && post < plan.All.Count; n++, post++)
            {
                var o = plan.All[post]; float thick = o.Name == "isle_boulder" ? 0.7f * o.Scale : o.Name == "isle_palm" || o.Name == "isle_palm_bent" ? 0.3f * o.Scale : IslandShape.Post(o); if (thick <= 0f) continue;
                float high = o.Name == "isle_boulder" ? Mathf.Max(1.1f * o.Scale, 2f * thick) : 5f; var c = posts.AddComponent<CapsuleCollider>(); c.radius = thick; c.height = high; c.center = o.At + Vector3.up * (high * 0.5f);
            }
            if (post < plan.All.Count) return true;
            Stream(); ready = true; return true;
        }
        /// Everything stands: nobody can walk through a tree any more.
        public bool Ready => ready;

        Part[] Parts(GreensPlan.Kind k, string name, string instead)
        {
            var model = Resources.Load<GameObject>("Models/" + name); if (model == null && instead != null) model = Resources.Load<GameObject>("Models/" + instead);
            var l = new List<Part>(); if (model == null) return l.ToArray();
            foreach (var f in model.GetComponentsInChildren<MeshFilter>(true))
            {
                var r = f.GetComponent<MeshRenderer>(); if (r == null || f.sharedMesh == null) continue;
                for (int i = 0; i < f.sharedMesh.subMeshCount; i++)
                {
                    var from = r.sharedMaterials[Mathf.Min(i, r.sharedMaterials.Length - 1)]; if (from == null) continue;
                    var m = new Material(from) { name = k.Model + " (many)", enableInstancing = true }; made.Add(m);
                    if (k.Far < GreensPlan.Always && m.HasProperty("_FadeTo")) { m.SetFloat("_FadeFrom", k.Far - k.Fade); m.SetFloat("_FadeTo", k.Far); }
                    l.Add(new Part { Mesh = f.sharedMesh, Paint = m, Sub = i, At = model.transform.worldToLocalMatrix * f.transform.localToWorldMatrix, Triangles = (int)f.sharedMesh.GetIndexCount(i) / 3 });
                }
            }
            return l.ToArray();
        }

        void Stream()
        {
            var d = GreensPlan.Water(shape); if (d == null) return;
            var m = new Mesh { name = "Stream" }; made.Add(m); m.SetVertices(d.V); m.SetNormals(d.N); m.SetColors(d.C); m.SetUVs(0, d.Uv); m.SetTriangles(d.T, 0); m.RecalculateBounds(); m.UploadMeshData(true);
            var go = new GameObject("Stream"); go.transform.SetParent(transform, false); go.AddComponent<MeshFilter>().sharedMesh = m;
            var r = go.AddComponent<MeshRenderer>(); r.shadowCastingMode = ShadowCastingMode.Off; r.sharedMaterial = GroundLook.Stream();
        }

        // The island never moves once it is placed, so where each plant stands is worked out once.
        void LateUpdate()
        {
            Calls = ShadowCalls = Triangles = 0; if (!ready || plan == null) return;
            if (eye == null || !eye.isActiveAndEnabled) eye = Camera.main; if (eye == null) return;
            var t = eye.transform; var at = transform.InverseTransformPoint(t.position); float tall = Mathf.Tan(eye.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.06f; // a little more than is seen: the camera may still turn this frame
            GreensPlan.Sides(at, transform.InverseTransformDirection(t.forward), transform.InverseTransformDirection(t.up), transform.InverseTransformDirection(t.right), tall, tall * eye.aspect, sides);
            for (int i = 0; i < places.Length; i++)
            {
                var p = plan.Patches[i]; int shows = GreensPlan.Shows(p, at, sides); if (shows == 0) continue;
                var bounds = new Bounds(transform.TransformPoint((p.Low + p.High) * 0.5f), Vector3.one * (p.High - p.Low).magnitude);
                foreach (var part in (GreensPlan.Off(p, at) > GreensPlan.LowAt ? low : parts)[p.Kind])
                {
                    var q = new RenderParams(part.Paint) { worldBounds = bounds, receiveShadows = true, shadowCastingMode = shows == 2 ? ShadowCastingMode.On : ShadowCastingMode.Off, layer = gameObject.layer };
                    var many = places[i];
                    if (!part.At.isIdentity) { if (full == null) full = new Matrix4x4[GreensPlan.Most]; for (int n = 0; n < many.Length; n++) full[n] = many[n] * part.At; many = full; }
                    Graphics.RenderMeshInstanced(q, part.Mesh, part.Sub, many, p.Count);
                    Calls++; if (shows == 2) ShadowCalls++; Triangles += part.Triangles * p.Count;
                }
            }
        }

        void OnDestroy() { foreach (var o in made) if (o != null) Destroy(o); made.Clear(); Calls = ShadowCalls = Triangles = 0; }
    }
}
