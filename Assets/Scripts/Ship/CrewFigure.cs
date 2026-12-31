using UnityEngine;

namespace Ahoy
{
    /// <summary>
    /// One of the crew to look at and listen to. It shows whatever CrewState it is given and decides nothing: every sound, line
    /// and pose comes from the state, so it works just as well when the deciding is done elsewhere.
    /// </summary>
    public abstract class CrewFigure : MonoBehaviour
    {
        public abstract CrewMind Mind { get; }
        protected CrewBody Body { get; private set; }
        protected CrewPhase Phase { get; private set; }
        Transform _home;
        float _splash, _pace;

        protected void Embody(Transform home, CrewLook look, CrewAct first)
        {
            _home = home;
            transform.SetParent(home, false);
            Body = new CrewBody(transform, look, first);
        }

        void OnDestroy() => Body?.Dispose();

        /// Asked to come by a captain standing here.
        internal abstract void Asked(Vector3 captain);

        /// Back to the start of a run, with nothing said or heard about it.
        public virtual void Restart()
        {
            Mind.Restart(); Misses = null; _sad = default;
            transform.SetParent(_home, false);
            transform.localScale = Mind.Away ? Vector3.zero : Vector3.one;
            Phase = Mind.Now.Phase;
            _splash = _pace = 0f;
            transform.SetPositionAndRotation(Mind.Now.At, Quaternion.Euler(0f, Mind.Now.Yaw, 0f));
        }

        /// quiet: put them there without a sound or a word, for when nobody saw it happen.
        public void Show(in CrewState s, float dt, bool quiet = false)
        {
            if (s.Phase != Phase)
            {
                var from = Phase;
                Phase = s.Phase;
                if (!quiet) { Moved(from, s); Changed(from, s); }
            }
            var raft = Links.Raft?.Transform;
            if (s.Phase == CrewPhase.Seated && raft != null)
            {
                if (transform.parent != raft) transform.SetParent(raft, true);
                transform.localPosition = RaftRules.CrewSeat(s.Seat);
                transform.localRotation = Quaternion.Euler(0f, 90f, 0f); // watching the ship go
                if (_feels > 0f && Body.Has(_mood)) { _feels -= dt; transform.localScale = Vector3.one; Body.Tick(_mood, 1f, dt); return; }
                if (Dancing.On) { transform.localScale = Vector3.one; Dance(transform.localPosition, dt); return; }
                if (Body.Has(CrewAct.Sad) && _sad.Step(ShipMotion.AtSea && Misses is Vector2 leak ? PipSad.Over(RaftRules.CrewSeat(s.Seat), leak) : SadLook.None, dt, out var act, out float round)) { transform.localScale = Vector3.one; Body.At(act, round, 1f, dt); return; }
            }
            else transform.SetPositionAndRotation(s.At, Quaternion.Euler(0f, s.Yaw, 0f));
            transform.localScale = s.Phase == CrewPhase.Gone ? Vector3.zero : Vector3.one;
            if (s.Phase != CrewPhase.Gone) Act(s, dt);
        }

        /// Where on the raft something of theirs is that they miss: a pillow in a leak.
        internal Vector2? Misses; PipSad _sad;
        CrewAct _mood; float _feels;
        internal void Feels(CrewAct act, float seconds) { _mood = act; _feels = seconds; }

        /// Set each frame while they dance. See CrewDance.
        internal DanceStep Dancing;
        internal bool CanDance(CrewAct act) => Body.Has(act);

        /// Up, a step or two to where there is room while turning round to be seen, and into it.
        void Dance(Vector3 seat, float dt)
        {
            float k = Mathf.Clamp01(Dancing.Since / DanceRules.Steps), ease = k * k * (3f - 2f * k), far = new Vector2(Dancing.At.x - seat.x, Dancing.At.y - seat.z).magnitude;
            transform.localPosition = new Vector3(Mathf.Lerp(seat.x, Dancing.At.x, ease), seat.y, Mathf.Lerp(seat.z, Dancing.At.y, ease));
            transform.localRotation = Quaternion.Euler(0f, 90f + 180f * ease, 0f);
            if (k < 1f && far > 0.1f) Body.Stride(CrewAct.Run, Mathf.Max(1.6f, far / DanceRules.Steps), dt); else Body.At(Dancing.Act, Dancing.Round, Dancing.Share, dt);
        }

        CrewGrip _grip;

        float _took; // since the first thing came into their arms

        /// Off the raft and on the island: worked out elsewhere, and shown as it is.
        internal void ShowAshore(in CrewAshore s, float dt)
        {
            if (transform.parent != _home) transform.SetParent(_home, true); _sad = default;
            transform.SetPositionAndRotation(s.At, Quaternion.Euler(0f, s.Yaw, 0f)); transform.localScale = Vector3.one;
            if (_grip == null) _grip = gameObject.AddComponent<CrewGrip>();
            if (s.Arms) _grip.Cradle(s.Left, s.Right); else _grip.Hold(s.Load); float speed = Mathf.Abs(s.Speed); _took = s.Arms ? _took + dt : 0f;
            switch (s.Phase)
            {
                case AtSea.AshorePhase.Hopping: case AtSea.AshorePhase.Boarding: Body.Tick(CrewAct.Leap, 1f, dt); return;
                case AtSea.AshorePhase.Mending: Body.Tick(CrewAct.Sit, 1f, dt); return; // sits by her and tries the lashings
                case AtSea.AshorePhase.GivingUp when speed < 0.25f: Body.Tick(CrewAct.GiveUp, 1f, dt); return; // a shrug, and hands on hips until something changes
                case AtSea.AshorePhase.Swimming when s.Wet: Body.Stride(CrewAct.Swim, speed, dt); return;
                case AtSea.AshorePhase.Carrying when speed > 0.25f: Body.Stride(CrewAct.Haul, -s.Speed, dt); break;
                default: if (speed > 0.25f) Body.Stride(s.Arms ? CrewAct.Carry : CrewAct.Run, speed, dt); else if (s.Arms && Body.Has(CrewAct.Take)) Body.Tick(CrewAct.Take, _took < 0.5f ? 1f : 60f, dt); /* its end is standing with full arms */ else Body.Tick(CrewAct.Turn, 60f, dt); break; // the end of the turn is standing
            }
            _splash -= dt * speed; if (_splash > 0f || speed < 0.5f) return;
            _splash = 1.4f; bool wet = s.At.y < 0.05f, rock = !wet && ShipProbe.OnRock(s.At); Sfx.PlayAt(rock ? "step_rock" : "step_wet", s.At, wet || rock ? 0.25f : 0.12f); // sand sounds as it does under the captains
        }

        /// Back in the seat, with empty hands.
        internal void LeaveShore() { if (_grip != null) _grip.Hold(null); }

        /// The sounds everybody makes.
        void Moved(CrewPhase from, in CrewState s)
        {
            switch (s.Phase)
            {
                case CrewPhase.Jumping: Sfx.PlayAt("jump", s.At, 0.8f); break;
                case CrewPhase.Swimming: if (from == CrewPhase.Jumping) Sfx.PlayAt("splash_big", s.At, 0.8f); break;
                case CrewPhase.Down: Sfx.PlayAt("land", s.At, 0.9f); break;
                case CrewPhase.Seated: Sfx.PlayAt("land_raft", s.At, 1f); Sfx.Bark(Mind.Id, "rescued"); break;
                case CrewPhase.Refusing: Sfx.Bark(Mind.Id, "full"); break;
            }
        }

        protected abstract void Changed(CrewPhase from, in CrewState s);

        protected virtual void Act(in CrewState s, float dt)
        {
            switch (s.Phase)
            {
                case CrewPhase.Running:
                    _pace = Mathf.Lerp(_pace, s.Speed, 1f - Mathf.Exp(-18f * dt));
                    Body.Stride(CrewAct.Run, _pace, dt);
                    Step(s, dt);
                    return;
                case CrewPhase.Swimming: Body.Stride(CrewAct.Swim, s.Speed, dt); break;
                case CrewPhase.Turning: case CrewPhase.Waiting: Body.Tick(CrewAct.Turn, 1f, dt); break;
                case CrewPhase.Down: Body.Tick(CrewAct.Down, 1f, dt); break;
                case CrewPhase.Refusing: Body.Tick(CrewAct.Refuse, 1f, dt); break;
                case CrewPhase.Jumping: Body.Tick(CrewAct.Leap, 1f, dt); break;
                case CrewPhase.Seated: Body.Tick((Run.State == RunState.Haul || s.Time < 1.6f && !ShipMotion.AtSea) && !CrewDance.Quiet ? CrewAct.Cheer : CrewAct.Sit, 1f, dt); break;
            }
            _pace = s.Speed;
        }

        void Step(in CrewState s, float dt)
        {
            _splash -= dt;
            if (_splash > 0f || s.Speed < 0.5f) return;
            _splash = StepSeconds;
            Sfx.PlayAt(ShipSolids.WaterDepth(s.At) > 0.03f ? "step_wet" : "step_wood", s.At, 0.35f);
        }

        protected virtual float StepSeconds => 0.27f;
    }
}
