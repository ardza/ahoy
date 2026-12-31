using UnityEngine;

namespace Ahoy.AtSea
{
    /// <summary>The map as a thing in the world: a sheet a little curled, with the drawing on it, and while somebody holds it open a small mark where they stand.</summary>
    sealed class ChartShow
    {
        const int Across = 14, Along = 10; const double DrawMs = 1.2; const float ShowsEvery = 0.5f;
        readonly LegSea sea; readonly ChartEye eye; readonly System.Diagnostics.Stopwatch clock = new System.Diagnostics.Stopwatch();
        IslandChart shown; ChartDrawing drawing; Texture2D picture; Material paper, chalk; Mesh sheet, wedge; ItemObject on; Transform mark; float wait; bool news;

        internal ChartShow(LegSea s, ChartEye e) { sea = s; eye = e; }
        internal void End() { foreach (var o in new Object[] { picture, paper, chalk, sheet, wedge }) if (o != null) Object.Destroy(o); }

        static Vector3 Size => ItemCatalog.Numbered(ItemCatalog.MapNumber).Bounds;

        internal void Tick(IslandChart c, ItemObject map, float dt)
        {
            if (c == null || map == null) return;
            if (drawing == null || shown.Island != c.Island || shown.Bark != c.Bark) { drawing = new ChartDrawing(sea.Plan.Shape, eye, c.Island, c.Bark); news = false; } else if (!ReferenceEquals(shown, c)) drawing.Again();
            shown = c; clock.Restart(); drawing.Work(c, clock, DrawMs); if (drawing.Fresh()) news = true;
            if (picture == null) Build(); if (!ReferenceEquals(on, map)) Put(map);
            // Out of a pocket nobody sees it; and no more than twice a second otherwise.
            bool open = map.transform.localScale.x > 0.05f; wait -= dt;
            if (open && news && wait <= 0f && drawing.Ready) { news = false; wait = ShowsEvery; picture.SetPixels32(drawing.Pixels); picture.Apply(true); }
            Mark(map, open && map.Held);
        }

        void Mark(ItemObject map, bool held)
        {
            var root = sea.Island.transform; var l = root.InverseTransformPoint(map.transform.position); held &= Mathf.Abs(l.x) < IslandChart.Half && Mathf.Abs(l.z) < IslandChart.Half; Vector2 at = default;
            if (held) { at = OnSheet(l.x, l.z); held = Mathf.Abs(at.x) < 0.49f && Mathf.Abs(at.y) < 0.49f; }
            if (mark.gameObject.activeSelf != held) mark.gameObject.SetActive(held); if (!held) return;
            var way = root.InverseTransformDirection(map.transform.forward); way.y = 0f; mark.localPosition = Surface(at.x, at.y) + Vector3.up * 0.004f; if (way.sqrMagnitude > 1e-4f) mark.localRotation = Quaternion.LookRotation(way);
        }

        /// From metres on the island to -0.5 .. 0.5 across the sheet and up it.
        static Vector2 OnSheet(float x, float z) => new Vector2(((x / IslandChart.Half + 1f) * 0.5f - ChartDrawing.U0) / (ChartDrawing.U1 - ChartDrawing.U0) - 0.5f, ((z / IslandChart.Half + 1f) * 0.5f - ChartDrawing.V0) / (ChartDrawing.V1 - ChartDrawing.V0) - 0.5f);

        /// The sheet hangs a little between the hands, and its corners want to roll up again.
        static Vector3 Surface(float u, float v)
        {
            float roll = Mathf.Pow(Mathf.Abs(v) * 2f, 5f), corner = Mathf.Abs(u) * 2f; float y = 0.022f * (2f * u) * (2f * u) + 0.035f * roll * (0.35f + 0.65f * corner) + 0.004f * Mathf.Sin(u * 9f + v * 4f);
            return new Vector3(u * Size.x * (1f - 0.015f * Mathf.Sin(v * 11f)), y, v * Size.z * (1f - 0.02f * Mathf.Sin(u * 8f + 1f)));
        }

        void Build()
        {
            picture = new Texture2D(ChartDrawing.Px, ChartDrawing.Px, TextureFormat.RGBA32, true) { name = "map", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            paper = new Material(Art.Paint(Color.white)) { name = "map" }; paper.SetTexture("_BaseMap", picture); if (paper.HasProperty("_Cull")) paper.SetFloat("_Cull", 0f); if (paper.HasProperty("_Smoothness")) paper.SetFloat("_Smoothness", 0.12f);
            if (paper.HasProperty("_Painted")) paper.SetFloat("_Painted", 0f); if (paper.HasProperty("_WetResponse")) paper.SetFloat("_WetResponse", 0.2f); paper.doubleSidedGI = true;
            chalk = new Material(Art.Paint(new Color(0.55f, 0.13f, 0.07f))) { name = "map mark" };
            var p = new Vector3[(Across + 1) * (Along + 1)]; var uv = new Vector2[p.Length]; var t = new int[Across * Along * 6]; int n = 0;
            for (int k = 0; k <= Along; k++) for (int i = 0; i <= Across; i++, n++) { float u = i / (float)Across, v = k / (float)Along; p[n] = Surface(u - 0.5f, v - 0.5f); uv[n] = new Vector2(Mathf.Lerp(ChartDrawing.U0, ChartDrawing.U1, u), Mathf.Lerp(ChartDrawing.V0, ChartDrawing.V1, v)); }
            n = 0; for (int k = 0; k < Along; k++) for (int i = 0; i < Across; i++) { int a = k * (Across + 1) + i, b = a + Across + 1; t[n++] = a; t[n++] = b; t[n++] = a + 1; t[n++] = a + 1; t[n++] = b; t[n++] = b + 1; }
            sheet = new Mesh { name = "map", vertices = p, uv = uv, triangles = t }; sheet.RecalculateNormals(); sheet.RecalculateTangents(); sheet.RecalculateBounds();
            // A little arrowhead, its point the way they face.
            const float s = 0.017f; wedge = new Mesh { name = "map mark", vertices = new[] { new Vector3(0f, 0f, s * 1.3f), new Vector3(s * 0.8f, 0f, -s), new Vector3(0f, 0f, -s * 0.45f), new Vector3(-s * 0.8f, 0f, -s) }, triangles = new[] { 0, 1, 2, 0, 2, 3 } }; wedge.RecalculateNormals(); wedge.RecalculateBounds();
        }

        void Put(ItemObject map)
        {
            on = map; foreach (var r in map.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            Make("sheet", map.transform, sheet, paper); mark = Make("here", map.transform, wedge, chalk); mark.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mark.gameObject.SetActive(false); news = true;
        }
        static Transform Make(string name, Transform under, Mesh m, Material with) { var g = new GameObject(name); g.transform.SetParent(under, false); g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterial = with; return g.transform; }
    }
}
