using System;
using UnityEngine;

namespace Ahoy
{
    public enum RunState { Title, Prelude, Scramble, Leap, Aboard, Drowned, Haul,
        /// After the haul: on the raft, in open water. The ship is put away.
        Sea }

    /// Times on the 60 second clock (seconds elapsed).
    public static class RunClock
    {
        public const float Length = 60f;
        public const float HoldFloods = 5f;
        public const float LampsOut = 20f;
        public const float CannonLoose = 28f;
        public const float DoorJams = 35f;
        public const float MastFalls = 42f;
        public const float LadderBreaks = 45f;
        public const float RopeFrays = 52f;
        public static readonly float[] BigRolls = { 12f, 26f, 39f, 51f };
    }

    public enum Hazard { HoldFloods, BigRoll, LampsOut, CannonLoose, DoorJams, MastWarning, MastFalls, LadderBreaks, RopeFrays, GoesUnder }

    /// <summary>Shared state of the current run. RunDirector writes it; everyone may read it and subscribe.</summary>
    public static class Run
    {
        public static RunState State { get; private set; } = RunState.Title;
        /// Seconds since the countdown started. Negative in the prelude.
        public static float Elapsed;
        public static float Remaining => Mathf.Clamp(RunClock.Length - Elapsed, 0f, RunClock.Length);
        public static int Attempt;
        public static bool Paused;
        /// The menu is up but the ship goes on sinking behind it. Only when playing together.
        public static bool MenuOpen;

        public static event Action<RunState> StateChanged;
        public static event Action<Hazard> HazardFired;
        /// Raised just before the scene resets for another go. Drop references here.
        public static event Action Restarting;

        /// Set by RunDirector. UI and input call these.
        public static Action RequestStart = () => { };
        public static Action RequestRestart = () => { };
        public static Action RequestTitle = () => { };
        /// From the haul screen out to sea. Does nothing unless CanSail.
        public static Action RequestSail = () => { };
        /// Whether there is any setting sail from here: the raft has someone on it, and it's this PC's to say.
        public static Func<bool> CanSail = () => false;

        public static void SetState(RunState s) { if (s == State) return; State = s; StateChanged?.Invoke(s); }
        public static void Fire(Hazard h) => HazardFired?.Invoke(h);
        public static void RaiseRestarting() => Restarting?.Invoke();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            State = RunState.Title; Elapsed = -99f; Attempt = 0; Paused = MenuOpen = false;
            StateChanged = null; HazardFired = null; Restarting = null;
            RequestStart = RequestRestart = RequestTitle = RequestSail = () => { }; CanSail = () => false;
        }
    }
}
