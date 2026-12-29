using System.Collections.Generic;
using UnityEngine;

namespace Ahoy
{
    /// <summary>
    /// Builds the ship that never changes: colliders from ShipSolids, dressed with the finished models. Any piece
    /// whose model isn't in the project yet shows its own colliders as coloured blocks, so the level always plays.
    /// </summary>
    public static class ShipBuilder
    {
        static readonly string[] Pieces = { "ship_hull", "ship_deck", "ship_cabin", "ship_galley", "ship_hold", "ship_berth", "ship_store", "ship_stairs_stern", "ship_stairs_hold", "ship_stairs_aft" };

        /// What changes later: everything that shows the hold stairs.
        public static GameObject HoldStairs { get; private set; }

        public static Transform Wheel { get; private set; }

        public static Transform Build(Transform parent)
        {
            var root = new GameObject("Ship").transform;
            root.SetParent(parent, false);
            var solids = new GameObject("Colliders").transform;
            solids.SetParent(root, false);

            var missing = new Dictionary<string, Transform>();
            HoldStairs = null;
            foreach (var name in Pieces)
            {
                Transform look;
                if (Art.Has(name)) look = Art.Spawn(name, root, Vector3.one, Color.white).transform;
                else
                {
                    look = new GameObject(name + " (stand-in)").transform;
                    look.SetParent(root, false);
                    missing[name] = look;
                }
                if (name == "ship_stairs_hold") HoldStairs = look.gameObject;
            }

            var deck = new PhysicsMaterial("deck") { staticFriction = 0.6f, dynamicFriction = 0.5f, bounciness = 0f };
            var paints = new Dictionary<Color, Material>();
            foreach (var s in ShipSolids.All)
            {
                var go = new GameObject(s.Name);
                go.transform.SetParent(solids, false);
                Mesh mesh = null;
                if (s.IsBox)
                {
                    var box = go.AddComponent<BoxCollider>();
                    box.center = new Vector3((s.Plan[0].x + s.Plan[2].x) * 0.5f, (s.Bottom + s.Top[0]) * 0.5f, (s.Plan[0].y + s.Plan[2].y) * 0.5f);
                    box.size = new Vector3(s.Plan[2].x - s.Plan[0].x, s.Top[0] - s.Bottom, s.Plan[2].y - s.Plan[0].y);
                    box.sharedMaterial = deck;
                }
                else
                {
                    mesh = Column(s.Name, s.Plan, s.Top, s.Bottom);
                    var hull = go.AddComponent<MeshCollider>();
                    hull.convex = true;
                    hull.sharedMesh = mesh;
                    hull.sharedMaterial = deck;
                }
                if (!missing.TryGetValue(s.Art, out var standIn)) continue;
                if (!paints.TryGetValue(s.Tint, out var paint)) paints[s.Tint] = paint = Art.Paint(s.Tint);
                Show(s.Name, mesh != null ? mesh : Column(s.Name, s.Plan, s.Top, s.Bottom), paint, standIn);
            }

            Wheel = Prop(root, "prop_wheel", new Vector3(0f, ShipLayout.QuarterdeckY, -11.4f), 0f, new Vector3(1.1f, 1.4f, 0.5f), new Color(0.6f, 0.38f, 0.2f));
            Prop(root, "prop_chest", new Vector3(2.65f, 0f, -16.42f), 0f, new Vector3(0.95f, 0.65f, 0.6f), new Color(0.5f, 0.28f, 0.15f));
            return root;
        }

        static Transform Prop(Transform parent, string name, Vector3 at, float yaw, Vector3 size, Color tint)
        {
            var middle = new Vector3(0f, size.y * 0.5f, 0f);
            var go = Art.Spawn(name, parent, size, tint, middle);
            go.transform.localPosition = at;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var hold = new GameObject(name + " collider");
            hold.transform.SetParent(parent, false);
            hold.transform.localPosition = at;
            hold.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var box = hold.AddComponent<BoxCollider>();
            box.center = middle;
            box.size = size;
            return go.transform;
        }

        public static GameObject Show(string name, Mesh mesh, Material paint, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = paint;
            return go;
        }

        /// A convex column with hard edges. `plan` runs anticlockwise seen from above.
        public static Mesh Column(string name, Vector2[] plan, float[] top, float bottom)
        {
            int n = plan.Length;
            var v = new List<Vector3>();
            var tris = new List<int>();
            void Face(params Vector3[] p)
            {
                int b = v.Count;
                v.AddRange(p);
                for (int i = 1; i + 1 < p.Length; i++) { tris.Add(b); tris.Add(b + i); tris.Add(b + i + 1); }
            }
            var up = new Vector3[n];
            var down = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                // Unity winds clockwise as you look at a face.
                int r = n - 1 - i;
                up[i] = new Vector3(plan[r].x, top[r], plan[r].y);
                down[i] = new Vector3(plan[i].x, bottom, plan[i].y);
            }
            Face(up);
            Face(down);
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                if (top[i] - bottom < 1e-4f && top[j] - bottom < 1e-4f) continue;
                Face(new Vector3(plan[i].x, bottom, plan[i].y), new Vector3(plan[i].x, top[i], plan[i].y), new Vector3(plan[j].x, top[j], plan[j].y), new Vector3(plan[j].x, bottom, plan[j].y));
            }
            var m = new Mesh { name = name };
            m.SetVertices(v);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }
    }
}
