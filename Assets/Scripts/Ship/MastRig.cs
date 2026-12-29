using UnityEngine;

namespace Ahoy
{
    /// <summary>
    /// The mast. At 0:40 it groans and its shadow slides over the deck; at 0:42 it comes down through the gangway
    /// and lies there as a way out towards the raft, its tip riding the swell. All scripted: same every time.
    /// </summary>
    [DefaultExecutionOrder(-790)]
    public sealed class MastRig : MonoBehaviour
    {
        public enum Phase { Standing, Warning, Falling, Down }

        public static MastRig Current { get; private set; }
        public Phase State { get; private set; }
        /// Degrees the tip is raised once down.
        public float Lift => _lift;

        const float FallSeconds = 1.05f;

        Transform _model, _stump, _shadow, _shrouds, _nest;
        MovingDeck _walk;
        Collider _standing;
        Collider[] _treads;
        Material _shadowPaint;
        Vector3 _standScale;
        float _t, _lift, _liftV, _settle;
        bool _solid;
        /// Called when it hits, to clear loose cargo from under it.
        public System.Action Landed = () => { };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        public void Build(Transform parent)
        {
            Current = this;
            float h = ShipLayout.MastHeight;
            var brown = new Color(0.5f, 0.33f, 0.2f);
            _model = Art.Spawn("ship_mast", parent, new Vector3(ShipLayout.MastRadius * 2f, h, ShipLayout.MastRadius * 2f), brown, new Vector3(0f, h * 0.5f, 0f)).transform;
            _standScale = _model.localScale;
            // Parts that part company with the mast, if the model has them: rigging tied to the hull, and the nest.
            foreach (var t in _model.GetComponentsInChildren<Transform>(true))
            {
                if (t == _model) continue;
                if (t.name.StartsWith("shrouds")) _shrouds = t;
                else if (t.name.StartsWith("nest")) _nest = t;
            }
            _stump = Art.Spawn("ship_mast_stump", parent, new Vector3(ShipLayout.MastRadius * 2f, ShipSolids.StumpHeight, ShipLayout.MastRadius * 2f), brown, new Vector3(0f, ShipSolids.StumpHeight * 0.5f, 0f)).transform;
            _stump.localPosition = ShipLayout.MastBase;

            // Two posts: the tall one goes when the mast does, the stump stays put.
            _standing = Post(parent, "mast collider", h);
            Post(parent, "stump collider", ShipSolids.StumpHeight);

            var walk = new GameObject("fallen mast");
            walk.transform.SetParent(parent, false);
            _walk = walk.AddComponent<MovingDeck>();
            walk.AddComponent<Rigidbody>().isKinematic = true;
            _treads = new[]
            {
                Tread(walk.transform, "on deck", 0f, FallenMast.DeckPart, FallenMast.DeckHalf, FallenMast.ButtRamp),
                Tread(walk.transform, "over the side", FallenMast.DeckPart, FallenMast.Length, FallenMast.OuterHalf, 0f),
            };
            _shadow = MakeShadow(parent);
            ResetMast();
        }

        void OnDestroy() { if (_shadowPaint != null) Destroy(_shadowPaint); }

        static Collider Post(Transform parent, string name, float height)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = ShipLayout.MastBase;
            var c = go.AddComponent<CapsuleCollider>();
            c.radius = ShipLayout.MastRadius;
            c.height = height + ShipLayout.MastRadius;
            c.center = new Vector3(0f, (height - ShipLayout.MastRadius) * 0.5f, 0f);
            return c;
        }

        /// A low bank with a flat top, in the fallen mast's own space: z along it, origin on its centre line at the butt.
        static Collider Tread(Transform parent, string name, float s0, float s1, float half, float ramp)
        {
            float r = FallenMast.Radius, top = FallenMast.TopHalf;
            var p = new[]
            {
                new Vector3(-half, -r, s0), new Vector3(half, -r, s0), new Vector3(-half, -r, s1), new Vector3(half, -r, s1),
                new Vector3(-top, r, s0 + ramp), new Vector3(top, r, s0 + ramp), new Vector3(-top, r, s1), new Vector3(top, r, s1),
            };
            var m = new Mesh { name = name, vertices = p };
            m.triangles = new[] { 0, 4, 1, 1, 4, 5, 2, 3, 6, 3, 7, 6, 0, 2, 4, 2, 6, 4, 1, 5, 3, 3, 5, 7, 4, 6, 5, 5, 6, 7, 0, 1, 2, 1, 3, 2 };
            m.RecalculateBounds();
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var c = go.AddComponent<MeshCollider>();
            c.convex = true;
            c.sharedMesh = m;
            return c;
        }

        Transform MakeShadow(Transform parent)
        {
            // Dark along the middle, soft at the sides, and it gathers from faint to black as the mast comes over.
            var tex = new Texture2D(32, 4, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "mast shadow" };
            for (int x = 0; x < 32; x++)
            {
                float d = Mathf.Abs((x + 0.5f) / 16f - 1f), a = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.35f, 1f, d));
                for (int y = 0; y < 4; y++) tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            tex.Apply();
            var m = new Mesh { name = "mast shadow" };
            m.vertices = new[] { new Vector3(-0.5f, 0f, 0f), new Vector3(0.5f, 0f, 0f), new Vector3(-0.5f, 0f, 1f), new Vector3(0.5f, 0f, 1f) };
            m.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
            m.triangles = new[] { 0, 2, 1, 1, 2, 3 };
            m.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            m.RecalculateNormals();
            var shader = Shader.Find("Sprites/Default"); // always included in builds
            _shadowPaint = shader != null ? new Material(shader) { mainTexture = tex } : Art.Paint(Color.black);
            var go = ShipBuilder.Show("mast shadow", m, _shadowPaint, parent);
            var r = go.GetComponent<Renderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            go.transform.localPosition = new Vector3(ShipLayout.MastBase.x, 0.025f, ShipLayout.MastBase.z);
            go.transform.localRotation = Quaternion.LookRotation(FallenMast.Along);
            return go.transform;
        }

        public void ResetMast()
        {
            State = Phase.Standing;
            _t = _lift = _liftV = 0f;
            _solid = false;
            _model.localScale = _standScale;
            _model.SetPositionAndRotation(ShipLayout.MastBase, Quaternion.identity);
            _stump.gameObject.SetActive(false);
            if (_shrouds != null) _shrouds.gameObject.SetActive(true);
            if (_nest != null) _nest.gameObject.SetActive(true);
            _standing.enabled = true;
            foreach (var c in _treads) c.enabled = false;
            _shadow.gameObject.SetActive(false);
            _walk.Cut();
        }

        public void Warn()
        {
            if (State != Phase.Standing) return;
            State = Phase.Warning;
            _t = 0f;
            _shadow.gameObject.SetActive(true);
            Sfx.PlayAt("wood_crack", ShipLayout.MastBase + Vector3.up * 2f, 1f);
            Links.Shake(0.25f, ShipLayout.MastBase);
        }

        public void Fall()
        {
            if (State == Phase.Falling || State == Phase.Down) return;
            State = Phase.Falling;
            _t = 0f;
            _shadow.gameObject.SetActive(true);
            _standing.enabled = false;
            _stump.gameObject.SetActive(true);
            if (_shrouds != null) _shrouds.gameObject.SetActive(false);
            // The broken part is shorter: what's missing is the stump.
            _model.localScale = new Vector3(_standScale.x, _standScale.y * FallenMast.Length / ShipLayout.MastHeight, _standScale.z);
            Sfx.PlayAt("wood_crack", ShipLayout.MastBase + Vector3.up, 1f);
            Debris.Burst(ShipLayout.MastBase + Vector3.up * 1.2f, 9, 0.28f, new Color(0.7f, 0.5f, 0.3f), Vector3.up * 3f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            switch (State)
            {
                case Phase.Warning:
                {
                    _t += dt;
                    float k = Mathf.Clamp01(_t / HazardSchedule.MastWarningLead);
                    float lean = 1.2f * k + 3.2f * k * k * k + Mathf.Sin(ShipMotion.SeaTime * 31f) * 0.12f * k;
                    Pose(ShipLayout.MastBase, lean);
                    Shade(Mathf.Lerp(0.15f, 0.62f, k), Mathf.Lerp(1.6f, 1.15f, k), Mathf.Lerp(3f, 4.05f, k));
                    break;
                }
                case Phase.Falling:
                {
                    _t += dt / FallSeconds;
                    float k = Mathf.Clamp01(_t);
                    float swing = k * k * (0.35f + 0.65f * k * k);
                    var foot = Vector3.Lerp(ShipLayout.MastBase + Vector3.up * ShipSolids.StumpHeight, FallenMast.Butt, Mathf.SmoothStep(0f, 1f, k));
                    _lift = FallenMast.LiftFor(ShipSolids.SeaHeight(FallenMast.PointAt(FallenMast.Length, 0f).x, FallenMast.PointAt(FallenMast.Length, 0f).z)) * 0.5f;
                    Pose(foot, Mathf.Lerp(4.4f, 90f - _lift, swing));
                    Shade(Mathf.Lerp(0.62f, 0.8f, k), 1f, 4.05f);
                    if (k >= 1f) Land();
                    break;
                }
                case Phase.Down:
                {
                    var tip = FallenMast.PointAt(FallenMast.Length, _lift);
                    float want = FallenMast.LiftFor(ShipSolids.SeaHeight(tip.x, tip.z));
                    _lift = Mathf.SmoothDamp(_lift, want, ref _liftV, 0.4f, 45f, dt);
                    Pose(FallenMast.Butt, 90f - _lift);
                    var dir = (FallenMast.PointAt(1f, _lift) - FallenMast.Butt).normalized;
                    _walk.MoveTo(FallenMast.Butt, Quaternion.LookRotation(dir, Vector3.up), dt);
                    if (!_solid) MakeSolid(dt);
                    Physics.SyncTransforms();
                    break;
                }
            }
        }

        /// Swings about the foot in the direction of the fall, turning as it goes so the yard ends up lying flat.
        void Pose(Vector3 foot, float degrees)
        {
            var along = FallenMast.Along;
            var axis = Vector3.Cross(Vector3.up, along);
            float twist = -Mathf.Atan2(axis.z, axis.x) * Mathf.Rad2Deg * Mathf.InverseLerp(8f, 75f, degrees);
            _model.SetPositionAndRotation(foot, Quaternion.AngleAxis(degrees, axis) * Quaternion.Euler(0f, twist, 0f));
        }

        void Shade(float dark, float width, float length)
        {
            _shadow.localScale = new Vector3(width, 1f, length);
            _shadowPaint.color = new Color(0.02f, 0.03f, 0.06f, dark);
        }

        void Land()
        {
            State = Phase.Down;
            _shadow.gameObject.SetActive(false);
            if (_nest != null) _nest.gameObject.SetActive(false); // smashed: it would block the way across
            _settle = 0f;
            _liftV = 26f; // bounces off the sea
            _walk.MoveTo(FallenMast.Butt, Quaternion.LookRotation(FallenMast.Along, Vector3.up), 0f);
            var mid = FallenMast.PointAt(3.2f, 0f);
            Sfx.PlayAt("mast_fall", mid, 1f);
            Sfx.PlayAt("splash_big", FallenMast.PointAt(FallenMast.Length * 0.8f, 0f), 1f);
            Links.Shake(1f, mid);
            Debris.Burst(mid, 14, 0.3f, new Color(0.66f, 0.46f, 0.28f), Vector3.up * 5f);
            Landed();

            var who = Links.Player;
            if (who == null || !Under(who.Transform.position, 0.35f, out float side)) return;
            var out_ = Vector3.Cross(Vector3.up, FallenMast.Along) * Mathf.Sign(side);
            who.Stumble(out_ * 5.5f + Vector3.up * 3f, 1.1f);
        }

        static bool Under(Vector3 p, float extra, out float side)
        {
            FallenMast.Locate(p.x, p.z, 0f, out float s, out side);
            return p.y > -0.4f && p.y < 2f && s > -0.3f && s < FallenMast.Length && Mathf.Abs(side) < FallenMast.DeckHalf + extra;
        }

        /// Turns the walkway on once the captain has been knocked clear, or lifts them onto it if they haven't.
        void MakeSolid(float dt)
        {
            _settle += dt;
            var who = Links.Player;
            if (who != null && Under(who.Transform.position, 0.35f, out _))
            {
                if (_settle < 0.45f) return;
                var p = who.Transform.position;
                float top = FallenMast.TopAt(p.x, p.z, _lift);
                if (top > p.y) who.Teleport(new Vector3(p.x, top + 0.05f, p.z), who.Transform.eulerAngles.y);
            }
            _solid = true;
            foreach (var c in _treads) c.enabled = true;
        }

        /// Where a point that was on the standing mast is now. What breaks off starts at the top of the stump.
        public Vector3 Carried(Vector3 standing)
        {
            var from = ShipLayout.MastBase;
            if (State == Phase.Falling || State == Phase.Down) from.y += ShipSolids.StumpHeight;
            return _model.position + _model.rotation * (standing - from);
        }

        /// Height of the walkway at a spot, or negative infinity.
        public float TopAt(float x, float z) => State == Phase.Down ? FallenMast.TopAt(x, z, _lift) : float.NegativeInfinity;
    }
}
