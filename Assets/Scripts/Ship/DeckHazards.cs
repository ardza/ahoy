using System.Collections.Generic;
using UnityEngine;

namespace Ahoy
{
    /// <summary>Barrels and crates that break loose on the first big roll and slide about with the tilt.</summary>
    [DefaultExecutionOrder(-780)]
    public sealed class SlidingCargo : MonoBehaviour
    {
        sealed class Piece
        {
            public DeckCargo.Piece Plan;
            public SlideBody Slide;
            public Transform Holder, Look;
            public Collider Solid;
            public Vector3 Axis;       // what it rolls about
            public float Tip, Roll, HitWait, Afloat, Rumble;
            public Vector3 Fall;
            public bool Gone, Told;
            /// How hard a guest sent it away, to pass on.
            public bool Bounced;
        }

        const float BarrelHeight = 0.95f, CrateSize = 0.8f;
        readonly List<Piece> _all = new List<Piece>();
        readonly System.Random _rng = new System.Random();
        bool _started;
        public CannonRig Cannon;
        public CrewRig Crew;
        internal static SlidingCargo Current { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        public void Build(Transform parent)
        {
            Current = this;
            foreach (var plan in DeckCargo.All)
            {
                var p = new Piece { Plan = plan };
                p.Holder = new GameObject(plan.Barrel ? "barrel" : "crate").transform;
                p.Holder.SetParent(parent, false);
                float h = plan.Barrel ? BarrelHeight : CrateSize;
                var size = plan.Barrel ? new Vector3(plan.Radius * 2f, h, plan.Radius * 2f) : Vector3.one * CrateSize;
                p.Look = new GameObject("look").transform;
                p.Look.SetParent(p.Holder, false);
                var model = Art.Spawn(plan.Barrel ? "prop_barrel" : "prop_crate", p.Look, size, plan.Barrel ? new Color(0.55f, 0.34f, 0.18f) : new Color(0.7f, 0.52f, 0.3f), new Vector3(0f, h * 0.5f, 0f)).transform;
                model.localPosition = new Vector3(0f, -h * 0.5f, 0f); // turn about the middle
                p.Holder.gameObject.AddComponent<Rigidbody>().isKinematic = true;
                if (plan.Barrel)
                {
                    var c = p.Holder.gameObject.AddComponent<CapsuleCollider>();
                    c.radius = plan.Radius; c.height = h; c.center = new Vector3(0f, h * 0.5f, 0f);
                    p.Solid = c;
                }
                else
                {
                    var c = p.Holder.gameObject.AddComponent<BoxCollider>();
                    c.size = size; c.center = new Vector3(0f, h * 0.5f, 0f);
                    p.Solid = c;
                }
                _all.Add(p);
            }
            ResetCargo();
        }

        public void ResetCargo()
        {
            _started = false;
            foreach (var p in _all)
            {
                p.Slide = new SlideBody { Pos = p.Plan.At, Radius = p.Plan.Radius, Friction = p.Plan.Friction * (1f + 0.3f * (float)_rng.NextDouble()) };
                p.Axis = Vector3.forward;
                p.Tip = p.Roll = p.HitWait = p.Afloat = p.Rumble = 0f;
                p.Gone = p.Told = p.Bounced = false;
                p.Solid.enabled = true;
                p.Holder.gameObject.SetActive(true);
                p.Holder.localRotation = Quaternion.identity;
                Show(p);
            }
        }

        public void LetGo()
        {
            if (_started) return;
            _started = true;
            foreach (var p in _all) p.Slide.Loose = true;
            Sfx.PlayAt("wood_crack", new Vector3(2f, 0.5f, 6.5f), 0.6f);
        }

        /// The mast came down on whatever was under it.
        public void Smash()
        {
            foreach (var p in _all)
            {
                if (p.Gone || p.Slide.Overboard || Net.Duo.Guest) continue; // the guest sees it go when the host's does
                FallenMast.Locate(p.Slide.Pos.x, p.Slide.Pos.y, 0f, out float s, out float side);
                if (s < -p.Slide.Radius || s > FallenMast.Length || Mathf.Abs(side) > FallenMast.DeckHalf + p.Slide.Radius) continue;
                Splinter(p);
                Remove(p);
            }
        }

        static void Splinter(Piece p) => Debris.Burst(p.Holder.position + Vector3.up * 0.4f, 8, 0.35f, new Color(0.6f, 0.42f, 0.25f), Vector3.up * 4f);

        static void Remove(Piece p) { p.Gone = true; p.Holder.gameObject.SetActive(false); }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt > 0f && Net.Duo.Guest) { Follow(dt); return; }
            if (Net.Duo.Host) Tell();
            if (dt <= 0f || !_started) return;
            var g = ShipMotion.Gravity;
            var flat = new Vector2(g.x, g.z);
            var who = Links.Player;
            var mast = MastRig.Current;
            foreach (var p in _all)
            {
                if (p.Gone) continue;
                var b = p.Slide;
                if (b.Overboard) { Tumble(p, dt); continue; }
                var before = b.Pos;
                b.Step(dt, flat);
                float knock = b.Knock;
                if (!b.Overboard)
                {
                    foreach (var o in _all) if (o != p && !o.Gone && !o.Slide.Overboard) b.Away(o.Slide.Pos, o.Slide.Radius);
                    if (Cannon != null && CannonRun.Touches(b.Pos.x, b.Pos.y, b.Radius, Cannon.Along)) CannonPush.Clear(b, Cannon.Along);
                    if (mast != null && mast.State == MastRig.Phase.Down) KeepOffMast(b);
                    if (who != null) Meet(p, who, dt);
                    if (Net.Duo.Friend != null) KeepOff(b, Net.Duo.Friend.Transform.position); // being hit is judged on their own PC
                    KeepOffCrew(b);
                    b.Keep();
                }
                if (b.Overboard) { p.Fall = new Vector3(b.Vel.x - 0.8f, 1f, b.Vel.y); p.Solid.enabled = false; continue; }

                float dx = b.Pos.x - before.x, dz = b.Pos.y - before.y, moved = Mathf.Sqrt(dx * dx + dz * dz);
                Turn(p, dx, dz, moved, dt);
                Show(p);
                if (knock > 1.2f) Sfx.PlayAt(p.Plan.Barrel ? "drop" : "wood_crack", p.Holder.position, Mathf.Clamp01(knock / 5f));
                p.Rumble -= dt;
                if (moved > 1.2f * dt && p.Rumble <= 0f) { p.Rumble = 0.5f; Sfx.PlayAt("wood_creak", p.Holder.position, 0.35f); }
            }
        }

        static void KeepOffMast(SlideBody b)
        {
            FallenMast.Locate(b.Pos.x, b.Pos.y, 0f, out float s, out float side);
            float need = FallenMast.DeckHalf + b.Radius;
            if (s < -b.Radius || Mathf.Abs(side) >= need) return;
            var a = FallenMast.Along;
            float push = (need - Mathf.Abs(side)) * Mathf.Sign(side);
            b.Pos = new Vector2(b.Pos.x + a.z * push, b.Pos.y - a.x * push);
            b.Vel = new Vector2(0f, 0f);
        }

        static void KeepOff(SlideBody b, Vector3 at) { if (at.y > -0.4f && at.y < 0.75f) b.Away(new Vector2(at.x, at.z), 0.34f); }

        // Playing together: the host's PC rolls them about, and the guest's shows where they are and minds its own captain.

        /// Whether it's gone, whether it's over the side, and how far it has toppled, in the six bits there are for it.
        void Tell()
        {
            for (int i = 0; i < _all.Count; i++)
            {
                var p = _all[i];
                Net.Duo.ShowProp(i, p.Holder.localPosition, p.Holder.localRotation * p.Look.localRotation, (p.Gone ? 1 : 0) | (p.Slide.Overboard ? 2 : 0) | Mathf.RoundToInt(p.Tip * 15f) << 2, !_started || p.Gone);
            }
        }

        void Follow(float dt)
        {
            for (int i = 0; i < _all.Count; i++)
            {
                var p = _all[i];
                if (!Net.Duo.Prop(i, out var pose)) continue;
                bool gone = (pose.Act & 1) != 0, over = (pose.Act & 2) != 0;
                if (gone != p.Gone)
                {
                    if (gone && !over) Splinter(p);
                    p.Gone = gone; p.Holder.gameObject.SetActive(!gone);
                }
                if (gone) continue;
                if (over && !p.Slide.Overboard) p.Solid.enabled = false;
                p.Slide.Overboard = over;
                var at = new Vector2(pose.Pos.x, pose.Pos.z);
                if (p.Told) p.Slide.Vel = Vector2.Lerp(p.Slide.Vel, (at - p.Slide.Pos) / dt, 1f - Mathf.Exp(-20f * dt));
                p.Slide.Pos = at; p.Told = true; p.Tip = (pose.Act >> 2) / 15f;
                float h = p.Plan.Barrel ? Mathf.Lerp(BarrelHeight * 0.5f, p.Plan.Radius, Mathf.SmoothStep(0f, 1f, p.Tip)) : CrateSize * 0.5f;
                p.Holder.localPosition = pose.Pos; p.Holder.localRotation = Quaternion.identity;
                p.Look.localPosition = new Vector3(0f, h, 0f); p.Look.localRotation = pose.Rot;
                if (over)
                {
                    if (p.Afloat <= 0f && pose.Pos.y <= ShipSolids.SeaHeight(pose.Pos.x, pose.Pos.z) - 0.3f) { p.Afloat = 1f; Sfx.PlayAt("splash_big", pose.Pos, 0.8f); }
                    continue;
                }
                p.Rumble -= dt;
                if (p.Slide.Vel.magnitude > 1.2f && p.Rumble <= 0f) { p.Rumble = 0.5f; Sfx.PlayAt("wood_creak", p.Holder.position, 0.35f); }
                if (Links.Player == null) continue;
                Meet(p, Links.Player, dt);
                if (p.Bounced) Net.Duo.Bounce(i);
                p.Bounced = false; p.Slide.Pos = at;
            }
        }

        /// The guest's captain was hit by this one.
        internal void BouncePiece(int i) { if (i >= 0 && i < _all.Count && !_all[i].Slide.Overboard) _all[i].Slide.Vel *= -0.3f; }

        /// The crew look out for barrels themselves; what is left lying in their way gives.
        void KeepOffCrew(SlideBody b)
        {
            for (int i = 0; Crew != null && i < Crew.Count; i++)
                if (Crew.Afoot(i, out var at) && at.y > -0.4f && at.y < 0.75f) b.Away(new Vector2(at.x, at.z), 0.34f);
        }

        /// What is loose on the deck now, for the crew to look out for. Returns how many.
        public int Look(Roller[] into)
        {
            int n = 0;
            foreach (var p in _all)
                if (n < into.Length && !p.Gone && !p.Slide.Overboard) into[n++] = new Roller { At = p.Slide.Pos, Speed = p.Slide.Vel, Radius = p.Slide.Radius };
            return n;
        }

        /// The one Look put in this place has run into someone.
        public void Bounce(int index)
        {
            foreach (var p in _all)
                if (!p.Gone && !p.Slide.Overboard && index-- == 0) p.Slide.Vel *= -0.3f;
        }

        static void Meet(Piece p, IPlayer who, float dt)
        {
            p.HitWait -= dt;
            var at = who.Transform.position;
            if (at.y < -0.4f || at.y > 0.75f) return;
            var b = p.Slide;
            float dx = at.x - b.Pos.x, dz = at.z - b.Pos.y, d = Mathf.Sqrt(dx * dx + dz * dz), reach = b.Radius + 0.38f;
            if (d > reach || d < 1e-3f) return;
            dx /= d; dz /= d;
            var v = who.Velocity;
            float own = b.Vel.x * dx + b.Vel.y * dz, closing = own - (v.x * dx + v.z * dz);
            // Being hit knocks you over. Running into one that's hardly moving is your own business.
            if (own > 1.6f && closing > 2f && p.HitWait <= 0f)
            {
                p.HitWait = 1.4f; p.Bounced = true;
                who.Stumble(new Vector3(dx, 0f, dz) * Mathf.Min(5f, closing * 0.8f) + Vector3.up * 2.2f, 0.8f);
                Sfx.PlayAt("land", p.Holder.position, 0.9f);
                b.Vel = new Vector2(-b.Vel.x * 0.3f, -b.Vel.y * 0.3f);
            }
            // Stop short of a person rather than grinding through them.
            b.Away(new Vector2(at.x, at.z), 0.34f);
        }

        /// Barrels topple in the direction they go and roll; crates just slide.
        static void Turn(Piece p, float dx, float dz, float moved, float dt)
        {
            if (!p.Plan.Barrel || moved < 1e-5f) return;
            var axis = new Vector3(dz, 0f, -dx) / moved;
            if (p.Tip <= 0f) p.Axis = axis;
            if (Vector3.Dot(axis, p.Axis) < 0f) { axis = -axis; moved = -moved; }
            p.Axis = Vector3.Slerp(p.Axis, axis, 1f - Mathf.Exp(-5f * dt)).normalized;
            p.Tip = Mathf.Min(1f, p.Tip + dt * 2.6f);
            p.Roll += moved / p.Slide.Radius * Mathf.Rad2Deg;
        }

        static void Show(Piece p)
        {
            p.Holder.localPosition = new Vector3(p.Slide.Pos.x, 0f, p.Slide.Pos.y);
            if (!p.Plan.Barrel) { p.Look.localPosition = new Vector3(0f, CrateSize * 0.5f, 0f); p.Look.localRotation = Quaternion.identity; return; }
            float k = Mathf.SmoothStep(0f, 1f, p.Tip);
            p.Look.localPosition = new Vector3(0f, Mathf.Lerp(BarrelHeight * 0.5f, p.Slide.Radius, k), 0f);
            var lying = Quaternion.AngleAxis(p.Roll, p.Axis) * Quaternion.FromToRotation(Vector3.up, p.Axis);
            p.Look.localRotation = Quaternion.Slerp(Quaternion.identity, lying, k);
        }

        /// Over the side: falls, bobs a while and goes under.
        static void Tumble(Piece p, float dt)
        {
            var pos = p.Holder.localPosition;
            float sea = ShipSolids.SeaHeight(pos.x, pos.z) - 0.3f;
            if (p.Afloat <= 0f)
            {
                p.Fall += ShipMotion.Gravity * dt;
                pos += p.Fall * dt;
                p.Holder.Rotate(Vector3.Cross(Vector3.up, p.Fall).normalized, 220f * dt, Space.World);
                if (pos.y <= sea) { p.Afloat = 0.001f; Sfx.PlayAt("splash_big", pos, 0.8f); }
            }
            else
            {
                p.Afloat += dt;
                pos.x -= 0.5f * dt;
                pos.z -= 0.45f * dt; // aft, clear of the raft
                float under = Mathf.Max(0f, p.Afloat - 6f) * 0.7f;
                pos.y = Mathf.Lerp(pos.y, sea - under, 1f - Mathf.Exp(-6f * dt));
                if (under > 3f) { Remove(p); return; }
            }
            p.Holder.localPosition = pos;
        }
    }

    /// <summary>The cannon: a rattle as its last rope goes, one dash across the deck, and it jams in the port rail.</summary>
    [DefaultExecutionOrder(-785)]
    public sealed class CannonRig : MonoBehaviour
    {
        static readonly Vector3 Size = new Vector3(CannonRun.HalfWidth * 2f, 1f, CannonRun.HalfLength * 2f);
        Transform _gun;
        float _t = -1f;
        bool _hit, _landed;

        /// 0 lashed down .. 1 jammed in the port rail.
        public float Along => _t < 0f ? 0f : CannonRun.At(_t);

        public void Build(Transform parent)
        {
            _gun = new GameObject("cannon").transform;
            _gun.SetParent(parent, false);
            var middle = new Vector3(0f, Size.y * 0.5f, 0f);
            Art.Spawn("prop_cannon", _gun, Size, new Color(0.23f, 0.22f, 0.24f), middle);
            _gun.gameObject.AddComponent<Rigidbody>().isKinematic = true;
            var box = _gun.gameObject.AddComponent<BoxCollider>();
            box.center = middle;
            box.size = Size;
            // Muzzle to starboard, so it runs away backwards.
            _gun.localRotation = Quaternion.LookRotation(CannonRun.From - CannonRun.To);
            ResetCannon();
        }

        public void ResetCannon() { _t = -1f; _hit = _landed = false; _gun.localPosition = CannonRun.From; }

        public void BreakLoose()
        {
            if (_t >= 0f) return;
            _t = 0f;
            Sfx.PlayAt("wood_crack", CannonRun.From, 0.9f);
            Sfx.PlayAt("cannon_roll", CannonRun.From, 1f);
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (_t < 0f || dt <= 0f) return;
            if (_landed)
            {
                // Wedged, but it still shifts and groans with the ship.
                _gun.localPosition = CannonRun.To + _gun.localRotation * new Vector3(0f, 0f, 0.05f * Mathf.Sin(ShipMotion.Time * 0.83f + 0.6f));
                return;
            }
            _t += dt;
            float k = Along;
            _gun.localPosition = CannonRun.Place(_t);
            var way = (CannonRun.To - CannonRun.From).normalized;

            var who = Links.Player;
            if (who != null && !_hit && _t > CannonRun.Rattle && k > 0.02f)
            {
                var p = who.Transform.position;
                if (p.y > -0.4f && p.y < 1f && CannonRun.Touches(p.x, p.z, 0.42f, k))
                {
                    _hit = true;
                    // Thrown to the side, never ahead of it, or they'd be crushed against the rail.
                    var side = Vector3.Cross(Vector3.up, way);
                    if (Vector3.Dot(p - _gun.localPosition, side) < 0f) side = -side;
                    who.Stumble(side * 6f + way * 1.5f + Vector3.up * 3.4f, 1.2f);
                    Sfx.PlayAt("land", p, 1f);
                }
            }
            if (k < 1f) return;
            _landed = true;
            var at = CannonRun.To + way * CannonRun.HalfLength + Vector3.up * 0.6f;
            Sfx.PlayAt("wood_crack", at, 1f);
            Links.Shake(0.7f, at);
            Debris.Burst(at, 12, 0.3f, new Color(0.7f, 0.5f, 0.3f), way * 4f + Vector3.up * 3f);
            if (who == null) return;
            var q = who.Transform.position;
            if (q.y > -0.4f && q.y < 0.9f && CannonRun.Touches(q.x, q.z, 0.3f, 1f))
            {
                float z = CannonRun.To.z + (q.z < CannonRun.To.z ? -1f : 1f) * (CannonRun.HalfWidth + 0.65f);
                who.Teleport(new Vector3(Mathf.Clamp(q.x, -3.4f, -1.5f), Mathf.Max(q.y, 0.05f), z), who.Transform.eulerAngles.y);
            }
        }
    }

    /// <summary>
    /// The cabin door. It slams and jams at 0:35. Shoulder it open from inside in a moment, or force it from outside
    /// for longer; leaning on it does the job as well. It never traps anyone for good.
    /// </summary>
    [DefaultExecutionOrder(-770)]
    public sealed class DoorRig : MonoBehaviour, IInteractable
    {
        const float Width = ShipLayout.DoorWidth - 0.04f, High = ShipLayout.DoorHeight - 0.03f, OpenAngle = -168f;
        const float InsideSeconds = 0.9f, OutsideSeconds = 2.2f;
        static readonly Vector3 Hinge = new Vector3(-ShipLayout.DoorWidth * 0.5f + 0.02f, 0f, ShipLayout.DeckAft - 0.05f);

        enum Phase { Open, Closing, Jammed, Burst }
        Phase _state;
        Transform _leaf;
        BoxCollider _solid, _reach;
        float _angle, _speed, _push, _rattle;
        Vector3 _wasAt;

        public bool Jammed => _state == Phase.Jammed;
        public CrewRig Crew;
        internal static DoorRig Current { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        bool Inside => Links.Player != null && Links.Player.Transform.position.z < Hinge.z;
        public string Prompt => Inside ? "Shoulder the door" : "Force the door";
        public Vector3 PromptPoint => new Vector3(0f, 1.25f, Hinge.z + (Inside ? -0.2f : 0.2f));
        public float HoldSeconds => Inside ? InsideSeconds : OutsideSeconds;
        public bool CanUse(IPlayer p) => Jammed;
        public void Use(IPlayer p) { if (Jammed) Burst(); }

        public void Build(Transform parent)
        {
            Current = this;
            transform.SetParent(parent, false);
            transform.localPosition = Hinge;
            _leaf = Art.Spawn("ship_door", transform, new Vector3(Width, High, 0.09f), new Color(0.13f, 0.45f, 0.43f), new Vector3(Width * 0.5f, High * 0.5f, 0f)).transform;

            var bar = new GameObject("door collider");
            bar.transform.SetParent(transform, false);
            _solid = bar.AddComponent<BoxCollider>();
            _solid.center = new Vector3(Width * 0.5f, ShipLayout.DoorHeight * 0.5f, 0f);
            _solid.size = new Vector3(ShipLayout.DoorWidth, ShipLayout.DoorHeight, 0.16f);
            _reach = bar.AddComponent<BoxCollider>();
            _reach.isTrigger = true;
            _reach.center = _solid.center;
            _reach.size = new Vector3(ShipLayout.DoorWidth, ShipLayout.DoorHeight, 0.9f);
            ResetDoor();
        }

        public void ResetDoor()
        {
            _state = Phase.Open;
            _angle = OpenAngle;
            _speed = _push = _rattle = 0f;
            _solid.enabled = _reach.enabled = false;
            _leaf.localRotation = Quaternion.Euler(0f, _angle, 0f);
        }

        public void Jam() { if (_state == Phase.Open) _state = Phase.Closing; }

        static bool InDoorway(Vector3 p, float extra) => p.y > -0.5f && p.y < 2.4f && Mathf.Abs(p.x) < 0.8f + extra && Mathf.Abs(p.z - Hinge.z) < 0.3f + extra;

        bool CrewInDoorway()
        {
            for (int i = 0; Crew != null && i < Crew.Count; i++) if (Crew.Afoot(i, out var at) && InDoorway(at, 0.45f)) return true;
            return false;
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f) return;
            var who = Links.Player;
            switch (_state)
            {
                case Phase.Open:
                {
                    // Bangs about against the wall as she rolls.
                    float sway = OpenAngle + 14f * Mathf.Clamp01(ShipMotion.WorldUp.z * 3f) + 2f * Mathf.Sin(Time.time * 1.7f);
                    _angle = Mathf.Lerp(_angle, sway, 1f - Mathf.Exp(-3f * dt));
                    break;
                }
                case Phase.Closing:
                {
                    // Waits ajar rather than slamming on someone in the doorway.
                    bool busy = who != null && InDoorway(who.Transform.position, 0.45f) || Net.Duo.Friend != null && InDoorway(Net.Duo.Friend.Transform.position, 0.45f) || CrewInDoorway();
                    float stop = busy ? Mathf.Max(_angle, -70f) : 0f;
                    if (busy && _angle < -70f) stop = -70f;
                    _speed = busy && _angle >= -70f ? 200f : _speed + 1400f * dt;
                    _angle = Mathf.MoveTowards(_angle, stop, _speed * dt);
                    if (busy || _angle < -0.01f) break;
                    _state = Phase.Jammed;
                    _solid.enabled = _reach.enabled = true;
                    Sfx.PlayAt("door_jam", PromptPoint, 1f);
                    Links.Shake(0.3f, PromptPoint);
                    break;
                }
                case Phase.Jammed:
                {
                    if (who != null) Lean(who, dt);
                    _rattle = Mathf.MoveTowards(_rattle, _push > 0f ? 1f : 0f, dt * 6f);
                    _angle = _rattle * 1.2f * Mathf.Sin(Time.time * 38f);
                    break;
                }
                case Phase.Burst:
                    _speed = Mathf.Lerp(_speed, 0f, 1f - Mathf.Exp(-3f * dt));
                    _angle = Mathf.MoveTowards(_angle, OpenAngle, Mathf.Max(60f, _speed) * dt);
                    break;
            }
            _leaf.localRotation = Quaternion.Euler(0f, _angle, 0f);
        }

        /// Running at the door counts, even without knowing which button.
        void Lean(IPlayer who, float dt)
        {
            var p = who.Transform.position;
            bool against = Mathf.Abs(p.x) < 0.95f && Mathf.Abs(p.z - Hinge.z) < 0.62f && p.y > -0.4f && p.y < 1f;
            var moved = p - _wasAt; moved.y = 0f;
            _wasAt = p;
            bool pushing = against && Controls.Move.sqrMagnitude > 0.35f && moved.magnitude < 1.6f * dt;
            _push = pushing ? _push + dt : Mathf.Max(0f, _push - 2f * dt);
            if (_push > (Inside ? InsideSeconds + 0.5f : OutsideSeconds + 0.8f)) Burst();
        }

        /// Also called at zero, so whoever is in the cabin is thrown clear with everyone else.
        /// told: it was the friend's PC that said so.
        public void Burst(bool told = false)
        {
            if (_state == Phase.Burst || _state == Phase.Open) return;
            if (!told) Net.Duo.DoorBurst();
            _state = Phase.Burst;
            _speed = 900f;
            _solid.enabled = _reach.enabled = false;
            Sfx.PlayAt("wood_crack", PromptPoint, 1f);
            Links.Shake(0.35f, PromptPoint);
            Debris.Burst(PromptPoint, 8, 0.25f, new Color(0.13f, 0.45f, 0.43f), Vector3.forward * 3f + Vector3.up * 2f);
        }
    }
}
