using System.Collections.Generic;
using UnityEngine;

namespace Ahoy
{
    /// <summary>Who the captains are, for everything to do with the crew. One for now, and this is the only place that says so.</summary>
    public static class Captains
    {
        public static int Count => Links.Player != null ? 1 : 0;
        public static IPlayer At(int i) => i == 0 ? Links.Player : null;
        /// Is this the captain played on this PC? For rumbles and the like.
        public static bool Mine(int i) => i == 0;
        /// This captain whistled this frame.
        public static bool Whistled(int i) => i == 0 && Controls.WhistleDown;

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
