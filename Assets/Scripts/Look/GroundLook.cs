using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ahoy.AtSea
{
    /// <summary>
    /// How one island's ground looks: its material (Ahoy/Ground), a small map of heights and of the shade under plants and rocks,
    /// and what the sea has left along the tide line. The sea reads the map of the nearest island too, to know where the beach is.
    /// Made in small bites like the island itself: call Work until it returns false. Nothing here is solid and nothing needs it.
    /// </summary>
    public sealed class GroundLook
    {
        /// How many places across are kept of the ground, and how many rows of them a frame works out. As close together on a broader island.
        readonly int Map = 512, RowsAtOnce = 24;
        static readonly int Tex = Shader.PropertyToID("_IsleTex"), Per = Shader.PropertyToID("_IslePer"), ShoreTex = Shader.PropertyToID("_AhoyShoreTex"), Shore = Shader.PropertyToID("_AhoyShore"), Turn = Shader.PropertyToID("_AhoyShoreTurn");
        static GroundLook nearest; static float nearestAt; static Material stream;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() { nearest = null; stream = null; Shader.SetGlobalVector(Shore, Vector4.zero); }

        readonly Transform root; readonly float[] heights; readonly int side; readonly float cell, wide; readonly List<IslandProp> props; readonly IslandLitter litter;
        readonly List<Object> made = new List<Object>();
        ushort[] pixels; float[] shade; int row, prop, shown, step; Texture2D map; Material crumbs; Footprints feet; readonly IslandShape shape;

        /// The ground's own paint. One for the light version on the horizon, one for the real ground.
        public Material Paint { get; }

        /// heights: side by side points, cell metres apart, row by row from -X -Z. Null for the light version: no map, no litter.
        public GroundLook(Transform root, IslandShape shape = null, float[] heights = null, int side = 0, float cell = 1f)
        {
            this.root = root; this.heights = heights; this.side = side; this.cell = cell; wide = (side - 1) * cell;
            Paint = LookAssets.Make(LookAssets.Ground, "Ground") ?? new Material(Art.Paint(new Color(0.75f, 0.68f, 0.55f))); made.Add(Paint);
            if (heights == null) return;
            if (wide > 160f) { Map = 704; RowsAtOnce = 18; }
            this.shape = shape; props = shape.Props; pixels = new ushort[Map * Map * 2]; shade = new float[Map * Map];
            litter = new IslandLitter(heights, side, cell, (uint)(shape.Props.Count * 7919 + side));
        }

        /// A little more of what has to be there before anyone walks on it; false when that is done. The tide line follows on its own (Tell).
        public bool Work()
        {
            if (heights == null || step >= 3) return false;
            switch (step)
            {
                case 0: if (prop < props.Count) { for (int i = 0; i < 12 && prop < props.Count; i++) Shade(props[prop++]); return true; } step = 1; return true;
                case 1:
                    for (int i = 0; i < RowsAtOnce && row < Map; i++, row++) Row(row);
                    if (row >= Map) step = 2; return true;
                case 2:
                    map = new Texture2D(Map, Map, GraphicsFormatRG, UnityEngine.Experimental.Rendering.TextureCreationFlags.None) { name = "Island map", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
                    map.SetPixelData(pixels, 0); map.Apply(false, true); made.Add(map); pixels = null; shade = null;
                    Paint.SetTexture(Tex, map); Paint.SetFloat(Per, 1f / wide); step = 3; return true;
            }
            return false;
        }

        /// Shells, weed and footprints: half a millisecond a frame until done.
        void Dress()
        {
            watch.Restart(); while (step < 5 && watch.Elapsed.TotalMilliseconds < 0.5) Lay();
        }
        readonly System.Diagnostics.Stopwatch watch = new System.Diagnostics.Stopwatch();

        void Lay()
        {
            switch (step)
            {
                case 3: if (!litter.Step()) step = 4; return;
                case 4: if (shown < litter.Pieces.Count) { Show(litter.Pieces[shown++]); return; } feet = new Footprints(root, this, wide, made); step = 5; return;
            }
        }

        const UnityEngine.Experimental.Rendering.GraphicsFormat GraphicsFormatRG = UnityEngine.Experimental.Rendering.GraphicsFormat.R16G16_SFloat;

        void Row(int y)
        {
            float b = Mathf.Clamp((y + 0.5f) / Map * (side - 1), 0f, side - 1.001f); int j = (int)b; b -= j; int o = y * Map;
            for (int x = 0; x < Map; x++)
            {
                float a = Mathf.Clamp((x + 0.5f) / Map * (side - 1), 0f, side - 1.001f); int i = (int)a; a -= i; int k = j * side + i;
                float h = (heights[k] * (1f - a) + heights[k + 1] * a) * (1f - b) + (heights[k + side] * (1f - a) + heights[k + side + 1] * a) * b;
                pixels[(o + x) * 2] = Mathf.FloatToHalf(h); pixels[(o + x) * 2 + 1] = Mathf.FloatToHalf(shade[o + x]);
            }
        }

        /// How far the shade of a thing reaches at its foot, and how dark it is there.
        static Vector2 Foot(string name)
        {
            switch (name)
            {
                case "isle_boulder": case "isle_boulder_c": return new Vector2(1.25f, 0.95f);
                case "isle_boulder_b": return new Vector2(1.35f, 0.90f);
                case "isle_palm": case "isle_palm_bent": case "isle_palm_low": return new Vector2(0.75f, 0.80f);
                case "isle_bush": case "isle_fruit_bush": return new Vector2(1.05f, 0.85f);
                case "isle_jungle_tree": case "isle_jungle_tree_b": case "isle_jungle_tree_c": return new Vector2(1.10f, 0.85f);
                case "isle_old_tree": return new Vector2(3.00f, 0.80f);
                case "isle_bigleaf": case "isle_broadleaf": return new Vector2(0.90f, 0.75f);
                case "isle_stones": return new Vector2(0.80f, 0.80f);
                case "isle_fern": return new Vector2(0.70f, 0.60f);
                case "isle_driftwood": return new Vector2(0.80f, 0.70f);
                case "isle_crab_pile": return new Vector2(1.00f, 0.70f);
                default: return Vector2.zero;
            }
        }

        void Shade(IslandProp p)
        {
            var f = Foot(p.Name); if (f.x <= 0f) return;
            float per = Map / wide, cx = (p.At.x / wide + 0.5f) * Map, cy = (p.At.z / wide + 0.5f) * Map, r = f.x * p.Scale * per;
            for (int y = Mathf.Max(0, (int)(cy - r)); y <= cy + r && y < Map; y++)
                for (int x = Mathf.Max(0, (int)(cx - r)); x <= cx + r && x < Map; x++)
                {
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy, d = 1f - Mathf.Sqrt(dx * dx + dy * dy) / r; if (d <= 0f) continue;
                    d = d * d * (3f - 2f * d); int o = y * Map + x; shade[o] = 1f - (1f - shade[o]) * (1f - f.y * d);
                }
        }

        void Show(MeshData d)
        {
            if (crumbs == null)
            {
                crumbs = LookAssets.Make(LookAssets.Surface, "Tide line") ?? new Material(Art.Paint(Color.white)); made.Add(crumbs);
                crumbs.SetFloat("_VertexTint", 1f); crumbs.SetFloat("_Smoothness", 0.35f); crumbs.SetFloat("_Painted", 0.3f); crumbs.SetFloat("_Cull", 0f); crumbs.SetFloat("_Rim", 0.2f);
            }
            var m = new Mesh { name = "Tide line", indexFormat = d.V.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; made.Add(m);
            m.SetVertices(d.V); m.SetNormals(d.N); m.SetColors(d.C); m.SetTriangles(d.T, 0); m.RecalculateBounds(); m.UploadMeshData(true);
            var go = new GameObject("Tide line"); go.transform.SetParent(root, false); made.Add(go);
            go.AddComponent<MeshFilter>().sharedMesh = m; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = crumbs; r.shadowCastingMode = ShadowCastingMode.Off;
            // Nothing here is longer than a forearm, so a stretch of beach well away is not drawn.
            var lod = go.AddComponent<LODGroup>(); lod.SetLODs(new[] { new LOD(0.5f, new Renderer[] { r }) }); lod.RecalculateBounds();
        }

        /// Call while the island is there, with how far away the player is: the sea takes its beach from the nearest one.
        public void Tell(Transform island, float distance)
        {
            if (map == null) return;
            Dress();
            if (nearest != null && nearest != this && nearestAt <= distance) return;
            nearest = this; nearestAt = distance; var p = island.position; float a = island.eulerAngles.y * Mathf.Deg2Rad;
            Shader.SetGlobalTexture(ShoreTex, map); Shader.SetGlobalVector(Shore, new Vector4(p.x, p.z, 1f / wide, 1f)); Shader.SetGlobalVector(Turn, new Vector4(Mathf.Cos(a), Mathf.Sin(a), 0f, 0f));
        }

        /// Somebody's foot came down here, in the world. Leaves a print if it is sand.
        public static void Step(Vector3 at)
        {
            var g = nearest; if (g == null || g.feet == null || g.root == null || !ShipMotion.AtSea) return;
            at = g.root.InverseTransformPoint(at); float half = g.wide * 0.5f - 1f; if (Mathf.Abs(at.x) > half || Mathf.Abs(at.z) > half) return;
            float y = g.Height(at.x, at.z); if (Mathf.Abs(at.y - y) > 0.35f || y < 0.12f) return; // on something else, or in the sea
            const float D = 0.3f; var up = new Vector3(g.Height(at.x - D, at.z) - g.Height(at.x + D, at.z), 2f * D, g.Height(at.x, at.z - D) - g.Height(at.x, at.z + D)).normalized;
            g.shape.Paint(at.x, at.z, y, up.y, out var cover); if (cover.x < 0.5f) return;
            at.y = y; g.feet.Step(at, up);
        }

        /// Exactly where the drawn ground is.
        internal float Height(float px, float pz)
        {
            float a = Mathf.Clamp(px / cell + (side - 1) * 0.5f, 0f, side - 1.001f), b = Mathf.Clamp(pz / cell + (side - 1) * 0.5f, 0f, side - 1.001f); int i = (int)a, j = (int)b; a -= i; b -= j; int k = j * side + i;
            float h00 = heights[k], h10 = heights[k + 1], h01 = heights[k + side], h11 = heights[k + side + 1];
            // the same two triangles the ground is drawn with (IslandMesher.CutTile)
            if (Mathf.Abs(h00 - h11) < Mathf.Abs(h10 - h01)) return a > b ? h00 + (h10 - h00) * a + (h11 - h10) * b : h00 + (h11 - h01) * a + (h01 - h00) * b;
            return a + b < 1f ? h00 + (h10 - h00) * a + (h01 - h00) * b : h11 + (h01 - h11) * (1f - a) + (h10 - h11) * (1f - b);
        }

        /// Paint for a brook: a ribbon with UV x 0..1 from bank to bank and UV y in metres downhill. One for all; do not destroy it.
        public static Material Stream() { if (stream == null) stream = LookAssets.Make(LookAssets.Stream, "Stream") ?? new Material(Art.Paint(new Color(0.25f, 0.5f, 0.5f))); return stream; }

        public void Drop()
        {
            if (nearest == this) { nearest = null; Shader.SetGlobalVector(Shore, Vector4.zero); Shader.SetGlobalTexture(ShoreTex, Texture2D.blackTexture); }
            foreach (var o in made) if (o != null) Object.Destroy(o); made.Clear();
        }
    }
}
