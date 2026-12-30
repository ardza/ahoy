using UnityEngine;
using UnityEngine.Rendering;

namespace Ahoy
{
    /// <summary>
    /// One-shot effects anyone may call. Positions are ship space; sizes are roughly metres (0.3 a plop, 1 a person, 2 a mast).
    /// Safe to call before the look has started: nothing happens.
    /// </summary>
    public static class Fx
    {
        static ParticleSystem _mist, _drops, _flung, _dust, _smoke, _embers, _chips, _bubbles;
        static bool _ready;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { _ready = false; _mist = _drops = _flung = _dust = _smoke = _embers = _chips = _bubbles = null; }

        /// Something went into the water, or water came over something.
        public static void Splash(Vector3 pos, float size) => Spray(pos, ShipMotion.WorldUp, Mathf.Clamp(size, 0.15f, 3f), 0.55f);

        /// A wave breaking against the hull: taller, mistier, thrown along dir.
        public static void WaveHit(Vector3 pos, Vector3 dir, float size) => Spray(pos, dir.normalized, Mathf.Clamp(size, 0.3f, 3f) * 1.35f, 0.42f);

        /// The top of a wave, torn off and carried away by the wind.
        internal static void Spindrift(Vector3 pos, Vector3 vel)
        {
            if (!_ready) return;
            for (int i = Count(3f, LookSettings.SprayShare); i > 0; i--)
                Emit(_mist, pos + Random.insideUnitSphere * 0.6f, vel * Random.Range(0.6f, 1f), Random.Range(0.5f, 1.5f), Random.Range(0.5f, 1.1f), new Color(1f, 1f, 1f, Random.Range(0.16f, 0.4f)));
            for (int i = Count(4f, LookSettings.SprayShare); i > 0; i--)
                Emit(_drops, pos + Random.insideUnitSphere * 0.5f, vel * Random.Range(0.8f, 1.3f) + Random.insideUnitSphere * 1.5f, Random.Range(0.02f, 0.05f), Random.Range(0.5f, 1f), new Color(1f, 1f, 1f, 0.6f));
        }

        static void Spray(Vector3 pos, Vector3 dir, float size, float spread)
        {
            if (!_ready) return;
            // A handful of water makes drops and no mist: mist that small looks like powder.
            float little = Mathf.InverseLerp(0.15f, 0.5f, size), share = LookSettings.SprayShare, throwSpeed = (3.2f + 3.4f * Mathf.Sqrt(size)) * Mathf.Lerp(0.38f, 1f, little);
            int soft = size <= 0.4f ? 0 : Count((5f + 9f * size) * Mathf.InverseLerp(0.4f, 0.8f, size), share), beads = Count(9f + 26f * size, share);
            for (int i = 0; i < soft; i++)
            {
                var d = (dir + Random.insideUnitSphere * spread).normalized;
                Emit(_mist, pos + Random.insideUnitSphere * 0.35f * size, d * throwSpeed * Random.Range(0.35f, 0.85f), Random.Range(0.55f, 1.25f) * size, Random.Range(0.7f, 1.5f), new Color(0.93f, 1f, 1f, Random.Range(0.28f, 0.55f)));
            }
            for (int i = 0; i < beads; i++)
            {
                var d = (dir + Random.insideUnitSphere * spread * 1.25f).normalized;
                float s = Mathf.Lerp(0.02f, 0.085f, Random.value * Random.value) * Mathf.Lerp(0.8f, 1.5f, size / 3f);
                Emit(_drops, pos + Random.insideUnitSphere * 0.2f * size, d * throwSpeed * Random.Range(0.6f, 1.25f), s, Random.Range(0.6f, 1.3f), new Color(0.95f, 1f, 1f, Random.Range(0.45f, 0.85f)));
            }
        }

        /// Something big and heavy breaks out of the sea or falls into it: a crown of torn water standing on the surface, its strings
        /// breaking into drops, and a ring of foam where it stood. go: the way it moves, metres a second. axis: along its body. half, across: half its length and width.
        internal static void Heave(Vector3 pos, float size, Vector3 go, Vector3 axis, float half, float across)
        {
            if (!_ready) return;
            var at = ShipMotion.ShipToWorld(pos); var g = ShipMotion.ShipToWorld(go); var x = ShipMotion.ShipToWorld(axis); x.y = 0f; x.Normalize(); var side = new Vector3(x.z, 0f, -x.x);
            float own = Random.Range(0f, 20f), wide = Mathf.Sqrt(size), speed = new Vector2(g.x, g.z).magnitude; g.y = 0f;
            Crown.Throw(pos, new Vector2(at.x, at.z), size, own, new Vector2(g.x, g.z), new Vector2(x.x, x.z), half, across);
            for (int i = Count(70f + 60f * size, LookSettings.SprayShare); i > 0; i--)
            {
                // By the same sums as the sheet (AhoyCrown.hlsl), so that they come off its rim and its strings.
                float a = Random.value * Mathf.PI * 2f, finger = Crown.Finger(a, own); if (Random.value > 0.25f + finger) continue;
                var foot = x * (Mathf.Cos(a) * half) + side * (Mathf.Sin(a) * across); var away = foot.normalized; float lead = speed > 0.01f ? Vector3.Dot(away, g / speed) * Mathf.Clamp01(speed) : 0f;
                float up = (1.9f + 2.1f * wide) * (0.50f + 0.70f * finger) * (1f + 0.35f * lead) * Mathf.Lerp(0.5f, 1.08f, Mathf.Sqrt(Random.value));
                var v = away * ((0.55f + 0.85f * finger) * wide * Random.Range(0.7f, 1.3f)) + g * Random.Range(0.8f, 1.15f); v.y = up;
                Emit(_flung, pos + ShipMotion.WorldToShipPoint(foot * Random.Range(0.9f, 1.1f)), ShipMotion.WorldToShipPoint(v), Mathf.Lerp(0.018f, 0.065f, Random.value * Random.value), 2f * up / Crown.Falls * 1.05f, new Color(0.95f, 1f, 1f, Random.Range(0.6f, 0.95f)));
            }
        }

        /// One bead of water running off something wet.
        internal static void Drip(Vector3 pos, Vector3 vel)
        {
            if (_ready && Random.value < LookSettings.SprayShare) Emit(_drops, pos, vel, Random.Range(0.025f, 0.07f), Random.Range(0.4f, 0.8f), new Color(0.95f, 1f, 1f, Random.Range(0.5f, 0.85f)));
        }

        /// Something heavy landed or slid: a low ring of dust and wet grit.
        public static void Dust(Vector3 pos, float size)
        {
            if (!_ready) return;
            size = Mathf.Clamp(size, 0.2f, 3f);
            for (int i = Count(6f + 8f * size, LookSettings.SprayShare); i > 0; i--)
            {
                float a = Random.value * Mathf.PI * 2f;
                var d = new Vector3(Mathf.Cos(a), 0.18f, Mathf.Sin(a));
                Emit(_dust, pos + d * 0.2f * size, d * Random.Range(0.8f, 2.2f) * Mathf.Sqrt(size), Random.Range(0.35f, 0.8f) * size, Random.Range(0.5f, 1.1f), new Color(0.86f, 0.74f, 0.58f, Random.Range(0.25f, 0.45f)));
            }
        }

        /// Splinters and chips of a colour, with a little dust.
        public static void Debris(Vector3 pos, float size) => Debris(pos, size, new Color(0.62f, 0.38f, 0.20f));
        public static void Debris(Vector3 pos, float size, Color tint)
        {
            if (!_ready) return;
            size = Mathf.Clamp(size, 0.2f, 3f);
            for (int i = Count(6f + 14f * size, LookSettings.SprayShare); i > 0; i--)
            {
                var d = (ShipMotion.WorldUp + Random.insideUnitSphere).normalized;
                Emit(_chips, pos + Random.insideUnitSphere * 0.25f * size, d * Random.Range(2f, 6f) * Mathf.Sqrt(size), Random.Range(0.06f, 0.24f) * Mathf.Sqrt(size), Random.Range(0.9f, 1.8f), tint * Random.Range(0.7f, 1.15f));
            }
            Dust(pos, size * 0.7f);
        }

        /// A soft round puff: smoke, steam, a pickup's poof.
        public static void Puff(Vector3 pos, float size) => Puff(pos, size, new Color(0.95f, 0.93f, 0.88f, 0.5f));
        public static void Puff(Vector3 pos, float size, Color tint)
        {
            if (!_ready) return;
            size = Mathf.Clamp(size, 0.1f, 4f);
            for (int i = Count(5f + 4f * size, 1f); i > 0; i--)
                Emit(_smoke, pos + Random.insideUnitSphere * 0.15f * size, Random.insideUnitSphere * 0.9f * size + ShipMotion.WorldUp * 0.5f, Random.Range(0.4f, 0.8f) * size, Random.Range(0.6f, 1.2f), tint);
        }

        public static void Ember(Vector3 pos)
        {
            if (!_ready) return;
            Emit(_embers, pos, ShipMotion.WorldUp * Random.Range(0.6f, 1.8f) + Random.insideUnitSphere * 0.6f, Random.Range(0.03f, 0.075f), Random.Range(1.6f, 3.6f), Color.Lerp(new Color(1f, 0.35f, 0.08f), new Color(1f, 0.72f, 0.28f), Random.value));
        }

        /// A bubble or two, wherever something breathes or thrashes under water.
        public static void Bubbles(Vector3 pos, int count)
        {
            if (!_ready) return;
            for (int i = 0; i < count; i++)
                Emit(_bubbles, pos + Random.insideUnitSphere * 0.35f, ShipMotion.WorldUp * Random.Range(0.3f, 0.9f) + Random.insideUnitSphere * 0.35f, Mathf.Lerp(0.012f, 0.05f, Random.value * Random.value), Random.Range(0.6f, 1.3f), new Color(0.85f, 1f, 1f, Random.Range(0.35f, 0.7f)));
        }

        static int Count(float n, float share) => Mathf.Max(1, Mathf.RoundToInt(n * share));

        static void Emit(ParticleSystem ps, Vector3 pos, Vector3 vel, float size, float life, Color c)
        {
            var e = new ParticleSystem.EmitParams { position = pos, velocity = vel, startSize = size, startLifetime = life, startColor = c, applyShapeToPosition = false };
            ps.Emit(e, 1);
        }

        internal static void Begin(Transform parent)
        {
            if (LookAssets.Particle == null) return;
            _mist = System("Mist", parent, 700, Paint("Mist", 0f, 1.3f, 0.7f), 4, 2.6f, 0.9f);
            _drops = System("Drops", parent, 2200, Paint("Drops", 1f, 1f, 0.08f), 1, 0.7f, 0.1f);
            _flung = System("Flung", parent, 900, Paint("Flung", 1f, 1f, 0.03f), 1, 0.7f, 0.05f);
            var streak = _flung.GetComponent<ParticleSystemRenderer>(); streak.renderMode = ParticleSystemRenderMode.Stretch; streak.lengthScale = 1f; streak.velocityScale = 0.022f; var straight = _flung.main; straight.startRotation = 0f; // drawn out the faster it flies
            Crown.Begin(parent);
            _dust = System("Dust", parent, 260, Paint("Dust", 0f, 0.6f, 0.3f), 4, 2.2f, 3.2f);
            _smoke = System("Smoke", parent, 260, Paint("Smoke", 0f, 0.8f, 0.4f), 4, 2.4f, 2.4f);
            var glow = Paint("Embers", 2f, 0f, 0.05f);
            glow.SetColor("_Tint", new Color(7f, 7f, 7f, 1f));
            _embers = System("Embers", parent, 160, glow, 1, 0.4f, 0.3f);
            var noise = _embers.noise;
            noise.enabled = true; noise.strength = 1.6f; noise.frequency = 0.45f; noise.scrollSpeed = 0.6f;
            _bubbles = System("Bubbles", parent, 160, Paint("Bubbles", 1f, 0.6f, 0.05f), 1, 1.25f, 0.8f);
            _chips = Chips(parent);
            _ready = true;
        }

        /// For flames: the light adds up. Null where nothing is drawn.
        internal static Material Glow(string name, float bright) { if (LookAssets.Particle == null) return null; var m = Paint(name, 2f, 0f, 0.05f); m.SetColor("_Tint", new Color(bright, bright, bright, 1f)); return m; }

        static Material Paint(string name, float mode, float glow, float soft)
        {
            var m = LookAssets.Make(LookAssets.Particle, name);
            m.SetTexture("_MainTex", LookAssets.Puff);
            m.SetFloat("_Mode", mode); m.SetFloat("_SunThrough", glow); m.SetFloat("_Softness", soft);
            return m;
        }

        /// grow: size at the end of life compared with the start. drag: how fast it loses speed.
        static ParticleSystem System(string name, Transform parent, int max, Material mat, int tiles, float grow, float drag)
        {
            var go = new GameObject(name);
            go.SetActive(false);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = max; main.playOnAwake = false; main.loop = true;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = 0f;
            var emission = ps.emission; emission.enabled = false;
            var shape = ps.shape; shape.enabled = false;
            var force = ps.forceOverLifetime; force.enabled = true; force.space = ParticleSystemSimulationSpace.World;
            var slow = ps.limitVelocityOverLifetime; slow.enabled = true; slow.limit = 60f; slow.dampen = 0f; slow.drag = drag; slow.multiplyDragByParticleSize = false; slow.multiplyDragByParticleVelocity = false;
            var size = ps.sizeOverLifetime; size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(grow > 1f ? grow : 1f, grow > 1f ? new AnimationCurve(new Keyframe(0f, 1f / grow, 0f, 2.2f), new Keyframe(1f, 1f)) : new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, grow)));
            var color = ps.colorOverLifetime; color.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.08f), new GradientAlphaKey(0.8f, 0.45f), new GradientAlphaKey(0f, 1f) });
            color.color = fade;
            if (tiles > 1)
            {
                var sheet = ps.textureSheetAnimation; sheet.enabled = true;
                sheet.numTilesX = tiles; sheet.numTilesY = tiles;
                sheet.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
                sheet.startFrame = new ParticleSystem.MinMaxCurve(0f, 0.999f);
                var spin = ps.rotationOverLifetime; spin.enabled = true; spin.z = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f);
            }
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.sortMode = tiles > 1 ? ParticleSystemSortMode.Distance : ParticleSystemSortMode.None;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.maxParticleSize = 1.2f;
            go.SetActive(true);
            ps.Play();
            return ps;
        }

        static ParticleSystem Chips(Transform parent)
        {
            var ps = System("Chips", parent, 220, LookAssets.Paint(new Color(0.62f, 0.38f, 0.20f)), 1, 1f, 0.1f);
            var main = ps.main;
            main.startRotation3D = true;
            main.startRotationX = main.startRotationY = main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            var color = ps.colorOverLifetime; color.enabled = false;
            var size = ps.sizeOverLifetime;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.75f, 1f), new Keyframe(1f, 0f)));
            var spin = ps.rotationOverLifetime; spin.enabled = true; spin.separateAxes = true;
            spin.x = new ParticleSystem.MinMaxCurve(-9f, 9f); spin.y = new ParticleSystem.MinMaxCurve(-9f, 9f); spin.z = new ParticleSystem.MinMaxCurve(-9f, 9f);
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Mesh;
            r.mesh = Splinter();
            r.alignment = ParticleSystemRenderSpace.World;
            r.shadowCastingMode = ShadowCastingMode.On;
            return ps;
        }

        // a rough sliver of plank, one unit long
        static Mesh Splinter()
        {
            var p = new[] { new Vector3(-0.5f, -0.05f, -0.10f), new Vector3(0.5f, -0.03f, -0.02f), new Vector3(0.46f, 0.02f, 0.05f), new Vector3(-0.42f, 0.06f, 0.12f), new Vector3(-0.44f, 0.07f, -0.08f), new Vector3(0.40f, 0.05f, 0f) };
            var tri = new[] { 0, 4, 1, 4, 5, 1, 4, 3, 5, 3, 2, 5, 0, 3, 4, 1, 5, 2, 0, 1, 3, 1, 2, 3 };
            var v = new Vector3[tri.Length]; var t = new int[tri.Length];
            for (int i = 0; i < tri.Length; i++) { v[i] = p[tri[i]]; t[i] = i; }
            var m = new Mesh { name = "Splinter", hideFlags = HideFlags.DontSave, vertices = v, triangles = t };
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        /// Down leans with the world, so everything airborne falls the right way as the ship heels.
        internal static void Tick()
        {
            if (!_ready) return;
            var g = -ShipMotion.WorldUp * ShipMotion.GravityStrength;
            var wind = ShipMotion.WorldToShip * new Vector3(2.6f, 0f, 1.5f) * (0.5f + ShipMotion.Violence);
            Push(_mist, g * 0.22f + wind * 0.8f); Push(_drops, g * 0.62f + wind * 0.2f); Push(_flung, g + wind * 0.1f); Push(_dust, g * 0.02f + wind * 0.15f);
            Push(_smoke, -g * 0.03f + wind * 0.3f); Push(_embers, -g * 0.06f + wind * 1.2f); Push(_chips, g * 0.8f);
            Push(_bubbles, -g * 0.06f);
        }

        static void Push(ParticleSystem ps, Vector3 f)
        {
            var m = ps.forceOverLifetime;
            m.x = f.x; m.y = f.y; m.z = f.z;
        }

        internal static void Clear()
        {
            if (!_ready) return;
            _mist.Clear(); _drops.Clear(); _flung.Clear(); Crown.Clear(); _dust.Clear(); _smoke.Clear(); _embers.Clear(); _chips.Clear(); _bubbles.Clear();
        }

        internal static void End() { _ready = false; Crown.End(); }
    }
}
