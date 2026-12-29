using UnityEngine;

namespace Ahoy
{
    /// <summary>
    /// The three crew together. Each frame it looks round once for all of them, lets each decide, then has each shown.
    /// Someone who only watches would skip the deciding and hand the figures states from elsewhere.
    /// </summary>
    [DefaultExecutionOrder(-700)]
    public sealed class CrewRig : MonoBehaviour
    {
        public static CrewRig Current { get; private set; }

        public readonly CrewWorld World = new CrewWorld();
        readonly CrewPlaces _places = new CrewPlaces();
        CrewFigure[] _all;
        PipRescue _pip;
        SlidingCargo _cargo;
        DoorRig _door;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        internal static bool Playing => Run.State == RunState.Scramble || Run.State == RunState.Leap;
        /// Both places on the raft are taken.
        public bool Full => _places.Full;
        /// Somebody is on the way to the raft and needs nothing more from a captain.
        public bool Coming { get { foreach (var f in _all) if (f.Mind.Coming) return true; return false; } }

        public void Build(Transform home, SlidingCargo cargo, DoorRig door)
        {
            Current = this;
            _cargo = cargo; _door = door;
            _cargo.Crew = _door.Crew = this;
            _pip = Make<PipRescue>("Pip");
            _pip.Build(this, home, _places);
            var oda = Make<CrewPost>("Oda");
            oda.Build(home, PostMind.Oda(_places), CrewLook.Oda, "Relieve Oda", 1.2f, 0.29f);
            var doc = Make<CrewPost>("Doc");
            doc.Build(home, PostMind.Doc(_places), CrewLook.Doc, "Fetch Doc", 0.9f, 0.3f);
            _all = new CrewFigure[] { _pip, oda, doc };
        }

        T Make<T>(string name) where T : Component
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            return go.AddComponent<T>();
        }

        void OnDestroy() { if (Current == this) Current = null; }

        /// Everyone back where they were, and off the raft. Call before the raft is cleared.
        public void ResetCrew()
        {
            _places.Clear();
            foreach (var f in _all) f.Restart();
        }

        /// The run is over and nobody is watching the ship. Whoever isn't on the raft by now has either just about made it or been left.
        public void Finish(bool madeIt)
        {
            Look();
            foreach (var f in _all)
            {
                if (!f.Mind.Coming) continue;
                if (madeIt && f.Mind.Now.Phase != CrewPhase.Waiting) f.Mind.Arrive(World); else f.Mind.Lose();
                Settle(f, 0f, true);
            }
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f || _all == null) return;
            Look();
            if (Playing)
                for (int i = 0; i < Captains.Count; i++)
                    if (Captains.Whistled(i)) _pip.Whistled(Captains.At(i));
            foreach (var f in _all)
            {
                f.Mind.Tick(World, dt);
                if (f.Mind.Struck >= 0) _cargo.Bounce(f.Mind.Struck);
                if (f.Mind.ForcesDoor) _door.Burst();
                Settle(f, dt);
            }
        }

        static void Settle(CrewFigure f, float dt, bool quiet = false)
        {
            if (f.Mind.Aboard) Links.Raft?.Board(f.Mind.Id, f.transform); // only counts once
            f.Show(f.Mind.Now, dt, quiet);
        }

        /// Everything they might need to know this frame.
        void Look()
        {
            var w = World;
            w.Playing = Playing;
            w.Over = Run.State == RunState.Haul;
            w.CaptainCount = Mathf.Min(CrewWorld.MostCaptains, Captains.Count);
            for (int i = 0; i < w.CaptainCount; i++) w.Captains[i] = Captains.View(Captains.At(i));
            var mast = MastRig.Current;
            w.MastGroans = mast != null && mast.State == MastRig.Phase.Warning;
            w.MastFalling = mast != null && mast.State == MastRig.Phase.Falling;
            w.MastDown = mast != null && mast.State == MastRig.Phase.Down;
            w.Lift = w.MastDown ? mast.Lift : 0f;
            w.Perch = mast != null && mast.State != MastRig.Phase.Standing ? mast.Carried(ShipLayout.PipPerch) : ShipLayout.PipPerch;
            w.DoorShut = _door.Jammed;
            w.RollerCount = _cargo.Look(w.Rollers);
            var raft = Links.Raft?.Transform;
            if (raft == null) return;
            w.Raft = raft.position;
            for (int i = 0; i < CrewPlaces.Room; i++) w.Seats[i] = raft.TransformPoint(RaftRules.CrewSeat(i));
        }

        // ------------------------------------------------------------------ for the things that might run into them

        /// Keeps a captain on the raft from standing in the laps of the crew. Raft space.
        public Vector3 BesideCrew(Vector3 local)
        {
            foreach (var f in _all)
            {
                if (!f.Mind.Aboard) continue;
                var s = RaftRules.CrewSeat(f.Mind.Now.Seat);
                float dx = local.x - s.x, dz = local.z - s.z, d = Mathf.Sqrt(dx * dx + dz * dz), need = RaftRules.SeatHalf * 2f;
                if (d >= need) continue;
                if (d < 1e-3f) { dx = 0f; dz = -s.z; d = Mathf.Abs(s.z); } // dead centre: towards the middle of the raft
                local.x = s.x + dx / d * need; local.z = s.z + dz / d * need;
            }
            return local;
        }

        /// One of them is in the water here.
        public bool Swimmer(Vector3 at)
        {
            foreach (var f in _all) if (f.Mind.Now.Phase == CrewPhase.Swimming && (f.Mind.Now.At - at).sqrMagnitude < 4f) return true;
            return false;
        }

        public int Count => _all != null ? _all.Length : 0;
        /// True, and where, if this one is on their feet.
        public bool Afoot(int i, out Vector3 at) { var m = _all[i].Mind; at = m.Now.At; return m.Afoot; }
    }
}
