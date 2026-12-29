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
            Mind.Restart();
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
            }
            else transform.SetPositionAndRotation(s.At, Quaternion.Euler(0f, s.Yaw, 0f));
            transform.localScale = s.Phase == CrewPhase.Gone ? Vector3.zero : Vector3.one;
            if (s.Phase != CrewPhase.Gone) Act(s, dt);
        }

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
                case CrewPhase.Seated: Body.Tick(Run.State == RunState.Haul || s.Time < 1.6f ? CrewAct.Cheer : CrewAct.Sit, 1f, dt); break;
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
