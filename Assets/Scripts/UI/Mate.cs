using Ahoy.Net;
using UnityEngine;

namespace Ahoy.UI
{
    /// <summary>What to call the other player: their name if they gave one, and words that fit the same place if they didn't.</summary>
    static class Mate
    {
        /// So that a line opened without the menu knows it too.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        static void Introduce() => Together.MyName = GameSettings.PlayerName;

        static bool Named => Together.FriendName.Length > 0;

        /// To begin a sentence with.
        public static string First => Named ? Together.FriendName : "Your friend";
        /// Further on in one.
        public static string Then => Named ? Together.FriendName : "your friend";
        /// On a label by itself.
        public static string Label => Named ? Together.FriendName : "Friend";
    }
}
