using UnityEngine;

namespace Ahoy.AtSea
{
    /// What can be rigged up on the raft. Goes on the wire: four at most.
    public enum RigKind : byte { Catcher, Float, Sail, Lure }

    /// <summary>What stands on the raft now, by the numbers of the two things it is made of. Taken down, it is those two things again.</summary>
    public struct RaftRigs
    {
        public const int Kinds = 4;
        /// The bit of LegState.Made for the stew, which the voyage itself knows is done.
        public const uint StewMade = 1u << 2;
        /// A byte for each kind: the number of its first and of its second part, plus one. 0: none. In the order of Craft.Parts.
        public uint First, Second;

        static int Get(uint v, int i) => (int)(v >> i * 8 & 255) - 1;
        static uint Set(uint v, int i, int to) => v & ~(255u << i * 8) | (uint)(to + 1) << i * 8;
        public int Part(RigKind k, int which) => Get(which == 0 ? First : Second, (int)k);
        internal void Put(RigKind k, int first, int second) { First = Set(First, (int)k, first); Second = Set(Second, (int)k, second); }
        /// It is there. A lure whose bait is gone is still a rope over the stern.
        public bool Has(RigKind k) => Part(k, 0) >= 0 || Part(k, 1) >= 0;
        public bool Baited => Part(RigKind.Lure, 0) >= 0;

        // ---- where they are, seen from the raft

        /// Over the port side, where nobody sits.
        public static Vector3 Float => new Vector3(-0.3f - RaftNow.Deck.x * 0.5f, -0.38f, -0.15f);
        /// The foot of the oar that is the mast: at the bow, in the middle.
        public static Vector3 Mast => new Vector3(-0.1f, 0f, RaftNow.Deck.y * 0.5f - 0.2f);
        /// Where the lure's line is made fast, and how far behind it swims.
        public static Vector3 Cleat => new Vector3(-0.35f, 0.05f, 0.05f - RaftNow.Deck.y * 0.5f); public const float LureFar = 7f;
        public static Vector2 LureAt(Vector2 raft, float heading) => raft - Chart2.Dir(heading) * LureFar;
        /// Where somebody has to stand to undo it.
        public static Vector3 Place(RigKind k) => k == RigKind.Float ? new Vector3(0.1f - RaftNow.Deck.x * 0.5f, 0f, Float.z) : k == RigKind.Sail ? Mast : Cleat;

        // ---- what they do

        /// Metres a second with the wind right behind; nothing across it or against it. / Seconds of rain for a drink. / Seconds the shark leaves her alone, beyond its usual, once it has had the lure.
        public const float SailSpeed = 0.55f, DrinkEvery = 11f, Fed = 150f;
        /// wind: the way it blows. How the sail draws her on, on the chart.
        public static Vector2 Pull(float heading, float wind) => Chart2.Dir(heading) * (SailSpeed * Mathf.Max(0f, Mathf.Cos(Chart2.Turn(heading, wind) * Mathf.Deg2Rad)));
    }

    /// <summary>Short showers out of a clear sky. Worked out from the seed and the voyage's clock, so that it rains on both PCs at once.</summary>
    public static class Showers
    {
        const float Every = 400f, Comes = 9f;
        /// 0 dry .. 1 the middle of a shower.
        public static float At(uint seed, float time)
        {
            seed &= (1u << 30) - 1u; // LegPlan.Proper: the same weather at the second island
            int n = Mathf.FloorToInt(time / Every); float at = time - n * Every; uint h = Hash.Mix(seed, 0x5A1Du + (uint)n);
            float from = 130f + 150f * Hash.Unit(h), long_ = 55f + 30f * Hash.Unit(Hash.Mix(h, 1u));
            return Mathf.Clamp01(Mathf.Min(at - from, from + long_ - at) / Comes);
        }
    }
}
