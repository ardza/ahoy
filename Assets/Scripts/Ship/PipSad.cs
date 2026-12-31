using UnityEngine;

namespace Ahoy
{
    public enum SadLook : byte { None, Right, Left }

    /// <summary>
    /// Pip while his pillow is stuffed in a leak: he hugs his knees and looks round at it, over whichever shoulder it is, until it is out again.
    /// Every PC works it out from the seat and the leak, which both know; nothing is sent. Seconds as in the clips, tools/art/characters/sad.py.
    /// </summary>
    public struct PipSad
    {
        const float Into = 0.8f, Round = 4f, Out = 0.8f;
        /// He looks ahead: the only part of the round that he can leave. After this, or before that.
        const float Ahead = 3.2f, StillAhead = 14f / 30f;
        SadLook now; byte part; float t;

        /// Over which shoulder, from a seat with the face to starboard. None where the leak is beside him or before him: neither clip looks there.
        public static SadLook Over(Vector3 seat, Vector2 leak)
        {
            float back = seat.x - leak.x, right = seat.z - leak.y, a = Mathf.Atan2(right, back) * Mathf.Rad2Deg;
            return a < -75f || a > 60f ? SadLook.None : a < -26f ? SadLook.Left : SadLook.Right;
        }

        /// False: he sits there as always. round: how far through that clip, 0 .. 1.
        public bool Step(SadLook want, float dt, out CrewAct act, out float round)
        {
            t += dt;
            if (part == 1 && t >= Into) { part = 2; t -= Into; }
            if (part == 2) { t = Mathf.Repeat(t, Round); if (want != now && (t >= Ahead || t <= StillAhead)) { part = 3; t = 0f; } }
            if (part == 3 && t >= Out) part = 0;
            if (part == 0) { act = CrewAct.Sit; round = 0f; if (want == SadLook.None) return false; now = want; part = 1; t = 0f; }
            bool left = now == SadLook.Left; act = part == 1 ? left ? CrewAct.SadLeftStart : CrewAct.SadStart : part == 2 ? left ? CrewAct.SadLeft : CrewAct.Sad : left ? CrewAct.SadLeftEnd : CrewAct.SadEnd;
            round = Mathf.Min(t / (part == 1 ? Into : part == 2 ? Round : Out), 0.999f); return true;
        }
    }
}
