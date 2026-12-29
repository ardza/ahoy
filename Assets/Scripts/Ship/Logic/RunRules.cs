using System;
using UnityEngine;

namespace Ahoy
{
    /// How a ship goes down. The first playable uses the first; the others are ready to be tuned and switched on.
    public sealed class SinkVariant
    {
        public readonly string Name;
        /// +1 rolls to starboard, -1 to port. +1 bow first, -1 stern first. See ShipMotion.Tick.
        public readonly float List, Trim;
        public readonly bool Ready;

        public SinkVariant(string name, float list, float trim, bool ready) { Name = name; List = list; Trim = trim; Ready = ready; }

        /// To port and bow first: cargo slides towards the raft, big rolls lift the raft level with the gangway,
        /// the galley floods early and the quarterdeck is the last dry place.
        public static readonly SinkVariant[] All =
        {
            new SinkVariant("Port list, bow first", -1f, 1f, true),
            new SinkVariant("Port list, stern first", -1f, -1f, false),
            new SinkVariant("Starboard list, bow first", 1f, 1f, false),
            new SinkVariant("Starboard list, stern first", 1f, -1f, false),
        };

        public static SinkVariant Pick(System.Random rng)
        {
            int n = 0;
            foreach (var v in All) if (v.Ready) n++;
            int k = rng.Next(n);
            foreach (var v in All) if (v.Ready && k-- == 0) return v;
            return All[0];
        }
    }

    /// <summary>The clock's appointments. Each is handed out once, in order, however long a frame takes.</summary>
    public sealed class HazardSchedule
    {
        public const float MastWarningLead = 2f;

        public struct Entry { public float Time; public Hazard What; }

        public static readonly Entry[] Table = Make();
        int _next;

        static Entry[] Make()
        {
            int n = 0;
            var t = new Entry[9 + RunClock.BigRolls.Length];
            void Add(float at, Hazard h) => t[n++] = new Entry { Time = at, What = h };
            Add(RunClock.HoldFloods, Hazard.HoldFloods);
            Add(RunClock.LampsOut, Hazard.LampsOut);
            Add(RunClock.CannonLoose, Hazard.CannonLoose);
            Add(RunClock.DoorJams, Hazard.DoorJams);
            Add(RunClock.MastFalls - MastWarningLead, Hazard.MastWarning);
            Add(RunClock.MastFalls, Hazard.MastFalls);
            Add(RunClock.LadderBreaks, Hazard.LadderBreaks);
            Add(RunClock.RopeFrays, Hazard.RopeFrays);
            Add(RunClock.Length, Hazard.GoesUnder);
            foreach (var r in RunClock.BigRolls) Add(r, Hazard.BigRoll);
            Array.Sort(t, (a, b) => a.Time != b.Time ? a.Time.CompareTo(b.Time) : a.What.CompareTo(b.What));
            return t;
        }

        public void Reset() => _next = 0;

        public void Advance(float now, Action<Hazard> fire)
        {
            while (_next < Table.Length && Table[_next].Time <= now) fire(Table[_next++].What);
        }
    }

    public enum Ending { None, Aboard, Swam, Drowned }

    public static class RunRules
    {
        /// The breath before the clock. The first run ever has the practice instead, then the hit.
        public const float Prelude = 2f, AfterHit = 2.2f;
        public const float LeapSeconds = 10f;
        /// Head under with no way to breathe for this long and it's over.
        public const float Breath = 8f;
        /// Standing on the raft this long means you've gone. Early on, while the boarding net can still be
        /// reached, there is time to climb back up after a slip.
        public static float CommitSeconds(float remaining, float raftX) => remaining > 15f && raftX > -8.6f ? 3.5f : 0.9f;

        /// Which bodies the sea keeps at zero: anyone in the hold, or in the galley when the water is over its door.
        public static bool TrappedAtZero(bool inHold, bool inGalley, float depth) => inHold || inGalley && depth > 0.9f;

        /// How high above the start the sea throws someone: over a rail with room to spare.
        const float TossHeight = 3.5f;
        /// Too near the rail and they'd fly into it instead of over it.
        public const float TossMinX = -2.8f;

        /// Take-off speed that carries someone from the deck to a spot in the water, allowing for the way a leaning
        /// ship's gravity pulls sideways and for the player falling a little faster than they rise (see CaptainMotor).
        public static Vector3 Toss(Vector3 from, Vector3 to, Vector3 up, out float seconds)
        {
            const float G = ShipMotion.GravityStrength;
            float g = G * Mathf.Max(0.5f, up.y), top = Mathf.Max(from.y, to.y) + TossHeight;
            float vy = Mathf.Sqrt(2f * g * (top - from.y));
            seconds = vy / g + Mathf.Sqrt(2f * (top - to.y) / (g * 1.25f));
            var drift = new Vector3(-up.x, 0f, -up.z) * (G * 0.4f);
            var flat = to - from; flat.y = 0f;
            return (flat - drift * (0.5f * seconds * seconds)) / seconds + Vector3.up * vy;
        }

        /// Where they come down: between ship and raft, level with where they were, a short swim from safety.
        public static Vector3 TossTarget(Vector3 from, Vector3 raft) =>
            new Vector3(Mathf.Min(raft.x + 5.4f, -ShipLayout.DeckHalfWidth - 1.6f), 0f, Mathf.MoveTowards(from.z, Mathf.Clamp(raft.z, -3f, 5f), 3f));

        /// How far across the deck a big roll's wave reaches, as the largest x it hits. Each is worse than the last.
        public static float WaveReach(int roll) => roll <= 0 ? -1.6f : roll == 1 ? -0.4f : roll == 2 ? 1.6f : 4f;

        /// Points for the haul: one for each thing and each person saved, as the haul screen counts them. Only counts if the captain made it.
        public static int Score(int items, int rescued, bool survived) => survived ? items + rescued : 0;
    }
}
