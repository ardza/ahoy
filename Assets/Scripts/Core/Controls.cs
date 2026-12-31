using UnityEngine;

namespace Ahoy
{
    public enum Act { Move, Look, Jump, Sprint, Grab, Drop, Aim, Throw, Brace, Whistle, Pause, Confirm, Back, Emote, Use, Cargo, Book, Pee }

    /// <summary>What the player is pressing this frame. Player/InputReader fills it from keyboard+mouse or a gamepad.</summary>
    public static class Controls
    {
        public static Vector2 Move;
        /// The same stick, for menus: still there while a menu keeps the captain from moving.
        public static Vector2 MenuMove;
        /// Degrees to turn this frame (already scaled by sensitivity and time).
        public static Vector2 Look;
        public static bool JumpDown, SprintHeld, GrabDown, GrabHeld, DropDown, AimHeld, ThrowDown, BraceHeld, WhistleDown;
        /// Held to choose an emote, and what chooses it: the mouse in pixels moved this frame, the right stick as it stands.
        public static bool EmoteHeld;
        /// Held to look over what is on the raft, and chosen the same way.
        public static bool CargoHeld;
        public static Vector2 PointMouse, PointStick;
        /// Use what is in the hand; held, the spyglass.
        public static bool UseDown, UseHeld;
        /// The notebook: opened, turned over, and shut after the last page.
        public static bool BookDown;
        /// A leak: begun, and broken off.
        public static bool PeeDown, PeeHeld;
        public static bool PauseDown, ConfirmDown, BackDown;
        public static bool UsingGamepad;
        /// Text for a prompt badge, e.g. "E" or "□". Follows whichever device was used last.
        public static System.Func<Act, string> Glyph = a => a.ToString();
        /// low motor, high motor, seconds.
        public static System.Action<float, float, float> Rumble = (l, h, s) => { };
        public static System.Action<Color> Lightbar = c => { };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            Move = MenuMove = Look = PointMouse = PointStick = Vector2.zero; EmoteHeld = CargoHeld = UseDown = UseHeld = BookDown = PeeDown = PeeHeld = false;
            JumpDown = SprintHeld = GrabDown = GrabHeld = DropDown = AimHeld = ThrowDown = BraceHeld = WhistleDown = false;
            PauseDown = ConfirmDown = BackDown = UsingGamepad = false;
            Glyph = a => a.ToString(); Rumble = (l, h, s) => { }; Lightbar = c => { };
        }
    }
}
