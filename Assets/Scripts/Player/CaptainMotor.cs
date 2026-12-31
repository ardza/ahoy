using UnityEngine;

namespace Ahoy
{
    /// <summary>
    /// Moves the captain: deck, stairs, net, air, water, raft. Everything is in ship space with +Y up. The ship
    /// never moves, so a rolling deck is just gravity pulling sideways. Decides nothing about items or input.
    /// </summary>
    public sealed class CaptainMotor
    {
        public struct Order
        {
            /// Wanted direction over the deck, length 0..1.
            public Vector3 Wish;
            public bool Sprint, Brace, JumpDown, JumpHeld;
            /// If set, face this way whatever the feet are doing.
            public Vector3 Face;
            /// From the load: 1 empty handed.
            public float LoadSpeed;
            /// 0 light .. 1 the heaviest.
            public float Burden;
            /// Degrees a second at most, or 0 for no limit.
            public float MostTurn;
            public bool CanJump;
            /// Goes under instead of floating.
            public bool Sinking;
        }

        enum Mode { Deck, Swim, Net, Haul, /* on the friend's shoulders */ Lifted }

        public const float Radius = 0.33f, Height = 1.72f;
        const float RunSpeed = 5.5f, SprintSpeed = 7f, SwimSpeed = 3.6f, SwimSprint = 4.6f, NetSpeed = 2.9f;
        public const float JumpSpeed = 6.7f;
        const float Coyote = 0.12f, JumpBuffer = 0.15f, SnapDown = 0.42f;
        /// Ashore, ground steeper than this is no place to jump from. It can still be walked on, as far as the body can.
        const float SteepAngle = 56f;
        static readonly float SteepY = Mathf.Cos(SteepAngle * Mathf.Deg2Rad);
        const float SwimIn = 1.22f, SwimOut = 1.05f, FloatDepth = 1.2f;

        readonly CharacterController _cc;
        readonly Transform _t;
        Mode _mode;
        DeckFooting.State _feet;
        Buoyancy _float;
        float _offRaft; // seconds left before the raft may take them up again
        float _coyote, _buffer, _airTime, _noGround, _stumble, _stumbleLength, _wallTimer, _haulCooldown;
        bool _rail; Vector3 _railNormal;
        RaycastHit _ground; bool _hasGround, _touchedSide;
        // Ground ashore too steep to jump from: whether they are on it, how high they last stood properly, how long they have been in one place, and how long of that they tried to get down from it
        bool _steep, _leapt, _freed, /* that one jump used, until they stand properly again */ _spent; float _firmY = float.MaxValue, _stuck, _tried; Vector3 _stuckAt;
        // Hauling up onto a ledge or the raft
        Vector3 _haulFrom, _haulTo; float _haulT, _haulLength, _haulOver; bool _haulRaft, _pulled;
        // Riding the raft
        // Standing on anything else that moves, such as the fallen mast
        Transform _ride; Vector3 _rideLocal;
        Vector3 _raftLocal; Quaternion _raftRot; bool _raftHeld;

        public Vector3 Velocity { get; private set; }
        public Vector3 Position => _t.position;
        public float Yaw { get; private set; }
        /// Degrees of lean into a turn.
        public float Bank { get; private set; }
        public bool Grounded { get; private set; }
        public bool Swimming => _mode == Mode.Swim;
        public bool OnNet => _mode == Mode.Net;
        public bool Hauling => _mode == Mode.Haul;
        public bool Lifted => _mode == Mode.Lifted;
        public bool OnRaft { get; private set; }
        public bool Sliding => _mode == Mode.Deck && Grounded && _feet.Sliding;
        public bool Stumbling => _stumble > 0f;
        public float StumbleTime => _stumbleLength - _stumble;
        public float StumbleLength => _stumbleLength;
        /// Holding something solid: waves can't shift them.
        public bool AtRail => _rail;
        public bool Ducking { get; private set; }
        public float WaterDepth { get; private set; } = -1f;
        public float AirTime => _airTime;
        /// How far the visible body trails the real one, so steps don't jolt it.
        public float StepLag { get; private set; }
        /// The net has replaced the hold stairs.
        public bool NetUp;

        // Things that just happened, for sound and feel. Cleared at the start of each tick.
        public bool JustJumped, JustHauled;
        /// Speed into the deck on landing, or 0.
        public float JustLanded;
        /// How far they have come down onto it, in metres, or 0. Not down a slope, however long, nor into the water.
        public float Fell;
        float _top;
        /// Speed into the water, or 0.
        public float JustSplashed;
        /// Speed of a slide that ended against something, or 0.
        public float JustHitWall;

        public CaptainMotor(CharacterController cc)
        {
            _cc = cc; _t = cc.transform;
            cc.radius = Radius; cc.height = Height; cc.center = new Vector3(0f, Height * 0.5f + 0.03f, 0f);
            cc.skinWidth = 0.03f; cc.minMoveDistance = 0f; cc.stepOffset = 0.38f; cc.slopeLimit = 56f;
        }

        public void Warp(Vector3 pos, float yaw)
        {
            _mode = Mode.Deck; _cc.enabled = true;
            Place(pos); _top = pos.y;
            Yaw = yaw; _t.rotation = Quaternion.Euler(0f, yaw, 0f);
            Velocity = Vector3.zero; _feet = default; _steep = _leapt = _freed = _spent = false; _firmY = float.MaxValue; _stuck = 0f;
            _offRaft = _coyote = _buffer = _airTime = _noGround = _stumble = _wallTimer = _haulCooldown = 0f;
            _rail = Ducking = OnRaft = _raftHeld = false; _ride = null; Grounded = true; StepLag = Bank = 0f; WaterDepth = -1f;
            ClearNews();
        }

        /// Shifted a little, without losing stride.
        public void Nudge(Vector3 pos)
        {
            if (Hauling) FinishHaul();
            _ride = null; OnRaft = _raftHeld = false;
            Place(pos);
        }

        /// Moving a CharacterController by its transform only sticks once physics has been told.
        void Place(Vector3 pos) { _t.position = pos; Physics.SyncTransforms(); }

        /// impulse is a change of speed in m/s. Returns false if the captain was holding on and shrugged it off.
        public bool Stumble(Vector3 impulse, float seconds)
        {
            if (_rail || Hauling && _pulled) return false;
            if (Hauling) FinishHaul();
            float part = Ducking ? 0.45f : 1f;
            Velocity += impulse * part;
            if (Velocity.y > 1f) { _noGround = 0.12f; Grounded = false; }
            if (_mode == Mode.Net) _mode = Mode.Deck;
            _stumble = Mathf.Max(_stumble, seconds * part); _stumbleLength = _stumble;
            return !Ducking;
        }

        /// Off the raft whatever they hold on to, at this speed. They can't get up again for so many seconds.
        public void ThrownOff(Vector3 velocity, float seconds)
        {
            if (Hauling) FinishHaul();
            OnRaft = _raftHeld = Grounded = _rail = Ducking = false; _ride = null; _offRaft = 0.9f; _noGround = 0.2f; _buffer = _coyote = 0f;
            Velocity = velocity; _stumble = _stumbleLength = seconds;
        }

        void ClearNews() { Fell = 0f; JustJumped = JustHauled = false; JustLanded = JustSplashed = JustHitWall = 0f; }

        // ------------------------------------------------------------------ tick

        public void Tick(in Order o, float dt)
        {
            ClearNews();
            if (dt <= 0f) return;
            Ride(); _top = Grounded || _mode != Mode.Deck ? _t.position.y : Mathf.Max(_top, _t.position.y);

            _buffer = o.JumpDown ? JumpBuffer : _buffer - dt;
            _noGround -= dt; _haulCooldown -= dt; _offRaft -= dt;
            _stumble = Mathf.Max(0f, _stumble - dt);
            WaterDepth = ShipMotion.Gale > 0f ? -1f : ShipProbe.Depth(_t.position); // behind the menu the captain keeps their feet

            if (_mode == Mode.Haul) { TickHaul(dt); Remember(); return; }
            if (_mode == Mode.Lifted) { _airTime = 0f; StepLag *= Mathf.Exp(-26f * dt); Bank = DeckFooting.Damp(Bank, 0f, 9f, dt); return; }

            bool deep = WaterDepth > SwimIn;
            if (_mode == Mode.Swim)
            {
                // Out of the water means feet on something, or truly clear of it; a trough between waves is neither.
                FindGround();
                deep = WaterDepth > SwimOut || (WaterDepth > 0.2f && !(_hasGround && _ground.distance < 0.25f));
            }
            if (_mode != Mode.Swim && deep && !OnRaft)
            {
                JustSplashed = Mathf.Max(1f, -Vector3.Dot(Velocity, ShipMotion.WorldUp));
                Velocity *= 0.6f;
                _mode = Mode.Swim; _float = default; _coyote = 0f; _feet = default; _rail = Ducking = false; Grounded = false;
            }
            else if (_mode == Mode.Swim && !deep) { _mode = Mode.Deck; _airTime = 0f; }

            if (_mode != Mode.Swim && NetUp) ConsiderNet(o);

            switch (_mode)
            {
                case Mode.Swim: TickSwim(o, dt); break;
                case Mode.Net: TickNet(o, dt); break;
                default: TickDeck(o, dt); break;
            }
            Turn(o, dt);
            Remember();

            var p = _t.position;
            if (ShipMotion.AtSea) return; // RunDirector sees to it there
            if (p.y < -25f || p.sqrMagnitude > 100f * 100f)
                Warp(ShipMotion.SeaPoint(new Vector3(Mathf.Clamp(p.x, -20f, -6f), 0f, Mathf.Clamp(p.z, -5f, 8f))) - ShipMotion.WorldUp, Yaw);
        }

        // ------------------------------------------------------------------ deck and air

        void TickDeck(in Order o, float dt)
        {
            if (!OnRaft) CatchOnRaft();
            if (!OnRaft && WadeAboard(o)) return;
            FindGround();
            bool was = Grounded;
            Grounded = _noGround <= 0f && (OnRaft || (_hasGround && Velocity.y <= 0.5f && (_ground.distance < 0.14f || was || _cc.isGrounded)));
            if (Grounded && !was)
            {
                JustLanded = Mathf.Max(0.01f, -Velocity.y);
                if (_airTime < 0.12f) JustLanded = 0f; else Fell = CameDown();
            }
            _airTime = Grounded ? 0f : _airTime + dt;
            Footing(o.Wish, dt);
            _coyote = Grounded && MayJump || Wedged ? Coyote : _coyote - dt;

            TickBrace(o, dt);

            var flat = new Vector2(Velocity.x, Velocity.z);
            float wade = Mathf.Lerp(1f, 0.55f, Mathf.InverseLerp(0.35f, 1.15f, WaterDepth));
            float speed = (o.Sprint && o.Burden < 0.9f ? SprintSpeed : RunSpeed) * o.LoadSpeed * wade;
            var wish = new Vector2(o.Wish.x, o.Wish.z);
            var up = ShipMotion.WorldUp;

            if (!Grounded)
            {
                // A moment late off the edge still counts.
                if (_buffer > 0f && _coyote > 0f && _noGround <= 0f && _stumble <= 0f && o.CanJump) { Jump(flat, o); dt = 0f; }
                Airborne(o, flat, wish, speed, dt);
                return;
            }

            bool stairs = OnStairs(_t.position);
            if (stairs && _hasGround && _ground.normal.y > 0.5f && wish.sqrMagnitude > 0.01f)
                speed *= DeckFooting.StairFactor(-(_ground.normal.x * wish.x + _ground.normal.z * wish.y) / (_ground.normal.y * wish.magnitude));
            if (_stumble > 0f) { flat = DeckFooting.Damp(flat, wish * 1.2f, 3.2f, dt); _feet = default; }
            else if (_rail) { flat = DeckFooting.Damp(flat, Vector2.zero, 20f, dt); _feet = default; }
            else
            {
                var footing = new DeckFooting.Input
                {
                    Stick = wish, Speed = Ducking ? speed * 0.4f : speed,
                    // The raft floats level, so there is no slope on it.
                    WorldUpFlat = OnRaft || ShipMotion.Gale > 0f ? Vector2.zero : new Vector2(up.x, up.z),
                    Gravity = ShipMotion.GravityStrength, Burden = o.Burden,
                    Wet = Mathf.Clamp01(WaterDepth * 4f + 0.4f), GoodGrip = stairs, Ducking = Ducking,
                };
                flat = DeckFooting.Step(ref _feet, flat, footing, dt);
            }

            if (_buffer > 0f && _stumble <= 0f && o.CanJump && MayJump) { Jump(flat, o); Airborne(o, flat, wish, speed, 0f); return; }

            // Whoever came onto a steep slope by a jump doesn't walk on up from there either: across it, or down.
            bool held = _steep && _leapt && _hasGround && !OnRaft;
            if (held) flat = Off(flat, _ground.normal);
            // Follow the surface, and reach down for the next step instead of flying off it.
            var move = new Vector3(flat.x, 0f, flat.y) * dt;
            float slope = 0f, gap = 0.03f;
            if (_hasGround && !OnRaft)
            {
                var n = _ground.normal;
                if (n.y > 0.5f) slope = -(n.x * move.x + n.z * move.z) / n.y;
                if (held) slope = Mathf.Min(slope, 0f);
                gap = Mathf.Max(0.01f, _ground.distance - 0.02f);
                if (slope > 1e-5f) gap = Mathf.Max(0f, _ground.distance - DeckFooting.RestGap(n.y, _cc.skinWidth, Radius, Radius * 0.92f));
            }
            // Pressing down into the raft and being put back along its slant would creep downhill, a little every frame. KeepOnRaft holds the feet.
            move.y = OnRaft ? 0f : slope - gap;
            var before = _t.position;
            Move(move);
            if (slope > 1e-5f) FinishClimb(move, slope, before);
            if (OnRaft) KeepOnRaft(o);
            var moved = _t.position - before;
            float surprise = moved.y - slope;
            StepLag = Mathf.Clamp(StepLag - surprise, -0.4f, 0.4f) * Mathf.Exp(-26f * dt);
            Settle(flat, moved, dt);
        }

        void Airborne(in Order o, Vector2 flat, Vector2 wish, float speed, float dt)
        {
            float g = ShipMotion.GravityStrength;
            var up = ShipMotion.WorldUp;
            var v = Velocity;
            if (_stumble <= 0f)
            {
                float rate = wish.sqrMagnitude > 0.01f ? 4.5f : 0.7f;
                flat = DeckFooting.Damp(flat, wish * speed, rate, dt);
            }
            flat -= new Vector2(up.x, up.z) * (g * 0.4f * dt);
            float fall = v.y > 0f ? (o.JumpHeld || _stumble > 0f ? 1f : 1.9f) : 1.25f;
            if (_leapt && _stumble <= 0f) flat = NotUpThere(flat);
            v = new Vector3(flat.x, Mathf.Max(-22f, v.y - g * up.y * fall * dt), flat.y);
            Velocity = v;
            StepLag *= Mathf.Exp(-26f * dt);
            if (dt <= 0f) return;

            if (_haulCooldown <= 0f && o.CanJump && wish.sqrMagnitude > 0.2f && _airTime > 0.08f && v.y < 4f && TryLedge(o.Wish, 0.4f, 1.35f)) return;
            var before = _t.position;
            var flags = Move(v * dt);
            if ((flags & CollisionFlags.Above) != 0 && v.y > 0f) Velocity = new Vector3(v.x, 0f, v.z);
            float vy = Velocity.y;
            Settle(flat, _t.position - before, dt);
            Velocity = new Vector3(Velocity.x, vy, Velocity.z);
            CatchOnRaft();
        }

        void Jump(Vector2 flat, in Order o)
        {
            _buffer = _coyote = 0f; _noGround = 0.12f;
            Grounded = false; OnRaft = false; _raftHeld = false; _feet = default;
            Velocity = new Vector3(flat.x, JumpSpeed * Mathf.Lerp(1f, 0.93f, o.Burden * 2f), flat.y);
            JustJumped = true;
            if (_t.position.y > _firmY + Rise && (_freed || _airTime > 0.4f)) { _freed = false; _spent = true; } // that was the one jump for being stuck
            _airTime = 0f; _leapt = ShipMotion.AtSea; _stuck = _tried = 0f;
        }

        CollisionFlags Move(Vector3 d)
        {
            var f = _cc.Move(d);
            _touchedSide = (f & CollisionFlags.Sides) != 0;
            return f;
        }

        /// Going uphill the controller can graze the ramp and lose part of the step. Ask once more for what is missing,
        /// and don't mistake a ramp that let us through for a wall.
        void FinishClimb(Vector3 wanted, float rise, Vector3 before)
        {
            float length = new Vector2(wanted.x, wanted.z).magnitude;
            if (length < 1e-5f) return;
            var dir = new Vector3(wanted.x / length, 0f, wanted.z / length);
            float missing = length - Vector3.Dot(_t.position - before, dir);
            if (missing > length * 0.02f) Move(dir * missing + Vector3.up * (rise * missing / length));
            if (Vector3.Dot(_t.position - before, dir) > length * 0.9f) _touchedSide = false;
        }

        /// Take the speed the world allowed, so running into a wall stops the legs as well as the body.
        void Settle(Vector2 wanted, Vector3 moved, float dt)
        {
            var got = new Vector2(moved.x, moved.z) / dt;
            float speed = wanted.magnitude;
            if (_touchedSide && speed > 0.5f)
            {
                float lost = speed - got.magnitude;
                if (_feet.Sliding && lost > 4f) { JustHitWall = lost; _feet = default; }
                _wallTimer += dt;
                wanted = got.magnitude < speed ? got : wanted;
            }
            else _wallTimer = 0f;
            Velocity = new Vector3(wanted.x, 0f, wanted.y);
        }

        // ------------------------------------------------------------------ too steep to jump from

        const float Rise = 0.3f;

        /// A jump needs something to stand on. Off a steep slope there is none, or jump after jump would lead up any cliff;
        /// but down where they last stood properly, or once they have tried in vain to get down, it is always allowed.
        bool MayJump => !_steep || _t.position.y < _firmY + Rise || _freed;

        /// Hung up between two steep things, with nothing under their feet and yet not falling: nobody is to be trapped there.
        bool Wedged => ShipMotion.AtSea && !Grounded && _airTime > 0.4f && (_stuck > 0.4f && _t.position.y < _firmY + Rise || _tried > 0.7f && !_spent);

        void Footing(Vector3 wish, float dt)
        {
            if (!ShipMotion.AtSea || OnRaft) { _steep = _leapt = _freed = _spent = false; _firmY = _t.position.y; _stuck = 0f; return; }
            if ((_t.position - _stuckAt).sqrMagnitude > 0.2f * 0.2f) { _stuckAt = _t.position; _stuck = _tried = 0f; } else _stuck += dt;
            // Whoever only pushes at the cliff isn't stuck. Away from it, or with nothing to feel, they are.
            if (wish.sqrMagnitude > 0.05f && (_hasGround ? Vector3.Dot(wish.normalized, Flat(_ground.normal)) > 0.2f : _stuck > 3f)) _tried += dt;
            if (_firmY == float.MaxValue) _firmY = _t.position.y; // wherever they were put
            if (!Grounded) return;
            _steep = _hasGround && TooSteep();
            if (!_steep) { _firmY = _t.position.y; _leapt = false; _freed = false; _spent = false; }
            else if (_tried > 0.7f && !_spent) { _freed = _spent = true; }
        }

        bool TooSteep()
        {
            float y = _ground.normal.y;
            // At the foot of a cliff they lean on it, but the feet are on the level ground.
            if (y < SteepY) return !(ShipProbe.Ray(_t.position + Vector3.up * 0.3f, Vector3.down, 0.44f, true, out var r) && r.normal.y >= SteepY && !SteepAround(r.normal.y));
            return SteepAround(y);
        }

        /// A knob the size of a foot on a cliff is no footing: how the ground lies from one side of the body to the other counts as well.
        bool SteepAround(float normalY)
        {
            if (normalY > 0.98f) return false;
            var n = new Vector3(Beside(Vector3.left) - Beside(Vector3.right), 0.6f, Beside(Vector3.back) - Beside(Vector3.forward));
            if (n.y >= SteepY * n.magnitude) return false;
            if (normalY < 0.9f) return true;
            // Nearly level where they stand: the foot of a cliff doesn't go on down, nor its edge on up.
            var d = Flat(n).normalized;
            return Beside(d) < -0.35f && Beside(-d) > 0.15f;
        }

        /// How high the ground is at the body's side. No ground felt from up there means it is higher still, or far down.
        float Beside(Vector3 way)
        {
            var from = _t.position + way * 0.3f + Vector3.up * 0.9f;
            if (ShipProbe.Ray(from, Vector3.down, 1.8f, false, out var h)) return Mathf.Clamp(h.point.y - _t.position.y, -0.9f, 0.9f);
            return ShipProbe.Blocked(_t.position + Vector3.up * 0.9f, from) ? 0.9f : -0.9f;
        }

        /// After a jump a slope too steep to stand on is like a wall: pushing at it doesn't carry them up. Unless it is no higher than a step.
        Vector2 NotUpThere(Vector2 flat)
        {
            float speed = flat.magnitude;
            if (speed < 0.05f) return flat;
            var dir = new Vector3(flat.x / speed, 0f, flat.y / speed);
            var p = _t.position;
            // Straight ahead for what rises like a wall, downwards for what only slopes.
            if (!(ShipProbe.Ray(p + Vector3.up * 0.35f, dir, 0.45f, false, out var h) && h.normal.y < SteepY) && !(ShipProbe.Ray(p + dir * 0.28f + Vector3.up * 0.9f, Vector3.down, 1.1f, false, out h) && h.normal.y < SteepY)) return flat;
            if (ShipProbe.Ray(p + dir * 0.62f + Vector3.up * 0.9f, Vector3.down, 1.4f, false, out var top) && top.point.y - p.y < _cc.stepOffset && top.normal.y >= SteepY) return flat;
            return Off(flat, h.normal);
        }

        /// What of it doesn't go into the slope with this normal.
        static Vector2 Off(Vector2 flat, Vector3 normal)
        {
            var off = new Vector2(normal.x, normal.z);
            float m = off.magnitude;
            if (m < 1e-3f) return flat;
            off /= m;
            float into = Vector2.Dot(flat, off);
            return into < 0f ? flat - off * into : flat;
        }

        void FindGround()
        {
            const float lift = 0.12f;
            var from = _t.position + Vector3.up * (Radius + lift);
            _hasGround = ShipProbe.Sphere(from, Radius * 0.92f, Vector3.down, lift + SnapDown + Radius * 0.08f, true, out _ground);
            if (!_hasGround) return;
            _ground.distance = Mathf.Max(0f, _ground.distance - lift - Radius * 0.08f);
            // At the lip of a step the ball reports the edge's slant, not the tread's. Ask again straight down.
            if (_ground.normal.y < 0.98f && ShipProbe.Ray(_ground.point + Vector3.up * 0.1f - Flat(_ground.normal) * 0.02f, Vector3.down, 0.3f, true, out var r) && r.normal.y > _ground.normal.y)
                _ground.normal = r.normal;
            if (_ground.normal.y < 0.5f) _hasGround = _ground.distance < 0.1f && _cc.isGrounded;
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        static bool OnStairs(Vector3 p) => Along(p, ShipLayout.SternStairsBottom, ShipLayout.SternStairsTop) || Along(p, ShipLayout.HoldStairsBottom, ShipLayout.HoldStairsTop) || Along(p, ShipLayout.AftStairsBottom, ShipLayout.AftStairsTop);

        static bool Along(Vector3 p, Vector3 a, Vector3 b)
        {
            if (Mathf.Abs(p.x - a.x) > ShipLayout.StairsWidth * 0.5f + 0.3f) return false;
            float k = Mathf.InverseLerp(a.z, b.z, p.z);
            return k > 0f && k < 1f && Mathf.Abs(p.y - Mathf.Lerp(a.y, b.y, k)) < 0.6f;
        }

        // ------------------------------------------------------------------ bracing

        void TickBrace(in Order o, float dt)
        {
            if (!o.Brace || !Grounded || _stumble > 0f) { _rail = Ducking = false; return; }
            if (_rail) return; // hold on until they let go
            _rail = FindRail(out _railNormal);
            Ducking = !_rail;
        }

        /// The nearest thing to grab: a ship's rail or any wall, post or cannon within reach.
        bool FindRail(out Vector3 normal)
        {
            var p = _t.position;
            float best = 1.15f; normal = Vector3.zero;
            float side = ShipLayout.DeckHalfWidth - Mathf.Abs(p.x);
            if (p.y > -0.3f && p.y < 0.6f && p.z > ShipLayout.DeckAft && p.z < ShipLayout.DeckFore && side < best && side > -0.3f)
            {
                best = side; normal = new Vector3(-Mathf.Sign(p.x), 0f, 0f);
            }
            var from = p + Vector3.up * 0.75f;
            for (int i = 0; i < 10; i++)
            {
                float a = i * Mathf.PI * 0.2f;
                var d = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                if (!ShipProbe.Ray(from, d, 1.15f, false, out var h) || h.distance >= best || h.normal.y > 0.5f) continue;
                best = h.distance; normal = Flat(h.normal).normalized;
            }
            return normal != Vector3.zero;
        }

        // ------------------------------------------------------------------ the climbing net

        /// How far fore (+) or aft (-) of the net's slope a point is. False if nowhere near it.
        static bool NearNet(Vector3 p, out float off)
        {
            var a = ShipLayout.HoldStairsBottom; var b = ShipLayout.HoldStairsTop;
            off = p.z - Mathf.LerpUnclamped(a.z, b.z, (p.y - a.y) / (b.y - a.y));
            return Mathf.Abs(p.x) < 1.15f && p.y > a.y - 0.1f && p.y < -0.03f && off > -0.95f && off < 0.7f;
        }

        void ConsiderNet(in Order o)
        {
            if (_mode == Mode.Net || _stumble > 0f || _haulCooldown > 0f || !NearNet(_t.position, out float off)) return;
            bool climbing = o.Wish.z > 0.25f && (!Grounded || _wallTimer > 0.08f);
            bool falling = !Grounded && Velocity.y < 0f && Mathf.Abs(off) < 0.55f; // caught by the net on the way down
            if (climbing || falling) { _mode = Mode.Net; Grounded = false; _feet = default; }
        }

        void TickNet(in Order o, float dt)
        {
            if (!NearNet(_t.position, out float off)) { _mode = Mode.Deck; return; }
            if (_buffer > 0f && o.CanJump) { _mode = Mode.Deck; _haulCooldown = 0.35f; Jump(new Vector2(o.Wish.x, o.Wish.z) * 3f, o); return; }

            var along = (ShipLayout.HoldStairsTop - ShipLayout.HoldStairsBottom).normalized;
            float speed = NetSpeed * Mathf.Lerp(1f, 0.6f, o.Burden) * (o.Sprint ? 1.2f : 1f);
            var want = along * (o.Wish.z * speed) + Vector3.right * (o.Wish.x * 1.6f);
            want.z -= Mathf.Clamp(off, -0.5f, 0.5f) * 3f;
            Velocity = DeckFooting.Damp(Velocity, want, 12f, dt);
            var flags = Move(Velocity * dt);
            _airTime = 0f; StepLag *= Mathf.Exp(-26f * dt);

            if (_t.position.y > -0.55f && o.Wish.z > 0.2f)
            {
                var top = new Vector3(Mathf.Clamp(_t.position.x, -0.9f, 0.9f), 0.03f, ShipLayout.HoldStairsTop.z + 0.5f);
                if (ShipProbe.Fits(top, Radius, Height)) { StartHaul(top, false, 0.32f); return; }
            }
            if ((flags & CollisionFlags.Below) != 0 && o.Wish.z < 0.1f) { _mode = Mode.Deck; Velocity = Vector3.zero; }
        }

        // ------------------------------------------------------------------ water

        void TickSwim(in Order o, float dt)
        {
            var up = ShipMotion.WorldUp;
            var wish = Vector3.ProjectOnPlane(o.Wish, up);
            float rise = Vector3.Dot(Velocity, up);
            var flat = Velocity - up * rise;
            float speed = (o.Sprint ? SwimSprint : SwimSpeed) * Mathf.Lerp(1f, o.LoadSpeed, 0.6f);
            if (_stumble > 0f || o.Sinking) wish = Vector3.zero;
            flat = DeckFooting.Damp(flat, wish * speed, wish.sqrMagnitude > 0.01f ? 3.4f : 2f, dt);
            if (AtSea.LegSea.Current != null) flat += AtSea.LegSea.Current.Homeward(_t.position) * (3f * dt);

            rise = _float.Step(WaterDepth, rise, o.Sinking ? 4f : FloatDepth, dt);

            if (_haulCooldown <= 0f && !o.Sinking && _stumble <= 0f && (o.Wish.sqrMagnitude > 0.1f || _buffer > 0f))
            {
                if (TryRaft(o)) return;
                var ahead = o.Wish.sqrMagnitude > 0.1f ? o.Wish : _t.forward;
                if (WaterDepth < FloatDepth + 0.5f && TryLedge(ahead, 0.5f, 2.15f)) return;
            }
            if (_buffer > 0f && WaterDepth < FloatDepth + 0.25f && !o.Sinking) { _buffer = 0f; rise = 4.2f; JustSplashed = 0.5f; }

            if (WaterDepth > FloatDepth - 0.3f && !o.Sinking && ShipProbe.Lintel(_t.position, wish, out float side))
            {
                float low = ShipLayout.HoldFloorY + ShipLayout.BulkheadDoorHeight - Height - 0.08f;
                rise = Mathf.Min(rise, Mathf.Clamp((low - _t.position.y) * 6f, -2.6f, 2f));
                flat.x += Mathf.Clamp(side * 4f, -2f, 2f);
            }

            Velocity = flat + up * rise;
            var before = _t.position;
            Move(Velocity * dt);
            var got = (_t.position - before) / dt;
            if (_touchedSide) Velocity = Vector3.Lerp(Velocity, got, 0.6f);
            Grounded = false; _airTime = 0f; StepLag *= Mathf.Exp(-26f * dt);
        }

        // ------------------------------------------------------------------ hauling up

        /// Looks for a ledge ahead with its top between `low` and `high` metres above the feet, and climbs it.
        bool TryLedge(Vector3 dir, float low, float high)
        {
            dir.y = 0f; dir.Normalize();
            var p = _t.position;
            // The way up and over must be open, or we'd climb through the deck from below.
            var head = p + Vector3.up * (Height * 0.5f);
            float reach = high + 0.35f;
            if (ShipProbe.Blocked(head, p + Vector3.up * reach)) return false;
            for (int i = 0; i < 2; i++)
            {
                var over = p + Vector3.up * reach + dir * (i == 0 ? 0.5f : 0.8f);
                if (ShipProbe.Blocked(p + Vector3.up * reach, over)) return false;
                if (!ShipProbe.Sphere(over, 0.16f, Vector3.down, reach - low, false, out var h) || h.normal.y < 0.65f) continue;
                float top = h.point.y - p.y;
                if (top < low || top > high) continue;
                var to = new Vector3(over.x, h.point.y + 0.03f, over.z);
                // Not worth climbing onto something that is itself well under water.
                if (ShipProbe.Depth(to) > 0.9f || !ShipProbe.Fits(to, Radius, Height)) continue;
                // Nor is a steep slope a ledge, or they'd go up a cliff from one to the next.
                if (ShipMotion.AtSea && !Swimming && !FlatUpThere(to)) continue;
                StartHaul(to, false, Swimming ? 0.5f : 0.3f);
                return true;
            }
            return false;
        }

        /// Room for both feet: level enough in the middle, and most of what is round there can be stood on, too.
        static bool FlatUpThere(Vector3 to)
        {
            int firm = 0;
            for (int i = 0; i < 5; i++)
            {
                float a = i * Mathf.PI * 0.5f;
                var at = to + (i == 4 ? Vector3.zero : new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * 0.22f);
                if (ShipProbe.Ray(at + Vector3.up * 0.5f, Vector3.down, 0.9f, false, out var h) && h.normal.y >= SteepY) firm++;
                if (i == 4 && (h.collider == null || h.normal.y < 0.766f)) return false; // forty degrees
            }
            return firm >= 3;
        }

        bool TryRaft(in Order o)
        {
            var raft = Links.Raft;
            if (raft == null || raft.Transform == null || !raft.Contains(_t.position, 0.95f)) return false;
            var local = Flatten(raft.Transform, _t.position);
            if (local.y > 0.6f || local.y < -2.6f) return false;
            var toMiddle = Flat(raft.Transform.position - _t.position);
            if (_buffer <= 0f && Vector3.Dot(toMiddle.normalized, o.Wish) < 0.15f) return false;
            StartHaul(ClampToRaft(local, 0.55f), true, 0.55f);
            return true;
        }

        void StartHaul(Vector3 to, bool raft, float seconds)
        {
            _pulled = false; _haulOver = 0.3f;
            _mode = Mode.Haul; _haulFrom = _t.position; _haulTo = to; _haulRaft = raft; _haulT = 0f; _haulLength = seconds;
            _buffer = 0f; _cc.enabled = false; JustHauled = true; Grounded = false; OnRaft = false; _raftHeld = false;
            var d = Flat((raft ? FromRaft(to) : to) - _haulFrom);
            if (d.sqrMagnitude > 0.01f) Yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        }

        void TickHaul(float dt)
        {
            if (_haulRaft && (Links.Raft == null || Links.Raft.Transform == null)) { FinishHaul(); return; }
            _haulT += dt / _haulLength;
            var to = _haulRaft ? FromRaft(_haulTo) : _haulTo;
            float k = Mathf.Clamp01(_haulT);
            // Up first, then over.
            float rise = 1f - (1f - Mathf.Clamp01(k * 1.45f)) * (1f - Mathf.Clamp01(k * 1.45f)), over = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(_haulOver, 1f, k));
            var p = Vector3.Lerp(_haulFrom, to, over);
            p.y = Mathf.Lerp(_haulFrom.y, to.y, rise);
            _t.position = p;
            _t.rotation = Quaternion.Slerp(_t.rotation, Quaternion.Euler(0f, Yaw, 0f), 1f - Mathf.Exp(-18f * dt));
            Velocity = (to - _haulFrom) / (_haulLength * 2f);
            if (k >= 1f) FinishHaul();
        }

        void FinishHaul()
        {
            _cc.enabled = true; Physics.SyncTransforms();
            _mode = Mode.Deck; _haulCooldown = 0.3f; _airTime = 0f;
            Velocity = Flat(_t.forward) * 1.5f;
            if (_haulRaft) { OnRaft = true; Velocity = Vector3.zero; }
            Grounded = true;
        }

        // ------------------------------------------------------------------ the friend

        /// The friend draws them up to there. False if it can't be done from here.
        public bool PullUp(Vector3 to, float seconds)
        {
            if (Hauling || Lifted || OnRaft || Swimming || !Lifting.WayUp(_t.position, to)) return false;
            StartHaul(to, false, seconds);
            _pulled = true; _haulOver = 0.62f; // all the way up before going over: it's higher than anyone climbs alone
            return true;
        }

        /// Let go of on the way up. False if they are already over the edge, or there's no room to fall: then it goes on to the end.
        public bool PullOff()
        {
            if (!Hauling || !_pulled || _haulT >= _haulOver || !ShipProbe.Fits(_t.position, Radius, Height)) return false;
            _pulled = false;
            Loose(Vector3.zero);
            return true;
        }

        /// Up onto the friend's shoulders. From here on UpAt says where, until ComeDown.
        public void GoUp()
        {
            _mode = Mode.Lifted; _cc.enabled = false; _ride = null; _feet = default; Velocity = Vector3.zero;
            _rail = Ducking = OnRaft = _raftHeld = Grounded = false; _stumble = _buffer = _coyote = _airTime = 0f;
        }

        public void UpAt(Vector3 pos, float yaw, Vector3 velocity)
        {
            if (_mode != Mode.Lifted) return;
            Yaw = yaw; Velocity = velocity; _t.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
        }

        public void ComeDown(Vector3 velocity) { if (_mode == Mode.Lifted) Loose(velocity); }

        /// In the air here, and on their own again.
        void Loose(Vector3 velocity)
        {
            _mode = Mode.Deck; _cc.enabled = true; Physics.SyncTransforms();
            Velocity = velocity; Grounded = false; _noGround = 0.12f; _buffer = _coyote = _airTime = 0f; _haulCooldown = 0f; _feet = default;
        }

        // ------------------------------------------------------------------ the raft

        static Vector3 Flatten(Transform raft, Vector3 p) => Quaternion.Inverse(raft.rotation) * (p - raft.position);

        static Vector3 FromRaft(Vector3 local) { var r = Links.Raft.Transform; return r.position + r.rotation * local; }

        static Vector3 ClampToRaft(Vector3 local, float inset) => new Vector3(
            Mathf.Clamp(local.x, -(RaftNow.Deck.x * 0.5f - inset), RaftNow.Deck.x * 0.5f - inset), 0.03f,
            Mathf.Clamp(local.z, -(RaftNow.Deck.y * 0.5f - inset), RaftNow.Deck.y * 0.5f - inset));

        /// Back from the edge, and not on top of anyone already sitting there.
        static Vector3 OnBoards(Vector3 local)
        {
            local = ClampToRaft(local, 0.25f);
            return CrewRig.Current != null ? ClampToRaft(CrewRig.Current.BesideCrew(local), 0.25f) : local;
        }

        /// Lands on the raft's top whether or not it has a collider there.
        void CatchOnRaft()
        {
            var raft = Links.Raft;
            if (raft == null || raft.Transform == null || Velocity.y > 0.5f || _noGround > 0f || _offRaft > 0f || !raft.Contains(_t.position, 0.05f)) return;
            var local = Flatten(raft.Transform, _t.position);
            if (local.y > 0.12f || local.y < -0.9f) return;
            if (!Grounded) { JustLanded = Mathf.Max(0.01f, -Velocity.y); Fell = CameDown(); }
            OnRaft = true; Grounded = true;
            Velocity = Flat(Velocity) * 0.4f;
            var to = FromRaft(OnBoards(local));
            if (Grounded && _airTime <= 0f && ShipMotion.AtSea) StepLag = Mathf.Clamp(StepLag - (to.y - _t.position.y), -0.4f, 0.4f); // a step up from the sand
            Place(to);
        }

        float CameDown() => Mathf.Max(0f, Mathf.Min(_top - _t.position.y, AtSea.BodyRules.Height(-Velocity.y)));

        /// Holds the feet to the planks and the captain back from the edge; it takes a jump to leave.
        void KeepOnRaft(in Order o)
        {
            if (Links.Raft == null || Links.Raft.Transform == null) { OnRaft = false; return; }
            if (StepAshore(o)) return;
            Place(FromRaft(OnBoards(Flatten(Links.Raft.Transform, _t.position))));
        }

        /// Run aground there is no need to jump: walking at the edge goes over it, onto the sand or into the shallows.
        bool StepAshore(in Order o)
        {
            var raft = Raft.Current;
            if (raft == null || !raft.Beached || o.Wish.sqrMagnitude < 0.09f) return false;
            var local = Flatten(raft.transform, _t.position); var wish = Quaternion.Inverse(raft.transform.rotation) * o.Wish;
            float hx = RaftNow.Deck.x * 0.5f - 0.27f, hz = RaftNow.Deck.y * 0.5f - 0.27f;
            Vector3 over = Vector3.zero;
            if (Mathf.Abs(local.x) >= hx && wish.x * local.x > 0f) over.x = Mathf.Sign(local.x);
            if (Mathf.Abs(local.z) >= hz && wish.z * local.z > 0f) over.z = Mathf.Sign(local.z);
            if (over == Vector3.zero || Vector3.Dot(over.normalized, wish.normalized) < 0.4f) return false;
            var beyond = _t.position + raft.transform.rotation * over.normalized * 0.75f;
            if (!ShipProbe.Ray(beyond + Vector3.up * 0.4f, Vector3.down, 1.7f, false, out var hit) || ShipProbe.Depth(hit.point) > 0.95f) return false;
            OnRaft = _raftHeld = false; _offRaft = 0.6f;
            return true;
        }

        /// Wading at a side that stands too high to step onto: keep going and it's a climb.
        bool WadeAboard(in Order o)
        {
            var raft = Raft.Current;
            if (raft == null || !raft.Beached || !Grounded || _offRaft > 0f || _haulCooldown > 0f || _stumble > 0f || o.Wish.sqrMagnitude < 0.09f || !raft.Contains(_t.position, 0.6f)) return false;
            var local = Flatten(raft.transform, _t.position);
            if (local.y > -0.3f || local.y < -2f || Vector3.Dot(Flat(raft.transform.position - _t.position).normalized, o.Wish.normalized) < 0.5f) return false;
            StartHaul(ClampToRaft(local, 0.55f), true, 0.45f);
            return true;
        }

        /// Up onto the raft from right beside it, whichever way they are facing.
        public void ClimbAboard()
        {
            var raft = Links.Raft;
            if (OnRaft || Hauling && _haulRaft || _stumble > 0f || raft == null || raft.Transform == null || !raft.Contains(_t.position, 1.6f)) return;
            StartHaul(ClampToRaft(Flatten(raft.Transform, _t.position), 0.55f), true, 0.6f);
        }

        /// Where on the raft the feet are, raft space.
        public Vector3 OnBoard => Links.Raft?.Transform != null ? Flatten(Links.Raft.Transform, _t.position) : Vector3.zero;

        /// Carried along by however far the raft, or whatever is underfoot, has moved since last frame.
        void Ride()
        {
            if (_ride != null && Grounded && !OnRaft)
            {
                var carried = _ride.position + _ride.rotation * _rideLocal - _t.position;
                if (carried.sqrMagnitude > 1e-8f && carried.sqrMagnitude < 1f) { Physics.SyncTransforms(); _cc.Move(carried); }
            }
            var raft = Links.Raft?.Transform;
            if (!OnRaft || !_raftHeld || raft == null) return;
            if (_t.IsChildOf(raft)) { Physics.SyncTransforms(); return; } // someone parented us; already carried
            Place(raft.position + raft.rotation * _raftLocal);
            var turn = raft.rotation * Quaternion.Inverse(_raftRot);
            Yaw += Mathf.DeltaAngle(0f, turn.eulerAngles.y);
        }

        void Remember()
        {
            var under = Grounded && !OnRaft && _hasGround ? _ground.collider : null;
            _ride = under != null && (under.attachedRigidbody == null || under.attachedRigidbody.isKinematic) ? under.transform : null;
            if (_ride != null) _rideLocal = Quaternion.Inverse(_ride.rotation) * (_t.position - _ride.position);
            var raft = Links.Raft?.Transform;
            _raftHeld = OnRaft && raft != null;
            if (!_raftHeld) return;
            _raftLocal = Flatten(raft, _t.position); _raftRot = raft.rotation;
        }

        // ------------------------------------------------------------------ facing

        void Turn(in Order o, float dt)
        {
            Vector3 face = Vector3.zero; float rate = Mathf.Lerp(14f, 6.5f, o.Burden);
            if (_rail) { face = -_railNormal; rate = 12f; }
            else if (_stumble > 0f) rate = 0f;
            else if (Sliding) { face = Flat(Velocity); rate = 9f; }
            else if (o.Face.sqrMagnitude > 0.01f) { face = o.Face; rate = 20f; }
            else if (OnNet) { face = Vector3.forward; rate = 12f; }
            else if (o.Wish.sqrMagnitude > 0.01f) face = o.Wish;
            if (!Grounded && !Swimming && !OnNet && o.Face.sqrMagnitude < 0.01f) rate *= 0.4f;

            float before = Yaw;
            if (face.sqrMagnitude > 0.01f)
                Yaw = Mathf.LerpAngle(Yaw, Mathf.Atan2(face.x, face.z) * Mathf.Rad2Deg, 1f - Mathf.Exp(-rate * dt));
            if (o.MostTurn > 0f) Yaw = before + Mathf.Clamp(Mathf.DeltaAngle(before, Yaw), -o.MostTurn * dt, o.MostTurn * dt);
            float turn = Mathf.DeltaAngle(before, Yaw) / dt;
            float bank = Grounded && !_rail ? Mathf.Clamp(turn / 360f, -1f, 1f) * Mathf.Clamp01(Flat(Velocity).magnitude / SprintSpeed) * -13f : 0f;
            Bank = DeckFooting.Damp(Bank, bank, 9f, dt);
            _t.rotation = Quaternion.Euler(0f, Yaw, 0f);
        }
    }
}
