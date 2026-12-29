using UnityEngine;
using UnityEngine.Rendering;

namespace Ahoy
{
    /// <summary>
    /// The open sea and the flood in the hold. The mesh is in level sea space; the shader tilts it with the world,
    /// lifts it by ShipMotion's waves and cuts it away inside the hull.
    /// </summary>
    sealed class SeaSystem
    {
        const float Reach = 1400f, Snap = 0.5f;
        static readonly int Centre = Shader.PropertyToID("_AhoySeaCentre");

        readonly GameObject _sea, _flood;
        readonly Material _seaMat, _floodMat;
        Mesh _mesh, _floodMesh;
        int _grid;

        internal static Mesh SeaMesh { get; private set; }
        internal static Material SeaMaterial { get; private set; }

        public SeaSystem(Transform parent)
        {
            _seaMat = LookAssets.Make(LookAssets.Sea, "Sea");
            _floodMat = LookAssets.Make(LookAssets.Sea, "Flood");
            if (_floodMat != null) _floodMat.SetFloat("_Flood", 1f);
            _sea = Surface("Sea", parent, _seaMat);
            _flood = Surface("Flood", parent, _floodMat);
            SeaMaterial = _seaMat;
            Rebuild();

            _floodMesh = new Mesh { name = "Flood", hideFlags = HideFlags.DontSave };
            const float r = 14f;
            _floodMesh.vertices = new[] { new Vector3(-r, 0, -r), new Vector3(-r, 0, r), new Vector3(r, 0, -r), new Vector3(r, 0, r) };
            _floodMesh.triangles = new[] { 0, 1, 2, 2, 1, 3 };
            _floodMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 40f);
            _flood.GetComponent<MeshFilter>().sharedMesh = _floodMesh;
        }

        static GameObject Surface(string name, Transform parent, Material m)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>();
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = true;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return go;
        }

        // Fine near the camera, coarse at the horizon. y carries the local spacing for the shader.
        static float Place(float u) => Reach * (0.018f * u + 0.10f * u * u * u + 0.882f * Mathf.Pow(Mathf.Abs(u), 7f) * Mathf.Sign(u));
        static float Spacing(float u, int n) => Reach * (0.018f + 0.30f * u * u + 6.174f * Mathf.Pow(Mathf.Abs(u), 6f)) * 2f / n;

        public void Rebuild()
        {
            if (_grid == LookSettings.SeaGrid) return;
            int n = _grid = LookSettings.SeaGrid;
            if (_mesh != null) Object.Destroy(_mesh);
            var v = new Vector3[(n + 1) * (n + 1)];
            var t = new int[n * n * 6];
            for (int j = 0, i = 0; j <= n; j++)
                for (int k = 0; k <= n; k++, i++)
                {
                    float a = 2f * k / n - 1f, b = 2f * j / n - 1f;
                    v[i] = new Vector3(Place(a), Mathf.Max(Spacing(a, n), Spacing(b, n)), Place(b));
                }
            for (int j = 0, i = 0; j < n; j++)
                for (int k = 0; k < n; k++)
                {
                    int a = j * (n + 1) + k;
                    t[i++] = a; t[i++] = a + n + 1; t[i++] = a + 1;
                    t[i++] = a + 1; t[i++] = a + n + 1; t[i++] = a + n + 2;
                }
            _mesh = new Mesh { name = "Sea", indexFormat = IndexFormat.UInt32, hideFlags = HideFlags.DontSave };
            _mesh.vertices = v;
            _mesh.triangles = t;
            _mesh.bounds = new Bounds(Vector3.zero, Vector3.one * Reach * 4f);   // the shader moves it, so never cull it
            _mesh.UploadMeshData(true);
            _sea.GetComponent<MeshFilter>().sharedMesh = _mesh;
            SeaMesh = _mesh;
        }

        public void Tick(Camera cam)
        {
            if (cam != null)
            {
                var p = ShipMotion.ShipToWorld(cam.transform.position);
                Shader.SetGlobalVector(Centre, new Vector4(Mathf.Round(p.x / Snap) * Snap, Mathf.Round(p.z / Snap) * Snap));
            }
            bool wet = ShipMotion.HoldWater > ShipLayout.HoldFloorY - 0.6f && ShipMotion.Time > 0f;
            if (_flood.activeSelf != wet) _flood.SetActive(wet);
        }

        public void Dispose()
        {
            if (_mesh != null) Object.Destroy(_mesh);
            if (_floodMesh != null) Object.Destroy(_floodMesh);
            SeaMesh = null; SeaMaterial = null;
        }
    }
}
