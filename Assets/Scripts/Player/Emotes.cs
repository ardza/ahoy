using UnityEngine;
using Ahoy.Net;

namespace Ahoy
{
    /// <summary>
    /// Emotes, as the rest of the game sees them. Which there are, which is on and what ends it: Logic/EmoteRules. The wheel's looks:
    /// UI/EmoteWheel. No emote can get in the way: they only play on a captain who is standing about.
    /// </summary>
    public static class Emotes
    {
        /// Set AtStart to false to take emotes out of the game: no button, no wheel, nothing said or shown.
        const bool AtStart = false;
        public static bool Enabled = AtStart;
        /// By number: the captain's model lacks the clip, so it is left off the wheel.
        public static readonly bool[] Missing = new bool[16];
        /// What a tap does again.
        public static EmoteDef Last;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { Enabled = AtStart; Last = null; System.Array.Clear(Missing, 0, Missing.Length); }

        /// Seconds into the clip to show. Dances go by the clock both PCs share, which is all it takes to be in step.
        public static float ClipTime(EmoteDef d, float since) => d.Dance ? (float)(Duo.SharedTime % d.Length) : d.At(since);

        internal static void Clap(Transform who) => Sfx.PlayAt("clap", who.position + Vector3.up * 1.1f + who.forward * 0.35f, 1f);
    }

    public sealed partial class Captain
    {
        internal readonly EmoteMind Emote = new EmoteMind();
        /// Held open: the camera stays put while the mouse or the right stick chooses.
        internal readonly WheelPick EmotePick = new WheelPick();
        internal bool EmoteWheelOpen => _emotePress.Open && EmoteCount > 0;
        /// On the wheel now, clockwise from the top.
        internal readonly EmoteDef[] EmoteRing = new EmoteDef[EmoteTable.All.Length];
        internal int EmoteCount { get; private set; }

        readonly EmotePress _emotePress = new EmotePress();
        EmoteState _emoteState; float _stickRest;

        /// Can it be done as things are? For the wheel to show; hands full are the usual reason why not.
        internal bool CanEmote(EmoteDef d) => _emoteState.Free && _emoteState.Hands(d);

        void EndEmote() { Emote.End(); _emotePress.Cancel(); }

        /// Before anything else is done with the buttons. mayStart: the player steers. busy: another job has the hands.
        void TickEmote(bool mayStart, bool busy, Vector2 stick, float dt)
        {
            if (!Emotes.Enabled) { if (Emote.Now != null) Emote.End(); return; }
            if (Run.MenuOpen || Controls.PauseDown) _emotePress.Cancel();
            bool off = busy || _motor.Swimming || _motor.OnNet || _motor.Hauling || _motor.Stumbling || _motor.Sliding || _motor.Lifted || _motor.AtRail || _motor.Ducking || Carrying || Pulling || Paddling || !_motor.Grounded && _motor.AirTime > 0.1f;
            _emoteState = new EmoteState
            {
                Free = mayStart && !off, Walking = stick.sqrMagnitude > 0.04f,
                Acting = Controls.JumpDown || Controls.GrabDown || Controls.DropDown || Controls.ThrowDown || Controls.BraceHeld,
                Both = _hands.TwoHanded, Right = _hands.Holds(CarrySlot.RightHand), Left = _hands.Holds(CarrySlot.LeftHand),
            };
            Choose(dt);
            Emote.Step(dt, _emoteState);
            if (Emote.Clapped) Emotes.Clap(transform);
        }

        /// The button, and the wheel while it is held.
        void Choose(float dt)
        {
            EmoteCount = 0;
            foreach (var d in EmoteTable.All) if (!Emotes.Missing[d.Number]) EmoteRing[EmoteCount++] = d;
            bool was = _emotePress.Open;
            var did = _emotePress.Tick(Controls.EmoteHeld, dt);
            if (did == EmotePress.Out.Tap && EmoteCount > 0) Emote.Ask(Emotes.Last ?? EmoteRing[0]);
            if (did == EmotePress.Out.LetGo && EmotePick.Chosen >= 0 && EmotePick.Chosen < EmoteCount) Emote.Ask(Emotes.Last = EmoteRing[EmotePick.Chosen]);
            if (_emotePress.Open)
            {
                if (!was) EmotePick.Clear();
                EmotePick.Tick(EmoteCount, Controls.PointMouse, Controls.PointStick);
                _stickRest = 0.5f;
            }
            else _stickRest = Controls.PointStick.sqrMagnitude < 0.09f ? 0f : _stickRest - dt; // still leaning on the stick from choosing: not a wish to look round
            if (_emotePress.Open || _stickRest > 0f) Controls.Look = Vector2.zero;
        }
    }
}
