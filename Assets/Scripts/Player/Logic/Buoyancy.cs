using UnityEngine;

namespace Ahoy
{
    /// <summary>
    /// Keeps a swimmer's chin above a surface that is itself heaving. It follows the water's own movement,
    /// because a plain spring lags on every wave and pops the swimmer out of the crests.
    /// </summary>
    public struct Buoyancy
    {
        float _depth, _water, _rise;
        bool _started;

        /// depth: how far the feet are under now. rise: current speed along up. Returns the next rise.
        public float Step(float depth, float rise, float floatDepth, float dt)
        {
            if (_started)
            {
                // The surface moved by however much depth changed plus however much we did.
                float seen = Mathf.Clamp((depth - _depth) / dt + _rise, -5f, 5f);
                _water = DeckFooting.Damp(_water, seen, 40f, dt);
            }
            else { _started = true; _water = 0f; }
            _depth = depth;
            float low = Mathf.Clamp(depth - floatDepth, -1f, 1f);
            // Solved for the end of the step, so it stays steady at any frame rate.
            _rise = (rise + (low * 45f + _water * 12f) * dt) / (1f + 12f * dt);
            return _rise;
        }
    }
}
