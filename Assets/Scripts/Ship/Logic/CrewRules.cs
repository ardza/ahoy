using UnityEngine;

namespace Ahoy
{
    /// What someone is doing. Shared by all three of the crew; none of them uses every one.
    public enum CrewPhase : byte
    {
        /// Oda and Doc at their posts. Calling is the same, just after speaking to a captain who came near.
        Working, Calling, Turning,
        /// There is no place left on the raft, and they say so.
        Refusing,
        /// Pip up the mast, and how he comes down.
        Clinging, Waving, Dropping, Caught, Heap, Flung, Winded,
        /// On the way. Waiting is for a shut door or a falling mast; Down is sat on the deck by a barrel.
        Running, Waiting, Down, Swimming, Jumping,
        Seated, Gone,
    }

    /// <summary>Everything there is to see of one of the crew at one moment. Whoever only shows them needs nothing else.</summary>
    public struct CrewState
    {
        public CrewPhase Phase;
        /// Between the feet, ship space.
        public Vector3 At;
        /// Degrees, as in Unity: 0 faces the bow. Speed is over the ground, m/s. Time is seconds in this phase.
        public float Yaw, Speed, Time;
        /// Which of the crew's places on the raft is theirs, or -1.
        public sbyte Seat;
    }

    /// <summary>
    /// Four people fit on the raft, captains included: all three of the crew with one captain, two of them with two. A place goes
    /// to whoever claims it first, from the moment they set off, and is free again if they are lost. Nothing else decides who
    /// may come.
    /// </summary>
    public sealed class CrewPlaces
    {
        public const int People = 4, Most = 3;
        /// Places for the crew this run.
        public int Room { get; private set; } = Most;
        readonly string[] _who = new string[Most];

        public bool Full { get { for (int i = 0; i < Room; i++) if (_who[i] == null) return false; return true; } }
        public int PlaceOf(string id) { for (int i = 0; i < Room; i++) if (_who[i] == id) return i; return -1; }
        /// Could this one come, if asked now?
        public bool Open(string id) => PlaceOf(id) >= 0 || !Full;

        /// Takes a place, or fails and changes nothing. Asking twice gives the same place.
        public bool Claim(string id, out int place)
        {
            place = PlaceOf(id);
            for (int i = 0; i < Room && place < 0; i++) if (_who[i] == null) { _who[i] = id; place = i; }
            return place >= 0;
        }

        /// Has this place, or with -1 none, because it was decided elsewhere.
        public void Put(string id, int place)
        {
            int i = PlaceOf(id);
            if (i == place) return;
            if (i >= 0) _who[i] = null;
            if (place >= 0 && place < Room) _who[place] = id;
        }

        public void Free(string id) { int i = PlaceOf(id); if (i >= 0) _who[i] = null; }
        /// Which of the three isn't on the ship, or -1. Worked out from the run's number, so two PCs agree.
        public static int Away(int attempt, int captains) => captains > 1 ? attempt % Most : -1;

        /// Everyone off, and room for however many the captains leave.
        public void Clear(int captains = 1) { for (int i = 0; i < Most; i++) _who[i] = null; Room = Mathf.Clamp(People - captains, 0, Most); }
    }

    /// What the crew need to know of a captain.
    public struct CaptainView { public Vector3 At, Forward; public bool InWater, FreeArms; }

    /// A barrel or crate adrift on the deck.
    public struct Roller { public Vector2 At, Speed; public float Radius; }

    /// <summary>What is going on around the crew, gathered once a frame. They look at nothing else but the fixed ship and the water.</summary>
    public sealed class CrewWorld
    {
        public const int MostCaptains = 2, MostRollers = 8;
        /// The clock is running, or the captains are in the water after it.
        public bool Playing;
        /// The run is over and the haul is being shown.
        public bool Over;
        /// The mast groans, then falls, then lies across the gangway.
        public bool MastGroans, MastFalling, MastDown, DoorShut;
        /// How far the tip of the fallen mast is raised, degrees.
        public float Lift;
        /// Where Pip's perch has got to, if the mast has moved.
        public Vector3 Perch = ShipLayout.PipPerch;
        public Vector3 Raft = ShipLayout.RaftStart;
        public readonly Vector3[] Seats = new Vector3[CrewPlaces.Most];
        public readonly CaptainView[] Captains = new CaptainView[MostCaptains];
        public int CaptainCount;
        public readonly Roller[] Rollers = new Roller[MostRollers];
        public int RollerCount;

        /// The nearest captain to a spot on the plan, or -1.
        public int Nearest(Vector3 p)
        {
            int best = -1;
            float near = float.PositiveInfinity;
            for (int i = 0; i < CaptainCount; i++)
            {
                float dx = Captains[i].At.x - p.x, dz = Captains[i].At.z - p.z, d = dx * dx + dz * dz;
                if (d < near) { near = d; best = i; }
            }
            return best;
        }

        /// A captain this close and on the same deck, or -1.
        public int Near(Vector3 p, float range)
        {
            for (int i = 0; i < CaptainCount; i++)
            {
                var d = Captains[i].At - p;
                if (Mathf.Abs(d.y) < 1.6f && d.x * d.x + d.z * d.z < range * range) return i;
            }
            return -1;
        }

        /// Metres of open water, or deck, between a spot and the edge of the raft.
        public float Gap(Vector3 p)
        {
            float dx = Mathf.Max(0f, Mathf.Abs(p.x - Raft.x) - ShipLayout.RaftSize.x * 0.5f), dz = Mathf.Max(0f, Mathf.Abs(p.z - Raft.z) - ShipLayout.RaftSize.y * 0.5f);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
    }
}
