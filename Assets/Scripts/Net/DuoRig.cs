using System;
using UnityEngine;
using Ahoy.AtSea;

namespace Ahoy.Net
{
    /// <summary>
    /// Joins a session to the game: every frame it tells the other PC what happened here and makes the things here match what both
    /// have agreed on. Matching is done afresh each frame from the shared state rather than from news of changes, so nothing that is
    /// missed or comes late can leave the two ships different for long. Exists only while there is a session.
    /// </summary>
    [DefaultExecutionOrder(3900)] // when everything has moved, just before the session is ticked
    public sealed class DuoRig : MonoBehaviour
    {
        /// The longest a throw stays in the thrower's care, and the longest wait for a friend's last word after the final swim.
        const float LongestThrow = 6f, LastWord = 4f, WatchAfter = 3f;

        internal Session S;
        internal bool InRun;
        internal FriendCaptain Friend;
        /// The raft as the friend's position was last worked out from it.
        internal RaftFrame RaftThen = RaftFrame.None;
        /// Seconds since the friend left a run, or a large number.
        internal float LeftFor = 999f;

        bool _called;
        Ending _how;
        float _done, _lostFor, _shoveWait;
        int _warps;

        ItemObject[] _items = new ItemObject[0];
        Collider[][] _solid;
        Transform[] _look;
        Vector3[] _lookAt;
        bool[] _remote, _bumped, _shifted, _given = new bool[World.MostThings];
        float[] _air;

        internal bool Watching => _lostFor > WatchAfter && Friend != null && Friend.Shown && S.World.Fates[S.Them] != Fate.Lost;

        // ------------------------------------------------------------------ life

        internal static void Open(Session s)
        {
            var go = new GameObject("Ahoy Duo");
            DontDestroyOnLoad(go);
            var me = Duo.Rig = go.AddComponent<DuoRig>();
            me.S = s;
            s.RunBegan += me.OnRun; s.Changed += me.OnChanged; s.StageChanged += me.OnStage; s.Heard += me.OnHeard; s.FriendLeft += me.OnLeft;
            Together.Closed += me.OnClosed;
        }

        void OnDestroy()
        {
            Together.Closed -= OnClosed;
            if (Duo.Rig == this) Duo.Rig = null;
            if (Friend != null) Destroy(Friend.gameObject);
        }

        void OnClosed(Fault why)
        {
            bool cut = InRun && !S.IsHost;
            InRun = _called = false;
            Together.Closed -= OnClosed;
            if (Duo.Rig == this) Duo.Rig = null;
            if (Friend != null) Destroy(Friend.gameObject);
            Destroy(gameObject);
            if (!cut) return;
            if (why != Fault.Cancelled) Together.Unsaid = why;
            Run.RequestTitle();
        }

        void OnLeft(Fault why) { if (InRun) LeftFor = 0f; }

        /// Put into these hands by the host, rather than taken: they have yet to close on it.
        void OnChanged(int i, Thing before, Thing after) => _given[i] = after.Place == Place.Held && after.Who == S.Me && !S.IsHost && (before.Place != Place.Held || before.Who != S.Me);

        void OnRun()
        {
            _called = S.World.Fates[S.Me] == Fate.Playing;
            if (!_called) BackToMenu();
        }

        void OnStage(Stage s)
        {
            if (s == Stage.Lobby) { _called = false; BackToMenu(); }
            // Someone who came too late for the run and has watched the menu since is taken along.
            else if (s == Stage.Sea && !InRun && S.World.Fates[S.Me] == Fate.Playing) _called = true;
        }

        void BackToMenu()
        {
            if (!InRun || S.IsHost) return;
            InRun = false;
            Run.RequestTitle();
        }

        // ------------------------------------------------------------------ the run

        internal void Gather() { InRun = true; Fresh(); }
        internal bool TakeCall()
        {
            if (!_called) return false;
            _called = false; InRun = true; Fresh();
            return true;
        }

        void Fresh() { _how = Ending.None; _done = _lostFor = _shoveWait = 0f; LeftFor = 999f; _items = new ItemObject[0]; }

        internal void Begin(int variant)
        {
            Fresh(); Count();
            var things = new Thing[S.World.Things.Length];
            for (int i = 0; i < things.Length; i++)
            {
                var it = Item(i);
                things[i] = it == null ? new Thing { Place = Place.Sunk } : Thing.At(it.transform.position, it.transform.rotation, it.Held);
            }
            S.Start((ushort)Run.Attempt, Environment.TickCount, (byte)variant, things);
        }

        /// Takes stock of what the spawner has just made.
        internal void Count()
        {
            int n = S.World.Things.Length;
            _items = new ItemObject[n]; _solid = new Collider[n][]; _look = new Transform[n]; _lookAt = new Vector3[n];
            _remote = new bool[n]; _bumped = new bool[n]; _shifted = new bool[n]; _air = new float[n];
            var live = ItemSpawner.Live;
            for (int k = 0; k < live.Count; k++)
            {
                var it = live[k];
                if (it != null && it.Number >= 0 && it.Number < n) Know(it);
            }
        }

        void Know(ItemObject it)
        {
            int i = it.Number;
            _items[i] = it; _solid[i] = it.GetComponentsInChildren<Collider>(true);
            _look[i] = it.transform.childCount > 0 ? it.transform.GetChild(0) : null;
            if (_look[i] != null) _lookAt[i] = _look[i].localPosition;
            _remote[i] = _bumped[i] = _shifted[i] = false; _air[i] = 0f;
        }

        /// Out at sea things come and go: the ship's own are put away with her, and what is washed up is made anew. The guest makes
        /// whatever the host speaks of and isn't here yet, wherever it may be, and the host moves it.
        void Ashore(float dt)
        {
            var sea = LegSea.Current;
            if (sea == null || Run.State != RunState.Sea) return;
            for (int i = 0; i < _items.Length; i++) if (_items[i] != null && !_items[i].gameObject.activeInHierarchy) _items[i] = null;
            var live = ItemSpawner.Live;
            for (int k = 0; k < live.Count; k++)
            {
                var it = live[k];
                if (it != null && it.Number >= 0 && it.Number < _items.Length && !ReferenceEquals(_items[it.Number], it) && it.gameObject.activeInHierarchy) Know(it);
            }
            if (!S.IsHost) for (int i = 0; i < _items.Length; i++) if (_items[i] == null) Fetch(i, sea.transform);
            Things(dt);
        }

        void Fetch(int i, Transform under)
        {
            var t = S.World.Things[i]; var pos = t.Pos; var rot = t.Rot;
            if (t.Place == Place.Sunk || t.Place == Place.Lashed) return;
            // In somebody's hands or on the raft its own place isn't told.
            if (t.Place == Place.Held && Friend != null && Friend.Shown) { pos = Friend.transform.position + Vector3.up; rot = Friend.transform.rotation; }
            else if ((t.Place == Place.Held || t.Place == Place.Aboard) && Raft.Current != null) { pos = Raft.Current.transform.position; rot = Raft.Current.transform.rotation; }
            var it = ItemSpawner.Bring(i, pos, rot, under);
            if (it == null) return;
            Know(it);
            if (!it.Aboard) Freeze(i); // never left to fall by itself: the ground may not be there yet
        }

        internal ItemObject Item(int i) => i >= 0 && i < _items.Length ? _items[i] : null;

        internal void Finished(Ending how) { _how = how; TellFate(); }

        void TellFate()
        {
            if (_how == Ending.None || !S.World.Underway || S.World.Fates[S.Me] != Fate.Playing) return;
            var at = Links.Player != null ? Links.Player.Transform.position + Vector3.up * 0.5f : Vector3.zero;
            S.Finish(_how == Ending.Aboard ? Fate.Aboard : _how == Ending.Swam ? Fate.Swam : Fate.Lost, at);
        }

        internal bool Over(bool crewComing)
        {
            if (!S.IsHost) return S.World.Stage == Stage.Haul;
            if (!S.World.AllDone) return Run.Elapsed > RunClock.Length + RunRules.LeapSeconds + LastWord;
            // Someone on their way is worth waiting for, if there will be anybody there to meet them.
            return _done > (_how == Ending.Drowned ? 3.2f : 2.6f) && !(crewComing && S.World.AnyoneMade) || _done > 12f;
        }

        internal void CloseRun()
        {
            if (S.IsHost) S.SetStage(Stage.Haul);
            Things(0f);
            // Whoever comes aboard at sea finds a captain there already.
            if ((S.World.AnyoneMade || S.World.Stage == Stage.Sea) && Raft.Current != null) Raft.Current.Board("wren", null);
        }

        internal void ToTitle()
        {
            bool was = InRun;
            InRun = false; LeftFor = 999f;
            if (!S.IsHost || !was) return;
            S.SetStage(Stage.Lobby);
            // The line went for good during the run; there is nothing left to go back to.
            if (S.Phase == SessionPhase.Alone) Together.Leave();
        }

        // ------------------------------------------------------------------ every frame

        void LateUpdate()
        {
            if (S.Phase == SessionPhase.Ended) return;
            // Made while the menu is up, since painting the coat takes a moment.
            if (Friend == null && S.FriendHere) Friend = FriendCaptain.Create();
            LeftFor += Time.unscaledDeltaTime;
            if (!InRun) return;
            float dt = Time.deltaTime;
            Sea(dt);
            var raft = Links.Raft?.Transform;
            if (raft != null) { RaftThen = new RaftFrame { Pos = raft.position, Rot = raft.rotation }; S.SetRaft(raft.position, raft.rotation); }
            if (S.IsHost)
            {
                S.SetClock(Run.Elapsed);
                if (S.World.Underway) S.SetStage(Run.Elapsed < 0f ? Stage.Prelude : Run.Elapsed < RunClock.Length ? Stage.Scramble : Stage.Leap);
            }
            TellCaptain();
            if (S.World.Stage == Stage.Sea) { _lostFor = 0f; Ashore(dt); return; } // the ship and all that was on it is behind them
            TellFate();
            // One captain of the two is enough for the raft to have a captain, and it sits as deep on both PCs.
            if (S.World.AnyoneMade && Raft.Current != null) Raft.Current.Board("wren", null);
            _done = S.World.AllDone ? _done + dt : 0f;
            _lostFor = Run.State == RunState.Drowned ? _lostFor + dt : 0f;
            _shoveWait -= dt;
            Things(dt);
        }

        /// The same waves on both PCs, whenever each of them was started.
        void Sea(float dt)
        {
            if (!Duo.Live) return;
            float want = (float)(S.SharedTime - Time.timeAsDouble), off = want - ShipMotion.SeaLead;
            ShipMotion.SeaLead = Mathf.Abs(off) > 0.25f ? want : Mathf.MoveTowards(ShipMotion.SeaLead, want, 0.05f * dt);
        }

        void TellCaptain()
        {
            var me = Captain.Instance;
            if (me == null) return;
            var s = new CaptainState();
            me.Tell(ref s);
            S.ShowCaptain(s, me.Warps != _warps);
            _warps = me.Warps;
        }

        // ------------------------------------------------------------------ things: making them match

        void Things(float dt)
        {
            for (int i = 0; i < _items.Length; i++) if (_items[i] != null && _items[i].gameObject.activeSelf) Match(i, dt);
            Stowed();
        }

        void Match(int i, float dt)
        {
            var it = _items[i]; var t = S.World.Things[i]; bool mine = t.Who == S.Me; var hands = CaptainHands.Own;
            Shift(i);
            // Not aboard after all, taken off again, or used up there.
            if (it.Aboard && S.World.Stage == Stage.Sea && t.Place != Place.Aboard) { it.GetComponentInParent<Raft>()?.GiveUp(it); it.Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; Freeze(i); }
            // One of the crew has it in their arms, out of these: ShoreRig puts it there.
            if (t.Place == Place.Lashed && S.World.Stage == Stage.Sea && hands != null && hands.Slip(it)) { it.Held = true; it.transform.localScale = Vector3.one; Freeze(i); Solid(i, false); }
            if (it.Aboard || t.Place == Place.Lashed) return;
            if (t.Place == Place.Held && mine)
            {
                if (_given[i] && hands != null && !hands.Has(it)) { _given[i] = false; Thaw(i); it.transform.SetPositionAndRotation(Links.Player.Transform.position + Vector3.up * 0.9f + Links.Player.Transform.forward * 0.5f, Links.Player.Transform.rotation); hands.Receive(it, LegSea.OnRaft); return; }
                // Agreed to be in these hands, but it slipped out of them some other way.
                if (hands == null || !hands.Has(it)) S.PutDown(i, it.transform.position, it.transform.rotation, Vector3.zero);
                return;
            }
            bool slipped = hands != null && hands.Slip(it);
            Lashing.Free(it);
            switch (t.Place)
            {
                case Place.Sunk: it.Held = false; ItemSpawner.Sink(it); return;
                case Place.Aboard: return; // Stowed sees to it
                case Place.Held: // the friend's captain has it, and puts it where their hands are
                    it.Held = true; Freeze(i); Solid(i, false);
                    return;
            }
            it.Held = false;
            if (S.Simulates(i))
            {
                if (_remote[i] || slipped) TakeOver(i, t);
                var body = it.Body;
                S.SetBody(i, new BodyPose { Pos = it.transform.position, Rot = it.transform.rotation, Resting = body.IsSleeping() });
                if (t.Place != Place.Flying) return;
                _air[i] += dt;
                if (_bumped[i] || it.WetSince >= 0f || _air[i] > LongestThrow) S.Land(i, body.position, body.rotation, body.linearVelocity);
                return;
            }
            if (!slipped && !_remote[i] && !S.Told(i))
            {
                // Just let go of. It carries on by itself until the other PC says where it is.
                S.SetBody(i, new BodyPose { Pos = it.transform.position, Rot = it.transform.rotation });
                return;
            }
            Freeze(i); Solid(i, t.Place == Place.Loose);
            it.transform.localScale = Vector3.one;
            if (S.Body(i, out var pose)) it.transform.SetPositionAndRotation(pose.Pos, pose.Rot);
        }

        /// Draws it where the eye expects it while it settles into where it is.
        void Shift(int i)
        {
            var by = S.Slack(i);
            if (_look[i] == null || by == Vector3.zero && !_shifted[i]) return;
            _shifted[i] = by != Vector3.zero;
            _look[i].localPosition = _lookAt[i] + _items[i].transform.InverseTransformVector(by);
        }

        /// The raft takes things in the order both have agreed on, so that they are packed alike.
        void Stowed()
        {
            var raft = Raft.Current; var all = S.World.Things;
            if (raft == null) return;
            for (;;)
            {
                int next = -1;
                for (int i = 0; i < _items.Length; i++)
                    if (all[i].Place == Place.Aboard && _items[i] != null && !_items[i].Aboard && (next < 0 || all[i].Order < all[next].Order)) next = i;
                if (next < 0) break;
                raft.Take(_items[next]);
            }
            raft.Sort(all);
        }

        /// The other PC moves it now.
        void Freeze(int i)
        {
            var b = _items[i].Body;
            _remote[i] = true;
            if (b.isKinematic && b.interpolation == RigidbodyInterpolation.None) return;
            if (!b.isKinematic) { b.linearVelocity = Vector3.zero; b.angularVelocity = Vector3.zero; }
            b.interpolation = RigidbodyInterpolation.None; b.isKinematic = true;
        }

        /// This PC moves it now.
        void Thaw(int i)
        {
            var b = _items[i].Body;
            _remote[i] = false; Solid(i, true);
            _items[i].transform.localScale = Vector3.one;
            b.isKinematic = false; b.interpolation = RigidbodyInterpolation.Interpolate;
        }

        void TakeOver(int i, in Thing t)
        {
            var it = _items[i];
            Thaw(i);
            it.WetSince = -1f; _air[i] = 0f; _bumped[i] = false;
            it.transform.SetPositionAndRotation(t.Pos, t.Rot);
            it.Body.position = t.Pos; it.Body.rotation = t.Rot;
            it.Body.linearVelocity = t.Vel; it.Body.angularVelocity = Vector3.zero;
            it.Body.WakeUp();
        }

        void Solid(int i, bool on) { foreach (var c in _solid[i]) if (c != null && c.enabled != on) c.enabled = on; }

        // ------------------------------------------------------------------ things: what is done to them here

        bool Has(ItemObject it, out int i) { i = it != null ? it.Number : -1; return Item(i) == it && it != null; }

        internal bool Free(ItemObject it)
        {
            if (!Has(it, out int i)) return false;
            var t = S.World.Things[i];
            return S.World.Fates[S.Me] == Fate.Playing && S.World.InPlay && (S.World.Takeable(t) || t.Place == Place.Flying && t.Who == S.Me);
        }

        internal bool Claim(ItemObject it)
        {
            if (!Free(it)) return false;
            int i = it.Number;
            if (S.World.Things[i].Place == Place.Flying) S.Land(i, it.Body.position, it.Body.rotation, it.Body.linearVelocity);
            if (!S.Claim(i)) return false;
            Thaw(i);
            return true;
        }

        internal void Out(ItemObject it, bool thrown)
        {
            if (!Has(it, out int i)) return;
            _air[i] = 0f; _bumped[i] = false; _remote[i] = false;
            var v = it.Body.isKinematic ? Vector3.zero : it.Body.linearVelocity; var t = it.transform;
            if (thrown) S.Throw(i, t.position, t.rotation, v); else S.PutDown(i, t.position, t.rotation, v);
        }

        internal bool Catches(ItemObject it)
        {
            if (!Has(it, out int i)) return false;
            var t = S.World.Things[i];
            return t.Place == Place.Flying ? t.Who == S.Me && S.Stow(i) : S.IsHost && t.Place == Place.Loose && S.Catch(i);
        }

        internal bool Sinks(ItemObject it)
        {
            if (S.World.Stage == Stage.Sea) return false; // nothing is lost for good out there
            if (!S.World.Underway || !Has(it, out int i)) return true;
            var t = S.World.Things[i];
            return t.Place == Place.Flying ? t.Who == S.Me && S.Sink(i) : S.IsHost && t.Place == Place.Loose && S.LoseToSea(i);
        }

        internal bool Carried(Rigidbody b) => b != null && b.isKinematic && b.TryGetComponent<ItemObject>(out var it) && Has(it, out int i) && _remote[i];

        internal void Bumped(ItemObject it, Collision c)
        {
            var raft = Links.Raft?.Transform;
            if (Has(it, out int i) && (raft == null || !c.transform.IsChildOf(raft))) _bumped[i] = true;
        }

        internal void Shove(Rigidbody b, Vector3 push)
        {
            if (_shoveWait > 0f || !Carried(b)) return;
            _shoveWait = 0.08f;
            S.Say(new OneShot { Kind = (byte)Duo.Shout.Shove, Arg = (byte)b.GetComponent<ItemObject>().Number, Vel = push });
        }

        // ------------------------------------------------------------------ things that happen once

        internal void Say(Duo.Shout what, int arg) => S.Say(new OneShot { Kind = (byte)what, Arg = (byte)arg, Pos = Links.Player != null ? Links.Player.Transform.position : Vector3.zero });

        void OnHeard(OneShot s)
        {
            if (!InRun) return;
            switch ((Duo.Shout)s.Kind)
            {
                case Duo.Shout.Whistle:
                    Sfx.PlayAt("whistle", s.Pos + Vector3.up * 1.5f, 1f);
                    if (Friend != null) Friend.Whistled = true;
                    break;
                case Duo.Shout.Door: if (DoorRig.Current != null) DoorRig.Current.Burst(true); break;
                case Duo.Shout.Ask: if (S.IsHost && CrewRig.Current != null) CrewRig.Current.Ask(s.Arg, s.Pos); break;
                case Duo.Shout.Bounce: if (S.IsHost && SlidingCargo.Current != null) SlidingCargo.Current.BouncePiece(s.Arg); break;
                case Duo.Shout.Shove:
                {
                    var it = Item(s.Arg);
                    if (!S.IsHost || it == null || it.Held || it.Aboard || it.Body.isKinematic) break;
                    var v = it.Body.linearVelocity; var push = Vector3.ClampMagnitude(new Vector3(s.Vel.x, 0f, s.Vel.z), 3f);
                    if (Vector3.Dot(v, push) < push.sqrMagnitude) it.Body.linearVelocity = new Vector3(push.x, v.y, push.z);
                    break;
                }
            }
        }
    }
}
