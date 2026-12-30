using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ahoy.AtSea
{
    /// <summary>
    /// The last few dozen footprints on an island's sand: one small mesh, rewritten in place only when somebody takes a step.
    /// It hears steps the way the other effects do and works out left and right from where the same feet were last.
    /// </summary>
    sealed class Footprints
    {
        const int Most = 72, Walkers = 6; const float Long = 0.36f, Lasts = 45f, LastsWet = 9f;

        struct Walker { public Vector3 At; public float When; public bool Left; }
        readonly Walker[] walkers = new Walker[Walkers];
        readonly List<Vector3> v = new List<Vector3>(Most * 4), way = new List<Vector3>(Most * 4), life = new List<Vector3>(Most * 4);
        readonly GroundLook ground; readonly Mesh mesh; readonly Material paint; int next;

        public Footprints(Transform root, GroundLook ground, float wide, List<Object> made)
        {
            this.ground = ground; paint = LookAssets.Make(LookAssets.Print, "Footprint"); if (paint == null) return; made.Add(paint);
            var uv = new Vector2[Most * 4]; var t = new int[Most * 6];
            for (int i = 0; i < Most; i++)
            {
                int a = i * 4, k = i * 6; uv[a] = new Vector2(0f, 0f); uv[a + 1] = new Vector2(0f, 1f); uv[a + 2] = new Vector2(1f, 1f); uv[a + 3] = new Vector2(1f, 0f);
                t[k] = a; t[k + 1] = a + 1; t[k + 2] = a + 2; t[k + 3] = a; t[k + 4] = a + 2; t[k + 5] = a + 3;
                for (int j = 0; j < 4; j++) { v.Add(Vector3.zero); way.Add(Vector3.forward); life.Add(new Vector3(-1000f, 1f, 1f)); }
            }
            mesh = new Mesh { name = "Footprints" }; mesh.MarkDynamic(); made.Add(mesh);
            mesh.SetVertices(v); mesh.SetNormals(way); mesh.SetUVs(0, uv); mesh.SetUVs(1, life); mesh.SetTriangles(t, 0); mesh.bounds = new Bounds(Vector3.zero, new Vector3(wide, 40f, wide));
            var go = new GameObject("Footprints"); go.transform.SetParent(root, false); made.Add(go);
            go.AddComponent<MeshFilter>().sharedMesh = mesh; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = paint; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
        }

        /// A foot came down here, in the island's own space, on ground with this slant.
        public void Step(Vector3 at, Vector3 up)
        {
            if (mesh == null) return;
            float now = Time.timeSinceLevelLoad; int who = 0; float best = 2.6f * 2.6f; bool known = false;
            for (int i = 0; i < Walkers; i++) { float d = (walkers[i].At - at).sqrMagnitude; if (now - walkers[i].When < 2.5f && now >= walkers[i].When && d < best) { best = d; who = i; known = true; } }
            if (!known) for (int i = 1; i < Walkers; i++) if (walkers[i].When < walkers[who].When) who = i;
            var from = walkers[who].At; bool left = !walkers[who].Left; walkers[who] = new Walker { At = at, When = now, Left = left };
            var f = at - from; f -= up * Vector3.Dot(f, up); if (!known || f.sqrMagnitude < 0.01f) return; // one step to learn which way they are going
            f.Normalize(); var side = Vector3.Cross(up, f); at += side * (left ? -0.11f : 0.11f);
            var x = side * (Long * 0.25f); var z = f * (Long * 0.5f); int a = next * 4; next = (next + 1) % Most;
            v[a] = at - x - z; v[a + 1] = at - x + z; v[a + 2] = at + x + z; v[a + 3] = at + x - z;
            var l = new Vector3(now, at.y < IslandLitter.Swash + 0.08f ? LastsWet : Lasts, left ? 1f : -1f);
            for (int i = 0; i < 4; i++) { var c = v[a + i]; c.y = ground.Height(c.x, c.z) + 0.004f; v[a + i] = c; way[a + i] = f; life[a + i] = l; }
            const MeshUpdateFlags Quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices;
            mesh.SetVertices(v, 0, v.Count, Quiet); mesh.SetNormals(way, 0, way.Count, Quiet); mesh.SetUVs(1, life, 0, life.Count, Quiet);
        }
    }
}
