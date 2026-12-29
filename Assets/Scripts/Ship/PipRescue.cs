using UnityEngine;

namespace Ahoy
{
    /// <summary>
    /// Pip Marrow, up the mast. Stand under him and whistle, or reach up with Grab, and he jumps. See PipMind for what he
    /// does and why; this shows it, and is the thing a captain reaches for.
    /// </summary>
    public sealed class PipRescue : CrewFigure, IInteractable
    {
        PipMind _mind;
        CrewRig _rig;
        CapsuleCollider _reach;  // its own object, so his turning about doesn't swing it round
        bool _waved;

        public override CrewMind Mind => _mind;
        public string Prompt => _mind.OnDeck ? "Help Pip up" : "Catch Pip";
        public Vector3 PromptPoint => _mind.OnDeck ? transform.position + Vector3.up * 0.9f : new Vector3(ShipLayout.PipCatchSpot.x, 2.35f, ShipLayout.PipCatchSpot.z - 0.65f);
        public float HoldSeconds => 0f;
        public bool CanUse(IPlayer p) => p != null && CrewRig.Playing && _mind.Hears(p.Transform.position);
        public void Use(IPlayer p) { if (CanUse(p)) _rig.Want(this, p.Transform.position); }
        internal override void Asked(Vector3 captain) => _mind.Ask(_rig.World, captain);

        /// The whistle works without facing him, so nobody has to hunt for the right angle.
        public void Whistled(IPlayer p)
        {
            var d = p.Transform.position - transform.position; d.y = 0f;
            if (_mind.UpMast || d.magnitude < 3f) Use(p);
        }

        public void Build(CrewRig rig, Transform home, CrewPlaces places)
        {
            _rig = rig;
            _mind = new PipMind(places);
            Embody(home, PipBody.Look, CrewAct.Cling);
            var reach = new GameObject("pip reach");
            reach.transform.SetParent(transform, false);
            _reach = reach.AddComponent<CapsuleCollider>();
            _reach.isTrigger = true;
        }

        public override void Restart()
        {
            base.Restart();
            _waved = false;
            Body.Snap(CrewAct.Cling);
            Reach();
        }

        /// On the mast, the thing to reach for is the deck below him; winded, it's Pip himself.
        void Reach()
        {
            var mast = MastRig.Current;
            bool falling = mast != null && (mast.State == MastRig.Phase.Falling || mast.State == MastRig.Phase.Down);
            _reach.enabled = _mind.CanCome && !(falling && _mind.UpMast);
            if (!_reach.enabled) return;
            bool below = !_mind.OnDeck;
            _reach.radius = below ? 1f : 0.8f;
            _reach.height = below ? 3f : 1.8f;
            _reach.transform.position = below ? ShipLayout.PipCatchSpot + Vector3.up * 1.4f : transform.position + Vector3.up * 0.7f;
        }

        /// Was it the captain on this PC who caught him?
        static bool Mine(Vector3 at)
        {
            for (int i = 0; i < Captains.Count; i++) if (Captains.Mine(i) && (Captains.At(i).Transform.position - at).sqrMagnitude < 4f) return true;
            return false;
        }

        protected override void Changed(CrewPhase from, in CrewState s)
        {
            switch (s.Phase)
            {
                case CrewPhase.Waving: if (!_waved) { _waved = true; Sfx.Bark("pip", "wave"); } break;
                case CrewPhase.Dropping: Sfx.PlayAt("jump", s.At, 0.8f); Sfx.Bark("pip", "pip_leap"); break;
                case CrewPhase.Caught:
                    Sfx.PlayAt("grab", s.At, 1f);
                    if (Mine(s.At)) Controls.Rumble(0.5f, 0.5f, 0.18f);
                    Links.Shake(0.15f, s.At);
                    Sfx.Bark("pip", "pip_catch");
                    break;
                case CrewPhase.Heap:
                    Sfx.PlayAt("land", s.At, 1f);
                    Links.Shake(0.2f, s.At);
                    Debris.Burst(s.At, 3, 0.15f, new Color(0.7f, 0.55f, 0.36f), Vector3.up * 2f);
                    break;
                case CrewPhase.Flung: Sfx.PlayAt("jump", s.At, 0.9f); break;
                case CrewPhase.Winded:
                    if (from != CrewPhase.Flung) break;
                    Sfx.PlayAt("land", s.At, 1f);
                    if (!_rig.Full) Sfx.Bark("pip", "wave"); // still calling for help, from lower down
                    break;
                case CrewPhase.Running: if (from == CrewPhase.Winded || from == CrewPhase.Refusing) Sfx.PlayAt("grab", s.At, 0.7f); break;
            }
        }

        protected override void Act(in CrewState s, float dt)
        {
            switch (s.Phase)
            {
                case CrewPhase.Clinging: Body.Tick(CrewAct.Cling, MastRig.Current != null && MastRig.Current.State != MastRig.Phase.Standing ? 2f : 1f, dt); break;
                case CrewPhase.Waving: Body.Tick(CrewAct.Wave, 1f, dt); break;
                case CrewPhase.Refusing: Body.Tick(s.At.y < 2f ? CrewAct.Sit : CrewAct.Wave, 1f, dt); break;
                case CrewPhase.Dropping: case CrewPhase.Flung: Body.Tick(CrewAct.Leap, 1f, dt); break;
                case CrewPhase.Caught: Body.Tick(CrewAct.Cheer, 1f, dt); break;
                case CrewPhase.Heap: case CrewPhase.Winded: Body.Tick(CrewAct.Sit, 1f, dt); break;
                default: base.Act(s, dt); break;
            }
            Reach();
        }
    }
}
