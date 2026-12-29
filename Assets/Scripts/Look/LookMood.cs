using UnityEngine;

namespace Ahoy
{
    /// <summary>
    /// How dark and how colourful the game is, all in one place. Lighting only: no model or texture changes with it.
    /// To make the ship run brighter, lower Dark and raise Sun. To bring colour back, lower Grey and raise Saturation.
    /// All zeros, with Sun and Lamps 1, Saturation 16 and SplitTeal 1, is the bright teal and amber the game first had.
    /// </summary>
    readonly struct LookMood
    {
        /// Teal taken out of sky and sea. 0 all there .. 1 grey. Past a third, neat foam lines give way to wind-torn foam.
        public readonly float Grey;
        /// Light taken out of sky and sea, and so out of the shade. 0 none .. 1 all.
        public readonly float Dark;
        /// The sun's strength beside the old one, and how far its amber goes dirty: 0 clean .. 1 dull.
        public readonly float Sun, SunDirt;
        /// Lamplight on deck beside the old one.
        public readonly float Lamps;
        /// Colour in the final grade (Unity's -100..100), and how much teal it puts in the shadows, 0..1.
        public readonly float Saturation, SplitTeal;

        LookMood(float grey, float dark, float sun, float sunDirt, float lamps, float saturation, float splitTeal)
        { Grey = grey; Dark = dark; Sun = sun; SunDirt = sunDirt; Lamps = lamps; Saturation = saturation; SplitTeal = splitTeal; }

        /// The minute on the ship, and the haul screen after it: about half way to the menu's black storm.
        static readonly LookMood Ship = new LookMood(grey: 0.80f, dark: 0.38f, sun: 0.60f, sunDirt: 0.65f, lamps: 1.35f, saturation: 4f, splitTeal: 0.35f);
        /// On the raft and the islands: the storm has passed and it is daylight, only calmer in colour.
        static readonly LookMood Sea = new LookMood(grey: 0.22f, dark: 0f, sun: 1f, sunDirt: 0.10f, lamps: 1f, saturation: 8f, splitTeal: 0.75f);
        /// The dull colour the sun goes towards, linear.
        public static readonly Color Dirty = new Color(0.86f, 0.70f, 0.50f);

        public static LookMood Now => ShipMotion.AtSea ? Sea : Ship;
    }
}
