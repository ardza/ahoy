using System.Collections.Generic;
using UnityEngine;

namespace Ahoy
{
    /// <summary>
    /// Captain Wren. Ties the pieces together: what the player is pressing goes to the motor, hands and reach,
    /// and what happened comes back out as animation, sound, rumble and camera.
    /// </summary>
    [DefaultExecutionOrder(50)]
    [RequireComponent(typeof(CharacterController))]
    public sealed partial class Captain : MonoBehaviour, IPlayer
    {
        public static Captain Instance { get; private set; }
        /// 0..1 while a hold-to-use job is under way, for the ring round the prompt.
        public static float HoldProgress { get; private set; }

        /// The item the prompt is on, or null. For the rim light.
        public ItemObject FocusItem => _reach.FocusItem;
        /// What Throw would let go of.
        public ItemObject Active => _hands.Active;
        public bool Swimming => _motor.Swimming;
        public bool Bracing => _motor.AtRail || _motor.Ducking;
        public bool Sliding => _motor.Sliding;
        public bool OnRaft => _motor.OnRaft;
        /// 0 at a run .. 1 flat out or sliding.
        public float Haste { get; private set; }
        /// Middle of the chest, smoothed over steps. The camera hangs from this.
        public Vector3 Eyeline => transform.position + Vector3.up * (1.05f + _motor.StepLag);
        public CameraRig Rig { get; private set; }
        /// Goes up each time the captain is put somewhere rather than walking there.
        internal int Warps { get; private set; }

        public Transform Transform => transform;
        public Vector3 Velocity => _motor.Velocity;
        public IReadOnlyList<ItemDef> Held => _hands.Held;
        public IInteractable Focus => FromBelow;
        public bool Aiming { get; private set; }
        public bool ThrowReady => _aim != null && _aim.Ready;
        public bool InWater => _motor.Swimming;

        CharacterController _cc;
        CaptainMotor _motor;
        CaptainHands _hands;
        CaptainReach _reach;
        CaptainAim _aim;
        ICaptainBody _body;
        Transform _pivot;
        Renderer[] _renderers;
        bool _control = true, _shown = true, _holdSpent, _rescan;
        float _stateTime, _grabBuffer, _hold, _stride, _squash = 1f, _squashSpeed, _faceTime, _actTime, _throwIn = -1f, _scrape; float _nextThrow; bool _aimedThrow, _loading;
        IInteractable _holding;
        BodyAct _act;

        // ------------------------------------------------------------------ life

        void Awake()
        {
            Instance = this;
            ShipProbe.Self = transform;
            _cc = GetComponent<CharacterController>();
            _motor = new CaptainMotor(_cc);
            _hands = new CaptainHands(_cc);
            _reach = new CaptainReach(_hands, Take);
            _aim = new CaptainAim(_hands, transform.parent);

            _pivot = new GameObject("Body").transform;
            _pivot.SetParent(transform, false);
            _body = CaptainModel.TryLoad(_pivot);
            if (_body == null) _body = new CaptainStandIn(_pivot);
            _paddle = new PaddlePose(_pivot, _body); _eatPose = new EatPose(_pivot, _body); _strikePose = new StrikePose(_pivot, _body); _makePose = new MakePose(_pivot, _body);
            _hands.Attach(_body); // before the first animation, while the bones are at rest
            _renderers = _body.Root.GetComponentsInChildren<Renderer>(true);

            Rig = CameraRig.Create(transform.parent, this);
            Links.Player = this;
            Links.Camera = Rig.Lens;
            Links.Shake = Shake;
            Run.StateChanged += OnState;
            Run.Restarting += OnRestart;
            Run.HazardFired += OnHazard;
            BackToStart();
        }

        void OnDestroy()
        {
            Run.StateChanged -= OnState; Run.Restarting -= OnRestart; Run.HazardFired -= OnHazard;
            _aim?.Dispose(); _fishShow?.Dispose(); _body?.Dispose();
            if (ReferenceEquals(Links.Player, this)) { Links.Player = null; Links.Camera = null; Links.Shake = (a, w) => { }; }
            if (Instance == this) Instance = null;
        }

        void OnRestart()
        {
            _hands.Forget();
            transform.SetParent(Home, true); // the raft may have taken us aboard
            _control = true;
            _motor.NetUp = false;
            CameraRig.Released = false;
            BackToStart();
        }

        Transform Home => Rig != null ? Rig.transform.parent : transform.parent;

        void BackToStart()
        {
            Aiming = Paddling = _asks = CargoOpen = CargoCancelled = _reads = false; _use.Cancel(); StowRod(); _blow.Reset(); _strikes = null; _laid.Clear(); _eats = BodyAct.Move; ForgetLift(); EndEmote(); _aim.Hide(); _reach.Clear();
            _grabBuffer = _hold = HoldProgress = _stride = _squashSpeed = Haste = _actTime = 0f; _squash = 1f; _throwIn = -1f; _faceTime = 0f;
            _holding = null; _holdSpent = false; _act = BodyAct.Move; _rescan = true;
            Warp(Net.Duo.StartSpot, 180f); // looking aft, down the length of the deck
            _body.Snap();
        }

        void OnState(RunState s)
        {
            _stateTime = 0f; _rescan = true;
            if (s == RunState.Leap && !_motor.OnRaft) DropAll();
            if (s == RunState.Aboard) { _hands.DropAll(Vector3.zero, true, 0f); Controls.Rumble(0.3f, 0.5f, 0.35f); }
            if (s == RunState.Drowned || s == RunState.Haul || s == RunState.Title) { Aiming = false; _throwIn = -1f; HoldProgress = _hold = 0f; _reach.Clear(); }
        }

        void OnHazard(Hazard h)
        {
            if (h == Hazard.LadderBreaks) _motor.NetUp = true;
            _rescan = true;
        }

        // ------------------------------------------------------------------ IPlayer

        public void ControlEnabled(bool on) => _control = on;

        public void Teleport(Vector3 pos, float yaw)
        {
            // A nudge out of something's way shouldn't stop the legs or swing the view round.
            if (Vector3.Distance(pos, transform.position) < 2f && Steering) { _motor.Nudge(pos); return; }
            Warp(pos, yaw);
        }

        void Warp(Vector3 pos, float yaw)
        {
            _motor.Warp(pos, yaw);
            Warps++;
            Rig.Snap(yaw);
        }

        public void DropAll() => _hands.DropAll(_motor.Velocity * 0.5f, _motor.OnRaft, 1f);

        public void Stumble(Vector3 impulse, float seconds)
        {
            if (Run.State == RunState.Haul || Run.State == RunState.Drowned) return;
            EndEmote();
            bool lost = _motor.Stumble(impulse, seconds);
            if (!lost)
            {
                Rig.AddShake(0.25f); Controls.Rumble(0.5f, 0.3f, 0.3f);
                return;
            }
            Aiming = false; _throwIn = -1f; _hold = HoldProgress = 0f;
            _hands.DropHands(_motor.Velocity * 0.4f, _motor.OnRaft, 1.5f);
            Rig.AddShake(0.45f); Controls.Rumble(0.8f, 0.6f, 0.4f);
            _squashSpeed -= 2f;
            Sfx.Bark("wren", "stumble");
        }

        void Shake(float amount, Vector3 where)
        {
            float near = Mathf.Lerp(1f, 0.25f, Mathf.InverseLerp(6f, 26f, Vector3.Distance(where, transform.position)));
            amount = Mathf.Clamp01(amount) * near;
            Rig.AddShake(amount);
            Controls.Rumble(amount, amount * 0.6f, 0.2f + 0.4f * amount);
        }

        // ------------------------------------------------------------------ every frame

        bool Steering => _control && !Felled && (Run.State == RunState.Prelude || Run.State == RunState.Scramble || Run.State == RunState.Leap || Run.State == RunState.Aboard || Run.State == RunState.Sea);

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (Run.Paused) { _emotePress.Cancel(); CancelCargo(); }
            if (Run.Paused || dt <= 0f) return;
            _stateTime += dt; TickFelled();
            if (_rescan) { _rescan = false; _reach.Rescan(); }

            bool steer = Steering;
            // The press that started the run shouldn't also make the captain jump.
            bool press = steer && _stateTime > 0.15f;
            if (InputReader.DebugViewDown) Rig.FirstPerson = !Rig.FirstPerson;

            bool busy = _motor.Hauling || _motor.Stumbling;
            var active = _hands.Active;
            Aiming = steer && Controls.AimHeld && !Paddling && !CargoOpen && active != null && !busy && !_motor.Swimming && _throwIn < 0f;

            var stick = steer ? Controls.Move : Vector2.zero;
            var wish = Rig.Heading * new Vector3(stick.x, 0f, stick.y);
            var ahead = Rig.Heading * Vector3.forward;
            TickCargo(press && !busy);
            TickEmote(press && !CargoOpen, Aiming || _throwIn >= 0f || _holding != null, stick, dt);
            bool armful = TickLift(press, steer, dt, ref wish);
            armful |= TickFish(press && !busy && !armful && !CargoOpen && !Aiming, stick, dt, ref wish);
            // The press that puts the notebook or the map away does only that: what they hold isn't dropped, thrown, drunk or eaten by it.
            bool open = Reads || _reads, book = Reads; TickBook(press && !busy && !armful && !CargoOpen && _pee == 0); bool shutBook = book && !Reads && Controls.UseDown && !Threatened;
            armful |= TickRevive(press && !busy && !armful && !CargoOpen && !shutBook, shutBook);
            armful |= TickUse(press && !busy && !armful && !CargoOpen && !shutBook && _pee == 0, dt, ref wish); bool shut = open && !Reads && !_reads;
            if (_fishWords.Length > 0) UseWords = _fishWords; if (_aidWords.Length > 0) UseWords = _aidWords;
            TickEat(stick, busy || armful, dt);
            armful |= TickPee(press && !busy && !armful && !CargoOpen && !shut, stick, ref wish);
            if (!TickPaddle(press && !busy && !armful && !CargoOpen, steer, stick, dt, ref wish, out var outward) && !armful) TickGrab(press && !busy && !CargoOpen, steer, dt, ref wish);
            TickWake(_control && !Run.MenuOpen, dt);
            if (Run.State == RunState.Aboard && !steer && _motor.OnRaft) wish = ToSeat();

            _faceTime -= dt;
            var face = Aiming || _reads || _faceTime > 0f || Rig.FirstPerson && steer ? ahead : Vector3.zero;
            if (_loading && _faceTime > 0f && Links.Raft?.Transform != null) face = Flat(Links.Raft.Transform.position - transform.position).normalized;
            if (Making) face = Flat(_fitAt - transform.position);
            if (_holding != null) face = Flat(_holding.PromptPoint - transform.position);
            if (_eats != BodyAct.Move) { face = Flat(_eatAt - transform.position); if (face.sqrMagnitude < 0.04f) face = Vector3.zero; if (_eatTime < EatPose.Taken) wish = face.sqrMagnitude > 0.3f ? face.normalized * 1.6f : Vector3.zero; } // a step nearer if it's far for an arm
            if (Paddling) face = outward;
            if (_rod != RodState.Away) face = _fishWay;
            if (Pulling && _friend != null) face = Flat(_friend.transform.position - transform.position);
            bool helps = TickHelp(ref wish, ref face); var flesh = Flesh; bool dry = !_motor.Swimming;
            _motor.Tick(new CaptainMotor.Order
            {
                Wish = Aiming ? wish * 0.55f : wish,
                Sprint = Controls.SprintHeld && !Aiming && !armful && !_reads && (!dry || (flesh != null ? AtSea.BodyRules.Sprints(flesh.Mine) : !Limps)),
                Brace = steer && Controls.BraceHeld,
                JumpDown = press && Controls.JumpDown && !helps,
                JumpHeld = InputReader.JumpHeld,
                Face = face,
                LoadSpeed = (Carrying ? Lifting.Pace : _hands.Speed) * (!dry || helps ? 1f : flesh != null ? AtSea.BodyRules.Pace(flesh.Mine) : Limps ? AtSea.LegHurt.Pace : 1f),
                Burden = Carrying ? 0.6f : _hands.Burden,
                MostTurn = _hands.MostTurn,
                CanJump = _hands.Burden < 0.9f,
                Sinking = Run.State == RunState.Drowned,
            }, dt);

            _aim.TrackRaft(dt);
            TickHands(press && !busy && !armful && !CargoOpen && (!shut || _throwIn >= 0f), dt);
            if (steer && !busy && _throwIn < 0f && !Paddling && !armful && !CargoOpen) _reach.Tick(this, transform.forward, ahead); else _reach.Clear();
            if (press && Controls.WhistleDown) { Sfx.PlayAt("whistle", transform.position + Vector3.up * 1.5f, 1f); Net.Duo.Whistle(); }
            Feedback(dt);
        }

        /// Safe aboard: a few steps to the place kept clear of the crew and the cargo.
        Vector3 ToSeat()
        {
            var raft = Links.Raft?.Transform;
            if (raft == null) return Vector3.zero;
            var way = Flat(raft.TransformPoint(RaftRules.CaptainSeat(Net.Duo.Me)) - transform.position);
            float far = way.magnitude;
            return far < 0.12f ? Vector3.zero : way / far * Mathf.Clamp(far * 0.7f, 0.12f, 0.45f);
        }

        void FixedUpdate() { if (!Run.Paused) _aim.Guide(Time.fixedDeltaTime); }

        void LateUpdate()
        {
            float dt = Run.Paused ? 0f : Mathf.Min(Time.deltaTime, 0.05f);
            if (dt > 0f) RideAlong(dt);
            if (dt > 0f) Lean(dt);
            if (dt > 0f) _paddle.Tick(_showing, AtSea.LegSea.Current != null && AtSea.LegSea.Current.State.Oar && !Digging, dt);
            if (dt > 0f) _eatPose.Of = _eatThing != null ? _eatThing.Def.Id : null; _eatPose.OtherFree = !_hands.Holds(EatsLeft ? CarrySlot.RightHand : CarrySlot.LeftHand); _eatPose.Tick(_showing, EatsFrom, EatsLeft, dt);
            if (dt > 0f) { _strikePose.Tick(_showing, StrikesLeft, dt); _makePose.Tick(_showing, _fitAt, Eager, dt); _chartPose?.Tick(_reads, dt); ShowFlesh(dt); }
            _hands.Follow(dt); ShowChart(dt);
            if (_strikes != null && _hands.Has(_strikes)) _strikePose.Hold(_strikes.transform);
            if (_eatThing != null) _eatPose.Tip(_eatThing.transform);
            ShowFish(dt);
            var raft = Links.Raft?.Transform;
            if (!Run.Paused) Rig.Follow(LooksFrom, raft != null ? raft.position : Vector3.zero, raft != null && Aiming ? _aim.Grip : 0f, dt);
            Rig.Tick(Run.Paused || Run.State == RunState.Title || Run.State == RunState.Haul ? Vector2.zero : Controls.Look, dt);
            Bare();
            if (Run.Paused) return;
            _aim.Draw(Aiming, _motor.Swimming || _throwIn >= 0f || !(Practice.Active || Run.State == RunState.Scramble || Run.State == RunState.Leap || Run.State == RunState.Sea) ? null : _hands.Active, Rig.transform.position, Rig.LookRotation * Vector3.forward, transform.position, _motor.OnRaft, dt);
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        // ------------------------------------------------------------------ using, taking, throwing

        void TickGrab(bool press, bool steer, float dt, ref Vector3 wish)
        {
            _grabBuffer = press && Controls.GrabDown ? 0.22f : _grabBuffer - dt;
            if (!steer || !Controls.GrabHeld) _holdSpent = false;
            var f = _reach.Focus;
            if (f is Object o && o == null) f = null;

            if (f == null || !press || f is AtSea.LegThing o_ && o_.By != Ahoy.Act.Grab) { StopHolding(); return; }
            if (f is AtSea.LegThing going && going.Goes)
            {
                if (!Controls.GrabHeld || _holdSpent) { StopHolding(); return; }
                if (!f.CanUse(this)) { _holdSpent = true; StopHolding(); _reach.Clear(); return; }
                _holding = f; wish = Vector3.zero; HoldProgress = going.Work(); Controls.Rumble(0.12f, 0.04f, 0.06f);
                return;
            }
            if (f.HoldSeconds <= 0f)
            {
                StopHolding();
                if (_grabBuffer <= 0f || !f.CanUse(this)) return;
                _grabBuffer = 0f;
                f.Use(this);
                if (!(f is CaptainReach.Pickup)) { _body.Grab(); Controls.Rumble(0.1f, 0.3f, 0.08f); }
                _reach.Clear();
                return;
            }
            if (!Controls.GrabHeld || _holdSpent || !f.CanUse(this)) { StopHolding(); return; }
            if (!ReferenceEquals(_holding, f)) { _holding = f; _hold = 0f; _body.Grab(); }
            _hold += dt; wish = Vector3.zero;
            HoldProgress = Mathf.Clamp01(_hold / f.HoldSeconds);
            Controls.Rumble(0.08f + 0.2f * HoldProgress, 0f, 0.06f);
            if (_hold < f.HoldSeconds) return;
            _holdSpent = true; StopHolding();
            f.Use(this);
            Controls.Rumble(0.4f, 0.6f, 0.15f);
            _reach.Clear();
        }

        /// Down on their knees at it, with their hands.
        /// One pull at the sand, in seconds.
        internal const float DigStroke = 0.95f;
        bool Digging => _holding is AtSea.LegThing t && t.Goes;

        void StopHolding() { _holding = null; _hold = 0f; HoldProgress = 0f; }

        void Take(ItemObject item)
        {
            bool stowed = item.Aboard; if (!_hands.Take(item)) return;
            _body.Grab();
            bool heavy = item.Def.Size == ItemSize.Heavy;
            Sfx.PlayAt(stowed ? "lift" : "grab", item.transform.position, heavy ? 1f : 0.8f);
            Controls.Rumble(heavy ? 0.6f : 0.15f, 0.4f, heavy ? 0.2f : 0.08f);
            if (heavy) _squashSpeed -= 2.2f;
            if (item.Def.Id == "bell") Sfx.Bark("wren", "grab_bell");
            else if (item.Def.Id == "portrait") Sfx.Bark("wren", "junk");
        }

        void TickHands(bool press, float dt)
        {
            if (_throwIn >= 0f)
            {
                _throwIn -= dt;
                if (_throwIn < 0f) LetFly();
                return;
            }
            if (!press) return;
            var item = _hands.Active;
            if (item == null) return;
            // At the raft's side of the ship, keep the button down and everything carried goes across, one after another.
            _nextThrow -= dt;
            bool more = InputReader.ThrowHeld && _aim.Ready && !Aiming && _nextThrow <= 0f;
            if ((Controls.ThrowDown || more) && !_motor.Swimming && (Aiming || !Rows))
            {
                // A short wind-up: long enough to see, too short to feel.
                _throwIn = item.Def.Size == ItemSize.Heavy ? 0.16f : 0.09f;
                _faceTime = 0.4f; _aimedThrow = Aiming; _loading = !Aiming && _aim.Ready;
                _body.Throw(_throwIn);
            }
            else if (Controls.DropDown)
            {
                Sfx.PlayAt("drop", item.transform.position, 0.7f);
                _hands.Drop(item, _motor.Velocity * 0.5f, _motor.OnRaft);
                Controls.Rumble(0.15f, 0.1f, 0.08f);
            }
        }

        void LetFly()
        {
            _throwIn = -1f;
            var item = _hands.Active;
            if (item == null || _motor.Stumbling) return;
            var look = Rig.LookRotation * Vector3.forward;
            // Not lined up: if the raft is in reach and in front, it goes there. Otherwise it goes where the camera looks.
            CaptainAim.Plan plan = default;
            bool home = !_aimedThrow && _aim.Quick(item, look, transform.position, _motor.OnRaft, out plan);
            if (!home && _loading) return; // it would have gone in the sea: keep hold of it
            if (!home)
                plan = _aim.Solve(item, Rig.transform.position, look, transform.position, _motor.OnRaft);
            _hands.Throw(item, plan.Origin, plan.Velocity, plan.Time);
            if (home) _aim.SeeHome(item, plan.Time);
            _nextThrow = 0.18f;
            float w = item.Def.Size == ItemSize.Heavy ? 1f : item.Def.Size == ItemSize.Big ? 0.6f : 0.25f;
            Sfx.PlayAt("throw", plan.Origin, 0.6f + 0.4f * w);
            Controls.Rumble(0.2f + 0.6f * w, 0.5f, 0.1f + 0.15f * w);
            Rig.AddShake(0.12f + 0.2f * w);
            _squashSpeed += 1.2f;
        }

        /// Shoulder loose things aside instead of stopping dead against them.
        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            var body = hit.rigidbody;
            if (body == null || hit.moveDirection.y < -0.4f || body.isKinematic && !Net.Duo.Guest) return;
            var push = Flat(hit.moveDirection).normalized * Mathf.Min(3f, Flat(_motor.Velocity).magnitude) * (10f / (10f + body.mass));
            if (body.isKinematic) { Net.Duo.Shove(body, push); return; }
            var v = body.linearVelocity;
            if (Vector3.Dot(v, push) < push.sqrMagnitude) body.linearVelocity = new Vector3(push.x, v.y, push.z);
        }

        // ------------------------------------------------------------------ showing it

        void Feedback(float dt)
        {
            var p = transform.position;
            float speed = Flat(_motor.Velocity).magnitude;
            bool wet = _motor.WaterDepth > 0.03f;

            if (_motor.JustJumped) { Sfx.PlayAt("jump", p, 0.6f); _squashSpeed += 2.6f; }
            if (_motor.JustLanded > 1.5f)
            {
                float hard = Mathf.InverseLerp(2f, 14f, _motor.JustLanded);
                Sfx.PlayAt("land", p, 0.4f + 0.6f * hard);
                if (wet) Sfx.PlayAt("splash_small", p, 0.6f);
                _squashSpeed -= 1.6f + 5f * hard;
                Controls.Rumble(0.15f + 0.6f * hard, 0.1f, 0.08f + 0.12f * hard);
                if (hard > 0.35f) Rig.AddShake(0.3f * hard);
            }
            Landed();
            if (_motor.JustSplashed > 0f)
            {
                bool big = _motor.JustSplashed > 5f;
                Sfx.PlayAt(big ? "splash_big" : "splash_small", p, big ? 1f : 0.7f);
                if (big) { Rig.AddShake(0.3f); Controls.Rumble(0.5f, 0.3f, 0.25f); }
                if (_hands.Burden > 0.9f) _hands.DropHands(Vector3.zero, false, 0.2f); // nobody swims with a powder keg
            }
            if (_motor.JustHitWall > 0f) { Sfx.PlayAt("land", p, 1f); Rig.AddShake(0.35f); Controls.Rumble(0.7f, 0.4f, 0.2f); _squashSpeed -= 3f; }
            if (_motor.JustHauled) { Sfx.PlayAt("grab", p, 0.5f); _body.Grab(); }

            // One stride is two steps. Longer legs at speed, small shuffles under a load.
            bool walking = _motor.Grounded && !_motor.Sliding && !_motor.AtRail && !_motor.Stumbling || _motor.OnNet;
            float pace = _motor.OnNet ? _motor.Velocity.magnitude : speed;
            if (walking && pace > 0.25f)
            {
                float before = _stride;
                _stride += pace * dt / (Limps ? Mathf.Lerp(0.3f, 2.08f, pace / 3.9f) : Mathf.Lerp(1.25f, 2.9f, pace / 7f));
                if (Mathf.Floor(before * 2f) != Mathf.Floor(_stride * 2f)) Footstep(p, pace, wet);
                _stride = Mathf.Repeat(_stride, 1f);
            }
            if (_motor.Sliding)
            {
                _scrape -= dt;
                if (_scrape <= 0f) { _scrape = 0.12f; Controls.Rumble(0.12f + 0.03f * speed, 0.05f, 0.14f); }
            }

            float haste = _motor.Swimming || _motor.Hauling ? 0f : _motor.Sliding ? Mathf.InverseLerp(3f, 9f, speed) * 1.3f : _motor.Grounded ? Mathf.InverseLerp(5.7f, 6.9f, speed) : Haste;
            Haste = DeckFooting.Damp(Haste, haste, 5f, dt);

            var act = WhatAct(speed);
            if (act != _act) { _act = act; _actTime = 0f; } else _actTime += dt;
            _showing = new CaptainPose
            {
                Act = act, Speed = pace, ActTime = act == BodyAct.Paddle ? Digging ? Mathf.Repeat(_actTime / DigStroke, 1f) : AtSea.LegSea.Current.Stroke : act == BodyAct.Stumble ? _motor.StumbleTime : act == BodyAct.Strike ? _blow.Time : act >= BodyAct.Down && act <= BodyAct.PullUp ? _bodyAt : _actTime, ActLength = act == BodyAct.Paddle ? (_side > 0 ? 1f : 0f) : act == BodyAct.Eat || act == BodyAct.Drink ? _eatKind : act == BodyAct.Make ? (_fitAt.y - transform.position.y < 0.75f ? 1f : 0f) : act == BodyAct.Strike ? (float)_swing : act == BodyAct.Down ? (Flesh != null && Flesh.FromFall(Net.Duo.Me) ? 1f : 0f) : _motor.StumbleLength,
                TwoHanded = _hands.TwoHanded || Carrying, Lifting = Carrying, Aiming = Aiming || _throwIn >= 0f, Stride = _stride, Limps = Limps,
            };
            if (act == BodyAct.Emote) { _showing.Emote = Emote.Now; _showing.ActTime = Emotes.ClipTime(Emote.Now, Emote.Time); }
            _body.Tick(_showing, dt);
        }
        CaptainPose _showing;
        /// What they are seen doing.
        internal BodyAct Act => _showing.Act;

        /// Everything the friend's PC needs to show this captain.
        internal void Tell(ref Net.CaptainState s)
        {
            s.Pos = transform.position; s.Vel = _motor.Velocity; s.Yaw = transform.eulerAngles.y; s.LookYaw = Rig.Yaw; s.LookPitch = Rig.Pitch;
            s.Act = _showing.Act == BodyAct.Emote ? EmoteTable.ToAct(_showing.Emote, Emote.Turn) : (byte)_showing.Act; s.ActTime = _showing.ActTime; s.ActLength = _showing.ActLength; s.Speed = _showing.Speed; s.Stride = _showing.Stride;
            s.Aiming = _showing.Aiming; s.OnRaft = _motor.OnRaft; s.InWater = _motor.Swimming;
            s.Hidden = Run.State == RunState.Drowned && _stateTime > 4f; // gone down out of sight
            _hands.Tell(ref s); s.Lit = LampLit; s.Limps = Limps; TellFish(ref s.Fish); TellChart(ref s);
        }

        void Footstep(Vector3 p, float pace, bool wet)
        {
            float v = Mathf.Lerp(0.25f, 0.6f, pace / 7f) + 0.25f * _hands.Burden;
            bool sand = ShipMotion.AtSea && !_motor.OnRaft;
            bool rock = sand && !wet && ShipProbe.OnRock(p); Sfx.PlayAt(rock ? "step_rock" : wet || sand ? "step_wet" : "step_wood", p, sand && !wet && !rock ? v * 0.45f : v);
            if (_hands.Burden > 0.9f) { Controls.Rumble(0.35f, 0f, 0.07f); Rig.AddShake(0.08f); }
        }

        BodyAct WhatAct(float speed)
        {
            if (BodyWord(out var word)) return word;
            if (Run.State == RunState.Haul && _motor.OnRaft && HaulResult.Survived) return BodyAct.Cheer;
            if (_motor.Lifted) return BodyAct.Ride;
            if (_motor.Stumbling) return BodyAct.Stumble;
            if (Pulling) return BodyAct.Pull;
            if ((Kneeling || Digging) && AtSea.LegSea.Current != null) return BodyAct.Paddle;
            if (_motor.Swimming) return BodyAct.Swim;
            if (_motor.OnNet || _motor.Hauling) return BodyAct.Climb;
            if (_motor.Sliding) return BodyAct.Slide;
            if (!_motor.Grounded && _motor.AirTime > 0.1f) return BodyAct.Fall;
            if (_motor.AtRail || _motor.Ducking && speed < 1.2f) return BodyAct.Brace;
            if (_use.Looking) return BodyAct.Spy;
            if (Making) return BodyAct.Make; if (Reads) return BodyAct.Read;
            if (Striking) return BodyAct.Strike;
            if (_eats != BodyAct.Move) return _eats;
            return Emote.Now != null ? BodyAct.Emote : BodyAct.Move;
        }

        /// Stands the body up against the tilt, leans into turns, and squashes and stretches on jumps and landings.
        void Lean(float dt)
        {
            // Spring back to full height. Small steps keep it steady at low frame rates.
            for (float left = dt; left > 0f; left -= 0.01f)
            {
                float h = Mathf.Min(0.01f, left);
                _squashSpeed += ((1f - _squash) * 420f - _squashSpeed * 22f) * h;
                _squash += _squashSpeed * h;
            }
            _squash = Mathf.Clamp(_squash, 0.68f, 1.25f);
            float wide = 1f / Mathf.Sqrt(_squash);
            _pivot.localScale = new Vector3(wide, _squash, wide);

            float upright = _motor.Swimming || _motor.OnRaft ? 1f : _motor.Sliding || _motor.OnNet ? 0f : 0.6f;
            var want = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, ShipMotion.WorldUp), upright);
            _lean = Quaternion.Slerp(want, _lean, Mathf.Exp(-9f * dt));
            _pivot.rotation = _lean * transform.rotation * Quaternion.Euler(0f, 0f, _motor.Bank);
            _pivot.localPosition = new Vector3(0f, _motor.StepLag, 0f);
        }
        Quaternion _lean = Quaternion.identity;

        /// Hides the body when the camera is inside it, but keeps its shadow on the deck.
        public void ShowBody(bool on)
        {
            if (on == _shown) return;
            _shown = on;
            foreach (var r in _renderers)
                if (r != null) r.shadowCastingMode = on ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Instance = null; HoldProgress = 0f; }
    }
}
