using UnityEngine;

namespace Ahoy
{
    /// <summary>
    /// Striking with whatever is in the hand. The blow, its time and its picture are the captain's; whether it hits anything is for whoever
    /// is struck to say. Both of these stay empty until somebody fills them: then there is no threat, and every blow is a miss.
    /// </summary>
    public static class Swing
    {
        /// Set AtStart to true to have it in the game. Needs Using as well.
        const bool AtStart = false;
        public static bool Enabled = AtStart;
        /// Something is coming at whoever stands on the raft, now. While it is, Use always strikes, with anything or with a boot.
        public static System.Func<bool> Threat;
        /// A blow has landed: with what (null: a boot), from where, and which way they face. True if it hit. Once for every blow, on the PC of whoever strikes.
        public static System.Func<ItemObject, Vector3, Vector3, bool> Struck;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { Enabled = AtStart; Threat = null; Struck = null; }
        public static bool Here => Enabled && Using.Here;
    }
}
