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
        const bool AtStart = true;
        public static bool Enabled = AtStart;
        /// Something is coming at whoever stands on the raft, now. While it is, Use always strikes, with anything or with a boot.
        public static System.Func<bool> Threat;
        /// A blow has landed: with what (null: a boot), from where, and which way they face. True if it hit. Once for every blow, on the PC of whoever strikes.
        public static System.Func<ItemObject, Vector3, Vector3, bool> Struck;

        /// Set while there is growth ashore that can be cut: did this blow cut any? With it the cutlass, and nothing else, swings on land even while Enabled is off.
        public static System.Func<Vector3, Vector3, bool> Cuts;
        /// Whether this thing in the hand swings at a press of Use, here where they stand.
        public static bool With(string id, bool onRaft) => Here && StrikeRules.Weapon(id) || id == "cutlass" && !onRaft && Cuts != null && Using.Here;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { Enabled = AtStart; Threat = null; Struck = null; Cuts = null; }
        public static bool Here => Enabled && Using.Here;
    }
}
