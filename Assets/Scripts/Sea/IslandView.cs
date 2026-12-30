using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ahoy.AtSea
{
    /// <summary>
    /// One island in the world: a light shape on the horizon first, then the real ground, its colliders and what stands on it.
    /// Work is done in small bites: call Work each frame with what is left of the time allowed.
    /// </summary>
    public sealed class IslandView : MonoBehaviour
    {
        public const float NearAt = 270f, DropNearAt = 340f;

        struct Bake : IJob { public EntityId Mesh; public void Execute() => Physics.BakeMesh(Mesh, false); }
        struct Baking { public JobHandle Job; public Mesh Mesh; public GameObject Go; }

        public Find Find { get; private set; }
        public IslandShape Shape { get; private set; }
        /// Safe to walk on.
        public bool Solid { get; private set; }

        readonly List<Object> made = new List<Object>(), madeNear = new List<Object>();
        readonly List<Baking> baking = new List<Baking>();
        readonly Dictionary<string, Material> paints = new Dictionary<string, Material>();
        IslandMesher far, near; GameObject farGo, nearGo; GroundLook farLook, nearLook; int tile, prop, tree; Transform trees; bool nearWanted; IslandGreens greens; Task<List<MeshData>> cave; int cut;

        public static IslandView Create(Find f, IslandShape shape, Transform parent)
        {
            var v = new GameObject("Island " + f.Island).AddComponent<IslandView>();
            v.transform.SetParent(parent, false); v.transform.localPosition = new Vector3(f.At.x, 0f, f.At.y); v.transform.localRotation = Quaternion.Euler(0f, f.Facing, 0f);
            v.Find = f; v.Shape = shape; v.far = new IslandMesher(shape, true);
            return v;
        }

        /// How far away the raft is. Decides which version is wanted.
        public void Watch(float distance)
        {
            if (!nearWanted && distance < NearAt + Find.Radius) nearWanted = true;
            else if (nearWanted && distance > DropNearAt + Find.Radius) { nearWanted = false; ForgetNear(); }
            nearLook?.Tell(transform, distance);
        }

        /// Does a little; false when there is nothing left to do.
        public bool Work(Stopwatch clock, double untilMs)
        {
            while (clock.Elapsed.TotalMilliseconds < untilMs) if (!Bite()) return false;
            return true;
        }

        bool Bite()
        {
            if (farGo == null)
            {
                if (far.Step()) return true;
                farGo = Child("Far", transform); farLook = new GroundLook(transform); var paint = farLook.Paint;
                foreach (var t in far.Tiles) Show(Child("Tile", farGo.transform), ToMesh(t, made), paint, ShadowCastingMode.Off);
                far = null; trees = Child("Trees", transform).transform; if (Shape.Kind == IslandKind.Wild) greens = IslandGreens.Create(Shape, transform); return true;
            }
            // Palms belong to the outline, so they are there from the start.
            if (greens != null) { if (greens.Work()) return true; }
            else if (tree < Shape.Props.Count) { var t = Shape.Props[tree++]; if (IsPalm(t)) Stand(t, trees); return true; }
            if (!nearWanted || Solid && nearGo != null && nearGo.activeSelf) return false;
            if (near == null) { near = new IslandMesher(Shape); nearGo = Child("Near", transform); nearGo.SetActive(false); tile = prop = 0; return true; }
            if (near.Step()) return true;
            if (nearLook == null) { nearLook = new GroundLook(nearGo.transform, Shape, near.Heights, near.Side, near.Cell); CaveLight.Create(Shape, nearGo.transform); return true; }
            if (Shape.Under != null && cut >= 0)
            {
                if (cave == null) { var made = near; cave = Task.Run(() => CaveMesh.Build(Shape, made.Heights, made.Side, made.Cell)); } // sums only, so another core does them
                if (!cave.IsCompleted) return false;
                if (cut == cave.Result.Count) { cut = -1; return true; } // every piece: the rock, the hillside round both mouths, the slabs before them
                var r = Solidify(cave.Result[cut], nearLook.Paint); if (cut++ == 0) CaveRoom.Create(Shape.Under, nearGo.transform, r); return true;
            }
            if (tile < near.Tiles.Count) { Solidify(near.Tiles[tile++], nearLook.Paint); return true; }
            if (tile == near.Tiles.Count) { tile++; if (near.Roof != null) Solidify(near.Roof, nearLook.Paint); return true; }
            if (nearLook.Work()) return true;
            if (prop < Shape.Props.Count) { var p = Shape.Props[prop++]; if (greens != null ? !IslandGreens.Draws(p.Name) : !IsPalm(p)) Stand(p, nearGo.transform); return true; }
            for (int i = baking.Count - 1; i >= 0; i--)
            {
                if (!baking[i].Job.IsCompleted) continue;
                baking[i].Job.Complete(); baking[i].Go.AddComponent<MeshCollider>().sharedMesh = baking[i].Mesh; baking.RemoveAt(i); return true;
            }
            if (greens != null && !greens.Ready) return false;
            if (baking.Count > 0) return false; // the other cores are still at it: look again next frame
            nearGo.SetActive(true); farGo.SetActive(false); Solid = true;
            return false;
        }

        Renderer Solidify(MeshData d, Material paint)
        {
            var go = Child("Ground", nearGo.transform); var m = ToMesh(d, madeNear); Damp(m, d); Show(go, m, paint, ShadowCastingMode.On);
            baking.Add(new Baking { Go = go, Mesh = m, Job = new Bake { Mesh = m.GetEntityId() }.Schedule() }); JobHandle.ScheduleBatchedJobs(); return go.GetComponent<MeshRenderer>();
        }

        static bool IsPalm(IslandProp p) => p.Name == "isle_palm" || p.Name == "isle_palm_bent";

        void Stand(IslandProp p, Transform under)
        {
            if (p.Name == "isle_oldhut") { OldHut.Stand(p, under); return; }
            if ((p.Name == "isle_vines" || p.Name == "isle_stones" || p.Name == "isle_wreck_ribs") && !Art.Has(p.Name)) return; // a box hanging there would be worse than nothing
            Look(p.Name, out var size, out var tint, out float solid);
            var go = Art.Spawn(p.Name, under, size, tint, new Vector3(0f, size.y * 0.5f, 0f));
            go.transform.localPosition = p.At; go.transform.localRotation = Quaternion.Euler(0f, p.Yaw, 0f); go.transform.localScale = Vector3.one * p.Scale;
            if (!Art.Has(p.Name)) // every stand-in of a kind shares one paint
            {
                if (!paints.TryGetValue(p.Name, out var paint)) { paint = go.GetComponentInChildren<Renderer>().sharedMaterial; paints[p.Name] = paint; made.Add(paint); }
                else { var r = go.GetComponentInChildren<Renderer>(); Destroy(r.sharedMaterial); r.sharedMaterial = paint; }
            }
            if (p.Name == "isle_spring" && Art.Has(p.Name)) SpringWater.Create(Shape, p, go.transform);
            if (p.Name == "isle_wreck_ribs") for (int i = 0; i < IslandShape.WreckParts.Length; i += 2) { var b = go.AddComponent<BoxCollider>(); b.center = IslandShape.WreckParts[i]; b.size = IslandShape.WreckParts[i + 1] * 2f; }
            if (p.Name == "isle_trunk") { var b = go.AddComponent<BoxCollider>(); b.center = new Vector3(0f, 0.4f, 0f); b.size = new Vector3(8f, 0.72f, 0.72f); }
            if (solid > 0f) { var c = go.AddComponent<CapsuleCollider>(); c.radius = solid; c.height = Mathf.Max(size.y, 2f * solid); c.center = new Vector3(0f, IslandShape.Boulder(p.Name, out _, out _) ? size.y - c.height * 0.5f : size.y * 0.5f, 0f); }
        }

        /// Size and colour of the stand-in box, and how thick a post to walk into (0 = walk through).
        static void Look(string name, out Vector3 size, out Color tint, out float solid)
        {
            solid = 0f; tint = new Color(0.45f, 0.33f, 0.25f);
            switch (name)
            {
                case "isle_palm": case "isle_palm_bent": size = new Vector3(0.45f, 6f, 0.45f); solid = 0.3f; break;
                case "isle_palm_low": size = new Vector3(0.45f, 4f, 0.45f); solid = 0.3f; break;
                case "isle_old_tree": size = new Vector3(2f, 12f, 2f); solid = 1.05f; break;
                case "isle_trunk": size = new Vector3(8f, 0.8f, 0.8f); break;
                case "prop_crate": size = new Vector3(0.8f, 0.8f, 0.8f); solid = 0.5f; break;
                case "isle_stones": size = new Vector3(1.2f, 0.4f, 1f); tint = IslandShape.RockHigh; break;
                case "isle_boulder": case "isle_boulder_b": case "isle_boulder_c": IslandShape.Boulder(name, out solid, out float high); size = new Vector3(2f * solid, high, 1.8f * solid); tint = IslandShape.RockHigh; break;
                case "isle_bush": case "isle_fern": size = new Vector3(1.2f, 0.8f, 1.2f); tint = IslandShape.GrassLow; break;
                case "isle_fruit_bush": size = new Vector3(1.3f, 1.4f, 1.3f); tint = new Color(0.85f, 0.45f, 0.2f); break;
                case "isle_spring": size = new Vector3(2.2f, 0.35f, 2.2f); tint = new Color(0.25f, 0.7f, 0.75f); break;
                case "isle_hut": size = new Vector3(4f, 3f, 3.4f); break;
                case "isle_rockfall": size = new Vector3(4.5f, 3f, 1.5f); tint = IslandShape.RockLow; solid = 1.6f; break;
                case "isle_beacon": size = new Vector3(2f, 0.6f, 2f); break;
                case "isle_wreck_ribs": size = new Vector3(4f, 3.5f, 9f); break;
                case "isle_jetty": size = new Vector3(1.6f, 0.8f, 6f); break;
                case "isle_cave_vines": size = new Vector3(3.5f, 1.2f, 0.3f); tint = IslandShape.GrassLow; break;
                case "isle_crab_pile": size = new Vector3(1.6f, 0.9f, 1.6f); break;
                case "isle_crab_holes": size = new Vector3(2f, 0.08f, 2f); tint = IslandShape.WetSand; break;
                default: size = new Vector3(1.6f, 0.4f, 0.5f); break;
            }
        }

        // ------------------------------------------------------------

        static GameObject Child(string name, Transform parent) { var g = new GameObject(name); g.transform.SetParent(parent, false); return g; }
        static void Show(GameObject go, Mesh m, Material paint, ShadowCastingMode shadows)
        {
            go.AddComponent<MeshFilter>().sharedMesh = m; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = paint; r.shadowCastingMode = shadows;
        }

        /// For the ground's paint: x how enclosed it is, y how wet from the stream.
        void Damp(Mesh m, MeshData d)
        {
            if (Shape.Stream == null) return; var l = d.Deep ?? new Vector2[d.V.Length]; bool any = d.Deep != null;
            for (int i = 0; i < l.Length; i++) { float wet = 1f - Chart2.Smooth01((Shape.FromStream(d.V[i].x, d.V[i].z, out _) - 0.7f) / 1.5f); l[i] = new Vector2(l[i].x, Mathf.Max(l[i].y, wet)); any |= wet > 0f; }
            if (any) m.SetUVs(3, l);
        }

        static Mesh ToMesh(MeshData d, List<Object> keep)
        {
            var m = new Mesh { name = "Island", indexFormat = d.V.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; keep.Add(m);
            m.SetVertices(d.V); m.SetNormals(d.N); m.SetColors(d.C); m.SetUVs(0, d.Uv); m.SetUVs(2, d.Mask); m.SetTriangles(d.T, 0);
            // Always, also when it is all nought: a graphics card given nothing here takes some other numbers, and the beach goes dark as a cave.
            m.SetUVs(3, d.Deep ?? new Vector2[d.V.Length]); m.RecalculateBounds();
            return m;
        }

        void ForgetNear()
        {
            foreach (var b in baking) b.Job.Complete(); baking.Clear();
            if (nearGo != null) Destroy(nearGo); if (farGo != null) farGo.SetActive(true);
            foreach (var o in madeNear) Destroy(o); madeNear.Clear(); nearLook?.Drop(); near = null; nearGo = null; nearLook = null; cave = null; cut = 0; Solid = false;
        }

        void OnDestroy() { ForgetNear(); farLook?.Drop(); foreach (var o in made) if (o != null) Destroy(o); made.Clear(); }
    }
}
