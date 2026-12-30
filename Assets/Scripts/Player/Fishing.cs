using UnityEngine;

namespace Ahoy
{
    /// <summary>
    /// Fishing with a pole: docs/fishing.md. The fish, the bite and the fight are in Sea/Leg/LegFishing, the captain's side of it in
    /// CaptainFish, what is seen of it in FishShow, and what both PCs must agree on in Sea/Leg/LegAngling: the pole, the hooks, which fish it is.
    /// </summary>
    public static class Fishing
    {
        /// Set AtStart to true to have it in the game. Needs Using as well.
        const bool AtStart = false;
        public static bool Enabled = AtStart;
        /// Empty hands count as holding a pole: only for trying things out in tests.
        public static bool Bare;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { Enabled = AtStart; Bare = false; }
        public static bool Here => Enabled && Using.Here && AtSea.LegSea.Current.Angling != null;
    }
}
