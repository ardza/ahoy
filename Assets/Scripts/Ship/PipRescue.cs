using System.Collections.Generic;
using UnityEngine;

namespace Ahoy
{
    /// <summary>
    /// Pip Marrow, up the mast. Stand under him and whistle, or reach up with Grab, and he jumps. Catch him and he's
    /// off to the raft at once; miss and he lands in a heap first. If the mast comes down with him on it he's thrown
    /// on the deck, winded, and needs picking up. He moves by script along a planned route, so he can't be lost.
    /// </summary>
    [DefaultExecutionOrder(-700)]
    public sealed class PipRescue : MonoBehaviour, IInteractable
    {
        public enum Phase { Clinging, Leaping, Caught, Heap, Flung, Winded, Running, Jumping, Seated }

        const float RunSpeed = 5.4f, LeapSeconds = 0.8f, CallRange = 2.6f, CatchRange = 1.25f;
        /// Clear of the hatch, the fallen mast, the cannon and the gangway.
        static readonly Vector3 HeapSpot = new Vector3(-2.35f, 0f, 2.3f), Gangway = new Vector3(-3.55f, 0f, 0.9f);

        public Phase State { get; private set; }
        public bool Aboard => State == Phase.Seated;
        /// On his way without needing anything more from the captain.
        public bool Coming => State == Phase.Leaping || State == Phase.Caught || State == Phase.Heap || State == Phase.Running || State == Phase.Jumping;

        Transform _home;
        PipBody _body;
        CapsuleCollider _reach;  // its own object, so his turning about doesn't swing it round
        readonly List<Vector3> _path = new List<Vector3>();
        int _leg;
        bool _byMast, _barkedWave;
        float _t, _jumpTime, _splash;
        Vector3 _from, _to;
        float _alongMast;

        public string Prompt => State == Phase.Winded ? "Help Pip up" : "Catch Pip";
        public Vector3 PromptPoint => State == Phase.Winded ? transform.position + Vector3.up * 0.9f : new Vector3(ShipLayout.PipCatchSpot.x, 2.35f, ShipLayout.PipCatchSpot.z - 0.65f);
        public float HoldSeconds => 0f;
        public bool CanUse(IPlayer p) => p != null && Playing && (State == Phase.Clinging && Under(p) || State == Phase.Winded);
        public void Use(IPlayer p) { if (CanUse(p)) Answer(p); }

        static bool Playing => Run.State == RunState.Scramble || Run.State == RunState.Leap;
        static bool Under(IPlayer p)
        {
            var d = p.Transform.position - ShipLayout.PipCatchSpot;
            return d.y > -0.6f && d.y < 1.6f && d.x * d.x + d.z * d.z < CallRange * CallRange;
        }

        public void Build(Transform home)
        {
            _home = home;
            transform.SetParent(home, false);
            _body = new PipBody(transform);
            var reach = new GameObject("pip reach");
            reach.transform.SetParent(transform, false);
            _reach = reach.AddComponent<CapsuleCollider>();
            _reach.isTrigger = true;
            ResetPip();
        }

        void OnDestroy() => _body?.Dispose();

        public void ResetPip()
        {
            transform.SetParent(_home, false);
            transform.localScale = Vector3.one;
            State = Phase.Clinging;
            _t = _splash = 0f;
            _leg = 0; _path.Clear();
            _byMast = _barkedWave = false;
            transform.SetPositionAndRotation(ShipLayout.PipPerch, FacingMast);
            Reach(true);
            _body.Snap(PipAct.Cling);
        }

        static Quaternion FacingMast => Quaternion.LookRotation(Flat(ShipLayout.MastBase - ShipLayout.PipPerch));
        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        /// On the mast, the thing to reach for is the deck below him; winded, it's Pip himself.
        void Reach(bool below)
        {
            _reach.enabled = true;
            _reach.radius = below ? 1f : 0.8f;
            _reach.height = below ? 3f : 1.8f;
            PlaceReach();
        }

        void PlaceReach() => _reach.transform.position = State == Phase.Clinging ? ShipLayout.PipCatchSpot + Vector3.up * 1.4f : transform.position + Vector3.up * 0.7f;

        void Answer(IPlayer p)
        {
            if (State == Phase.Winded) { Sfx.PlayAt("grab", transform.position, 0.7f); SetOff(); return; }
            // He jumps for wherever the captain is standing, within reason.
            var d = Flat(p.Transform.position - ShipLayout.PipCatchSpot);
            _to = ShipLayout.PipCatchSpot + Vector3.ClampMagnitude(d, 1.7f);
            _from = transform.position;
            Go(Phase.Leaping);
            _reach.enabled = false;
            Sfx.PlayAt("jump", _from, 0.8f);
            Sfx.Bark("pip", "pip_leap");
        }

        void Go(Phase s) { State = s; _t = 0f; }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f || _body == null) return;
            _t += dt;
            var who = Links.Player;
            // The whistle works without facing him, so nobody has to hunt for the right angle.
            if (who != null && Playing && Controls.WhistleDown)
            {
                if (CanUse(who) && (State == Phase.Clinging || Flat(who.Transform.position - transform.position).magnitude < 3f)) Answer(who);
            }
            switch (State)
            {
                case Phase.Clinging: Cling(who, dt); break;
                case Phase.Leaping: Fall(who, dt); break;
                case Phase.Caught: Held(who, dt); break;
                case Phase.Heap:
                    Ground(dt);
                    _body.Tick(PipAct.Sit, 1f, dt);
                    if (_t > 1.15f) SetOff();
                    break;
                case Phase.Flung: Thrown(dt); break;
                case Phase.Winded:
                    Ground(dt);
                    if (who != null) Face(who.Transform.position - transform.position, 6f, dt);
                    _body.Tick(PipAct.Sit, 1f, dt);
                    break;
                case Phase.Running: Follow(dt); break;
                case Phase.Jumping: Jump(dt); break;
                case Phase.Seated:
                    _body.Tick(Run.State == RunState.Haul || _t < 1.6f ? PipAct.Cheer : PipAct.Sit, 1f, dt);
                    break;
            }
            if (_reach.enabled) PlaceReach();
            // Left aboard. The camera looks away before the end.
            if (Run.State == RunState.Haul && !Aboard && !Coming && ShipSolids.SeaHeight(transform.position.x, transform.position.z) > 1.2f) transform.localScale = Vector3.zero;
        }

        // ------------------------------------------------------------------ up the mast

        void Cling(IPlayer who, float dt)
        {
            var mast = MastRig.Current;
            if (mast != null && mast.State != MastRig.Phase.Standing)
            {
                transform.position = mast.Carried(ShipLayout.PipPerch);
                if (mast.State == MastRig.Phase.Falling || mast.State == MastRig.Phase.Down)
                {
                    _reach.enabled = false;
                    // Lets go halfway down and lands on the deck side.
                    if (mast.State == MastRig.Phase.Down || Vector3.Angle(Vector3.up, transform.position - ShipLayout.MastBase) > 38f)
                    {
                        _from = transform.position; _to = HeapSpot;
                        Go(Phase.Flung);
                        Sfx.PlayAt("jump", _from, 0.9f);
                    }
                }
                _body.Tick(PipAct.Cling, 2f, dt);
                return;
            }
            bool near = who != null && Playing && Flat(who.Transform.position).sqrMagnitude < 49f && who.Transform.position.y > -0.5f;
            var look = near ? Flat(who.Transform.position - transform.position) : Flat(ShipLayout.MastBase - transform.position);
            // Hugs the mast; leans out to wave when help is in sight.
            bool wave = near && (_t % 4.2f) < 2.4f;
            if (wave && !_barkedWave) { _barkedWave = true; Sfx.Bark("pip", "wave"); }
            transform.rotation = Quaternion.Slerp(transform.rotation, wave && look.sqrMagnitude > 0.1f ? Quaternion.LookRotation(look) : FacingMast, 1f - Mathf.Exp(-7f * dt));
            _body.Tick(wave ? PipAct.Wave : PipAct.Cling, 1f, dt);
        }

        void Fall(IPlayer who, float dt)
        {
            float k = Mathf.Clamp01(_t / LeapSeconds);
            // Bends towards the captain a little, so shuffling into place feels rewarded.
            if (who != null && k < 0.75f)
            {
                var want = ShipLayout.PipCatchSpot + Vector3.ClampMagnitude(Flat(who.Transform.position - ShipLayout.PipCatchSpot), 1.9f);
                _to = Vector3.MoveTowards(_to, want, 1.6f * dt);
            }
            var land = _to + Vector3.up * 0.75f;
            var p = Vector3.Lerp(_from, land, k);
            p.y = Mathf.Lerp(_from.y, land.y, k * k) + 0.55f * Mathf.Sin(Mathf.PI * Mathf.Min(1f, k * 1.6f)) * (1f - k);
            transform.position = p;
            Face(_to - _from, 12f, dt);
            _body.Tick(PipAct.Leap, 1f, dt);
            if (k < 1f) return;

            bool caught = who != null && !who.InWater && Flat(who.Transform.position - _to).magnitude < CatchRange && FreeArms(who);
            if (caught)
            {
                Go(Phase.Caught);
                Sfx.PlayAt("grab", p, 1f);
                Controls.Rumble(0.5f, 0.5f, 0.18f);
                Links.Shake(0.15f, p);
                Sfx.Bark("pip", "pip_catch");
                return;
            }
            transform.position = OnDeck(_to);
            Go(Phase.Heap);
            Sfx.PlayAt("land", p, 1f);
            Links.Shake(0.2f, p);
            Debris.Burst(transform.position, 3, 0.15f, new Color(0.7f, 0.55f, 0.36f), Vector3.up * 2f);
        }

        /// Two-handed loads leave nothing to catch him with.
        static bool FreeArms(IPlayer who)
        {
            var held = who.Held;
            for (int i = 0; i < held.Count; i++) if (held[i].Hands == 2) return false;
            return true;
        }

        void Held(IPlayer who, float dt)
        {
            if (who != null)
            {
                var t = who.Transform;
                transform.position = Vector3.Lerp(transform.position, t.position + t.forward * 0.42f + Vector3.up * 0.55f, 1f - Mathf.Exp(-20f * dt));
                Face(-t.forward, 14f, dt);
            }
            _body.Tick(PipAct.Cheer, 1f, dt);
            if (_t < 0.4f) return;
            transform.position = DeckPlan.Nudge(OnDeck(transform.position), 0.34f);
            SetOff();
        }

        void Thrown(float dt)
        {
            float k = Mathf.Clamp01(_t / 0.75f);
            var p = Vector3.Lerp(_from, _to, k);
            p.y = Mathf.Lerp(_from.y, 0f, k * k) + 0.8f * Mathf.Sin(Mathf.PI * k);
            transform.position = p;
            transform.Rotate(0f, 420f * dt, 0f, Space.World);
            _body.Tick(PipAct.Leap, 1f, dt);
            if (k < 1f) return;
            Go(Phase.Winded);
            Reach(false);
            Sfx.PlayAt("land", p, 1f);
            Sfx.Bark("pip", "wave"); // still calling for help, from lower down
        }

        // ------------------------------------------------------------------ to the raft

        static bool MastDown => MastRig.Current != null && MastRig.Current.State == MastRig.Phase.Down;

        void SetOff()
        {
            _reach.enabled = false;
            Go(Phase.Running);
            Plan();
        }

        void Plan()
        {
            _leg = 0;
            _path.Clear();
            _byMast = MastDown;
            if (_byMast)
            {
                // Onto the bank of the mast at the nearest good spot, then along it to the tip.
                FallenMast.Locate(transform.position.x, transform.position.z, MastRig.Current.Lift, out float s, out float side);
                _alongMast = Mathf.Clamp(s, 1f, 3f);
                if (Mathf.Abs(side) < FallenMast.DeckHalf && s > 0f) return;
                var on = FallenMast.PointAt(_alongMast, MastRig.Current.Lift);
                _path.AddRange(DeckPlan.Route(transform.position, on));
            }
            else _path.AddRange(DeckPlan.Route(transform.position, Gangway));
        }

        void Follow(float dt)
        {
            if (!_byMast && MastDown) Plan();
            var p = transform.position;
            float step = RunSpeed * dt;
            Vector3 way;
            if (_leg < _path.Count)
            {
                var to = Flat(_path[_leg] - p);
                if (to.magnitude <= step + 0.05f) { _leg++; way = to; }
                else way = to.normalized;
                var q = p + (to.magnitude <= step ? to : way * step);
                transform.position = OnDeck(q);
            }
            else if (_byMast)
            {
                float last = FallenMast.Length - 0.25f;
                _alongMast = Mathf.Min(last, _alongMast + step);
                var on = FallenMast.PointAt(_alongMast, MastRig.Current.Lift) + Vector3.up * FallenMast.Radius;
                // Eases onto the middle line rather than snapping to it.
                transform.position = Vector3.MoveTowards(p, on, step * 1.8f);
                way = FallenMast.Along;
                if (_alongMast >= last && (transform.position - on).magnitude < 0.4f) { Launch(); return; }
            }
            else { Launch(); return; }
            Face(way, 12f, dt);
            Wade(dt);
            _body.Tick(PipAct.Run, 1f, dt);
            if (_t > 14f) Launch(); // whatever went wrong, he gets there
        }

        void Launch()
        {
            var raft = Links.Raft?.Transform;
            _from = transform.position;
            float far = raft != null ? Flat(raft.TransformPoint(Raft.Seat("pip")) - _from).magnitude : 3f;
            _jumpTime = 0.5f + far * 0.075f;
            Go(Phase.Jumping);
            Sfx.PlayAt("jump", _from, 0.8f);
        }

        void Jump(float dt)
        {
            var raft = Links.Raft?.Transform;
            if (raft == null) return;
            float k = Mathf.Clamp01(_t / _jumpTime);
            var to = raft.TransformPoint(Raft.Seat("pip"));
            transform.position = Vector3.Lerp(_from, to, k) + ShipMotion.WorldUp * ((0.9f + _jumpTime) * 4f * k * (1f - k));
            Face(to - _from, 10f, dt);
            _body.Tick(PipAct.Leap, 1f, dt);
            if (k < 1f) return;
            Links.Raft.Board("pip", transform);
            transform.localPosition = Raft.Seat("pip");
            transform.localRotation = Quaternion.Euler(0f, 90f, 0f); // watching the ship go
            transform.localScale = Vector3.one;
            Go(Phase.Seated);
            Sfx.PlayAt("land_raft", to, 1f);
            Sfx.Bark("pip", "rescued");
        }

        // ------------------------------------------------------------------ footing

        /// The highest thing underfoot; where the sea is over the deck he wades and then bobs, since he can't swim.
        static Vector3 OnDeck(Vector3 p)
        {
            float y = 0f;
            if (MastRig.Current != null) y = Mathf.Max(y, MastRig.Current.TopAt(p.x, p.z));
            y = Mathf.Max(y, ShipSolids.SeaHeight(p.x, p.z) - 0.75f);
            return new Vector3(p.x, y, p.z);
        }

        void Ground(float dt)
        {
            var want = OnDeck(transform.position);
            transform.position = Vector3.Lerp(transform.position, want, 1f - Mathf.Exp(-10f * dt));
        }

        void Wade(float dt)
        {
            _splash -= dt;
            if (_splash > 0f) return;
            _splash = 0.27f;
            Sfx.PlayAt(ShipMotion.SeaDepth(transform.position) > 0.03f ? "step_wet" : "step_wood", transform.position, 0.35f);
        }

        void Face(Vector3 way, float rate, float dt)
        {
            way = Flat(way);
            if (way.sqrMagnitude < 0.01f) return;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(way), 1f - Mathf.Exp(-rate * dt));
        }
    }
}
