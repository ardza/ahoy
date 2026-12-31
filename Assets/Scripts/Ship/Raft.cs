using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ahoy
{
    /// <summary>
    /// The raft: rides the same waves the player sees, drifts off as the clock runs, catches what lands on it,
    /// stows it neatly and sinks lower under the weight.
    /// It takes everything that reaches it: time is what stops the player saving it all, never room. Moves in Update, before the captain does.
    /// </summary>
    [DefaultExecutionOrder(-800)]
    public sealed class Raft : MonoBehaviour, IRaft
    {
        public static Raft Current { get; private set; }

        sealed class Stowed
        {
            public ItemObject Item;
            public Vector3 FromPos, ToPos;
            public Quaternion FromRot, ToRot;
            public float T, Hop;
            /// Quiet: only moved over to make room, so no thump.
            public bool Landed, Quiet;
        }

        const float Thick = 0.32f, Settle = 0.38f;
        const float CatchMargin = 0.3f, CatchMarginCrewed = 1.0f, HookReach = 2.4f, HookEvery = 1.3f;

        /// Out at sea, by LegSea: where on the water she is, which way she points, and the highest ground under her.
        internal void Sail(Vector3 at, float yaw, bool aground, float ground, bool cut)
        {
            _sail = at; _sailYaw = yaw; _sailGround = ground; Beached = aground;
            if (cut) { CastOff = ComeCloser = false; _bob = _bobV = _riseV = _dipV = 0f; _slopeV = Vector2.zero; _settled = aground ? 1f : 0f; Hangs = default; Deck.Cut(); RideSea(0f, true); }
        }
        /// Something hit her from below: she jumps, and heels over towards that side. x to starboard, y to the bow.
        internal void Knock(Vector2 towards, float hard = 1f) { _bobV += 0.9f * hard; _slopeV -= towards * (1.1f * hard); }
        /// Something heavy hangs on that side of her: she dips there as long as this is set. How steeply, x to starboard, y to the bow.
        internal Vector2 Hangs;
        /// Worn or full of water: which way she lists for good, as Hangs, and how high she lies of what she would. Set out at sea only.
        internal Vector2 Lists; internal Func<float, float> Lies;
        /// Resting on the bottom.
        public bool Beached { get; private set; }
        Vector3 _sail; float _sailYaw, _sailGround, _settled;

        /// The same swell and the same weight as beside the ship. On the sand she lies still and follows only its height.
        void RideSea(float dt, bool snap)
        {
            float t = ShipMotion.SeaTime, a = _sailYaw * Mathf.Deg2Rad, hx = RaftNow.Deck.x * 0.5f, hz = RaftNow.Deck.y * 0.5f;
            Vector3 bow = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)), side = new Vector3(bow.z, 0f, -bow.x);
            float At(Vector3 p) => ShipMotion.WaveHeight(p.x, p.z, t);
            float mid = At(_sail), e = At(_sail + side * hx), w = At(_sail - side * hx), n = At(_sail + bow * hz), s = At(_sail - bow * hz);
            _settled = snap ? _settled : Mathf.MoveTowards(_settled, Beached ? 1f : 0f, dt * 1.6f);
            float still = Mathf.SmoothStep(0f, 1f, _settled), heft = RaftRules.Heft(Load), board = RaftRules.Freeboard(Load, _crew.Count); if (Lies != null) board = Lies(board);
            float rise = (mid * 2f + e + w + n + s) / 6f * (1f - 0.85f * still);
            var slope = new Vector2((e - w) / (2f * hx), (n - s) / (2f * hz)) * (0.75f * (1f - 0.9f * still)) + (_heavy - Hangs - Lists) * (1f - still) + Rests * still;
            if (snap) { _rise = rise; _slope = slope; _dip = board; }
            else
            {
                _rise = Mathf.SmoothDamp(_rise, rise, ref _riseV, 0.15f + 0.13f * heft, Mathf.Infinity, dt);
                _slope = Vector2.SmoothDamp(_slope, slope, ref _slopeV, 0.2f + 0.25f * heft, Mathf.Infinity, dt);
                _dip = Mathf.SmoothDamp(_dip, board, ref _dipV, 0.5f, Mathf.Infinity, dt);
                float stiff = Mathf.Lerp(60f, 22f, heft);
                for (float left = dt; left > 0f; left -= 0.01f) { float step = Mathf.Min(left, 0.01f); _bobV += (-_bob * stiff - _bobV * (7f - 2.5f * heft)) * step; _bob += _bobV * step; }
            }
            // Her underside stays on the sand, not in it.
            float level = _rise + _dip + _bob * (1f - 0.7f * still), over = _sailGround + Thick - 0.1f - level;
            level += 0.5f * (over + Mathf.Sqrt(over * over + 0.0064f)); // a soft 'at least'
            var normal = new Vector3(-_slope.x, 1f, -_slope.y).normalized; // across and along her
            var rot = Quaternion.Euler(0f, _sailYaw, 0f) * Quaternion.FromToRotation(Vector3.up, normal);
            var was = transform.position; var pos = new Vector3(_sail.x, level, _sail.z);
            Drift = snap || dt <= 0f ? Vector3.zero : Vector3.ClampMagnitude(new Vector3(pos.x - was.x, 0f, pos.z - was.z) / dt, 4f);
            Deck.MoveTo(pos, rot, dt);
            Physics.SyncTransforms();
        }

        public Transform Transform => transform;
        public IReadOnlyList<ItemDef> Cargo => _cargo;
        public IReadOnlyList<string> Crew => _crew;
        public int Load => RaftRules.LoadOf(_cargo);
        public event Action<ItemDef> Landed = d => { };
        public event Action<ItemDef> Lost = d => { };

        /// Drift along the water in ship space, m/s, without the bobbing.
        public Vector3 Drift { get; private set; }
        public MovingDeck Deck { get; private set; }
        public bool HasCrew { get { foreach (var c in _crew) if (c != "wren") return true; return false; } }
        /// Someone going overboard at zero is easier to reach if the raft comes a little way to meet them.
        [NonSerialized] public bool ComeCloser;
        /// Extra metres away from the wreck, for the haul.
        [NonSerialized] public bool CastOff;

        readonly List<ItemDef> _cargo = new List<ItemDef>();
        readonly List<string> _crew = new List<string>();
        readonly List<Stowed> _stowed = new List<Stowed>();
        CargoGrid _grid = new CargoGrid(); GameObject _ship; BoxCollider _box;
        Transform _hold;
        Vector3 _spot;           // x and z in ship space, y unused
        float _rise, _riseV, _bob, _bobV, _dip, _dipV, _yaw, _hook, _closer, _away;
        Vector2 _slope, _slopeV, _heavy;
        int _key;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Current = null; RaftNow.Set(0); }

        void Awake()
        {
            Current = this;
            Links.Raft = this;
            ItemSpawner.WentUnder += Sank;
            Deck = gameObject.AddComponent<MovingDeck>();
            var body = gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.interpolation = RigidbodyInterpolation.None;
            var box = _box = gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, -Thick * 0.5f, 0f);
            box.size = new Vector3(RaftNow.Deck.x, Thick, RaftNow.Deck.y);
            _hold = new GameObject("cargo").transform;
            _hold.SetParent(transform, false);
        }

        void OnDestroy() => ItemSpawner.WentUnder -= Sank;
        /// Missed the raft, or was thrown away: the sea has it. Nothing already aboard is ever lost.
        void Sank(ItemDef d) => Lost(d);

        /// Models are made once everyone has had a chance to set the paint.
        public void Dress() => _ship = Art.Spawn("raft", transform, new Vector3(ShipLayout.RaftSize.x, Thick, ShipLayout.RaftSize.y), new Color(0.66f, 0.48f, 0.3f), new Vector3(0f, -Thick * 0.5f, 0f));

        /// True when the sea has had her and there is no other yet. Then Current and Links.Raft are null, for everybody.
        internal bool IsGone { get; private set; }
        /// What she is made of now: 0 the ship's own raft, or so many logs. gone: there is none. What lies on her moves up. True: that is a change.
        internal bool Become(bool gone, int logs)
        {
            RaftNow.Set(logs); bool changed = gone != IsGone || logs != _logs; if (!changed) return false; bool wider = logs != _logs; IsGone = gone; _logs = logs;
            Current = gone ? null : this; Links.Raft = gone ? null : this; if (_ship != null) _ship.SetActive(!gone && logs == 0);
            _box.enabled = !gone; _box.size = new Vector3(RaftNow.Deck.x, Thick, RaftNow.Deck.y); if (wider) { _grid = new CargoGrid(); Repack(); } return true;
        }
        int _logs;
        /// Whatever lay on her, for whoever sees to where it goes.
        internal void Spill(List<ItemObject> into) { foreach (var s in _stowed) if (s.Item != null) into.Add(s.Item); }
        /// How the ground lies under her when she rests on it: up to starboard, and up to the bow. On the ship's raft it is never set.
        internal Vector2 Rests;

        /// Bare raft, back at its mooring. Items are the spawner's to clear away.
        public void ResetRaft()
        {
            Become(false, 0); Rests = default;
            _cargo.Clear(); _crew.Clear(); _stowed.Clear(); _grid.Clear(); if (Net.Duo.On) _key = 0;
            _spot = RaftRules.Place(0f);
            _rise = _riseV = _bob = _bobV = _closer = _away = _yaw = 0f;
            _dip = RaftRules.Freeboard(0, 0); _dipV = 0f;
            _slope = _slopeV = _heavy = Vector2.zero;
            _hook = HookEvery;
            ComeCloser = CastOff = Beached = false; Lists = default; Lies = null;
            Drift = Vector3.zero;
            Deck.Cut();
            Ride(0f, true);
        }

        // ------------------------------------------------------------------ moving

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (IsGone) return;
            Ride(dt, false);
            Stow(dt);
            if (Practice.Active || Run.State == RunState.Scramble || Run.State == RunState.Leap || Run.State == RunState.Aboard || Run.State == RunState.Sea || Net.Duo.Playing) { Catch(); Hook(dt); }
        }

        void Ride(float dt, bool snap)
        {
            if (ShipMotion.AtSea) { RideSea(dt, snap); return; }
            var was = _spot;
            _spot = RaftRules.Place(Run.State == RunState.Title ? 0f : Mathf.Max(0f, ShipMotion.Time));
            if (Net.Duo.On) Meet(dt);
            else if (ComeCloser && Links.Player != null)
            {
                float far = Links.Player.Transform.position.x - _spot.x;
                if (far > 2.2f) _closer = Mathf.Min(2f, _closer + 0.55f * dt);
            }
            if (CastOff) _away = Mathf.Min(9f, _away + 1.1f * dt);
            _spot.x += _closer - _away;
            _spot.z += _away * 0.3f;
            Drift = snap || dt <= 0f ? Vector3.zero : Vector3.ClampMagnitude((_spot - was) / dt, 3f);

            // Work in the level world, where the raft only has the waves to deal with, not the ship's rolling.
            var up = ShipMotion.WorldUp;
            var here = _spot; here.y = ShipSolids.SeaHeight(_spot.x, _spot.z);
            var w = ShipMotion.ShipToWorld(here);
            float t = ShipMotion.SeaTime, hx = RaftNow.Deck.x * 0.5f, hz = RaftNow.Deck.y * 0.5f;
            float mid = ShipMotion.WaveHeight(w.x, w.z, t), e = ShipMotion.WaveHeight(w.x + hx, w.z, t), wst = ShipMotion.WaveHeight(w.x - hx, w.z, t),
                n = ShipMotion.WaveHeight(w.x, w.z + hz, t), s = ShipMotion.WaveHeight(w.x, w.z - hz, t);
            float rise = (mid * 2f + e + wst + n + s) / 6f;
            var slope = new Vector2((e - wst) / (2f * hx), (n - s) / (2f * hz)) * 0.75f + _heavy;
            float board = RaftRules.Freeboard(Load, _crew.Count);
            float heft = RaftRules.Heft(Load);
            if (snap) { _rise = rise; _slope = slope; _dip = board; }
            else
            {
                _rise = Mathf.SmoothDamp(_rise, rise, ref _riseV, 0.15f + 0.13f * heft, Mathf.Infinity, dt);
                _slope = Vector2.SmoothDamp(_slope, slope, ref _slopeV, 0.2f + 0.25f * heft, Mathf.Infinity, dt);
                _dip = Mathf.SmoothDamp(_dip, board, ref _dipV, 0.5f, Mathf.Infinity, dt);
                float stiff = Mathf.Lerp(60f, 22f, heft);
                // A springy dip when something lands. Stepped finely so a slow frame can't blow it up.
                for (float left = dt; left > 0f; left -= 0.01f)
                {
                    float step = Mathf.Min(left, 0.01f);
                    _bobV += (-_bob * stiff - _bobV * (7f - 2.5f * heft)) * step;
                    _bob += _bobV * step;
                }
                _yaw = 5f * Mathf.Sin(t * 0.31f) + 2f * Mathf.Sin(t * 0.73f);
            }

            float level = ShipMotion.SeaLevel + _rise + _dip + _bob;
            var pos = new Vector3(_spot.x, (level - _spot.x * up.x - _spot.z * up.z) / Mathf.Max(0.3f, up.y), _spot.z);
            var normal = new Vector3(-_slope.x, 1f, -_slope.y).normalized;
            var rot = ShipMotion.WorldToShip * Quaternion.FromToRotation(Vector3.up, normal) * Quaternion.Euler(0f, _yaw, 0f);
            Deck.MoveTo(pos, rot, dt);
            Physics.SyncTransforms();
        }

        /// Two captains: towards the nearer of those in the water. The host's PC decides, and the guest's follows.
        void Meet(float dt)
        {
            if (Net.Duo.Guest) { _closer = Mathf.MoveTowards(_closer, Net.Duo.RaftCloser, 0.8f * dt); return; }
            if (Run.Elapsed >= RunClock.Length && Net.Duo.Playing)
            {
                float near = float.PositiveInfinity;
                for (int i = Run.State == RunState.Drowned ? 1 : 0; i < Captains.Count; i++) { float far = Captains.At(i).Transform.position.x - _spot.x; if (far > 2.2f) near = Mathf.Min(near, far); }
                if (near < 50f) _closer = Mathf.Min(2f, _closer + 0.55f * dt);
            }
            Net.Duo.ShowRaft(_closer);
        }

        // ------------------------------------------------------------------ cargo

        public bool Contains(Vector3 shipPoint, float margin)
        {
            var p = transform.InverseTransformPoint(shipPoint);
            return Mathf.Abs(p.x) <= RaftNow.Deck.x * 0.5f + margin && Mathf.Abs(p.z) <= RaftNow.Deck.y * 0.5f + margin;
        }

        /// Height of a point above the boards.
        public float Above(Vector3 shipPoint) => transform.InverseTransformPoint(shipPoint).y;

        void Catch()
        {
            float margin = HasCrew ? CatchMarginCrewed : CatchMargin;
            var live = ItemSpawner.Live;
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var it = live[i];
                if (it == null || it.Held || it.Aboard) continue;
                var p = it.transform.position;
                if (!Contains(p, margin)) continue;
                float y = Above(p);
                // Let a throw come right down before taking it, unless it's already skimming the boards.
                if (y < -0.7f || y > 0.45f && it.Body.linearVelocity.y > -1f || y > 1f) continue;
                if (Net.Duo.Catches(it)) Take(it);
            }
        }

        /// Crew aboard fish floating things out of the water, one at a time.
        void Hook(float dt)
        {
            if (!HasCrew) return;
            _hook -= dt;
            if (_hook > 0f) return;
            _hook = 0.2f; // nothing in reach: look again shortly
            ItemObject best = null;
            float near = float.MaxValue;
            var live = ItemSpawner.Live;
            for (int i = 0; i < live.Count; i++)
            {
                var it = live[i];
                if (it == null || it.Held || it.Aboard || it.WetSince < 0f || !Contains(it.transform.position, HookReach)) continue;
                float y = Above(it.transform.position);
                if (y < -1.4f || y > 1f) continue;
                float d = (it.transform.position - transform.position).sqrMagnitude;
                if (d < near) { near = d; best = it; }
            }
            if (best == null) return;
            if (!Net.Duo.Catches(best)) return;
            _hook = HookEvery;
            Take(best);
        }

        public void Take(ItemObject item)
        {
            if (item == null || item.Def == null || item.Aboard) return;
            var from = item.transform;
            var d = item.Def;
            item.Held = false;
            item.Aboard = true;
            item.WetSince = -1f;
            item.gameObject.SetActive(true);
            var body = item.Body;
            if (body != null)
            {
                if (!body.isKinematic) { body.linearVelocity = Vector3.zero; body.angularVelocity = Vector3.zero; }
                body.interpolation = RigidbodyInterpolation.None;
                body.collisionDetectionMode = CollisionDetectionMode.Discrete;
                body.isKinematic = true;
            }
            foreach (var c in item.GetComponentsInChildren<Collider>()) c.enabled = false;
            from.localScale = Vector3.one;
            from.SetParent(_hold, true);

            var slot = _grid.Add(d);
            float skew = (++_key * 37 % 7 - 3) * 1.2f; // stowed by hand, not by ruler
            float dist = Vector3.Distance(from.localPosition, new Vector3(slot.X, slot.Y, slot.Z));
            _stowed.Add(new Stowed
            {
                Item = item, FromPos = from.localPosition, FromRot = from.localRotation,
                ToPos = new Vector3(slot.X, slot.Y, slot.Z), ToRot = Quaternion.Euler(0f, (slot.Turned ? 90f : 0f) + skew, 0f), Hop = Mathf.Min(0.9f, 0.15f + dist * 0.25f),
            });
            _cargo.Add(d);
            Lean();
            Landed(d);
        }

        void Stow(float dt)
        {
            foreach (var s in _stowed)
            {
                if (s.Landed || s.Item == null) continue;
                s.T = Mathf.Min(1f, s.T + dt / Settle);
                float k = Mathf.SmoothStep(0f, 1f, s.T);
                s.Item.transform.localPosition = Vector3.Lerp(s.FromPos, s.ToPos, k) + Vector3.up * (s.Hop * 4f * s.T * (1f - s.T));
                s.Item.transform.localRotation = Quaternion.Slerp(s.FromRot, s.ToRot, k);
                if (s.T < 1f) continue;
                s.Landed = true;
                if (s.Quiet) { s.Quiet = false; continue; }
                float weight = Mathf.Clamp01(s.Item.Def.Load * 0.25f);
                _bobV -= 0.35f + 1.1f * weight;
                // and it heels towards wherever the thing came down
                _slopeV += new Vector2(-s.ToPos.x, -s.ToPos.z) * (0.5f * weight * weight);
                if (weight >= 1f) { Links.Shake(0.3f, s.Item.transform.position); Sfx.PlayAt("splash_big", transform.position, 0.6f); }
                Sfx.PlayAt("land_raft", s.Item.transform.position, 0.6f + 0.4f * weight);
            }
        }

        /// Off the raft again and in somebody's grip, so that nobody else takes it, and what is left moves up. Whoever carries it moves it.
        internal void GiveUp(ItemObject item)
        {
            int n = _stowed.FindIndex(s => s.Item == item); if (n < 0) return;
            _stowed.RemoveAt(n);
            item.Aboard = false; item.Held = true; item.WetSince = -1f;
            item.transform.SetParent(AtSea.LegSea.Current != null ? AtSea.LegSea.Current.transform : null, true);
            Repack();
        }

        /// Loose again, here, after GiveUp.
        internal static void LetLoose(ItemObject item, Vector3 pos, Quaternion rot)
        {
            item.Held = false; item.WetSince = -1f; item.transform.SetPositionAndRotation(pos, rot);
            foreach (var c in item.GetComponentsInChildren<Collider>(true)) c.enabled = true;
            var body = item.Body; body.position = pos; body.rotation = rot;
            body.isKinematic = false; body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; body.interpolation = RigidbodyInterpolation.Interpolate;
        }

        /// Puts the cargo in the order the two PCs have agreed on, if it isn't already, and packs it again. Needed when both
        /// put something aboard in the same moment, and when something is hauled in out of the water.
        internal void Sort(Net.Thing[] all)
        {
            // What was drawn in over the side has no number. It comes first, by its kind, so that a friend who comes back later packs alike.
            bool moved = false;
            for (int i = 1; i < _stowed.Count; i++)
                for (int k = i; k > 0 && Before(all, _stowed[k], _stowed[k - 1]); k--) { var s = _stowed[k]; _stowed[k] = _stowed[k - 1]; _stowed[k - 1] = s; moved = true; }
            if (moved) Repack();
        }

        void Repack()
        {
            _grid.Clear(); _cargo.Clear(); _key = 0;
            foreach (var s in _stowed)
            {
                var slot = _grid.Add(s.Item.Def);
                float skew = (++_key * 37 % 7 - 3) * 1.2f;
                _cargo.Add(s.Item.Def);
                var to = new Vector3(slot.X, slot.Y, slot.Z);
                if ((to - s.ToPos).sqrMagnitude < 1e-4f) continue;
                s.FromPos = s.Item.transform.localPosition; s.FromRot = s.Item.transform.localRotation;
                s.ToPos = to; s.ToRot = Quaternion.Euler(0f, (slot.Turned ? 90f : 0f) + skew, 0f);
                if (s.Landed) { s.Hop = 0.1f; s.Quiet = true; }
                s.T = 0f; s.Landed = false;
            }
            Lean();
        }

        /// Where everything stands, or will once it has settled, square to the raft: the same on both PCs.
        internal void Standing(List<DanceRules.Thing> into)
        {
            foreach (var s in _stowed)
            {
                if (s.Item == null) continue;
                var b = s.Item.Def.Bounds; bool turned = Mathf.Abs(Mathf.Sin(s.ToRot.eulerAngles.y * Mathf.Deg2Rad)) > 0.7f;
                into.Add(new DanceRules.Thing { At = new Vector2(s.ToPos.x, s.ToPos.z), Size = turned ? new Vector2(b.z, b.x) : new Vector2(b.x, b.z), Top = s.ToPos.y + b.y });
            }
        }

        static bool Before(Net.Thing[] all, Stowed a, Stowed b)
        {
            int x = Order(all, a), y = Order(all, b);
            return x != y ? x < y : x < 0 && a.Item != null && b.Item != null && string.CompareOrdinal(a.Item.Def.Id, b.Item.Def.Id) < 0;
        }

        static int Order(Net.Thing[] all, Stowed s) => s.Item != null && s.Item.Number >= 0 && s.Item.Number < all.Length ? all[s.Item.Number].Order : -1;

        /// The raft tips a touch towards its cargo.
        void Lean()
        {
            float x = 0f, z = 0f;
            foreach (var s in _stowed) { if (s.Item == null) continue; x += s.ToPos.x * s.Item.Def.Load; z += s.ToPos.z * s.Item.Def.Load; }
            _heavy = Vector2.ClampMagnitude(new Vector2(-x, -z) * 0.004f, 0.06f);
        }

        // ------------------------------------------------------------------ people

        public void Board(string crewId, Transform who)
        {
            if (_crew.Contains(crewId)) return;
            _crew.Add(crewId);
            _bobV -= 1.1f;
            if (crewId != "wren" && who != null) who.SetParent(transform, true);
        }
    }
}
