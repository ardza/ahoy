namespace Ahoy
{
    /// <summary>
    /// Decides which device the button prompts should show. A press switches at once; a nudged mouse or a drifting
    /// stick has to mean it, and straight after a switch only a press can switch back.
    /// </summary>
    public sealed class DeviceArbiter
    {
        public const float StickOn = 0.4f, StickHold = 0.12f, MouseTravel = 60f, Quiet = 0.8f;

        public bool Gamepad { get; private set; }
        float _stick, _mouse, _since = 99f;

        public void Reset(bool gamepad) { Gamepad = gamepad; _stick = _mouse = 0f; _since = 99f; }

        /// Returns true if the shown device changed.
        public bool Tick(float dt, bool padPress, float padStick, bool keyPress, float mouseTravel)
        {
            _since += dt;
            _stick = padStick > StickOn ? _stick + dt : 0f;
            // Travel leaks away, so a bumped desk never adds up to a switch.
            _mouse = _mouse * System.Math.Max(0f, 1f - 5f * dt) + mouseTravel;

            bool want = Gamepad;
            if (padPress && !keyPress) want = true;
            else if (keyPress && !padPress) want = false;
            else if (_since > Quiet)
            {
                if (!Gamepad && _stick > StickHold) want = true;
                else if (Gamepad && _mouse > MouseTravel && _stick <= 0f) want = false;
            }
            if (want == Gamepad) return false;
            Gamepad = want; _since = 0f; _stick = _mouse = 0f;
            return true;
        }
    }
}
