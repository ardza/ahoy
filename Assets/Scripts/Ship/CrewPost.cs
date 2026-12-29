using UnityEngine;

namespace Ahoy
{
    /// <summary>
    /// Oda at the pump or Doc at his table: shows what their PostMind decides, and is what a captain holds Grab on to send
    /// them off.
    /// </summary>
    public sealed class CrewPost : CrewFigure, IInteractable
    {
        PostMind _mind;
        Transform _place;
        CapsuleCollider _reach, _solid;
        string _found, _go, _prompt;
        float _hold, _step;
        bool _oda;

        public override CrewMind Mind => _mind;
        public string Prompt => _prompt;
        /// Chest height, on the open side of them.
        public Vector3 PromptPoint => _mind.Now.At + new Vector3(-0.15f, 1.3f, 0f);
        public float HoldSeconds => _hold;
        public bool CanUse(IPlayer p) => p != null && CrewRig.Playing && _mind.CanCome;
        public void Use(IPlayer p) { if (p != null && CrewRig.Playing) CrewRig.Current.Want(this, p.Transform.position); }
        internal override void Asked(Vector3 captain) => _mind.Send();

        public void Build(Transform home, PostMind mind, CrewLook look, string prompt, float hold, float step)
        {
            _mind = mind; _prompt = prompt; _hold = hold; _step = step;
            _oda = mind.Id == "oda";
            _found = mind.Id + "_found"; _go = mind.Id + "_go";
            Embody(home, look, CrewAct.Work);
            // Something to reach for and something to walk into, on their own objects so turning doesn't swing them.
            _place = new GameObject(mind.Id + " post").transform;
            _place.SetParent(transform, false);
            _reach = _place.gameObject.AddComponent<CapsuleCollider>();
            _reach.isTrigger = true; _reach.radius = 0.55f; _reach.height = 1.8f; _reach.center = Vector3.up * 0.9f;
            _solid = _place.gameObject.AddComponent<CapsuleCollider>();
            _solid.radius = 0.25f; _solid.height = 1.7f; _solid.center = Vector3.up * 0.86f;
        }

        public override void Restart()
        {
            base.Restart();
            Body.Snap(CrewAct.Work);
            Solid();
        }

        void Solid() { _reach.enabled = _mind.CanCome; _solid.enabled = _mind.AtPost; }

        protected override float StepSeconds => _step;

        protected override void Changed(CrewPhase from, in CrewState s)
        {
            if (s.Phase == CrewPhase.Calling) Sfx.Bark(_mind.Id, _found);
            else if (s.Phase == CrewPhase.Turning) { Sfx.PlayAt("grab", s.At + Vector3.up, 0.7f); Sfx.Bark(_mind.Id, _go); }
            Solid();
        }

        protected override void Act(in CrewState s, float dt)
        {
            if (s.Phase == CrewPhase.Working || s.Phase == CrewPhase.Calling)
            {
                // Oda goes faster as the water comes up. Nothing hurries Doc.
                float pace = _oda ? Mathf.Lerp(0.85f, 1.6f, Mathf.InverseLerp(-0.3f, 1f, PostMind.DeepAt(s.At))) : 1f;
                Body.Tick(CrewAct.Work, pace, dt);
                if (_oda && Body.Stroke && Run.State != RunState.Title) Sfx.PlayAt("pump", s.At + new Vector3(0.6f, 1f, 0f), 0.6f);
            }
            else base.Act(s, dt);
            _reach.enabled = _mind.CanCome;
        }
    }
}
