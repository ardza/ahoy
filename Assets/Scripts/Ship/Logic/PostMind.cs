using UnityEngine;

namespace Ahoy
{
    /// <summary>
    /// Oda at the pump and Doc at his table: they work until a captain sends them, then make their own way to the raft. With
    /// both places taken they say so once, to a captain who comes near, and go on with what they were doing.
    /// </summary>
    public sealed class PostMind : CrewMind
    {
        /// Where each stands to work, and which way they face. Their clips put the hands on the pump's handle, 1.42 m up, and on
        /// the table from exactly here: the numbers are the same in tools/art/characters/crewclips.py.
        public static readonly Vector3 PumpSpot = new Vector3(2.571f, ShipLayout.HoldFloorY, -4.269f), TableSpot = new Vector3(2.5f, 0f, -10.05f);
        const float PumpYaw = 45f, TableYaw = 90f;

        /// Water this far up them is over the chest; a little more and there is nothing to see.
        public const float Chest = 1.2f, Head = 1.75f;
        const float CallRange = 5f, RefuseRange = 3.5f, TurnSeconds = 0.6f, RefuseSeconds = 1.5f;

        readonly Vector3 _post;
        readonly float _yaw, _run, _swim;
        bool _called, _refused;

        PostMind(string id, CrewPlaces places, Vector3 post, float yaw, float run, float swim) : base(id, places) { _post = post; _yaw = yaw; _run = run; _swim = swim; Reset(); }

        public static PostMind Oda(CrewPlaces places) => new PostMind("oda", places, PumpSpot, PumpYaw, 5.2f, 2.6f);
        public static PostMind Doc(CrewPlaces places) => new PostMind("doc", places, TableSpot, TableYaw, 3.3f, 2.1f);

        protected override float RunSpeed => _run;
        protected override float SwimSpeed => _swim;

        public bool AtPost => Now.Phase == CrewPhase.Working || Now.Phase == CrewPhase.Calling || Now.Phase == CrewPhase.Refusing;
        /// Depth of the water round them, or round anyone standing here.
        public float Deep => DeepAt(Now.At);
        public static float DeepAt(Vector3 at) => Surface(at) - at.y;
        public override bool CanCome => AtPost && Deep < Chest && Places.Open(Id);

        public override void Reset() { Begin(CrewPhase.Working, _post, _yaw); _called = _refused = false; }

        /// A captain sends them. False if there is no place left or it is too late; then nothing has changed but what they say.
        public bool Send()
        {
            if (!AtPost || Deep >= Chest) return false;
            if (TakePlace()) { Go(CrewPhase.Turning); return true; }
            _refused = true;
            Go(CrewPhase.Refusing);
            return false;
        }

        protected override void Think(CrewWorld w, float dt)
        {
            if (Travel(w, dt)) return;
            if (Now.Phase == CrewPhase.Turning)
            {
                // Lets go first, then turns.
                if (Now.Time > 0.2f) Face(_post.y < -1f ? new Vector3(-1f, 0f, -0.1f) : new Vector3(-1f, 0f, 0.3f), 9f, dt);
                if (Now.Time >= TurnSeconds) SetOff(w);
                return;
            }

            if (Deep > Head) { Go(CrewPhase.Gone); return; }
            if (Now.Phase == CrewPhase.Refusing)
            {
                if (Now.Time > RefuseSeconds) Go(CrewPhase.Working);
                return;
            }
            if (!w.Playing || Deep >= Chest) return;
            if (!Places.Open(Id)) { if (!_refused && w.Near(Now.At, RefuseRange) >= 0) { _refused = true; Go(CrewPhase.Refusing); } }
            else if (!_called && w.Near(Now.At, CallRange) >= 0) { _called = true; Go(CrewPhase.Calling); }
        }
    }
}
