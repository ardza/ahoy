using System.Collections.Generic;
using UnityEngine;

namespace Ahoy
{
    /// <summary>Who the captains are, for everything to do with the crew. This PC's own comes first; a friend's second, if there is one and they're still about.</summary>
    public static class Captains
    {
        public static int Count => Links.Player == null ? 0 : Net.Duo.Friend != null ? 2 : 1;
        public static IPlayer At(int i) => i == 0 ? Links.Player : i == 1 ? Net.Duo.Friend : null;
        /// Is this the captain played on this PC? For rumbles and the like.
        public static bool Mine(int i) => i == 0;
        /// This captain whistled this frame.
        public static bool Whistled(int i) => i == 0 ? Controls.WhistleDown && Run.State != RunState.Drowned : i == 1 && Net.Duo.Friend != null && Net.Duo.Friend.Whistled;

        public static CaptainView View(IPlayer p)
        {
            var t = p.Transform;
            return new CaptainView { At = t.position, Forward = t.forward, InWater = p.InWater, FreeArms = FreeArms(p.Held) };
        }

        /// Two-handed loads leave nothing to catch anyone with.
        static bool FreeArms(IReadOnlyList<ItemDef> held)
        {
            for (int i = 0; i < held.Count; i++) if (held[i].Hands == 2) return false;
            return true;
        }
    }
}
