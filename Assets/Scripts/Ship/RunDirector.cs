using System;
using UnityEngine;

namespace Ahoy
{
    /// <summary>
    /// Runs the show: the clock, the ship's motion, what goes wrong when, and how it ends. Everything the Ship section
    /// makes hangs under this object, and a restart puts it all back without loading anything.
    /// Ticks first of all, so everyone else in the frame reads a ship that has already moved.
    /// </summary>
    [DefaultExecutionOrder(-950)]
    public sealed class RunDirector : MonoBehaviour
    {
        public static RunDirector Current { get; private set; }

        readonly HazardSchedule _schedule = new HazardSchedule();
        readonly System.Random _rng = new System.Random();
        Action<Hazard> _fire;

        SinkVariant _variant = SinkVariant.All[0];
        Raft _raft;
        ItemSpawner _items;
        MastRig _mast;
        SlidingCargo _cargo;
        CannonRig _cannon;
        DoorRig _door;
        HoldRig _hold;
        RoomLife _rooms;
        WaveRig _waves;
        MooringLine _line;
        CrewRig _crew;
        Debris _debris;

        float _in;               // seconds in this state
        float _motion, _blend, _blendFrom;
        float _commit, _breath, _swimOut, _stuck, _timeLeft;
        bool _built, _paused, _thrown, _tossed;
        Vector3 _safe;
        Ending _ending;

        public SinkVariant Variant => _variant;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (Current != null) return;
            var go = new GameObject("Ahoy Ship");
            DontDestroyOnLoad(go);
            go.AddComponent<RunDirector>();
        }

        void Awake()
        {
            Current = this;
            _fire = OnHazard;
            Run.RequestStart = StartRun;
            Run.RequestRestart = Restart;
            Run.RequestTitle = ToTitle;
            Run.RequestSail = SetSail;
            Run.CanSail = CanSail;
            Net.Together.Begin = StartTogether;
            // The raft announces itself straight away; the rest waits for Start, when Look has set the paint.
            var raft = new GameObject("Raft");
            raft.transform.SetParent(transform, false);
            _raft = raft.AddComponent<Raft>();
            _motion = TitleTime(0f);
            Move(0f);
        }

        void Start()
        {
            var t = transform;
            ShipBuilder.Build(t);
            _raft.Dress();
            _debris = Part<Debris>("Debris");
            _mast = Part<MastRig>("Mast");
            _mast.Build(t);
            _cannon = Part<CannonRig>("Cannon");
            _cannon.Build(t);
            _cargo = Part<SlidingCargo>("Loose cargo");
            _cargo.Cannon = _cannon;
            _cargo.Build(t);
            _mast.Landed = _cargo.Smash;
            _door = Part<DoorRig>("Cabin door");
            _door.Build(t);
            _rooms = Part<RoomLife>("Rooms");
            _rooms.Build(t);
            _hold = Part<HoldRig>("Hold");
            _hold.Build(t);
            _waves = Part<WaveRig>("Waves");
            _line = Part<MooringLine>("Mooring line");
            _line.Build();
            BoardingNet.Build(t, -1f, 2.6f);
            BoardingNet.Build(t, 1f, 1.2f);
            _crew = Part<CrewRig>("Crew");
            _crew.Build(t, _cargo, _door);
            _items = Part<ItemSpawner>("Items");
            _built = true;
            SetStage();
        }

        T Part<T>(string name) where T : Component
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            return go.AddComponent<T>();
        }

        void OnDestroy()
        {
            if (Current != this) return;
            Current = null;
            Run.RequestStart = Run.RequestRestart = Run.RequestTitle = Run.RequestSail = () => { };
            Run.CanSail = () => false;
            Net.Together.Begin = null;
        }

        // ------------------------------------------------------------------ starting over

        void StartRun() { if (_built && Run.State == RunState.Title) Begin(); }

        /// The host presses Start.
        void StartTogether()
        {
            if (!_built || Run.State != RunState.Title || !Net.Duo.Ready) return;
            Net.Duo.Gather();
            Begin();
        }

        /// The host has begun a run, the first or another: build the same one here.
        void Join()
        {
            Unpause();
            if (Run.State != RunState.Title) Run.RaiseRestarting();
            SetStage();
            _blendFrom = _motion = -RunRules.Prelude;
            Begin();
            Net.Duo.Built();
        }

        void Restart()
        {
            if (Net.Duo.Guest) return; // the host's to decide
            if (!_built || Run.State == RunState.Title || Run.State == RunState.Prelude && !Practice.Active) return;
            Unpause();
            Run.RaiseRestarting();
            SetStage();
            _blendFrom = _motion = -RunRules.Prelude; // the toll hides the cut
            Begin();
        }

        void ToTitle()
        {
            if (!_built || Run.State == RunState.Title) return;
            Net.Duo.ToTitle();
            Unpause();
            Run.RaiseRestarting();
            SetStage();
            Run.Elapsed = -99f;
            Enter(RunState.Title);
            _motion = TitleTime(0f);
            Move(0f);
        }

        void Begin()
        {
            Run.Attempt++;
            _variant = Net.Duo.Guest ? SinkVariant.All[Mathf.Clamp(Net.Duo.World.Variant, 0, SinkVariant.All.Length - 1)] : SinkVariant.Pick(_rng);
            Run.Elapsed = -RunRules.Prelude;
            // Close enough to ease across; otherwise cut, behind the title's fade.
            _blendFrom = Mathf.Abs(_motion - Run.Elapsed) < 4f ? _motion : Run.Elapsed;
            _blend = 0f;
            _crew.Muster(Net.Duo.Attempt, Net.Duo.Captains);
            bool practise = Practice.Wanted && !Net.Duo.On && !Trying.Afloat;
            if (practise) { Run.Elapsed = PracticeClock; Practice.Begin(_items); }
            if (Links.Player != null) Links.Player.ControlEnabled(practise);
            _in = 0f;
            Run.SetState(RunState.Prelude);
            if (!practise) Move(0f);
            if (Net.Duo.Host) Net.Duo.Begin(System.Array.IndexOf(SinkVariant.All, _variant));
        }

        /// What the clock reads while it stands still for the practice.
        const float PracticeClock = -30f;

        /// The end of the calm: something hits the ship, and two seconds later the clock starts.
        void Struck()
        {
            _items.Unlash();
            Run.Elapsed = -RunRules.AfterHit;
            _blendFrom = _motion;
            _blend = 0f;
            var where = new Vector3(3.6f, -1f, 3f); // on the starboard bow, so she heels to port and the raft
            Links.Shake(1f, where);
            Controls.Rumble(1f, 0.8f, 0.6f);
            Sfx.PlayAt("wood_crack", where, 1f);
            Sfx.PlayAt("wave_hit", where, 1f);
            Debris.Burst(new Vector3(3.7f, 0.3f, 3f), 14, 0.32f, new Color(0.62f, 0.44f, 0.27f), new Vector3(-3f, 5f, 0f));
            var p = Links.Player;
            if (p == null) return;
            var at = p.Transform.position;
            // The clock always starts with the captain on the ship.
            if (p.InWater || !ShipSolids.OverHull(at, 0.1f)) p.Teleport(PracticePlan.BackOnDeck, 270f);
            else p.Stumble(new Vector3(-1.6f, 1.8f, 0f), 0.6f);
        }

        /// Everything back where it was a minute ago.
        void SetStage()
        {
            BringShipBack();
            _schedule.Reset();
            _gone = false; _commit = _breath = _swimOut = _stuck = _timeLeft = 0f;
            _thrown = _tossed = false;
            _ending = Ending.None;
            _safe = Net.Duo.StartSpot;
            HaulResult.Clear();
            Practice.Stop();
            _motion = -RunRules.Prelude;
            Move(0f);
            _crew.ResetCrew();   // off the raft before it is cleared
            _items.Respawn();
            _raft.ResetRaft();
            _mast.ResetMast();
            _cannon.ResetCannon();
            _cargo.ResetCargo();
            _door.ResetDoor();
            _hold.ResetHold();
            _rooms.ResetRooms();
            _waves.ResetWaves();
            _line.ResetLine();
            _debris.Clear();
            var who = Links.Player;
            if (who != null) who.Teleport(Net.Duo.StartSpot, 180f);
            Physics.SyncTransforms();
        }

        /// Nobody is left on their feet out there. It ends as it does for whoever doesn't get off the ship: on each PC for itself, from the same word of the host's.
        void Lost()
        {
            _gone = true; _ending = Ending.Drowned; Unpause(); Links.Player?.ControlEnabled(false); Sfx.PlayUi("bell_toll", 1f); HaulResult.Settle(Ending.Drowned, 0f, _raft, System.Array.Empty<ItemDef>(), false, true); Enter(RunState.Haul);
        }
        bool _gone;

        void Enter(RunState s) { _in = 0f; Run.SetState(s); }

        // ------------------------------------------------------------------ out to sea

        AtSea.LegSea _sea;
        AtSea.LegState _word;                             // guest: the host's first word from out there
        readonly System.Collections.Generic.List<GameObject> _away = new System.Collections.Generic.List<GameObject>();

        bool CanSail() => AtSea.OpenSea.Enabled && _built && Run.State == RunState.Haul && HaulResult.Survived && !Net.Duo.Guest;

        /// Alone or as host, from the haul.
        void SetSail()
        {
            if (!CanSail()) return;
            Net.Duo.SetSail();
            var haul = new System.Collections.Generic.List<string>(); var left = new System.Collections.Generic.List<string>();
            foreach (var d in _raft.Cargo) haul.Add(d.Id);
            foreach (var d in ItemCatalog.All) if (!haul.Contains(d.Id)) left.Add(d.Id);
            Cast(AtSea.LegSea.Lead((uint)_rng.Next(1, int.MaxValue), haul, left, _raft.Crew, Net.Duo.On ? AtSea.OpenSea.ForTwo : AtSea.OpenSea.Alone));
        }

        /// Guest: the host is out at sea. Go there too, from wherever this PC has got to, once it's known what it looks like.
        void Along()
        {
            if (_word.Pieces == null) _word = AtSea.LegState.New();
            if (!Net.Duo.Leg(ref _word)) return;
            if (Run.State != RunState.Haul) { _crew.Finish(false); Net.Duo.Close(); } // came in half way through
            Unpause();
            Cast(AtSea.LegSea.Follow(_word));
        }

        // What a middling run brings along, and what there is to try out on the island.
        static readonly string[] Packed = { "water", "hardtack", "limes", "oar", "rope", "cutlass", "hooks", "lantern", "spyglass", "pot", "shovel", "harpoon" };

        /// Trying things out at sea or on the island: the minute on the ship is over as soon as it begins, with a good haul.
        void StraightToSea()
        {
            if (_in < 0.5f || Links.Player == null) return; // everything has come to rest
            if (!Net.Duo.Guest)
            {
                _items.Unlash();
                foreach (var id in Packed) { ItemObject one = null; foreach (var i in ItemSpawner.Live) if (i != null && !i.Aboard && i.Def.Id == id) one = i; if (one == null) continue; if (one.Held && Net.Duo.Untie(one)) Lashing.Free(one); if (!one.Held && Net.Duo.Catches(one)) _raft.Take(one); }
                _crew.Muster();
            }
            Links.Player.Teleport(_raft.transform.TransformPoint(new Vector3(0.2f, 0.05f, Net.Duo.Me == 0 ? 0.35f : -0.45f)), 270f);
            Physics.SyncTransforms(); Finish(Ending.Aboard);
        }

        void Cast(AtSea.LegSea sea)
        {
            _sea = sea;
            PutShipAway();
            Physics.gravity = ShipMotion.Gravity;
            var p = Links.Player;
            if (p != null)
            {
                var raft = _raft.transform; var isle = sea.Plan.World(sea.Plan.Island.At) - raft.position;
                p.Teleport(raft.TransformPoint(new Vector3(0.2f, 0.03f, Net.Duo.Me == 0 ? 0.35f : -0.45f)), Mathf.Atan2(isle.x, isle.z) * Mathf.Rad2Deg);
                p.ControlEnabled(true);
            }
            Physics.SyncTransforms();
            Enter(RunState.Sea);
        }

        /// The ship and everything on her are switched off: nothing there ticks, sounds or bumps into anything. The raft goes on, with
        /// what is on it, and so do the crew, who sit on it.
        void PutShipAway()
        {
            _crew.PutAway();
            foreach (Transform t in transform)
            {
                if (!t.gameObject.activeSelf || t == _raft.transform || t == _crew.transform || t.GetComponent<CrewFigure>() != null) continue;
                _away.Add(t.gameObject); t.gameObject.SetActive(false);
            }
        }

        void BringShipBack()
        {
            if (_sea != null) { if (AtSea.LegSea.Current == _sea) _sea.End(); _sea = null; }
            foreach (var g in _away) if (g != null) g.SetActive(true);
            _away.Clear();
        }

        void AtSeaTick(float dt)
        {
            _sea.Tick(dt);
            // Nobody and nothing is lost for good out here.
            var p = Links.Player; if (p == null) return;
            var at = p.Transform.position;
            if (float.IsNaN(at.x + at.y + at.z) || at.y < -16f) p.Teleport(_raft.transform.TransformPoint(new Vector3(0f, 0.05f, 0f)), p.Transform.eulerAngles.y);
        }

        // ------------------------------------------------------------------ pausing

        void WatchPause()
        {
            if (Run.Paused == _paused) return;
            _paused = Run.Paused;
            Time.timeScale = _paused ? 0f : 1f;
        }

        void Unpause() { Run.Paused = _paused = false; Time.timeScale = 1f; }

        // ------------------------------------------------------------------ every frame

        void Update()
        {
            if (_built && Net.Duo.Called()) Join();
            WatchPause();
            // One slow frame must not eat a second of someone's minute.
            float dt = Run.Paused ? 0f : Mathf.Min(Time.deltaTime, 0.1f);
            if (dt <= 0f || !_built) return;
            _in += dt;
            if (Net.Duo.SailCalled && !_gone && AtSea.OpenSea.Enabled && Run.State != RunState.Sea && Run.State != RunState.Title) { Along(); return; }
            if (Net.Duo.HaulCalled && !_gone && Run.State != RunState.Sea && Run.State != RunState.Haul && Run.State != RunState.Title)
            {
                // The host has stopped counting, whatever this captain was still up to.
                if (_ending == Ending.None) _ending = Ending.Drowned;
                ShowHaul();
                return;
            }

            switch (Run.State)
            {
                case RunState.Title:
                    _motion = TitleTime(_in);
                    Move(dt);
                    break;

                case RunState.Prelude when Practice.Active:
                    _motion = TitleTime(_in);
                    Move(dt);
                    KeepSafe(dt);
                    if (Practice.Tick(dt)) Struck();
                    break;

                case RunState.Prelude:
                    Run.Elapsed = Net.Duo.Guest ? Net.Duo.Clock : Run.Elapsed + dt;
                    // Slides from the title's idle rocking into the real clock without a jolt.
                    _blend = Mathf.Min(1f, _blend + dt / 1.4f);
                    _motion = Mathf.Lerp(_blendFrom, Run.Elapsed, Mathf.SmoothStep(0f, 1f, _blend));
                    Move(dt);
                    if (Run.Elapsed < 0f) break;
                    if (Links.Player != null) Links.Player.ControlEnabled(true);
                    Enter(RunState.Scramble);
                    break;

                case RunState.Scramble when Trying.Afloat:
                    Clock(dt);
                    StraightToSea();
                    break;

                case RunState.Scramble:
                    Clock(dt);
                    KeepSafe(dt);
                    if (Run.Elapsed >= RunClock.Length) Zero();
                    else if (Drowning(dt)) Finish(Ending.Drowned);
                    else if (Settled(dt)) Finish(Ending.Aboard);
                    break;

                case RunState.Leap:
                    Clock(dt);
                    Swim(dt);
                    break;

                case RunState.Aboard:
                    Clock(dt);
                    // Wait for anyone on their way: leaving them in mid air would be a poor joke.
                    if (Net.Duo.On ? Net.Duo.Over(_crew.Coming) : _in > 2.6f && !_crew.Coming || _in > 12f) ShowHaul();
                    break;

                case RunState.Drowned:
                    Clock(dt);
                    if (Net.Duo.On ? Net.Duo.Over(_crew.Coming) : _in > 3.2f) ShowHaul();
                    break;

                case RunState.Haul when _sea != null:
                    AtSeaTick(dt); // everything out there goes on
                    break;

                case RunState.Haul:
                    // The rest still happens to the ship behind them, even if they left early.
                    _motion += dt;
                    Move(dt);
                    _schedule.Advance(_motion, _fire);
                    if (Trying.Afloat && _in > 2f) SetSail(); // only where sailing is this PC's to say
                    break;

                case RunState.Sea:
                    AtSeaTick(dt); if (_sea != null && _sea.Body != null && _sea.Body.Over) Lost();
                    break;
            }
        }

        void Clock(float dt)
        {
            Run.Elapsed = Net.Duo.Guest ? Net.Duo.Clock : Run.Elapsed + dt;
            _motion = Run.Elapsed;
            Move(dt);
            _schedule.Advance(Run.Elapsed, _fire);
        }

        void Move(float dt)
        {
            ShipMotion.Gale = Run.State == RunState.Title ? 1f : 0f; // the storm behind the menu
            ShipMotion.Tick(_motion, _variant.List, _variant.Trim);
            Physics.gravity = ShipMotion.Gravity;
        }

        /// Time swings gently to and fro before the start, so the ship rocks but never begins to sink.
        static float TitleTime(float t) => -8f - 2.2f * Mathf.Cos(t * 0.42f);

        void OnHazard(Hazard h)
        {
            Run.Fire(h);
            switch (h)
            {
                case Hazard.BigRoll: _cargo.LetGo(); _waves.Roll(); break;
                case Hazard.LampsOut: _hold.LampsOut(); break;
                case Hazard.CannonLoose: _cannon.BreakLoose(); break;
                case Hazard.DoorJams: _door.Jam(); break;
                case Hazard.MastWarning: _mast.Warn(); break;
                case Hazard.MastFalls: _mast.Fall(); break;
                case Hazard.LadderBreaks: _hold.BreakStairs(); break;
                case Hazard.RopeFrays: _line.Fray(); break;
            }
        }

        // ------------------------------------------------------------------ how it ends

        bool OnRaft(IPlayer p, float margin)
        {
            var at = p.Transform.position;
            if (!_raft.Contains(at, margin)) return false;
            float y = _raft.Above(at);
            return y > -0.35f && y < 0.5f && !p.InWater;
        }

        /// Aboard once the captain has stood on the raft long enough to mean it.
        bool Settled(float dt)
        {
            var p = Links.Player;
            if (p == null) return false;
            _commit = OnRaft(p, 0.1f) ? _commit + dt : 0f;
            return _commit >= RunRules.CommitSeconds(Run.Remaining, _raft.transform.position.x);
        }

        /// Head under, with a roof on top.
        bool Drowning(float dt)
        {
            var p = Links.Player;
            if (p == null) return false;
            var head = p.Transform.position + Vector3.up * 1.5f;
            bool shut = head.y < -0.1f && ShipMotion.InsideHold(head) || ShipSolids.InCabin(head) || ShipSolids.InGalley(head);
            _breath = shut && ShipSolids.WaterDepth(head) > 0.05f ? _breath + dt : Mathf.Max(0f, _breath - 3f * dt);
            return _breath > RunRules.Breath;
        }

        void Zero()
        {
            var p = Links.Player;
            if (p == null) { Finish(Ending.Drowned); return; }
            if (OnRaft(p, 0.25f)) { Finish(Ending.Aboard); return; }
            var at = p.Transform.position;
            bool hold = at.y < -0.4f && ShipMotion.InsideHold(at), galley = ShipSolids.InGalley(at);
            if (RunRules.TrappedAtZero(hold, galley, ShipSolids.WaterDepth(at))) { Finish(Ending.Drowned); return; }

            _door.Burst();
            _raft.ComeCloser = true;
            Enter(RunState.Leap);
            // Already swimming, or in mid jump off the mast: leave them to it.
            bool aboard = ShipSolids.OverHull(at, 0.2f) && at.y > -0.4f;
            if (p.InWater || !aboard) return;
            _thrown = true;
            p.ControlEnabled(false); // which also makes them let go of the rail; the wave takes them a moment later
        }

        void ThrowClear(IPlayer p)
        {
            var at = p.Transform.position;
            if (ShipSolids.InCabin(at) || ShipSolids.InGalley(at))
            {
                // Out through the door with the water behind them.
                at = new Vector3(0f, 0.1f, ShipSolids.InCabin(at) ? ShipLayout.DeckAft + 0.8f : ShipLayout.DeckFore - 0.8f);
                p.Teleport(at, 270f);
            }
            else if (at.x < RunRules.TossMinX)
            {
                at.x = RunRules.TossMinX;
                at.y = Mathf.Max(at.y, ShipSolids.FloorBelow(at.x, at.z, at.y + 0.7f) + 0.03f);
                p.Teleport(at, 270f);
            }
            var want = RunRules.Toss(at, LandingSpot(at), ShipMotion.WorldUp, out float time);
            p.Stumble(want - p.Velocity, time);
            Links.Shake(0.8f, at);
            Sfx.PlayAt("wave_hit", at, 1f);
        }

        Vector3 LandingSpot(Vector3 from)
        {
            var to = RunRules.TossTarget(from, _raft.transform.position);
            to.y = ShipSolids.SeaHeight(to.x, to.z) - 0.6f;
            return to;
        }

        void Swim(float dt)
        {
            var p = Links.Player;
            if (p == null) { Finish(Ending.Drowned); return; }
            if (_thrown)
            {
                if (!_tossed)
                {
                    if (_in < 0.06f) return;
                    _tossed = true;
                    ThrowClear(p);
                    return;
                }
                bool wet = p.InWater, raft = OnRaft(p, 0.2f);
                if (wet || raft) { _thrown = false; p.ControlEnabled(true); }
                else if (_in > 2.4f)
                {
                    // Caught on something. The sea isn't taking no for an answer.
                    _thrown = false;
                    p.Teleport(LandingSpot(p.Transform.position), 270f);
                    p.ControlEnabled(true);
                }
                if (_thrown) return;
            }
            _swimOut += dt;
            // No waiting to see whether they meant it: the first moment aboard is enough.
            if (OnRaft(p, 0.1f)) { Finish(Ending.Swam); return; }
            if (_swimOut > RunRules.LeapSeconds) Finish(Ending.Drowned);
        }

        void Finish(Ending how)
        {
            _ending = how;
            _timeLeft = how == Ending.Aboard ? Run.Remaining : 0f;
            _raft.ComeCloser = false;
            var p = Links.Player;
            if (p != null) p.ControlEnabled(false);
            if (how == Ending.Drowned)
            {
                Enter(RunState.Drowned);
                Sfx.PlayUi("bell_toll", 1f);
                Net.Duo.Finished(how);
                return;
            }
            _raft.Board("wren", p.Transform);
            Enter(RunState.Aboard);
            Net.Duo.Finished(how);
        }

        void ShowHaul()
        {
            if (AtSea.OpenSea.Enabled) AtSea.LegSea.Prepare();
            var ending = Net.Duo.Shared(_ending);
            _crew.Finish(ending == Ending.Drowned);
            Net.Duo.Close();
            _raft.CastOff = true;
            HaulResult.Settle(ending, _timeLeft, _raft, ItemSpawner.Sunk, ending != _ending);
            Enter(RunState.Haul);
        }

        // ------------------------------------------------------------------ never stuck

        /// Remembers the last good footing, and puts the captain back there if they ever end up inside something.
        void KeepSafe(float dt)
        {
            var p = Links.Player;
            if (p == null) return;
            var at = p.Transform.position;
            bool lost = float.IsNaN(at.x + at.y + at.z) || at.sqrMagnitude > 60f * 60f || at.y < -20f;
            bool inside = !lost && ShipSolids.Inside(at + Vector3.up * 0.7f);
            if (!lost && !inside)
            {
                _stuck = 0f;
                if (!p.InWater && ShipSolids.OverHull(at) && ShipSolids.FloorBelow(at.x, at.z, at.y + 0.2f) > at.y - 0.1f) _safe = at + Vector3.up * 0.05f;
                return;
            }
            _stuck += dt;
            if (!lost && _stuck < 0.5f) return;
            _stuck = 0f;
            p.Teleport(_safe, p.Transform.eulerAngles.y);
        }
    }
}
