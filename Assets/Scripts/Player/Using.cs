using UnityEngine;

namespace Ahoy
{
    /// <summary>
    /// Taking things off the raft at sea, and using what is in the hand. Which thing does what: Logic/UseRules. The button and the
    /// captain's side of it: CaptainUse. What is left in each thing is the voyage's to say (Sea/VoyageLeg).
    /// </summary>
    public static class Using
    {
        /// Set AtStart to true to have it in the game.
        const bool AtStart = true;
        public static bool Enabled = AtStart;

        /// The button that looks over what is on the raft. The picture of it: UI/CargoFan.
        const bool CargoAtStart = true;
        public static bool Cargo = CargoAtStart;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { Enabled = AtStart; Cargo = CargoAtStart; }

        /// Only out at sea and ashore.
        public static bool Here => Enabled && Run.State == RunState.Sea && AtSea.LegSea.Current != null;
    }
}
