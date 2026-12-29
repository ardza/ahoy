using UnityEngine;

namespace Ahoy
{
    public enum Act { Move, Look, Jump, Sprint, Grab, Drop, Aim, Throw, Brace, Whistle, Pause, Confirm, Back }

    /// <summary>What the player is pressing this frame. Player/InputReader fills it from keyboard+mouse or a gamepad.</summary>
    public static class Controls
    {
        public static Vector2 Move;
        /// The same stick, for menus: still there while a menu keeps the captain from moving.
        public static Vector2 MenuMove;
        /// Degrees to turn this frame (already scaled by sensitivity and time).
        public static Vector2 Look;
        public static bool JumpDown, SprintHeld, GrabDown, GrabHeld, DropDown, AimHeld, ThrowDown, BraceHeld, WhistleDown;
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
            Move = MenuMove = Look = Vector2.zero;
            JumpDown = SprintHeld = GrabDown = GrabHeld = DropDown = AimHeld = ThrowDown = BraceHeld = WhistleDown = false;
            PauseDown = ConfirmDown = BackDown = UsingGamepad = false;
            Glyph = a => a.ToString(); Rumble = (l, h, s) => { }; Lightbar = c => { };
        }
    }
}
