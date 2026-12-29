using UnityEngine;

namespace Ahoy
{
    public enum PracticeStep { Move, Grab, Throw, Done }

    /// <summary>
    /// The first few seconds of the first run ever: cross the deck, pick a thing up, throw it to the raft. There is
    /// no clock and no way to fail. Whatever goes missing comes back, the coil and the captain alike.
    /// </summary>
    public sealed class PracticePlan
    {
        /// By the gangway, in plain sight of where the captain starts.
        public static readonly Vector3 Spot = new Vector3(-2.7f, 0f, 1.1f);
        /// Where a captain who went over the side is stood back up.
        public static readonly Vector3 BackOnDeck = new Vector3(-1.9f, 0.05f, -0.4f);

        const float Walk = 3.5f, StrayFrom = 4.5f, Beat = 0.9f;
        /// Long enough to see it hit the water and understand why.
        const float WetWait = 1.3f, StrayWait = 4f, OverboardWait = 9f;

        public PracticeStep Step { get; private set; }
        /// The thrown thing is lost or out of the way: put it back at Spot.
        public bool ReturnItem { get; private set; }
        /// The captain has been off the ship too long: put them back.
        public bool ReturnCaptain { get; private set; }
        /// Time for the ship to be hit.
        public bool Over => Step == PracticeStep.Done && _done >= Beat;

        float _walked, _away, _off, _done;
        Vector3 _was;
        bool _fresh = true;

        public void Begin()
        {
            Step = PracticeStep.Move;
            ReturnItem = ReturnCaptain = false;
            _walked = _away = _off = _done = 0f;
            _fresh = true;
        }

        public void Tick(float dt, Vector3 captain, bool onShip, bool holding, bool landed, Vector3 item, bool wet)
        {
            ReturnItem = ReturnCaptain = false;
            float dx = captain.x - _was.x, dz = captain.z - _was.z, step = Mathf.Sqrt(dx * dx + dz * dz);
            if (!_fresh && step < 1f) _walked += step; // a teleport isn't a walk
            _fresh = false;
            _was = captain;

            if (landed) Step = PracticeStep.Done;
            if (Step == PracticeStep.Done) { _done += dt; return; }
            // Whoever already knows how isn't made to wait for the lesson.
            if (holding) Step = PracticeStep.Throw;
            else if (Step == PracticeStep.Throw || Step == PracticeStep.Move && _walked >= Walk) Step = PracticeStep.Grab;

            float ix = item.x - Spot.x, iz = item.z - Spot.z;
            bool stray = item.y < -1f || ix * ix + iz * iz > StrayFrom * StrayFrom;
            _away = holding || !wet && !stray ? 0f : _away + dt;
            if (_away > (wet ? WetWait : StrayWait)) { _away = 0f; ReturnItem = true; }

            _off = onShip ? 0f : _off + dt;
            if (_off > OverboardWait) { _off = 0f; ReturnCaptain = true; }
        }
    }
}
