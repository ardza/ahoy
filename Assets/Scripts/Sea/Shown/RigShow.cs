using UnityEngine;

namespace Ahoy.AtSea
{
    /// How the things made by hand look: what is rigged up on the raft, and the torch's flame. All of it from the state, so both PCs see the same.
    sealed class RigShow
    {
        static readonly Color Canvas = new Color(0.90f, 0.83f, 0.68f), Wool = new Color(0.49f, 0.54f, 0.36f), Hemp = new Color(0.70f, 0.58f, 0.40f), Wood = new Color(0.55f, 0.40f, 0.26f), Water = new Color(0.36f, 0.56f, 0.60f);
        const int Fine = 8;
        readonly LegSea sea; readonly GameObject[] stands = new GameObject[RaftRigs.Kinds]; readonly uint[] made = new uint[RaftRigs.Kinds];
        Mesh cloth; readonly Vector3[] points = new Vector3[(Fine + 1) * (Fine + 1) * 2]; LineRenderer line; GameObject bait, pool; float clock, draws, dips, drips; Vector3 lure; bool towed;
        ParticleSystem flames; float feed, crackle;

        internal RigShow(LegSea s) { sea = s; }
        internal void End() { for (int i = 0; i < stands.Length; i++) Fall(i); if (line != null) Object.Destroy(line.gameObject); if (flames != null) Object.Destroy(flames.gameObject); }

        void Fall(int k) { if (stands[k] != null) { stands[k].SetActive(false); Object.Destroy(stands[k]); stands[k] = null; } if (k == (int)RigKind.Sail && cloth != null) { Object.Destroy(cloth); cloth = null; } }

        internal void Tick(in LegState s, float dt)
        {
            clock += dt; var raft = Raft.Current; if (raft == null) { for (int i = 0; i < stands.Length; i++) { if (made[i] != 0) Fall(i); made[i] = 0; } if (line != null) line.gameObject.SetActive(false); if (bait != null) { Object.Destroy(bait); bait = null; } towed = false; return; }
            for (int i = 0; i < stands.Length; i++)
            {
                var k = (RigKind)i; uint now = s.Rigs.Has(k) ? (uint)(s.Rigs.Part(k, 0) + 1 | s.Rigs.Part(k, 1) + 1 << 8) : 0u; if (k == RigKind.Lure) continue;
                if (now == made[i]) continue; bool fresh = made[i] == 0; Fall(i); made[i] = now; if (now == 0) { Sfx.PlayAt("lift", raft.transform.position, 0.7f); continue; }
                stands[i] = new GameObject("rigged " + k); stands[i].transform.SetParent(raft.transform, false);
                if (k == RigKind.Catcher) Catcher(stands[i].transform); else if (k == RigKind.Float) Float(stands[i].transform); else Sail(stands[i].transform, ItemCatalog.Numbered(s.Rigs.Part(k, 1))?.Id == "blanket");
                if (fresh) Sfx.PlayAt("land_raft", raft.transform.position, 0.6f);
            }
            if (stands[0] != null) Catches(s, raft, dt); if (stands[1] != null) Bob(raft, dt); if (stands[2] != null) Draw(s, dt);
            Tow(s, raft, dt); Tints(dt); Torch(dt);
        }

        // ------------------------------------------------------------ rain

        /// Seen from the barrel's foot: a square of canvas on four sticks, hanging down into its mouth.
        void Catcher(Transform t)
        {
            var at = new Vector3[(Fine + 1) * (Fine + 1) * 2]; const float half = 0.72f;
            for (int z = 0; z <= Fine; z++) for (int x = 0; x <= Fine; x++)
                {
                    float u = x * 2f / Fine - 1f, v = z * 2f / Fine - 1f, r = Mathf.Min(1f, Mathf.Sqrt(u * u + v * v)), edge = Mathf.Max(Mathf.Abs(u), Mathf.Abs(v));
                    float up = 0.84f + 0.52f * Mathf.Pow(r, 1.4f) - 0.09f * edge * (1f - Mathf.Abs(u * v)); at[z * (Fine + 1) + x] = new Vector3(u * half, up, v * half);
                }
            var mesh = Sheet(at); Hang(t, "canvas", mesh, Canvas).AddComponent<OwnsMesh>().Mesh = mesh;
            for (int i = 0; i < 4; i++) { float x = i % 2 == 0 ? -1f : 1f, z = i < 2 ? -1f : 1f; Stick(t, new Vector3(x * 0.36f, 0.05f, z * 0.36f), new Vector3(x * (half + 0.02f), 1.40f, z * (half + 0.02f)), 0.035f, Wood); }
            pool = Disc(t, 0.2f, Water);
        }

        void Catches(in LegState s, Raft raft, float dt)
        {
            var b = LegMaking.Find(s.Rigs.Part(RigKind.Catcher, 1)); var t = stands[0].transform; if (b != null) t.SetPositionAndRotation(b.transform.position, b.transform.rotation);
            // The rain that is in it stands in the fold of the cloth, and comes up with what is aboard.
            float rain = Showers.At(s.Seed, s.Time); pool.SetActive(rain > 0f || s.Drinks > 0); pool.transform.localPosition = new Vector3(0f, 0.86f + 0.012f * Mathf.Min(8, (int)s.Drinks), 0f); pool.transform.localScale = new Vector3(1f + 0.05f * Mathf.Min(8, (int)s.Drinks), 1f, 1f + 0.05f * Mathf.Min(8, (int)s.Drinks));
            if (rain < 0.3f || (drips -= dt) > 0f) return; drips = 0.35f + 0.3f * Random.value; Sfx.PlayAt("drip_pool", pool.transform.position, 0.7f * rain);
        }

        // ------------------------------------------------------------ a barrel at her side

        void Float(Transform t)
        {
            var b = Art.Spawn("item_barrel", t, new Vector3(0.7f, 0.9f, 0.7f), Wood, new Vector3(0f, 0.45f, 0f)).transform; b.localRotation = Quaternion.Euler(90f, 0f, 0f); b.localPosition = new Vector3(0f, 0f, -0.45f);
            for (int i = -1; i <= 1; i += 2)
            {
                var l = Line(t, "lashing", Hemp, 0.045f, 14); l.useWorldSpace = false; float z = i * 0.24f;
                for (int k = 0; k < 11; k++) { float a = Mathf.Lerp(35f, 395f, k / 10f) * Mathf.Deg2Rad; l.SetPosition(k, new Vector3(Mathf.Cos(a) * 0.37f, Mathf.Sin(a) * 0.37f, z)); }
                l.SetPosition(11, new Vector3(0.42f, 0.40f, z)); l.SetPosition(12, new Vector3(0.62f, 0.41f, z)); l.SetPosition(13, new Vector3(0.80f, 0.40f, z * 1.2f));
            }
        }
        void Bob(Raft raft, float dt)
        {
            var t = stands[1].transform; t.localPosition = RaftRigs.Float + Vector3.up * (0.03f * Mathf.Sin(clock * 1.7f)); t.localRotation = Quaternion.Euler(0f, 0f, 3f * Mathf.Sin(clock * 1.3f));
            if (sea.State.Velocity.magnitude < 0.5f || (dips -= dt) > 0f) return; dips = 1.4f + Random.value; var w = t.position + raft.transform.forward * 0.4f; w.y = sea.SeaAt(w); Fx.Splash(w, 0.2f);
        }

        // ------------------------------------------------------------ the sail

        const float Top = 2.05f, Foot = 0.72f, Wide = 0.62f;
        void Sail(Transform t, bool blanket)
        {
            t.localPosition = RaftRigs.Mast; var oar = Art.Spawn("item_oar", t, new Vector3(0.25f, 0.12f, 2.2f), Wood).transform; oar.localRotation = Quaternion.Euler(90f, 0f, 0f); oar.localPosition = new Vector3(0f, 1.08f, 0f); // blade down
            Stick(t, new Vector3(-Wide - 0.08f, Top, 0.05f), new Vector3(Wide + 0.08f, Top, 0.05f), 0.045f, Wood); Billow(0f); cloth = Sheet(points); Hang(t, "sail", cloth, blanket ? Wool : Canvas);
            for (int i = -1; i <= 1; i += 2) { var l = Line(t, "sheet", Hemp, 0.02f, 2); l.useWorldSpace = false; l.SetPosition(0, new Vector3(i * Wide, Foot, 0.08f)); l.SetPosition(1, new Vector3(i * 1.25f, 0.02f, -0.55f)); }
        }
        void Billow(float full)
        {
            for (int y = 0; y <= Fine; y++) for (int x = 0; x <= Fine; x++)
                {
                    float u = x * 2f / Fine - 1f, v = y / (float)Fine, belly = (1f - u * u) * Mathf.Sin(Mathf.PI * (0.15f + 0.75f * v)); float flap = (1f - full) * v * 0.05f * Mathf.Sin(clock * 5.3f + u * 2.6f + v * 4f);
                    points[y * (Fine + 1) + x] = new Vector3(u * Wide * (1f - 0.06f * v), Mathf.Lerp(Top, Foot, v) + 0.05f * v * u * u, 0.07f + 0.36f * full * belly + flap);
                }
        }
        void Draw(in LegState s, float dt)
        {
            float off = sea.Plan.Island.Off(s.At); float to = RaftRigs.Pull(s.Heading, sea.Plan.Chart.FirstHeading).magnitude / RaftRigs.SailSpeed * Chart2.Smooth01((off - 6f) / 60f); draws = Mathf.MoveTowards(draws, to, dt * 0.6f);
            Billow(draws * (0.92f + 0.08f * Mathf.Sin(clock * 1.9f))); Both(points); cloth.vertices = points; cloth.RecalculateNormals();
        }

        // ------------------------------------------------------------ over the stern

        void Tow(in LegState s, Raft raft, float dt)
        {
            bool on = s.Rigs.Has(RigKind.Lure); if (!on) { if (line != null) line.gameObject.SetActive(false); if (bait != null) { Object.Destroy(bait); bait = null; } towed = false; return; }
            if (line == null) line = Line(sea.transform, "lure line", Hemp, 0.025f, 10); if (!line.gameObject.activeSelf) line.gameObject.SetActive(true);
            var to = sea.Plan.World(RaftRigs.LureAt(s.At, s.Heading)); if (!towed) { towed = true; lure = raft.transform.TransformPoint(RaftRigs.Cleat); Sfx.PlayAt("splash_small", to, 0.7f); }
            lure = Vector3.Lerp(lure, to, 1f - Mathf.Exp(-1.6f * dt)); lure.y = sea.SeaAt(lure) - 0.05f; var from = raft.transform.TransformPoint(RaftRigs.Cleat);
            for (int i = 0; i < line.positionCount; i++) { float k = i / (line.positionCount - 1f); var p = Vector3.Lerp(from, lure, k); p.y = Mathf.Lerp(from.y, lure.y, 1f - (1f - k) * (1f - k)); line.SetPosition(i, p); }
            int n = s.Rigs.Part(RigKind.Lure, 0); if (n < 0) { if (bait != null) { Object.Destroy(bait); bait = null; Sfx.PlayAt("splash_big", lure, 0.8f); Fx.Splash(lure, 1.2f); } return; }
            if (bait == null) { var d = ItemCatalog.Numbered(n); bait = Art.Spawn("item_" + d.Id, sea.transform, d.Bounds, d.Tint); }
            var way = from - lure; way.y = 0f; bait.transform.SetPositionAndRotation(lure - Vector3.up * 0.08f, Quaternion.LookRotation(way.sqrMagnitude > 0.01f ? way : Vector3.forward) * Quaternion.Euler(0f, 8f * Mathf.Sin(clock * 3f), 60f + 25f * Mathf.Sin(clock * 1.7f)));
        }

        // ------------------------------------------------------------ the torch

        /// Vines are the rope's model in green, and a spear a branch gone over with a blade, until they have models of their own.
        readonly System.Collections.Generic.HashSet<ItemObject> tinted = new System.Collections.Generic.HashSet<ItemObject>(); MaterialPropertyBlock block; float looks;
        void Tints(float dt)
        {
            if ((looks -= dt) > 0f) return; looks = 0.25f; tinted.RemoveWhere(i => i == null);
            foreach (var i in ItemSpawner.Live)
            {
                if (i == null || i.Def.Id != "vine" && i.Def.Id != "spear" || Art.Has("item_" + i.Def.Id) || !tinted.Add(i)) continue; block ??= new MaterialPropertyBlock(); block.SetColor("_BaseColor", i.Def.Id == "vine" ? new Color(0.58f, 0.94f, 0.50f) : new Color(1.25f, 1.12f, 0.95f)); foreach (var r in i.GetComponentsInChildren<Renderer>()) r.SetPropertyBlock(block);
                if (i.Def.Id == "spear") { var tip = Art.Spawn("spear_tip", i.transform, new Vector3(0.045f, 0.045f, 0.24f), new Color(0.86f, 0.73f, 0.52f)).transform; tip.localPosition = new Vector3(0f, 0.05f, 0.98f); tip.localRotation = Quaternion.Euler(0f, 0f, 45f); }
            }
        }

        void Torch(float dt)
        {
            ItemObject it = null; foreach (var i in ItemSpawner.Live) if (i != null && i.Def.Id == "torch" && i.gameObject.activeInHierarchy) it = i; if (it == null) return;
            // Its head, until there is a model with one.
            if (!Art.Has("item_torch") && it.transform.Find("head") == null) { var h = Art.Spawn("torch_head", it.transform, new Vector3(0.13f, 0.2f, 0.13f), new Color(0.35f, 0.28f, 0.2f), new Vector3(0f, 0.62f, 0f)); h.name = "head"; }
            if (!it.Lit) return; var top = it.transform.TransformPoint(new Vector3(0f, 0.72f, 0f)); if (flames == null) flames = Flame(); feed += dt * 26f;
            for (; feed > 1f; feed -= 1f) { var r = Random.insideUnitSphere * 0.05f; flames.Emit(new ParticleSystem.EmitParams { position = top + r, velocity = Vector3.up * (0.55f + 0.4f * Random.value) + r, startSize = 0.11f + 0.07f * Random.value, startLifetime = 0.28f + 0.18f * Random.value, startColor = new Color(1f, 0.72f + 0.2f * Random.value, 0.35f, 0.9f) }, 1); }
            if (Random.value < dt * 0.8f) Fx.Ember(top); if ((crackle -= dt) < 0f) { crackle = 1.2f + Random.value; Sfx.PlayAt("fire_burn", top, 0.3f); }
        }
        ParticleSystem Flame()
        {
            var g = new GameObject("torch flame"); g.SetActive(false); g.transform.SetParent(sea.transform, false); var p = g.AddComponent<ParticleSystem>(); var main = p.main; main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 30; main.playOnAwake = false;
            var emission = p.emission; emission.enabled = false; var shape = p.shape; shape.enabled = false; var size = p.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.7f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0.1f)));
            var colour = p.colorOverLifetime; colour.enabled = true; var fade = new Gradient(); fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.8f, 0.3f, 0.15f), 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) }); colour.color = fade;
            var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = Fx.Glow("Flames", 2.4f); r.renderMode = ParticleSystemRenderMode.Billboard; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; g.SetActive(true); p.Play(); return p;
        }

        // ------------------------------------------------------------ made of nothing but numbers

        static LineRenderer Line(Transform t, string name, Color c, float thick, int many) { var g = new GameObject(name); g.transform.SetParent(t, false); var l = g.AddComponent<LineRenderer>(); l.sharedMaterial = Art.Paint(c); l.positionCount = many; l.startWidth = l.endWidth = thick; l.useWorldSpace = true; return l; }
        static void Stick(Transform t, Vector3 a, Vector3 b, float thick, Color c) { var g = Art.Spawn("rig_stick", t, new Vector3(thick, thick, (b - a).magnitude), c).transform; g.localPosition = (a + b) * 0.5f; g.localRotation = Quaternion.LookRotation(b - a); }
        static GameObject Hang(Transform t, string name, Mesh m, Color c) { var g = new GameObject(name); g.transform.SetParent(t, false); g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterial = Art.Paint(c); return g; }
        internal static GameObject Disc(Transform t, float r, Color c)
        {
            var at = new Vector3[13]; var tri = new int[36]; for (int i = 0; i < 12; i++) { float a = i * 30f * Mathf.Deg2Rad; at[i + 1] = new Vector3(Mathf.Sin(a) * r, 0f, Mathf.Cos(a) * r); tri[i * 3 + 1] = i + 1; tri[i * 3 + 2] = (i + 1) % 12 + 1; }
            var m = new Mesh { vertices = at, triangles = tri }; m.RecalculateNormals(); m.RecalculateBounds(); var g = Hang(t, "rain", m, c); g.AddComponent<OwnsMesh>().Mesh = m; return g;
        }

        /// The second half is the same again, for the other side.
        static void Both(Vector3[] at) { int n = at.Length / 2; System.Array.Copy(at, 0, at, n, n); }
        static Mesh Sheet(Vector3[] at)
        {
            Both(at); int n = at.Length / 2, side = Fine + 1, k = 0; var tri = new int[Fine * Fine * 12];
            for (int y = 0; y < Fine; y++) for (int x = 0; x < Fine; x++) { int a = y * side + x, b = a + 1, c = a + side, d = c + 1; foreach (int i in new[] { a, c, b, b, c, d, n + a, n + b, n + c, n + b, n + d, n + c }) tri[k++] = i; }
            var m = new Mesh { vertices = at, triangles = tri }; m.RecalculateNormals(); m.bounds = new Bounds(Vector3.up, Vector3.one * 4f); return m;
        }
    }

    /// A mesh that goes when what shows it goes.
    sealed class OwnsMesh : MonoBehaviour { internal Mesh Mesh; void OnDestroy() { if (Mesh != null) Destroy(Mesh); } }
}
