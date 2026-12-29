using UnityEngine;

namespace Ahoy
{
    /// <summary>
    /// Works out where a throw will go and draws it: dashes streaming along the arc and a ring where it lands.
    /// Gold means it lands on the raft, white anywhere else, red that it will sink.
    /// </summary>
    public sealed class CaptainAim
    {
        public enum Landing { Air, Solid, Water, Raft }

        public struct Plan
        {
            public Vector3 Origin, Velocity, Point, Normal;
            /// Seconds in the air, about.
            public float Time;
            public Landing Lands;
        }

        const int MaxPoints = 72, RingPoints = 40;
        const float Dash = 0.42f, StepTime = 0.028f;

        static readonly Color White = new Color(1f, 0.97f, 0.88f), Gold = new Color(1f, 0.78f, 0.22f), Red = new Color(1f, 0.36f, 0.26f);

        readonly CaptainHands _hands;
        readonly LineRenderer _arc, _ring, _dot;
        readonly Material _dashes, _plain;
        readonly Texture2D _pill, _soft;
        readonly GameObject _root;
        readonly Vector3[] _path = new Vector3[MaxPoints], _drawn = new Vector3[MaxPoints], _circle = new Vector3[RingPoints];
        readonly Gradient _fade = new Gradient();
        readonly GradientColorKey[] _colourKeys = new GradientColorKey[2];
        readonly GradientAlphaKey[] _alphaKeys = new GradientAlphaKey[4];
        int _count;
        float _show, _flow;
        Color _colour = White;
        Vector3 _raftAt, _raftSpeed; bool _raftKnown;

        public Plan Current { get; private set; }
        /// While aiming: how firmly the view should ride along with the raft, 0..1.
        public float Grip { get; private set; }
        /// Not aiming, but a throw right now would land on the raft. Shown as a gold ring on its deck.
        public bool Ready { get; private set; }

        public CaptainAim(CaptainHands hands, Transform parent)
        {
            _hands = hands;
            _root = new GameObject("Aim");
            _root.transform.SetParent(parent, false);
            _pill = Pill(64, 16); _soft = Pill(16, 16);
            _dashes = Paint(_pill); _plain = Paint(_soft);
            _arc = Line("Arc", _dashes); _ring = Line("Ring", _plain); _dot = Line("Dot", _plain);
            _arc.textureMode = LineTextureMode.Tile; _arc.textureScale = new Vector2(1f / Dash, 1f);
            _ring.loop = true; _ring.alignment = _dot.alignment = LineAlignment.TransformZ;
            _ring.positionCount = RingPoints; _dot.positionCount = 2; _dot.numCapVertices = 6;
            _root.SetActive(false);
        }

        LineRenderer Line(string name, Material m)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root.transform, false);
            var l = go.AddComponent<LineRenderer>();
            l.sharedMaterial = m; l.useWorldSpace = true; l.numCornerVertices = 3;
            l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; l.receiveShadows = false;
            return l;
        }

        static Material Paint(Texture2D t)
        {
            // Always in a build, unlit, uses the line's own colour, and draws under URP.
            var m = new Material(Shader.Find("Sprites/Default")) { mainTexture = t, renderQueue = 3200 };
            return m;
        }

        /// A white rounded bar, soft at the edges, filling a bit over half the width so repeats read as dashes.
        static Texture2D Pill(int w, int h)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapModeU = TextureWrapMode.Repeat, wrapModeV = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            float len = w == h ? w * 4f : w * 0.6f, r = h * 0.5f;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float px = w == h ? 0f : Mathf.Max(0f, Mathf.Abs(x + 0.5f - len * 0.5f - 2f) - (len * 0.5f - r)), py = y + 0.5f - r;
                    float a = Mathf.Clamp01((r - 1f - Mathf.Sqrt(px * px + py * py)) / 2f + 0.5f);
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            t.Apply(true, true);
            return t;
        }

        public void Dispose()
        {
            Object.Destroy(_dashes); Object.Destroy(_plain); Object.Destroy(_pill); Object.Destroy(_soft);
            if (_root != null) Object.Destroy(_root);
        }

        public void Hide() { _show = 0f; Grip = 0f; Ready = false; _flights.Clear(); if (_root != null) _root.SetActive(false); InputReader.LookFriction = 1f; }

        // ------------------------------------------------------------------ working it out

        public void TrackRaft(float dt)
        {
            var raft = Links.Raft?.Transform;
            if (raft == null || dt <= 0f) { _raftKnown = false; return; }
            var p = raft.position;
            if (_raftKnown) _raftSpeed = DeckFooting.Damp(_raftSpeed, Vector3.ClampMagnitude((p - _raftAt) / dt, 4f), 5f, dt);
            else _raftSpeed = Vector3.zero;
            _raftAt = p; _raftKnown = true;
        }

        /// The throw that goes where the camera is looking. onRaft turns off the pull towards the raft.
        public Plan Solve(ItemObject item, Vector3 eye, Vector3 look, Vector3 feet, bool onRaft)
        {
            var def = item.Def;
            var target = LookPoint(eye, look, feet + Vector3.up * 1.2f, def.ThrowRange);
            var g = ShipMotion.Gravity;
            var drift = Vector3.zero;
            var raft = Links.Raft?.Transform;
            InputReader.LookFriction = 1f; Grip = 0f;
            if (raft != null && !onRaft)
            {
                var half = ShipLayout.RaftSize * 0.5f;
                // Where the look crosses the raft's own level, so a glance at its side still counts as aiming at it.
                var up = raft.rotation * Vector3.up;
                float fall = Vector3.Dot(look, up);
                var over = target;
                if (fall < -0.02f)
                {
                    float d = Vector3.Dot(raft.position - eye, up) / fall;
                    if (d > 0f && d < 45f) over = eye + look * d;
                }
                var local = Quaternion.Inverse(raft.rotation) * (over - raft.position);
                bool blocked = (target - eye).sqrMagnitude < (over - eye).sqrMagnitude * 0.8f; // looking at the deck, not past it
                if (!blocked && Mathf.Abs(local.y) < 3f)
                {
                    var aim = new Vector2(local.x, local.z);
                    float strength = ControlSettings.AimAssistStrength * (Controls.UsingGamepad ? 1f : 0.75f);
                    var pulled = AimAssist.Pull(aim, half, strength, out float pull);
                    if (pull > 0.01f)
                    {
                        var on = raft.position + raft.rotation * new Vector3(pulled.x, def.Bounds.y * 0.5f, pulled.y);
                        target = Vector3.Lerp(target, on, Mathf.Max(pull, AimAssist.Outside(aim, half) <= 0f ? 1f : 0f));
                        drift = _raftSpeed * pull;
                    }
                    InputReader.LookFriction = AimAssist.Friction(AimAssist.Outside(aim, half), strength);
                    Grip = AimAssist.Grip(AimAssist.Outside(aim, half), strength);
                }
            }
            var plan = new Plan { Origin = _hands.ReleasePoint(def, target - feet) };
            var shot = ThrowArc.SolveMoving(plan.Origin, target, drift, g, def.Size, def.ThrowRange);
            plan.Velocity = shot.Velocity; plan.Time = shot.Time;
            Trace(ref plan, def, g);
            return plan;
        }

        /// The throw made by pressing the button without aiming. False if it wouldn't land on the raft from here.
        public bool Quick(ItemObject item, Vector3 look, Vector3 feet, bool onRaft, out Plan plan)
        {
            plan = default;
            var raft = Links.Raft?.Transform;
            if (item == null || raft == null || onRaft) return false;
            var def = item.Def; var turn = Quaternion.Inverse(raft.rotation);
            bool alongside = AimAssist.Alongside(feet); float range = alongside ? AimAssist.LoadingRange(def) : def.ThrowRange;
            var from = turn * (feet - raft.position); var facing = turn * new Vector3(look.x, 0f, look.z);
            if (!AimAssist.Quick(new Vector2(from.x, from.z), new Vector2(facing.x, facing.z), ShipLayout.RaftSize * 0.5f, range, alongside, out var spot)) return false;
            var target = raft.position + raft.rotation * new Vector3(spot.x, def.Bounds.y * 0.5f, spot.y);
            var g = ShipMotion.Gravity;
            plan.Origin = _hands.ReleasePoint(def, target - feet);
            var shot = ThrowArc.SolveMoving(plan.Origin, target, _raftSpeed, g, def.Size, range);
            _spot = new Vector3(spot.x, def.Bounds.y * 0.5f, spot.y);
            plan.Velocity = shot.Velocity; plan.Time = shot.Time;
            Trace(ref plan, def, g);
            return plan.Lands == Landing.Raft;
        }

        struct Flight { public ItemObject Item; public Vector3 Spot; public float Left; }
        readonly System.Collections.Generic.List<Flight> _flights = new System.Collections.Generic.List<Flight>();
        Vector3 _spot;

        /// See the last quick throw home: the raft rises and falls while the thing is in the air.
        public void SeeHome(ItemObject item, float seconds) => _flights.Add(new Flight { Item = item, Spot = _spot, Left = seconds });

        public void Guide(float dt)
        {
            var raft = Links.Raft?.Transform;
            for (int i = _flights.Count - 1; i >= 0; i--)
            {
                var f = _flights[i]; f.Left -= dt;
                bool flying = raft != null && f.Item != null && !f.Item.Held && !f.Item.Aboard && f.Item.Body != null && !f.Item.Body.isKinematic;
                if (!flying || f.Left < 0.08f) { _flights.RemoveAt(i); continue; }
                var middle = f.Item.transform.TransformPoint(Vector3.up * (f.Item.Def.Bounds.y * 0.5f));
                f.Item.Body.linearVelocity = AimAssist.Homing(middle, raft.position + raft.rotation * f.Spot, ShipMotion.Gravity, f.Left);
                _flights[i] = f;
            }
        }

        /// What the middle of the screen is pointing at: something solid, or the sea.
        static Vector3 LookPoint(Vector3 eye, Vector3 look, Vector3 chest, float range)
        {
            // Start level with the captain, so things between them and the camera don't count.
            var from = eye + look * Mathf.Max(0f, Vector3.Dot(chest - eye, look));
            float far = 45f;
            if (ShipProbe.Ray(from, look, far, false, out var hit)) far = hit.distance;
            float step = 0.5f;
            for (float d = step; d < far; d += step)
            {
                var p = from + look * d;
                if (ShipProbe.Depth(p) < 0f) { step = 0.5f + d * 0.02f; continue; }
                // Close in on the surface.
                float a = d - step, b = d;
                for (int i = 0; i < 5; i++) { float m = (a + b) * 0.5f; if (ShipProbe.Depth(from + look * m) < 0f) a = m; else b = m; }
                return from + look * b;
            }
            return from + look * Mathf.Min(far, far < 45f ? far : range * 1.5f);
        }

        void Trace(ref Plan plan, ItemDef def, Vector3 g)
        {
            var raft = Links.Raft; var deck = raft?.Transform;
            float radius = Mathf.Clamp(Mathf.Min(def.Bounds.x, def.Bounds.y) * 0.4f, 0.08f, 0.25f);
            _count = 0; _path[_count++] = plan.Origin;
            plan.Lands = Landing.Air; plan.Normal = Vector3.up; plan.Point = plan.Origin;
            var a = plan.Origin;
            for (int i = 1; i < MaxPoints; i++)
            {
                var b = ThrowArc.At(plan.Origin, plan.Velocity, g, i * StepTime);
                var d = b - a; float len = d.magnitude;
                if (deck != null)
                {
                    var up = deck.rotation * Vector3.up;
                    float ha = Vector3.Dot(a - deck.position, up), hb = Vector3.Dot(b - deck.position, up);
                    if (ha >= 0f && hb < 0f)
                    {
                        var on = Vector3.Lerp(a, b, ha / Mathf.Max(1e-4f, ha - hb));
                        if (raft.Contains(on, 0f)) { End(ref plan, on, up, Landing.Raft); return; }
                    }
                }
                if (len > 1e-4f && ShipProbe.Sphere(a, radius, d / len, len, false, out var hit))
                {
                    bool aboard = raft != null && raft.Contains(hit.point, 0f) && deck != null && Mathf.Abs(Vector3.Dot(hit.point - deck.position, deck.up)) < 1.2f;
                    End(ref plan, hit.point, hit.normal, aboard ? Landing.Raft : Landing.Solid); return;
                }
                if (ShipProbe.Depth(b) > 0f) { End(ref plan, b, ShipMotion.WorldUp, Landing.Water); return; }
                _path[_count++] = a = b;
            }
            plan.Point = a;
        }

        void End(ref Plan plan, Vector3 p, Vector3 n, Landing l)
        {
            _path[_count++] = p; plan.Point = p; plan.Normal = n; plan.Lands = l;
        }

        // ------------------------------------------------------------------ drawing it

        public void Draw(bool aiming, ItemObject item, Vector3 eye, Vector3 look, Vector3 feet, bool onRaft, float dt)
        {
            bool on = aiming && item != null;
            Ready = false; Grip = 0f;
            if (on) Current = Solve(item, eye, look, feet, onRaft);
            else
            {
                InputReader.LookFriction = 1f;
                if (Quick(item, look, feet, onRaft, out var quick)) { Ready = true; Current = quick; }
            }
            bool any = on || Ready;
            _show = Mathf.MoveTowards(_show, any ? 1f : 0f, dt * (any ? 9f : 14f));
            _arc.enabled = on;
            if (_show <= 0f || _count < 2) { if (_root.activeSelf) _root.SetActive(false); return; }
            if (!_root.activeSelf) _root.SetActive(true);

            var plan = Current;
            var want = plan.Lands == Landing.Raft ? Gold : plan.Lands == Landing.Water && item != null && item.Def.Sinks ? Red : White;
            _colour = Color.Lerp(want, _colour, Mathf.Exp(-16f * dt));

            // Start a little further along each frame so the dashes stream towards the landing point.
            _flow = Mathf.Repeat(_flow + dt * 1.9f, Dash);
            int n = 0, seg = 0; float skip = _flow;
            while (seg < _count - 1)
            {
                float len = Vector3.Distance(_path[seg], _path[seg + 1]);
                if (skip <= len) break;
                skip -= len; seg++;
            }
            if (seg >= _count - 1) { seg = _count - 2; skip = 0f; }
            _drawn[n++] = Vector3.MoveTowards(_path[seg], _path[seg + 1], skip);
            for (int i = seg + 1; i < _count; i++) _drawn[n++] = _path[i];
            _arc.positionCount = n; _arc.SetPositions(_drawn);
            _arc.startWidth = 0.05f; _arc.endWidth = 0.10f;
            _colourKeys[0] = new GradientColorKey(_colour, 0f); _colourKeys[1] = new GradientColorKey(_colour, 1f);
            _alphaKeys[0] = new GradientAlphaKey(0f, 0f); _alphaKeys[1] = new GradientAlphaKey(0.75f * _show, 0.14f);
            _alphaKeys[2] = new GradientAlphaKey(0.95f * _show, 0.85f); _alphaKeys[3] = new GradientAlphaKey(plan.Lands == Landing.Air ? 0f : _show, 1f);
            _fade.SetKeys(_colourKeys, _alphaKeys);
            _arc.colorGradient = _fade;

            bool land = plan.Lands != Landing.Air;
            _ring.enabled = _dot.enabled = land;
            if (!land) return;
            float beat = 1f + 0.07f * Mathf.Sin(UnityEngine.Time.time * 7f), big = plan.Lands == Landing.Raft ? 0.42f : 0.34f;
            float r = big * beat * Mathf.Lerp(1.8f, 1f, _show);
            var normal = plan.Normal.sqrMagnitude > 0.01f ? plan.Normal.normalized : Vector3.up;
            var x = Vector3.Cross(normal, Mathf.Abs(normal.z) < 0.9f ? Vector3.forward : Vector3.right).normalized; var y = Vector3.Cross(normal, x);
            var c = plan.Point + normal * 0.05f;
            for (int i = 0; i < RingPoints; i++)
            {
                float a = i * Mathf.PI * 2f / RingPoints;
                _circle[i] = c + (x * Mathf.Cos(a) + y * Mathf.Sin(a)) * r;
            }
            _ring.SetPositions(_circle);
            // TransformZ alignment lays the ribbon flat when the transform faces along the normal.
            _ring.transform.rotation = _dot.transform.rotation = Quaternion.LookRotation(-normal, x);
            _ring.startWidth = _ring.endWidth = 0.055f;
            var col = _colour; col.a = _show; _ring.startColor = _ring.endColor = col;
            _dot.SetPosition(0, c - x * 0.01f); _dot.SetPosition(1, c + x * 0.01f);
            _dot.startWidth = _dot.endWidth = 0.12f; _dot.startColor = _dot.endColor = col;
        }
    }
}
